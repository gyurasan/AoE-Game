using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AoE.Core.Entities;
using Microsoft.Xna.Framework;
using Xunit;
using Player = AgeOfEvolutions.Core.Data.Player;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AoE.Tests;

/// <summary>
/// Wüstentiere (WT). Nutzer, 2026-12-21: „auf der Egypten Karte machen bären und wölfe keinen
/// sinn. Hier müssten wir Tiere wie Krokodile verwenden und Schlangen verwenden" und „auch auf
/// der Wikinger Karte kann man Bären weglassen". Gewählt: das Krokodil lebt am Oasenufer
/// (höchstens CrocodileWaterTiles vom Wasser), stark wie der Bär, und bleibt erlegt als Fleisch
/// liegen; die Schlange liegt im Sand, allein oder zu zweit, beißt schwach wie der Wolf und
/// verschwindet erlegt.
/// Tests mit „Stand_" brauchen zusätzlich TileMap.cs (Laden, Aas, Abräumen).
/// </summary>
public class WuestentiereTests
{
    private const int TS = 32;

    private static Vector2 Mitte(int x, int y) => new(x * TS + TS / 2, y * TS + TS / 2);

    private static Unit Einheit(UnitType typ, Vector2 lage) => new(typ, 0) { Position = lage };

    /// <summary>Leere Wiese 40 x 30 mit einem Wasserstreifen in den Spalten 5 und 6.</summary>
    private static TileMap MitUfer(MapSettings? s = null)
    {
        var karte = TileMap.CreateBlank(40, 30, TS, s ?? new MapSettings());
        for (int y = 0; y < 30; y++)
        {
            karte.GetTile(5, y).Type = TileType.Water;
            karte.GetTile(6, y).Type = TileType.Water;
        }
        return karte;
    }

    /// <summary>Leere Wiese 30 x 30 mit Sand in x und y von 10 bis 20.</summary>
    private static TileMap MitSand(MapSettings? s = null)
    {
        var karte = TileMap.CreateBlank(30, 30, TS, s ?? new MapSettings());
        for (int x = 10; x <= 20; x++)
            for (int y = 10; y <= 20; y++)
                karte.GetTile(x, y).Type = TileType.Sand;
        return karte;
    }

    /// <summary>Chebyshev-Abstand zur nächsten Wasserkachel (int.MaxValue ohne Wasser).</summary>
    private static int Wasserabstand(TileMap karte, int x, int y)
    {
        int best = int.MaxValue;
        for (int wx = 0; wx < karte.Width; wx++)
            for (int wy = 0; wy < karte.Height; wy++)
                if (karte.GetTile(wx, wy).Type == TileType.Water)
                    best = System.Math.Min(best, System.Math.Max(System.Math.Abs(wx - x), System.Math.Abs(wy - y)));
        return best;
    }

    private static TileMap Zufallskarte(MapStyle stil)
    {
        var (w, h) = MapSizes.Dimensions(MapSize.Standard, 16f / 9f);
        return new TileMap(w, h, TS, MapSettings.ForStyle(stil, MapSize.Standard), stil);
    }

    // --- Arten ---------------------------------------------------------------------

    [Fact]
    public void Tier_NeueArtenHintenAngehaengtDamitAlteSpielstaendeGelten()
    {
        Assert.Equal(8, (int)FoodSource.Bear);
        Assert.Equal(9, (int)FoodSource.Wolf);
        Assert.Equal(10, (int)FoodSource.Crocodile);
        Assert.Equal(11, (int)FoodSource.Snake);
    }

    [Fact]
    public void Tier_KrokodilIstGrossSchlangeKlein()
    {
        foreach (var art in new[] { FoodSource.Bear, FoodSource.Wolf, FoodSource.Crocodile, FoodSource.Snake })
        {
            Assert.True(art.IsPredator(), art.ToString());
            Assert.True(art.IsWild(), art.ToString());
            Assert.True(art.MustBeKilled(), art.ToString());
            Assert.False(art.IsHuntable(), art.ToString());
        }
        Assert.True(FoodSource.Bear.IsBigPredator());
        Assert.True(FoodSource.Crocodile.IsBigPredator());
        Assert.False(FoodSource.Wolf.IsBigPredator());
        Assert.False(FoodSource.Snake.IsBigPredator());
        Assert.False(FoodSource.Boar.IsBigPredator());
        Assert.True(FoodSource.Crocodile.Spoils());
        Assert.False(FoodSource.Snake.Spoils());
    }

