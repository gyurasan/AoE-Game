using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Gate;

/// <summary>Ein Key, mit dem jemand genau ein Konto anlegen darf. <paramref name="For"/>: für wen er gedacht ist.</summary>
public sealed record Invite(string Id, string Hash, string For, DateTime Expires, string? UsedBy = null);
/// <summary>Man meldet sich mit <paramref name="Email"/> an; <paramref name="Name"/> sehen die anderen.</summary>
/// <param name="Logins">Womit man sich außer mit dem Passwort anmeldet, siehe <see cref="Identity"/>. Ohne Passwort ist es leer.</param>
public sealed record Account(string Name, string Salt, string Password, DateTime Created, bool Locked = false, string Email = "", string[]? Logins = null);
/// <summary>Beweist eine Anmeldung, damit das Spiel sich das Passwort nicht merken muss.</summary>
public sealed record Ticket(string Hash, string Account, DateTime Expires);



/// <summary>
/// Die Konten in einer Datei. Keys, Passwörter und Scheine stehen darin nur als Prüfsumme. Jede Änderung schreibt die Datei neu
/// und benennt sie dann um, damit ein Absturz nie eine halbe hinterlässt.
/// </summary>
public sealed class Accounts
{
    private const int MIN_NAME = Protocol.MIN_NAME, MIN_PASSWORD = Protocol.MIN_PASSWORD, MAX_PASSWORD = Protocol.MAX_PASSWORD;
    public static readonly TimeSpan InviteLifetime = TimeSpan.FromDays(14), TicketLifetime = TimeSpan.FromDays(30), Pause = TimeSpan.FromMinutes(1);

    private const int MAX_FAILURES = 5;
    // Ohne 0, O, 1 und I: Keys werden auch abgetippt
    private const string LETTERS = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private sealed record Contents(List<Invite> Invites, List<Account> Accounts, List<Ticket> Tickets);

    private readonly Lock _lock = new();
    private readonly SemaphoreSlim _hashing = new(2);   // das Rechnen ist absichtlich teuer, Anfragen dürfen den Rechner nicht füllen
    private readonly Dictionary<string, (int Count, DateTime Last)> _failures = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _file;
    private readonly int _rounds;
    private readonly Func<DateTime> _now;
    private readonly byte[] _pepper = RandomNumberGenerator.GetBytes(16);
    private Contents _contents;

    /// <param name="rounds">Rechenrunden je Passwort; nur Tests nehmen weniger.</param>
    public Accounts(string file, int rounds = 600_000, Func<DateTime>? now = null)
    {
        _file = file;
        _rounds = rounds;
        _now = now ?? (() => DateTime.UtcNow);
        _contents = File.Exists(file)
            ? JsonSerializer.Deserialize<Contents>(File.ReadAllBytes(file)) ?? throw new InvalidDataException($"{file} ist leer")
            : new Contents([], [], []);
    }

    public Invite[] Invites { get { lock (_lock) return _contents.Invites.ToArray(); } }
    public Account[] All { get { lock (_lock) return _contents.Accounts.ToArray(); } }

    /// <summary>Die ganze Datei, wie sie gerade auf der Platte liegt; leer, solange es keine gibt.</summary>
    public byte[] Backup()
    {
        lock (_lock)
            return File.Exists(_file) ? File.ReadAllBytes(_file) : [];
    }

    /// <summary>Legt einen Key an. Nur hier ist er im Klartext zu sehen.</summary>
    public string CreateInvite(string forWhom)
    {
        string key = string.Join('-', Enumerable.Range(0, 4).Select(_ => RandomNumberGenerator.GetString(LETTERS, 4)));
        lock (_lock)
            Save(_contents with { Invites = [.. _contents.Invites, new Invite(Guid.NewGuid().ToString("N"), HashOf(Plain(key)), forWhom.Trim(), _now() + InviteLifetime)] });
        return key;
    }

    /// <summary>Zieht einen unbenutzten Key zurück.</summary>
    public bool RevokeInvite(string id)
    {
        lock (_lock)
        {
            if (!_contents.Invites.Any(i => i.Id == id && i.UsedBy == null))
                return false;
            Save(_contents with { Invites = _contents.Invites.Where(i => i.Id != id).ToList() });
            return true;
        }
    }

    /// <summary>Ob es zu dieser Adresse schon ein Konto gibt. Mit <paramref name="key"/> auch, ob er noch gilt.</summary>
    public (AccountResult Result, bool Known) Look(string? email, string? key)
    {
        email = email?.Trim() ?? "";
        if (!AccountRules.IsEmail(email))
            return (AccountResult.BadEmail, false);
        lock (_lock)
            return (key == null || IsOpen(key) ? AccountResult.Ok : AccountResult.BadKey, FindEmail(email) != null);
    }

    public bool HasPassword(string? email)
    {
        lock (_lock)
            return FindEmail(email?.Trim() ?? "") is not { Password.Length: 0 };
    }

