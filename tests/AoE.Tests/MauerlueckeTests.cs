using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Core.Simulation;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using Xunit;
using UnitState = AoE.Core.Entities.UnitState;

namespace AoE.Tests;

/// <summary>
/// Nutzer 2026-12-28: durch eine zerschossene schräge Mauer kam niemand mehr, obwohl zwischen den Pfosten Lücken zu sehen waren.
/// Zwei Mauerstücke, die sich nur über Eck berühren, lassen Einheiten durch; eine ganze Mauer bleibt dicht.
/// </summary>
public class MauerlueckeTests
{
    private const int TS = 32;
    private static Vector2 Mitte(int x, int y) => new(x * TS + 16, y * TS + 16);

    /// <summary>Eine Mauer quer über die Karte, in der Mitte die Treppe aus dem Bild. Ganz: alle Stücke teilen eine Seite.</summary>
    private static void Mauer(TileMap map, bool ganz, string art = "Steinmauer")
    {
        for (int x = 0; x < map.Width; x++)
            if (x is < 8 or > 11) map.AddBuilding(x, 8, art, 0, 1);
        foreach (var (x, y) in new[] { (8, 8), (9, 7), (10, 6), (11, 7) }) map.AddBuilding(x, y, art, 0, 1);
        map.AddBuilding(12, 7, art, 0, 1);
        if (ganz)
            foreach (var (x, y) in new[] { (9, 8), (10, 7) }) map.AddBuilding(x, y, art, 0, 1);
        map.InvalidateNavigation();
    }

    private static TileMap Karte()
    {
        var map = TileMap.CreateBlank(20, 16, TS, MapSettings.Default, MapStyle.Europa);
        map.RevealTo(0);
        return map;
    }

    [Theory]
    [InlineData("Steinmauer")]
    [InlineData("Palisadenmauer")]
    public void Durch_die_Bresche_fuehrt_ein_Weg(string art)
    {
        var map = Karte();
        Mauer(map, ganz: false, art);
        Vector2 von = Mitte(9, 12), nach = Mitte(9, 3);
        Assert.Equal(nach, map.FindPath(von, nach).LastOrDefault());
        Assert.Equal(nach, map.FindPathKnown(0, von, nach).LastOrDefault());
        Assert.Equal(von, map.FindPath(nach, von).LastOrDefault());
    }

    [Fact]
    public void Die_ganze_Treppe_bleibt_dicht()
    {
        var map = Karte();
        Mauer(map, ganz: true);
        Assert.Empty(map.FindPath(Mitte(9, 12), Mitte(9, 3)));
        var weg = map.FindPathKnown(0, Mitte(9, 12), Mitte(9, 3));
        Assert.True(weg.Count == 0 || weg[^1].Y > 7 * TS);
    }

    [Fact]
    public void Zwischen_anderen_Gebaeuden_ueber_Eck_bleibt_es_zu()
    {
        var map = Karte();
        Mauer(map, ganz: false, "Haus");
        Assert.Empty(map.FindPath(Mitte(9, 12), Mitte(9, 3)));
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(1f)]
    [InlineData(2f)]
    [InlineData(3f)]
    public void Jeder_laeuft_auch_wirklich_hindurch(float tempo)
    {
        var sim = new GameSimulation(MapSize.Standard, MapStyle.Europa) { EndsWithViewer = false, _unitSpeed = tempo };
        TestSaat.Mit(3, () => sim.NewWorld(120, 68, 2, StartingCapital.Normal, 0));
        sim.EnterWorld();
        var map = sim.tileMap;
        map.RevealTo(0);
        var laeufer = sim.units.First(u => u.OwnerId == 0);
        var (ox, oy) = FreierPlatz(map);
        // Raute, deren Seiten sich nur über Eck berühren: hinein und hinaus geht es nur durch die Ecken
        for (int dx = -3; dx <= 3; dx++)
            foreach (int dy in new[] { 3 - Math.Abs(dx), Math.Abs(dx) - 3 }.Distinct())
                map.AddBuilding(ox + dx, oy + dy, "Steinmauer", 0, 1);
        map.InvalidateNavigation();

        var zufall = new Random(5);
        for (int i = 0; i < 300; i++)
        {
            Vector2 Rand() => new(zufall.Next(-15, 16), zufall.Next(-15, 16));
            var innen = Mitte(ox + zufall.Next(-1, 2), oy + zufall.Next(-1, 2)) + Rand();
            int ecke = zufall.Next(4);
            var aussen = Mitte(ox + (ecke % 2 == 0 ? 3 : -3), oy + (ecke < 2 ? 3 : -3)) + Rand();
            var (von, nach) = i % 2 == 0 ? (innen, aussen) : (aussen, innen);
            laeufer.Position = von;
            (laeufer.Job, laeufer.TargetPosition, laeufer.State) = (null, nach, UnitState.Moving);
            laeufer.Path = map.FindPathKnown(0, von, nach);
            Assert.Equal(nach, laeufer.Path.LastOrDefault());
            int schritte = 0;
            while (!sim.StepAlongPath(laeufer, 0.05f))
            {
                Assert.True(++schritte < 1500, $"Tempo {tempo}, Lauf {i}: von {von} nach {nach} hängt bei {laeufer.Position}");
                var p = laeufer.Position;
                if (!map.IsWalkable((int)(p.X / TS), (int)(p.Y / TS)))
                    Assert.True(map.IsWallGap(p), $"Tempo {tempo}, Lauf {i}: steht bei {p} mitten in der Mauer");
            }
            Assert.True(Vector2.Distance(laeufer.Position, nach) < 3f);
        }
    }

    /// <summary>Mitte eines freien Feldes von 9×9 Kacheln.</summary>
    private static (int X, int Y) FreierPlatz(TileMap map)
    {
        for (int x = 5; x < map.Width - 5; x++)
            for (int y = 5; y < map.Height - 5; y++)
                if (map.CanPlaceBuilding(x - 4, y - 4, 9))
                    return (x, y);
        throw new InvalidOperationException("kein freier Platz auf der Karte");
    }
}
