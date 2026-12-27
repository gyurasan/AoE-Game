using Xunit;
using System.Threading.Channels;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Server;
using Microsoft.Extensions.Logging.Abstractions;

namespace AoE.Tests;

/// <summary>Lobby, Räume und laufende Spiele, mit Verbindungen im Speicher statt übers Netz.</summary>
public class ServerTests : IAsyncLifetime
{
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(20);
    private readonly CancellationTokenSource _ende = new();
    private Lobby _lobby = null!;

    public Task InitializeAsync() => Neu(new ServerOptions { AllowAutopilot = true });

    private Task Neu(ServerOptions o)
    {
        _lobby = new Lobby(o, new AdminAccess(o.AdminPassword), NullLogger<Lobby>.Instance);
        return _lobby.StartAsync(_ende.Token);
    }

    public async Task DisposeAsync()
    {
        await _lobby.StopAsync(CancellationToken.None);
        _ende.Cancel();
    }

    /// <summary>Beide Enden einer Verbindung: Der Server liest und schreibt über <see cref="IConnection"/>, der Test über die Methoden.</summary>
    private sealed class Client : IConnection
    {
        private readonly Channel<byte[]> _hin = Channel.CreateUnbounded<byte[]>(), _her = Channel.CreateUnbounded<byte[]>();
        public int PendingBytes { get; set; }
        public bool IsOpen { get; private set; } = true;
        public string Name = "", Key = "";
        public void Send(byte[] m)
        {
            if (!IsOpen) return;
            _her.Writer.TryWrite(m);
            if (m[0] == (byte)MessageType.GameStart) Schick(MessageType.Loaded, new Loaded());
        }
        public async Task<byte[]?> ReceiveAsync(CancellationToken c)
        {
            try { return await _hin.Reader.ReadAsync(c); }
            catch (Exception ex) when (ex is ChannelClosedException or OperationCanceledException) { return null; }
        }
        public Task CloseAsync() { IsOpen = false; _hin.Writer.TryComplete(); _her.Writer.TryComplete(); return Task.CompletedTask; }

        public void Schick(byte[] m) => _hin.Writer.TryWrite(m);
        public void Schick<T>(MessageType t, T m) => Schick(Json.Write(t, m));
        public async Task<byte[]> Warte(MessageType t, Func<byte[], bool>? passt = null)
        {
            using var c = new CancellationTokenSource(Frist);
            while (true)
            {
                var m = await _her.Reader.ReadAsync(c.Token);
                if (m[0] == (byte)t && (passt == null || passt(m))) return m;
            }
        }
        public async Task<T> Warte<T>(MessageType t, Func<T, bool>? passt = null) => Json.Read<T>(await Warte(t, m => passt == null || passt(Json.Read<T>(m))));
    }

    private Client Verbinde(byte[] erste)
    {
        var c = new Client();
        _ = _lobby.ServeAsync(c, _ende.Token);
        c.Schick(erste);
        return c;
    }

    private async Task<Client> Verbinde(string name, string? key = null, string? passwort = null)
    {
        var c = Verbinde(Json.Write(MessageType.Hello, new Hello(Protocol.VERSION, name, passwort, key)));
        var w = await c.Warte<Welcome>(MessageType.Welcome);
        (c.Name, c.Key) = (w.Name, w.Key);
        return c;
    }

    private static RoomSettings Raum(int offen, int ki) => new("Test", 0, 0, 1, 200, 0, 100, 100, 100,
        Enumerable.Range(0, 8).Select(i => new Slot(i < offen ? SlotKind.Open : i < offen + ki ? SlotKind.Ai : SlotKind.Closed)).ToArray());

    private static async Task<int> Eroeffne(Client c, RoomSettings s)
    {
        c.Schick(MessageType.CreateRoom, new CreateRoom(s));
        return (await c.Warte<CurrentRoom>(MessageType.Room, r => r.Room != null)).Room!.Id;
    }

    [Fact]
    public async Task Falsche_Begruessung_wird_mit_Grund_abgelehnt()
    {
        await Neu(new ServerOptions { Password = "geheim" });
        async Task<string> Grund(byte[] m) => (await Verbinde(m).Warte<Refused>(MessageType.Refused)).Reason;
        Assert.Contains("Protokoll", await Grund(Json.Write(MessageType.Hello, new Hello(Protocol.VERSION + 1, "A", "geheim"))));
        Assert.Contains("Passwort", await Grund(Json.Write(MessageType.Hello, new Hello(Protocol.VERSION, "A", "falsch"))));
        Assert.Contains("Passwort", await Grund(Json.Write(MessageType.Hello, new Hello(Protocol.VERSION, "A"))));
        Assert.Contains("Begrüßung", await Grund(Json.Write(MessageType.StartGame, new StartGame())));
        Assert.Contains("lesbar", await Grund(new byte[] { (byte)MessageType.Hello, 1, 2, 3 }));
        Assert.Equal("A", (await Verbinde("A", passwort: "geheim")).Name);
    }