    /// <summary>Meldet an, wen Google oder Microsoft erkannt haben. Null: Mit dieser Person ist noch kein Konto verknüpft.</summary>
    public (AccountResult Result, string Ticket)? LoginExternal(Identity who)
    {
        lock (_lock)
        {
            if (FindLogin(who) is not { } account)
                return null;
            if (account.Locked)
                return (AccountResult.Locked, "");
            string ticket = NewTicket(account.Name, out var stored);
            Save(_contents with { Tickets = [.. _contents.Tickets.Where(t => t.Expires > _now()), stored] });
            return (AccountResult.Ok, ticket);
        }
    }

    /// <summary>Ob eine Einladung auf diese geprüfte Adresse lautet; dann braucht es keinen Key.</summary>
    public bool IsInvited(Identity who)
    {
        lock (_lock)
            return OpenInvite(null, who) != null;
    }

    /// <param name="who">Von Google oder Microsoft erkannt: Dann hat das Konto kein Passwort.</param>
    public async Task<(AccountResult Result, string Ticket)> RegisterAsync(string? key, string? email, string? password, string? name, Identity? who = null)
    {
        email = email?.Trim() ?? "";
        name = name?.Trim() ?? "";
        lock (_lock)
            if (Check(key, email, name, password, who) is not AccountResult.Ok and var refused)
                return (refused, "");
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        string hash = who == null ? await SlowHashAsync(password!, salt) : "";
        lock (_lock)
        {
            // Inzwischen kann ein anderer denselben Key oder Namen genommen haben
            if (Check(key, email, name, password, who) is not AccountResult.Ok and var refused)
                return (refused, "");
            var invite = OpenInvite(key, who);
            string ticket = NewTicket(name, out var stored);
            Save(new Contents(_contents.Invites.Select(i => i == invite ? i with { UsedBy = name } : i).ToList(),
                [.. _contents.Accounts, new Account(name, Convert.ToHexString(salt), hash, _now(), Email: email, Logins: who == null ? null : [who.Login])], [.. _contents.Tickets, stored]));
            return (AccountResult.Ok, ticket);
        }
    }

    /// <summary>Unbekannte Adresse, falsches Passwort und gesperrtes Konto geben dieselbe Antwort nach derselben Rechenzeit.</summary>
    /// <param name="who">Von Google oder Microsoft erkannt: Stimmt das Passwort, genügt das künftig für dieses Konto.</param>
    public async Task<(AccountResult Result, string Ticket)> LoginAsync(string? email, string? password, Identity? who = null)
    {
        email = email?.Trim() ?? "";
        password ??= "";
        if (password.Length > MAX_PASSWORD)
            return (AccountResult.WrongLogin, "");
        Account? account;
        lock (_lock)
        {
            account = FindEmail(email);
            if (account != null && _failures.TryGetValue(email, out var f) && f.Count >= MAX_FAILURES && _now() - f.Last < Pause)
                return (AccountResult.TooMany, "");
        }
        string hash = await SlowHashAsync(password, account != null ? Convert.FromHexString(account.Salt) : _pepper);
        lock (_lock)
        {
            // Sperre oder neues Passwort während des Rechnens gelten schon
            account = FindEmail(email);
            if (account == null || !Same(account.Password, hash) || account.Locked)
            {
                if (account != null)
                    _failures[email] = (_failures.TryGetValue(email, out var f) && _now() - f.Last < Pause ? f.Count + 1 : 1, _now());
                return (AccountResult.WrongLogin, "");
            }
            _failures.Remove(email);
            string ticket = NewTicket(account.Name, out var stored);
            var linked = who == null || FindLogin(who) != null ? account : account with { Logins = [.. account.Logins ?? [], who.Login] };
            Save(_contents with
            {
                Accounts = _contents.Accounts.Select(a => a == account ? linked : a).ToList(),
                Tickets = [.. _contents.Tickets.Where(t => t.Expires > _now()), stored],
            });
            return (AccountResult.Ok, ticket);
        }
    }

    /// <summary>Der Name des Kontos zu einem gültigen Schein, sonst null.</summary>
    public string? NameOf(string? ticket)
    {
        if (ticket is not { Length: 64 })
            return null;
        string hash = HashOf(ticket);
        lock (_lock)
            return _contents.Tickets.FirstOrDefault(t => t.Hash == hash && t.Expires > _now()) is { } found && Find(found.Account) is { Locked: false } account
                ? account.Name : null;
    }

    public void Logout(string? ticket)
    {
        string hash = HashOf(ticket ?? "");
        lock (_lock)
            if (_contents.Tickets.Any(t => t.Hash == hash))
                Save(_contents with { Tickets = _contents.Tickets.Where(t => t.Hash != hash).ToList() });
    }

    /// <summary>Sperrt ein Konto oder gibt es wieder frei. Gesperrt verliert es auch alle Scheine.</summary>
    public bool SetLocked(string name, bool locked)
    {
        lock (_lock)
        {
            if (Find(name) is not { } account)
                return false;
            Replace(account, account with { Locked = locked }, dropTickets: locked);
            return true;
        }
    }

