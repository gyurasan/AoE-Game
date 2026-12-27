using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Screens;
using System.Reflection;
using System.Net;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Server;
using AoE.Core.Ai;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using Xunit;
using UnitState = AoE.Core.Entities.UnitState;

namespace AoE.Tests;

/// <summary>Zuschauen im echten Spiel: Die gespiegelte Welt zeigt dasselbe wie die Welt des Servers.</summary>
public class ZuschauerTests
{
    // Je Land eine Klasse: xUnit lässt nur Klassen nebeneinander laufen
    public class Europa { [Fact] public void Die_Spiegelwelt_gleicht_dem_Server() => Vergleiche(MapStyle.Europa, 21); }
    public class Egypten { [Fact] public void Die_Spiegelwelt_gleicht_dem_Server() => Vergleiche(MapStyle.Egypten, 22); }
    public class Wiking { [Fact] public void Die_Spiegelwelt_gleicht_dem_Server() => Vergleiche(MapStyle.Wiking, 23); }

    private static void Vergleiche(MapStyle land, int saat)
    {
        const int spieler = 4;
        var sim = new GameSimulation(MapSize.Standard, land) { EndsWithViewer = false };
        var (w, h) = MapSizes.Dimensions(MapSize.Standard, 16f / 9f);
        TestSaat.Mit(saat, () => sim.NewWorld(w, h, spieler, StartingCapital.Reich, 12));
        sim.EnterWorld();
        for (int o = 0; o < spieler; o++)
        {
            sim.tileMap.UpdateFogOfWarForPlayer(o, sim.units);
            sim.ActivateAi(new EconomyAi(AiProfile.Sparta), o);
        }
        var welt = new WorldFeed(sim);
        var sicht = new PlayerFeed(welt, PlayerFeed.SPECTATOR);
        var spiegel = new MirrorWorld(GameStart.Decode(sicht.Start()));
        var ereignisse = new List<SimEvent>();
        int einstuerze = 0, gezeigt = 0, tote = 0, totGezeigt = 0;
        for (int takt = 1; takt <= 20 * 60 * 14 && !sim.GameOver; takt++)
        {
            sim.Step(0.05f);
            ereignisse.AddRange(sim.TakeEvents());
            if (takt % 10 != 0) continue;
            welt.Refresh();
            welt.RefreshTiles();
            spiegel.Apply(sicht.Snapshot((uint)takt, tiles: true));
            // Genug Zeit, damit jeder an seinem Ort ankommt
            spiegel.Move(sim.GameSeconds, 10f);
            einstuerze += ereignisse.OfType<SimEvent.BuildingDestroyed>().Count();
            tote += ereignisse.OfType<SimEvent.UnitRemoved>().Count();
            if (sicht.Events(ereignisse) is { } bytes)
                spiegel.Apply(NetEvent.Decode(bytes));
            var gemeldet = spiegel.Sim.TakeEvents();
            gezeigt += gemeldet.OfType<SimEvent.BuildingDestroyed>().Count();
            totGezeigt += gemeldet.OfType<SimEvent.UnitRemoved>().Count();
            ereignisse.Clear();
            if (takt % 200 == 0)
                Pruefe(sim, spiegel.Sim, takt);
        }
        Assert.Equal(einstuerze, gezeigt);
        // Wer zwischen zwei Schnappschüssen entsteht und fällt, war beim Zuschauer nie zu sehen
        Assert.InRange(totGezeigt, tote - 5, tote);
    }

