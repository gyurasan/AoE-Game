using AoE.Core.Combat;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;
using BoatGatherWorld = AgeOfEvolutions.Core.Data.BoatGatherWorld;
using CoreUnits = AgeOfEvolutions.Core.Data.CoreUnits;
using DataMap = AgeOfEvolutions.Core.Data.TileMap;
using DataUnit = AgeOfEvolutions.Core.Data.Unit;
using FoodSource = AgeOfEvolutions.Core.Data.FoodSource;
using GameUnitType = AgeOfEvolutions.Core.Data.UnitType;
using MapSettings = AgeOfEvolutions.Core.Data.MapSettings;
using TileType = AgeOfEvolutions.Core.Data.TileType;
using UnitCategory = AgeOfEvolutions.Core.Data.UnitCategory;

namespace AoE.Tests;

/// <summary>
/// Fischerboote (Nutzer 2026-12-16: „wurden die fischer boote schon realisiert“ → „bitte dann gleich
/// Einbauen und Testen“): Werte nach AoE II, Traglast 15 im Sammelauftrag (auch nach dem Laden),
/// und die Sammelwelt auf dem Wasser - Fisch nur im selben Gewässer, Abgabe nur am fertigen eigenen
/// Hafen auf einer befahrbaren Kachel.
/// </summary>
public class FischerbootTests
{
    // Leere Karte 30 × 20: links Wiese (x 0..14), rechts Meer (x 15..29), dazu ein Teich
    // x 10..12, y 10..12 mitten im Land - ein eigenes Gewässer
    private static DataMap Kueste()
    {
        var karte = DataMap.CreateBlank(30, 20, 32, new MapSettings());
        for (int x = 15; x < 30; x++)
            for (int y = 0; y < 20; y++)
                Wasser(karte, x, y);
        for (int x = 10; x <= 12; x++)
            for (int y = 10; y <= 12; y++)
                Wasser(karte, x, y);
        karte.InvalidateNavigation();
        return karte;
    }

    private static void Wasser(DataMap karte, int x, int y)
    {
        var t = karte.GetTile(x, y);
        t.Type = TileType.Water;
        t.Walkable = false;
        t.Buildable = false;
    }

    private static void Fisch(DataMap karte, int x, int y, int menge = 200)
    {
        var t = karte.GetTile(x, y);
        t.ResourceType = Resource.Food;
        t.ResourceAmount = menge;
        t.Food = FoodSource.Fish;
    }

    [Fact]
    public void Fischerboot_hat_seine_Werte()
    {
        var boot = new FishingBoat(0, new Position(0, 0));
        Assert.Equal("FishingBoat", boot.Type);
        Assert.Equal(60, boot.Stats.HitPoints);
        Assert.Equal(0, boot.Stats.BaseAttack);
        Assert.Equal(15, FishingBoat.CARRY_CAPACITY);
        Assert.True(FishingBoat.GATHER_FACTOR > 1f);
        // Ein Schiff: das Kriegsschiff trifft es härter als eine Miliz
        var krieg = new WarShip(1, new Position(1, 0));
        var miliz = new Militia(0, new Position(1, 0));
        Assert.True(DamageCalculator.CalculateDamage(krieg, boot) > DamageCalculator.CalculateDamage(krieg, miliz));
    }

    [Fact]
    public void Spieltyp_Fischerboot_ist_ein_Schiff_mit_Traglast_15()
    {
        Assert.IsType<FishingBoat>(CoreUnits.Create(GameUnitType.FishingBoat, 0));
        Assert.Equal("Fischerboot", CoreUnits.GermanName(GameUnitType.FishingBoat));
        Assert.Equal(UnitCategory.Ship, CoreUnits.CategoryOf(GameUnitType.FishingBoat));
        Assert.True(DataUnit.IsShipType(GameUnitType.FishingBoat));
        Assert.False(DataUnit.IsShipType(GameUnitType.Villager));
        Assert.Equal(15, CoreUnits.CarryCapacity(GameUnitType.FishingBoat));
        Assert.Equal(GatherJob.CARRY_CAPACITY, CoreUnits.CarryCapacity(GameUnitType.Villager));
    }

    [Fact]
    public void Sammelauftrag_mit_Traglast_15_faengt_15_bevor_er_abliefert()
    {
        var karte = Kueste();
        Fisch(karte, 20, 5);
        karte.AddBuilding(14, 5, "Hafen", 0, 3);
        var welt = new BoatGatherWorld(karte);
        var job = new GatherJob(0, Resource.Food, new Position(20, 5), 0, FishingBoat.CARRY_CAPACITY);
        Assert.Equal(0, job.Arrive(welt));
        Assert.Equal(GatherPhase.Gathering, job.Phase);
        // 0,33 je Sekunde: nach 40 s sind es 13 - noch nicht voll
        for (int i = 0; i < 80; i++)
            job.Update(0.5f, welt);
        Assert.Equal(GatherPhase.Gathering, job.Phase);
        Assert.Equal(13, job.Carrying);
        for (int i = 0; i < 20; i++)
            job.Update(0.5f, welt);
        Assert.Equal(GatherPhase.ToDropOff, job.Phase);
        Assert.Equal(15, job.Carrying);
        Assert.Equal(185, karte.GetTile(20, 5).ResourceAmount);
        // Abgeliefert wird alles
        Assert.Equal(15, job.Arrive(welt));
        Assert.Equal(GatherPhase.ToSource, job.Phase);
    }

