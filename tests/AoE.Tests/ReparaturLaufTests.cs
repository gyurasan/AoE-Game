using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Core.Simulation;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Microsoft.Xna.Framework;
using Xunit;
using Resource = AoE.Core.Entities.Resource;
using Unit = AgeOfEvolutions.Core.Data.Unit;
using UnitState = AoE.Core.Entities.UnitState;

namespace AoE.Tests;

/// <summary>Nutzer 2026-12-26 (online, Tempo 200 %): „und ich kann gebäude [nicht] mehr reparieren“.</summary>
public class ReparaturLaufTests
{
    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    [InlineData(2.4f)]
    [InlineData(3f)]
    public void Ein_Klick_mit_Dorfbewohnern_repariert(float tempo)
    {
        var sim = new GameSimulation(MapSize.Standard, MapStyle.Europa) { EndsWithViewer = false, _unitSpeed = tempo, _productionSpeed = 2f };
        TestSaat.Mit(3, () => sim.NewWorld(120, 68, 2, StartingCapital.Reich, 0));
        sim.EnterWorld();
        var map = sim.tileMap;
        sim.players[0].Resources.Add(Resource.Wood, 5000);
        sim.players[0].Resources.Add(Resource.Stone, 5000);
        var leute = sim.units.Where(u => u.OwnerId == 0 && u.Type == UnitType.Villager).Take(3).ToList();
        var tc = sim.TownCenterOf(0);
        var gebaeude = new List<AgeOfEvolutions.Core.Data.Building> { tc };
        foreach (var typ in new[] { BuildingType.House, BuildingType.MiningCamp, BuildingType.Tower, BuildingType.LumberCamp })
        {
            int g = typ == BuildingType.Tower ? 1 : 2;
            var platz = Enumerable.Range(3, 9).SelectMany(r => Enumerable.Range(-r, 2 * r + 1).SelectMany(d => new[] { (tc.X + d, tc.Y - r), (tc.X + d, tc.Y + 3 + r), (tc.X - r, tc.Y + d), (tc.X + 3 + r, tc.Y + d) }))
                .First(p => Enumerable.Range(-1, g + 2).All(i => Enumerable.Range(-1, g + 2).All(j => map.IsWalkable(p.Item1 + i, p.Item2 + j) && map.GetTile(p.Item1 + i, p.Item2 + j).ResourceType == null)));
            gebaeude.Add(map.AddBuilding(platz.Item1, platz.Item2, GameSimulation.BuildingName(typ), 0, g));
        }
        for (int i = 0; i < 20; i++) sim.Step(0.05f);
        var schlecht = new List<string>();
        for (int runde = 0; runde < 6; runde++)
            foreach (var b in gebaeude)
            {
                b.Health = b.MaxHealth / 3;
                sim.Apply(new Command.Order(0, leute.Select(u => u.NetId).ToArray(), b.X + runde % b.Width, b.Y + runde % b.Height));
                int takte = 0;
                while (b.Health < b.MaxHealth && takte++ < 20 * 90) sim.Step(0.05f);
                if (b.Health < b.MaxHealth)
                    schlecht.Add($"{b.Type} {b.Health}/{b.MaxHealth} Auftrag {b.Repair != null}: " + string.Join(", ", leute.Select(u => $"{u.State} {u.Position / map.TileSize} Weg {u.Path.Count}")));
            }
        Assert.True(schlecht.Count == 0, $"Tempo {tempo}, {schlecht.Count} von 30: " + string.Join("\n", schlecht.Take(6)));
    }
}
