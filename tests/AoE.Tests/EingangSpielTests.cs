using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Gate;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Server;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AoE.Tests;

/// <summary>Das Spiel am Eingang im Internet: erkennen, anmelden, gemeinsame Lobby.</summary>
public sealed class EingangSpielTests : IAsyncLifetime
{
    private const string PASSWORT = "ein langes Passwort", GEHEIMNIS = "0123456789abcdef0123456789abcdef";
    private readonly string _ordner = Directory.CreateTempSubdirectory("aoe-spiel").FullName;
    private readonly int _aussen = ZuschauerTests.FreierPort(), _innen = ZuschauerTests.FreierPort(), _daheim = ZuschauerTests.FreierPort(), _tunnel = ZuschauerTests.FreierPort();
    private Accounts _konten = null!;
    private WebApplication _eingang = null!, _server = null!;

    public async Task InitializeAsync()
    {
        _server = ServerApp.Build(new ServerOptions { HttpPort = _daheim, GatePort = _tunnel, GateSecret = GEHEIMNIS }, Array.Empty<string>());
        await _server.StartAsync();
        _konten = new Accounts(Path.Combine(_ordner, "konten.json"), rounds: 10);
        _eingang = GateApp.Build(new GateOptions { PublicPort = _aussen, InternalPort = _innen, AdminPort = ZuschauerTests.FreierPort(), Secret = GEHEIMNIS, Servers = GameServers.Parse($"s1=http://127.0.0.1:{_tunnel}") }, _konten);
        await _eingang.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _eingang.DisposeAsync();
        await _server.StopAsync();
        await _server.DisposeAsync();
        Directory.Delete(_ordner, recursive: true);
    }

    private static GateClient Zu(int port) => new(new Uri($"ws://127.0.0.1:{port}/ws"));

    [Fact]
    public async Task Das_Spiel_erkennt_selbst_ob_dort_ein_Eingang_steht()
    {
        using GateClient eingang = Zu(_aussen), server = Zu(_daheim), nichts = Zu(ZuschauerTests.FreierPort());
        Assert.True(await eingang.IsGateAsync());
        Assert.False(await server.IsGateAsync());
        Assert.False(await nichts.IsGateAsync());
    }

    [Fact]
    public async Task Konto_erstellen_anmelden_Lobby_und_abmelden()
    {
        using var g = Zu(_aussen);
        Assert.Equal(AccountResult.BadKey, (await g.SignInAsync("joe@test.ch", PASSWORT, "AAAA-AAAA-AAAA-AAAA", "Joe")).Result);
        string key = _konten.CreateInvite("Joe");
        Assert.Equal(AccountResult.BadPassword, (await g.SignInAsync("joe@test.ch", "kurz", key, "Joe")).Result);
        Assert.Equal((AccountResult.Ok, new AccountCheck(false)), await g.CheckAsync("joe@test.ch", key));
        Assert.Equal((AccountResult.BadEmail, null), await g.CheckAsync("joe"));
        var (neu, konto) = await g.SignInAsync("joe@test.ch", PASSWORT, key, "Joe");
        Assert.Equal((AccountResult.Ok, "Joe"), (neu, konto.Name));
        Assert.Equal((AccountResult.Ok, new AccountCheck(true)), await g.CheckAsync("joe@test.ch"));
        Assert.Equal(AccountResult.WrongLogin, (await g.SignInAsync("joe@test.ch", "falsches Passwort")).Result);

        konto = (await g.SignInAsync("JOE@test.ch", PASSWORT)).Account;
        var (lobby, abgemeldet) = await g.LobbyAsync(konto.Ticket);
        Assert.False(abgemeldet);
        Assert.Equal("s1", lobby.Best);
        Assert.Empty(lobby.Rooms);
        await g.SignOutAsync(konto.Ticket);
        Assert.Equal((null, true), await g.LobbyAsync(konto.Ticket));
    }

    [Fact]
    public async Task Ohne_Antwort_gibt_es_keinen_Absturz()
    {
        using var g = Zu(ZuschauerTests.FreierPort());
        Assert.Equal((null, null), await g.SignInAsync("joe@test.ch", PASSWORT));
        Assert.Equal((null, null), await g.CheckAsync("joe@test.ch"));
        Assert.Equal((null, false), await g.LobbyAsync("x"));
        await g.SignOutAsync("x");
    }

    [Fact]
    public async Task Unverschluesselt_ins_Internet_geht_kein_Passwort()
    {
        using var g = new GateClient(new Uri("ws://spiel.example.com/ws"));
        Assert.False(g.IsSafe);
        Assert.Equal((null, null), await g.SignInAsync("joe@test.ch", PASSWORT));
        using var sicher = new GateClient(new Uri("wss://spiel.example.com/ws"));
        Assert.True(sicher.IsSafe);
        Assert.Equal("wss://spiel.example.com/s2/ws", sicher.AddressOf("s2").ToString());
    }
}
