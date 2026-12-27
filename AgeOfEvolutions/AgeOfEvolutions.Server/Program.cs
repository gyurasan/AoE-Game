using System.Text.Json.Serialization;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Server;

var options = ServerOptions.FromEnvironment(Environment.GetEnvironmentVariable);

// Für den Healthcheck des Containers: Das schlanke Image hat weder curl noch wget
if (args.Contains("--health"))
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try
    {
        return (await http.GetAsync($"http://127.0.0.1:{options.HttpPort}/health")).IsSuccessStatusCode ? 0 : 1;
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        return 1;
    }
}

var app = ServerApp.Build(options, args);
app.Logger.LogInformation("{Name}, Version {Version}, Port {Port}, höchstens {Rooms} Räume, {Password}, {Admin}", options.ServerName, Lobby.Version,
    options.HttpPort, options.MaxRooms, options.Password.Length > 0 ? "mit Passwort" : "ohne Passwort",
    options.AdminPassword.Length > 0 ? "mit Admin" : "ohne Admin");
app.Run();
return 0;

/// <summary>Setzt den Server zusammen; eigene Methode, damit Tests ihn im selben Prozess starten können.</summary>
public static class ServerApp
{
    public static WebApplication Build(ServerOptions options, string[] args, string? webRoot = null)
    {
        var builder = WebApplication.CreateSlimBuilder(args);
        builder.Logging.AddSimpleConsole(c =>
        {
            c.SingleLine = true;
            c.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
        });
        builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
        builder.WebHost.ConfigureKestrel(k =>
        {
            k.ListenAnyIP(options.HttpPort);
            if (options.GatePort > 0)
                k.ListenAnyIP(options.GatePort);
        });
        builder.Services.ConfigureHttpJsonOptions(j => j.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddResponseCompression();
        builder.Services.AddSingleton(options);
        builder.Services.AddSingleton(new AdminAccess(options.AdminPassword));
        builder.Services.AddSingleton<AccountsService>();
        builder.Services.AddSingleton<Lobby>();
        builder.Services.AddSingleton<ILobby>(s => s.GetRequiredService<Lobby>());
        builder.Services.AddHostedService(s => s.GetRequiredService<Lobby>());

        var app = builder.Build();
        app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = WebSocketConnection.KeepAliveInterval, KeepAliveTimeout = WebSocketConnection.KeepAliveTimeout });

        // Vor allem anderen: Über den Port des Eingangs gibt es ohne Geheimnis nichts, und auch damit weder Status- noch Admin-Seite
        app.Use((http, next) =>
        {
            if (!FromGate(http))
                return next(http);
            bool known = AdminAccess.SamePassword(options.GateSecret, http.Request.Headers[Protocol.SECRET_HEADER]);
            string path = http.Request.Path.Value ?? "";
            if (known && (path == Protocol.PATH || path is "/api/status" or "/gate/kick" or "/gate/lobby"))
                return next(http);
            http.Response.StatusCode = known ? StatusCodes.Status404NotFound : StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        });

        app.UseResponseCompression();
        app.MapPages(webRoot ?? Path.Combine(AppContext.BaseDirectory, "wwwroot"));
        app.MapAdmin();
        app.MapGet("/api/status", (ILobby lobby) => lobby.Status());
        app.MapGet("/health", () => "ok");
        app.MapGet("/gate/lobby", (HttpContext http, ILobby lobby) => FromGate(http) ? Results.Ok(lobby.View()) : Results.NotFound());
        app.MapPost("/gate/kick", (HttpContext http, ILobby lobby)
            => FromGate(http) && Account(http) is { } account ? Results.Ok(lobby.Kick(account)) : Results.NotFound());
        app.Map(Protocol.PATH, async (HttpContext http, ILobby lobby, IHostApplicationLifetime life) =>
        {
            if (!http.WebSockets.IsWebSocketRequest)
            {
                http.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            string? account = FromGate(http) ? Account(http) : null;
            if (FromGate(http) && account == null)
            {
                http.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
            using var socket = await http.WebSockets.AcceptWebSocketAsync();
            await using var connection = new WebSocketConnection(socket, Protocol.MAX_CLIENT_MESSAGE);
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(http.RequestAborted, life.ApplicationStopping);
            await lobby.ServeAsync(connection, stop.Token, account);
        });
        return app;

        bool FromGate(HttpContext http) => options.GatePort > 0 && http.Connection.LocalPort == options.GatePort;

        static string? Account(HttpContext http)
            => http.Request.Headers[Protocol.USER_HEADER].ToString() is { Length: > 0 } name ? Uri.UnescapeDataString(name) : null;
    }
}
