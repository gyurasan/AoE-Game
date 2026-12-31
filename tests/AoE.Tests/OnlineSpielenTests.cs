using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Screens;
using AgeOfEvolutions.Server;
using AoE.Core.Ai;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using Xunit;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AoE.Tests;

/// <summary>Selbst online spielen: Die Welt des Mitspielers zeigt genau, was sein Volk weiß, und seine Befehle kommen an.</summary>
public class OnlineSpielenTests
{
    private const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

    // Je Land eine Klasse: xUnit lässt nur Klassen nebeneinander laufen. ich: der Platz auf dem Server
    public class Europa { [Fact] public void Die_Welt_des_Mitspielers_stimmt() => Vergleiche(MapStyle.Europa, 31, 1); }
    public class Egypten { [Fact] public void Die_Welt_des_Mitspielers_stimmt() => Vergleiche(MapStyle.Egypten, 32, 3); }
    public class Wiking { [Fact] public void Die_Welt_des_Mitspielers_stimmt() => Vergleiche(MapStyle.Wiking, 33, 0); }

    private static void Vergleiche(MapStyle land, int saat, int ich)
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
        var sicht = new PlayerFeed(welt, ich);
        var start = GameStart.Decode(sicht.Start());
        var spiegel = new MirrorWorld(start);
        Assert.True(spiegel.IsPlayer);
        Assert.Equal(start.Explored.Count(e => e), Enumerable.Range(0, w * h).Count(i => spiegel.Sim.tileMap.IsTileExplored(i % w, i / w, 0)));
        Assert.Equal(sim.players[ich].Name, spiegel.Sim.players[0].Name);
        Assert.Equal(sim.PlayerLabel(ich), spiegel.Sim.PlayerLabel(0));
        Assert.Equal(sim.PlayerLabel(0), spiegel.Sim.PlayerLabel(ich));

