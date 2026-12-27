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

    internal static string Mail(string name) => $"{name}@test.ch";

    private string Datei => Path.Combine(_ordner, "konten.json");
    private Accounts Oeffne() => new(Datei, rounds: 10, now: () => _jetzt);
    public void Dispose() => Directory.Delete(_ordner, recursive: true);

    private static async Task<string> Konto(Accounts k, string name)
    {
        var (ergebnis, schein) = await k.RegisterAsync(k.CreateInvite(name), Mail(name), PASSWORT, name);
        Assert.Equal(AccountResult.Ok, ergebnis);
        return schein;
    }

    [Fact]
    public async Task Ein_Key_gilt_genau_einmal_und_nur_vierzehn_Tage()
    {
        var k = Oeffne();
        Assert.Equal(AccountResult.BadKey, (await k.RegisterAsync("AAAA-BBBB-CCCC-DDDD", Mail("Joe"), PASSWORT, "Joe")).Result);
        Assert.Equal(AccountResult.BadKey, (await k.RegisterAsync(null, Mail("Joe"), PASSWORT, "Joe")).Result);
        string key = k.CreateInvite("Joe");
        Assert.Equal(AccountResult.Ok, (await k.RegisterAsync(key.ToLowerInvariant().Replace("-", " "), Mail("Joe"), PASSWORT, "Joe")).Result);   // abgetippt
        Assert.Equal(AccountResult.BadKey, (await k.RegisterAsync(key, Mail("Anna"), PASSWORT, "Anna")).Result);
        Assert.Equal("Joe", k.Invites.Single().UsedBy);

        string alt = k.CreateInvite("Anna"), zurueck = k.CreateInvite("Ben");
        Assert.True(k.RevokeInvite(k.Invites.Single(i => i.For == "Ben").Id));
        Assert.Equal(AccountResult.BadKey, (await k.RegisterAsync(zurueck, Mail("Ben"), PASSWORT, "Ben")).Result);
        _jetzt += Accounts.InviteLifetime;
        Assert.Equal(AccountResult.BadKey, (await k.RegisterAsync(alt, Mail("Anna"), PASSWORT, "Anna")).Result);
    }

    [Fact]
    public async Task Zwei_zugleich_mit_demselben_Key_ergeben_ein_Konto()
    {
        var k = Oeffne();
        string key = k.CreateInvite("wer zuerst kommt");
        var alle = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => k.RegisterAsync(key, Mail($"Spieler{i}"), PASSWORT, $"Spieler{i}")));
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
            Assert.Equal(AccountResult.BadName, (await k.RegisterAsync(key, "anna@test.ch", PASSWORT, name)).Result);
        foreach (string mail in new[] { "", "anna", "anna@", "@test.ch", "anna@test", "an na@test.ch", "a@b@test.ch", new string('x', 300) + "@test.ch" })
            Assert.Equal(AccountResult.BadEmail, (await k.RegisterAsync(key, mail, PASSWORT, "Anna")).Result);
        Assert.Equal(AccountResult.BadPassword, (await k.RegisterAsync(key, Mail("Anna"), "kurz", "Anna")).Result);
        Assert.Equal(AccountResult.NameTaken, (await k.RegisterAsync(key, Mail("Anna"), PASSWORT, "JOE")).Result);
        Assert.Equal(AccountResult.EmailTaken, (await k.RegisterAsync(key, Mail("JOE"), PASSWORT, "Anna")).Result);
        Assert.Equal(AccountResult.Ok, (await k.RegisterAsync(key, Mail("Anna"), PASSWORT, "Anna")).Result);
    }

    [Fact]
    public async Task Die_Adresse_sagt_ob_es_ein_Konto_gibt()
    {
        var k = Oeffne();
        await Konto(k, "Joe");
        string key = k.CreateInvite("Anna");
        Assert.Equal((AccountResult.Ok, true), k.Look(" JOE@test.ch ", null));
        Assert.Equal((AccountResult.Ok, false), k.Look("anna@test.ch", null));
        Assert.Equal((AccountResult.Ok, false), k.Look("anna@test.ch", key));
        Assert.Equal((AccountResult.BadKey, false), k.Look("anna@test.ch", "AAAA-BBBB-CCCC-DDDD"));
        Assert.Equal((AccountResult.BadEmail, false), k.Look("anna", null));
    }

    [Fact]
    public async Task Anmelden_geht_nur_mit_dem_richtigen_Passwort_und_wird_gebremst()
    {
        var k = Oeffne();
        await Konto(k, "Joe");
        var (gut, schein) = await k.LoginAsync(Mail("joe"), PASSWORT);
        Assert.Equal((AccountResult.Ok, "Joe"), (gut, k.NameOf(schein)));
        Assert.Equal(AccountResult.WrongLogin, (await k.LoginAsync(Mail("Niemand"), PASSWORT)).Result);
        for (int i = 0; i < 5; i++)
            Assert.Equal(AccountResult.WrongLogin, (await k.LoginAsync(Mail("Joe"), "falsches Passwort")).Result);
        Assert.Equal(AccountResult.TooMany, (await k.LoginAsync(Mail("Joe"), PASSWORT)).Result);
        Assert.Equal("Joe", k.NameOf(schein));   // wer schon angemeldet ist, merkt davon nichts
        _jetzt += Accounts.Pause;
        Assert.Equal(AccountResult.Ok, (await k.LoginAsync(Mail("Joe"), PASSWORT)).Result);
    }

    [Fact]
    public async Task Sperre_neues_Passwort_Abmelden_und_Ablauf_entwerten_den_Schein()
    {
        var k = Oeffne();
        string schein = await Konto(k, "Joe"), anna = await Konto(k, "Anna");
        Assert.True(k.SetLocked("joe", true));
        Assert.Null(k.NameOf(schein));
        Assert.Equal(AccountResult.WrongLogin, (await k.LoginAsync(Mail("Joe"), PASSWORT)).Result);
        Assert.Equal("Anna", k.NameOf(anna));
        k.SetLocked("Joe", false);
        Assert.Null(k.NameOf(schein));   // der alte Schein lebt nicht wieder auf

        schein = (await k.LoginAsync(Mail("Joe"), PASSWORT)).Ticket;
        Assert.Equal(AccountResult.Ok, await k.SetPasswordAsync("Joe", "ein neues Passwort"));
        Assert.Null(k.NameOf(schein));
        Assert.Equal(AccountResult.WrongLogin, (await k.LoginAsync(Mail("Joe"), PASSWORT)).Result);
        Assert.Equal(AccountResult.Ok, (await k.LoginAsync(Mail("Joe"), "ein neues Passwort")).Result);

        k.Logout(anna);
        Assert.Null(k.NameOf(anna));
        anna = (await k.LoginAsync(Mail("Anna"), PASSWORT)).Ticket;
        _jetzt += Accounts.TicketLifetime;
        Assert.Null(k.NameOf(anna));
        Assert.Null(k.NameOf(null));
    }

    [Fact]
    public async Task Ein_geloeschtes_Konto_hinterlaesst_nichts()
    {
        var k = Oeffne();
        string joe = await Konto(k, "Joe"), anna = await Konto(k, "Anna");
        Assert.False(k.Delete("Niemand"));
        Assert.True(k.Delete("joe"));
        Assert.Null(k.NameOf(joe));
        Assert.Equal("Anna", k.NameOf(anna));
        Assert.Equal(AccountResult.WrongLogin, (await k.LoginAsync(Mail("Joe"), PASSWORT)).Result);
        Assert.DoesNotContain("Joe", File.ReadAllText(Datei));
        await Konto(Oeffne(), "Joe");   // Name und Adresse sind wieder frei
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
        Assert.Equal(AccountResult.Ok, (await neu.LoginAsync(Mail("Joe"), PASSWORT)).Result);
        Assert.Equal(AccountResult.Ok, (await neu.RegisterAsync(offen, Mail("Anna"), PASSWORT, "Anna")).Result);
    }
}
