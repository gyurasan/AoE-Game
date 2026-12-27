using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Gate;

/// <param name="Logins">Womit sich das Konto anmeldet: password, google, microsoft.</param>
public sealed record AccountView(string Name, string Email, string[] Logins, DateTime Created, bool Locked);
/// <summary>Ein Key, den noch niemand benutzt hat.</summary>
public sealed record InviteView(string Id, string For, DateTime Expires, bool Expired);
/// <param name="Down">Spielserver, die gerade nicht antworten.</param>
public sealed record AccountsOverview(AccountView[] Accounts, InviteView[] Invites, string[] Down);

public sealed record NewInvite(string? For);
public sealed record InviteId(string? Id);
public sealed record LockAccount(string? Name, bool Locked);
public sealed record ResetPassword(string? Name);
public sealed record DeleteAccount(string? Name);

/// <summary>Keys und Konten verwalten: nur auf dem eigenen Port und nur für die Spielserver, die das Geheimnis kennen. Die Seite dazu und
/// die Anmeldung des Admins hat der Spielserver.</summary>
public static class GateAdmin
{
    private const int MAX_FOR = 100;

    public static void MapAccountsAdmin(this WebApplication app, GateOptions options, Accounts accounts)
    {
        var admin = app.MapGroup("/api/admin").AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            return http.Connection.LocalPort != options.AdminPort ? Results.NotFound()
                : AdminAccess.SamePassword(options.Secret, http.Request.Headers[Protocol.SECRET_HEADER]) ? await next(context) : Results.Unauthorized();
        });
        admin.MapGet("/accounts", async (GameServers servers) => Results.Ok(new AccountsOverview(
            accounts.All.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).Select(a => new AccountView(a.Name, a.Email,
                [.. a.Password.Length > 0 ? ["password"] : Array.Empty<string>(), .. (a.Logins ?? []).Select(l => l.Split(':')[0])], a.Created, a.Locked)).ToArray(),
            accounts.Invites.Where(i => i.UsedBy == null).OrderByDescending(i => i.Expires).Select(i => new InviteView(i.Id, i.For, i.Expires, i.Expires <= DateTime.UtcNow)).ToArray(),
            (await servers.LobbyAsync()).Down)));
        // Nur für die Sicherung zu Hause (deploy/sicherung); die Admin-Seite reicht diesen Weg nicht weiter
        admin.MapGet("/backup", () => Results.Bytes(accounts.Backup(), "application/json"));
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
        admin.MapPost("/accounts/delete", async (DeleteAccount sent, GameServers servers) =>
        {
            if (!accounts.Delete(sent.Name ?? ""))
                return Results.NotFound();
            app.Logger.LogInformation("Konto gelöscht");
            return Results.Ok(new { missed = await servers.KickAsync(sent.Name!) });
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