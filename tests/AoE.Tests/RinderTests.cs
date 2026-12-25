using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Xunit;
using Resource = AoE.Core.Entities.Resource;

namespace AoE.Tests;

/// <summary>
/// Rinder auf Ägypten (RI, Nutzer 2026-12-22: „Zudem gibt es keine Wildschweine in Egypten“, „nein machen wir
/// lieber Rinder und ja die laufen weg wie rehe dann“): statt der Wildschweine, gleich viele Gruppen, 300 Nahrung,
/// Flucht wie das Reh, kein Angriff.
/// </summary>
public class RinderTests
{
    private static TileMap Leer() => TileMap.CreateBlank(30, 30, 32, new MapSettings());

    private static WildAnimal Stelle(TileMap karte, int x = 10, int y = 10)
    {
        var t = karte.GetTile(x, y);
        t.Food = FoodSource.Cattle;
        t.ResourceType = Resource.Food;
        t.ResourceAmount = karte.Settings.CattleFood;
        t.Animal = new WildAnimal { Health = karte.PredatorMaxHealth(FoodSource.Cattle) };
        karte.RebuildWildAnimals();
        return t.Animal;
    }

    private static (int X, int Y) Ort(TileMap karte, WildAnimal tier) => karte.LocatePredator(tier).Value;

    [Fact]
    public void Art_JagdbarAberKeinRaubtier_HintenAngehaengt()
    {
        Assert.Equal(12, (int)FoodSource.Cattle);
        Assert.True(FoodSource.Cattle.IsWild());
        Assert.True(FoodSource.Cattle.IsHuntable());
        Assert.True(FoodSource.Cattle.MustBeKilled());
        Assert.True(FoodSource.Cattle.Spoils());
        Assert.False(FoodSource.Cattle.IsPredator());
        Assert.False(FoodSource.Cattle.IsBigPredator());
    }

    [Fact]
    public void Stil_NurAegyptenHatRinder_StattWildschweinen()
    {
        foreach (MapSize groesse in new[] { MapSize.Standard, MapSize.Continent, MapSize.World })
        {
            var basis = MapSettings.ForSize(groesse);
            var egypten = MapSettings.ForStyle(MapStyle.Egypten, groesse);
            Assert.Equal((0, 0), (egypten.BoarGroupsMin, egypten.BoarGroupsMax));
            Assert.Equal((basis.BoarGroupsMin, basis.BoarGroupsMax), (egypten.CattleGroupsMin, egypten.CattleGroupsMax));
            foreach (MapStyle stil in new[] { MapStyle.Europa, MapStyle.Wiking })
            {
                var s = MapSettings.ForStyle(stil, groesse);
                Assert.Equal(0, s.CattleGroupsMax);
                Assert.Equal((basis.BoarGroupsMin, basis.BoarGroupsMax), (s.BoarGroupsMin, s.BoarGroupsMax));
            }
        }
        var d = new MapSettings();
        Assert.Equal(0, d.CattleGroupsMax);
        Assert.Equal((d.BoarFood, d.DeerHealth), (d.CattleFood, d.CattleHealth));
    }

    [Fact]
    public void Karte_AegyptenStelltRinderAuf_EuropaNicht()
    {
        var egypten = new TileMap(120, 68, 32, MapSettings.ForStyle(MapStyle.Egypten, MapSize.Standard), MapStyle.Egypten);
        Assert.True(egypten.CattleCount > 0);
        Assert.Equal(0, egypten.BoarCount);
        int gezaehlt = 0;
        for (int x = 0; x < egypten.Width; x++)
            for (int y = 0; y < egypten.Height; y++)
                if (egypten.GetTile(x, y) is { Food: FoodSource.Cattle } t)
                {
                    gezaehlt++;
                    Assert.Equal(300, t.ResourceAmount);
                    Assert.Equal(egypten.Settings.CattleHealth, t.Animal.Health);
                }
        Assert.Equal(egypten.CattleCount, gezaehlt);
        egypten.RebuildWildAnimals();   // wie nach dem Laden
        Assert.Equal(gezaehlt, egypten.CattleCount);

        var europa = new TileMap(120, 68, 32, MapSettings.ForStyle(MapStyle.Europa, MapSize.Standard), MapStyle.Europa);
        Assert.Equal(0, europa.CattleCount);
        Assert.True(europa.BoarCount > 0);
    }

