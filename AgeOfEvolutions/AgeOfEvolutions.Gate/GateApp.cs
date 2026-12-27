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

    /// <summary>Hier verwaltet die Admin-Seite des Spielservers Keys und Konten, mit <see cref="Secret"/>. Darf nie ins Internet.</summary>
    public int AdminPort { get; init; } = 8082;

    public string DataFile { get; init; } = "/data/konten.json";

    /// <summary>Weist Verbindungen gegenüber den Spielservern aus: Sie kommen über diesen Eingang.</summary>
    public string Secret { get; init; } = "";

    /// <summary>Die Kennung des Spiels bei Google und Microsoft; leer: Diese Anmeldung gibt es nicht. Nur Google verlangt dazu ein Geheimnis.</summary>
    public string GoogleId { get; init; } = "";
    public string GoogleSecret { get; init; } = "";
    public string MicrosoftId { get; init; } = "";
    public Uri GoogleExchange { get; init; } = new("https://oauth2.googleapis.com/token");
    public Uri MicrosoftExchange { get; init; } = new("https://login.microsoftonline.com/consumers/oauth2/v2.0/token");

    /// <summary>Die Spielserver hinter dem Tunnel, nach ihrem Namen in der Adresse.</summary>
    public IReadOnlyDictionary<string, Uri> Servers { get; init; } = new Dictionary<string, Uri>();

    public static GateOptions FromEnvironment(Func<string, string?> get)
    {
        var defaults = new GateOptions();
        string secret = Hidden(get, "GATE_SECRET");
        return new GateOptions
        {
            PublicPort = Port(get, "HTTP_PORT", defaults.PublicPort),
            InternalPort = Port(get, "INTERNAL_PORT", defaults.InternalPort),
            AdminPort = Port(get, "ADMIN_PORT", defaults.AdminPort),
            Servers = GameServers.Parse(get("GAME_SERVERS")),
            GoogleId = get("GOOGLE_CLIENT_ID") ?? "",
            GoogleSecret = Hidden(get, "GOOGLE_CLIENT_SECRET"),
            MicrosoftId = get("MICROSOFT_CLIENT_ID") ?? "",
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


    // Was Microsoft dem Browser mitgibt, ist lang
    private const int MAX_BODY = 1024, MAX_EXTERNAL = 8 * 1024;

    public static WebApplication Build(GateOptions options, Accounts accounts)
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
            k.ListenAnyIP(options.AdminPort);
            k.Limits.MaxRequestBodySize = 16 * 1024;
        });
        builder.Services.ConfigureHttpJsonOptions(j => j.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddSingleton(_ => new GameServers(options.Servers, options.Secret));
        builder.Services.AddSingleton(s => new ExternalLogins(options, s.GetRequiredService<ILoggerFactory>().CreateLogger("Google und Microsoft")));
        var app = builder.Build();
        app.Use((http, next) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return next(http);
        });

        app.MapAccountsAdmin(options, accounts);
        app.MapGet("/health", () => "ok");
        // Damit das Spiel gleich nach dem Richtigen fragt: Passwort oder Key
        app.MapPost("/api/check", async (HttpContext http) =>
        {
            if (await ReadAsync<Credentials>(http, MAX_BODY) is not { } sent)
                return Results.BadRequest();
            var (result, known) = accounts.Look(sent.Email, sent.Key);
            return result == AccountResult.Ok ? Results.Ok(new AccountCheck(known, accounts.HasPassword(sent.Email))) : Answer(result, "");
        });
        app.MapGet("/api/ways", (ExternalLogins external) => external.Ways);
        app.MapPost("/api/external", async (HttpContext http, ExternalLogins external) =>
        {
            if (await ReadAsync<ExternalLogin>(http, MAX_EXTERNAL) is not { } sent)
                return Results.BadRequest();
            if (await external.IdentifyAsync(sent, http.RequestAborted) is not { } who)
                return Answer(AccountResult.External, "");
            if (accounts.LoginExternal(who) is var (result, ticket))
                return result == AccountResult.Ok
                    ? Results.Ok(new ExternalAnswer(new SignedIn(accounts.NameOf(ticket) ?? "", ticket), null, who.Email, true, false, false))
                    : Answer(result, "");
            var (looked, known) = accounts.Look(who.Email, null);
            return looked != AccountResult.Ok ? Answer(looked, "")
                : Results.Ok(new ExternalAnswer(null, external.Remember(who), who.Email, known, accounts.HasPassword(who.Email), accounts.IsInvited(who)));
        });
        app.MapPost("/api/register", async (HttpContext http, ExternalLogins external) =>
        {
            if (await ReadAsync<Credentials>(http, MAX_BODY) is not { } sent)
                return Results.BadRequest();
            var who = sent.Pending == null ? null : external.Find(sent.Pending);
            if (sent.Pending != null && who == null)
                return Answer(AccountResult.Expired, "");
            var (result, ticket) = await accounts.RegisterAsync(sent.Key, who?.Email ?? sent.Email, sent.Password, sent.Name, who);
            if (who != null && result == AccountResult.Ok)
                external.Forget(sent.Pending!);
            // Weder Key noch Passwort ins Protokoll
            app.Logger.LogInformation("Konto anlegen: {Result}", result);
            return Answer(result, ticket);
        });
        app.MapPost("/api/login", async (HttpContext http, ExternalLogins external) =>
        {
            if (await ReadAsync<Credentials>(http, MAX_BODY) is not { } sent)
                return Results.BadRequest();
            var who = sent.Pending == null ? null : external.Find(sent.Pending);
            if (sent.Pending != null && who == null)
                return Answer(AccountResult.Expired, "");
            var (result, ticket) = await accounts.LoginAsync(who?.Email ?? sent.Email, sent.Password, who);
            if (who != null && result == AccountResult.Ok)
                external.Forget(sent.Pending!);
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

    /// <summary>Der Inhalt der Anfrage, oder null: nicht lesbar oder zu groß.</summary>
    private static async Task<T?> ReadAsync<T>(HttpContext http, int most) where T : class
    {
        if (!http.Request.HasJsonContentType())
            return null;
        http.Features.GetRequiredFeature<IHttpMaxRequestBodySizeFeature>().MaxRequestBodySize = most;
        try
        {
            return await http.Request.ReadFromJsonAsync<T>(http.RequestAborted);
        }
        catch (Exception ex) when (ex is JsonException or BadHttpRequestException)
        {
            return null;
        }
    }
}