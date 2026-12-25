using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Leoparden auf Ägypten (LE, Nutzer 2026-12-22: „und stadt wölfe gibt es da leoparden“): Einzelgänger auf Wiese
/// und Sand, so viele wie sonst Wolfsrudel, Lebenspunkte und Biss wie der Wolf.
/// </summary>
public class LeopardTests
{
    private static TileMap Leer()
    {
        var s = new MapSettings { WolfWanderSecondsMin = 10000f, WolfWanderSecondsMax = 10000f };
        return TileMap.CreateBlank(30, 30, 32, s);
    }

    [Fact]
    public void Art_KleinesRaubtier_HintenAngehaengt()
    {
        Assert.Equal(13, (int)FoodSource.Leopard);
        Assert.True(FoodSource.Leopard.IsPredator());
        Assert.True(FoodSource.Leopard.IsWild());
        Assert.True(FoodSource.Leopard.MustBeKilled());
        Assert.False(FoodSource.Leopard.IsBigPredator());
        Assert.False(FoodSource.Leopard.IsHuntable());
        Assert.False(FoodSource.Leopard.Spoils());
    }

    [Theory]
    [InlineData(MapSize.Standard)]
    [InlineData(MapSize.Continent)]
    [InlineData(MapSize.World)]
    public void Stil_NurAegypten_SoVieleWieSonstWolfsrudel(MapSize groesse)
    {
        var basis = MapSettings.ForSize(groesse);
        var egypten = MapSettings.ForStyle(MapStyle.Egypten, groesse);
        Assert.Equal((basis.WolfPacksMin, basis.WolfPacksMax), (egypten.LeopardsMin, egypten.LeopardsMax));
        Assert.Equal(0, egypten.WolfPacksMax);
        Assert.Equal(0, MapSettings.ForStyle(MapStyle.Europa, groesse).LeopardsMax);
        Assert.Equal(0, MapSettings.ForStyle(MapStyle.Wiking, groesse).LeopardsMax);
    }

    [Fact]
    public void Karte_AegyptenHatLeoparden_KeineWoelfe()
    {
        for (int i = 0; i < 5; i++)
        {
            var karte = new TileMap(120, 68, 32, MapSettings.ForStyle(MapStyle.Egypten, MapSize.Standard), MapStyle.Egypten);
            Assert.InRange(karte.LeopardCount, 1, karte.Settings.LeopardsMax);
            Assert.Equal(0, karte.WolfCount);
            int vorher = karte.LeopardCount;
            karte.RebuildWildAnimals();   // wie nach dem Laden
            Assert.Equal(vorher, karte.LeopardCount);
        }
        Assert.Equal(0, new TileMap(120, 68, 32, MapSettings.ForStyle(MapStyle.Europa, MapSize.Standard), MapStyle.Europa).LeopardCount);
    }

    [Fact]
    public void Leopard_BeisstWieDerWolf()
    {
        List<PredatorStrike> Bisse(FoodSource art)
        {
            var karte = Leer();
            Assert.True(karte.PlacePredator(art, 10, 10));
            var opfer = karte.AddUnit(UnitType.Villager, 11, 10, 0);
            var alle = new List<PredatorStrike>();
            for (int i = 0; i < 60 * 4; i++)
                alle.AddRange(karte.UpdatePredators(1f / 60f, new List<Unit> { opfer }));
            return alle;
        }
        var leopard = Bisse(FoodSource.Leopard);
        var wolf = Bisse(FoodSource.Wolf);
        Assert.NotEmpty(leopard);
        Assert.All(leopard, s => Assert.Equal(FoodSource.Leopard, s.Kind));
        Assert.Equal((wolf.Count, wolf[0].Damage), (leopard.Count, leopard[0].Damage));
    }

    [Fact]
    public void Gefahrenzone_UndErlegtVerschwindetEr()
    {
        var karte = Leer();
        Assert.True(karte.PlacePredator(FoodSource.Leopard, 10, 10));
        Assert.Equal(karte.Settings.WolfHealth, karte.GetTile(10, 10).Animal.Health);
        Assert.Equal((10, 10), karte.LocatePredator(karte.GetTile(10, 10).Animal));
        Assert.True(karte.InPredatorDanger(11, 10));
        Assert.True(karte.DamageAnimal(10, 10, 1000));
        Assert.Equal(FoodSource.None, karte.GetTile(10, 10).Food);
        Assert.Equal(0, karte.LeopardCount);
        Assert.False(karte.InPredatorDanger(11, 10));
    }
}
