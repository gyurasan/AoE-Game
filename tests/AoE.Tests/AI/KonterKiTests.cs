using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Der Computergegner kontert (F2, Nutzer 2026-12-17 „ok, mach weiter“): die eingebaute KI merkt
/// sich das zuletzt gesehene gegnerische Heer (sichtbare Soldaten, keine Dorfbewohner, keine
/// Gebäude) und wählt danach über <see cref="CounterChoice"/>: Speerkämpfer statt Milizen gegen
/// Reiter, Plänkler statt Bogenschützen gegen Schützen, ab der Ritterzeit Ritter statt Späher.
/// Sieht sie gerade keine Soldaten, gilt das alte Bild weiter.
/// </summary>
public class KonterKiTests
{
    private static FakeWorld Welt(Age age, ResourceVector? vorrat = null)
    {
        var w = new FakeWorld { Age = age, PopulationCount = 10, PopulationCapacity = 60,
                                Resources = vorrat ?? new ResourceVector(3000, 3000, 3000, 3000) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        w.AddBuilding(BuildingType.Barracks, 20, 10, complete: true);
        w.AddBuilding(BuildingType.ArcheryRange, 10, 20, complete: true);
        w.AddBuilding(BuildingType.Stable, 20, 20, complete: true);
        return w;
    }

    private static void Feinde(FakeWorld w, UnitKind art, int anzahl)
    {
        for (int i = 0; i < anzahl; i++)
            w.AddEnemy(new EnemyInfo(50 + i, 50, IsBuilding: false, Health: 40, Kind: art));
    }

    private static void Tick(EconomyAi ki, FakeWorld w)
    {
        w.Log.Clear();
        ki.Tick(w, w, 0.5f, new AiContext(1));
    }

    private static string Log(FakeWorld w) => string.Join(" ", w.Log);

    [Fact]
    public void Normal_bildet_Speerkaempfer_gegen_Reiter()
    {
        var w = Welt(Age.Feudal);
        Feinde(w, UnitKind.Cavalry, 3);
        Feinde(w, UnitKind.Militia, 2);
        Tick(new EconomyAi(AiProfile.Standard), w);
        Assert.Contains("soldier(Barracks,Spearman)", w.Log);
        Assert.DoesNotContain("soldier(Barracks,Militia)", w.Log);
    }

    [Fact]
    public void Ohne_Reiter_und_in_der_Dunklen_Zeit_Miliz()
    {
        var w = Welt(Age.Feudal);
        Feinde(w, UnitKind.Militia, 5);
        Tick(new EconomyAi(AiProfile.Standard), w);
        Assert.Contains("soldier(Barracks,Militia)", w.Log);

        var dunkel = Welt(Age.Dark);
        Feinde(dunkel, UnitKind.Cavalry, 4);
        Tick(new EconomyAi(AiProfile.Standard), dunkel);
        Assert.Contains("soldier(Barracks,Militia)", dunkel.Log);
        Assert.DoesNotContain("soldier(Barracks,Spearman)", dunkel.Log);
    }

    [Fact]
    public void Die_KI_merkt_sich_das_letzte_Bild()
    {
        var ki = new EconomyAi(AiProfile.Standard);
        var w = Welt(Age.Feudal);
        Feinde(w, UnitKind.Knight, 3);
        Tick(ki, w);
        Assert.Contains("soldier(Barracks,Spearman)", w.Log);

        // nichts mehr zu sehen, nur Dorfbewohner und ein Gebäude: das Bild bleibt
        w.ClearEnemies();
        Feinde(w, UnitKind.Villager, 4);
        w.AddEnemy(new EnemyInfo(55, 55, IsBuilding: true, Health: 600));
        Tick(ki, w);
        Assert.True(w.Log.Contains("soldier(Barracks,Spearman)"), Log(w));

        // jetzt nur Milizen: das neue Bild gilt
        w.ClearEnemies();
        Feinde(w, UnitKind.Militia, 4);
        Tick(ki, w);
        Assert.True(w.Log.Contains("soldier(Barracks,Militia)"), Log(w));
        Assert.DoesNotContain("soldier(Barracks,Spearman)", w.Log);
    }

    [Fact]
    public void Sparta_bildet_Plaenkler_gegen_Schuetzen()
    {
        var w = Welt(Age.Feudal);
        Feinde(w, UnitKind.Archer, 3);
        Feinde(w, UnitKind.Skirmisher, 1);
        Tick(new EconomyAi(AiProfile.Sparta), w);
        Assert.True(w.Log.Contains("soldier(ArcheryRange,Skirmisher)"), Log(w));
        Assert.DoesNotContain("soldier(ArcheryRange,Archer)", w.Log);
    }

    [Fact]
    public void Sparta_bildet_ab_der_Ritterzeit_Ritter_wenn_Gold_da_ist()
    {
        var w = Welt(Age.Castle);
        Tick(new EconomyAi(AiProfile.Sparta), w);
        Assert.True(w.Log.Contains("soldier(Stable,Knight)"), Log(w));
        Assert.DoesNotContain("soldier(Stable,Cavalry)", w.Log);

        var arm = Welt(Age.Castle, new ResourceVector(3000, 3000, 20, 3000));
        Tick(new EconomyAi(AiProfile.Sparta), arm);
        Assert.True(arm.Log.Contains("soldier(Stable,Cavalry)"), Log(arm));
        Assert.DoesNotContain("soldier(Stable,Knight)", arm.Log);

        var feudal = Welt(Age.Feudal);
        Tick(new EconomyAi(AiProfile.Sparta), feudal);
        Assert.True(feudal.Log.Contains("soldier(Stable,Cavalry)"), Log(feudal));
    }

    [Fact]
    public void Geladenes_Lagebild_gehoert_zur_neuen_KI()
    {
        // Beim Laden stehen noch keine KI-Agenten: LoadContent erzeugt sie erst nach
        // RestoreWorld. Das gespeicherte Bild muss deshalb beim Aktivieren ankommen.
        var stand = new SaveGame();
        stand.Players.Add(new PlayerSave { Id = 0 });
        stand.Players.Add(new PlayerSave { Id = 1, AiSeen = new EnemyPicture(5, 3, 1) });
        var screen = new RTSGameplayScreen(stand);
        var ki = new EconomyAi(AiProfile.Standard);

        screen.ActivateAi(ki, owner: 1);

        Assert.Equal(new EnemyPicture(5, 3, 1), ki.Seen);
    }

    [Fact]
    public void Lagebild_uebersteht_Speichern_Json_und_Laden()
    {
        // Den vollständigen Spielstand-Zyklus prüfen, nicht nur ActivateAi. Der
        // Spielbildschirm bleibt für die Grafik aus und die Welt wird über die
        // vorhandenen privaten Felder aufgebaut - derselbe Weg wie in tools/spielablauf.
        var map = new TileMap(32, 32, 32, MapSettings.Default, MapStyle.Europa);
        map.StartSeasons(new AoE.Core.World.SeasonClock(1200f), 0);
        var p1 = new AgeOfEvolutions.Core.Data.Player(0, "Spieler", "Briten");
        var p2 = new AgeOfEvolutions.Core.Data.Player(1, "Gegner", "Azteken");
        var screen = new RTSGameplayScreen();
        Set(screen, "tileMap", map);
        Set(screen, "player1", p1);
        Set(screen, "player2", p2);
        Set(screen, "units", map.Units);
        Set(screen, "gatherWorld", new TileMapGatherWorld(map));
        var ki = new EconomyAi(AiProfile.Standard) { Seen = new EnemyPicture(5, 3, 1) };
        screen.ActivateAi(ki, owner: 1);

        var stand = Invoke<SaveGame>(screen, "CaptureSave");
        var json = SaveGameStore.Serialize(stand);
        var geladen = SaveGameStore.Deserialize(json);
        Assert.Equal(new EnemyPicture(5, 3, 1), geladen.Players[1].AiSeen);

        var neuerBildschirm = new RTSGameplayScreen(geladen);
        RestoreWorld(neuerBildschirm, geladen);
        var neueKi = new EconomyAi(AiProfile.Standard);
        neuerBildschirm.ActivateAi(neueKi, owner: 1);

        Assert.Equal(new EnemyPicture(5, 3, 1), neueKi.Seen);

        // Ohne sichtbare Feinde muss das geladene Bild die Ausbildung weiterhin steuern.
        var welt = Welt(Age.Feudal);
        Tick(neueKi, welt);
        Assert.Contains("soldier(Barracks,Spearman)", welt.Log);
    }

    private static void Set(RTSGameplayScreen screen, string name, object value)
        => typeof(RTSGameplayScreen)
            .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(screen, value);

    private static T Invoke<T>(RTSGameplayScreen screen, string name)
        => (T)typeof(RTSGameplayScreen)
            .GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(screen, null)!;

    private static void RestoreWorld(RTSGameplayScreen screen, SaveGame save)
        => typeof(RTSGameplayScreen)
            .GetMethod("RestoreWorld", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(screen, new object[] { save });

    [Fact]
    public void Sparta_Rueckfall_Miliz_kontert_ebenso()
    {
        // alle Anteile erfüllt: die Rückfallregel bildet in der Kaserne weiter aus - gegen Reiter Speere
        var w = Welt(Age.Feudal);
        // 10 Soldaten, Soll 30: Nahkampf 3 ≥ 0,25·11, Bogen 4 ≥ 0,35·11, Reiter 3 ≥ 0,25·11 - kein
        // Fehlbetrag; Nahkampf 3 unter dem Deckel 8 → Rückfallregel Kaserne
        for (int i = 0; i < 3; i++) w.AddSoldier(30, 30, UnitKind.Militia);
        for (int i = 0; i < 4; i++) w.AddSoldier(30, 30, UnitKind.Archer);
        for (int i = 0; i < 3; i++) w.AddSoldier(30, 30, UnitKind.Cavalry);
        Feinde(w, UnitKind.Cavalry, 3);
        Tick(new EconomyAi(AiProfile.Sparta), w);
        Assert.DoesNotContain("soldier(Barracks,Militia)", w.Log);
        Assert.True(w.Log.Contains("soldier(Barracks,Spearman)"), Log(w));
    }
}
