using Xunit;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using AoE.Core.Ai;
using AoE.Core.Economy;
using UnitState = AoE.Core.Entities.UnitState;

namespace AoE.Tests;

/// <summary>Ein Client erfährt nie etwas, das sein Spieler nicht sehen darf - und alles, was er sehen darf.</summary>
public class PlayerFeedTests
{
    private const int SPIELER = 4;

    // Je Land eine Klasse: xUnit lässt nur Klassen nebeneinander laufen
    public class Europa { [Fact] public void Ein_Schnappschuss_enthaelt_genau_das_Sichtbare() => NurSichtbares(MapStyle.Europa, 11); }
    public class Egypten { [Fact] public void Ein_Schnappschuss_enthaelt_genau_das_Sichtbare() => NurSichtbares(MapStyle.Egypten, 12); }
    public class Wiking { [Fact] public void Ein_Schnappschuss_enthaelt_genau_das_Sichtbare() => NurSichtbares(MapStyle.Wiking, 13); }

    private static GameSimulation Spiel(MapStyle land, int saat)
    {
        var sim = new GameSimulation(MapSize.Standard, land) { EndsWithViewer = false };
        var (w, h) = MapSizes.Dimensions(MapSize.Standard, 16f / 9f);
        TestSaat.Mit(saat, () => sim.NewWorld(w, h, SPIELER, StartingCapital.Reich, 12));
        sim.EnterWorld();
        for (int o = 0; o < SPIELER; o++)
        {
            sim.tileMap.UpdateFogOfWarForPlayer(o, sim.units);
            sim.ActivateAi(new EconomyAi(AiProfile.Sparta), o);
        }
        return sim;
    }

    private static void NurSichtbares(MapStyle land, int saat)
    {
        var sim = Spiel(land, saat);
        var map = sim.tileMap;
        var welt = new WorldFeed(sim);
        var sicht = Enumerable.Range(0, SPIELER).Select(o => new PlayerFeed(welt, o)).ToArray();
        var start = sicht.Select(f => GameStart.Decode(f.Start())).ToArray();
        var client = start.Select(s => new SnapshotDecoder(s.Tiles)).ToArray();
        var gesehen = new int[SPIELER];

        // Die Karte beim Start verrät weder Tiere noch fremde Startplätze
        for (int i = 0; i < map.Width * map.Height; i++)
        {
            var t = map.GetTile(i % map.Width, i / map.Width);
            var k = start[0].Tiles.AsSpan(i * TileField.Count, TileField.Count);
            Assert.False(((FoodSource)k[TileField.Food]).IsWild());
            if (t.Food.IsWild()) Assert.Equal(0, k[TileField.Resource]);
            if (t.Building != null) Assert.Equal(3, k[TileField.Flags]);
        }

        var ereignisse = new List<SimEvent>();
        for (int takt = 1; takt <= 20 * 60 * 9 && !sim.GameOver; takt++)
        {
            sim.Step(0.05f);
            ereignisse.AddRange(sim.TakeEvents());
            if (takt % 20 != 0) continue;
            welt.Refresh();
            welt.RefreshTiles();
            for (int o = 0; o < SPIELER; o++)
            {
                client[o].Apply(sicht[o].Snapshot((uint)takt, tiles: true));
                Pruefe(sim, o, client[o], ref gesehen[o]);
                if (sicht[o].Events(ereignisse) is { } bytes)
                    PruefeEreignisse(sim, o, NetEvent.Decode(bytes));
            }
            ereignisse.Clear();
        }
        if (land != MapStyle.Wiking)   // dort trennt das Meer die Spieler noch
            Assert.Contains(gesehen, n => n > 0);   // sonst hätte der Test nichts Fremdes geprüft
    }