    /// <summary>Löscht ein Konto mit allem, was dazugehört: Scheine und der eingelöste Key, in dem oft die Adresse steht. Name und Adresse
    /// sind danach wieder frei.</summary>
    public bool Delete(string name)
    {
        lock (_lock)
        {
            if (Find(name) is not { } account)
                return false;
            Save(new Contents(_contents.Invites.Where(i => i.UsedBy != account.Name).ToList(),
                _contents.Accounts.Where(a => a != account).ToList(),
                _contents.Tickets.Where(t => t.Account != account.Name).ToList()));
            _failures.Remove(account.Email);
            return true;
        }
    }

    /// <summary>Setzt ein vergessenes Passwort neu; alle Scheine des Kontos verfallen.</summary>
    public async Task<AccountResult> SetPasswordAsync(string name, string? password)
    {
        if (!IsGoodPassword(password))
            return AccountResult.BadPassword;
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        string hash = await SlowHashAsync(password!, salt);
        lock (_lock)
        {
            if (Find(name) is not { } account)
                return AccountResult.BadName;
            Replace(account, account with { Salt = Convert.ToHexString(salt), Password = hash }, dropTickets: true);
            _failures.Remove(account.Email);
            return AccountResult.Ok;
        }
    }

    /// <summary>Würfelt ein neues Passwort. Nur hier ist es im Klartext zu sehen; null: Das Konto gibt es nicht.</summary>
    public async Task<string?> ResetPasswordAsync(string name)
    {
        string password = string.Join('-', Enumerable.Range(0, 3).Select(_ => RandomNumberGenerator.GetString(LETTERS, 4)));
        return await SetPasswordAsync(name, password) == AccountResult.Ok ? password : null;
    }

    private bool IsOpen(string? key) => OpenInvite(key, null) != null;

    private Invite? OpenInvite(string? key, Identity? who)
    {
        string hash = HashOf(Plain(key ?? ""));
        return _contents.Invites.FirstOrDefault(i => i.UsedBy == null && i.Expires > _now()
            && (i.Hash == hash || who is { Verified: true, Email.Length: > 0 } && string.Equals(i.For, who.Email, StringComparison.OrdinalIgnoreCase)));
    }

    private AccountResult Check(string? key, string email, string name, string? password, Identity? who)
    {
        // Zuerst der Key: Ohne ihn erfährt niemand, welche Namen es gibt
        if (OpenInvite(key, who) == null)
            return AccountResult.BadKey;
        if (!AccountRules.IsEmail(email))
            return AccountResult.BadEmail;
        if (FindEmail(email) != null || who != null && FindLogin(who) != null)
            return AccountResult.EmailTaken;
        if (name.Length < MIN_NAME || name.Length > Protocol.MAX_NAME || !name.All(c => char.IsLetterOrDigit(c) || c is '-' or '_'))
            return AccountResult.BadName;
        if (who == null && !IsGoodPassword(password))
            return AccountResult.BadPassword;
        return Find(name) != null ? AccountResult.NameTaken : AccountResult.Ok;
    }

    private static bool IsGoodPassword(string? password) => password is { Length: >= MIN_PASSWORD and <= MAX_PASSWORD };

    private Account? Find(string name) => _contents.Accounts.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));

    private Account? FindEmail(string email) => _contents.Accounts.FirstOrDefault(a => string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));

    private Account? FindLogin(Identity who) => _contents.Accounts.FirstOrDefault(a => a.Logins?.Contains(who.Login) == true);

    private void Replace(Account old, Account changed, bool dropTickets)
        => Save(_contents with
        {
            Accounts = _contents.Accounts.Select(a => a == old ? changed : a).ToList(),
            Tickets = dropTickets ? _contents.Tickets.Where(t => t.Account != old.Name).ToList() : _contents.Tickets,
        });

    private string NewTicket(string account, out Ticket stored)
    {
        string ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        stored = new Ticket(HashOf(ticket), account, _now() + TicketLifetime);
        return ticket;
    }

    private void Save(Contents changed)
    {
        string draft = _file + ".neu";
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using (var stream = new FileStream(draft, options))
        {
            JsonSerializer.Serialize(stream, changed);
            stream.Flush(flushToDisk: true);
        }
        File.Move(draft, _file, overwrite: true);
        _contents = changed;
    }

    private async Task<string> SlowHashAsync(string password, byte[] salt)
    {
        await _hashing.WaitAsync();
        try
        {
            return await Task.Run(() => Convert.ToHexString(Rfc2898DeriveBytes.Pbkdf2(password, salt, _rounds, HashAlgorithmName.SHA256, 32)));
        }
        finally
        {
            _hashing.Release();
        }
    }

    private static string Plain(string key) => key.Replace("-", "").Replace(" ", "").ToUpperInvariant();

    private static string HashOf(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static bool Same(string a, string b) => CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));
}