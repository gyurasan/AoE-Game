using System.Text.Json;
using System.Text.Json.Serialization;
using AgeOfEvolutions.Net;
using Microsoft.AspNetCore.Http.Features;

namespace AgeOfEvolutions.Gate;

public sealed record GateOptions
{
    /// <summary>Diesen Port reicht Traefik ins Internet weiter.</summary>
    public int PublicPort { get; init; } = 8080;

    /// <summary>Nur für Traefik selbst und den Admin: Hier steht das Geheimnis in den Antworten.</summary>
    public int InternalPort { get; init; } = 8081;

    /// <summary>Für die Seite mit Keys und Konten. Darf nie ins Internet; ohne <see cref="AdminPassword"/> bleibt er zu.</summary>
    public int AdminPort { get; init; } = 8082;

    public string AdminPassword { get; init; } = "";

    /// <summary>Die Status-Seite der Spielserver, für den Link auf der Seite. Null: kein Link.</summary>
    public Uri? GamesUrl { get; init; }

    public string DataFile { get; init; } = "/data/konten.json";

    /// <summary>Weist Verbindungen gegenüber den Spielservern aus: Sie kommen über diesen Eingang.</summary>
    public string Secret { get; init; } = "";

    /// <summary>Die Spielserver hinter dem Tunnel, nach ihrem Namen in der Adresse.</summary>
    public IReadOnlyDictionary<string, Uri> Servers { get; init; } = new Dictionary<string, Uri>();

    public static GateOptions FromEnvironment(Func<string, string?> get)
    {
        var defaults = new GateOptions();
        string secret = Hidden(get, "GATE_SECRET"), admin = Hidden(get, "ADMIN_PASSWORD");
        if (admin.Length is > 0 and < 12)
            throw new InvalidOperationException("ADMIN_PASSWORD muss mindestens 12 Zeichen haben");
        return new GateOptions
        {
            PublicPort = Port(get, "HTTP_PORT", defaults.PublicPort),
            InternalPort = Port(get, "INTERNAL_PORT", defaults.InternalPort),
            AdminPort = Port(get, "ADMIN_PORT", defaults.AdminPort),
            AdminPassword = admin,
            GamesUrl = Uri.TryCreate(get("GAMES_URL"), UriKind.Absolute, out var url) && url.Scheme is "http" or "https" ? url : null,
            Servers = GameServers.Parse(get("GAME_SERVERS")),
            DataFile = get("DATA_FILE") is { Length: > 0 } data ? data : defaults.DataFile,
            Secret = secret.Length >= 32 ? secret : throw new InvalidOperationException("GATE_SECRET muss mindestens 32 Zeichen haben"),
        };
    }

    /// <summary>Direkt oder als Docker-Secret: <paramref name="name"/>_FILE nennt dann die Datei.</summary>
    private static string Hidden(Func<string, string?> get, string name)
        => get(name + "_FILE") is { Length: > 0 } file ? File.ReadAllText(file).Trim() : get(name) ?? "";

    private static int Port(Func<string, string?> get, string name, int fallback)
        => get(name) is not { Length: > 0 } text ? fallback
            : int.TryParse(text, out int port) && port is > 0 and < 65536 ? port
            : throw new InvalidOperationException($"{name} muss ein Port sein, nicht „{text}“");
}



/// <summary>Setzt den Anmeldedienst zusammen; eigene Klasse, damit Tests ihn im selben Prozess starten können.</summary>
public static class GateApp
{


    private const int MAX_BODY = 1024;

