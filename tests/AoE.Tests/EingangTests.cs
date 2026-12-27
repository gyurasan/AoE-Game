using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using AgeOfEvolutions.Gate;
using AgeOfEvolutions.Net;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AoE.Tests;

/// <summary>Die Adressen des Anmeldedienstes, über echtes HTTP: der öffentliche Port und der innere für Traefik.</summary>
public sealed class EingangTests : IAsyncLifetime
{
    private const string PASSWORT = "ein langes Passwort", GEHEIMNIS = "0123456789abcdef0123456789abcdef";
    private readonly string _ordner = Directory.CreateTempSubdirectory("aoe-eingang").FullName;
    private readonly HttpClient _http = new();
    private readonly int _aussen = FreierPort(), _innen = FreierPort();
    private Accounts _konten = null!;
    private WebApplication _app = null!;

    private static int FreierPort()
    {
        using var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        return ((IPEndPoint)l.LocalEndpoint).Port;
    }

    public Task InitializeAsync()
    {
        _konten = new Accounts(Path.Combine(_ordner, "konten.json"), rounds: 10);
        _app = GateApp.Build(new GateOptions { PublicPort = _aussen, InternalPort = _innen, AdminPort = ZuschauerTests.FreierPort(), Secret = GEHEIMNIS }, _konten);
        return _app.StartAsync();
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _app.DisposeAsync();
        Directory.Delete(_ordner, recursive: true);
    }

    private Task<HttpResponseMessage> Schick(string pfad, object inhalt) => _http.PostAsJsonAsync($"http://localhost:{_aussen}{pfad}", inhalt);

    private Task<HttpResponseMessage> Frage(int port, string? schein)
    {
        var frage = new HttpRequestMessage(HttpMethod.Get, $"http://localhost:{port}/internal/auth");
        if (schein != null)
            frage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", schein);
        return _http.SendAsync(frage);
    }

    [Fact]
    public async Task Mit_Key_registrieren_dann_laesst_Traefik_herein()
    {
        var antwort = await Schick("/api/register", new { key = _konten.CreateInvite("Jörg"), email = "joerg@test.ch", name = "Jörg", password = PASSWORT });
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var schein = (await antwort.Content.ReadFromJsonAsync<SignedIn>())!;
        Assert.Equal("Jörg", schein.Name);

        var erlaubt = await Frage(_innen, schein.Ticket);
        Assert.Equal(HttpStatusCode.OK, erlaubt.StatusCode);
        Assert.Equal("Jörg", Uri.UnescapeDataString(erlaubt.Headers.GetValues(Protocol.USER_HEADER).Single()));
        Assert.Equal(GEHEIMNIS, erlaubt.Headers.GetValues(Protocol.SECRET_HEADER).Single());

        var weg = new HttpRequestMessage(HttpMethod.Post, $"http://localhost:{_aussen}/api/logout");
        weg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", schein.Ticket);
        Assert.Equal(HttpStatusCode.NoContent, (await _http.SendAsync(weg)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Frage(_innen, schein.Ticket)).StatusCode);

        antwort = await Schick("/api/login", new { email = "joerg@test.ch", password = PASSWORT });
        Assert.Equal(HttpStatusCode.OK, (await Frage(_innen, (await antwort.Content.ReadFromJsonAsync<SignedIn>())!.Ticket)).StatusCode);
    }

    [Fact]
    public async Task Vor_dem_Anmelden_sagt_er_ob_es_das_Konto_gibt()
    {
        string key = _konten.CreateInvite("Joe");
        Assert.False((await (await Schick("/api/check", new { email = "joe@test.ch", key })).Content.ReadFromJsonAsync<AccountCheck>())!.Known);
        await _konten.RegisterAsync(key, "joe@test.ch", PASSWORT, "Joe");
        Assert.True((await (await Schick("/api/check", new { email = "joe@test.ch" })).Content.ReadFromJsonAsync<AccountCheck>())!.Known);
        Assert.Contains("\"BadKey\"", await (await Schick("/api/check", new { email = "anna@test.ch", key })).Content.ReadAsStringAsync());
        Assert.Contains("\"BadEmail\"", await (await Schick("/api/check", new { email = "anna" })).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Ohne_gueltigen_Schein_gibt_es_weder_Zugang_noch_Geheimnis()
    {
        foreach (string? schein in new[] { null, "", "falsch", new string('A', 64) })
        {
            var antwort = await Frage(_innen, schein);
            Assert.Equal(HttpStatusCode.Unauthorized, antwort.StatusCode);
            Assert.False(antwort.Headers.Contains(Protocol.SECRET_HEADER));
        }
        // Von außen ist die Prüfung auch für Angemeldete nicht da: Ihre Antwort enthält das Geheimnis
        var (_, gut) = await _konten.RegisterAsync(_konten.CreateInvite("Joe"), KontenTests.Mail("Joe"), PASSWORT, "Joe");
        var aussen = await Frage(_aussen, gut);
        Assert.Equal(HttpStatusCode.NotFound, aussen.StatusCode);
        Assert.False(aussen.Headers.Contains(Protocol.SECRET_HEADER));
    }

    [Fact]
    public async Task Ablehnungen_nennen_den_Grund_und_Unsinn_wird_abgewiesen()
    {
        var antwort = await Schick("/api/register", new { key = "AAAA-AAAA-AAAA-AAAA", name = "Joe", password = PASSWORT });
        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        Assert.Contains("\"BadKey\"", await antwort.Content.ReadAsStringAsync());
        antwort = await Schick("/api/login", new { email = "joe@test.ch", password = PASSWORT });
        Assert.Equal(HttpStatusCode.Unauthorized, antwort.StatusCode);
        Assert.Contains("\"WrongLogin\"", await antwort.Content.ReadAsStringAsync());

        foreach (string unsinn in new[] { "", "{", "null", "[1]", "{\"name\":\"" + new string('x', 5000) + "\"}" })
            Assert.Equal(HttpStatusCode.BadRequest, (await _http.PostAsync($"http://localhost:{_aussen}/api/login", new StringContent(unsinn, Encoding.UTF8, "application/json"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.PostAsync($"http://localhost:{_aussen}/api/login", new StringContent("name=Joe"))).StatusCode);
    }

    [Fact]
    public void Ohne_langes_Geheimnis_startet_der_Dienst_nicht()
    {
        Assert.Throws<InvalidOperationException>(() => GateOptions.FromEnvironment(_ => null));
        Assert.Throws<InvalidOperationException>(() => GateOptions.FromEnvironment(n => n == "GATE_SECRET" ? "kurz" : null));
        Assert.Equal(GEHEIMNIS, GateOptions.FromEnvironment(n => n == "GATE_SECRET" ? GEHEIMNIS : null).Secret);
    }
}
