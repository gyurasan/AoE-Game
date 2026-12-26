using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Die Ausbildungstaste je Einheit, solange ihr Gebäude ausgewählt ist (Products)
    private static readonly Dictionary<UnitType, Keys> ProductKeys = new()
    {
        [UnitType.Villager] = Keys.Q,
        [UnitType.Militia] = Keys.Q,
        [UnitType.Archer] = Keys.Q,
        [UnitType.Scout] = Keys.Q,
        [UnitType.SpearMan] = Keys.W,
        [UnitType.Skirmisher] = Keys.W,
        [UnitType.Cavalry] = Keys.W,
        [UnitType.Ram] = Keys.Q,
        [UnitType.Catapult] = Keys.W,
        [UnitType.Longbowman] = Keys.Q,
        [UnitType.Trebuchet] = Keys.W,
        [UnitType.TransportShip] = Keys.Q,
        [UnitType.WarShip] = Keys.W,
        [UnitType.FishingBoat] = Keys.E,
        [UnitType.Monk] = Keys.Q,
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
    // Kosten, Bauzeit und Größe kommen aus AoE.Core (BuildingRules), der
    // Name aus BuildingNames.
    // Row: 0 = erste Tastenreihe, 1 = zweite Reihe darunter.
    private static readonly (Keys Key, BuildingType Type, int Row)[] BuildMenu =
    {
        (Keys.H, BuildingType.House, 0),
        (Keys.M, BuildingType.Mill, 0),
        (Keys.F, BuildingType.LumberCamp, 0),
        (Keys.B, BuildingType.MiningCamp, 0),
        (Keys.G, BuildingType.Farm, 0),
        (Keys.T, BuildingType.Tower, 0),   // ab der Feudalzeit
        (Keys.D, BuildingType.Dock, 0),       // am Strand, halb im Wasser (Wiking-Karte)
        (Keys.K, BuildingType.Barracks, 1),
        (Keys.P, BuildingType.PalisadeWall, 1),
        (Keys.S, BuildingType.ArcheryRange, 1),
        (Keys.L, BuildingType.Stable, 1),
        (Keys.E, BuildingType.Blacksmith, 1),
        (Keys.R, BuildingType.Market, 1),
        (Keys.W, BuildingType.StoneWall, 1),
        (Keys.Z, BuildingType.TownCenter, 1),
        (Keys.X, BuildingType.SiegeWorkshop, 1),
        (Keys.U, BuildingType.University, 1),
        (Keys.O, BuildingType.Monastery, 1),
        (Keys.C, BuildingType.Castle, 1),
        (Keys.N, BuildingType.Wonder, 1),
    };
}