    [Fact]
    public void Traglast_kommt_beim_Laden_aus_dem_Typ()
    {
        var stand = new GatherJobState(0, Resource.Food, new Position(3, 3), null, GatherPhase.Gathering, 14, 0.5f);
        Assert.Equal(14, GatherJob.FromState(stand, FishingBoat.CARRY_CAPACITY).Carrying);
        Assert.Equal(15, GatherJob.FromState(stand, FishingBoat.CARRY_CAPACITY).Capacity);
        // Ohne Angabe (Dorfbewohner): begrenzt auf 10 wie bisher
        Assert.Equal(GatherJob.CARRY_CAPACITY, GatherJob.FromState(stand).Carrying);
        // Unsinnige Traglast: die des Dorfbewohners
        Assert.Equal(GatherJob.CARRY_CAPACITY, new GatherJob(0, Resource.Food, new Position(0, 0), 0, 0).Capacity);
    }

    [Fact]
    public void Boot_findet_nur_Fisch_im_eigenen_Gewaesser()
    {
        var karte = Kueste();
        Fisch(karte, 12, 11);   // im Teich, drei Kacheln vom Boot
        Fisch(karte, 25, 11);   // im Meer, zehn Kacheln vom Boot
        var welt = new BoatGatherWorld(karte);
        var gefunden = welt.FindNearestSource(new Position(15, 11), Resource.Food, GatherJob.SEARCH_RADIUS);
        Assert.Equal(new Position(25, 11), gefunden);
        // Vom Teich aus der Teichfisch
        Assert.Equal(new Position(12, 11), welt.FindNearestSource(new Position(10, 10), Resource.Food, GatherJob.SEARCH_RADIUS));
        // Holz, Gold, Stein: nie
        Assert.Null(welt.FindNearestSource(new Position(15, 11), Resource.Wood, 50));
    }

    [Fact]
    public void Boot_sucht_bis_SEARCH_RADIUS_auch_bei_kleinerem_Radius()
    {
        var karte = Kueste();
        Fisch(karte, 29, 0);
        var welt = new BoatGatherWorld(karte);
        // gut 10 Kacheln: gefunden, auch wenn der Auftrag nur 1 Kachel weit sucht
        Assert.Equal(new Position(29, 0), welt.FindNearestSource(new Position(20, 5), Resource.Food, 1));
        // gut 23 Kacheln: weiter als BoatGatherWorld.SEARCH_RADIUS (16)
        Assert.Null(welt.FindNearestSource(new Position(15, 19), Resource.Food, GatherJob.SEARCH_RADIUS));
    }

    [Fact]
    public void Boot_faengt_nur_Fisch_nicht_an_Land()
    {
        var karte = Kueste();
        var beeren = karte.GetTile(5, 5);
        beeren.ResourceType = Resource.Food;
        beeren.ResourceAmount = 100;
        beeren.Food = FoodSource.Berries;
        var welt = new BoatGatherWorld(karte);
        Assert.Equal(0, welt.AmountAt(new Position(5, 5), Resource.Food));
        Assert.Equal(0, welt.Harvest(new Position(5, 5), Resource.Food, 5));
        Assert.Equal(100, beeren.ResourceAmount);
        // Ein leer gefischter Schwarm verschwindet
        Fisch(karte, 20, 5, 3);
        Assert.Equal(3, welt.Harvest(new Position(20, 5), Resource.Food, 10));
        Assert.Null(karte.GetTile(20, 5).ResourceType);
        Assert.Equal(0, welt.AmountAt(new Position(20, 5), Resource.Food));
    }

    [Fact]
    public void Abgabe_nur_am_fertigen_eigenen_Hafen_auf_dem_Wasser()
    {
        var karte = Kueste();
        var welt = new BoatGatherWorld(karte);
        // Ohne Hafen keine Abgabe - das Stadtzentrum an Land erreicht kein Boot
        karte.AddBuilding(2, 2, "Stadtzentrum", 0, 4);
        Assert.Null(welt.FindNearestDropOff(new Position(20, 6), 0, Resource.Food));

        var hafen = karte.AddBuilding(14, 5, "Hafen", 0, 3);   // x 14..16, y 5..7
        var abgabe = welt.FindNearestDropOff(new Position(20, 6), 0, Resource.Food);
        Assert.Equal(new Position(17, 6), abgabe);
        Assert.True(karte.IsNavigable(17, 6));
        // Fremder Hafen: nicht für Spieler 1
        Assert.Null(welt.FindNearestDropOff(new Position(20, 6), 1, Resource.Food));
        // Nur Nahrung
        Assert.Null(welt.FindNearestDropOff(new Position(20, 6), 0, Resource.Wood));
        // Vom Teich aus ist der Hafen am Meer nicht erreichbar
        Assert.Null(welt.FindNearestDropOff(new Position(11, 11), 0, Resource.Food));
        // Baustelle: noch keine Abgabe
        hafen.Construction = new Construction(30f);
        Assert.Null(welt.FindNearestDropOff(new Position(20, 6), 0, Resource.Food));
    }
}