    [Fact]
    public void Wer_an_Bord_ist_was_er_traegt_und_wohin_er_will_bleibt_fremden_verborgen()
    {
        var sim = Spiel(MapStyle.Europa, 41);
        var map = sim.tileMap;
        var tc = sim.TownCenterOf(0);
        var schiff = map.AddUnit(AgeOfEvolutions.Core.Data.UnitType.TransportShip, tc.X - 1, tc.Y - 1, 1);
        var gast = new Unit(AgeOfEvolutions.Core.Data.UnitType.Militia, 1) { NetId = 900_000, Position = schiff.Position };
        schiff.Passengers.Add(gast);
        schiff.AttackTarget = sim.TownCenterOf(2);   // liegt für Spieler 0 im Nebel
        var welt = new WorldFeed(sim);
        SnapshotDecoder Sicht(int owner)
        {
            var feed = new PlayerFeed(welt, owner);
            var client = new SnapshotDecoder(GameStart.Decode(feed.Start()).Tiles);
            client.Apply(feed.Snapshot(1, true));
            return client;
        }
        var fremd = Sicht(0);
        Assert.Equal(0, fremd.Entities[schiff.NetId].Fields[UnitField.Target]);
        Assert.False(fremd.Entities.ContainsKey(gast.NetId));
        foreach (int owner in new[] { 1, PlayerFeed.SPECTATOR })
        {
            var client = Sicht(owner);
            Assert.Equal(schiff.AttackTarget.NetId, client.Entities[schiff.NetId].Fields[UnitField.Target]);
            Assert.Equal(schiff.NetId, client.Entities[gast.NetId].Fields[UnitField.Ship]);
        }
    }

    // Unabhängig von PlayerFeed: aus der Simulation selbst, was dieser Spieler sehen darf
    private static void Pruefe(GameSimulation sim, int owner, SnapshotDecoder client, ref int fremde)
    {
        var map = sim.tileMap;
        bool Sicht(int x, int y) => map.IsTileVisible(x, y, owner);
        var soll = new HashSet<int>();
        foreach (var u in sim.units.Where(u => u.State != UnitState.Dead))
        {
            var c = map.WorldToGrid(u.Position);
            if (u.OwnerId == owner || Sicht((int)c.X, (int)c.Y)) soll.Add(u.NetId);
            if (u.OwnerId == owner && u.IsShip) soll.UnionWith(u.Passengers.Select(p => p.NetId));
        }
        foreach (var b in map.Buildings)
            if (b.OwnerId == owner || Enumerable.Range(0, b.Width * b.Height).Any(i => Sicht(b.X + i % b.Width, b.Y + i / b.Width)))
                soll.Add(b.NetId);
        for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
                if (map.GetTile(x, y) is { Animal: { } a } t && t.Food.IsWild() && Sicht(x, y))
                    soll.Add(a.NetId);
        var ist = client.Entities.Values.Where(e => e.Kind != EntityKind.Relic).Select(e => e.NetId).ToHashSet();
        Assert.True(soll.SetEquals(ist), $"Spieler {owner}, {sim.GameSeconds:0} s: zu viel {string.Join(",", ist.Except(soll))}, es fehlt {string.Join(",", soll.Except(ist))}");

        var leute = sim.units.ToDictionary(u => u.NetId);
        foreach (var e in client.Entities.Values)
        {
            if (e.Kind == EntityKind.Relic)
                Assert.True(Sicht(e.Fields[RelicField.X], e.Fields[RelicField.Y]));
            if (e.Kind != EntityKind.Unit || e.Fields[UnitField.Owner] == owner) continue;
            fremde++;
            Assert.Equal(leute[e.NetId].Health, e.Fields[UnitField.Hp]);
            Assert.Equal(leute[e.NetId].OwnerId, e.Fields[UnitField.Owner]);
            int ziel = e.Fields[UnitField.Target];
            Assert.True(ziel <= 0 || ist.Contains(ziel), "das Ziel einer fremden Einheit liegt im Nebel");
        }
    }

