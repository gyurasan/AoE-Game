using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http.Features;

namespace AgeOfEvolutions.Server;

/// <summary>
/// Die Anmeldung des Admins auf der Weboberfläche: ein Passwort, danach ein zufälliger Schlüssel als Cookie. Ohne
/// <c>ADMIN_PASSWORD</c> gibt es keinen Admin. Die Schlüssel liegen nur im Speicher, ein Neustart meldet alle ab.
/// </summary>
public sealed class AdminAccess(ServerOptions options)
{
    public const string COOKIE = "aoe-admin";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(12);

    // Bremst Durchprobieren für alle zusammen: Hinter einem Proxy käme jeder von derselben Adresse
    private readonly RateLimit _attempts = new(0.5, 10);
    private readonly ConcurrentDictionary<string, DateTime> _keys = new();

    public bool IsEnabled => options.AdminPassword.Length > 0;

    public enum Result { Ok, Wrong, TooMany }

    /// <summary>Prüft nur das Passwort, ohne einen Schlüssel auszugeben (Anmeldung aus dem Spiel).</summary>
    public Result Check(string? password)
    {
        lock (_attempts)
            if (!_attempts.Allow())
                return Result.TooMany;
        return IsEnabled && SamePassword(options.AdminPassword, password) ? Result.Ok : Result.Wrong;
    }

    public Result Login(string? password, out string key)
    {
        key = "";
        if (Check(password) is not Result.Ok and var refused)
            return refused;
        foreach (var (old, until) in _keys)
            if (until < DateTime.UtcNow)
                _keys.TryRemove(old, out _);
        key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _keys[key] = DateTime.UtcNow + Lifetime;
        return Result.Ok;
    }

    public void Logout(string? key)
    {
        if (key != null)
            _keys.TryRemove(key, out _);
    }

    public bool Knows(string? key) => key != null && _keys.TryGetValue(key, out var until) && until >= DateTime.UtcNow;

    /// <summary>Vergleicht in gleichbleibender Zeit, damit die Dauer nichts verrät.</summary>
    public static bool SamePassword(string expected, string? given)
        => CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(expected)), SHA256.HashData(Encoding.UTF8.GetBytes(given ?? "")));
}

public sealed record AdminLogin(string? Password);

/// <summary>Die Adressen unter <c>/api/admin</c>.</summary>
public static class AdminEndpoints
{
    public static void MapAdmin(this WebApplication app)
    {
        // Ein fremdes Formular kann kein JSON schicken, und das Cookie geht nur an diese Seite selbst (SameSite)
        app.MapPost("/api/admin/login", async (HttpContext http, AdminAccess access, ILogger<AdminAccess> log) =>
        {
            if (!access.IsEnabled)
                return Results.NotFound();
            if (!http.Request.HasJsonContentType())
                return Results.BadRequest();
            http.Features.GetRequiredFeature<IHttpMaxRequestBodySizeFeature>().MaxRequestBodySize = 1024;
            AdminLogin? login;
            try
            {
                login = await http.Request.ReadFromJsonAsync<AdminLogin>(http.RequestAborted);
            }
            catch (System.Text.Json.JsonException)
            {
                return Results.BadRequest();
            }
            switch (access.Login(login?.Password, out string key))
            {
                case AdminAccess.Result.TooMany:
                    return Results.StatusCode(StatusCodes.Status429TooManyRequests);
                case AdminAccess.Result.Wrong:
                    log.LogWarning("Admin-Anmeldung mit falschem Passwort");
                    return Results.Unauthorized();
            }
            log.LogInformation("Admin angemeldet");
            http.Response.Cookies.Append(AdminAccess.COOKIE, key, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                // Hinter einem Proxy mit TLS kommt die Anfrage selbst unverschlüsselt an
                Secure = http.Request.IsHttps || http.Request.Headers["X-Forwarded-Proto"] == "https",
                Path = "/api/admin",
                MaxAge = AdminAccess.Lifetime,
            });
            return Results.NoContent();
        });

        var admin = app.MapGroup("/api/admin").AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            http.Response.Headers.CacheControl = "no-store";
            return http.RequestServices.GetRequiredService<AdminAccess>().Knows(http.Request.Cookies[AdminAccess.COOKIE])
                ? await next(context)
                : Results.Unauthorized();
        });
        admin.MapPost("/logout", (HttpContext http, AdminAccess access) =>
        {
            access.Logout(http.Request.Cookies[AdminAccess.COOKIE]);
            http.Response.Cookies.Delete(AdminAccess.COOKIE, new CookieOptions { Path = "/api/admin" });
            return Results.NoContent();
        });
        admin.MapGet("/games/{id:int}", async (int id, ILobby lobby) => await lobby.OverviewAsync(id) is { } o ? Results.Ok(o) : Results.NotFound());
        admin.MapGet("/games/{id:int}/terrain", async (int id, ILobby lobby) => await lobby.TerrainAsync(id) is { } t ? Results.Ok(t) : Results.NotFound());
        admin.MapGet("/games/{id:int}/history", async (int id, ILobby lobby) => await lobby.HistoryAsync(id) is { } h ? Results.Ok(h) : Results.NotFound());
        admin.MapPost("/games/{id:int}/end", (int id, ILobby lobby) => lobby.EndGame(id) ? Results.NoContent() : Results.NotFound());
        // Damit die Oberfläche beim Laden weiß, ob noch jemand angemeldet ist
        admin.MapGet("/me", () => Results.NoContent());
    }
}
