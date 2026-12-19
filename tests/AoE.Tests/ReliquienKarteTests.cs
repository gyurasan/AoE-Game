using System;
using System.Collections.Generic;
using System.Linq;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using Xunit;
using Building = AgeOfEvolutions.Core.Data.Building;
using DataMap = AgeOfEvolutions.Core.Data.TileMap;
using MapSettings = AgeOfEvolutions.Core.Data.MapSettings;
using MapStyle = AgeOfEvolutions.Core.Data.MapStyle;
using Relic = AgeOfEvolutions.Core.Data.Relic;
using TileType = AgeOfEvolutions.Core.Data.TileType;
using Unit = AgeOfEvolutions.Core.Data.Unit;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AoE.Tests;

/// <summary>
/// Reliquien auf der Karte (F16): ein neues Spiel legt sie auf erreichbares, freies Land
/// (TileMap.PlaceRelics), und eine fallengelassene liegt auf der nächsten freien Kachel (DropRelic).
/// </summary>
public class ReliquienKarteTests
{
    // Leere Wiese 24 × 20
    private static DataMap Wiese() => DataMap.CreateBlank(24, 20, 32, new MapSettings());

    private static void Wasser(DataMap karte, int x, int y)
    {
        var t = karte.GetTile(x, y);
        t.Type = TileType.Water;
        t.Walkable = false;
        t.Buildable = false;
    }

    private static Vector2 Mitte(DataMap karte, int x, int y) => karte.GridToWorld(new Vector2(x, y));

    // --- Auslegen ---

    [Theory]
    [InlineData(32, 32, MapStyle.Europa)]
    [InlineData(64, 64, MapStyle.Europa)]
    [InlineData(90, 90, MapStyle.Europa)]
    [InlineData(64, 64, MapStyle.Egypten)]
    [InlineData(64, 64, MapStyle.Wiking)]
    public void Neue_Karte_bekommt_ihre_Reliquien_auf_freiem_Land(int breite, int hoehe, MapStyle land)
    {
        for (int i = 0; i < 4; i++)
        {
            var karte = new DataMap(breite, hoehe, 32, null!, land);
            Assert.Empty(karte.Relics);   // die Karte selbst legt keine aus
            karte.PlaceRelics();
            Assert.Equal(RelicRules.CountFor(breite, hoehe), karte.Relics.Count);
            Assert.Equal(karte.Relics.Count, karte.Relics.Select(r => (r.X, r.Y)).Distinct().Count());
            foreach (var r in karte.Relics)
            {
                var t = karte.GetTile(r.X, r.Y);
                Assert.True(r.OnGround);
                Assert.True(karte.IsWalkable(r.X, r.Y), $"({r.X},{r.Y}) nicht begehbar");
                Assert.NotEqual(TileType.Water, t.Type);
                Assert.Null(t.ResourceType);
                Assert.True(string.IsNullOrEmpty(t.Building));
            }
        }
    }

    [Fact]
    public void Auf_dem_Festland_liegen_alle_dort_wo_man_vom_Dorf_aus_hinkommt()
    {
        for (int i = 0; i < 6; i++)
        {
            var karte = new DataMap(64, 64, 32, null!, MapStyle.Europa);
            karte.PlaceRelics();
            var dorf = karte.Units.First(u => u.OwnerId == 0);
            var c = karte.WorldToGrid(dorf.Position);
            var zuFuss = karte.WalkReach(new Point((int)c.X, (int)c.Y), int.MaxValue);
            Assert.All(karte.Relics, r => Assert.Contains(new Point(r.X, r.Y), zuFuss));
        }
    }

    [Fact]
    public void Auf_den_Inseln_liegt_keine_auf_einem_winzigen_Landstueck()
    {
        for (int i = 0; i < 4; i++)
        {
            var karte = new DataMap(90, 90, 32, null!, MapStyle.Wiking);
            karte.PlaceRelics();
            Assert.NotEmpty(karte.Relics);
            foreach (var r in karte.Relics)
                Assert.True(karte.WalkReach(new Point(r.X, r.Y), int.MaxValue).Count >= DataMap.RELIC_MIN_LAND);
        }
    }

    [Fact]
    public void Nur_das_groesste_Landstueck_zaehlt_und_keine_gesperrte_Kachel()
    {
        // Ein Wasserstreifen trennt rechts ein Stück von 3 × 20 Kacheln ab
        for (int i = 0; i < 10; i++)
        {
            var karte = Wiese();
            for (int y = 0; y < 20; y++)
                Wasser(karte, 20, y);
            karte.InvalidateNavigation();
            karte.PlaceRelics();
            Assert.Equal(RelicRules.CountFor(24, 20), karte.Relics.Count);
            Assert.All(karte.Relics, r => Assert.True(r.X < 20, $"({r.X},{r.Y}) liegt auf dem abgetrennten Stück"));
        }
    }

