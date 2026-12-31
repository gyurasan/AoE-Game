using AgeOfEvolutions.Core.AI;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using Xunit;
using Building = AgeOfEvolutions.Core.Data.Building;
using Unit = AgeOfEvolutions.Core.Data.Unit;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AoE.Tests;

/// <summary>Teams (docs/Plan-Koop.md): Spieler 0 und 1 gegen 2 und 3.</summary>
public abstract class KoopWelt
{
    protected readonly GameSimulation Sim;

    protected KoopWelt()
    {
        Sim = Neu(0, 0, 1, 1);
    }

    protected static GameSimulation Neu(params int[] teams)
    {
        var sim = new GameSimulation(MapSize.Test) { EndsWithViewer = false };
        TestSaat.Mit(4711, () => sim.NewWorld(96, 96, teams.Length, StartingCapital.Reich, 0));
        for (int i = 0; i < teams.Length; i++)
            sim.players[i].Team = teams[i];
        sim.EnterWorld();
        for (int i = 0; i < teams.Length; i++)
            sim.tileMap.UpdateFogOfWarForPlayer(i, sim.units);
        return sim;
    }

    protected static bool Sieht(GameSimulation sim, int spieler, int wessenZentrum)
    {
        var tc = sim.TownCenterOf(wessenZentrum);
        return sim.tileMap.IsTileVisible(tc.X, tc.Y, spieler);
    }

    protected Unit Neue(UnitType typ, int owner, int dx)
    {
        var tc = Sim.TownCenterOf(0);
        var u = Sim.tileMap.AddUnit(typ, tc.X + dx, tc.Y + 5, owner);
        Sim.players[owner].AddUnit(u);
        return u;
    }
}

public class KoopRegelTests : KoopWelt
{
    [Fact]
    public void Ohne_Teams_ist_jeder_gegen_jeden()
    {
        var sim = new GameSimulation(MapSize.Test);
        TestSaat.Mit(4711, () => sim.NewWorld(96, 96, 3, StartingCapital.Reich, 0));
        Assert.True(sim.Allied(1, 1));
        Assert.False(sim.Allied(0, 1));
        Assert.False(sim.Allied(1, 2));
        Assert.False(sim.Allied(0, -1));
        Assert.False(sim.Allied(7, 0));
    }

    [Fact]
    public void Verbuendete_teilen_die_Sicht_Gegner_nicht()
    {
        Assert.True(Sieht(Sim, 0, 1));
        Assert.True(Sieht(Sim, 1, 0));
        Assert.False(Sieht(Sim, 0, 2));
        Assert.False(Sieht(Sim, 3, 0));
        Assert.False(Sieht(Neu(0, 1, 2, 3), 0, 1));
    }

    [Fact]
    public void Das_Team_spielt_weiter_bis_alle_besiegt_sind()
    {
        Sim.Surrender(0);
        Assert.False(Sim.GameOver);
        Assert.True(Sim.players[0].Defeated);
        Assert.False(Sieht(Sim, 0, 2));   // sonst könnte er dem Partner die Karte verraten

        Sim.Surrender(2);
        Assert.False(Sim.GameOver);
        Sim.Surrender(3);
        Assert.True(Sim.GameOver);
        Assert.Equal(1, Sim.Winner);
        Assert.True(Sim.Won(0));   // auch wer vorher gefallen ist
        Assert.True(Sim.Won(1));
        Assert.False(Sim.Won(2));
    }

    [Fact]
    public void Ist_das_ganze_Team_besiegt_sehen_alle_darin_die_Karte()
    {
        var sim = Neu(0, 0, 1, 2);
        sim.Surrender(0);
        sim.Surrender(1);
        Assert.False(sim.GameOver);
        Assert.True(Sieht(sim, 0, 2));
        Assert.True(Sieht(sim, 1, 3));
        Assert.False(sim.Won(0));
    }

    [Fact]
    public void Am_eigenen_Bildschirm_endet_das_Spiel_erst_mit_dem_ganzen_Team()
    {
        var sim = Neu(0, 0, 1, 2);
        sim.EndsWithViewer = true;
        sim.Surrender(0);
        Assert.False(sim.GameOver);
        sim.Surrender(1);
        Assert.True(sim.GameOver);
        Assert.Null(sim.Winner);
    }
}