    [Fact]
    public async Task Doppelte_Namen_bekommen_eine_Nummer_und_Unsinn_wird_bereinigt()
    {
        Assert.Equal("Anna", (await Verbinde("Anna")).Name);
        Assert.Equal("anna 2", (await Verbinde(" anna\n")).Name);
        Assert.Equal("Spieler", (await Verbinde("\u0000\u202e ")).Name);
        Assert.Equal(Protocol.MAX_NAME, (await Verbinde(new string('x', 500))).Name.Length);
    }

    [Fact]
    public async Task Raum_mit_Gastgeber_Bereitschaft_und_Start()
    {
        var a = await Verbinde("A");
        var b = await Verbinde("B");
        int id = await Eroeffne(a, Raum(offen: 2, ki: 1));
        await b.Warte<RoomList>(MessageType.Rooms, l => l.Rooms.Any(r => r.Id == id));
        b.Schick(MessageType.JoinRoom, new JoinRoom(id));
        await b.Warte<CurrentRoom>(MessageType.Room, r => r.Room!.Members.Length == 2);

        b.Schick(MessageType.StartGame, new StartGame());
        Assert.Contains("Gastgeber", (await b.Warte<Notice>(MessageType.Notice)).Text);
        a.Schick(MessageType.StartGame, new StartGame());
        Assert.Contains("nicht bereit", (await a.Warte<Notice>(MessageType.Notice)).Text);
        b.Schick(MessageType.Ready, new Ready(true));
        await a.Warte<CurrentRoom>(MessageType.Room, r => r.Room!.Members.Any(m => m.Name == "B" && m.IsReady));
        a.Schick(MessageType.StartGame, new StartGame());

        var fuerA = GameStart.Decode(await a.Warte(MessageType.GameStart));
        var fuerB = GameStart.Decode(await b.Warte(MessageType.GameStart));
        Assert.Equal((0, 1), (fuerA.Owner, fuerB.Owner));
        Assert.Equal(new[] { "A", "B", "KI 3" }, fuerA.Players.Select(p => p.Name));
        var spieler = await a.Warte<PlayerList>(MessageType.Players);
        Assert.All(spieler.Players, p => Assert.Null(p.Resources));   // fremde Vorräte erfährt nur ein Zuschauer

        // B gibt auf und ist draußen, A und die KI spielen weiter
        b.Schick(MessageType.LeaveRoom, new LeaveRoom());
        Assert.Null((await b.Warte<CurrentRoom>(MessageType.Room, r => r.Room == null)).Room);
        Assert.True((await a.Warte<PlayerList>(MessageType.Players, l => l.Players[1].Defeated)).Players[1].Defeated);
        a.Schick(MessageType.LeaveRoom, new LeaveRoom());
    }

