using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Server;
using Xunit;

namespace AoE.Tests;

/// <summary>Anmeldung des Admins und die Übersicht laufender Spiele, über echtes HTTP.</summary>
public class AdminTests : IAsyncLifetime
{
    private static readonly int Port = FreierPort();
    private Microsoft.AspNetCore.Builder.WebApplication _app = null!;
    private readonly HttpClient _http = new(new HttpClientHandler { CookieContainer = new CookieContainer() }) { BaseAddress = new Uri($"http://127.0.0.1:{Port}") };

    private static int FreierPort()
    {
        using var l = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        l.Start();
        return ((IPEndPoint)l.LocalEndpoint).Port;
    }

    public Task InitializeAsync() => Starte(new ServerOptions { HttpPort = Port, AdminPassword = "geheim" });

    private Task Starte(ServerOptions o)
    {
        _app = ServerApp.Build(o, Array.Empty<string>());
        return _app.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
        _http.Dispose();
    }

    private async Task<HttpStatusCode> Melde(string? passwort) => (await _http.PostAsJsonAsync("/api/admin/login", new AdminLogin(passwort))).StatusCode;
    private async Task<HttpStatusCode> Hole(string adresse) => (await _http.GetAsync(adresse)).StatusCode;

    private async Task<WebSocketConnection> Verbinde(string name)
    {
        var c = await WebSocketConnection.ConnectAsync(new Uri($"ws://127.0.0.1:{Port}{Protocol.PATH}"), CancellationToken.None);
        c.Send(Json.Write(MessageType.Hello, new Hello(Protocol.VERSION, name)));
        return c;
    }