    [Fact]
    public void Tier_WerteWieBaerUndWolf()
    {
        var s = new MapSettings();
        Assert.Equal(s.BearHealth, s.CrocodileHealth);
        Assert.Equal(s.BearDamage, s.CrocodileDamage);
        Assert.Equal(s.BearReloadSeconds, s.CrocodileReloadSeconds);
        Assert.Equal(s.BearFood, s.CrocodileFood);
        Assert.Equal(s.WolfHealth, s.SnakeHealth);
        Assert.Equal(s.WolfDamage, s.SnakeDamage);
        Assert.Equal(s.WolfReloadSeconds, s.SnakeReloadSeconds);
        Assert.Equal(3, s.CrocodileWaterTiles);
        Assert.Equal(1, s.SnakesPerGroupMin);
        Assert.Equal(2, s.SnakesPerGroupMax);
        Assert.True(s.CrocodileWanderSecondsMin > s.BoarWanderSecondsMin);
        Assert.True(s.SnakeWanderSecondsMin > s.BoarWanderSecondsMin);
    }

    // --- Karten --------------------------------------------------------------------

    [Theory]
    [InlineData(MapSize.Standard)]
    [InlineData(MapSize.Continent)]
    [InlineData(MapSize.World)]
    public void Karte_StilBestimmtDieRaubtiere(MapSize groesse)
    {
        var europa = MapSettings.ForStyle(MapStyle.Europa, groesse);
        Assert.True(europa.BearGroupsMax > 0 && europa.WolfPacksMax > 0);
        Assert.Equal(0, europa.CrocodileGroupsMax);
        Assert.Equal(0, europa.SnakeGroupsMax);

        var aegypten = MapSettings.ForStyle(MapStyle.Egypten, groesse);
        Assert.Equal(0, aegypten.BearGroupsMin);
        Assert.Equal(0, aegypten.BearGroupsMax);
        Assert.Equal(0, aegypten.WolfPacksMin);
        Assert.Equal(0, aegypten.WolfPacksMax);
        Assert.Equal(europa.BearGroupsMin, aegypten.CrocodileGroupsMin);
        Assert.Equal(europa.BearGroupsMax, aegypten.CrocodileGroupsMax);
        Assert.Equal((int)System.MathF.Ceiling(europa.WolfPacksMin * 1.5f), aegypten.SnakeGroupsMin);
        Assert.Equal((int)System.MathF.Ceiling(europa.WolfPacksMax * 1.5f), aegypten.SnakeGroupsMax);

        var wiking = MapSettings.ForStyle(MapStyle.Wiking, groesse);
        Assert.Equal(0, wiking.BearGroupsMin);
        Assert.Equal(0, wiking.BearGroupsMax);
        Assert.Equal(europa.WolfPacksMin, wiking.WolfPacksMin);
        Assert.Equal(europa.WolfPacksMax, wiking.WolfPacksMax);
        Assert.Equal(0, wiking.CrocodileGroupsMax);
        Assert.Equal(0, wiking.SnakeGroupsMax);

        Assert.Equal(0, new MapSettings().CrocodileGroupsMax);
        Assert.Equal(0, new MapSettings().SnakeGroupsMax);
    }

