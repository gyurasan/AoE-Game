using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using Microsoft.Xna.Framework;
using Xunit;
using GatherJob = AoE.Core.Economy.GatherJob;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using Position = AoE.Core.Entities.Position;
using Resource = AoE.Core.Entities.Resource;
using AoE.Core.Economy;

namespace AoE.Tests;

/// <summary>
/// Holzfäller stehen am Baum, auch wenn daneben ein Haus steht (Nutzer 2026-12-27: „was hacken hier die Dorfbewohner?“).
/// Schräg zum Baum liegt der Arbeitspunkt auf der Ecke von vier Kacheln; gehört eine davon einem Haus, blieben sie
/// in der Mitte ihrer Kachel stehen, fast anderthalb Kacheln vom Baum entfernt, und schlugen ins Leere.
/// </summary>
public class HolzfaellerStandTests
{
    [Theory]
    [InlineData(-1, 1)]
    [InlineData(1, 1)]
    [InlineData(-1, -1)]
    [InlineData(1, -1)]
    public void Neben_einem_Haus_steht_der_Holzfaeller_trotzdem_am_Baum(int dx, int dy)
    {
        var sim = new GameSimulation(MapSize.Test);
        TestSaat.Mit(4711, () => sim.NewWorld(64, 64, 2, StartingCapital.Reich, 0));
        sim.EnterWorld();
        var karte = sim.tileMap;
        var (x, y) = Enumerable.Range(6, karte.Width - 12).SelectMany(a => Enumerable.Range(6, karte.Height - 12).Select(b => (a, b)))
            .First(p => Enumerable.Range(-3, 7).All(i => Enumerable.Range(-3, 7).All(j =>
                karte.GetTile(p.a + i, p.b + j) is { Type: TileType.Grassland, ResourceType: null, Animal: null } && karte.IsWalkable(p.a + i, p.b + j))));
        var baum = karte.GetTile(x, y);
        baum.Type = TileType.Forest;
        baum.ResourceType = Resource.Wood;
        baum.ResourceStart = baum.ResourceAmount = 100;
        // Häuser auf den beiden Kacheln zwischen ihm und dem Baum, so dass nur die Ecke bleibt
        karte.AddBuilding(x, dy > 0 ? y + 1 : y - 2, "Haus", 0, 2 - (dx > 0 ? 1 : 0));

        var bauer = sim.units.First(u => u.OwnerId == 0 && u.Type == UnitType.Villager);
        bauer.Position = karte.GridToWorld(new Vector2(x + dx, y + dy));
        bauer.Job = new GatherJob(0, Resource.Wood, new Position(x, y));
        sim.FollowJob(bauer);
        for (int i = 0; i < 400 && bauer.Job?.Phase != GatherPhase.Gathering; i++)
            sim.UpdateUnits(0.05f);

        Assert.Equal(GatherPhase.Gathering, bauer.Job?.Phase);
        float kacheln = Vector2.Distance(bauer.Position, karte.GridToWorld(new Vector2(x, y))) / karte.TileSize;
        Assert.True(kacheln < 0.85f, $"{kacheln:0.00} Kacheln vom Baum entfernt");
        Assert.True(karte.IsWalkable((int)karte.WorldToGrid(bauer.Position).X, (int)karte.WorldToGrid(bauer.Position).Y));
    }
}
