using System;
using AgeOfEvolutions.Core.Data;
using Xunit;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AoE.Tests;

/// <summary>
/// Wildschwein halb so widerstandsfähig (Nutzer 2026-12-17: „die Wildschweine sind übrigens zu
/// stark. Hier sollten sie nur halb so resistent gegen angriffe sein“): statt 60 nur noch 30
/// Lebenspunkte, auf jeder Karte - ein Dorfbewohner (3 je Schlag) erlegt es mit 10 statt 20
/// Schlägen. Biss, Verfolgung und Nahrung bleiben. Ein Spielstand von vorher, in dem ein
/// Wildschwein noch 60 Lebenspunkte trägt, lädt es mit den neuen vollen 30; ein verwundetes
/// behält seine. Andere Tiere bleiben, wie sie gespeichert sind.
/// </summary>
public class WildschweinStaerkeTests
{
    private const int TS = 32;
    private const int NEU = 30;

    [Fact]
    public void Wildschwein_hat_30_Lebenspunkte_auf_jeder_Karte()
    {
        Assert.Equal(NEU, MapSettings.Default.BoarHealth);
        foreach (var groesse in Enum.GetValues<MapSize>())
        {
            Assert.Equal(NEU, MapSettings.ForSize(groesse).BoarHealth);
            foreach (var land in Enum.GetValues<MapStyle>())
                Assert.Equal(NEU, MapSettings.ForStyle(land, groesse).BoarHealth);
        }
        var karte = TileMap.CreateBlank(20, 20, TS, new MapSettings());
        Assert.Equal(NEU, karte.PredatorMaxHealth(FoodSource.Boar));
    }

    [Fact]
    public void Zehn_Schlaege_eines_Dorfbewohners_erlegen_es()
    {
        var karte = TileMap.CreateBlank(20, 20, TS, new MapSettings());
        var eber = Stelle(karte, FoodSource.Boar, karte.PredatorMaxHealth(FoodSource.Boar));
        var dorf = new Unit(UnitType.Villager, 0);
        Assert.Equal(3, dorf.AttackPower);
        for (int i = 1; i < 10; i++)
            Assert.False(karte.DamageAnimal(10, 10, dorf.AttackPower, dorf), $"nach {i} Schlägen schon erlegt");
        Assert.True(karte.DamageAnimal(10, 10, dorf.AttackPower, dorf), "nach 10 Schlägen noch nicht erlegt");
        Assert.True(eber.Slaughtered);
    }

    [Fact]
    public void Alter_Spielstand_mit_60_laedt_das_Wildschwein_mit_30()
    {
        var karte = TileMap.CreateBlank(20, 20, TS, MapSettings.ForSize(MapSize.Test));
        Stelle(karte, FoodSource.Boar, 60, 5, 5);           // wie in einem Spielstand von vorher
        Stelle(karte, FoodSource.Boar, 12, 8, 8);           // verwundet
        Stelle(karte, FoodSource.Wolf, karte.Settings.WolfHealth - 3, 12, 12);
        var p1 = new Player(0, "P1", "Briten");
        var p2 = new Player(1, "P2", "Azteken");

        var stand = SaveGameStore.Deserialize(SaveGameStore.Serialize(SaveGameMapper.Capture(karte, p1, p2, MapSize.Test)));
        var (geladen, _, _) = SaveGameMapper.Restore(stand);

        Assert.Equal(NEU, geladen.GetTile(5, 5).Animal.Health);
        Assert.Equal(12, geladen.GetTile(8, 8).Animal.Health);
        Assert.Equal(karte.Settings.WolfHealth - 3, geladen.GetTile(12, 12).Animal.Health);
    }

    private static WildAnimal Stelle(TileMap karte, FoodSource art, int leben, int x = 10, int y = 10)
    {
        var t = karte.GetTile(x, y);
        t.Food = art;
        if (art == FoodSource.Boar)
        {
            t.ResourceType = AoE.Core.Entities.Resource.Food;
            t.ResourceAmount = karte.Settings.BoarFood;
        }
        t.Animal = new WildAnimal { Health = leben, WanderTimer = 1000f };
        karte.RebuildWildAnimals();
        return t.Animal;
    }
}
