using System.Net;
using System.Net.WebSockets;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Server;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AoE.Tests;

/// <summary>Der zweite Port des Spielservers: nur für Verbindungen, die der Eingang im Internet geprüft hat.</summary>
public sealed class TunnelPortTests : IAsyncLifetime
{
    private const string GEHEIMNIS = "0123456789abcdef0123456789abcdef";
    private readonly int _daheim = ZuschauerTests.FreierPort(), _tunnel = ZuschauerTests.FreierPort();
    private readonly HttpClient _http = new();
    private WebApplication _app = null!;

    public Task InitializeAsync()
    {
        _app = ServerApp.Build(new ServerOptions { HttpPort = _daheim, GatePort = _tunnel, GateSecret = GEHEIMNIS, AdminPassword = "admin" }, Array.Empty<string>());
        return _app.StartAsync();
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _app.StopAsync();
        await _app.DisposeAsync();
    }

    private async Task<HttpStatusCode> Frage(int port, string pfad, string? geheimnis, string? konto = null, HttpMethod? art = null)
    {
        var frage = new HttpRequestMessage(art ?? HttpMethod.Get, $"http://127.0.0.1:{port}{pfad}");
        if (geheimnis != null) frage.Headers.Add(Protocol.SECRET_HEADER, geheimnis);
        if (konto != null) frage.Headers.Add(Protocol.USER_HEADER, Uri.EscapeDataString(konto));
        using var antwort = await _http.SendAsync(frage);
        return antwort.StatusCode;
    }

    private async Task<(WebSocketConnection Verbindung, Welcome Gruss)> Verbinde(int port, string? konto, string name, string? key = null)
    {
        var socket = new ClientWebSocket();
        if (konto != null)
        {
            socket.Options.SetRequestHeader(Protocol.SECRET_HEADER, GEHEIMNIS);
            socket.Options.SetRequestHeader(Protocol.USER_HEADER, Uri.EscapeDataString(konto));
        }
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await socket.ConnectAsync(new Uri($"ws://127.0.0.1:{port}{Protocol.PATH}"), frist.Token);
        var v = new WebSocketConnection(socket, Protocol.MAX_SERVER_MESSAGE);
        v.Send(Json.Write(MessageType.Hello, new Hello(Protocol.VERSION, name, Key: key, Resume: key != null)));
        return (v, Json.Read<Welcome>(await Warte(v, MessageType.Welcome)));
    }

    private static async Task<byte[]> Warte(WebSocketConnection v, MessageType art)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (await v.ReceiveAsync(frist.Token) is { } m)
            if (m[0] == (byte)art)
                return m;
        throw new InvalidOperationException($"getrennt, ohne dass {art} kam");
    }

    [Fact]
    public async Task Ohne_Geheimnis_gibt_der_Tunnel_nichts_her()
    {
        foreach (string pfad in new[] { "/", "/admin", "/health", "/api/status", "/api/admin/me", "/ws", "/gate/kick" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, await Frage(_tunnel, pfad, null));
            Assert.Equal(HttpStatusCode.Unauthorized, await Frage(_tunnel, pfad, GEHEIMNIS + "x"));
        }
        // Auch mit Geheimnis bleiben Status- und Admin-Seite im Heimnetz
        foreach (string pfad in new[] { "/", "/admin", "/api/admin/me", "/API/admin/me", "/api/admin/login" })
            Assert.Equal(HttpStatusCode.NotFound, await Frage(_tunnel, pfad, GEHEIMNIS));
        Assert.Equal(HttpStatusCode.OK, await Frage(_tunnel, "/api/status", GEHEIMNIS));
        Assert.Equal(HttpStatusCode.OK, await Frage(_daheim, "/api/status", null));
        // Der Port im Heimnetz sperrt niemanden aus
        Assert.Equal(HttpStatusCode.NotFound, await Frage(_daheim, "/gate/kick", GEHEIMNIS, "Joe", HttpMethod.Post));
    }

    [Fact]
    public async Task Der_Name_kommt_vom_Konto_und_nicht_vom_Spiel()
    {
        var (a, gruss) = await Verbinde(_tunnel, "Jörg", "Jemand anders");
        await using var _ = a;
        Assert.Equal("Jörg", gruss.Name);
        // Im Heimnetz nützen die Kopfzeilen nichts
        var (b, daheim) = await Verbinde(_daheim, "Admin", "Anna");
        await using var __ = b;
        Assert.Equal("Anna", daheim.Name);
    }

    [Fact]
    public async Task Ein_fremder_Rueckkehr_Schluessel_uebernimmt_keinen_Platz()
    {
        var (joe, gruss) = await Verbinde(_tunnel, "Joe", "");
        await using var _ = joe;
        var (anna, fremd) = await Verbinde(_tunnel, "Anna", "", gruss.Key);
        await using var __ = anna;
        Assert.Equal("Anna", fremd.Name);
        Assert.NotEqual(gruss.Key, fremd.Key);
        var (wieder, selbst) = await Verbinde(_tunnel, "Joe", "", gruss.Key);
        await using var ___ = wieder;
        Assert.Equal((gruss.Name, gruss.Key), (selbst.Name, selbst.Key));
    }

    [Fact]
    public async Task Eine_Sperre_trennt_nur_dieses_Konto()
    {
        var (joe, _) = await Verbinde(_tunnel, "Joe", "");
        await using var a = joe;
        var (anna, _) = await Verbinde(_tunnel, "Anna", "");
        await using var b = anna;
        Assert.Equal(HttpStatusCode.OK, await Frage(_tunnel, "/gate/kick", GEHEIMNIS, "joe", HttpMethod.Post));
        Assert.Contains("gesperrt", Json.Read<Refused>(await Warte(joe, MessageType.Refused)).Reason);
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (await joe.ReceiveAsync(frist.Token) != null) { }
        Assert.False(frist.IsCancellationRequested);
        Assert.True(anna.IsOpen);
    }

    [Fact]
    public async Task Auch_unter_Last_erfaehrt_jeder_warum_er_getrennt_wird()
    {
        await Parallel.ForEachAsync(Enumerable.Range(0, 200), new ParallelOptions { MaxDegreeOfParallelism = 16 }, async (i, _) =>
        {
            var (v, _) = await Verbinde(_tunnel, $"Spieler{i}", "");
            await using var weg = v;
            Assert.Equal(HttpStatusCode.OK, await Frage(_tunnel, "/gate/kick", GEHEIMNIS, $"Spieler{i}", HttpMethod.Post));
            await Task.Delay(i % 5);   // liest nicht sofort, wie ein Spiel zwischen zwei Bildern
            await Warte(v, MessageType.Refused);
        });
    }

    [Fact]
    public void Ein_Tunnel_ohne_langes_Geheimnis_startet_nicht()
    {
        Assert.Throws<InvalidOperationException>(() => ServerOptions.FromEnvironment(n => n == "GATE_PORT" ? "8092" : null));
        Assert.Equal(0, ServerOptions.FromEnvironment(_ => null).GatePort);
    }
}