    private static async Task<byte[]> Warte(WebSocketConnection c, MessageType art)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        while (await c.ReceiveAsync(frist.Token) is { } m)
            if (m[0] == (byte)art) return m;
        throw new InvalidOperationException("Verbindung zu Ende");
    }

    private static RoomSettings Raum(int offen, int ki) => new("Test", 0, 0, 1, 200, 0, 100, 100, 100,
        Enumerable.Range(0, 8).Select(i => new Slot(i < offen ? SlotKind.Open : i < offen + ki ? SlotKind.Ai : SlotKind.Closed)).ToArray());

    [Fact]
    public async Task Ohne_Anmeldung_gibt_es_nichts_und_Abmelden_wirkt()
    {
        foreach (string adresse in new[] { "games/1", "games/1/terrain", "games/1/history", "me" })
            Assert.Equal(HttpStatusCode.Unauthorized, await Hole("/api/admin/" + adresse));
        Assert.Equal(HttpStatusCode.Unauthorized, await Melde("falsch"));
        Assert.Equal(HttpStatusCode.Unauthorized, await Melde(null));
        Assert.Equal(HttpStatusCode.Unauthorized, await Hole("/api/admin/games/1"));
        // Ein fremdes Formular kann nur Text schicken
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.PostAsync("/api/admin/login", new StringContent("{\"password\":\"geheim\"}"))).StatusCode);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, await Melde(new string('x', 5000)));

        var antwort = await _http.PostAsJsonAsync("/api/admin/login", new AdminLogin("geheim"));
        Assert.Equal(HttpStatusCode.NoContent, antwort.StatusCode);
        string cookie = Assert.Single(antwort.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Equal(HttpStatusCode.NotFound, await Hole("/api/admin/games/1"));

        string schluessel = antwort.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        Assert.Equal(HttpStatusCode.NoContent, (await _http.PostAsync("/api/admin/logout", null)).StatusCode);
        // Auch das alte Cookie selbst gilt nicht mehr
        using var alt = new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = _http.BaseAddress };
        alt.DefaultRequestHeaders.Add("Cookie", schluessel);
        Assert.Equal(HttpStatusCode.Unauthorized, (await alt.GetAsync("/api/admin/games/1")).StatusCode);
    }

    private async Task<HttpStatusCode> Beende(int raum) => (await _http.PostAsync($"/api/admin/games/{raum}/end", null)).StatusCode;

    [Fact]
    public async Task Nur_der_Admin_beendet_Spiele_und_alle_erfahren_es()
    {
        await using var c = await Verbinde("Gast");
        c.Send(Json.Write(MessageType.CreateRoom, new CreateRoom(Raum(0, 2))));
        int raum = Json.Read<CurrentRoom>(await Warte(c, MessageType.Room)).Room!.Id;
        c.Send(Json.Write(MessageType.StartGame, new StartGame()));
        await Warte(c, MessageType.Snapshot);

        Assert.Equal(HttpStatusCode.Unauthorized, await Beende(raum));
        c.Send(Json.Write(MessageType.EndGame, new EndGame()));
        Assert.Equal("Das darf nur der Admin", Json.Read<Notice>(await Warte(c, MessageType.Notice)).Text);
        await Warte(c, MessageType.Snapshot);   // läuft weiter

        Assert.Equal(HttpStatusCode.NoContent, await Melde("geheim"));
        Assert.Equal(HttpStatusCode.NotFound, await Beende(raum + 1));
        Assert.Equal(HttpStatusCode.NoContent, await Beende(raum));
        Assert.Equal("Der Admin hat das Spiel beendet", Json.Read<Notice>(await Warte(c, MessageType.Notice)).Text);
        Assert.Null(Json.Read<GameOver>(await Warte(c, MessageType.GameOver)).Winner);
        while (Json.Read<CurrentRoom>(await Warte(c, MessageType.Room)).Room!.State != RoomState.Ended) { }
        Assert.Equal(HttpStatusCode.NotFound, await Beende(raum));   // schon beendet

        // Einen Raum, der noch wartet, schließt es ganz
        await using var d = await Verbinde("Zweiter");
        d.Send(Json.Write(MessageType.CreateRoom, new CreateRoom(Raum(1, 1))));
        int offen = Json.Read<CurrentRoom>(await Warte(d, MessageType.Room)).Room!.Id;
        Assert.Equal(HttpStatusCode.NoContent, await Beende(offen));
        Assert.Null(Json.Read<CurrentRoom>(await Warte(d, MessageType.Room)).Room);
    }

    [Fact]
    public async Task Ohne_eingerichtetes_Passwort_gibt_es_keinen_Admin()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
        await Starte(new ServerOptions { HttpPort = Port });
        Assert.Equal(HttpStatusCode.NotFound, await Melde(""));
        Assert.Equal(HttpStatusCode.Unauthorized, await Hole("/api/admin/games/1"));
        Assert.Equal(AdminAccess.Result.Wrong, new AdminAccess(new ServerOptions()).Login("", out _));
    }

    [Fact]
    public void Durchprobieren_wird_gebremst()
    {
        var access = new AdminAccess(new ServerOptions { AdminPassword = "geheim" });
        for (int i = 0; i < 10; i++)
            Assert.Equal(AdminAccess.Result.Wrong, access.Login("x" + i, out _));
        Assert.Equal(AdminAccess.Result.TooMany, access.Login("geheim", out string key));
        Assert.False(access.Knows(key));
    }

    [Fact]
    public async Task Die_Uebersicht_zeigt_alle_Spieler_und_die_ganze_Karte()
    {
        await using var c = await Verbinde("Anna");
        c.Send(Json.Write(MessageType.CreateRoom, new CreateRoom(Raum(offen: 1, ki: 2))));
        await Warte(c, MessageType.Room);
        c.Send(Json.Write(MessageType.StartGame, new StartGame()));
        c.Send(Json.Write(MessageType.Loaded, new Loaded()));
        await Warte(c, MessageType.Snapshot);
        int id = (await _http.GetFromJsonAsync<JsonElement>("/api/status")).GetProperty("rooms")[0].GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.Unauthorized, await Hole($"/api/admin/games/{id}"));

        await Melde("geheim");
        var o = (await _http.GetFromJsonAsync<GameOverview>($"/api/admin/games/{id}"))!;
        Assert.Equal(new[] { "Anna", "KI 2", "KI 3" }, o.Players.Select(p => p.Name));
        Assert.Equal(new int?[] { null, 1, 1 }, o.Players.Select(p => p.AiLevel));
        Assert.Equal(3, o.Players.Select(p => p.Colour).Distinct().Count());
        Assert.All(o.Players, p =>
        {
            Assert.Matches("^#[0-9a-f]{6}$", p.Colour);
            Assert.True(p.Villagers > 0 && p.Buildings == 1 && p.Food > 0 && p.PopulationLimit > 0);
            Assert.Equal(p.Population, p.Villagers + p.Soldiers + p.Monks + p.Ships);
        });
        Assert.All(o.Players, p => Assert.Equal(0, p.AgeIndex));
        Assert.Equal(new[] { 0, 1, 2 }, o.World.Buildings.Select(b => b[1]).Distinct().Order());
        Assert.Equal(new[] { 0, 1, 2 }, o.World.Units.Select(u => u[1]).Distinct().Order());
        Assert.All(o.World.Buildings, b => Assert.Equal(new Kind("Stadtzentrum", "stadtzentrum", "building"), o.World.Kinds[b[2]]));
        Assert.All(o.World.Units, u => Assert.Contains(o.World.Kinds[u[2]].Role, new[] { "villager", "soldier" }));
        Assert.Equal(o.World.Units.Length, o.World.Units.Select(u => u[0]).Distinct().Count());

        var boden = (await _http.GetFromJsonAsync<TerrainOverview>($"/api/admin/games/{id}/terrain"))!;
        Assert.Equal(boden.Width * boden.Height, boden.Tiles.Length);
        Assert.All(boden.Tiles, z => Assert.Contains(z, "0123456789fw"));
        Assert.Contains('2', boden.Tiles);
        Assert.All(o.World.Units, u => Assert.True(u[3] >= 0 && u[3] < boden.Width * 16 && u[4] >= 0 && u[4] < boden.Height * 16));

        Assert.False(o.Ended);

        await Task.Delay(1500);   // die nächste ist neu gerechnet
        Assert.True((await _http.GetFromJsonAsync<GameOverview>($"/api/admin/games/{id}"))!.GameSeconds > o.GameSeconds);
        var verlauf = (await _http.GetFromJsonAsync<JsonElement>($"/api/admin/games/{id}/history"));
        Assert.True(verlauf.GetProperty("seconds").GetArrayLength() > 0);
        Assert.Equal(3, verlauf.GetProperty("players").GetArrayLength());
        Assert.Equal(0, verlauf.GetProperty("chronicle").GetArrayLength());
    }

    [Fact]
    public async Task Seiten_laden_nichts_Fremdes_und_lassen_sich_nicht_einbetten()
    {
        foreach (string seite in new[] { "/", "/admin" })
        {
            var antwort = await _http.GetAsync(seite);
            Assert.Contains("default-src 'none'", antwort.Headers.GetValues("Content-Security-Policy").Single());
            Assert.Equal("DENY", antwort.Headers.GetValues("X-Frame-Options").Single());
            Assert.Equal("nosniff", antwort.Headers.GetValues("X-Content-Type-Options").Single());
        }
    }

    [Fact]
    public async Task Die_gebaute_Oberflaeche_wird_ausgeliefert_und_ohne_Bau_steht_da_ein_Hinweis()
    {
        var ordner = Directory.CreateTempSubdirectory("aoe-web");
        try
        {
            Directory.CreateDirectory(Path.Combine(ordner.FullName, "assets"));
            File.WriteAllText(Path.Combine(ordner.FullName, "index.html"), "<p>gebaut</p>");
            File.WriteAllText(Path.Combine(ordner.FullName, "assets", "a-1.js"), "1");
            await Neu(ordner.FullName);
            Assert.Equal("<p>gebaut</p>", await _http.GetStringAsync("/"));
            Assert.Equal("<p>gebaut</p>", await _http.GetStringAsync("/admin"));
            var skript = await _http.GetAsync("/assets/a-1.js");
            Assert.Equal("text/javascript", skript.Content.Headers.ContentType!.MediaType);
            Assert.Contains("immutable", skript.Headers.GetValues("Cache-Control").Single());
            Assert.Equal(HttpStatusCode.NotFound, await Hole("/assets/%2e%2e/%2e%2e/etc/passwd"));

            await Neu(Path.Combine(ordner.FullName, "fehlt"));
            Assert.Contains("nicht gebaut", await _http.GetStringAsync("/"));
        }
        finally
        {
            ordner.Delete(recursive: true);
        }

        async Task Neu(string wurzel)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
            _app = ServerApp.Build(new ServerOptions { HttpPort = Port }, Array.Empty<string>(), wurzel);
            await _app.StartAsync();
        }
    }
}
