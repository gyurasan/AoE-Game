using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AgeOfEvolutions.Gate;
using AgeOfEvolutions.Net;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AoE.Tests;

/// <summary>Keys und Konten verwalten: nur auf dem Admin-Port, nur mit Passwort.</summary>
public sealed class EingangAdminTests : IAsyncLifetime
{
    private const string PASSWORT = "ein langes Passwort", ADMIN = "das Admin-Passwort", GEHEIMNIS = "0123456789abcdef0123456789abcdef";
    private readonly string _ordner = Directory.CreateTempSubdirectory("aoe-admin").FullName;
    private readonly HttpClient _http = new();
    private readonly int _aussen = ZuschauerTests.FreierPort(), _innen = ZuschauerTests.FreierPort(), _admin = ZuschauerTests.FreierPort();
    private Accounts _konten = null!;
    private WebApplication _app = null!;

    public Task InitializeAsync()
    {
        File.WriteAllText(Path.Combine(_ordner, "konten.html"), "<p>Seite</p>");
        _konten = new Accounts(Path.Combine(_ordner, "konten.json"), rounds: 10);
        // Ein Spielserver, den es nicht gibt: Sperren muss trotzdem gehen und ihn nennen
        _app = GateApp.Build(new GateOptions
        {
            PublicPort = _aussen, InternalPort = _innen, AdminPort = _admin, AdminPassword = ADMIN, Secret = GEHEIMNIS,
            Servers = GameServers.Parse($"s1=http://127.0.0.1:{ZuschauerTests.FreierPort()}"),
        }, _konten, _ordner);
        return _app.StartAsync();
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _app.DisposeAsync();
        Directory.Delete(_ordner, recursive: true);
    }

    private Task<HttpResponseMessage> Schick(string pfad, object inhalt, int? port = null) => _http.PostAsJsonAsync($"http://localhost:{port ?? _admin}/api/admin{pfad}", inhalt);

    private async Task<JsonElement> Stand() => await _http.GetFromJsonAsync<JsonElement>($"http://localhost:{_admin}/api/admin/accounts");

    [Fact]
    public async Task Ohne_Anmeldung_und_auf_anderen_Ports_gibt_es_nichts()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _http.GetAsync($"http://localhost:{_admin}/api/admin/accounts")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Schick("/invites", new { @for = "Joe" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Schick("/login", new { password = "falsch" })).StatusCode);
        Assert.Empty(_konten.Invites);
        Assert.Equal(HttpStatusCode.NoContent, (await Schick("/login", new { password = ADMIN })).StatusCode);
        foreach (int port in new[] { _aussen, _innen })
        {
            // Das Cookie gilt für den Rechner, nicht für den Port: Auch damit bleibt es dort zu
            Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"http://localhost:{port}/")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"http://localhost:{port}/konten.html")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"http://localhost:{port}/api/admin/accounts")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await Schick("/login", new { password = ADMIN }, port)).StatusCode);
        }
        Assert.Equal("<p>Seite</p>", await _http.GetStringAsync($"http://localhost:{_admin}/"));
        await Schick("/logout", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, (await _http.GetAsync($"http://localhost:{_admin}/api/admin/accounts")).StatusCode);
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

        var (ergebnis, schein) = await _konten.RegisterAsync(key, "Joe", PASSWORT);
        Assert.Equal(AccountResult.Ok, ergebnis);
        var stand = await Stand();
        Assert.Equal(0, stand.GetProperty("invites").GetArrayLength());
        Assert.Equal("s1", stand.GetProperty("down")[0].GetString());
        Assert.Equal("Joe", stand.GetProperty("accounts")[0].GetProperty("name").GetString());
        Assert.DoesNotContain("alt", stand.GetProperty("accounts")[0].EnumerateObject().Select(p => p.Name.ToLowerInvariant()));
        Assert.Equal(3, stand.GetProperty("accounts")[0].EnumerateObject().Count());   // weder Prüfsumme noch Salz

        var gesperrt = await (await Schick("/accounts/lock", new { name = "Joe", locked = true })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("s1", gesperrt.GetProperty("missed")[0].GetString());
        Assert.Null(_konten.NameOf(schein));
        Assert.Equal(HttpStatusCode.OK, (await Schick("/accounts/lock", new { name = "Joe", locked = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Schick("/accounts/lock", new { name = "Niemand", locked = true })).StatusCode);

        string neu = (await (await Schick("/accounts/password", new { name = "Joe" })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("password").GetString()!;
        Assert.Equal(AccountResult.WrongLogin, (await _konten.LoginAsync("Joe", PASSWORT)).Result);
        Assert.Equal(AccountResult.Ok, (await _konten.LoginAsync("Joe", neu)).Result);
        Assert.Equal(HttpStatusCode.NotFound, (await Schick("/accounts/password", new { name = "Niemand" })).StatusCode);
    }

    [Fact]
    public void Ein_kurzes_Admin_Passwort_wird_abgelehnt()
        => Assert.Throws<InvalidOperationException>(() => GateOptions.FromEnvironment(n => n switch { "GATE_SECRET" => GEHEIMNIS, "ADMIN_PASSWORD" => "kurz", _ => null }));
}