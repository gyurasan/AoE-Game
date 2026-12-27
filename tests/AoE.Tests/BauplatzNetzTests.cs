using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Microsoft.Xna.Framework;
using Xunit;

namespace AoE.Tests;

/// <summary>Was dem Spieler online als freier Bauplatz gezeigt wird, lehnt der Server nicht ab (Nutzer 2026-12-26).</summary>
public class BauplatzNetzTests
{
    private static GameSimulation Neu(bool netz)
    {
        var sim = new GameSimulation(MapSize.Test) { RemoteOrders = netz };
        TestSaat.Mit(4711, () => sim.NewWorld(64, 64, 2, StartingCapital.Reich, 0));
        sim.EnterWorld();
        sim.tileMap.UpdateFogOfWarForPlayer(0, sim.units);
        return sim;
    }

    /// <summary>Ein Hausplatz, der bis auf den Nebel passt.</summary>
    private static Vector2 Platz(GameSimulation sim, System.Func<int, int, bool> kachel)
    {
        var m = sim.tileMap;
        for (int x = 2; x < m.Width - 4; x++)
            for (int y = 2; y < m.Height - 4; y++)
                if (m.CanPlaceBuilding(x, y, 2) && m.GetTile(x, y).Type == TileType.Grassland && kachel(x, y)
                    && !sim.units.Any(u => Vector2.Distance(m.WorldToGrid(u.Position), new Vector2(x, y)) < 4))
                    return new Vector2(x, y);
        throw new System.InvalidOperationException("kein Platz");
    }

    private static WildAnimal Hase(GameSimulation sim, Vector2 ort)
    {
        var t = sim.tileMap.GetTile((int)ort.X, (int)ort.Y);
        t.Food = FoodSource.Rabbit;
        t.ResourceType = Resource.Food;
        t.ResourceAmount = 50;
        t.Animal = new WildAnimal { NetId = 99999 };
        sim.tileMap.RebuildWildAnimals();
        return t.Animal;
    }

    private static int Baue(GameSimulation sim, Vector2 p)
        => sim.Apply(new Command.Build(0, BuildingType.House, (int)p.X, (int)p.Y,
                                       sim.units.Where(u => u.OwnerId == 0).Select(u => u.NetId).Take(1).ToArray()));

    [Theory, InlineData(false), InlineData(true)]
    public void Ein_unsichtbares_Tier_weicht_dem_Haus_aus(bool netz)
    {
        var sim = Neu(netz);
        var m = sim.tileMap;
        m.RestoreExplored(0, new string('1', m.Width * m.Height));   // erkundet, aber nicht in Sicht
        var p = Platz(sim, (x, y) => !m.IsTileVisible(x, y, 0) && !m.IsTileVisible(x + 1, y + 1, 0));
        var hase = Hase(sim, p);
        Assert.True(sim.CanPlace(0, BuildingType.House, p));
        Assert.Equal(1, Baue(sim, p));
        var neu = Enumerable.Range(0, m.Width).SelectMany(x => Enumerable.Range(0, m.Height).Select(y => m.GetTile(x, y))).Single(t => t.Animal == hase);
        Assert.True(string.IsNullOrEmpty(neu.Building));
        Assert.Equal((FoodSource.Rabbit, 50), (neu.Food, neu.ResourceAmount));
        Assert.False(m.IsWalkable((int)p.X, (int)p.Y));
        for (int i = 0; i < 400; i++) m.UpdateRabbits(0.05f);   // es lebt weiter
    }

    [Fact]
    public void Ein_sichtbares_Tier_haelt_den_Bauplatz_besetzt()
    {
        var sim = Neu(false);
        var p = Platz(sim, (x, y) => Enumerable.Range(0, 4).All(i => sim.tileMap.IsTileVisible(x + i % 2, y + i / 2, 0)));
        Hase(sim, p);
        Assert.False(sim.CanPlace(0, BuildingType.House, p));
        Assert.Equal(0, Baue(sim, p));
    }

    [Fact]
    public void Der_Server_laesst_genau_eine_Kachel_Nebelrand_zu()
    {
        foreach (var (netz, abstand, erwartet) in new[] { (true, 1, 1), (true, 2, 0), (false, 1, 0) })
        {
            var sim = Neu(netz);
            var m = sim.tileMap;
            int Nebel(int x, int y) => Enumerable.Range(0, 4).Max(i => Enumerable.Range(0, 4).First(r => r == 3
                || Enumerable.Range(-r, 2 * r + 1).Any(a => Enumerable.Range(-r, 2 * r + 1).Any(b => m.IsTileExplored(x + i % 2 + a, y + i / 2 + b, 0)))));
            var p = Platz(sim, (x, y) => Nebel(x, y) == abstand);
            Assert.False(sim.CanPlace(0, BuildingType.House, p));   // angezeigt wird er nie als frei
            Assert.Equal(erwartet, Baue(sim, p));
        }
    }
}
