using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Age = AoE.Core.Economy.Age;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Ausbildung im Stadtzentrum, Werte laut Spezifikation (Kapitel
    // „Der Dorfbewohner-Loop"): 25 Nahrung, rund 25 Sekunden
    private static readonly Dictionary<Resource, int> VillagerCost = new() { [Resource.Food] = 25 };

    // Was ein ausgewähltes eigenes Gebäude ausbildet (P1): Taste, Einheit, Kosten,
    // Sekunden und ab welchem Zeitalter. Kosten und Zeiten nach AoE II
    private static readonly (BuildingType Building, Keys Key, UnitType Unit, Dictionary<Resource, int> Cost, float Seconds, Age From)[] Products =
    {
        (BuildingType.TownCenter, Keys.Q, UnitType.Villager, VillagerCost, VILLAGER_TRAIN_SECONDS, Age.Dark),
        (BuildingType.Barracks, Keys.Q, UnitType.Militia,
         new Dictionary<Resource, int> { [Resource.Food] = 60, [Resource.Gold] = 20 }, 21f, Age.Dark),
        (BuildingType.ArcheryRange, Keys.Q, UnitType.Archer,
         new Dictionary<Resource, int> { [Resource.Wood] = 25, [Resource.Gold] = 45 }, 35f, Age.Feudal),
        (BuildingType.Stable, Keys.Q, UnitType.Scout,
         new Dictionary<Resource, int> { [Resource.Food] = 80 }, 30f, Age.Feudal),
        // Konter-Einheiten (F2, Nutzer 2026-12-17), Taste W, Kosten und Zeiten wie in AoE II:
        // Speerkämpfer und Plänkler ab der Feudalzeit, der Ritter ab der Ritterzeit
        (BuildingType.Barracks, Keys.W, UnitType.SpearMan,
         new Dictionary<Resource, int> { [Resource.Food] = 35, [Resource.Wood] = 25 }, 22f, Age.Feudal),
        (BuildingType.ArcheryRange, Keys.W, UnitType.Skirmisher,
         new Dictionary<Resource, int> { [Resource.Food] = 25, [Resource.Wood] = 35 }, 22f, Age.Feudal),
        (BuildingType.Stable, Keys.W, UnitType.Cavalry,
         new Dictionary<Resource, int> { [Resource.Food] = 60, [Resource.Gold] = 75 }, 30f, Age.Castle),
        // Belagerung (F15): Rammbock und Katapult (Mangonel) ab der Ritterzeit in der Werkstatt.
        (BuildingType.SiegeWorkshop, Keys.Q, UnitType.Ram,
         new Dictionary<Resource, int> { [Resource.Wood] = 160, [Resource.Gold] = 75 }, 36f, Age.Castle),
        (BuildingType.SiegeWorkshop, Keys.W, UnitType.Catapult,
         new Dictionary<Resource, int> { [Resource.Wood] = 160, [Resource.Gold] = 135 }, 46f, Age.Castle),
        // Burg (F17): Langbogenschütze ab der Ritterzeit, den Tribok gibt es nur hier
        (BuildingType.Castle, Keys.Q, UnitType.Longbowman,
         new Dictionary<Resource, int> { [Resource.Wood] = 35, [Resource.Gold] = 40 }, 18f, Age.Castle),
        (BuildingType.Castle, Keys.W, UnitType.Trebuchet,
         new Dictionary<Resource, int> { [Resource.Wood] = 200, [Resource.Gold] = 200 }, 50f, Age.Imperial),
        // Hafen (Wiking-Karte, Nutzer 2026-11-07): Transportschiff schon in der Dunklen Zeit (AoE II:
        // 125 Holz, 46 s), das Kriegsschiff (Galeere: 90 Holz + 30 Gold, 60 s) ab der Feudalzeit
        (BuildingType.Dock, Keys.Q, UnitType.TransportShip,
         new Dictionary<Resource, int> { [Resource.Wood] = 125 }, 46f, Age.Dark),
        (BuildingType.Dock, Keys.W, UnitType.WarShip,
         new Dictionary<Resource, int> { [Resource.Wood] = 90, [Resource.Gold] = 30 }, 60f, Age.Feudal),
        // Fischerboot (Nutzer 2026-12-16): wie in AoE II 75 Holz, 40 s, schon in der Dunklen Zeit
        (BuildingType.Dock, Keys.E, UnitType.FishingBoat,
         new Dictionary<Resource, int> { [Resource.Wood] = 75 }, 40f, Age.Dark),
        // Mönch (F16, Nutzer 2026-12-17): im Kloster ab der Ritterzeit, wie in AoE II 100 Gold, 51 s;
        // er heilt eigene Verwundete (RTSGameplayScreen.Kloster)
        (BuildingType.Monastery, Keys.Q, UnitType.Monk,
         new Dictionary<Resource, int> { [Resource.Gold] = 100 }, 51f, Age.Castle),
    };

    // Bilder der Soldaten (Content/Einheiten): Stand und zwei Laufbilder je Spielerfarbe,
    // und wie groß sie neben einem Dorfbewohner stehen - der Späher sitzt zu Pferd
    private static readonly (UnitType Unit, string Asset, float Scale)[] SoldierSprites =
    {
        (UnitType.Militia, "Einheiten/krieger", 1f),   // F14: Stufe 0, die weiteren in UnitLines
        (UnitType.Archer, "Einheiten/bogenschuetze", 1f),
        (UnitType.Scout, "Einheiten/spaeher", 1.35f),
        (UnitType.Monk, "Einheiten/moench", 1f),   // F16: Stand, Gang und Segen (_schlag1 bis _schlag8)
        (UnitType.SpearMan, "Einheiten/speerkaempfer", 1f),   // F2: Stand, Gang und Stoß
        (UnitType.Skirmisher, "Einheiten/plaenkler", 1f),     // F2: Stand, Gang und Wurf
        (UnitType.Longbowman, "Einheiten/langbogenschuetze", 1f),     // F17: Langbogenschütze
        (UnitType.Cavalry, "Einheiten/ritter", 1.4f),         // F2: der Ritter zu Pferd, etwas größer als der Späher
    };

    private static readonly Dictionary<Tool, ToolStyle> ToolStyles = new()
    {
        [Tool.Hoe] = new("Werkzeuge/hacke", 0.75f, -2.3f, 0.75f, 0.9f),
        [Tool.Axe] = new("Werkzeuge/axt", 0.6f, -2.4f, 0.7f, 1.0f),
        [Tool.Pickaxe] = new("Werkzeuge/spitzhacke", 0.6f, -2.4f, 0.75f, 0.9f),
        [Tool.Hammer] = new("Werkzeuge/hammer", 0.42f, -1.9f, 0.35f, 1.6f),
        [Tool.Sickle] = new("Werkzeuge/sichel", 0.4f, -1.1f, 0.9f, 1.3f),
        [Tool.Rod] = new("Werkzeuge/angel", 0.95f, -0.75f, -0.55f, 0.4f),
    };

    // Rohstoffsymbole der oberen Leiste (tools/bilder, Gruppe rohstoff_icons), in der Reihenfolge
    // der Anzeige; fehlt ein Bild, steht dort das farbige Quadrat wie bisher
    private static readonly (Resource Res, string Asset, Color Fallback)[] ResourceIcons =
    {
        (Resource.Food, "Icons/rohstoff_nahrung", new Color(190, 70, 55)),
        (Resource.Wood, "Icons/rohstoff_holz", new Color(130, 95, 55)),
        (Resource.Gold, "Icons/rohstoff_gold", new Color(215, 180, 60)),
        (Resource.Stone, "Icons/rohstoff_stein", new Color(160, 160, 165)),
    };

    // Bauen (C5): Dorfbewohner wählen, Taste drücken, Bauplatz anklicken.
    // Kosten, Bauzeit und Größe kommen aus AoE.Core (BuildingRules); der Name
    // ist zugleich der Gebäudetyp der Karte (TileMap.AddBuilding).
    // Row: 0 = erste Tastenreihe, 1 = zweite Reihe darunter.
    private static readonly (Keys Key, BuildingType Type, string Name, int Row)[] BuildMenu =
    {
        (Keys.H, BuildingType.House, "Haus", 0),
        (Keys.M, BuildingType.Mill, "Mühle", 0),
        (Keys.F, BuildingType.LumberCamp, "Holzfällerlager", 0),
        (Keys.B, BuildingType.MiningCamp, "Bergbaulager", 0),
        (Keys.G, BuildingType.Farm, "Farm", 0),
        (Keys.T, BuildingType.Tower, "Wachturm", 0),   // ab der Feudalzeit
        (Keys.D, BuildingType.Dock, "Hafen", 0),       // am Strand, halb im Wasser (Wiking-Karte)
        (Keys.K, BuildingType.Barracks, "Kaserne", 1),
        (Keys.P, BuildingType.PalisadeWall, "Palisadenmauer", 1),
        (Keys.S, BuildingType.ArcheryRange, "Schießstand", 1),
        (Keys.L, BuildingType.Stable, "Stall", 1),
        (Keys.E, BuildingType.Blacksmith, "Schmiede", 1),
        (Keys.R, BuildingType.Market, "Markt", 1),
        (Keys.W, BuildingType.StoneWall, "Steinmauer", 1),
        (Keys.Z, BuildingType.TownCenter, "Stadtzentrum", 1),
        (Keys.X, BuildingType.SiegeWorkshop, "Belagerungswerkstatt", 1),
        (Keys.U, BuildingType.University, "Universität", 1),
        (Keys.O, BuildingType.Monastery, "Kloster", 1),
        (Keys.C, BuildingType.Castle, "Burg", 1),
        (Keys.N, BuildingType.Wonder, "Wunder", 1),
    };
}