    [Fact]
    public async Task Befehle_wirken_nur_auf_Eigenes()
    {
        var a = await Verbinde("A");
        var b = await Verbinde("B");
        int id = await Eroeffne(a, Raum(offen: 2, ki: 0));
        b.Schick(MessageType.JoinRoom, new JoinRoom(id, Slot: 1));
        b.Schick(MessageType.Ready, new Ready(true));
        await a.Warte<CurrentRoom>(MessageType.Room, r => r.Room!.Members.Count(m => m.IsReady) == 1);
        a.Schick(MessageType.StartGame, new StartGame());

        var weltA = new SnapshotDecoder(GameStart.Decode(await a.Warte(MessageType.GameStart)).Tiles);
        var weltB = new SnapshotDecoder(GameStart.Decode(await b.Warte(MessageType.GameStart)).Tiles);
        weltA.Apply(await a.Warte(MessageType.Snapshot));
        weltB.Apply(await b.Warte(MessageType.Snapshot));
        int Zentrum(SnapshotDecoder w, int owner) => w.Entities.Values.First(e => e.Kind == EntityKind.Building && e.Fields[BuildingField.Owner] == owner).NetId;
        int tcA = Zentrum(weltA, 0), tcB = Zentrum(weltB, 1);

        // Vor dem gemeinsamen Anfang nimmt der Server keine Befehle an
        for (var ende = DateTime.UtcNow + Frist; _lobby.Status().Rooms.Single().GameSeconds is not > 0; await Task.Delay(20))
            Assert.True(DateTime.UtcNow < ende);

        // A will bei B ausbilden (abgelehnt) und bei sich (erlaubt): B merkt nichts, A sieht die Warteschlange
        a.Schick(CommandCodec.Write(new Command.Train(1, tcB, AgeOfEvolutions.Core.Data.UnitType.Villager)));
        a.Schick(CommandCodec.Write(new Command.Train(1, tcA, AgeOfEvolutions.Core.Data.UnitType.Villager)));
        var zahlen = Array.Empty<int>();
        await a.Warte(MessageType.PrivateState, m => { zahlen = IntDelta.Decode(MessageType.PrivateState, zahlen, m); return PrivateState.Read(zahlen).Work.Length > 0; });
        Assert.Equal(tcA, PrivateState.Read(zahlen).Work.Single().NetId);
        var beiB = Array.Empty<int>();
        await b.Warte(MessageType.PrivateState, m => { beiB = IntDelta.Decode(MessageType.PrivateState, beiB, m); return true; });
        Assert.Empty(PrivateState.Read(beiB).Work);

        // Unlesbares trennt nur den Absender
        b.Schick(new byte[] { (byte)MessageType.Command, 200 });
        await b.Warte<Refused>(MessageType.Refused);
        await a.Warte<PlayerList>(MessageType.Players, l => !l.Players[1].Connected);
    }

    [Fact]
    public async Task Wer_getrennt_wird_kommt_mit_seinem_Schluessel_zurueck()
    {
        var a = await Verbinde("A");
        await Eroeffne(a, Raum(offen: 1, ki: 1));
        a.Schick(MessageType.StartGame, new StartGame());
        await a.Warte(MessageType.Snapshot);
        await a.CloseAsync();

        // Der Name allein genügt nicht: Er ist ein neuer Gast in der Lobby
        var fremd = await Verbinde("A");
        Assert.Equal("A 2", fremd.Name);
        await fremd.Warte(MessageType.Rooms);

        var wieder = await Verbinde("egal", a.Key);
        Assert.Equal("A", wieder.Name);
        var start = GameStart.Decode(await wieder.Warte(MessageType.GameStart));
        Assert.Equal(0, start.Owner);
        var welt = new SnapshotDecoder(start.Tiles);
        welt.Apply(await wieder.Warte(MessageType.Snapshot));
        Assert.Contains(welt.Entities.Values, e => e.Kind == EntityKind.Unit && e.Fields[UnitField.Owner] == 0);
    }

    [Fact]
    public async Task Nur_KI_mit_Zuschauer_und_ein_langsamer_Client_verpasst_nur_Schnappschuesse()
    {
        var a = await Verbinde("A");
        await Eroeffne(a, Raum(offen: 0, ki: 4));
        a.Schick(MessageType.StartGame, new StartGame());
        var start = GameStart.Decode(await a.Warte(MessageType.GameStart));
        Assert.Equal(PlayerFeed.SPECTATOR, start.Owner);
        var welt = new SnapshotDecoder(start.Tiles);
        var erster = welt.Apply(await a.Warte(MessageType.Snapshot));
        Assert.Equal(4, welt.Entities.Values.Where(e => e.Kind == EntityKind.Building).Select(e => e.Fields[BuildingField.Owner]).Distinct().Count());

        a.PendingBytes = int.MaxValue;
        await Task.Delay(300);
        while (true)   // was schon unterwegs war
        {
            var rest = a.Warte(MessageType.Snapshot);
            if (await Task.WhenAny(rest, Task.Delay(400)) != rest)
            {
                a.PendingBytes = 0;
                var info = welt.Apply(await rest);   // passt trotz Lücke auf den letzten Stand
                Assert.True(info.Tick > erster.Tick + 4);
                break;
            }
            erster = welt.Apply(await rest);
        }
        Assert.NotNull((await a.Warte<PlayerList>(MessageType.Players)).Players[0].Resources);
    }