    [Fact]
    public void Karte_AegyptenHatKrokodileAmUferUndSchlangenImSand()
    {
        int krokodile = 0;
        for (int i = 0; i < 8; i++)
        {
            var karte = Zufallskarte(MapStyle.Egypten);
            Assert.Equal(0, karte.BearCount);
            Assert.Equal(0, karte.WolfCount);
            Assert.InRange(karte.SnakeCount, 1, karte.Settings.SnakeGroupsMax * karte.Settings.SnakesPerGroupMax);
            Assert.InRange(karte.CrocodileCount, 0, karte.Settings.CrocodileGroupsMax * karte.Settings.CrocodilesPerGroupMax);
            krokodile += karte.CrocodileCount;

            int gefunden = 0;
            for (int x = 0; x < karte.Width; x++)
                for (int y = 0; y < karte.Height; y++)
                {
                    var t = karte.GetTile(x, y);
                    if (!t.Food.IsPredator()) continue;
                    gefunden++;
                    Assert.True(t.Food is FoodSource.Crocodile or FoodSource.Snake or FoodSource.Leopard, $"{t.Food} auf Ägypten ({x}, {y})");
                    Assert.Null(t.ResourceType);
                    Assert.True(karte.IsLivePredator(x, y));
                    Assert.Equal(karte.PredatorMaxHealth(t.Food), t.Animal.Health);
                    if (t.Food == FoodSource.Crocodile)
                    {
                        Assert.True(t.Type is TileType.Grassland or TileType.Sand, $"Krokodil auf {t.Type}");
                        Assert.True(Wasserabstand(karte, x, y) <= karte.Settings.CrocodileWaterTiles,
                                    $"Krokodil ({x}, {y}) {Wasserabstand(karte, x, y)} Kacheln vom Wasser");
                    }
                    else if (t.Food == FoodSource.Leopard)   // LE: Wiese oder Sand
                    {
                        Assert.True(t.Type is TileType.Grassland or TileType.Sand, $"Leopard auf {t.Type}");
                    }
                    else
                    {
                        Assert.Equal(TileType.Sand, t.Type);
                    }
                    Assert.True(karte.BuildingDistance(x, y) >= karte.Settings.PredatorBuildingDistance,
                                $"Raubtier ({x}, {y}) nur {karte.BuildingDistance(x, y)} Kacheln von einem Gebäude");
                    foreach (var owner in new[] { 0, 1 })
                    {
                        var (sx, sy) = karte.StartPosition(owner);
                        Assert.True(System.Math.Abs(x - sx) + System.Math.Abs(y - sy) >= 2 * karte.Settings.PredatorStartDistance - 4,
                                    $"Raubtier ({x}, {y}) zu nah am Startplatz ({sx}, {sy})");
                    }
                }
            Assert.Equal(karte.CrocodileCount + karte.SnakeCount + karte.LeopardCount, gefunden);
        }
        Assert.True(krokodile >= 8, $"auf 8 Karten nur {krokodile} Krokodile");
    }

    [Fact]
    public void Karte_WikingOhneBaerenMitWoelfen()
    {
        int woelfe = 0;
        for (int i = 0; i < 4; i++)
        {
            var karte = Zufallskarte(MapStyle.Wiking);
            Assert.Equal(0, karte.BearCount);
            Assert.Equal(0, karte.CrocodileCount);
            Assert.Equal(0, karte.SnakeCount);
            woelfe += karte.WolfCount;
        }
        Assert.True(woelfe > 0, "auf 4 Wiking-Karten kein Wolf");
    }

    [Fact]
    public void Karte_EuropaBehaeltBaerenUndWoelfe()
    {
        for (int i = 0; i < 3; i++)
        {
            var karte = Zufallskarte(MapStyle.Europa);
            Assert.True(karte.BearCount >= 1);
            Assert.True(karte.WolfCount >= 2);
            Assert.Equal(0, karte.CrocodileCount);
            Assert.Equal(0, karte.SnakeCount);
        }
    }

    // --- Aufstellen ------------------------------------------------------------------

    [Fact]
    public void Tier_KrokodilNurAmWasser()
    {
        var karte = MitUfer();
        Assert.False(karte.PlacePredator(FoodSource.Crocodile, 20, 10));   // 14 Kacheln vom Wasser
        Assert.False(karte.PlacePredator(FoodSource.Crocodile, 10, 10));   // 4 Kacheln - eine zu weit
        Assert.False(karte.PlacePredator(FoodSource.Crocodile, 5, 10));    // im Wasser
        Assert.True(karte.PlacePredator(FoodSource.Crocodile, 9, 10));     // 3 Kacheln
        karte.GetTile(8, 12).Type = TileType.Sand;
        Assert.True(karte.PlacePredator(FoodSource.Crocodile, 8, 12));     // Ufersand geht auch
        var t = karte.GetTile(9, 10);
        Assert.Equal(FoodSource.Crocodile, t.Food);
        Assert.Null(t.ResourceType);
        Assert.Equal(karte.Settings.CrocodileHealth, t.Animal.Health);
        Assert.True(karte.IsLivePredator(9, 10));
        Assert.Equal(2, karte.CrocodileCount);
        Assert.Equal(0, karte.BearCount);
    }