    private static void Pruefe(GameSimulation echt, GameSimulation bild, int takt)
    {
        var (a, b) = (echt.tileMap, bild.tileMap);
        for (int x = 0; x < a.Width; x++)
            for (int y = 0; y < a.Height; y++)
            {
                var (s, t) = (a.GetTile(x, y), b.GetTile(x, y));
                string wo = $"Takt {takt}, Kachel {x},{y}";
                Assert.True((s.Type, s.GroundType, s.Walkable, s.Buildable, s.Building) == (t.Type, t.GroundType, t.Walkable, t.Buildable, t.Building),
                    $"{wo}: {(s.Type, s.GroundType, s.Walkable, s.Buildable, s.Building)} statt {(t.Type, t.GroundType, t.Walkable, t.Buildable, t.Building)}");
                Assert.True((s.Food, s.ResourceType, s.ResourceAmount, s.Animal?.NetId) == (t.Food, t.ResourceType, t.ResourceAmount, t.Animal?.NetId),
                    $"{wo}: {(s.Food, s.ResourceType, s.ResourceAmount, s.Animal?.NetId)}, gespiegelt {(t.Food, t.ResourceType, t.ResourceAmount, t.Animal?.NetId)}");
                if (s.Animal is { Glide: > 0f } tier)
                    Assert.True((tier.FromX, tier.FromY, tier.FacingLeft) == (t.Animal.FromX, t.Animal.FromY, t.Animal.FacingLeft), $"{wo}: {s.Food} kommt von {tier.FromX},{tier.FromY}, gespiegelt {t.Animal.FromX},{t.Animal.FromY}");
                Assert.True((s.Farm, s.FarmCol, s.FarmRow, s.FarmSize, s.FarmFood, s.RoadLevel, s.IsPath) == (t.Farm, t.FarmCol, t.FarmRow, t.FarmSize, t.FarmFood, t.RoadLevel, t.IsPath), $"{wo}: Feld oder Straße");
            }

        var lebend = echt.units.Where(u => u.State != UnitState.Dead).ToList();
        Assert.Equal(lebend.Select(u => u.NetId).Order(), bild.units.Select(u => u.NetId).Order());
        var spiegel = bild.units.ToDictionary(u => u.NetId);
        foreach (var u in lebend)
        {
            var m = spiegel[u.NetId];
            Assert.Equal((u.Type, u.OwnerId, u.State, u.Health, u.MaxHealth), (m.Type, m.OwnerId, m.State, m.Health, m.MaxHealth));
            Assert.Equal((u.Deployed, u.Relic != null, u.CarryingAmount, u.Passengers.Count), (m.Deployed, m.Relic != null, m.CarryingAmount, m.Passengers.Count));
            Assert.True(Vector2.Distance(u.Position, m.Position) < 3f, $"Takt {takt}: {u.Type} bei {u.Position}, gespiegelt {m.Position}");
        }

        Assert.Equal(a.Buildings.Select(g => (g.NetId, g.Core.BuildingType, g.OwnerId, g.X, g.Y, g.Width, g.Health, g.MaxHealth, g.IsComplete)).Order(),
                     b.Buildings.Select(g => (g.NetId, g.Core.BuildingType, g.OwnerId, g.X, g.Y, g.Width, g.Health, g.MaxHealth, g.IsComplete)).Order());
        Assert.Equal(a.Relics.Where(r => r.OnGround).Select(r => (r.X, r.Y)).Order(), b.KnownRelics(0).Select(p => (p.X, p.Y)).Order());
        Assert.Equal((a.Season, a.LakeIceHolds), (b.Season, b.LakeIceHolds));
    }

