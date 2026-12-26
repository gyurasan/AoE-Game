using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Age = AoE.Core.Economy.Age;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    // Ausbildung im Stadtzentrum, Werte laut Spezifikation (Kapitel
    // „Der Dorfbewohner-Loop"): 25 Nahrung, rund 25 Sekunden
    internal static readonly Dictionary<Resource, int> VillagerCost = new() { [Resource.Food] = 25 };

    // Was ein Gebäude ausbildet (P1): Einheit, Kosten, Sekunden und ab welchem Zeitalter
    // (die Tasten dazu: ProductKeys). Kosten und Zeiten nach AoE II
    internal static readonly (BuildingType Building, UnitType Unit, Dictionary<Resource, int> Cost, float Seconds, Age From)[] Products =
    {
        (BuildingType.TownCenter, UnitType.Villager, VillagerCost, VILLAGER_TRAIN_SECONDS, Age.Dark),
        (BuildingType.Barracks, UnitType.Militia,
         new Dictionary<Resource, int> { [Resource.Food] = 60, [Resource.Gold] = 20 }, 21f, Age.Dark),
        (BuildingType.ArcheryRange, UnitType.Archer,
         new Dictionary<Resource, int> { [Resource.Wood] = 25, [Resource.Gold] = 45 }, 35f, Age.Feudal),
        (BuildingType.Stable, UnitType.Scout,
         new Dictionary<Resource, int> { [Resource.Food] = 80 }, 30f, Age.Feudal),
        // Konter-Einheiten (F2, Nutzer 2026-12-17), Taste W, Kosten und Zeiten wie in AoE II:
        // Speerkämpfer und Plänkler ab der Feudalzeit, der Ritter ab der Ritterzeit
        (BuildingType.Barracks, UnitType.SpearMan,
         new Dictionary<Resource, int> { [Resource.Food] = 35, [Resource.Wood] = 25 }, 22f, Age.Feudal),
        (BuildingType.ArcheryRange, UnitType.Skirmisher,
         new Dictionary<Resource, int> { [Resource.Food] = 25, [Resource.Wood] = 35 }, 22f, Age.Feudal),
        (BuildingType.Stable, UnitType.Cavalry,
         new Dictionary<Resource, int> { [Resource.Food] = 60, [Resource.Gold] = 75 }, 30f, Age.Castle),
        // Belagerung (F15): Rammbock und Katapult (Mangonel) ab der Ritterzeit in der Werkstatt.
        (BuildingType.SiegeWorkshop, UnitType.Ram,
         new Dictionary<Resource, int> { [Resource.Wood] = 160, [Resource.Gold] = 75 }, 36f, Age.Castle),
        (BuildingType.SiegeWorkshop, UnitType.Catapult,
         new Dictionary<Resource, int> { [Resource.Wood] = 160, [Resource.Gold] = 135 }, 46f, Age.Castle),
        // Burg (F17): Langbogenschütze ab der Ritterzeit, den Tribok gibt es nur hier
        (BuildingType.Castle, UnitType.Longbowman,
         new Dictionary<Resource, int> { [Resource.Wood] = 35, [Resource.Gold] = 40 }, 18f, Age.Castle),
        (BuildingType.Castle, UnitType.Trebuchet,
         new Dictionary<Resource, int> { [Resource.Wood] = 200, [Resource.Gold] = 200 }, 50f, Age.Imperial),
        // Hafen (Wiking-Karte, Nutzer 2026-11-07): Transportschiff schon in der Dunklen Zeit (AoE II:
        // 125 Holz, 46 s), das Kriegsschiff (Galeere: 90 Holz + 30 Gold, 60 s) ab der Feudalzeit
        (BuildingType.Dock, UnitType.TransportShip,
         new Dictionary<Resource, int> { [Resource.Wood] = 125 }, 46f, Age.Dark),
        (BuildingType.Dock, UnitType.WarShip,
         new Dictionary<Resource, int> { [Resource.Wood] = 90, [Resource.Gold] = 30 }, 60f, Age.Feudal),
        // Fischerboot (Nutzer 2026-12-16): wie in AoE II 75 Holz, 40 s, schon in der Dunklen Zeit
        (BuildingType.Dock, UnitType.FishingBoat,
         new Dictionary<Resource, int> { [Resource.Wood] = 75 }, 40f, Age.Dark),
        // Mönch (F16, Nutzer 2026-12-17): im Kloster ab der Ritterzeit, wie in AoE II 100 Gold, 51 s;
        // er heilt eigene Verwundete (RTSGameplayScreen.Kloster)
        (BuildingType.Monastery, UnitType.Monk,
         new Dictionary<Resource, int> { [Resource.Gold] = 100 }, 51f, Age.Castle),
    };

    // Was sich bauen lässt, mit dem deutschen Namen - er ist zugleich der Gebäudetyp der Karte
    // (TileMap.AddBuilding). Die Tasten dazu: BuildMenu.
    internal static readonly Dictionary<BuildingType, string> BuildingNames = new()
    {
        [BuildingType.House] = "Haus",
        [BuildingType.Mill] = "Mühle",
        [BuildingType.LumberCamp] = "Holzfällerlager",
        [BuildingType.MiningCamp] = "Bergbaulager",
        [BuildingType.Farm] = "Farm",
        [BuildingType.Tower] = "Wachturm",
        [BuildingType.Dock] = "Hafen",
        [BuildingType.Barracks] = "Kaserne",
        [BuildingType.PalisadeWall] = "Palisadenmauer",
        [BuildingType.ArcheryRange] = "Schießstand",
        [BuildingType.Stable] = "Stall",
        [BuildingType.Blacksmith] = "Schmiede",
        [BuildingType.Market] = "Markt",
        [BuildingType.StoneWall] = "Steinmauer",
        [BuildingType.TownCenter] = "Stadtzentrum",
        [BuildingType.SiegeWorkshop] = "Belagerungswerkstatt",
        [BuildingType.University] = "Universität",
        [BuildingType.Monastery] = "Kloster",
        [BuildingType.Castle] = "Burg",
        [BuildingType.Wonder] = "Wunder",
    };
}