    [Fact]
    public void Tier_SchlangeNurImSand()
    {
        var karte = MitSand();
        Assert.False(karte.PlacePredator(FoodSource.Snake, 5, 5));         // Wiese
        Assert.True(karte.PlacePredator(FoodSource.Snake, 15, 15));
        Assert.False(karte.PlacePredator(FoodSource.Snake, 15, 15));       // besetzt
        var t = karte.GetTile(15, 15);
        Assert.Equal(FoodSource.Snake, t.Food);
        Assert.Null(t.ResourceType);
        Assert.Equal(karte.Settings.SnakeHealth, t.Animal.Health);
        Assert.Equal(1, karte.SnakeCount);
        Assert.Equal(0, karte.WolfCount);
        // Bär und Wolf bleiben auf der Wiese
        Assert.False(karte.PlacePredator(FoodSource.Wolf, 12, 12));
        Assert.True(karte.PlacePredator(FoodSource.Wolf, 5, 5));
    }

    // --- Wandern -------------------------------------------------------------------

    [Fact]
    public void Tier_KrokodilEntferntSichNieVomWasser()
    {
        var s = new MapSettings { CrocodileWanderSecondsMin = 0.3f, CrocodileWanderSecondsMax = 0.6f };
        var karte = MitUfer(s);
        Assert.True(karte.PlacePredator(FoodSource.Crocodile, 8, 15));
        var tier = karte.GetTile(8, 15).Animal;
        var besucht = new HashSet<(int, int)>();
        var keiner = new List<Unit>();
        for (int i = 0; i < 20 * 300; i++)
        {
            karte.UpdatePredators(0.05f, keiner);
            var (x, y) = karte.LocatePredator(tier) ?? throw new Xunit.Sdk.XunitException("Krokodil verschwunden");
            besucht.Add((x, y));
            Assert.InRange(x, 7, 9);                                       // Ufer bis 3 Kacheln vom Wasser
            Assert.Equal(FoodSource.Crocodile, karte.GetTile(x, y).Food);
        }
        Assert.True(besucht.Count >= 5, $"das Krokodil stand nur auf {besucht.Count} Kacheln");
        Assert.Equal(1, karte.CrocodileCount);
    }

    [Fact]
    public void Tier_SchlangeBleibtImSand()
    {
        var s = new MapSettings { SnakeWanderSecondsMin = 0.3f, SnakeWanderSecondsMax = 0.6f };
        var karte = MitSand(s);
        Assert.True(karte.PlacePredator(FoodSource.Snake, 15, 15));
        var tier = karte.GetTile(15, 15).Animal;
        var besucht = new HashSet<(int, int)>();
        var keiner = new List<Unit>();
        for (int i = 0; i < 20 * 300; i++)
        {
            karte.UpdatePredators(0.05f, keiner);
            var (x, y) = karte.LocatePredator(tier) ?? throw new Xunit.Sdk.XunitException("Schlange verschwunden");
            besucht.Add((x, y));
            Assert.InRange(x, 10, 20);
            Assert.InRange(y, 10, 20);
        }
        Assert.True(besucht.Count >= 5, $"die Schlange lag nur auf {besucht.Count} Kacheln");
    }

    [Fact]
    public void Tier_KrokodilHaeltAbstandZuGebaeuden()
    {
        var s = new MapSettings { CrocodileWanderSecondsMin = 0.3f, CrocodileWanderSecondsMax = 0.6f };
        var karte = MitUfer(s);
        Assert.True(karte.PlacePredator(FoodSource.Crocodile, 8, 15));
        var tier = karte.GetTile(8, 15).Animal;
        karte.AddBuilding(9, 16, "Haus", 0, 2);                            // direkt neben dem Krokodil
        var keiner = new List<Unit>();
        for (int i = 0; i < 20 * 120; i++)
            karte.UpdatePredators(0.05f, keiner);
        var (x, y) = karte.LocatePredator(tier) ?? throw new Xunit.Sdk.XunitException("Krokodil verschwunden");
        Assert.True(karte.BuildingDistance(x, y) >= s.PredatorBuildingDistance, $"Krokodil ({x}, {y}) zu nah am Haus");
        Assert.InRange(x, 7, 9);
    }