public class KoopKampfTests : KoopWelt
{
    [Fact]
    public void Soldaten_suchen_sich_nur_echte_Gegner()
    {
        var eigener = Neue(UnitType.Militia, 0, 0);
        Neue(UnitType.Militia, 1, 1);
        float weit = 10 * Sim.tileMap.TileSize;
        Assert.Null(Sim.NearestLiveEnemy(eigener, weit));
        var gegner = Neue(UnitType.Militia, 2, 4);
        Assert.Same(gegner, Sim.NearestLiveEnemy(eigener, weit));
    }

    [Fact]
    public void Ein_Klick_greift_Verbuendete_nicht_an()
    {
        var eigener = Neue(UnitType.Militia, 0, 0);
        var partner = Neue(UnitType.Militia, 1, 3);
        var gegner = Neue(UnitType.Militia, 2, 6);
        Assert.Null(Sim.EnemyUnitAt(Sim.tileMap.WorldToGrid(partner.Position), 0));
        Assert.Same(gegner, Sim.EnemyUnitAt(Sim.tileMap.WorldToGrid(gegner.Position), 0));

        Sim.tileMap.RevealTo(0);
        Sim.IssueCommand(0, new List<Unit> { eigener }, Mitte(Sim.TownCenterOf(1)));
        Assert.Null(eigener.AttackTarget);
        Sim.IssueCommand(0, new List<Unit> { eigener }, Mitte(Sim.TownCenterOf(2)));
        Assert.Same(Sim.TownCenterOf(2), eigener.AttackTarget);
    }

    [Fact]
    public void Der_Server_lehnt_Angriffe_auf_Verbuendete_ab()
    {
        var eigener = Neue(UnitType.Militia, 0, 0);
        var partner = Neue(UnitType.Militia, 1, 3);
        Sim.Enqueue(new Command.AttackUnit(0, new[] { eigener.NetId }, partner.NetId));
        Sim.Enqueue(new Command.AttackBuilding(0, new[] { eigener.NetId }, Sim.TownCenterOf(1).NetId));
        Sim.Step(0.05f);
        Assert.Null(eigener.UnitTarget);
        Assert.Null(eigener.AttackTarget);
    }

    [Fact]
    public void Moenche_bekehren_keine_Verbuendeten()
    {
        var moench = Neue(UnitType.Monk, 0, 0);
        Assert.Equal(0, Sim.ConvertUnits(new List<Unit> { moench }, Neue(UnitType.Militia, 1, 2)));
        Assert.Equal(1, Sim.ConvertUnits(new List<Unit> { moench }, Neue(UnitType.Militia, 2, 3)));
    }

    [Fact]
    public void Wurfgeschosse_verschonen_Verbuendete()
    {
        var katapult = Neue(UnitType.Catapult, 0, 0);
        var partner = Neue(UnitType.Militia, 1, 3);
        var gegner = Neue(UnitType.Militia, 2, 3);
        int voll = partner.Health, vollGegner = gegner.Health;
        Sim.ApplySiegeSplash(katapult, partner.Position, 5);
        Assert.Equal(voll, partner.Health);
        Assert.Equal(vollGegner - 5, gegner.Health);
    }

    [Fact]
    public void Der_Computergegner_sieht_im_Partner_keinen_Feind()
    {
        Neue(UnitType.Militia, 1, 1);
        var bridge = new AiBridge(Sim) { Owner = 0 };
        Assert.Empty(bridge.VisibleEnemies());
        Neue(UnitType.Militia, 2, 2);
        Assert.Equal(2, Assert.Single(bridge.VisibleEnemies()).Owner);
    }

    [Fact]
    public void Untaetige_Soldaten_lassen_Verbuendete_in_Ruhe()
    {
        var eigener = Neue(UnitType.Militia, 0, 0);
        var partner = Neue(UnitType.Militia, 1, 2);
        for (int i = 0; i < 100; i++)
            Sim.Step(0.05f);
        Assert.Null(eigener.UnitTarget);
        Assert.Null(partner.UnitTarget);
    }

    private static Vector2 Mitte(Building b) => new(b.X + b.Width / 2, b.Y + b.Height / 2);
}
