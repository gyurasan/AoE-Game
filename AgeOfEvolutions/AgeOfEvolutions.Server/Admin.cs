using AgeOfEvolutions.Net;
using Microsoft.AspNetCore.Http.Features;

namespace AgeOfEvolutions.Server;



public sealed record AdminLogin(string? Password);

/// <summary>Die Adressen unter <c>/api/admin</c>.</summary>
public static class AdminEndpoints
{
    private const string COOKIE = "aoe-admin";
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
            http.Response.Cookies.Append(COOKIE, key, new CookieOptions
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
            return http.RequestServices.GetRequiredService<AdminAccess>().Knows(http.Request.Cookies[COOKIE])
                ? await next(context)
                : Results.Unauthorized();
        });
        admin.MapPost("/logout", (HttpContext http, AdminAccess access) =>
        {
            access.Logout(http.Request.Cookies[COOKIE]);
            http.Response.Cookies.Delete(COOKIE, new CookieOptions { Path = "/api/admin" });
            return Results.NoContent();
        });
        admin.MapGet("/games/{id:int}", async (int id, ILobby lobby) => await lobby.OverviewAsync(id) is { } o ? Results.Ok(o) : Results.NotFound());
        admin.MapGet("/games/{id:int}/terrain", async (int id, ILobby lobby) => await lobby.TerrainAsync(id) is { } t ? Results.Ok(t) : Results.NotFound());
        admin.MapGet("/games/{id:int}/history", async (int id, ILobby lobby) => await lobby.HistoryAsync(id) is { } h ? Results.Ok(h) : Results.NotFound());
        admin.MapPost("/games/{id:int}/end", (int id, ILobby lobby) => lobby.EndGame(id) ? Results.NoContent() : Results.NotFound());
        // Damit die Oberfläche beim Laden weiß, ob noch jemand angemeldet ist
        admin.MapGet("/me", () => Results.NoContent());
        admin.MapGet("/links", (AccountsService accounts) => Results.Ok(new { accounts = accounts.IsEnabled }));
        admin.MapGet("/accounts", (HttpContext http, AccountsService accounts) => accounts.ForwardAsync(http));
        foreach (string change in new[] { "/invites", "/invites/revoke", "/accounts/lock", "/accounts/delete", "/accounts/password" })
            admin.MapPost(change, (HttpContext http, AccountsService accounts) => accounts.ForwardAsync(http));
    }
}
