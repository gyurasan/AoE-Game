using AgeOfEvolutions.Net;
using Microsoft.Extensions.FileProviders;

namespace AgeOfEvolutions.Gate;

public sealed record AccountView(string Name, DateTime Created, bool Locked);
/// <summary>Ein Key, den noch niemand benutzt hat.</summary>
public sealed record InviteView(string Id, string For, DateTime Expires, bool Expired);
/// <param name="Down">Spielserver, die gerade nicht antworten.</param>
public sealed record AccountsOverview(AccountView[] Accounts, InviteView[] Invites, string[] Down, Uri? Games);

public sealed record AdminLogin(string? Password);
public sealed record NewInvite(string? For);
public sealed record InviteId(string? Id);
public sealed record LockAccount(string? Name, bool Locked);
public sealed record ResetPassword(string? Name);

/// <summary>Keys und Konten verwalten: eine Seite und ihre Adressen, nur auf dem eigenen Port und nur mit dem Admin-Passwort.</summary>
public static class GateAdmin
{
    private const string COOKIE = "aoe-konten";
    private const int MAX_FOR = 40;

    // Nur Eigenes laden, nichts Eingebettetes ausführen; Stile im HTML braucht das Dialogfenster
    private const string CSP = "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; font-src 'self'; img-src 'self'; connect-src 'self'; "
                             + "base-uri 'none'; form-action 'self'; frame-ancestors 'none'";

    public static void MapAccountsAdmin(this WebApplication app, GateOptions options, Accounts accounts, string pages)
    {
        var access = new AdminAccess(options.AdminPassword);
        bool here(HttpContext http) => access.IsEnabled && http.Connection.LocalPort == options.AdminPort;

        app.UseWhen(here, side =>
        {
            side.Use((http, next) =>
            {
                http.Response.Headers.XContentTypeOptions = "nosniff";
                http.Response.Headers.XFrameOptions = "DENY";
                http.Response.Headers.ContentSecurityPolicy = CSP;
                return next(http);
            });
            if (Directory.Exists(pages))
                side.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(pages) });
        });

        string index = Path.Combine(pages, "konten.html");
        app.MapGet("/", (HttpContext http) => !here(http) ? Results.NotFound()
            : File.Exists(index) ? Results.Content(File.ReadAllText(index), "text/html; charset=utf-8")
            : Results.Text("Die Seite ist nicht gebaut: npm ci && npm run build in AgeOfEvolutions.Server/web"));

        app.MapPost("/api/admin/login", (AdminLogin login, HttpContext http) =>
        {
            if (!here(http))
                return Results.NotFound();
            switch (access.Login(login.Password, out string key))
            {
                case AdminAccess.Result.TooMany:
                    return Results.StatusCode(StatusCodes.Status429TooManyRequests);
                case AdminAccess.Result.Wrong:
                    app.Logger.LogWarning("Admin-Anmeldung mit falschem Passwort");
                    return Results.Unauthorized();
            }
            app.Logger.LogInformation("Admin angemeldet");
            http.Response.Cookies.Append(COOKIE, key, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Secure = http.Request.IsHttps || http.Request.Headers["X-Forwarded-Proto"] == "https",
                Path = "/api/admin",
                MaxAge = AdminAccess.Lifetime,
            });
            return Results.NoContent();
        });

        var admin = app.MapGroup("/api/admin").AddEndpointFilter(async (context, next)
            => !here(context.HttpContext) ? Results.NotFound()
                : access.Knows(context.HttpContext.Request.Cookies[COOKIE]) ? await next(context) : Results.Unauthorized());
        admin.MapGet("/me", () => Results.NoContent());
        admin.MapPost("/logout", (HttpContext http) =>
        {
            access.Logout(http.Request.Cookies[COOKIE]);
            http.Response.Cookies.Delete(COOKIE, new CookieOptions { Path = "/api/admin" });
            return Results.NoContent();
        });
        admin.MapGet("/accounts", async (GameServers servers) => Results.Ok(new AccountsOverview(
            accounts.All.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).Select(a => new AccountView(a.Name, a.Created, a.Locked)).ToArray(),
            accounts.Invites.Where(i => i.UsedBy == null).OrderByDescending(i => i.Expires).Select(i => new InviteView(i.Id, i.For, i.Expires, i.Expires <= DateTime.UtcNow)).ToArray(),
            (await servers.LobbyAsync()).Down, options.GamesUrl)));
        admin.MapPost("/invites", (NewInvite sent) =>
        {
            string whom = sent.For?.Trim() ?? "";
            if (whom.Length is 0 or > MAX_FOR)
                return Results.BadRequest();
            app.Logger.LogInformation("Neuer Key angelegt");
            return Results.Ok(new { key = accounts.CreateInvite(whom) });
        });
        admin.MapPost("/invites/revoke", (InviteId sent) => accounts.RevokeInvite(sent.Id ?? "") ? Results.NoContent() : Results.NotFound());
        // „missed“ nennt die Spielserver, auf denen das Konto vielleicht noch verbunden ist
        admin.MapPost("/accounts/lock", async (LockAccount sent, GameServers servers) =>
        {
            if (!accounts.SetLocked(sent.Name ?? "", sent.Locked))
                return Results.NotFound();
            app.Logger.LogInformation("Konto {State}", sent.Locked ? "gesperrt" : "freigegeben");
            return Results.Ok(new { missed = sent.Locked ? await servers.KickAsync(sent.Name!) : [] });
        });
        admin.MapPost("/accounts/password", async (ResetPassword sent) =>
        {
            if (await accounts.ResetPasswordAsync(sent.Name ?? "") is not { } password)
                return Results.NotFound();
            app.Logger.LogInformation("Passwort neu gesetzt");
            return Results.Ok(new { password });
        });
    }
}