    [Fact]
    public async Task Bei_einem_Spiel_mit_Menschen_sieht_niemand_ohne_Platz_zu()
    {
        var a = await Verbinde("A");
        var b = await Verbinde("B");
        var vorher = await Verbinde("Vorher");
        int id = await Eroeffne(a, Raum(offen: 2, ki: 2));
        b.Schick(MessageType.JoinRoom, new JoinRoom(id, Slot: 1));
        b.Schick(MessageType.Ready, new Ready(true));
        vorher.Schick(MessageType.JoinRoom, new JoinRoom(id, Spectator: true));
        await a.Warte<CurrentRoom>(MessageType.Room, r => r.Room!.Members.Length == 3 && r.Room.Members.Any(m => m.IsReady));
        a.Schick(MessageType.StartGame, new StartGame());
        await a.Warte(MessageType.GameStart);

        // Wer schon im Raum wartete, steht wieder in der Lobby; später kommt auch keiner mehr dazu
        await vorher.Warte<CurrentRoom>(MessageType.Room, r => r.Room == null);
        Assert.Contains("niemand zuschauen", (await vorher.Warte<Notice>(MessageType.Notice)).Text);
        vorher.Schick(MessageType.JoinRoom, new JoinRoom(id, Spectator: true));
        Assert.Contains("ohne Menschen", (await vorher.Warte<Notice>(MessageType.Notice)).Text);

        // Wer mitgespielt und aufgegeben hat, darf zusehen
        b.Schick(MessageType.LeaveRoom, new LeaveRoom());
        await b.Warte<CurrentRoom>(MessageType.Room, r => r.Room == null);
        b.Schick(MessageType.JoinRoom, new JoinRoom(id, Spectator: true));
        var welt = new SnapshotDecoder(GameStart.Decode(await b.Warte(MessageType.GameStart)).Tiles);
        welt.Apply(await b.Warte(MessageType.Snapshot));
        Assert.Contains(welt.Entities.Values, e => e.Kind == EntityKind.Building && e.Fields[BuildingField.Owner] == 0);
        Assert.Contains(welt.Entities.Values, e => e.Kind == EntityKind.Building && e.Fields[BuildingField.Owner] == 2);
    }

    [Fact]
    public async Task Unmoegliche_Einstellungen_und_zu_viele_Raeume()
    {
        await Neu(new ServerOptions { MaxRooms = 1 });
        var s = Raum(1, 1);
        foreach (var unsinn in new[] { s with { MapSize = 3 }, s with { UnitSpeed = 100000 }, s with { Slots = s.Slots[..3] }, s with { MapStyle = -1 },
                     s with { Slots = s.Slots.Select(x => x with { Level = 9 }).ToArray() }, s with { Slots = new Slot[8] } })
        {
            var c = await Verbinde("X");
            c.Schick(MessageType.CreateRoom, new CreateRoom(unsinn));
            await c.Warte<Refused>(MessageType.Refused);
        }
        var a = await Verbinde("A");
        var b = await Verbinde("B");
        await Eroeffne(a, s);
        b.Schick(MessageType.CreateRoom, new CreateRoom(s));
        Assert.Contains("kein Platz", (await b.Warte<Notice>(MessageType.Notice)).Text);
        a.Schick(MessageType.LeaveRoom, new LeaveRoom());   // leerer Raum verschwindet
        await a.Warte<CurrentRoom>(MessageType.Room, r => r.Room == null);
        await Eroeffne(b, s);
        Assert.Single(_lobby.Status().Rooms);
    }

    [Fact]
    public async Task Eine_Flut_von_Nachrichten_trennt_den_Absender()
    {
        var a = await Verbinde("A");
        for (int i = 0; i < 2000; i++) a.Schick(MessageType.Ready, new Ready(true));
        Assert.Contains("zu viele", (await a.Warte<Refused>(MessageType.Refused)).Reason);
    }

    [Fact]
    public void Einstellungen_aus_der_Umgebung()
    {
        var o = ServerOptions.FromEnvironment(n => n switch { "SERVER_NAME" => "Mein Server", "HTTP_PORT" => "9000", "MAX_ROOMS" => "2", _ => null });
        Assert.Equal(("Mein Server", 9000, 2, "", false), (o.ServerName, o.HttpPort, o.MaxRooms, o.Password, o.AllowAutopilot));
        string datei = Path.GetTempFileName();
        File.WriteAllText(datei, "geheim\n");
        Assert.Equal("geheim", ServerOptions.FromEnvironment(n => n == "ADMIN_PASSWORD_FILE" ? datei : null).AdminPassword);
        File.Delete(datei);
        Assert.Throws<InvalidOperationException>(() => ServerOptions.FromEnvironment(n => n == "HTTP_PORT" ? "abc" : null));
    }
}
