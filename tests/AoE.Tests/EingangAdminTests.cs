using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AgeOfEvolutions.Gate;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Server;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AoE.Tests;

/// <summary>Keys und Konten verwalten: auf der Admin-Seite des Spielservers, der sich beim Anmeldedienst mit dem Geheimnis ausweist.</summary>
public sealed class EingangAdminTests : IAsyncLifetime
{
    private const string PASSWORT = "ein langes Passwort", ADMIN = "das Admin-Passwort", GEHEIMNIS = "0123456789abcdef0123456789abcdef";
    private readonly string _ordner = Directory.CreateTempSubdirectory("aoe-admin").FullName;
    private readonly HttpClient _http = new();
    private readonly int _aussen = ZuschauerTests.FreierPort(), _innen = ZuschauerTests.FreierPort(), _admin = ZuschauerTests.FreierPort(),
        _daheim = ZuschauerTests.FreierPort();
    private Accounts _konten = null!;
    private WebApplication _app = null!, _server = null!;

    public async Task InitializeAsync()
    {
        _konten = new Accounts(Path.Combine(_ordner, "konten.json"), rounds: 10);
        // Ein Spielserver, den es nicht gibt: Sperren muss trotzdem gehen und ihn nennen
        _app = GateApp.Build(new GateOptions
        {
            PublicPort = _aussen, InternalPort = _innen, AdminPort = _admin, Secret = GEHEIMNIS,
            Servers = GameServers.Parse($"s1=http://127.0.0.1:{ZuschauerTests.FreierPort()}"),
        }, _konten);
        _server = ServerApp.Build(new ServerOptions
        {
            HttpPort = _daheim, AdminPassword = ADMIN, GateSecret = GEHEIMNIS, AccountsUrl = new Uri($"http://localhost:{_admin}"),
        }, []);
        await _app.StartAsync();
        await _server.StartAsync();
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _server.DisposeAsync();
        await _app.DisposeAsync();
        Directory.Delete(_ordner, recursive: true);
    }

    private Task<HttpResponseMessage> Schick(string pfad, object inhalt) => _http.PostAsJsonAsync($"http://localhost:{_daheim}/api/admin{pfad}", inhalt);

    private async Task<HttpStatusCode> Hole(int port) => (await _http.GetAsync($"http://localhost:{port}/api/admin/accounts")).StatusCode;

    private async Task<JsonElement> Stand() => await _http.GetFromJsonAsync<JsonElement>($"http://localhost:{_daheim}/api/admin/accounts");