    // --- Zuschlagen ------------------------------------------------------------------

    [Fact]
    public void Tier_KrokodilBeisstVollWieDerBaer()
    {
        var karte = MitUfer();
        Assert.True(karte.PlacePredator(FoodSource.Crocodile, 8, 10));
        var tier = karte.GetTile(8, 10).Animal;
        var dorfi = Einheit(UnitType.Villager, Mitte(9, 10));
        var s = Assert.Single(karte.UpdatePredators(1f / 60f, new List<Unit> { dorfi }));
        Assert.Equal(FoodSource.Crocodile, s.Kind);
        Assert.Equal((8, 10), (s.X, s.Y));
        Assert.Equal(System.Math.Max(1, karte.Settings.CrocodileDamage - dorfi.Armor), s.Damage);
        Assert.Equal(karte.Settings.CrocodileReloadSeconds, tier.AttackCooldown, 3);
        Assert.True(karte.InPredatorDanger(9, 10));
        Assert.False(karte.InPredatorDanger(14, 10));
    }

    [Fact]
    public void Tier_SchlangeBeisstDorfbewohnerGedaempftSoldatenVoll()
    {
        var karte = MitSand();
        Assert.True(karte.PlacePredator(FoodSource.Snake, 15, 15));
        var tier = karte.GetTile(15, 15).Animal;
        var dorfi = Einheit(UnitType.Villager, Mitte(16, 15));
        var s = Assert.Single(karte.UpdatePredators(1f / 60f, new List<Unit> { dorfi }));
        Assert.Equal(FoodSource.Snake, s.Kind);
        Assert.Equal(System.Math.Max(1, System.Math.Min(karte.Settings.SnakeDamage, dorfi.AttackPower / 2)), s.Damage);
        Assert.Equal(karte.Settings.SnakeReloadSeconds, tier.AttackCooldown, 3);

        var karte2 = MitSand();
        Assert.True(karte2.PlacePredator(FoodSource.Snake, 15, 15));
        var soldat = Einheit(UnitType.Militia, Mitte(14, 15));
        var s2 = Assert.Single(karte2.UpdatePredators(1f / 60f, new List<Unit> { soldat }));
        Assert.Equal(System.Math.Max(1, karte2.Settings.SnakeDamage - soldat.Armor), s2.Damage);
        Assert.True(karte2.GetTile(15, 15).Animal.FacingLeft);
    }

    // --- Erlegen -------------------------------------------------------------------

    [Fact]
    public void Tier_ErlegtesKrokodilLiegtAlsFleisch()
    {
        var karte = MitUfer();
        Assert.True(karte.PlacePredator(FoodSource.Crocodile, 8, 10));
        var tier = karte.GetTile(8, 10).Animal;
        Assert.False(karte.DamageAnimal(8, 10, karte.Settings.CrocodileHealth - 1));
        Assert.True(karte.DamageAnimal(8, 10, 5));
        var t = karte.GetTile(8, 10);
        Assert.Equal(FoodSource.Crocodile, t.Food);
        Assert.True(tier.Slaughtered);
        Assert.Equal(AoE.Core.Entities.Resource.Food, t.ResourceType);
        Assert.Equal(karte.Settings.CrocodileFood, t.ResourceAmount);
        Assert.Equal(1, karte.CrocodileCount);
        Assert.False(karte.IsLivePredator(8, 10));
        Assert.Equal((8, 10), karte.LocatePredator(tier));
    }

    [Fact]
    public void Tier_ErlegteSchlangeVerschwindet()
    {
        var karte = MitSand();
        Assert.True(karte.PlacePredator(FoodSource.Snake, 15, 15));
        Assert.True(karte.DamageAnimal(15, 15, 1000));
        var t = karte.GetTile(15, 15);
        Assert.Equal(FoodSource.None, t.Food);
        Assert.Null(t.Animal);
        Assert.Null(t.ResourceType);
        Assert.Equal(0, karte.SnakeCount);
    }

