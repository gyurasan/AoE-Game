using AgeOfEvolutions.Gate;
using AgeOfEvolutions.Net;
using Xunit;

namespace AoE.Tests;

/// <summary>Der Anmeldedienst: Nur wer einen Key bekommen hat, legt ein Konto an, und nur Angemeldete haben einen gültigen Schein.</summary>
public sealed class KontenTests : IDisposable
{
    private const string PASSWORT = "ein langes Passwort";
    private readonly string _ordner = Directory.CreateTempSubdirectory("aoe-konten").FullName;
    private DateTime _jetzt = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private string Datei => Path.Combine(_ordner, "konten.json");
    private Accounts Oeffne() => new(Datei, rounds: 10, now: () => _jetzt);
    public void Dispose() => Directory.Delete(_ordner, recursive: true);

    private static async Task<string> Konto(Accounts k, string name)
    {
        var (ergebnis, schein) = await k.RegisterAsync(k.CreateInvite(name), name, PASSWORT);
        Assert.Equal(AccountResult.Ok, ergebnis);
        return schein;
    }

    [Fact]
    public async Task Ein_Key_gilt_genau_einmal_und_nur_vierzehn_Tage()
    {
        var k = Oeffne();
        Assert.Equal(AccountResult.BadKey, (await k.RegisterAsync("AAAA-BBBB-CCCC-DDDD", "Joe", PASSWORT)).Result);
        Assert.Equal(AccountResult.BadKey, (await k.RegisterAsync(null, "Joe", PASSWORT)).Result);
        string key = k.CreateInvite("Joe");
        Assert.Equal(AccountResult.Ok, (await k.RegisterAsync(key.ToLowerInvariant().Replace("-", " "), "Joe", PASSWORT)).Result);   // abgetippt
        Assert.Equal(AccountResult.BadKey, (await k.RegisterAsync(key, "Anna", PASSWORT)).Result);
        Assert.Equal("Joe", k.Invites.Single().UsedBy);

        string alt = k.CreateInvite("Anna"), zurueck = k.CreateInvite("Ben");
        Assert.True(k.RevokeInvite(k.Invites.Single(i => i.For == "Ben").Id));
        Assert.Equal(AccountResult.BadKey, (await k.RegisterAsync(zurueck, "Ben", PASSWORT)).Result);
        _jetzt += Accounts.InviteLifetime;
        Assert.Equal(AccountResult.BadKey, (await k.RegisterAsync(alt, "Anna", PASSWORT)).Result);
    }

    [Fact]
    public async Task Zwei_zugleich_mit_demselben_Key_ergeben_ein_Konto()
    {
        var k = Oeffne();
        string key = k.CreateInvite("wer zuerst kommt");
        var alle = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => k.RegisterAsync(key, $"Spieler{i}", PASSWORT)));
        Assert.Single(alle, a => a.Result == AccountResult.Ok);
        Assert.Single(k.All);
    }

    [Fact]
    public async Task Schlechte_Namen_und_Passwoerter_verbrauchen_den_Key_nicht()
    {
        var k = Oeffne();
        await Konto(k, "Joe");
        string key = k.CreateInvite("Anna");
        foreach (string name in new[] { "", "ab", "mit Leerzeichen", "<b>fett</b>", new string('x', 200) })
            Assert.Equal(AccountResult.BadName, (await k.RegisterAsync(key, name, PASSWORT)).Result);
        Assert.Equal(AccountResult.BadPassword, (await k.RegisterAsync(key, "Anna", "kurz")).Result);
        Assert.Equal(AccountResult.NameTaken, (await k.RegisterAsync(key, "JOE", PASSWORT)).Result);
        Assert.Equal(AccountResult.Ok, (await k.RegisterAsync(key, "Anna", PASSWORT)).Result);
    }

    [Fact]
    public async Task Anmelden_geht_nur_mit_dem_richtigen_Passwort_und_wird_gebremst()
    {
        var k = Oeffne();
        await Konto(k, "Joe");
        var (gut, schein) = await k.LoginAsync("joe", PASSWORT);
        Assert.Equal((AccountResult.Ok, "Joe"), (gut, k.NameOf(schein)));
        Assert.Equal(AccountResult.WrongLogin, (await k.LoginAsync("Niemand", PASSWORT)).Result);
        for (int i = 0; i < 5; i++)
            Assert.Equal(AccountResult.WrongLogin, (await k.LoginAsync("Joe", "falsches Passwort")).Result);
        Assert.Equal(AccountResult.TooMany, (await k.LoginAsync("Joe", PASSWORT)).Result);
        Assert.Equal("Joe", k.NameOf(schein));   // wer schon angemeldet ist, merkt davon nichts
        _jetzt += Accounts.Pause;
        Assert.Equal(AccountResult.Ok, (await k.LoginAsync("Joe", PASSWORT)).Result);
    }

    [Fact]
    public async Task Sperre_neues_Passwort_Abmelden_und_Ablauf_entwerten_den_Schein()
    {
        var k = Oeffne();
        string schein = await Konto(k, "Joe"), anna = await Konto(k, "Anna");
        Assert.True(k.SetLocked("joe", true));
        Assert.Null(k.NameOf(schein));
        Assert.Equal(AccountResult.WrongLogin, (await k.LoginAsync("Joe", PASSWORT)).Result);
        Assert.Equal("Anna", k.NameOf(anna));
        k.SetLocked("Joe", false);
        Assert.Null(k.NameOf(schein));   // der alte Schein lebt nicht wieder auf

        schein = (await k.LoginAsync("Joe", PASSWORT)).Ticket;
        Assert.Equal(AccountResult.Ok, await k.SetPasswordAsync("Joe", "ein neues Passwort"));
        Assert.Null(k.NameOf(schein));
        Assert.Equal(AccountResult.WrongLogin, (await k.LoginAsync("Joe", PASSWORT)).Result);
        Assert.Equal(AccountResult.Ok, (await k.LoginAsync("Joe", "ein neues Passwort")).Result);

        k.Logout(anna);
        Assert.Null(k.NameOf(anna));
        anna = (await k.LoginAsync("Anna", PASSWORT)).Ticket;
        _jetzt += Accounts.TicketLifetime;
        Assert.Null(k.NameOf(anna));
        Assert.Null(k.NameOf(null));
    }

    [Fact]
    public async Task Alles_uebersteht_einen_Neustart_und_steht_nie_im_Klartext_in_der_Datei()
    {
        var k = Oeffne();
        string offen = k.CreateInvite("Anna"), schein = await Konto(k, "Joe");
        string text = File.ReadAllText(Datei);
        Assert.DoesNotContain(PASSWORT, text);
        Assert.DoesNotContain(schein, text);
        Assert.DoesNotContain(offen, text);
        Assert.DoesNotContain(offen.Replace("-", ""), text);
        Assert.False(File.Exists(Datei + ".neu"));

        var neu = Oeffne();
        Assert.Equal("Joe", neu.NameOf(schein));
        Assert.Equal(AccountResult.Ok, (await neu.LoginAsync("Joe", PASSWORT)).Result);
        Assert.Equal(AccountResult.Ok, (await neu.RegisterAsync(offen, "Anna", PASSWORT)).Result);
    }
}
