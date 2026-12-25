using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Microsoft.Xna.Framework;
using Xunit;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AoE.Tests;

/// <summary>Karten für drei bis acht Spieler: Startplätze, Startrohstoffe, Inseln und Reliquien.</summary>
public class StartplaetzeFuerAlleTests
{
    private const int KARTEN = 6;

    public static IEnumerable<object[]> Faelle()
    {
        foreach (var style in Enum.GetValues<MapStyle>())
            foreach (var (size, n) in new[] { (MapSize.Standard, 3), (MapSize.Standard, 4), (MapSize.Continent, 5), (MapSize.Continent, 8), (MapSize.World, 8) })
                yield return new object[] { style, size, n };
    }

    private static TileMap Karte(MapStyle style, MapSize size, int spieler)
    {
        var (w, h) = MapSizes.Dimensions(size, 16f / 9f);
        return new TileMap(w, h, 32, MapSettings.ForStyle(style, size), style, spieler);
    }

    private static double Abstand((int x, int y) a, (int x, int y) b)
        => Math.Sqrt((a.x - b.x) * (double)(a.x - b.x) + (a.y - b.y) * (double)(a.y - b.y));

    [Theory]
    [MemberData(nameof(Faelle))]
    public void Jeder_Spieler_bekommt_einen_fairen_Startplatz(MapStyle style, MapSize size, int spieler)
    {
        for (int k = 0; k < KARTEN; k++)
        {
            var karte = Karte(style, size, spieler);
            Assert.Equal(spieler, karte.StartPositions.Count);
            for (int o = 0; o < spieler; o++)
            {
                var start = karte.StartPosition(o);
                Assert.True(start.x >= 3 && start.x <= karte.Width - 7 && start.y >= 3 && start.y <= karte.Height - 7, $"Spieler {o} am Rand: {start}");
                var zentrum = Assert.Single(karte.Buildings, b => b.OwnerId == o);
                Assert.Equal(start, (zentrum.X, zentrum.Y));
                var leute = karte.Units.Where(u => u.OwnerId == o).ToList();
                Assert.Equal(4, leute.Count);
                Assert.All(leute, u => Assert.True(karte.IsWalkable((int)u.Position.X / 32, (int)u.Position.Y / 32), $"Spieler {o}: Dorfbewohner steht nicht auf Land"));

                // Holz (Klumpen um 10/10), Stein und Gold in Laufweite - für jeden
                foreach (var r in new[] { Resource.Wood, Resource.Stone, Resource.Gold })
                {
                    double nah = Kacheln(karte).Where(t => t.ResourceType == r && t.ResourceAmount > 0).Min(t => Abstand((t.X, t.Y), (start.x + 2, start.y + 2)));
                    Assert.True(nah <= 20, $"{style} {size}: Spieler {o} hat {r} erst in {nah:0} Kacheln");
                }

                // Der nächste Nachbar ist weit genug weg (Wiking: die Inselmitten liegen weiter innen)
                double nachbar = Enumerable.Range(0, spieler).Where(i => i != o).Min(i => Abstand(start, karte.StartPosition(i)));
                double soll = 2.0 * (karte.Width + karte.Height) / spieler * (style == MapStyle.Wiking ? 0.3 : 0.55);
                Assert.True(nachbar >= soll, $"{style} {size}, {spieler} Spieler: Nachbar in {nachbar:0} Kacheln, mindestens {soll:0}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Faelle))]
    public void Wiking_trennt_alle_Spieler_sonst_sind_alle_zu_Fuss_erreichbar(MapStyle style, MapSize size, int spieler)
    {
        for (int k = 0; k < KARTEN; k++)
        {
            var karte = Karte(style, size, spieler);
            var laender = Enumerable.Range(0, spieler)
                .Select(o => { var (x, y) = karte.StartPosition(o); return karte.LandRegion(x - 1, y - 1); }).ToList();
            Assert.DoesNotContain(0, laender);
            Assert.Equal(style == MapStyle.Wiking ? spieler : 1, laender.Distinct().Count());
        }
    }

    [Fact]
    public void Startinseln_sind_gleich_gross_und_gross_genug()
    {
        foreach (var (size, spieler) in new[] { (MapSize.Standard, 4), (MapSize.Continent, 8), (MapSize.World, 8) })
            for (int k = 0; k < KARTEN; k++)
            {
                var karte = Karte(MapStyle.Wiking, size, spieler);
                var land = Kacheln(karte).Where(t => t.Type != TileType.Water).GroupBy(t => karte.LandRegion(t.X, t.Y)).ToDictionary(g => g.Key, g => g.Count());
                var inseln = Enumerable.Range(0, spieler).Select(o => { var (x, y) = karte.StartPosition(o); return land[karte.LandRegion(x - 1, y - 1)]; }).ToList();
                Assert.True(inseln.Min() >= 350, $"{size}, {spieler} Spieler: kleinste Startinsel {inseln.Min()} Kacheln ({string.Join(", ", inseln)})");
                Assert.True(inseln.Min() >= 0.75 * inseln.Max(), $"{size}: Startinseln ungleich ({string.Join(", ", inseln)})");
            }
    }

    [Fact]
    public void Reliquien_liegen_niemandem_vor_der_Tuer()
    {
        for (int k = 0; k < KARTEN; k++)
        {
            var karte = Karte(MapStyle.Europa, MapSize.Continent, 8);
            karte.PlaceRelics();
            Assert.True(karte.Relics.Count >= 8, $"nur {karte.Relics.Count} Reliquien für 8 Spieler");
            Assert.All(karte.Relics, r => Assert.All(karte.StartPositions, s =>
                Assert.True(Abstand((r.X, r.Y), s) >= RelicRules.MIN_START_DISTANCE / 2.0)));
        }
    }

    [Fact]
    public void Spielerzahl_hat_Grenzen()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileMap(64, 64, 32, null, MapStyle.Europa, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileMap(64, 64, 32, null, MapStyle.Europa, 9));
        Assert.Equal(new[] { 4, 8, 8 }, new[] { MapSize.Standard, MapSize.Continent, MapSize.World }.Select(MapSizes.MaxPlayers));
    }

    private static IEnumerable<Tile> Kacheln(TileMap karte)
    {
        for (int x = 0; x < karte.Width; x++)
            for (int y = 0; y < karte.Height; y++)
                yield return karte.GetTile(x, y);
    }
}