    [Fact]
    public void Tier_LocatePredatorFindetKrokodilUndSchlange()
    {
        var karte = MitUfer();
        karte.GetTile(20, 20).Type = TileType.Sand;
        Assert.True(karte.PlacePredator(FoodSource.Crocodile, 7, 4));
        Assert.True(karte.PlacePredator(FoodSource.Snake, 20, 20));
        Assert.Equal((7, 4), karte.LocatePredator(karte.GetTile(7, 4).Animal));
        Assert.Equal((20, 20), karte.LocatePredator(karte.GetTile(20, 20).Animal));
    }

    // --- Spielstand, Aas, Abräumen (TileMap.cs) -------------------------------------

    [Fact]
    public void Stand_KrokodilUndSchlangeUeberstehenSpeichernUndLaden()
    {
        var karte = MitUfer();
        karte.GetTile(20, 20).Type = TileType.Sand;
        Assert.True(karte.PlacePredator(FoodSource.Crocodile, 8, 4));
        Assert.True(karte.PlacePredator(FoodSource.Snake, 20, 20));
        karte.DamageAnimal(8, 4, 7);
        var p1 = new Player(0, "P1", "Briten");
        var p2 = new Player(1, "P2", "Azteken");

        var stand = SaveGameStore.Deserialize(SaveGameStore.Serialize(SaveGameMapper.Capture(karte, p1, p2, MapSize.Test)));
        var (geladen, _, _) = SaveGameMapper.Restore(stand);

        Assert.Equal(1, geladen.CrocodileCount);
        Assert.Equal(1, geladen.SnakeCount);
        Assert.Equal(FoodSource.Crocodile, geladen.GetTile(8, 4).Food);
        Assert.Equal(FoodSource.Snake, geladen.GetTile(20, 20).Food);
        Assert.Equal(karte.Settings.CrocodileHealth - 7, geladen.GetTile(8, 4).Animal.Health);
        Assert.True(geladen.IsLivePredator(20, 20));
    }

    [Fact]
    public void Stand_KrokodilfleischSchrumpftUndVerdirbt()
    {
        var karte = MitUfer();
        Assert.True(karte.PlacePredator(FoodSource.Crocodile, 8, 10));
        Assert.True(karte.DamageAnimal(8, 10, 1000));
        var t = karte.GetTile(8, 10);
        Assert.Equal(0, karte.MeatStage(8, 10));
        t.ResourceAmount = karte.Settings.CrocodileFood / 2 - 1;
        Assert.Equal(2, karte.MeatStage(8, 10));
        int vorher = t.ResourceAmount;
        for (int i = 0; i < 100; i++)
            karte.UpdateSpoilage(0.1f);
        Assert.True(t.ResourceAmount < vorher, "Krokodilfleisch verdirbt nicht");
    }

    [Fact]
    public void Stand_AbgeraeumtesKrokodilFaelltAusDerListe()
    {
        var karte = MitUfer();
        karte.GetTile(20, 20).Type = TileType.Sand;
        Assert.True(karte.PlacePredator(FoodSource.Crocodile, 8, 10));
        Assert.True(karte.PlacePredator(FoodSource.Snake, 20, 20));
        karte.RemoveSheep(8, 10);
        karte.RemoveSheep(20, 20);
        Assert.Equal(0, karte.CrocodileCount);
        Assert.Equal(0, karte.SnakeCount);
    }

    [Fact]
    public void Stand_NeuAufbauenZaehltKrokodilUndSchlange()
    {
        var karte = MitUfer();
        karte.GetTile(20, 20).Type = TileType.Sand;
        Assert.True(karte.PlacePredator(FoodSource.Crocodile, 8, 10));
        Assert.True(karte.PlacePredator(FoodSource.Snake, 20, 20));
        karte.RebuildWildAnimals();
        Assert.Equal(1, karte.CrocodileCount);
        Assert.Equal(1, karte.SnakeCount);
    }
}