        var ereignisse = new List<SimEvent>();
        int fremde = 0, geforscht = 0, ausgebildet = 0;
        for (int takt = 1; takt <= 20 * 60 * 14 && !sim.GameOver && !sim.players[ich].Defeated; takt++)
        {
            // Ab Minute 8 taucht vor jeder Prüfung jemand bei einem Gegner auf, sonst sähe man vielleicht nie Fremdes
            if (takt > 20 * 60 * 8 && takt % 200 == 180 && sim.units.FirstOrDefault(u => u.OwnerId == ich && !u.IsShip) is { } gast
                && sim.TownCenterOf((ich + 1 + takt / 200 % (spieler - 1)) % spieler) is { } fremd)
                gast.Position = sim.tileMap.GridToWorld(new Vector2(fremd.X - 1, fremd.Y - 1));
            sim.Step(0.05f);
            ereignisse.AddRange(sim.TakeEvents());
            // Die KI forscht in der Zeit nicht von selbst
            if (takt % 200 == 100 && sim.TownCenterOf(ich) is { } zentrum)
                sim.Apply(new Command.Research(ich, zentrum.NetId, Tech.Loom));
            if (takt % 10 != 0) continue;
            welt.Refresh();
            welt.RefreshTiles();
            spiegel.Apply(sicht.Snapshot((uint)takt, tiles: true));
            if (sicht.Private() is { } privat) spiegel.ApplyPrivate(privat);
            spiegel.Move(sim.GameSeconds, 10f);
            if (sicht.Events(ereignisse) is { } bytes) spiegel.Apply(NetEvent.Decode(bytes));
            spiegel.Sim.TakeEvents();
            ereignisse.Clear();
            if (takt % 200 != 0) continue;

            var bild = spiegel.Sim;
            string wo = $"Takt {takt}";
            var (a, b) = (sim.players[ich], bild.players[0]);
            foreach (Resource r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
                Assert.True(a.Resources[r] == b.Resources[r], $"{wo}: {r} {a.Resources[r]}, gespiegelt {b.Resources[r]}");
            Assert.Equal((a.PopulationCount, a.PopulationLimit, a.Ages.Current, a.Ages.Target), (b.PopulationCount, b.PopulationLimit, b.Ages.Current, b.Ages.Target));
            Assert.Equal(a.Techs.ToState().Researched, b.Techs.ToState().Researched);
            foreach (var gut in MarketPrices.Goods)
                Assert.Equal((sim.tileMap.Market.BuyCost(gut), sim.tileMap.Market.SellGain(gut)), (bild.tileMap.Market.BuyCost(gut), bild.tileMap.Market.SellGain(gut)));

            var meine = sim.units.Where(u => u.OwnerId == ich && u.State != UnitState.Dead).ToList();
            Assert.Equal(meine.Select(u => u.NetId).Order(), bild.units.Where(u => u.OwnerId == 0).Select(u => u.NetId).Order());
            var haeuser = bild.tileMap.Buildings.ToDictionary(g => g.NetId);
            foreach (var g in sim.tileMap.Buildings.Where(g => g.OwnerId == ich))
            {
                var m = haeuser[g.NetId];
                Assert.Equal((0, g.X, g.Y, g.Health, g.IsComplete, g.Research.Current), (m.OwnerId, m.X, m.Y, m.Health, m.IsComplete, m.Research.Current));
                Assert.Equal(g.Training.Units, m.Training.Units);
                Assert.Equal(g.Training.IsBlocked, m.Training.IsBlocked);
                Assert.InRange(m.Training.Progress, g.Training.Progress - 0.02f, g.Training.Progress + 0.02f);
                geforscht += g.Research.IsBusy ? 1 : 0;
                ausgebildet += g.Training.Count;
            }
            // Fremdes: Einheiten nur auf Kacheln in Sicht, und jedes Gebäude in Sicht ist da - mit getauschter Nummer
            foreach (var u in bild.units.Where(u => u.OwnerId != 0))
            {
                fremde++;
                var echt = sim.units.Single(e => e.NetId == u.NetId);
                Assert.Equal(spiegel.Local(echt.OwnerId), u.OwnerId);
                Assert.True(sim.SeesUnit(ich, echt), $"{wo}: {u.Type} im Nebel");
            }
            foreach (var g in sim.tileMap.Buildings.Where(g => g.OwnerId != ich && sim.tileMap.IsTileVisible(g.X, g.Y, ich)))
                Assert.Equal(spiegel.Local(g.OwnerId), haeuser[g.NetId].OwnerId);

            // Der eigene Nebel ist der des Servers, bis auf den Saum, den die gerundeten Orte verschieben
            int anders = Enumerable.Range(0, w * h).Count(i => sim.tileMap.IsTileVisible(i % w, i / w, ich) != bild.tileMap.IsTileVisible(i % w, i / w, 0));
            Assert.True(anders < w * h / 50, $"{wo}: {anders} Kacheln anders sichtbar");
        }
        Assert.True(geforscht > 0 && ausgebildet > 0 && fremde > 0, $"geforscht {geforscht}, ausgebildet {ausgebildet}, Fremde {fremde}: nichts geprüft");
    }