    [Fact]
    public void Bestand_StimmtMitDenKachelnUeberein()
    {
        // Wild in der Startzone verschwindet beim Freiräumen - es muss auch aus dem Bestand (2026-12-23)
        for (int n = 0; n < 150; n++)
        {
            var karte = new TileMap(120, 68, 32, MapSettings.ForStyle(MapStyle.Egypten, MapSize.Standard), MapStyle.Egypten);
            int gezaehlt = 0;
            for (int x = 0; x < karte.Width; x++)
                for (int y = 0; y < karte.Height; y++)
                    if (karte.GetTile(x, y).Food == FoodSource.Cattle)
                        gezaehlt++;
            Assert.Equal(gezaehlt, karte.CattleCount);
        }
    }

    [Fact]
    public void Unverletzt_FliehtWieDasReh()
    {
        var karte = Leer();
        var rind = Stelle(karte);
        var jaeger = karte.AddUnit(UnitType.Villager, 8, 10, 0);
        bool floh = false;
        for (int i = 0; i < 60 * 8; i++)
        {
            karte.UpdateDeer(1f / 60f, new List<Unit> { jaeger });
            floh |= rind.Fleeing;
        }
        Assert.True(floh);
        var (x, y) = Ort(karte, rind);
        Assert.True(Math.Max(Math.Abs(x - 8), Math.Abs(y - 10)) > 2, $"steht noch bei ({x},{y})");
    }

    [Fact]
    public void Verletzt_BleibtStehenUndGreiftNieAn()
    {
        var karte = Leer();
        var rind = Stelle(karte);
        var jaeger = karte.AddUnit(UnitType.Villager, 9, 10, 0);
        int voll = jaeger.Health;
        Assert.False(karte.DamageAnimal(10, 10, 5, jaeger));
        for (int i = 0; i < 60 * 10; i++)
        {
            karte.UpdateDeer(1f / 60f, new List<Unit> { jaeger });
            Assert.False(rind.Fleeing);
            Assert.Empty(karte.UpdatePredators(1f / 60f, new List<Unit> { jaeger }));
        }
        Assert.Equal(voll, jaeger.Health);
        Assert.False(karte.InPredatorDanger(10, 10));
    }

    [Fact]
    public void Erlegt_LiegtAlsFleischDaUndVerdirbt()
    {
        var karte = Leer();
        var rind = Stelle(karte);
        var welt = new TileMapGatherWorld(karte);
        var ort = new AoE.Core.Entities.Position(10, 10);
        Assert.Equal(0, welt.AmountAt(ort, Resource.Food));          // lebend nicht zu ernten
        Assert.True(karte.DamageAnimal(10, 10, 1000));
        Assert.True(rind.Slaughtered);
        Assert.Equal(300, welt.AmountAt(ort, Resource.Food));
        Assert.Equal(0, karte.MeatStage(10, 10));
        karte.GetTile(10, 10).ResourceAmount = 150;
        Assert.Equal(2, karte.MeatStage(10, 10));
        karte.UpdateSpoilage(10f / karte.Settings.MeatSpoilPerSecond);
        Assert.InRange(karte.GetTile(10, 10).ResourceAmount, 139, 141);
        karte.UpdateSpoilage(1000f / karte.Settings.MeatSpoilPerSecond);
        Assert.Equal(FoodSource.None, karte.GetTile(10, 10).Food);   // leer: wieder Wiese
        Assert.Equal(0, karte.CattleCount);
    }
}