    [Fact]
    public async Task Ohne_Anmeldung_gibt_es_nichts_und_Abmelden_wirkt()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await Hole(_daheim));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Schick("/invites", new { @for = "Joe" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Schick("/login", new { password = "falsch" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Schick("/login", new { password = ADMIN })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, await Hole(_daheim));
        // Ein fremdes Formular kann nur Text schicken
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.PostAsync($"http://localhost:{_daheim}/api/admin/invites", new StringContent("{\"for\":\"Joe\"}"))).StatusCode);
        await Schick("/logout", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, await Hole(_daheim));
        Assert.Empty(_konten.Invites);
    }

    [Fact]
    public async Task Der_Anmeldedienst_laesst_nur_Spielserver_an_die_Konten()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await Hole(_admin));
        _http.DefaultRequestHeaders.Add(Protocol.SECRET_HEADER, "falsch");
        Assert.Equal(HttpStatusCode.Unauthorized, await Hole(_admin));
        _http.DefaultRequestHeaders.Remove(Protocol.SECRET_HEADER);
        _http.DefaultRequestHeaders.Add(Protocol.SECRET_HEADER, GEHEIMNIS);
        Assert.Equal(HttpStatusCode.OK, await Hole(_admin));
        // Auf den anderen Ports hilft auch das Geheimnis nicht
        Assert.Equal(HttpStatusCode.NotFound, await Hole(_aussen));
        Assert.Equal(HttpStatusCode.NotFound, await Hole(_innen));
    }

    [Fact]
    public async Task Die_Sicherung_bekommt_nur_wer_das_Geheimnis_kennt_und_sie_laesst_sich_oeffnen()
    {
        await _konten.RegisterAsync(_konten.CreateInvite("Joe"), KontenTests.Mail("Joe"), PASSWORT, "Joe");
        string adresse = $"http://localhost:{_admin}/api/admin/backup";
        Assert.Equal(HttpStatusCode.Unauthorized, (await _http.GetAsync(adresse)).StatusCode);
        await Schick("/login", new { password = ADMIN });
        Assert.NotEqual(HttpStatusCode.OK, (await _http.GetAsync($"http://localhost:{_daheim}/api/admin/backup")).StatusCode);

        _http.DefaultRequestHeaders.Add(Protocol.SECRET_HEADER, GEHEIMNIS);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"http://localhost:{_aussen}/api/admin/backup")).StatusCode);
        string kopie = Path.Combine(_ordner, "kopie.json");
        await File.WriteAllBytesAsync(kopie, await _http.GetByteArrayAsync(adresse));
        Assert.Equal(AccountResult.Ok, (await new Accounts(kopie, rounds: 10).LoginAsync(KontenTests.Mail("Joe"), PASSWORT)).Result);
    }

    [Fact]
    public async Task Antwortet_der_Anmeldedienst_nicht_bleibt_der_Admin_angemeldet()
    {
        await Schick("/login", new { password = ADMIN });
        await _app.StopAsync();
        Assert.Equal(HttpStatusCode.BadGateway, await Hole(_daheim));
        Assert.Equal(HttpStatusCode.NoContent, (await _http.GetAsync($"http://localhost:{_daheim}/api/admin/me")).StatusCode);
    }

    [Fact]
    public async Task Key_anlegen_Konto_sperren_und_Passwort_neu_setzen()
    {
        await Schick("/login", new { password = ADMIN });
        Assert.Equal(HttpStatusCode.BadRequest, (await Schick("/invites", new { @for = " " })).StatusCode);
        string key = (await (await Schick("/invites", new { @for = "Joe" })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("key").GetString()!;
        await Schick("/invites", new { @for = "Falsch" });
        var offen = (await Stand()).GetProperty("invites").EnumerateArray().Single(i => i.GetProperty("for").GetString() == "Falsch");
        Assert.False(offen.GetProperty("expired").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, (await Schick("/invites/revoke", new { id = offen.GetProperty("id").GetString() })).StatusCode);

        var (ergebnis, schein) = await _konten.RegisterAsync(key, KontenTests.Mail("Joe"), PASSWORT, "Joe");
        Assert.Equal(AccountResult.Ok, ergebnis);
        var stand = await Stand();
        Assert.Equal(0, stand.GetProperty("invites").GetArrayLength());
        Assert.Equal("s1", stand.GetProperty("down")[0].GetString());
        Assert.Equal("Joe", stand.GetProperty("accounts")[0].GetProperty("name").GetString());
        Assert.DoesNotContain("alt", stand.GetProperty("accounts")[0].EnumerateObject().Select(p => p.Name.ToLowerInvariant()));
        Assert.Equal("Joe@test.ch", stand.GetProperty("accounts")[0].GetProperty("email").GetString());
        Assert.Equal("password", stand.GetProperty("accounts")[0].GetProperty("logins")[0].GetString());
        Assert.Equal(5, stand.GetProperty("accounts")[0].EnumerateObject().Count());   // weder Prüfsumme noch Salz

        var gesperrt = await (await Schick("/accounts/lock", new { name = "Joe", locked = true })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("s1", gesperrt.GetProperty("missed")[0].GetString());
        Assert.Null(_konten.NameOf(schein));
        Assert.Equal(HttpStatusCode.OK, (await Schick("/accounts/lock", new { name = "Joe", locked = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Schick("/accounts/lock", new { name = "Niemand", locked = true })).StatusCode);

        string neu = (await (await Schick("/accounts/password", new { name = "Joe" })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("password").GetString()!;
        Assert.Equal(AccountResult.WrongLogin, (await _konten.LoginAsync(KontenTests.Mail("Joe"), PASSWORT)).Result);
        Assert.Equal(AccountResult.Ok, (await _konten.LoginAsync(KontenTests.Mail("Joe"), neu)).Result);
        Assert.Equal(HttpStatusCode.NotFound, (await Schick("/accounts/password", new { name = "Niemand" })).StatusCode);

        var geloescht = await (await Schick("/accounts/delete", new { name = "Joe" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("s1", geloescht.GetProperty("missed")[0].GetString());
        Assert.Empty(_konten.All);
        Assert.Equal(HttpStatusCode.NotFound, (await Schick("/accounts/delete", new { name = "Joe" })).StatusCode);
        await Schick("/logout", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, (await Schick("/accounts/delete", new { name = "Joe" })).StatusCode);
    }
}