    [Fact]
    public void Nach_der_Rueckkehr_ist_Entdecktes_noch_bekannt()
    {
        var sim = new GameSimulation(MapSize.Standard, MapStyle.Europa) { EndsWithViewer = false };
        TestSaat.Mit(5, () => sim.NewWorld(120, 68, 2, StartingCapital.Normal, 0));
        sim.EnterWorld();
        var spaeher = sim.units.First(u => u.OwnerId == 0);
        var zentrum = sim.TownCenterOf(1);
        var daheim = spaeher.Position;
        var dort = sim.tileMap.GridToWorld(new Vector2(zentrum.X - 1, zentrum.Y - 1));
        var welt = new WorldFeed(sim);
        var sicht = new PlayerFeed(welt, 0);
        var spiegel = new MirrorWorld(GameStart.Decode(sicht.Start()));
        uint takt = 0;
        void Zeige(Vector2 ort, int male)
        {
            spaeher.Position = ort;
            for (int i = 0; i < male; i++)
            {
                sim.tileMap.UpdateFogOfWarForPlayer(0, sim.units);
                welt.Refresh();
                spiegel.Apply(sicht.Snapshot(++takt, tiles: true));
                spiegel.Move(sim.GameSeconds, 1f);
            }
        }
        void Kehre_zurueck()
        {
            var vorher = spiegel;
            spiegel = new MirrorWorld(GameStart.Decode(sicht.Start()));
            spiegel.Recall(vorher);
        }
        int Bekannt() => spiegel.Sim.tileMap.Buildings.Count(b => b.NetId == zentrum.NetId);

        Zeige(dort, 2);
        Kehre_zurueck();
        Zeige(dort, 2);
        Assert.Equal(1, Bekannt());                               // in Sicht: nicht doppelt
        Zeige(daheim, 5);
        Kehre_zurueck();
        Zeige(daheim, 30);
        Assert.Equal(1, Bekannt());                               // im Nebel: noch gemerkt
        Assert.Equal(zentrum.Health, spiegel.Sim.tileMap.Buildings.Single(b => b.NetId == zentrum.NetId).Health);
        sim.tileMap.RemoveBuilding(zentrum);
        Kehre_zurueck();
        Zeige(dort, 30);
        Assert.Equal(0, Bekannt());                               // inzwischen gefallen: weg, sobald man hinsieht
    }

    [Fact]
    public void Was_im_Nebel_liegt_bleibt_gemerkt_bis_man_hinsieht()
    {
        var sim = new GameSimulation(MapSize.Standard, MapStyle.Europa) { EndsWithViewer = false };
        TestSaat.Mit(5, () => sim.NewWorld(120, 68, 2, StartingCapital.Normal, 0));
        sim.EnterWorld();
        var spaeher = sim.units.First(u => u.OwnerId == 0);
        var zentrum = sim.TownCenterOf(1);
        var daheim = spaeher.Position;
        var dort = sim.tileMap.GridToWorld(new Vector2(zentrum.X - 1, zentrum.Y - 1));
        var welt = new WorldFeed(sim);
        var sicht = new PlayerFeed(welt, 0);
        var spiegel = new MirrorWorld(GameStart.Decode(sicht.Start()));
        uint takt = 0;
        void Zeige(Vector2 ort, int male)
        {
            spaeher.Position = ort;
            for (int i = 0; i < male; i++)
            {
                sim.tileMap.UpdateFogOfWarForPlayer(0, sim.units);
                welt.Refresh();
                spiegel.Apply(sicht.Snapshot(++takt, tiles: true));
                spiegel.Move(sim.GameSeconds, 1f);
            }
        }
        bool Bekannt() => spiegel.Sim.tileMap.Buildings.Any(b => b.NetId == zentrum.NetId);

        Zeige(daheim, 2);
        Assert.False(Bekannt());
        Zeige(dort, 2);
        Assert.True(Bekannt());
        Zeige(daheim, 30);
        Assert.True(Bekannt());                                   // gemerkt, obwohl der Server schweigt
        sim.tileMap.RemoveBuilding(zentrum);
        Zeige(daheim, 30);
        Assert.True(Bekannt());                                   // dass es fiel, weiß noch niemand
        Zeige(dort, 15);
        Assert.False(Bekannt());
        Assert.True(spiegel.Sim.tileMap.GetTile(zentrum.X, zentrum.Y).Building == null);
    }