    [Fact]
    public async Task Der_Admin_meldet_sich_an_und_sieht_ein_Spiel_mit_Menschen_bis_zum_Ende()
    {
        int port = FreierPort();
        var app = ServerApp.Build(new ServerOptions { HttpPort = port, AdminPassword = "geheim", Password = "nur Spieler" }, Array.Empty<string>());
        await app.StartAsync();
        var ziel = new Uri($"ws://127.0.0.1:{port}{Protocol.PATH}");
        WebSocketConnection? spieler = null;
        try
        {
            using (var falsch = new OnlineClient(ziel, "Admin", "falsch"))
            {
                await Bis(falsch, c => c.State == OnlineState.Closed);
                Assert.Equal("Falsches Admin-Passwort", falsch.Message);
            }

            using var client = new OnlineClient(ziel, "Admin", "geheim");
            await Bis(client, c => c.State == OnlineState.Lobby);

            spieler = await WebSocketConnection.ConnectAsync(ziel, CancellationToken.None);
            _ = Task.Run(async () => { while (await spieler.ReceiveAsync(CancellationToken.None) != null) { } });
            spieler.Send(Json.Write(MessageType.Hello, new Hello(Protocol.VERSION, "Mensch", "nur Spieler")));
            spieler.Send(Json.Write(MessageType.CreateRoom, new CreateRoom(new RoomSettings("Test", 0, 0, 1, 200, 0, 100, 100, 100,
                Enumerable.Range(0, 8).Select(i => new Slot(i == 0 ? SlotKind.Open : i == 1 ? SlotKind.Ai : SlotKind.Closed)).ToArray()))));
            spieler.Send(Json.Write(MessageType.StartGame, new StartGame()));
            spieler.Send(Json.Write(MessageType.Loaded, new Loaded()));
            await Bis(client, c => c.Rooms.Any(r => r.State == RoomState.Running));

            await MaskeFuehrtZurListe(port);

            client.Watch(client.Rooms.Single().Id);
            await Bis(client, c => c.State == OnlineState.Playing && c.Players.Count == 2 && c.World.Time > 2);
            Assert.True(client.World.Sim.units.Count >= 6);
            Assert.True(client.World.Sim.tileMap.IsTileVisible(0, 0));
            Assert.Equal("Mensch", client.World.Sim.players[0].Name);
            Assert.True(client.World.Sim.players[1].Resources[AoE.Core.Entities.Resource.Food] > 0);
            Assert.InRange(client.Lag, 0, PlaybackClock.MAX_LAG);

            AuskunftBeimZuschauen(client);

            spieler.Send(Json.Write(MessageType.LeaveRoom, new LeaveRoom()));   // gibt damit auf
            await Bis(client, c => c.State == OnlineState.Over);
            Assert.Equal(1, client.Winner);

            // Ein zweites Spiel beendet der Admin selbst, aus dem Spiel heraus
            await using var gast = await WebSocketConnection.ConnectAsync(ziel, CancellationToken.None);
            _ = Task.Run(async () => { while (await gast.ReceiveAsync(CancellationToken.None) != null) { } });
            gast.Send(Json.Write(MessageType.Hello, new Hello(Protocol.VERSION, "Gast", "nur Spieler")));
            gast.Send(Json.Write(MessageType.CreateRoom, new CreateRoom(new RoomSettings("Zwei", 0, 0, 1, 200, 0, 100, 100, 100,
                Enumerable.Range(0, 8).Select(i => new Slot(i < 2 ? SlotKind.Ai : SlotKind.Closed)).ToArray()))));
            gast.Send(Json.Write(MessageType.StartGame, new StartGame()));
            using var zweiter = new OnlineClient(ziel, "Admin", "geheim");
            await Bis(zweiter, c => c.Rooms.Any(r => r.Name == "Zwei" && r.State == RoomState.Running));
            zweiter.Watch(zweiter.Rooms.Single(r => r.Name == "Zwei").Id);
            await Bis(zweiter, c => c.State == OnlineState.Playing);
            zweiter.EndGame();
            await Bis(zweiter, c => c.State == OnlineState.Over);
            Assert.Null(zweiter.Winner);
        }
        finally
        {
            if (spieler != null) await spieler.CloseAsync();
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }

    internal static async Task Bis(OnlineClient c, Func<OnlineClient, bool> soweit)
    {
        for (var ende = DateTime.UtcNow.AddSeconds(30); !soweit(c); await Task.Delay(15))
        {
            Assert.True(DateTime.UtcNow < ende, $"Zustand {c.State}, {c.Message}");
            c.Advance(0.016f);
            c.ReportLoaded();
        }
    }

    /// <summary>Die Anmeldemaske: falsches Passwort meldet sich in der Maske, das richtige zeigt die laufenden Spiele.</summary>
    private static async Task MaskeFuehrtZurListe(int port)
    {
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
        var maske = new OnlineScreen($"127.0.0.1:{port}");
        object? Ruf(string name, params object?[] werte) => typeof(OnlineScreen).GetMethod(name, F)!.Invoke(maske, werte);
        T? Feld<T>(string name) => (T?)typeof(OnlineScreen).GetField(name, F)!.GetValue(maske);
        void Tippe(string text)
        {
            foreach (char c in text)
                Ruf("OnTextInput", null, new TextInputEventArgs(c));
        }

        var waehle = typeof(MenuScreen).GetMethod("SelectEntry", F)!;
        Tippe("Ädmin");
        waehle.Invoke(maske, new object[] { 2 });
        Tippe("falsch");
        Ruf("ShowTexts", false);
        Assert.Equal("Spielername: Ädmin", Feld<MenuEntry>("_nameEntry")!.Text);
        Assert.Equal("Admin-Passwort (freiwillig): ******", Feld<MenuEntry>("_passwordEntry")!.Text);
        Ruf("Login");
        for (int i = 0; i < 500 && Feld<OnlineClient>("_client") != null; i++) { Ruf("Follow"); await Task.Delay(10); }
        Assert.Equal("Falsches Admin-Passwort", Feld<string>("_problem"));

        waehle.Invoke(maske, new object[] { 2 });
        Tippe(new string('\b', 6) + "geheim");
        Ruf("Login");
        for (int i = 0; i < 500 && Feld<SharedRoom[]>("_shown") is not { Length: 1 }; i++) { Ruf("Follow"); await Task.Delay(10); }
        Ruf("ShowTexts", false);
        Assert.StartsWith("Zuschauen: Test - Europa", ((IList<MenuEntry>)typeof(MenuScreen).GetProperty("MenuEntries", F)!.GetValue(maske)!)[1].Text);
        Feld<OnlineClient>("_client")!.Dispose();
    }

    /// <summary>Ein Klick auf Fremdes sagt, was es ist und wem es gehört - ohne Fenster.</summary>
    private static void AuskunftBeimZuschauen(OnlineClient client)
    {
        var bild = new RTSGameplayScreen(client);
        var waehle = typeof(RTSGameplayScreen).GetMethod("WatchSelect", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var welt = client.World.Sim;
        Assert.StartsWith("Du schaust zu", bild.WatchInfo());
        waehle.Invoke(bild, new object[] { RTSGameplayScreen.HoverTarget.Of(welt.TownCenterOf(1)) });
        Assert.Contains(welt.PlayerLabel(1), bild.WatchInfo());
        Assert.StartsWith("Stadtzentrum", bild.WatchInfo());
        waehle.Invoke(bild, new object[] { RTSGameplayScreen.HoverTarget.Of(welt.units.First(u => u.OwnerId == 0)) });
        Assert.Contains(welt.PlayerLabel(0), bild.WatchInfo());
    }

    /// <summary>Wer das Zuschauen selbst verlässt, trennt die Verbindung: Das darf kein „Verbindung abgebrochen“ auslösen.</summary>
    [Fact]
    public void Verlassen_ist_kein_Verbindungsabbruch()
    {
        var sim = new GameSimulation(MapSize.Test, MapStyle.Europa);
        sim.NewWorld(64, 64, 2, StartingCapital.Normal, 12);
        sim.EnterWorld();
        var client = new OnlineClient(new Uri("ws://127.0.0.1:1/ws"), "Admin", "x");
        typeof(OnlineClient).GetProperty("World")!.SetValue(client, new MirrorWorld(GameStart.Decode(new PlayerFeed(new WorldFeed(sim), PlayerFeed.SPECTATOR).Start())));
        var bild = new RTSGameplayScreen(client);
        typeof(GameScreen).GetProperty("IsExiting")!.SetValue(bild, true);
        client.Dispose();
        typeof(RTSGameplayScreen).GetMethod("CheckOnlineEnd", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(bild, null);
        Assert.False((bool)typeof(RTSGameplayScreen).GetField("_watchEnded", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(bild)!);
    }

    internal static int FreierPort()
    {
        using var l = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        l.Start();
        return ((IPEndPoint)l.LocalEndpoint).Port;
    }

    [Theory]
    [InlineData("aoegame.lan", "ws://aoegame.lan:8090/ws")]
    [InlineData("localhost:8090", "ws://localhost:8090/ws")]
    [InlineData(ServerAddress.DEFAULT, "wss://aoegame.germanywestcentral.cloudapp.azure.com/ws")]
    [InlineData(" localhost ", "ws://localhost:8090/ws")]
    [InlineData("192.168.1.20", "ws://192.168.1.20:8090/ws")]
    [InlineData("[::1]:9000", "ws://[::1]:9000/ws")]
    [InlineData("http://spiel.example.org:80/x?y=1", "ws://spiel.example.org/ws")]
    [InlineData("spiel.example.org", "wss://spiel.example.org/ws")]
    [InlineData("https://spiel.example.org:8443/", "wss://spiel.example.org:8443/ws")]
    [InlineData("8.8.8.8", "wss://8.8.8.8/ws")]
    public void Eine_Adresse_wird_verstanden(string eingabe, string erwartet)
    {
        Assert.True(ServerAddress.TryParse(eingabe, out var uri));
        Assert.Equal(new Uri(erwartet), uri);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("ftp://localhost")]
    [InlineData("http://name:wort@localhost")]
    [InlineData("local host")]
    public void Unsinn_ist_keine_Adresse(string? eingabe) => Assert.False(ServerAddress.TryParse(eingabe, out _));

    [Fact]
    public void Die_Uhr_haelt_Abstand_holt_auf_und_springt()
    {
        var uhr = new PlaybackClock();
        uhr.Advance(1);
        uhr.Receive(100);
        uhr.Advance(1);
        Assert.Equal(100, uhr.Now);
        double server = 100;
        for (int i = 0; i < 600; i++)
        {
            server += 1 / 60.0;
            if (i % 6 == 0) uhr.Receive(server);
            double vorher = uhr.Now;
            uhr.Advance(1 / 60.0);
            Assert.InRange(uhr.Now, vorher, uhr.Latest);
        }
        Assert.InRange(uhr.Latest - uhr.Now, 0.4, 0.8);
        uhr.Receive(server + 60);
        uhr.Advance(1 / 60.0);
        Assert.Equal(PlaybackClock.DELAY, uhr.Latest - uhr.Now, 3);
    }

    [Theory]
    [InlineData(0.0, 0.03, 0.09)]    // gleichmäßig, wie auf dem eigenen Rechner
    [InlineData(0.1, 0.1, 0.22)]     // schwankt um bis zu 100 ms
    [InlineData(0.8, 0.2, 0.3)]      // schlecht: höchstens MAX_PLAYER_DELAY
    public void Beim_Mitspielen_richtet_sich_der_Rueckstand_nach_der_Verbindung(double schwankung, double von, double bis)
    {
        var uhr = PlaybackClock.ForPlayer();
        var zufall = new Random(1);
        var unterwegs = new Queue<(double An, double Zeit)>();
        double an = 0, zeit = 0;
        for (int bild = 0; bild < 60 * 20; bild++)
        {
            double jetzt = bild / 60.0;
            for (; zeit <= jetzt; zeit += 0.05)
                unterwegs.Enqueue((an = Math.Max(an, zeit + zufall.NextDouble() * schwankung), zeit));
            while (unterwegs.TryPeek(out var n) && n.An <= jetzt)
                uhr.Receive(unterwegs.Dequeue().Zeit);
            double vorher = uhr.Now;
            uhr.Advance(1 / 60.0);
            Assert.True(uhr.Now >= vorher);
            if (schwankung < 0.5 && bild > 300)
                Assert.True(uhr.Now > vorher, $"steht bei {jetzt:0.00}");
        }
        Assert.InRange(uhr.Delay, von, bis);
    }

    [Fact]
    public void Ein_Textfeld_nimmt_Tasten_und_Eingefuegtes()
    {
        var feld = new TextEntry(6, secret: true);
        feld.Type('\b');
        feld.Paste("\n abcdefgh \nzweite");
        Assert.Equal("abcdef", feld.Text);
        feld.Type('\b');
        feld.Type('\t');
        Assert.Equal(("abcde", "*****"), (feld.Text, feld.Shown));
        feld.Clear();
        Assert.Equal("", feld.Text);
    }
}