    [Fact]
    public void Noch_einmal_auslegen_ersetzt_die_alten()
    {
        var karte = Wiese();
        karte.PlaceRelics();
        var alt = karte.Relics.ToList();
        karte.PlaceRelics();
        Assert.Equal(alt.Count, karte.Relics.Count);
        Assert.Empty(karte.Relics.Intersect(alt));
    }

    [Fact]
    public void Karte_ohne_Land_bleibt_ohne_Reliquien()
    {
        var karte = Wiese();
        for (int x = 0; x < 24; x++)
            for (int y = 0; y < 20; y++)
                Wasser(karte, x, y);
        karte.InvalidateNavigation();
        karte.PlaceRelics();
        Assert.Empty(karte.Relics);
    }

    // --- Liegt am Boden ---

    [Fact]
    public void Nur_eine_am_Boden_findet_man_auf_der_Kachel()
    {
        var karte = Wiese();
        var r = new Relic { X = 4, Y = 5 };
        karte.Relics.Add(r);
        Assert.Same(r, karte.RelicAt(4, 5));
        Assert.Null(karte.RelicAt(5, 5));
        Assert.False(karte.FreeForRelic(4, 5));
        r.Carrier = new Unit(UnitType.Monk, 0);
        Assert.False(r.OnGround);
        Assert.Null(karte.RelicAt(4, 5));
        Assert.True(karte.FreeForRelic(4, 5));
    }

    // --- Fallenlassen ---

    [Fact]
    public void Faellt_auf_die_Kachel_unter_dem_Traeger()
    {
        var karte = Wiese();
        var moench = new Unit(UnitType.Monk, 0);
        var r = new Relic { X = 1, Y = 1, Carrier = moench };
        moench.Relic = r;
        karte.Relics.Add(r);
        karte.DropRelic(r, Mitte(karte, 9, 7) + new Vector2(5, -6));
        Assert.Equal((9, 7), (r.X, r.Y));
        Assert.True(r.OnGround);
        Assert.Null(moench.Relic);
    }

    [Fact]
    public void Liegt_dort_schon_eine_faellt_sie_daneben()
    {
        var karte = Wiese();
        karte.Relics.Add(new Relic { X = 9, Y = 7 });
        var r = new Relic { Carrier = new Unit(UnitType.Monk, 0) };
        karte.Relics.Add(r);
        karte.DropRelic(r, Mitte(karte, 9, 7));
        Assert.NotEqual((9, 7), (r.X, r.Y));
        Assert.Equal(1, Math.Abs(r.X - 9) + Math.Abs(r.Y - 7));
    }

    [Fact]
    public void Aus_dem_Wasser_treibt_sie_ans_naechste_Ufer()
    {
        var karte = Wiese();
        for (int x = 10; x < 24; x++)
            for (int y = 0; y < 20; y++)
                Wasser(karte, x, y);
        karte.InvalidateNavigation();
        var r = new Relic { Carrier = new Unit(UnitType.Monk, 0) };
        karte.Relics.Add(r);
        karte.DropRelic(r, Mitte(karte, 15, 12));
        Assert.Equal((9, 12), (r.X, r.Y));
    }

    [Fact]
    public void Aus_einem_Kloster_faellt_sie_nicht_auf_ein_anderes_Gebaeude()
    {
        var karte = Wiese();
        var haus = karte.AddBuilding(8, 8, "Haus", 0, 2);
        var r = new Relic { Home = haus };
        karte.Relics.Add(r);
        karte.DropRelic(r, Mitte(karte, 8, 8));
        Assert.Null(r.Home);
        Assert.True(string.IsNullOrEmpty(karte.GetTile(r.X, r.Y).Building));
        Assert.InRange(Vector2.Distance(new Vector2(r.X, r.Y), new Vector2(8, 8)), 0.9f, 1.1f);
    }

    [Fact]
    public void Ohne_freie_Kachel_bleibt_sie_auf_der_Karte()
    {
        var karte = Wiese();
        for (int x = 0; x < 24; x++)
            for (int y = 0; y < 20; y++)
                Wasser(karte, x, y);
        karte.InvalidateNavigation();
        var r = new Relic { Carrier = new Unit(UnitType.Monk, 0) };
        karte.Relics.Add(r);
        karte.DropRelic(r, new Vector2(-50, 99999));
        Assert.True(r.OnGround);
        Assert.Equal((0, 19), (r.X, r.Y));
    }

    [Fact]
    public void Bekehrungswuerfel_liegt_zwischen_0_und_1()
    {
        var karte = Wiese();
        var werte = Enumerable.Range(0, 200).Select(_ => karte.RollConversion()).ToList();
        Assert.All(werte, w => Assert.InRange(w, 0.0, 0.9999999999));
        Assert.True(werte.Distinct().Count() > 150);
    }
}