    /// <summary>Vom Menü bis ins Spiel: Name und Spielname eintippen, anlegen, starten, befehlen, aufgeben.</summary>
    [Fact]
    public async Task Ein_Spiel_aus_dem_Menue_anlegen_und_spielen()
    {
        int port = ZuschauerTests.FreierPort();
        var app = ServerApp.Build(new ServerOptions { HttpPort = port }, Array.Empty<string>());
        await app.StartAsync();
        try
        {
            var maske = new OnlineScreen($"127.0.0.1:{port}", "");
            object? Ruf(string name, params object?[] werte) => typeof(OnlineScreen).GetMethod(name, F)!.Invoke(maske, werte);
            T Feld<T>(string name) => (T)typeof(OnlineScreen).GetField(name, F)!.GetValue(maske)!;
            void Tippe(string text) { foreach (char c in text) Ruf("OnTextInput", null, new TextInputEventArgs(c)); }

            Tippe("Jo Ä.");
            Ruf("Login");
            var client = Feld<OnlineClient>("_client");
            await ZuschauerTests.Bis(client, c => c.State == OnlineState.Lobby);
            Ruf("Follow");
            Ruf("ShowNewGame");
            Assert.Equal("Spiel von Jo Ä.", Feld<RoomDraft>("_draft").Name.Text);
            Tippe(new string('\b', 30) + "Mein Test");
            Ruf("StartGame");
            // bis die Maske den Start abgeschickt hat; danach holt der Test die Nachrichten selbst ab (ohne ScreenManager)
            for (int i = 0; i < 500 && (client.State != OnlineState.Room || Feld<bool>("_starting")); i++)
            {
                Ruf("Follow");
                await Task.Delay(10);
            }
            Assert.Equal(("Mein Test", "Jo Ä."), (client.Room.Settings.Name, client.Name));
            await ZuschauerTests.Bis(client, c => c.State == OnlineState.Playing && c.World.Time > 1);
            Assert.True(client.World.IsPlayer);
            Assert.InRange(client.Lag, 0, 1.5);

            var welt = client.World.Sim;
            Assert.False(welt.tileMap.IsTileExplored(welt.tileMap.Width - 1, 0) && welt.tileMap.IsTileExplored(0, welt.tileMap.Height - 1)
                         && welt.tileMap.IsTileExplored(0, 0) && welt.tileMap.IsTileExplored(welt.tileMap.Width - 1, welt.tileMap.Height - 1));
            var bild = new RTSGameplayScreen(client);
            int essen = welt.players[0].Resources[Resource.Food];
            Assert.True(bild.Train(welt.TownCenterOf(0), UnitType.Villager));
            await ZuschauerTests.Bis(client, _ => welt.TownCenterOf(0).Training.Count == 1);
            Assert.True(welt.players[0].Resources[Resource.Food] < essen);

            var bauer = welt.units.First(u => u.OwnerId == 0 && u.Type == UnitType.Villager);
            var hier = bauer.Position;
            var zelle = welt.tileMap.WorldToGrid(hier);
            var ziel = Enumerable.Range(-6, 13).SelectMany(x => Enumerable.Range(-6, 13).Select(y => zelle + new Vector2(x, y)))
                .Where(z => (z - zelle).Length() > 4 && welt.tileMap.GetTile((int)z.X, (int)z.Y) is { ResourceType: null, Building: null } && welt.tileMap.IsWalkable((int)z.X, (int)z.Y)).First();
            ((List<Unit>)typeof(RTSGameplayScreen).GetField("selectedUnits", F)!.GetValue(bild)!).Add(bauer);
            typeof(RTSGameplayScreen).GetMethod("IssueCommand", F)!.Invoke(bild, new object[] { ziel });
            await ZuschauerTests.Bis(client, _ => Vector2.Distance(bauer.Position, hier) > welt.tileMap.TileSize);

            // Aufgeben: Der einzige Mensch geht, das Spiel ist für den Server zu Ende
            client.Dispose();
            using var http = new HttpClient();
            string stand = "";
            for (int i = 0; i < 200 && !stand.Contains("Ended"); i++, await Task.Delay(25))
                stand = await http.GetStringAsync($"http://127.0.0.1:{port}/api/status");
            Assert.Contains("Ended", stand);
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }

    /// <summary>Reparieren und Aufsteigen übers Netz: Der Mitspieler sieht den Schaden, klickt darauf und sieht die Wirkung.</summary>
    [Fact]
    public async Task Reparieren_und_Aufsteigen_kommen_beim_Server_an()
    {
        int port = ZuschauerTests.FreierPort();
        var app = ServerApp.Build(new ServerOptions { HttpPort = port }, Array.Empty<string>());
        await app.StartAsync();
        try
        {
            using var client = new OnlineClient(new Uri($"ws://127.0.0.1:{port}/ws"), "Maurer");
            await ZuschauerTests.Bis(client, c => c.State == OnlineState.Lobby);
            client.Create(new RoomDraft("Bau", MapStyle.Europa, MapSize.Standard, new AgeOfEvolutionsSettings()).ToSettings());
            await ZuschauerTests.Bis(client, c => c.State == OnlineState.Room);
            client.Start();
            await ZuschauerTests.Bis(client, c => c.State == OnlineState.Playing && c.World.Time > 1);
            var welt = client.World.Sim;

            var lobby = app.Services.GetService(typeof(Lobby))!;
            var raum = ((System.Collections.IEnumerable)typeof(Lobby).GetField("_rooms", F)!.GetValue(lobby)!).Cast<object>().Single();
            var spiel = raum.GetType().GetProperty("Game")!.GetValue(raum)!;
            var server = (GameSimulation)spiel.GetType().GetField("_sim", F)!.GetValue(spiel)!;
            server.EnqueueOrder(() =>
            {
                server.TownCenterOf(0).Core.CurrentHp /= 2;
                foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone }) server.players[0].Resources.Add(r, 2000);
            });
            var zentrum = welt.TownCenterOf(0);
            await ZuschauerTests.Bis(client, _ => zentrum.Health < zentrum.MaxHealth && welt.players[0].Resources[Resource.Wood] >= 2000);

            int schaden = zentrum.Health, holz = welt.players[0].Resources[Resource.Wood];
            var bild = new RTSGameplayScreen(client);
            ((List<Unit>)typeof(RTSGameplayScreen).GetField("selectedUnits", F)!.GetValue(bild)!).AddRange(welt.units.Where(u => u.OwnerId == 0 && u.Type == UnitType.Villager));
            typeof(RTSGameplayScreen).GetMethod("IssueCommand", F)!.Invoke(bild, new object[] { new Vector2(zentrum.X + 1, zentrum.Y + 1) });
            await ZuschauerTests.Bis(client, _ => zentrum.Health > schaden);
            Assert.True(welt.players[0].Resources[Resource.Wood] < holz, "die Reparatur kostet Holz");

            client.Send(new Command.AdvanceAge(0));
            await ZuschauerTests.Bis(client, _ => welt.players[0].Ages.Target != null);
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }

