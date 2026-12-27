using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Gate;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Server;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AoE.Tests;

/// <summary>Zwei Spielserver hinter einem Eingang: eine Liste, und neue Spiele kommen dorthin, wo mehr Platz ist.</summary>
public sealed class GemeinsameLobbyTests : IAsyncLifetime
{
    private const string GEHEIMNIS = "0123456789abcdef0123456789abcdef";
    private static readonly JsonSerializerOptions Lesen = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly string _ordner = Directory.CreateTempSubdirectory("aoe-lobby").FullName;
    private readonly HttpClient _http = new();
    private readonly int[] _daheim = { ZuschauerTests.FreierPort(), ZuschauerTests.FreierPort() }, _tunnel = { ZuschauerTests.FreierPort(), ZuschauerTests.FreierPort() };
    private readonly int _aussen = ZuschauerTests.FreierPort(), _innen = ZuschauerTests.FreierPort();
    private readonly WebApplication?[] _server = new WebApplication?[2];
    private WebApplication _eingang = null!;
    private Accounts _konten = null!;

    public async Task InitializeAsync()
    {
        for (int i = 0; i < 2; i++)
        {
            var app = ServerApp.Build(new ServerOptions { HttpPort = _daheim[i], GatePort = _tunnel[i], GateSecret = GEHEIMNIS, MaxRooms = 2 }, Array.Empty<string>());
            await app.StartAsync();
            _server[i] = app;
        }
        _konten = new Accounts(Path.Combine(_ordner, "konten.json"), rounds: 10);
        _eingang = GateApp.Build(new GateOptions
        {
            PublicPort = _aussen, InternalPort = _innen, AdminPort = ZuschauerTests.FreierPort(), Secret = GEHEIMNIS,
            Servers = GameServers.Parse($"s1=http://127.0.0.1:{_tunnel[0]}, s2=http://127.0.0.1:{_tunnel[1]}/"),
        }, _konten);
        await _eingang.StartAsync();
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _eingang.DisposeAsync();
        for (int i = 0; i < 2; i++)
            await Stoppe(i);
        Directory.Delete(_ordner, recursive: true);
    }

    private async Task Stoppe(int i)
    {
        if (_server[i] is not { } app) return;
        _server[i] = null;
        await app.StopAsync();
        await app.DisposeAsync();
    }

    private async Task<HttpResponseMessage> Frage(string? schein)
    {
        var frage = new HttpRequestMessage(HttpMethod.Get, $"http://127.0.0.1:{_aussen}/api/lobby");
        if (schein != null)
            frage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", schein);
        return await _http.SendAsync(frage);
    }

    private async Task<SharedLobby> Lobby(string schein, Func<SharedLobby, bool> bis)
    {
        for (var ende = DateTime.UtcNow.AddSeconds(20); ; await Task.Delay(200))
        {
            var antwort = await Frage(schein);
            Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
            var lobby = (await antwort.Content.ReadFromJsonAsync<SharedLobby>(Lesen))!;
            if (bis(lobby)) return lobby;
            Assert.True(DateTime.UtcNow < ende, JsonSerializer.Serialize(lobby));
        }
    }

    private async Task<OnlineClient> LegeAn(int server, string name)
    {
        var c = new OnlineClient(new Uri($"ws://127.0.0.1:{_daheim[server]}/ws"), name);
        async Task Bis(OnlineState stand)
        {
            for (var ende = DateTime.UtcNow.AddSeconds(20); c.State != stand; await Task.Delay(15))
            {
                Assert.True(DateTime.UtcNow < ende, $"{c.State}, {c.Message}");
                c.Advance(0.016f);
            }
        }
        await Bis(OnlineState.Lobby);
        c.Create(new RoomDraft($"Spiel von {name}", MapStyle.Europa, MapSize.Standard, new AgeOfEvolutionsSettings()).ToSettings());
        await Bis(OnlineState.Room);
        return c;
    }

    [Fact]
    public async Task Eine_Liste_fuer_beide_und_neue_Spiele_wo_mehr_Platz_ist()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Frage(null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Frage(new string('A', 64))).StatusCode);
        var (_, schein) = await _konten.RegisterAsync(_konten.CreateInvite("Joe"), "joe@test.ch", "ein langes Passwort", "Joe");
        Assert.Equal("s1", (await Lobby(schein, l => l.Rooms.Length == 0)).Best);

        using var a = await LegeAn(0, "Anna");
        Assert.Equal("s2", (await Lobby(schein, l => l.Rooms.Length == 1)).Best);
        using var b = await LegeAn(1, "Ben");
        using var c = await LegeAn(1, "Cleo");
        var lobby = await Lobby(schein, l => l.Rooms.Length == 3);
        Assert.Equal("s1", lobby.Best);
        Assert.Equal(new[] { "s1 Spiel von Anna", "s2 Spiel von Ben", "s2 Spiel von Cleo" }, lobby.Rooms.Select(r => $"{r.Server} {r.Room.Name}"));
        Assert.All(lobby.Rooms, r => Assert.Equal(RoomState.Open, r.Room.State));

        using var d = await LegeAn(0, "Dora");
        Assert.Null((await Lobby(schein, l => l.Rooms.Length == 4)).Best);   // beide voll

        // Fällt ein Raspi aus, spielt man auf dem anderen weiter
        await Stoppe(1);
        lobby = await Lobby(schein, l => l.Down.Length > 0);
        Assert.Equal(new[] { "s2" }, lobby.Down);
        Assert.All(lobby.Rooms, r => Assert.Equal("s1", r.Server));
    }

    [Fact]
    public async Task Eine_Sperre_erreicht_alle_Server_die_da_sind()
    {
        var alle = (GameServers)_eingang.Services.GetService(typeof(GameServers))!;
        Assert.Empty(await alle.KickAsync("Jörg"));
        await Stoppe(0);
        Assert.Equal(new[] { "s1" }, await alle.KickAsync("Jörg"));
    }

    [Fact]
    public void Rechenzeit_zaehlt_wenn_sie_knapper_ist_als_die_Raeume()
    {
        var raum = new RoomSummary(1, "x", RoomState.Running, 0, 0, 2, 2, 0);
        ServerView Sicht(int raeume, double last) => new(Enumerable.Repeat(raum, raeume).ToArray(), 6, last);
        Assert.Equal("s2", GameServers.Best(new[] { ("s1", Sicht(1, 0.9)), ("s2", Sicht(3, 0.2)) }));
        Assert.Equal("s1", GameServers.Best(new[] { ("s1", Sicht(1, 0.1)), ("s2", Sicht(3, 0.1)) }));
        Assert.Equal("s2", GameServers.Best(new[] { ("s1", Sicht(6, 0.1)), ("s2", Sicht(5, 0.9)) }));
        Assert.Null(GameServers.Best(Array.Empty<(string, ServerView)>()));
    }

    [Theory]
    [InlineData("s1")]
    [InlineData("s1=")]
    [InlineData("=http://a")]
    [InlineData("S 1=http://a")]
    [InlineData("s1=ftp://a")]
    [InlineData("s1=http://a,s1=http://b")]
    public void Unlesbare_Server_verhindern_den_Start(string text) => Assert.Throws<InvalidOperationException>(() => GameServers.Parse(text));
}