    private static void PruefeEreignisse(GameSimulation sim, int owner, NetEvent[] ereignisse)
    {
        foreach (var e in ereignisse)
            if (e.Kind is (byte)NetEventKind.Sound)
                Assert.True(sim.tileMap.IsTileVisible(e.Values[0] / WorldFeed.STEPS_PER_TILE, e.Values[1] / WorldFeed.STEPS_PER_TILE, owner));
            else if (e.Kind is (byte)NetEventKind.UnitDied && e.Values[2] != owner)
                Assert.True(sim.tileMap.IsTileVisible(e.Values[3] / WorldFeed.STEPS_PER_TILE, e.Values[4] / WorldFeed.STEPS_PER_TILE, owner));
    }

    [Fact]
    public void Der_Client_kennt_sichtbare_Kacheln_genau_und_verdeckte_wie_zuletzt_gesehen()
    {
        var sim = Spiel(MapStyle.Europa, 21);
        var welt = new WorldFeed(sim);
        var sicht = new PlayerFeed(welt, 0);
        var client = new SnapshotDecoder(GameStart.Decode(sicht.Start()).Tiles);
        var zuletzt = (int[])client.Tiles.Clone();
        for (int takt = 1; takt <= 20 * 60 * 6; takt++)
        {
            sim.Step(0.05f);
            if (takt % 40 != 0) continue;
            welt.Refresh();
            welt.RefreshTiles();
            client.Apply(sicht.Snapshot((uint)takt, tiles: true));
            for (int i = 0; i < welt.TileCount; i++)
                if (sim.tileMap.IsTileVisible(i % sim.tileMap.Width, i / sim.tileMap.Width, 0))
                    welt.Tiles.Slice(i * TileField.Count, TileField.Count).CopyTo(zuletzt.AsSpan(i * TileField.Count));
            Assert.Equal(zuletzt, client.Tiles);
        }
        // Wer wiederkommt, bekommt genau diesen Stand und wieder alle Objekte
        Assert.Equal(zuletzt, GameStart.Decode(sicht.Start()).Tiles);
        var neu = new SnapshotDecoder((int[])zuletzt.Clone());
        neu.Apply(sicht.Snapshot(1, tiles: false));
        Assert.Equal(client.Entities.Keys.Order(), neu.Entities.Keys.Order());
    }

    [Fact]
    public void Private_Daten_stimmen_und_Zuschauer_bekommen_keine()
    {
        var sim = Spiel(MapStyle.Europa, 31);
        var welt = new WorldFeed(sim);
        var sicht = new PlayerFeed(welt, 2);
        var zahlen = Array.Empty<int>();
        for (int takt = 1; takt <= 20 * 60 * 8; takt++)
        {
            sim.Step(0.05f);
            if (takt % 4 != 0) continue;
            if (sicht.Private() is { } bytes) zahlen = IntDelta.Decode(MessageType.PrivateState, zahlen, bytes);
        }
        var ich = PrivateState.Read(zahlen);
        var p = sim.players[2];
        Assert.Equal(new[] { Resource(0), Resource(1), Resource(2), Resource(3) }, ich.Resources);
        Assert.Equal((p.PopulationCount, p.PopulationLimit, p.Ages.Current, p.Ages.Target), (ich.Population, ich.PopulationLimit, ich.Age, ich.NextAge));
        Assert.Equal(p.Techs.ToState().Researched, ich.Techs);
        foreach (var w in ich.Work)
        {
            var b = sim.tileMap.Buildings.Single(b => b.NetId == w.NetId);
            Assert.Equal(2, b.OwnerId);
            Assert.Equal(b.Training.Units, w.Training);
            Assert.Equal(b.Research.Current, w.Research);
        }
        Assert.Null(new PlayerFeed(welt, PlayerFeed.SPECTATOR).Private());
        for (int n = 0; n < zahlen.Length; n++)   // auch unvollständig nur Protokollfehler
            try { PrivateState.Read(zahlen[..n]); } catch (ProtocolException) { }

        int Resource(int i) => p.Resources[new[] { AoE.Core.Entities.Resource.Food, AoE.Core.Entities.Resource.Wood, AoE.Core.Entities.Resource.Gold, AoE.Core.Entities.Resource.Stone }[i]];
    }
}