    /// <summary>Nutzer 2026-12-26: „der delay ist etwas mühsam, vorallem wenn man bedenkt das es aktuell lokal läuft“.</summary>
    [Fact]
    public async Task Ein_Befehl_wirkt_sofort()
    {
        int port = ZuschauerTests.FreierPort();
        var app = ServerApp.Build(new ServerOptions { HttpPort = port }, Array.Empty<string>());
        await app.StartAsync();
        try
        {
            using var client = new OnlineClient(new Uri($"ws://127.0.0.1:{port}/ws"), "Eilig");
            await ZuschauerTests.Bis(client, c => c.State == OnlineState.Lobby);
            client.Create(new RoomDraft("Eile", MapStyle.Europa, MapSize.Standard, new AgeOfEvolutionsSettings()).ToSettings());
            await ZuschauerTests.Bis(client, c => c.State == OnlineState.Room);
            client.Start();
            await ZuschauerTests.Bis(client, c => c.State == OnlineState.Playing && c.World.Time > 4);
            var welt = client.World.Sim;

            var uhr = System.Diagnostics.Stopwatch.StartNew();
            double bild = 0, stau = 0, laengster = 0;
            async Task Bild()   // 60 Bilder je Sekunde wie im Spiel
            {
                await Task.Delay(Math.Max(1, (int)(bild + 1 / 60.0 - uhr.Elapsed.TotalSeconds) * 1000 + 15));
                double jetzt = uhr.Elapsed.TotalSeconds;
                client.Advance((float)(jetzt - bild));
                stau = client.Lag <= 0.0001 ? stau + jetzt - bild : 0;
                laengster = Math.Max(laengster, stau);
                bild = jetzt;
            }
            async Task<double> Dauer(Action befehl, Func<bool> zuSehen)
            {
                for (int i = 0; i < 20; i++) await Bild();
                double los = uhr.Elapsed.TotalSeconds;
                befehl();
                while (!zuSehen() && uhr.Elapsed.TotalSeconds - los < 5) await Bild();
                return uhr.Elapsed.TotalSeconds - los;
            }

            var bauer = welt.units.First(u => u.OwnerId == 0 && u.Type == UnitType.Villager);
            var mitte = welt.tileMap.WorldToGrid(bauer.Position);
            var ziele = Enumerable.Range(-5, 11).SelectMany(x => Enumerable.Range(-5, 11).Select(y => mitte + new Vector2(x, y)))
                .Where(z => (z - mitte).Length() > 3 && welt.tileMap.GetTile((int)z.X, (int)z.Y) is { ResourceType: null, Building: null } && welt.tileMap.IsWalkable((int)z.X, (int)z.Y)).ToList();
            var laufen = new List<double>();
            var ausbilden = new List<double>();
            for (int i = 0; i < 12; i++)
            {
                // Abwechselnd anhalten und losschicken: Gemessen wird der erste sichtbare Schritt
                await Dauer(() => client.Send(new Command.Order(0, new[] { bauer.NetId }, (int)welt.tileMap.WorldToGrid(bauer.Position).X, (int)welt.tileMap.WorldToGrid(bauer.Position).Y)), () => bauer.State == UnitState.Idle);
                for (int j = 0; j < 25; j++) await Bild();
                var ort = bauer.Position;
                var ziel = ziele[i * 7 % ziele.Count];
                laufen.Add(await Dauer(() => { ort = bauer.Position; client.Send(new Command.Order(0, new[] { bauer.NetId }, (int)ziel.X, (int)ziel.Y)); }, () => Vector2.Distance(ort, bauer.Position) > 1f));
                if (i < 3)
                    ausbilden.Add(await Dauer(() => client.Send(new Command.Train(0, welt.TownCenterOf(0).NetId, UnitType.Villager)), () => welt.TownCenterOf(0).Training.Count == i + 1));
            }
            double lauf = laufen.Order().ElementAt(6), schlange = ausbilden.Order().ElementAt(1);
            string werte = $"laufen {lauf * 1000:0} ms ({string.Join(" ", laufen.Select(l => $"{l * 1000:0}"))}), ausbilden {schlange * 1000:0} ms, Rückstand {client.Lag * 1000:0} ms, längster Stillstand {laengster * 1000:0} ms";
            // Gemessen 191 und 63 ms (vorher 479 und 304); Luft für einen beschäftigten Rechner
            Assert.True(lauf < 0.35 && schlange < 0.2, werte);
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }

    [Fact]
    public void Ein_neues_Spiel_laesst_sich_einstellen()
    {
        var e = new RoomDraft("Name", MapStyle.Europa, MapSize.World, new AgeOfEvolutionsSettings { AiDifficulty = 2 });
        Assert.Equal((8, 1, new Slot(SlotKind.Ai, 2, Team: 2)), (e.Seats, e.Opponents, e.SlotAt(1)));
        e.NextSlot(0);
        Assert.False(e.HasOpenSeats);
        e.NextSlot(7);
        Assert.True(e.HasOpenSeats);
        e.NextSlot(7);
        Assert.Equal((SlotKind.Open, SlotKind.Ai), (e.SlotAt(0).Kind, e.SlotAt(7).Kind));
        e.NextSize();   // Standard: weniger Plätze
        Assert.Equal((MapSizes.MaxPlayers(MapSize.Standard), SlotKind.Closed), (e.Seats, e.SlotAt(7).Kind));
        e.NextSlot(1);
        Assert.False(e.IsValid);
        e.NextStyle();
        var s = e.ToSettings();
        Assert.Equal(("Name", (int)MapStyle.Egypten, (int)MapSize.Standard, 8), (s.Name, s.MapStyle, s.MapSize, s.Slots.Length));
        Assert.Equal(s with { Slots = null! }, Room.Checked(s, "x") with { Slots = null! });
    }
}