    public static WebApplication Build(GateOptions options, Accounts accounts, string? pages = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.AddSimpleConsole(c =>
        {
            c.SingleLine = true;
            c.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
        });
        builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
        builder.WebHost.ConfigureKestrel(k =>
        {
            k.AddServerHeader = false;
            k.ListenAnyIP(options.PublicPort);
            k.ListenAnyIP(options.InternalPort);
            if (options.AdminPassword.Length > 0)
                k.ListenAnyIP(options.AdminPort);
            k.Limits.MaxRequestBodySize = 16 * 1024;
        });
        builder.Services.ConfigureHttpJsonOptions(j => j.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddSingleton(_ => new GameServers(options.Servers, options.Secret));
        var app = builder.Build();
        app.Use((http, next) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return next(http);
        });

        app.MapAccountsAdmin(options, accounts, pages ?? Path.Combine(AppContext.BaseDirectory, "wwwroot"));
        app.MapGet("/health", () => "ok");
        app.MapPost("/api/register", async (HttpContext http) =>
        {
            if (await ReadAsync(http) is not { } sent)
                return Results.BadRequest();
            var (result, ticket) = await accounts.RegisterAsync(sent.Key, sent.Name, sent.Password);
            // Weder Key noch Passwort ins Protokoll
            app.Logger.LogInformation("Konto anlegen: {Result}", result);
            return Answer(result, ticket);
        });
        app.MapPost("/api/login", async (HttpContext http) =>
        {
            if (await ReadAsync(http) is not { } sent)
                return Results.BadRequest();
            var (result, ticket) = await accounts.LoginAsync(sent.Name, sent.Password);
            if (result != AccountResult.Ok)
                app.Logger.LogWarning("Anmeldung abgelehnt: {Result}", result);
            return Answer(result, ticket);
        });
        app.MapPost("/api/logout", (HttpContext http) =>
        {
            accounts.Logout(TicketOf(http));
            return Results.NoContent();
        });

        app.MapGet("/api/lobby", async (HttpContext http, GameServers servers)
            => accounts.NameOf(TicketOf(http)) != null ? Results.Ok(await servers.LobbyAsync()) : Results.Unauthorized());

        var inside = app.MapGroup("/internal").AddEndpointFilter(async (context, next)
            => context.HttpContext.Connection.LocalPort == options.InternalPort ? await next(context) : Results.NotFound());
        // Traefik fragt hier vor jeder Verbindung zu einem Spielserver (ForwardAuth)
        inside.MapGet("/auth", (HttpContext http) =>
        {
            if (accounts.NameOf(TicketOf(http)) is not { } name)
                return Results.Unauthorized();
            // Traefik übernimmt beide in die Verbindung zum Spielserver
            http.Response.Headers[Protocol.USER_HEADER] = Uri.EscapeDataString(name);
            http.Response.Headers[Protocol.SECRET_HEADER] = options.Secret;
            return Results.Ok();
        });
        return app;

        IResult Answer(AccountResult result, string ticket) => result switch
        {
            AccountResult.Ok => Results.Ok(new SignedIn(accounts.NameOf(ticket) ?? "", ticket)),
            AccountResult.WrongLogin => Results.Json(new Refusal(result), statusCode: StatusCodes.Status401Unauthorized),
            AccountResult.TooMany => Results.Json(new Refusal(result), statusCode: StatusCodes.Status429TooManyRequests),
            _ => Results.Json(new Refusal(result), statusCode: StatusCodes.Status400BadRequest),
        };
    }

    private static string? TicketOf(HttpContext http)
        => http.Request.Headers.Authorization.ToString() is var text && text.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? text[7..].Trim() : null;

    /// <summary>Name, Passwort und Key aus der Anfrage, oder null: nicht lesbar oder zu groß.</summary>
    private static async Task<Credentials?> ReadAsync(HttpContext http)
    {
        if (!http.Request.HasJsonContentType())
            return null;
        http.Features.GetRequiredFeature<IHttpMaxRequestBodySizeFeature>().MaxRequestBodySize = MAX_BODY;
        try
        {
            return await http.Request.ReadFromJsonAsync<Credentials>(http.RequestAborted);
        }
        catch (Exception ex) when (ex is JsonException or BadHttpRequestException)
        {
            return null;
        }
    }
}