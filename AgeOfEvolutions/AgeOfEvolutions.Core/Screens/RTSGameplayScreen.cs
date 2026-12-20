using AgeOfEvolutions.Core.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Audio;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Inputs;
using AgeOfEvolutions.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using CorePosition = AoE.Core.Entities.Position;
using CoreVillager = AoE.Core.Entities.Villager;
using GatherJob = AoE.Core.Economy.GatherJob;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using BuildingType = AoE.Core.Entities.BuildingType;
using Population = AoE.Core.Economy.Population;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using Construction = AoE.Core.Economy.Construction;
using Age = AoE.Core.Economy.Age;
using AgeRules = AoE.Core.Economy.AgeRules;
using Tech = AoE.Core.Economy.Tech;
using TechRules = AoE.Core.Economy.TechRules;
using TechEffects = AoE.Core.Economy.TechEffects;
using MarketPrices = AoE.Core.Economy.MarketPrices;
using ResourcePool = AoE.Core.Economy.ResourcePool;
using SeasonClock = AoE.Core.World.SeasonClock;
using SeasonRules = AoE.Core.World.SeasonRules;
using SeasonLook = AoE.Core.World.SeasonLook;

namespace AgeOfEvolutions.Core.Screens;

/// <summary>
/// Main RTS gameplay screen with tilemap, units, and resource management
/// </summary>
public partial class RTSGameplayScreen : GameScreen
{
    private GraphicsDevice graphicsDevice;
    private SpriteBatch spriteBatch;
    private Texture2D tileTexture;

    // Camera
    private Vector2 cameraPosition = Vector2.Zero;
    private float cameraZoom = 1.0f;

    private const float MIN_ZOOM = 0.5f;
    // Maximalzoom: 1× zeigt ca. 17 Kacheln über die Fensterhöhe, 2× acht, 4×
    // noch vier — damit kommt man nah an einzelne Figuren und Gebäude heran.
    private const float MAX_ZOOM = 4.0f;

    // Bezugshöhe der Zoomgrenzen. Bis 1080 px Fensterhöhe gelten MIN_ZOOM und
    // MAX_ZOOM wie angegeben, darüber wachsen beide und der Startzoom mit. So
    // zeigt der nächste Zoom immer rund 17 Kacheln über die Fensterhöhe - auch
    // in der DX-Fassung, die mit DPI-Überschreibung in physischen Pixeln
    // zeichnet (2707 px hoch). Mit festen Grenzen kam man dort nur halb so nah.
    private const float ZOOM_REFERENCE_HEIGHT = 1080f;

    /// <summary>Fensterhöhe minus obere und untere Leiste — so groß ist der Kartenbereich,
    /// den die Karte abdeckt. Das Kartenformat wird daraus abgeleitet (siehe Aspekt in LoadContent).</summary>
    private int FreeHeight => Math.Max(1, screenBounds.Height - HUD_TOP_HEIGHT - HUD_BOTTOM_HEIGHT);

    /// <summary>Faktor für Zoomgrenzen und Startzoom: 1 bis 1080 px Fensterhöhe, darüber proportional
    /// (bleibt in Fensterhöhe referenziert; die Zoom-Abnahme prüft dieses Verhalten).</summary>
    private float ZoomScale => Math.Max(1f, screenBounds.Height / ZOOM_REFERENCE_HEIGHT);
    // Testmodus (--test): die ganze Karte auf einen Blick — der minimale Zoom
    // darf dann so weit heraus, dass Karte und Leisten ins Fenster passen.
    private float _testFit = 0f;   // 0 = aus; >0 = passender Gesamtzoom
    private float MinZoom => _testFit > 0f
        ? Math.Min(MIN_ZOOM * ZoomScale, _testFit)
        : MIN_ZOOM * ZoomScale;
    private float MaxZoom => MAX_ZOOM * ZoomScale;

    // ZoomScale, auf die cameraZoom zuletzt abgestimmt wurde (SyncZoomToWindow)
    private float _appliedZoomScale = 1f;

    // Ein Schritt je Rastung des Mausrads. Multiplikativ, damit sich das
    // Zoomen über den ganzen Bereich gleich schnell anfühlt — additiv wäre
    // es nah an MIN_ZOOM viel grober als nah an MAX_ZOOM.
    private const float ZOOM_STEP = 1.12f;

    // Kamera-Schwenken: Geschwindigkeit in Bildschirmpixeln pro Sekunde und
    // der Randstreifen am Fensterrand, der das Kantenscrollen auslöst.
    private const float CAMERA_PAN_SPEED = 800f;   // Bildschirmpixel pro Sekunde
    private const int EDGE_SCROLL_MARGIN = 8;       // Pixel am Fensterrand

    // ScrollWheelValue zählt seit Programmstart hoch. Ohne diesen Startwert
    // ergäbe der erste Frame eine riesige Differenz und würde sofort auf
    // Maximalzoom springen.
    private int previousScrollWheel;
    private bool scrollInitialised;
    private Rectangle screenBounds;

    // Game state
    internal TileMap tileMap;
    internal Data.Player player1;
    internal Data.Player player2;
    internal List<Unit> units;

    // Selection
    private List<Unit> selectedUnits = new List<Unit>();
    // Das ausgewählte Gebäude, oder null. Gebäude und Einheiten sind nie zugleich
    // ausgewählt (SelectBuilding, SelectSingleUnit, SelectUnitsInRectangle)
    internal Data.Building selectedBuilding;
    private Vector2? selectionStart = null;
    private Rectangle selectionRectangle = Rectangle.Empty;

    // Linke Maustaste: gedrückt halten und ziehen verschiebt die Karte; erst
    // ab DRAG_THRESHOLD Pixeln gilt es als Ziehen, darunter als Klick.
    private Vector2? dragStart;
    private Vector2 dragCameraStart;
    private bool isDragging;
    private bool hudPressed;   // links über der Leiste gedrückt: Taste oder Minimap beim Loslassen
    private bool hudRightPressed;   // rechts über der Leiste gedrückt: Abbrechen beim Loslassen
    private const float DRAG_THRESHOLD = 6f;

    // Rendering (prozedural generierte AoE1-artige Texturen)
    private Texture2D px;                     // 1x1-Pixel für FillRect/DrawLine
    private Dictionary<TileType, Texture2D> tileTex = new();
    private Dictionary<UnitType, Texture2D> unitTex = new();
    // Wasser: mehrere Varianten zu je WATER_FRAMES Animationsbildern [Variante, Frame]
    private const int WATER_VARIANTS = 3;
    private const int WATER_FRAMES = 4;
    private Texture2D[,] waterTex = new Texture2D[0, 0];
    private const int CROWN_VARIANTS = 3;
    private const int CROWN_SIZE = 24;   // Durchmesser einer Krone in Welteinheiten
    private Texture2D[] crownTex = Array.Empty<Texture2D>();

    // Lage der drei Kronen je Waldkachel in Welteinheiten (Kachel = 32)
    private static readonly (int X, int Y)[] CrownSpots = { (9, 9), (23, 12), (14, 24) };
    // Stammfüße der Bäume je Waldkachel in Welteinheiten, wenn die Baumbilder geladen sind:
    // weniger und größere Bäume als Kronen, damit zwischen den offenen Kronen Boden und
    // Figuren zu sehen bleiben
    private static readonly (int X, int Y)[] TreeSpots = { (10, 13), (24, 28) };
    private int waterAnimationFrameCounter;
    private float waterAnimTimer;
    private List<Unit> drawList = new();

    // Sammeln: die Karte aus Sicht der Sammelaufträge (GatherJob, AoE.Core)
    internal TileMapGatherWorld gatherWorld;

    // Maus im vorigen Frame. Ein Rechtsklick ist ein Befehl pro Klick, nicht
    // einer pro Frame, in dem die Taste unten ist.
    private MouseState previousMouse;
    private KeyboardState previousKeyboard;
    private int idleCycleIndex;

    // Nebel des Krieges: die Sicht wird nicht jeden Frame neu gerechnet –
    // Einheiten bewegen sich langsam, viermal pro Sekunde genügt
    private float fogTimer;
    private const float FOG_INTERVAL = 0.25f;

    // ------------------------------------------------------------------
    // KI-Steuerung. Es dürfen pro Spieler (owner 0 oder 1) KI-Instanzen
    // ticken — typischerweise eine pro Seite, wenn beide Seiten KI gespielt
    // werden; alternativ nur eine (z. B. nur owner 1 als Gegner).
    //
    // Jede Instanz tickt im Update-Loop; alle Befehle laufen damit im
    // Spiel-Faden. Externe Anweisungen (REST-API, Skript) steuern über
    // EnqueueOrder dieselbe Schlange, die auch die eingebaute KI benutzt.
    // ------------------------------------------------------------------
    private readonly Dictionary<int, AgeOfEvolutions.Core.AI.AiAgent> _agents = new();
    private readonly Queue<System.Action> _orderQueue = new();

    // Spielende (Niederlage): sichert zu, dass der End-Screen nur ein
    // einziges Mal aufgebaut wird, auch wenn CheckDefeat() mehrere Frames
    // hintereinander denselben Zustand sieht.
    private bool _gameOverShown;

    /// <summary>
    /// Eine Handlung in den Spiel-Faden einreihen. Thread-sicher — wird im
    /// nächsten <see cref="Update"/>-Frame ausgeführt, wo sie dieselbe
    /// owner-generic Schnittstelle nimmt wie der Mensch. So steuern die
    /// eingebauten KI-Instanzen und externe REST-KIs über denselben Mechanismus.
    /// </summary>
    public void EnqueueOrder(System.Action order)
    {
        if (order == null) return;
        lock (_orderQueue) _orderQueue.Enqueue(order);
    }

    /// <summary>
    /// Die eingebaute KI für <paramref name="owner"/> einschalten (oder
    /// aus — <c>ai = null</c>). Läuft die Methode für denselben Owner ein
    /// zweites Mal, ersetzt die zweite Instanz die erste.
    /// </summary>
    public void ActivateAi(AoE.Core.Ai.IAi ai, int owner = 1, float tickInterval = 0.5f)
    {
        if (ai == null)
        {
            _agents.Remove(owner);
            return;
        }
        _agents[owner] = new AgeOfEvolutions.Core.AI.AiAgent(this, ai, owner, tickInterval);
        // Beim Laden stehen die Agenten erst jetzt und RestoreWorld konnte ihr
        // gespeichertes Lagebild noch nicht setzen. Nur EconomyAi merkt sich das
        // zuletzt gesehene Heer für die Konter-Ausbildung.
        if (_loadedSave is not null
            && ai is AoE.Core.Ai.EconomyAi economy
            && owner < _loadedSave.Players.Count)
            economy.Seen = _loadedSave.Players[owner].AiSeen;
    }

    /// <summary>Alle aktiven KI-Instanzen, je eine pro Owner (0 oder 1).</summary>
    public IReadOnlyDictionary<int, AgeOfEvolutions.Core.AI.AiAgent> Agents => _agents;

    /// <summary>Für Tests/Reflexion: der Owner-1-Agent (der „Gegner"), oder null.</summary>
    public AgeOfEvolutions.Core.AI.AiAgent ActiveAgent
        => _agents.TryGetValue(1, out var a) ? a
         : _agents.TryGetValue(0, out var b) ? b
         : null;

    /// <summary>
    /// Alle wartenden Orders in Ausführung ausführen. Läuft nur im
    /// Update-Frame — von anderen Fäden nur über <see cref="EnqueueOrder"/>
    /// einreichen, nicht direkt hier rufen.
    /// </summary>
    private void DrainOrders()
    {
        List<System.Action> snapshot;
        lock (_orderQueue)
        {
            if (_orderQueue.Count == 0) return;
            snapshot = new List<System.Action>(_orderQueue);
            while (_orderQueue.TryDequeue(out _)) { }
        }

        foreach (var order in snapshot)
        {
            try
            {
                order();
            }
            catch (System.Exception ex)
            {
                // Ein Fehler in einer einzelnen Order darf den Spiel-Faden
                // nicht abreißen; die nächste Order läuft weiter.
                System.Diagnostics.Debug.WriteLine($"[AI-Order] {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    // Höhe der oberen und unteren Leiste aus DrawUI — Klicks dort gelten
    // nicht der Karte. Die untere Leiste trägt Befehlstasten, Einheiteninfo
    // und die Minimap rechts unten
    // 56 statt 34: die +80 % vergrößerten Rohstoffsymbole (47 px) brauchen Platz,
    // sonst ragen sie aus der Leiste und werden oben abgeschnitten
    private const int HUD_TOP_HEIGHT = 56;
    private const int HUD_BOTTOM_HEIGHT = 200;

    // Ausbildung im Stadtzentrum, Werte laut Spezifikation (Kapitel
    // „Der Dorfbewohner-Loop"): 25 Nahrung, rund 25 Sekunden
    private static readonly Dictionary<Resource, int> VillagerCost = new() { [Resource.Food] = 25 };
    private const float VILLAGER_TRAIN_SECONDS = 25f;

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

    // Forschungen (P2): je Forschung ihre Taste im ausgewählten Gebäude. Gebäude, Kosten,
    // Dauer, Zeitalter, Name und Wirkung kommen aus AoE.Core (TechRules). Im Stadtzentrum
    // forscht W, denn Q bildet dort Dorfbewohner aus
    private static readonly (Tech Tech, Keys Key)[] Researches =
    {
        (Tech.Loom, Keys.W),
        (Tech.HorseCollar, Keys.Q),
        (Tech.DoubleBitAxe, Keys.Q),
        (Tech.GoldMining, Keys.Q),
        (Tech.Forging, Keys.Q),
        (Tech.Fletching, Keys.W),
        (Tech.ScaleMailArmor, Keys.E),
        (Tech.Masonry, Keys.Q),
        // F17: Q zeigt nach der Maurerkunst die Baukunst; Burg: E = Wehrpflicht
        (Tech.Architecture, Keys.Q),
        (Tech.TreadmillCrane, Keys.W),
        (Tech.Chemistry, Keys.E),
        (Tech.SiegeEngineers, Keys.R),
        (Tech.Conscription, Keys.E),
        // Miliz-Linie (F14) in der Kaserne: alle auf E, denn es gibt immer nur die nächste Stufe
        // (TechProgress.CanStart verlangt den Vorgänger); Q und W bilden dort aus
        (Tech.ManAtArms, Keys.E),
        (Tech.Swordsman, Keys.E),
        (Tech.LongSwordsman, Keys.E),
        // Speer-Linie (F14), ebenfalls in der Kaserne, auf einer eigenen Taste
        (Tech.Pikeman, Keys.R),
        (Tech.Halberdier, Keys.R),
        // Schützen-Linien (F14) im Schießstand: zwei eigene Linien, beide ab der Ritterzeit - darum
        // zwei Tasten; Q und W bilden dort aus
        (Tech.Crossbowman, Keys.E),
        (Tech.HeavyCrossbowman, Keys.E),
        (Tech.EliteSkirmisher, Keys.R),
        // Reiter-Linien (F14) im Stall: Späher auf E, Ritter auf R; Q und W bilden dort aus
        (Tech.LightCavalry, Keys.E),
        (Tech.Cavalier, Keys.R),
        (Tech.Paladin, Keys.R),
        // Kloster (F16): Q bildet dort Mönche aus
        (Tech.Faith, Keys.W),
        (Tech.HerbalMedicine, Keys.E),
        (Tech.Sanctity, Keys.R),
    };

    // Symbole der Befehlstasten nach ihrem Namen: dieselbe Taste Q heißt je Gebäude
    // etwas anderes (Dorfbewohner, Miliz, Bogenschütze, Späher, die Forschungen)
    private static readonly (string Name, string Asset)[] NameIcons =
    {
        // Miliz-Linie (F14): die Miliz trägt Fell und Mütze, der Krieger Helm und Brustpanzer - die
        // Dateinamen sind älter und stehen deshalb über Kreuz (wie SoldierSprites, UnitLines)
        ("Dorfbewohner", "Icons/dorfbewohner"), ("Miliz", "Icons/krieger"), ("Krieger", "Icons/miliz"),
        ("Schwertkämpfer", "Icons/schwertkaempfer"), ("Langschwertkämpfer", "Icons/langschwertkaempfer"),
        ("Armbrustschütze", "Icons/armbrustschuetze"), ("Elite-Plänkler", "Icons/elite_plaenkler"),
        ("Schwerer Armbrustschütze", "Icons/schwerer_armbrustschuetze"),
        ("Pikenier", "Icons/pikenier"), ("Hellebardier", "Icons/hellebardier"),
        ("Leichte Kavallerie", "Icons/leichte_kavallerie"), ("Kavalier", "Icons/kavalier"), ("Paladin", "Icons/paladin"),
        ("Bogenschütze", "Icons/bogenschuetze"), ("Späher", "Icons/spaeher"),
        ("Rammbock", "Icons/rammbock"), ("Katapult", "Icons/mangonel"), ("Tribok", "Icons/trebuchet"),
        ("Transportschiff", "Icons/transportschiff"), ("Kriegsschiff", "Icons/kriegsschiff"),
        ("Fischerboot", "Icons/fischerboot"), ("Mönch", "Icons/moench"),
        ("Speerkämpfer", "Icons/speerkaempfer"), ("Plänkler", "Icons/plaenkler"), ("Ritter", "Icons/ritter"),
        ("Webstuhl", "Icons/webstuhl"), ("Pferdekummet", "Icons/pferdekummet"),
        ("Doppelaxt", "Icons/doppelaxt"), ("Goldbergbau", "Icons/goldbergbau"),
        ("Schmiedekunst", "Icons/schmiedekunst"), ("Befiederte Pfeile", "Icons/befiederte_pfeile"),
        ("Schuppenpanzer", "Icons/schuppenpanzer"), ("Maurerkunst", "Icons/maurerkunst"),
        ("Glaube", "Icons/glaube"), ("Heilkunde", "Icons/heilkunde"), ("Heiligkeit", "Icons/heiligkeit"),   // F16
        ("Langbogenschütze", "Icons/langbogenschuetze"), ("Baukunst", "Icons/baukunst"), ("Tretkran", "Icons/tretkran"),   // F17
        ("Chemie", "Icons/chemie"), ("Belagerungsingenieure", "Icons/belagerungsingenieure"), ("Wehrpflicht", "Icons/wehrpflicht"),   // F17
        // Formationstasten (LayoutButtons): oben steht, wer vorn steht
        ("Angriff", "Icons/formation_angriff"), ("Verteidigung", "Icons/formation_verteidigung"),
    };
    private readonly Dictionary<string, Texture2D> _nameIcons = new();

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
    // Schlüssel ist FigureOf(unit): Stage ist die Stufe der Aufstiegslinie (F14, UnitLines), sonst 0
    private readonly Dictionary<(UnitType Unit, int Stage, int Owner), Texture2D> _unitSprites = new();
    private readonly Dictionary<(UnitType Unit, int Stage, int Owner), Texture2D[]> _unitWalk = new();
    // Schlagphasen der Soldaten (C4n, tools/bilder/schlag.py: _schlag1 bis _schlag8), auf einer
    // größeren Leinwand im Maßstab des Standbilds - das ausgeholte Schwert ragt weit hinaus
    private readonly Dictionary<(UnitType Unit, int Stage, int Owner), Texture2D[]> _unitAttack = new();
    private const int ATTACK_FRAMES = 8;
    // Welches Schlagbild im Lauf eines Schlags zu sehen ist, ab welchem Anteil an
    // BuildingCombat.RELOAD_SECONDS seit dem letzten Treffer (AttackTimer): erst durchziehen (6)
    // und zurücknehmen (7), dann bereit (0), ausholen (1), oben (2), über (3) und vor dem Kopf (4),
    // zuletzt der Hieb (5) - er trifft genau, wenn die Stärke sinkt und AttackTimer neu beginnt
    private static readonly (float From, int Frame)[] AttackTimeline =
    {
        (0f, 6), (0.06f, 7), (0.16f, 0), (0.62f, 1), (0.74f, 2), (0.84f, 3), (0.90f, 4), (0.95f, 5),
    };

    // Kurzer Hinweis oben in der Mitte, etwa „Nicht genug Nahrung"
    private string hudMessage;
    private float hudMessageTimer;
    private const float HUD_MESSAGE_SECONDS = 2.5f;

    // Angriffswarnung: eigene Einheiten oder Gebäude im Umkreis des eigenen
    // Stadtzentrums werden getroffen — der obere Balken blinkt kurz rot und
    // ein Warnsignal erklingt. Cooldown, damit im Dauerfeuer nicht jeder
    // einzelne Schlag neu alarmiert.
    private float _underAttackTimer;
    private double _underAttackLastSound = -1e9;
    private static readonly float UNDER_ATTACK_FLASH_SECONDS = 2.5f;
    private static readonly double UNDER_ATTACK_SOUND_COOLDOWN = 3.0;
    private SoundEffect _alarmSound;
    private bool _underAttackSoundReady;
    private double _gameSeconds;

    // Geräusche der Spielwelt (tools/klang): Werkzeugschläge, Hiebe, Schüsse, Tod und
    // Einsturz. Man hört, was im Bild und knapp daneben geschieht, und nur, was Spieler 0
    // gerade sieht - im Nebel bleibt es still.
    private SoundBoard _sounds;
    // Jedes Geräusch, das EmitSound auslöst, mit Ort - nur tools/spielablauf setzt die
    // Liste, im Spiel bleibt sie null
    internal List<(string Name, Vector2 Position)> SoundLog = null;
    // Außerhalb des Bildausschnitts klingt ein Geräusch über so viele Kacheln aus
    private const float SOUND_FADE_TILES = 8f;
    // Wie weit ein Geräusch am Bildrand zur Seite rückt (1 = ganz auf einen Lautsprecher)
    private const float SOUND_PAN_WIDTH = 0.7f;
    // Die Welt klingt nach dem Zoom (Nutzer 2026-12-06): ganz hineingezoomt so laut wie
    // bisher, ganz herausgezoomt nur noch dieser Anteil (erst 10 %, dann „5% statt 10% wären
    // besser“) - dazwischen je Mausrad-Rastung gleich viel lauter (ZoomLoudness)
    private const float SOUND_ZOOM_FAR = 0.05f;

    // „Unter Angriff" — das Spiel merkt sich pro Spieler, wann die eigene
    // Siedlung das letzte Mal einen Treffer kassiert hat (Einheiten oder
    /// Gebäude). Die KI liest das über <see cref="LastDamageReceivedAt"/>
    // und wehrt sich automatisch, wenn es frisch ist.
    private double _lastDamageP0;
    private double _lastDamageP1;

    // Angriffsorte für die Minikarte (AM1): jeder Treffer gegen Spieler 0 meldet seinen Ort
    // (RegisterDamageTaken), die Minikarte zeichnet je Ort einen kleinen roten Kreis.
    private readonly AoE.Core.Combat.AttackAlerts _attackAlerts = new();

    // Rot für die Bevölkerung am Limit und den Hinweis dazu
    private static readonly Color LimitColor = new Color(235, 80, 60);

    private static readonly Color[] IsoCol = // Index: (int)TileType
    {
        new Color(104, 148, 68),    // Grasland
        new Color(92, 140, 186),    // Wasser
        new Color(52, 98, 44),      // Wald
        new Color(146, 132, 110),   // Stein
        new Color(212, 190, 82),    // Gold
        new Color(196, 176, 124),   // Sand
        new Color(224, 228, 234),   // Schnee
        new Color(150, 150, 156),   // Fels
        new Color(122, 104, 86),    // Mauer
        new Color(122, 104, 86),    // Basis
    };
    private static readonly Color IsoSheep = new Color(216, 148, 178);  // Herde auf der Minimap
    private static readonly Color IsoFarm  = new Color(96, 132, 58);    // Saatfeld
    private static readonly Color IsoBuilding = new Color(200, 186, 160); // Gebäudekachel

    // Befehlstasten in der unteren Leiste: Lage wird erst gezeichnet einmal
    // berechnet (LayoutButtons) und bleibt so im Update-Loop stabil — nur der
    // Hintergrund wird neu gezogen, der Zustand nicht.
    private struct CommandButton
    {
        public Rectangle Rect;
        public string Label;     // kurze Kennung (Q, H, M, F, B, G, .)
        public string? Hotkey;   // sichtbares Tastenkürzel; null für reine Namens- und Formationstasten
        public string Name;      // vollständiger Name, unten auf der Taste
        public string Hint;      // Kosten/Status-Zeile im Tooltip/Bereich
        public BuildingType? Type; // gesetzt, gold, solange dieses Gebäude platziert wird
            public Action Action;
        public Action<int> RightAction; // Rechtsklick mit Anzahl (1, mit Shift CANCEL_BATCH), oder null
        public Texture2D Icon;     // Symbol aus Content/Icons, oder null
        public Action<int> BatchAction; // Linksklick mit Anzahl (1, mit Shift TRADE_BATCH) statt Action, oder null
        public Func<string> LiveHint;   // Hinweis, der sich laufend ändert (Kurse am Markt) statt Hint, oder null
        public int TradeArrow;          // Markttasten (F8): 1 kaufen (Pfeil hoch), -1 verkaufen (Pfeil runter), sonst 0
        public bool IconOnDark;         // Symbol ohne eigenen Hintergrund (Rohstoffsymbol): dunkles Feld dahinter
        public AoE.Core.Ai.FormationLayout? Formation; // Formationstaste (Angriff/Verteidigung): gold, solange sie gewählt ist
    }

    /// <summary>
    /// Ein Feld der Warteschlange in der Leiste (QueueSlots): ein Lauf gleicher Einheiten
    /// an den Stellen First bis Last der Warteschlange des ausgewählten Gebäudes.
    /// </summary>
    private readonly record struct QueueSlot(Rectangle Rect, UnitType Unit, int First, int Last)
    {
        public int Count => Last - First + 1;
    }

    // Warteschlangen-Felder in der Leiste: Kantenlänge und Abstand in Bildschirmpunkten
    private const int QUEUE_SLOT_SIZE = 48;
    private const int QUEUE_SLOT_GAP = 4;
    // So viele Ausbildungen bricht Shift+Klick auf einmal ab (wie AoE II)
    private const int CANCEL_BATCH = 5;

    // Markt (F8): so viele Lose handelt Shift+Klick oder Shift+Taste auf einmal - 500 Stück wie AoE II
    private const int TRADE_BATCH = 5;
    // Markttasten je Gut, in der Reihenfolge von MarketPrices.Goods: die obere Reihe kauft
    // (Q, W, E), die Reihe darunter verkauft (Y, X, C). A bleibt dem Zeitalter
    private static readonly (Resource Good, Keys Buy, Keys Sell)[] MarketKeys =
    {
        (Resource.Food, Keys.Q, Keys.Y),
        (Resource.Wood, Keys.W, Keys.X),
        (Resource.Stone, Keys.E, Keys.C),
    };

    // Symbol je Befehlstaste - erzeugt mit Qwen-Image (tools/bilder/bilder.json,
    // Gruppe icons), verkleinert auf 128 px in Content/Icons
    private static readonly (string Label, string Asset)[] ButtonIcons =
    {
        ("Q", "Icons/dorfbewohner"), ("A", "Icons/zeitalter"), ("H", "Icons/haus"),
        ("M", "Icons/muehle"), ("F", "Icons/holzfaellerlager"), ("B", "Icons/bergbaulager"),
        ("G", "Icons/farm"), ("T", "Icons/wachturm"), (".", "Icons/untaetig"),
        ("K", "Icons/kaserne"), ("P", "Icons/palisade"), ("S", "Icons/schiessstand"),
        ("L", "Icons/stall"), ("E", "Icons/schmiede"), ("R", "Icons/markt"),
        ("W", "Icons/steinmauer"), ("Z", "Icons/stadtzentrum"), ("X", "Icons/belagerungswerkstatt"),
        ("U", "Icons/universitaet"), ("O", "Icons/kloster"), ("C", "Icons/burg"),
        ("N", "Icons/wunder"), ("D", "Icons/hafen"),
    };
    private readonly Dictionary<string, Texture2D> _buttonIcons = new();

    // Gebäude als Sprites - erzeugt mit Qwen-Image (tools/bilder/bilder.json,
    // Gruppe gebaeude), freigestellt und je Spieler eingefärbt: _blau für
    // Spieler 0, _rot für Spieler 1. Schlüssel ist der Gebäudename der Karte.
    // Jedes Zeitalter hat einen eigenen Satz unter Gebaeude/<ordner>/ (Gruppen
    // gebaeude_dunkel bis gebaeude_imperial); gezeichnet wird der des Zeitalters,
    // in dem der Besitzer gerade ist. Fehlt dort ein Bild, gilt das des
    // Zeitalters davor, zuletzt das zeitlose direkt unter Gebaeude/.
    private static readonly (string Type, string Asset)[] BuildingSprites =
    {
        ("Stadtzentrum", "Gebaeude/stadtzentrum"), ("Haus", "Gebaeude/haus"),
        ("Mühle", "Gebaeude/muehle"), ("Holzfällerlager", "Gebaeude/holzfaellerlager"),
        ("Bergbaulager", "Gebaeude/bergbaulager"), ("Wachturm", "Gebaeude/wachturm"),
        ("Kaserne", "Gebaeude/kaserne"), ("Palisadenmauer", "Gebaeude/palisade"),
        ("Schießstand", "Gebaeude/schiessstand"), ("Stall", "Gebaeude/stall"),
        ("Schmiede", "Gebaeude/schmiede"), ("Markt", "Gebaeude/markt"),
        ("Steinmauer", "Gebaeude/steinmauer"), ("Belagerungswerkstatt", "Gebaeude/belagerungswerkstatt"),
        ("Hafen", "Gebaeude/hafen"),
        ("Universität", "Gebaeude/universitaet"), ("Kloster", "Gebaeude/kloster"),
        ("Burg", "Gebaeude/burg"), ("Wunder", "Gebaeude/wunder"),
    };
    private static readonly string[] AgeFolders = { "dunkel", "feudal", "ritter", "imperial" };   // Index = Age

    // Leisten im Stoff des Zeitalters (tools/bilder, Gruppe leiste), Index = Age: rohe Holzbohlen
    // in der Dunklen Zeit, beschlagene Eichenbohlen in der Feudalzeit, Burgmauer in der
    // Ritterzeit, dunkler Marmor mit Goldfugen in der Imperialzeit. Die Bilder sind kachelbar
    private static readonly string[] PanelAssets = { "Leiste/dunkel", "Leiste/feudal", "Leiste/ritter", "Leiste/imperial" };
    // Helle Oberkante der Leisten je Zeitalter: Holz, Eiche, Stein, Gold
    private static readonly Color[] PanelEdge =
        { new(150, 112, 70), new(178, 134, 82), new(176, 176, 168), new(222, 186, 96) };
    private const int PANEL_TILE = 256;   // so viele Bildschirmpunkte misst eine Kachel des Leistenbilds
    private readonly Texture2D[] _panelTex = new Texture2D[4];
    private readonly Dictionary<(string Type, Age Age, int Owner), Texture2D> _buildingSprites = new();

    // Windrad der Mühle: muehle_ohne_* ist die Mühle ohne gemalte Flügel, je
    // Zeitalter eine, Gebaeude/muehle_fluegel das Flügelkreuz von vorn für alle.
    // MillHubs hält je Mühlenbild die Nabe als Anteil am Bild (am Bild gemessen)
    // und den Durchmesser des Kreuzes als Anteil an seiner Breite; die Drehung in
    // Bogenmaß je Sekunde
    private static readonly Dictionary<string, (Vector2 Hub, float Size)> MillHubs = new()
    {
        ["Gebaeude/muehle_ohne"] = (new(0.566f, 0.396f), 1.0f),
        ["Gebaeude/dunkel/muehle_ohne"] = (new(0.227f, 0.45f), 1.0f),
        ["Gebaeude/feudal/muehle_ohne"] = (new(0.498f, 0.593f), 1.0f),
        ["Gebaeude/ritter/muehle_ohne"] = (new(0.494f, 0.554f), 1.0f),
        ["Gebaeude/imperial/muehle_ohne"] = (new(0.492f, 0.368f), 1.0f),
    };
    private const float MILL_SAIL_SPEED = 0.6f;
    private readonly Dictionary<(Age Age, int Owner), Texture2D> _millBare = new();
    private readonly Dictionary<Texture2D, (Vector2 Hub, float Size)> _millHubs = new();
    private Texture2D _millSails;

    // Fahnen auf den Gebäuden: das Fahnentuch je Gebäudebild (Mast links), am Bild
    // gemessen und um die Kontur erweitert - jedes Zeitalter malt es woanders.
    // DrawWavingFlag lässt es wehen: Ausschlag als Anteil an der Tuchhöhe, Welle in
    // Bogenmaß je Sekunde
    private static readonly Dictionary<string, Rectangle> FlagCloth = new()
    {
        ["Gebaeude/haus"] = new(64, 12, 48, 36),
        ["Gebaeude/muehle"] = new(168, 5, 37, 21),
        ["Gebaeude/muehle_ohne"] = new(168, 5, 37, 21),
        ["Gebaeude/wachturm"] = new(131, 12, 50, 40),
        ["Gebaeude/bergbaulager"] = new(236, 130, 20, 22),
        ["Gebaeude/holzfaellerlager"] = new(208, 190, 21, 18),
        ["Gebaeude/dunkel/haus"] = new(78, 13, 41, 38),
        ["Gebaeude/dunkel/muehle_ohne"] = new(166, 1, 44, 28),
        ["Gebaeude/dunkel/holzfaellerlager"] = new(11, 127, 27, 24),
        ["Gebaeude/dunkel/bergbaulager"] = new(207, 22, 49, 35),
        ["Gebaeude/feudal/haus"] = new(73, 26, 27, 20),
        ["Gebaeude/feudal/muehle_ohne"] = new(130, 4, 60, 29),
        ["Gebaeude/feudal/holzfaellerlager"] = new(237, 122, 19, 20),
        ["Gebaeude/feudal/bergbaulager"] = new(214, 16, 42, 36),
        ["Gebaeude/feudal/wachturm"] = new(130, 7, 45, 28),
        ["Gebaeude/ritter/haus"] = new(66, 26, 29, 23),
        ["Gebaeude/ritter/muehle_ohne"] = new(131, 4, 51, 27),
        ["Gebaeude/ritter/bergbaulager"] = new(236, 124, 20, 22),
        ["Gebaeude/ritter/wachturm"] = new(130, 8, 54, 28),
        ["Gebaeude/imperial/haus"] = new(76, 11, 35, 30),
        ["Gebaeude/imperial/muehle_ohne"] = new(131, 9, 49, 35),
        ["Gebaeude/imperial/holzfaellerlager"] = new(92, 9, 29, 19),
        ["Gebaeude/imperial/bergbaulager"] = new(223, 122, 33, 22),
        ["Gebaeude/imperial/wachturm"] = new(131, 7, 56, 37),
        ["Gebaeude/dunkel/kaserne"] = new(344, 103, 39, 25),
        ["Gebaeude/feudal/kaserne"] = new(336, 80, 47, 34),
        ["Gebaeude/feudal/schiessstand"] = new(335, 137, 49, 41),
        ["Gebaeude/feudal/stall"] = new(316, 46, 68, 37),
        ["Gebaeude/feudal/schmiede"] = new(321, 78, 63, 51),
        ["Gebaeude/feudal/markt"] = new(457, 104, 55, 50),
        ["Gebaeude/ritter/kaserne"] = new(327, 223, 56, 33),
        ["Gebaeude/ritter/schiessstand"] = new(338, 229, 45, 37),
        ["Gebaeude/ritter/stall"] = new(347, 139, 37, 30),
        ["Gebaeude/ritter/schmiede"] = new(334, 160, 50, 35),
        ["Gebaeude/ritter/markt"] = new(447, 66, 64, 52),
        ["Gebaeude/ritter/belagerungswerkstatt"] = new(405, 155, 72, 38),
        ["Gebaeude/ritter/kloster"] = new(327, 79, 39, 29),
        ["Gebaeude/ritter/burg"] = new(271, 12, 156, 84),
        ["Gebaeude/imperial/kaserne"] = new(342, 223, 42, 26),
        ["Gebaeude/imperial/schiessstand"] = new(336, 88, 48, 48),
        ["Gebaeude/imperial/stall"] = new(282, 38, 55, 35),
        ["Gebaeude/imperial/schmiede"] = new(317, 90, 66, 46),
        ["Gebaeude/imperial/markt"] = new(433, 85, 79, 44),
        ["Gebaeude/imperial/belagerungswerkstatt"] = new(441, 165, 68, 44),
        ["Gebaeude/imperial/universitaet"] = new(367, 158, 90, 45),
        ["Gebaeude/imperial/kloster"] = new(278, 78, 52, 42),
        ["Gebaeude/imperial/burg"] = new(270, 12, 143, 66),
        ["Gebaeude/imperial/wunder"] = new(428, 39, 163, 119),
        // Hafen: das zeitlose Bild ist zugleich das der Dunklen Zeit (2026-11-17)
        ["Gebaeude/hafen"] = new(330, 42, 54, 32),
        ["Gebaeude/dunkel/hafen"] = new(330, 42, 54, 32),
        ["Gebaeude/feudal/hafen"] = new(327, 48, 49, 33),
        ["Gebaeude/ritter/hafen"] = new(310, 97, 51, 36),
        ["Gebaeude/imperial/hafen"] = new(334, 25, 48, 30),
    };
    // Türmitte der Abgabestellen je Bild, als Anteil der Bildbreite, am Bild gemessen
    private static readonly Dictionary<string, float> DoorCenters = new()
    {
        ["Gebaeude/dunkel/stadtzentrum"] = 0.33f,
        ["Gebaeude/feudal/stadtzentrum"] = 0.32f,
        ["Gebaeude/ritter/stadtzentrum"] = 0.31f,
        ["Gebaeude/imperial/stadtzentrum"] = 0.39f,
        ["Gebaeude/dunkel/muehle_ohne"] = 0.33f,
        ["Gebaeude/feudal/muehle_ohne"] = 0.48f,
        ["Gebaeude/ritter/muehle_ohne"] = 0.50f,
        ["Gebaeude/imperial/muehle_ohne"] = 0.50f,
        ["Gebaeude/dunkel/holzfaellerlager"] = 0.30f,
        ["Gebaeude/feudal/holzfaellerlager"] = 0.37f,
        ["Gebaeude/ritter/holzfaellerlager"] = 0.33f,
        ["Gebaeude/imperial/holzfaellerlager"] = 0.35f,
        ["Gebaeude/dunkel/bergbaulager"] = 0.31f,
        ["Gebaeude/feudal/bergbaulager"] = 0.40f,
        ["Gebaeude/ritter/bergbaulager"] = 0.29f,
        ["Gebaeude/imperial/bergbaulager"] = 0.30f,
    };
    // Türweg (T16): die Straße läuft unter dem Gebäude bis zur Tür — die Bilder sind
    // unten frei geschnitten, dort ragt der Weg aus und endet an der Türschwelle.
    // Türmittelpunkt als Anteil der Bildbreite: nur für Bilder, die noch keinen
    // Eintrag in DoorCenters haben (die gelten weiterhin zuerst), am Bild gemessen.
    private static readonly Dictionary<string, float> DoorFractions = new()
    {
        ["Gebaeude/dunkel/haus"] = 0.30f, ["Gebaeude/feudal/haus"] = 0.33f,
        ["Gebaeude/ritter/haus"] = 0.35f, ["Gebaeude/imperial/haus"] = 0.33f,
        ["Gebaeude/dunkel/kaserne"] = 0.35f, ["Gebaeude/feudal/kaserne"] = 0.33f,
        ["Gebaeude/ritter/kaserne"] = 0.33f, ["Gebaeude/imperial/kaserne"] = 0.50f,
        ["Gebaeude/feudal/schiessstand"] = 0.35f, ["Gebaeude/ritter/schiessstand"] = 0.42f,
        ["Gebaeude/imperial/schiessstand"] = 0.33f,
        ["Gebaeude/feudal/stall"] = 0.33f, ["Gebaeude/ritter/stall"] = 0.30f,
        ["Gebaeude/imperial/stall"] = 0.35f,
        ["Gebaeude/feudal/schmiede"] = 0.30f, ["Gebaeude/ritter/schmiede"] = 0.35f,
        ["Gebaeude/imperial/schmiede"] = 0.33f,
        ["Gebaeude/feudal/markt"] = 0.45f, ["Gebaeude/ritter/markt"] = 0.38f,
        ["Gebaeude/imperial/markt"] = 0.45f,
        ["Gebaeude/ritter/kloster"] = 0.28f, ["Gebaeude/imperial/kloster"] = 0.42f,
        ["Gebaeude/ritter/burg"] = 0.38f, ["Gebaeude/imperial/burg"] = 0.48f,
        ["Gebaeude/ritter/belagerungswerkstatt"] = 0.35f,
        ["Gebaeude/imperial/belagerungswerkstatt"] = 0.42f,
        ["Gebaeude/ritter/universitaet"] = 0.40f,
        ["Gebaeude/imperial/universitaet"] = 0.45f,
        ["Gebaeude/imperial/wunder"] = 0.33f,
        ["Gebaeude/feudal/wachturm"] = 0.45f, ["Gebaeude/ritter/wachturm"] = 0.48f,
        ["Gebaeude/imperial/wachturm"] = 0.48f,
    };
    // Türweg (T16): Tiefe der Türschwelle über der Unterkante der Grundfläche, als
    // Anteil der GrundflächenHÖHE (b.Height · TileSize) — am Bild gemessen, ohne das
    // Bild selbst (tools/spielablauf läuft ohne Grafik). Mauern haben keinen Türweg.
    private static readonly Dictionary<string, float> DoorDepths = new()
    {
        ["Gebaeude/dunkel/haus"] = 0.13f, ["Gebaeude/feudal/haus"] = 0.15f,
        ["Gebaeude/ritter/haus"] = 0.12f, ["Gebaeude/imperial/haus"] = 0.10f,
        ["Gebaeude/dunkel/stadtzentrum"] = 0.08f, ["Gebaeude/feudal/stadtzentrum"] = 0.09f,
        ["Gebaeude/ritter/stadtzentrum"] = 0.08f, ["Gebaeude/imperial/stadtzentrum"] = 0.10f,
        ["Gebaeude/dunkel/kaserne"] = 0.08f, ["Gebaeude/feudal/kaserne"] = 0.09f,
        ["Gebaeude/ritter/kaserne"] = 0.08f, ["Gebaeude/imperial/kaserne"] = 0.11f,
        ["Gebaeude/dunkel/muehle_ohne"] = 0.10f, ["Gebaeude/feudal/muehle_ohne"] = 0.11f,
        ["Gebaeude/ritter/muehle_ohne"] = 0.12f, ["Gebaeude/imperial/muehle_ohne"] = 0.14f,
        ["Gebaeude/dunkel/holzfaellerlager"] = 0.12f, ["Gebaeude/feudal/holzfaellerlager"] = 0.09f,
        ["Gebaeude/ritter/holzfaellerlager"] = 0.12f, ["Gebaeude/imperial/holzfaellerlager"] = 0.11f,
        ["Gebaeude/dunkel/bergbaulager"] = 0.07f, ["Gebaeude/feudal/bergbaulager"] = 0.09f,
        ["Gebaeude/ritter/bergbaulager"] = 0.09f, ["Gebaeude/imperial/bergbaulager"] = 0.11f,
        ["Gebaeude/feudal/schiessstand"] = 0.09f, ["Gebaeude/ritter/schiessstand"] = 0.12f,
        ["Gebaeude/imperial/schiessstand"] = 0.09f,
        ["Gebaeude/feudal/stall"] = 0.11f, ["Gebaeude/ritter/stall"] = 0.11f,
        ["Gebaeude/imperial/stall"] = 0.09f,
        ["Gebaeude/feudal/schmiede"] = 0.10f, ["Gebaeude/ritter/schmiede"] = 0.10f,
        ["Gebaeude/imperial/schmiede"] = 0.10f,
        ["Gebaeude/feudal/markt"] = 0.09f, ["Gebaeude/ritter/markt"] = 0.11f,
        ["Gebaeude/imperial/markt"] = 0.12f,
        ["Gebaeude/ritter/kloster"] = 0.15f, ["Gebaeude/imperial/kloster"] = 0.16f,
        ["Gebaeude/ritter/burg"] = 0.10f, ["Gebaeude/imperial/burg"] = 0.12f,
        ["Gebaeude/ritter/belagerungswerkstatt"] = 0.12f,
        ["Gebaeude/imperial/belagerungswerkstatt"] = 0.11f,
        ["Gebaeude/ritter/universitaet"] = 0.10f, ["Gebaeude/imperial/universitaet"] = 0.11f,
        ["Gebaeude/imperial/wunder"] = 0.10f,
        ["Gebaeude/feudal/wachturm"] = 0.14f, ["Gebaeude/ritter/wachturm"] = 0.13f,
        ["Gebaeude/imperial/wachturm"] = 0.14f,
    };
    private readonly Dictionary<Texture2D, Rectangle> _flagCloths = new();
    private const float FLAG_WAVE = 0.18f;
    private const float FLAG_SPEED = 5f;

    // Dorfbewohner als Sprite (tools/bilder, Gruppe einheiten), je Spieler blau
    // oder rot; die Bewegung kommt aus dem Code, siehe DrawVillager. Ab der
    // Feudalzeit trägt er die Kleidung seines Zeitalters (Einheiten/<ordner>/,
    // dieselbe Figur umgekleidet, die Faust an derselben Stelle); fehlt ein Bild,
    // die des Zeitalters davor. Schlüssel ist Zeitalter und Spieler
    private readonly Dictionary<(Age Age, int Owner), Texture2D> _villagerSprites = new();
    // Gehphasen (dorfbewohner_lauf1 bis _lauf8 im Ordner des Standbilds, aus tools/bilder/gang.py),
    // deckungsgleich mit dem Standbild zugeschnitten; das Auf und Ab steckt im Bild (C4m)
    private readonly Dictionary<(Age Age, int Owner), Texture2D[]> _villagerWalk = new();


    // Werkzeuge der Dorfbewohner (tools/bilder, Gruppe werkzeuge): waagerecht,
    // Griff links, Kopf rechts, Schneide unten. DrawTool dreht sie um die Faust.
    // Winkel in Bogenmaß für eine nach rechts blickende Figur: 0 zeigt nach vorn,
    // negativ nach oben. Länge als Anteil an der Figurenhöhe, Rate in Schlägen
    // je Sekunde.
    private enum Tool { Hoe, Axe, Pickaxe, Hammer, Sickle, Rod }
    private readonly record struct ToolStyle(string Asset, float Length, float Raised, float Strike, float Rate);
    private static readonly Dictionary<Tool, ToolStyle> ToolStyles = new()
    {
        [Tool.Hoe] = new("Werkzeuge/hacke", 0.75f, -2.3f, 0.75f, 0.9f),
        [Tool.Axe] = new("Werkzeuge/axt", 0.6f, -2.4f, 0.7f, 1.0f),
        [Tool.Pickaxe] = new("Werkzeuge/spitzhacke", 0.6f, -2.4f, 0.75f, 0.9f),
        [Tool.Hammer] = new("Werkzeuge/hammer", 0.42f, -1.9f, 0.35f, 1.6f),
        [Tool.Sickle] = new("Werkzeuge/sichel", 0.4f, -1.1f, 0.9f, 1.3f),
        [Tool.Rod] = new("Werkzeuge/angel", 0.95f, -0.75f, -0.55f, 0.4f),
    };
    private const float TOOL_REST = -2.7f;   // auf der Schulter, der Kopf schräg hinten oben
    // Faust im Dorfbewohner-Sprite als Anteil an Breite und Höhe - am Bild gemessen. Seit C4m
    // teilen sich Stand- und Gehbilder aller Zeitalter einen Zuschnitt (Figur dorfbewohner in
    // tools/bilder/bilder.json), der die weit ausschreitenden Gehphasen umfasst
    private static readonly Vector2 VillagerFist = new(0.766f, 0.316f);
    // Wie weit der Körper in jeder der acht Gehphasen tiefer steht als im Standbild, als Anteil
    // an der Bildhöhe (gemessen in tools/bilder/gang.py): unten, wenn die Beine gespreizt sind
    // (Phase 0 und 4), oben, wenn ein Bein am anderen vorbeischwingt. Werkzeug und Traglast
    // gehen mit
    private static readonly float[] VillagerWalkHub = { 0.033f, 0.023f, 0.007f, -0.006f, 0.034f, 0.022f, 0.005f, -0.005f };
    private readonly Dictionary<Tool, Texture2D> _toolSprites = new();
    private readonly Dictionary<Tool, Vector2> _toolGrips = new();   // Griffpunkt im Werkzeugbild

    // Boden, Wald und Rohstoffe aus tools/bilder (Gruppen boden, baeume und
    // rohstoffe): große kachelbare Bilder für Gras, Sand und Wasser, freigestellte
    // Bäume mit Stamm, Stein- und Goldhaufen.
    // Fehlt ein Bild, zeichnet der Code diesen Teil wie bisher selbst.
    // Bäume mit offener Krone (Gruppe baeume): Bild, Höhe des ganzen Baums in Welteinheiten
    // (ein Dorfbewohner ist 24 hoch, eine Kachel 32 breit) und ob es ein Nadelbaum ist - die
    // Wälder mischen beide in Hainen (TreeSpot)
    private static readonly (string Asset, float Height, bool Conifer)[] TreeAssets =
    {
        ("Baeume/laubbaum", 72f, false), ("Baeume/laubbaum2", 66f, false), ("Baeume/buschbaum", 58f, false),
        ("Baeume/buche", 74f, false), ("Baeume/birke", 68f, false),
        ("Baeume/nadelbaum", 82f, true), ("Baeume/nadelbaum2", 78f, true), ("Baeume/kiefer", 86f, true),
    };
    // Palmen der Ägypten-Karte statt der europäischen Bäume (Nutzer 2026-11-07: „Für Egypt brauch es
    // Palmen keine Bäume“): Dattelpalme und Dattelpalmen-Gruppe bilden die einen Haine, Dumpalme
    // (Oberägypten, gegabelter Stamm) und Kokospalme die anderen - TreeSpot mischt sie wie Laub- und
    // Nadelbäume über das dritte Feld
    private static readonly (string Asset, float Height, bool Conifer)[] PalmAssets =
    {
        ("Baeume/palme", 90f, false), ("Baeume/palme_gruppe", 80f, false),
        ("Baeume/palme_dum", 84f, true), ("Baeume/palme_kokos", 92f, true),
    };
    // Fällstufen je Baumart (tools/bilder/faellen.py), in der Reihenfolge von Tile.TreeStage 1-4:
    // gefällt mit Krone, zwei Stammstücke, eines, Stumpf. Alle vier Bilder einer Art sind gleich
    // groß; der Stammfuß liegt bei FELL_ANCHOR (Bildpunkte), ein Bildpunkt ist 1 / FELL_TEX_SCALE
    // Bildpunkte des stehenden Baums. Fehlt ein Bild, steht der Baum in dieser Stufe weiter.
    private static readonly string[] FellStageSuffixes = { "_gefaellt", "_stamm2", "_stamm1", "_stumpf" };
    private const float FELL_TEX_SCALE = 0.5f;
    private static readonly Vector2 FELL_ANCHOR = new(72, 176);
    // Liegendes Holz wirft nur wenig Schatten - als Kontur (Bodenkontakt je Spalte) und dünn
    private const float FELL_SHADOW_DENSITY = 0.35f;
    private static readonly string[] StoneAssets = { "Rohstoffe/stein", "Rohstoffe/stein2" };
    private static readonly string[] GoldAssets = { "Rohstoffe/gold", "Rohstoffe/gold2" };
    // Die Abbaustufen jedes Haufenbilds (R2), in der Reihenfolge von Tile.PileStage: voll,
    // drei Viertel, halb, ein Viertel. Gleicher Zuschnitt wie das volle Bild, der Haufen
    // darin nur niedriger - er wird so an derselben Stelle kleiner.
    private static readonly string[] PileStageSuffixes = { "", "_75", "_50", "_25" };
    // Schafe und Rehe aus tools/bilder (Gruppe tiere), nach rechts blickend. Ihre
    // Breite als Anteil an der Kachel - ein Dorfbewohner ist 24 von 32 Welteinheiten hoch
    private static readonly string[] SheepAssets = { "Tiere/schaf", "Tiere/schaf2" };
    private static readonly string[] DeerAssets = { "Tiere/reh", "Tiere/reh2" };
    private static readonly string[] RabbitAssets = { "Tiere/kaninchen", "Tiere/kaninchen2" };
    private static readonly string[] BoarAssets = { "Tiere/wildschwein", "Tiere/wildschwein2" };
    private const float SHEEP_WIDTH = 0.8f;
    private const float DEER_WIDTH = 0.95f;
    private const float RABBIT_WIDTH = 0.45f;
    private const float BOAR_WIDTH = 0.85f;
    private const int WALK_CYCLES_PER_STEP = 2;   // Doppelschritte der Beine je Kachelschritt
    private Texture2D _grassTex;
    private Texture2D _sandTex;
    // Sandsorten (2026-12-16): Dünenrippeln und Kies mischen sich im Bodenshader in den Sand
    private Texture2D _sandDuneTex;
    private Texture2D _sandGravelTex;
    private Texture2D _road1Tex;   // Pflasterstraße aus Stein und Zement (Feudalzeit; ohne Bild prozedural)
    private Texture2D _road2Tex;   // Erde, Schlamm und Kies (Ritterzeit)
    private Texture2D _road3Tex;   // verdichteter Schotter (Imperialzeit)
    // Die drei weiteren Grassorten für die Wiese im Bodenshader
    private Texture2D _dryGrassTex, _lushGrassTex, _flowerGrassTex;
    // Hohes Gras und ausgedörrte Erde (G12)
    private Texture2D _tallGrassTex, _bareEarthTex;
    private Texture2D _waterGroundTex;    // Wasserbild; waterTex sind die gezeichneten Wasserkacheln
    private Texture2D _soilTex;           // abgeerntetes Feld (Felder/acker), ein Bild je Feld
    private Texture2D _wheatTex;          // dasselbe Feld mit reifem Weizen (Felder/weizen)
    private Effect _wheatEffect;          // Weizen im Wind (Effects/Weizen); fehlt er, steht der Weizen still.
    // Jahreszeiten auf dem Boden (JZ6): Effects/Jahreszeit über dem Bodenshader, die Bilder dazu
    // und die Seenkarte (ein Texel je Kachel, weiß: friert ganz zu). Fehlen Effekt oder Schneebild,
    // bleibt der Boden wie im Sommer - die Regeln (Frost, Saat, Schnee bremst) gelten trotzdem.
    private Effect _seasonEffect;
    // Nebel des Krieges als ziehender Nebel (Effects/Nebel); fehlt er, bleibt das Schwarz
    private Effect _fogEffect;
    private Texture2D _fogNoise;   // weiches Rauschbild für den Nebel (nur grobe Oktaven)
    private Texture2D _snowTex, _iceTex, _leafTex, _slushTex, _lakeMap;
    private bool[] _lakeTiles;
    // Ziel * Quelle * 2: die Tönung des Grases, 0,5 lässt den Boden, wie er ist
    private static readonly BlendState MultiplyTwice = new()
    {
        ColorSourceBlend = Blend.DestinationColor, ColorDestinationBlend = Blend.SourceColor,
        AlphaSourceBlend = Blend.Zero, AlphaDestinationBlend = Blend.One,
    };
    private (Texture2D Tex, float Height, bool Conifer)[] _treeSprites = Array.Empty<(Texture2D, float, bool)>();
    // Je Baumart in _treeSprites ihre Fällstufen [Art][Tile.TreeStage - 1]; null = fehlt
    private Texture2D[][] _treeFellSprites = Array.Empty<Texture2D[]>();
    // Rohstoffsymbole der oberen Leiste (tools/bilder, Gruppe rohstoff_icons), in der Reihenfolge
    // der Anzeige; fehlt ein Bild, steht dort das farbige Quadrat wie bisher
    private static readonly (Resource Res, string Asset, Color Fallback)[] ResourceIcons =
    {
        (Resource.Food, "Icons/rohstoff_nahrung", new Color(190, 70, 55)),
        (Resource.Wood, "Icons/rohstoff_holz", new Color(130, 95, 55)),
        (Resource.Gold, "Icons/rohstoff_gold", new Color(215, 180, 60)),
        (Resource.Stone, "Icons/rohstoff_stein", new Color(160, 160, 165)),
    };
    // 47 = 26 + 80 %: die Symbole dürfen ruhig aus der 34-px-Leiste ragen,
    // sie bleiben um ihre Mitte zentriert
    private const int RESOURCE_ICON_SIZE = 47;
    private readonly Texture2D[] _resourceIconTex = new Texture2D[4];

    // Hohes Gras (G13): stehende Büschel aus tools/bilder (Gruppe bueschel), etwa ein Drittel
    // so hoch wie ein Dorfbewohner (24); sie wachsen, wo TallGrassAt hohes Gras meldet - dort
    // malt der Bodenshader auch das hohe Gras (Alphakanal des Lebendbilds)
    private static readonly string[] TuftAssets =
        { "Gras/bueschel_hoch", "Gras/bueschel_hoch2", "Gras/bueschel_misch", "Gras/bueschel_trocken" };
    private const float TUFT_HEIGHT = 8f;    // Welteinheiten, je Büschel 0,9- bis 1,3-mal
    // Büschel je Kachel: ein Raster von 4 x 4 Plätzen, je Platz ein Büschel mit der Wahrscheinlichkeit
    // TallGrassAt - so dicht, dass vor jeder Figur im hohen Gras Halme stehen und ihre Beine verdecken
    private const int TUFTS_PER_TILE = 16;
    private const float TUFT_MIN_PIXELS = 10f;   // kleiner gezeichnet sieht man nur Punkte - dann die Textur allein
    private Texture2D[] _tuftSprites = Array.Empty<Texture2D>();
    // Beerenbüsche (B2) aus tools/bilder (Gruppe beeren), Breite als Anteil an der Kachel
    private static readonly string[] BerryAssets =
        { "Nahrung/beerenbusch", "Nahrung/beerenbusch2", "Nahrung/beerenbusch3" };
    private const float BERRY_WIDTH = 0.95f;
    private Texture2D[] _berrySprites = Array.Empty<Texture2D>();
    // Je Haufenbild seine Abbaustufen: [Bild][Tile.PileStage]
    private Texture2D[][] _stoneSprites = Array.Empty<Texture2D[]>();
    private Texture2D[][] _goldSprites = Array.Empty<Texture2D[]>();
    private Texture2D[] _sheepSprites = Array.Empty<Texture2D>();
    private Texture2D[] _deerSprites = Array.Empty<Texture2D>();
    private Texture2D[] _rabbitSprites = Array.Empty<Texture2D>();
    private Texture2D[] _boarSprites = Array.Empty<Texture2D>();
    private Texture2D[] _deerFallback;    // das gezeichnete Reh, wenn Tiere/reh* fehlen
    // Laufbilder je Standbild (Tiere/<name>_lauf1, _lauf2), deckungsgleich mit ihm
    // zugeschnitten: Schritt, Stand, Gegenschritt, Stand
    private readonly Dictionary<Texture2D, Texture2D[]> _animalWalk = new();
    // Fleisch eines geschlachteten Tiers (Tiere/fleisch_schaf, Tiere/fleisch_reh)
    private Texture2D _sheepMeat;
    private Texture2D _deerMeat;
    private Texture2D _rabbitMeat;
    private Texture2D _boarMeat;
    // F11: Aasstufen - das geschrumpfte Fleisch je verderbender Art (Reh, Wildschwein,
    // Bär) bei drei Vierteln, der Hälfte und dem letzten Viertel der vollen Nahrung
    // (TileMap.MeatStage); Werte: [_75, _50, _25]
    private readonly Dictionary<FoodSource, Texture2D[]> _meatStages = new();
    // F11: die Sprünge des fliehenden Rehs (Tiere/reh_flucht1, _flucht2) - eigene
    // Leinwand im Maßstab des Rehs, der Rumpf an derselben Stelle
    private Texture2D _deerFlee1, _deerFlee2;
    private const int GROUND_TEXELS = 10;   // Bildpixel der Bodenbilder je Welteinheit
    // Bildpixel der Grasbilder je Welteinheit: mehr als bei Sand und Wasser - die Halme
    // sollen neben Bäumen und Figuren klein bleiben, das Bild wiederholt sich dafür öfter
    private const int GRASS_TEXELS = 20;
    // Bildpixel der Wegbilder je Welteinheit (C16): eine Kachel zeigt TileSize · ROAD_TEXELS
    // Bildpixel, ein 1328 px breites Wegbild reicht für gut zehn Kacheln
    private const int ROAD_TEXELS = 15;

    // Boden aus einem Guss (Effects/Boden): Gras, Sand und Wasser gehen weich
    // ineinander über, das Wasser hat Tiefe, Wellen und Schaum, viel begangene
    // Kacheln zeigen Trampelpfade. Fehlt der Effekt oder ein Bodenbild, zeichnet
    // DrawGround den Boden wie bisher Kachel für Kachel.
    private Effect _groundEffect;
    // Wege (C16): eigener Durchgang über dem Boden (Effects/Wege) mit einer Wegkarte, ein Texel je
    // Kachel - _roadMapData ist das von Spieler 0 Gesehene, _roadDrawData das Hochgeladene
    private Effect _roadEffect;
    private Texture2D _roadMap;
    private Color[] _roadMapData;
    private Color[] _roadDrawData;
    private Texture2D _groundControl;     // Steuerbild: Sand, Wasser, Tiefe (BuildGroundControl)
    private Texture2D _groundLive;        // je Kachel: ausgetreten, Wald - ändert sich im Spiel
    private Color[] _groundLiveData;
    private float _groundLiveTimer;
    private Texture2D _groundNoise;
    private const int GROUND_CONTROL_TEXELS = 4;       // Texel des Steuerbilds je Kachel und Richtung
    private const float GROUND_SMOOTHING = 0.85f;      // Glättung der Kachelgrenzen, in Kacheln
    private const float GROUND_LIVE_INTERVAL = 0.25f;  // so oft übernimmt das Lebendbild die Karte

    // Bewegung je Einheit, aus der Lage zwischen zwei Updates abgeleitet - die
    // Einheit selbst speichert weder Blickrichtung noch Tempo
    private struct UnitMotion
    {
        public Vector2 Last;       // Lage im letzten Update
        public bool FacingLeft;    // zuletzt nach links gelaufen
        public float MovingFor;    // gilt noch so viele Sekunden als in Bewegung
        public float Walked;       // gelaufene Strecke in Welteinheiten - Takt der Laufbilder
    }
    private readonly Dictionary<Unit, UnitMotion> _unitMotion = new();
    private float animationTime;   // Sekunden seit Spielbeginn, Takt der Animation
    private List<CommandButton> _buttons = new();
    private int _buttonsLayoutHeight;    // Fensterhöhe, für die _buttons angelegt sind
    private bool _buttonsLayoutBuilders; // ob dabei ein Dorfbewohner ausgewählt war
    private Age _buttonsLayoutAge;       // und welches Zeitalter galt
    private Data.Building _buttonsLayoutBuilding;   // und welches Gebäude ausgewählt war
    private int _buttonsLayoutTechs = -1;           // und welcher Forschungsstand galt (Techs.Version)
    private List<UnitType> _buttonsLayoutSelectionTypes = new();   // und welche Einheitenarten in der Auswahl waren
    private int _buttonsLayoutArmy = -1;            // und wie viele Soldaten in der Auswahl waren (Formationstasten)
    private Rectangle _minimapRect;      // das gezeichnete Minimap-Feld (Klickfläche)

    // Abstand der Minimap zur Unterkante der Leiste; der 2-px-Rahmen liegt darin.
    // Seitenlänge 80 % mehr als die frühere 192-px-Minimap, siehe MinimapRect.
    private const int MINIMAP_MARGIN = 4;
    private const int MINIMAP_SIZE = 346;
    // Angriffskreis auf der Minikarte (AM1): Radius in Pixeln, Farbe und Deckkraft - auch voll
    // leicht durchsichtig, Gelände und Einheitenpunkte scheinen durch
    // (Nutzer 2026-11-27: „darf etwas dicker sein der rote kreis und leicht pulsierend“ -
    // Radius 11 statt 9, Rand 4,5 statt 3 px, deckender; die Scheibe ist ALERT_SUPERSAMPLE-fach
    // fein angelegt, damit sie beim Pulsieren glatt skaliert)
    private const int ALERT_RADIUS = 11;
    private const float ALERT_RIM = 4.5f;
    private const int ALERT_SUPERSAMPLE = 4;
    private const float ALERT_OPACITY = 0.75f;
    private static readonly Color AlertColor = new Color(235, 45, 35);
    private Texture2D _alertDisc;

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
    private BuildingType? placing;   // was gerade gesetzt wird, oder null
    private Vector2 mouseGridCell;

    private readonly MapSize _mapSize;   // Kartengröße aus dem Hauptmenü
    private readonly MapStyle _mapStyle; // Landart aus dem Hauptmenü (Europa, Ägypten, Wiking)

    /// <summary>
    /// Eingebaute KI als Gegner (Spieler 1). Standardmäßig an — so hat ein
    /// Solo-Spiel automatisch einen spielenden Gegenspieler. Auf
    /// <c>false</c>, wenn man zweispielerig/hotseat spielen will.
    /// </summary>
    public bool AiEnabled { get; set; } = true;

    /// <summary>
    /// Wenn an, bekommen auch Spieler 0 und Spieler 1 eine KI — beide Seiten
    /// werden von der KI gespielt (zwei <see cref="EconomyAi"/>-Instanzen),
    /// statt nur die Gegnerseite. Damit kann man die KI als Gegenpartei testen.
    /// Hat <c>AiEnabled</c> Vorrang; ist es aus, bleibt beides aus.
    /// </summary>
    public bool BothSidesAi { get; set; } = false;

    public RTSGameplayScreen(MapSize mapSize = MapSize.Standard, MapStyle style = MapStyle.Europa)
    {
        _mapSize = mapSize;
        _mapStyle = style;
        TransitionOnTime = TimeSpan.FromSeconds(1.5);
        TransitionOffTime = TimeSpan.FromSeconds(0.5);
    }

    // Spielstand, aus dem LoadContent die Welt baut (Spiel laden); null bei einem neuen Spiel
    private readonly SaveGame _loadedSave;

    /// <summary>Setzt ein gespeichertes Spiel fort (Hauptmenü → Spiel laden); Größe UND Landart
    /// kommen aus dem Spielstand, falls er sie trägt (ältere Stände: Europa).</summary>
    public RTSGameplayScreen(SaveGame save)
        : this(save?.MapSize ?? MapSize.Standard, save?.MapStyle ?? MapStyle.Europa)
    {
        _loadedSave = save ?? throw new ArgumentNullException(nameof(save));
    }

    /// <summary>
    /// The world is built here rather than in the constructor, because the
    /// GraphicsDevice is only reachable once the ScreenManager has adopted us.
    /// </summary>
    public override void LoadContent()
    {
        base.LoadContent();

        // Einstellungen aus dem Hauptmenü übernehmen (KI, Startkapital, Tempos,
        // Abstände, Kamera, Ton). Ohne ScreenManager (headless-Tools) bleiben
        // die Defaults, also exakt das bisherige Verhalten.
        ApplyStoredGameSettings();

        graphicsDevice = ScreenManager.GraphicsDevice;
        screenBounds = new Rectangle(0, 0, graphicsDevice.PresentationParameters.BackBufferWidth,
                                          graphicsDevice.PresentationParameters.BackBufferHeight);

        // Initialize game — die Karte nimmt das Seitenverhältnis des
        // BILDSCHIRMS an (Fensterbreite / Fensterhöhe), bei jeder Kartengröße
        // die gleiche Fläche wie früher. Die Menüleisten fliegen NICHT in die
        // Rechnung ein (User-Entscheidung 2026-10-11); die Kamera hält die
        // Karte trotzdem zwischen ihnen (ClampCamera).
        float aspect = (float)screenBounds.Width / Math.Max(1, screenBounds.Height);
        var mapDims = MapSizes.Dimensions(_mapSize, aspect);
        if (_loadedSave != null)
        {
            // Spiel laden: die gespeicherte Welt statt einer neuen Karte
            RestoreWorld(_loadedSave);
        }
        else
        {
            tileMap = new TileMap(mapDims.Width, mapDims.Height, 32, MapSettings.ForStyle(_mapStyle, _mapSize), _mapStyle);
            tileMap.PlaceRelics();   // F16: nur auf einer neuen Karte, sonst kommen sie aus dem Spielstand
            player1 = new Data.Player(0, "Player 1", "Briten", _capital);
            player2 = new Data.Player(1, "Player 2", "Azteken", _capital);
            // Jahreszeiten (JZ2): ein neues Spiel nach der Einstellung, Beginn im Frühling
            tileMap.StartSeasons(SeasonClock.FromMinutes(_seasonYearMinutes), 0);
        }
        gatherWorld = new TileMapGatherWorld(tileMap);

        // Add units from tilemap
        units = tileMap.Units;

        // Assign units to players
        foreach (var unit in units.Concat(units.Where(u => u.IsShip).SelectMany(u => u.Passengers)).ToList())
        {
            if (unit.OwnerId == 0) player1.AddUnit(unit);
            else player2.AddUnit(unit);
        }

        // Bevölkerungsgrenze gleich aus den Startgebäuden rechnen
        UpdatePopulationLimits();

        // Eingebaute KI als Gegner aktivieren — Solo-Spiel bekommt automatisch
        // einen spielenden Gegenspieler (Owner 1). Die KI tickt im Update-Loop
        // (0,5 s) und benutzt dieselben owner-generic Screen-Methoden wie der
        // Mensch. Externe Steuerungen (REST, Netzwerk) steuern über
        // EnqueueOrder die denselben Pfad nehmen.
        if (AiEnabled)
        {
            if (BothSidesAi)
            {
                // Beide Seiten KI — für das Testen von Aggressivität und
                /// Erkundung: je eine <c>EconomyAi</c> pro Owner.
                ActivateAi(new AoE.Core.Ai.EconomyAi(_aiProfile), owner: 0);
                ActivateAi(new AoE.Core.Ai.EconomyAi(_aiProfile), owner: 1);
                System.Diagnostics.Debug.WriteLine("[AI] Beide Seiten KI (Owner 0 und 1) aktiv.");
            }
            else
            {
                ActivateAi(new AoE.Core.Ai.EconomyAi(_aiProfile), owner: 1);
                System.Diagnostics.Debug.WriteLine("[AI] Eingebaute Wirtschaft-KI als Gegner (Owner 1) aktiv.");
            }
        }

        // Create placeholder textures
        tileTexture = CreateTexture(graphicsDevice, 32, 32, Color.Green);
        BuildAoETextures();

        // Alarm beim Angriff: fehlt die Sound-Datei, läuft die Warnung stumm
        // (rotes Blinken bleibt) — ein fehlendes Asset darf das Spiel nicht
        // beim Start umbringen.
        try
        {
            _alarmSound = ScreenManager.Game.Content.Load<SoundEffect>("Sounds/Alarm");
            _underAttackSoundReady = true;
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
            _alarmSound = null;
            _underAttackSoundReady = false;
        }

        // Geräusche der Spielwelt aus tools/klang; was fehlt, bleibt stumm
        _sounds = new SoundBoard();
        int loadedSounds = _sounds.Load(ScreenManager.Game.Content);
        Console.WriteLine($"[Klang] {loadedSounds} von {SoundBoard.Names.Length * SoundBoard.VARIANTS} Geräuschvarianten geladen");

        // Gesamtlautstärke der Weltgeräusche (Menü-Option „Sound"); die
        // Angriffswarnung spielt über _alarmSound und bleibt voll.
        _sounds.MasterVolume = _soundVolume;

        // Musik im Spiel: das Standardstück der Karte und des Start-Zeitalters (GameMusic,
        // docs/Musikliste.md); es wechselt mit dem Aufstieg und bei Angriffen, blendet von 0 ein
        _music.Start(ScreenManager.Game.Content, 0f, _mapStyle, player1.Ages.Current);

        // Symbole der Befehlstasten nach dem Namen der Einheit: dieselbe Taste
        // Q heißt je Gebäude etwas anderes (Dorfbewohner, Miliz, Bogenschütze,
        // Späher); fehlt eines, bleibt die Taste ohne Symbol
        foreach (var (name, asset) in NameIcons)
        {
            if (LoadOptional(asset) is { } nameIcon)
                _nameIcons[name] = nameIcon;
        }

        // Symbole der Befehlstasten; fehlt eines, zeigt die Taste wie bisher
        // ihren Namen
        foreach (var (label, asset) in ButtonIcons)
        {
            try
            {
                _buttonIcons[label] = ScreenManager.Game.Content.Load<Texture2D>(asset);
            }
            catch (Microsoft.Xna.Framework.Content.ContentLoadException)
            {
            }
        }

        // Dorfbewohner-Sprites je Zeitalter und Spielerfarbe. Die
        // Dunkle Zeit trägt die Grundkleidung unter Einheiten/, spätere Zeitalter ihre
        // eigene, sonst die des Zeitalters davor; fehlt das Sprite ganz, zeichnet
        // DrawUnits die Figur wie bisher selbst
        foreach (var (owner, colour) in new[] { (0, "_blau"), (1, "_rot") })
        {
            var stand = LoadOptional("Einheiten/dorfbewohner" + colour);
            var walk = VillagerWalkCycle(stand, "Einheiten/", colour);
            // Arbeitsbewegungen (AR1) wie die Gehphasen aus dem Ordner des Standbilds
            var work = VillagerWorkCycles(stand, "Einheiten/", colour);
            for (int age = 0; age < AgeFolders.Length; age++)
            {
                string folder = "Einheiten/" + AgeFolders[age] + "/";
                if (LoadOptional(folder + "dorfbewohner" + colour) is { } dressed)
                {
                    stand = dressed;
                    walk = VillagerWalkCycle(dressed, folder, colour);
                    work = VillagerWorkCycles(dressed, folder, colour);
                }
                if (stand != null)
                    _villagerSprites[((Age)age, owner)] = stand;
                if (walk != null)
                    _villagerWalk[((Age)age, owner)] = walk;
                foreach (var (kind, frames) in work)
                    _villagerWork[((Age)age, owner, kind)] = frames;
            }
        }

        foreach (var (tool, style) in ToolStyles)
        {
            if (LoadOptional(style.Asset) is { } tex)
            {
                _toolSprites[tool] = tex;
                _toolGrips[tool] = ToolGrip(tex);
            }
        }

        // Pfeilbilder (A4): der einfache und der nach „Befiederte Pfeile“
        _arrowPlain = LoadOptional("Effekte/pfeil");
        _arrowFletched = LoadOptional("Effekte/pfeil_befiedert");

        _grassTex = LoadOptional("Boden/gras");
        _sandTex = LoadOptional("Boden/sand");
        _sandDuneTex = LoadOptional("Boden/sand_duene");
        _sandGravelTex = LoadOptional("Boden/sand_kies");
        _road1Tex = LoadOptional("Boden/weg_feudal");
        _road2Tex = LoadOptional("Boden/weg_ritter");
        _road3Tex = LoadOptional("Boden/weg_imperial");
        _dryGrassTex = LoadOptional("Boden/gras_trocken");
        _lushGrassTex = LoadOptional("Boden/gras_dunkel");
        _flowerGrassTex = LoadOptional("Boden/gras_blumen");
        _tallGrassTex = LoadOptional("Boden/gras_hoch");
        _bareEarthTex = LoadOptional("Boden/erde_trocken");
        _soilTex = LoadOptional("Felder/acker");
        _snowTex = LoadOptional("Boden/schnee");
        _iceTex = LoadOptional("Boden/eis");
        _leafTex = LoadOptional("Boden/laub");
        _slushTex = LoadOptional("Boden/schneematsch");
        _wheatTex = LoadOptional("Felder/weizen");
        _waterGroundTex = LoadOptional("Boden/wasser");
        try
        {
            _groundEffect = ScreenManager.Game.Content.Load<Effect>("Effects/Boden");
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
        }
        try
        {
            _wheatEffect = ScreenManager.Game.Content.Load<Effect>("Effects/Weizen");
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
        }
        try
        {
            _roadEffect = ScreenManager.Game.Content.Load<Effect>("Effects/Wege");
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
        }
        try
        {
            _seasonEffect = ScreenManager.Game.Content.Load<Effect>("Effects/Jahreszeit");
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
        }
        try
        {
            _fogEffect = ScreenManager.Game.Content.Load<Effect>("Effects/Nebel");
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
        }
        if (_groundEffect != null && _grassTex != null && _sandTex != null)
        {
            _groundNoise = BuildNoiseTexture(graphicsDevice);
            _groundControl = BuildGroundControl(graphicsDevice);
            _groundLive = new Texture2D(graphicsDevice, tileMap.Width, tileMap.Height);
            _roadMap = new Texture2D(graphicsDevice, tileMap.Width, tileMap.Height);
            // Seen, die im Winter ganz zufrieren (JZ6) - das Wasser ändert sich im Spiel nicht
            _lakeTiles = tileMap.FreezingLakeTiles();
            _lakeMap = new Texture2D(graphicsDevice, tileMap.Width, tileMap.Height);
            _lakeMap.SetData(_lakeTiles.Select(l => l ? Color.White : Color.Black).ToArray());
            // Zu Spielbeginn und nach dem Laden ist der ganze Boden bekannt, auch im Nebel -
            // das Lebendbild legt UpdateGroundMemory an
            RefreshGroundLive(true);
        }
        // Je Eintrag ein Tupel (Bild, Höhe, Nadelbaum); fehlt ein Bild, fällt nur diese Baumart weg.
        // Ägypten: die Palmen statt der europäischen Baumarten (PalmAssets), mit Fällstufen wie
        // jeder andere Baum; fehlen alle Palmenbilder, bleibt der europäische Bestand als Ersatz.
        (Texture2D Tex, string Asset, float Height, bool Conifer)[] LoadTrees((string Asset, float Height, bool Conifer)[] assets)
            => assets.Select(a => (Tex: LoadOptional(a.Asset), a.Asset, a.Height, a.Conifer))
                     .Where(t => t.Tex != null)
                     .ToArray();
        var trees = _mapStyle == MapStyle.Egypten ? LoadTrees(PalmAssets) : Array.Empty<(Texture2D Tex, string Asset, float Height, bool Conifer)>();
        if (trees.Length == 0)
            trees = LoadTrees(TreeAssets);
        _treeSprites = trees.Select(t => (t.Tex, t.Height, t.Conifer)).ToArray();
        _treeFellSprites = trees.Select(t => FellStageSuffixes.Select(s => LoadOptional(t.Asset + s)).ToArray()).ToArray();
        // Jahreszeiten (JZ7): kahle Laubbäume und Beerenbüsche für den Winter, Symbole (JZ9)
        LoadSeasonSprites(trees);
        LoadSeasonIcons();
        // Leistenbilder je Zeitalter laden; fehlt eines, bleibt die Leiste in diesem Zeitalter braun
        for (var i = 0; i < PanelAssets.Length; i++)
            _panelTex[i] = LoadOptional(PanelAssets[i]);
        for (int i = 0; i < ResourceIcons.Length; i++)
            _resourceIconTex[i] = LoadOptional(ResourceIcons[i].Asset);

        _tuftSprites = TuftAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _berrySprites = BerryAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _stoneSprites = LoadPileSprites(StoneAssets);
        _goldSprites = LoadPileSprites(GoldAssets);
        _sheepSprites = SheepAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _deerSprites = DeerAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _rabbitSprites = RabbitAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _boarSprites = BoarAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _sheepMeat = LoadOptional("Tiere/fleisch_schaf");
        _deerMeat = LoadOptional("Tiere/fleisch_reh");
        _rabbitMeat = LoadOptional("Tiere/fleisch_kaninchen");
        _boarMeat = LoadOptional("Tiere/fleisch_wildschwein");
        // F11: Aasstufen (nur die verderbenden Arten) und die Sprünge des fliehenden Rehs
        foreach (var (food, asset) in new (FoodSource Food, string Asset)[]
        {
            (FoodSource.Deer, "Tiere/fleisch_reh"),
            (FoodSource.Boar, "Tiere/fleisch_wildschwein"),
            (FoodSource.Bear, "Tiere/fleisch_baer"),
        })
        {
            var stages = new[] { LoadOptional(asset + "_75"), LoadOptional(asset + "_50"), LoadOptional(asset + "_25") };
            if (stages.All(t => t != null))
                _meatStages[food] = stages;
        }
        _deerFlee1 = LoadOptional("Tiere/reh_flucht1");
        _deerFlee2 = LoadOptional("Tiere/reh_flucht2");
        // Laufbilder nur, wenn beide da sind - sonst gleitet das Tier wie bisher
        foreach (var asset in SheepAssets.Concat(DeerAssets).Concat(RabbitAssets).Concat(BoarAssets))
        {
            if (LoadOptional(asset) is { } stand && LoadOptional(asset + "_lauf1") is { } lauf1
                && LoadOptional(asset + "_lauf2") is { } lauf2)
                _animalWalk[stand] = new[] { lauf1, stand, lauf2, stand };
        }
        // Bären und Wölfe: Stand-, Lauf- und Angriffsbilder, das Fleisch des Bären (RT)
        LoadPredatorSprites();

        // Gebäude-Sprites je Zeitalter und Spielerfarbe. Fehlt das Bild eines
        // Zeitalters, gilt das des Zeitalters davor, zuletzt das zeitlose unter
        // Gebaeude/; fehlt auch das, zeichnet DrawBuilding das Gebäude wie bisher
        // selbst
        foreach (var (owner, colour) in new[] { (0, "_blau"), (1, "_rot") })
        {
            foreach (var (type, asset) in BuildingSprites)
            {
                var sprite = LoadBuildingSprite(asset, colour);
                for (int age = 0; age < AgeFolders.Length; age++)
                {
                    sprite = LoadBuildingSprite(AgeAsset(asset, age), colour) ?? sprite;
                    if (sprite != null)
                        _buildingSprites[(type, (Age)age, owner)] = sprite;
                }
            }
            var bare = LoadBuildingSprite("Gebaeude/muehle_ohne", colour);
            for (int age = 0; age < AgeFolders.Length; age++)
            {
                bare = LoadBuildingSprite(AgeAsset("Gebaeude/muehle_ohne", age), colour) ?? bare;
                if (bare != null)
                    _millBare[((Age)age, owner)] = bare;
            }
        }
        _millSails = LoadOptional("Gebaeude/muehle_fluegel");

        // Soldaten (P1): Standbild je Einheit und Spielerfarbe (wie bei den
        // Gebäuden _blau für Spieler 0, _rot für Spieler 1); Laufbilder nur,
        // wenn beide da sind - sonst gleitet die Figur wie ein Dorfbewohner
        foreach (var (owner, colour) in new[] { (0, "_blau"), (1, "_rot") })
        {
            foreach (var (unit, stage, asset) in SoldierFigures())
            {
                if (LoadOptional(asset + colour) is { } stand)
                {
                    _unitSprites[(unit, stage, owner)] = stand;
                    // Gehphasen der Soldaten (C4m): acht Laufbilder, wenn alle da sind -
                    // sonst gleitet die Figur wie ein Dorfbewohner
                    if (LoadWalk(asset, colour) is { } walk)
                        _unitWalk[(unit, stage, owner)] = walk;
                    // Schlagphasen der Soldaten (C4n): acht Bilder, wenn alle da sind -
                    // sonst schlägt die Figur wie bisher mit dem ganzen Körper aus
                    if (LoadAttack(asset, colour) is { } attack)
                        _unitAttack[(unit, stage, owner)] = attack;
                }
            }
        }
        // Mönch mit Reliquie, Reliquie am Boden (RTSGameplayScreen.KlosterBilder)
        LoadMonasterySprites();
        // Winterkleidung der Dorfbewohner und Soldaten (JZ7), nach allen ihren Bildern
        LoadWinterClothes();
        // Transport- und Kriegsschiff (RTSGameplayScreen.Schiffe)
        LoadShipSprites();
        // Rammbock, Katapult, Tribok und ihre Steine (RTSGameplayScreen.Belagerung)
        LoadSiegeSprites();

        // Start the camera on player 1's town center instead of the map corner.
        // Startzoom wie die Zoomgrenzen an der Fensterhöhe ausgerichtet; die
        // Kartenmitte (Mittenpunkt des freien Bereichs zwischen den Leisten)
        // liegt in Weltkoordinaten bei bildschirm / (2 * zoom).
        cameraZoom = ZoomScale;
        _appliedZoomScale = cameraZoom;
        var startCell = tileMap.StartPosition(0);
        var start = tileMap.GridToWorld(new Vector2(startCell.x, startCell.y));
        cameraPosition = new Vector2(screenBounds.Width / (2f * cameraZoom),
                                     HUD_TOP_HEIGHT / cameraZoom + FreeHeight / (2f * cameraZoom)) - start;
        ClampCamera();

        // Spiel laden: die gespeicherte Kamera statt des Startblicks
        if (_loadedSave != null)
            RestoreCamera(_loadedSave);

        // Testmodus (--test): die ganze Karte in einen Blick — Zoom so weit
        // heraus, dass Karte plus beide Leisten ins Fenster passen, Kamera
        // zeigt die Kartenmitte. Nebel bleibt per TileMap.TestNoFog aus.
        if (Data.TileMap.TestNoFog)
        {
            float mapW = tileMap.Width * tileMap.TileSize;
            float mapH = tileMap.Height * tileMap.TileSize;
            _testFit = Math.Min(screenBounds.Width / mapW,
                                FreeHeight / mapH) * 0.98f;
            cameraZoom = Math.Max(0.05f, _testFit);
            _appliedZoomScale = ZoomScale;   // SyncZoomToWindow nicht erneut skalieren
            cameraPosition = Vector2.Zero;
            ClampCamera();
        }

        // Sicht gleich zu Beginn rechnen, sonst wäre der erste Frame schwarz
        tileMap.UpdateFogOfWarForPlayer(0, units);
    }

    public override void UnloadContent()
    {
        _music.Stop();            // vor dem Menü, das seine Musik neu startet
        UnloadSeasonOverlays();   // Herbst- und Schneeauflagen (JZ7)
        tileTexture?.Dispose();
        tileTexture = null;
        px?.Dispose(); px = null;
        _fogMask?.Dispose(); _fogMask = null; _fogMaskBuf = null; _fogBlur = null; _fogRaw = null; _fogTemp = null; _fogDarkRaw = null; _fogDarkBlur = null;
        _alarmSound?.Dispose(); _alarmSound = null;
        _alertDisc?.Dispose(); _alertDisc = null;   // Angriffskreis der Minikarte (AM1)
        foreach (var t in tileTex.Values) t?.Dispose();
        tileTex.Clear();
        foreach (var t in waterTex) t?.Dispose();
        waterTex = new Texture2D[0, 0];
        foreach (var t in crownTex) t?.Dispose();
        crownTex = Array.Empty<Texture2D>();
        foreach (var t in unitTex.Values) t?.Dispose();
        unitTex.Clear();
        _groundControl?.Dispose(); _groundControl = null;
        _groundLive?.Dispose(); _groundLive = null;
        _groundNoise?.Dispose(); _groundNoise = null;
        _fogNoise?.Dispose(); _fogNoise = null;
    }

    // Fester Seed: die prozeduralen Texturen sollen bei jedem Start gleich aussehen.
    private readonly Random _texRng = new Random(1337);

    private Texture2D CreateTexture(GraphicsDevice device, int width, int height, Color color)
    {
        var texture = new Texture2D(device, width, height);
        var colors = new Color[width * height];
        for (int i = 0; i < colors.Length; i++)
            colors[i] = color;
        texture.SetData(colors);
        return texture;
    }

    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        // Lautstärken wirken sofort - auch wenn Pause → Einstellungen gerade über dem Spiel liegt
        FollowVolumeSettings();
        // auch im Pausenmenü und beim Verlassen: die Musik blendet ein und aus
        UpdateMusic((float)gameTime.ElapsedGameTime.TotalSeconds);

        if (!IsActive)
            return;

        // Keep the HUD and selection maths in sync with window resizes.
        screenBounds = new Rectangle(0, 0,
            graphicsDevice.PresentationParameters.BackBufferWidth,
            graphicsDevice.PresentationParameters.BackBufferHeight);

        SyncZoomToWindow();
        // Ist das ausgewählte Gebäude zerstört worden, fällt die Auswahl weg
        if (selectedBuilding != null && !tileMap.Buildings.Contains(selectedBuilding))
            selectedBuilding = null;
        // Ohne Fensterfokus (nur mit --api, ScreenManager.RunWithoutFocus) läuft das Spiel weiter,
        // hört aber nicht auf Maus und Tasten - die gelten dann einem anderen Programm
        if (ScreenManager?.Game.IsActive != false)
            HandleRtsInput(gameTime);

        // Tempo (--tempo, Schnittstelle): mehrere Schritte je Bild, jeder wie im normalen Spiel
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < Tempo; i++)
            Simulate(gameTime);
        MeasureUpdate(uhr.Elapsed.TotalMilliseconds);
        GlideCamera();
    }

    /// <summary>Ein Schritt der Welt: Einheiten, Ausbildung, Bau, Natur, Nebel, Befehle und KI.</summary>
    private void Simulate(GameTime gameTime)
    {
        UpdateUnits(gameTime);
        UpdateUnitMotion((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateWorkSounds((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdatePopulationLimits();
        // Niederlage: ein Spieler ohne Dorfbewohner UND ohne Gebäude ist
        // erledigt — das Spiel ist beendet. Die Prüfung läuft, sobald die
        // Bevölkerungszähler und Gebäude-Listen aktuell sind.
        CheckDefeat();
        UpdateTraining((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateResearch((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateAges((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateConstruction((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateRepair((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateDeviceRepair((float)gameTime.ElapsedGameTime.TotalSeconds);   // F15: Belagerungsgeräte
        tileMap.RegrowCrop((float)gameTime.ElapsedGameTime.TotalSeconds);
        tileMap.RegrowGrass((float)gameTime.ElapsedGameTime.TotalSeconds);
        tileMap.Market.Update((float)gameTime.ElapsedGameTime.TotalSeconds);   // Kurse kehren langsam zurück (F8)
        UpdateSheepClaims();    // Reservierung = der einzige Dorfbewohner, der gerade erntet
        tileMap.UpdateSheep((float)gameTime.ElapsedGameTime.TotalSeconds);
        // F11: Rehe fliehen vor Einheiten (braucht die Einheitenliste), Wildschweine
        // takten seit F11 in UpdatePredators (sie schlagen zu und verfolgen), Aas verdirbt.
        tileMap.UpdateDeer((float)gameTime.ElapsedGameTime.TotalSeconds, units);
        tileMap.UpdateRabbits((float)gameTime.ElapsedGameTime.TotalSeconds);
        tileMap.UpdateSpoilage((float)gameTime.ElapsedGameTime.TotalSeconds);

        if (hudMessageTimer > 0f)
            hudMessageTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Angriffswarnung abklingen lassen; die Gesamtzeit hält sich
        // selbst aktuell (Sound-Cooldown).
        if (_underAttackTimer > 0f)
            _underAttackTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        _gameSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        _attackAlerts.Prune(_gameSeconds);   // AM1: vorbei ist vorbei
        UpdateSeasons();

        // Nebel des Krieges: Sicht von Spieler 0 im Takt FOG_INTERVAL neu rechnen
        fogTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (fogTimer <= 0f)
        {
            fogTimer = FOG_INTERVAL;
            tileMap.UpdateFogOfWarForPlayer(0, units);
            // Der KI-Gegner (Spieler 1) braucht seine eigene Sicht — seine
            // Einheiten und Gebäude decken seine Startzone auf. Ohne den
            // zweiten Aufruf wäre seine ganze Karte im Nebel und er könnte
            // nie gezielt sammeln.
            tileMap.UpdateFogOfWarForPlayer(1, units);
        }

        // Befehle aus der Queue (eingebaute KI, REST-API, Skripte) im
        // Spiel-Faden ausführen. Jede Order läuft als geschlossener Block —
        // der menschliche und der KI-Eingabe pfaden teilen sich denselben
        // owner-generic Kernel.
        DrainOrders();

        // Die eingebauten KI-Instanzen ticken auf ihrem eigenen Rhythmus.
        // Sie lesen den gerade aktuellen Zustand und melden ihre Handlungen
        // als Orders — dieselbe Queue, die auch ein externer Spieler füttert.
        // Es können mehrere Instanzen gleichzeitig laufen (je eine pro Owner),
        // wenn beide Seiten KI gespielt werden.
        if (_agents.Count > 0)
        {
            foreach (var agent in _agents.Values)
                agent.Tick((float)gameTime.ElapsedGameTime.TotalSeconds);
        }

        UpdateResources(gameTime);

        // Trampelpfade und gefällter Wald: das Lebendbild des Bodens nachziehen
        _groundLiveTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_groundLive != null && _groundLiveTimer <= 0f)
        {
            _groundLiveTimer = GROUND_LIVE_INTERVAL;
            RefreshGroundLive();
        }

        // Wasser-Animation: alle ~400 ms ein Frame weiter (2,5 fps-Loop)
        waterAnimTimer += (float)gameTime.ElapsedGameTime.TotalMilliseconds;
        if (waterTex.Length > 0 && waterAnimTimer > 400f)
        {
            waterAnimTimer = 0f;
            waterAnimationFrameCounter = (waterAnimationFrameCounter + 1) % WATER_FRAMES;
        }
    }

    // ====================================================================
    // AoE1-artiges Rendering: prozedurale Pixel-Art-Texturen
    // ====================================================================

    // --- Kleine Pixel-Helfer -------------------------------------------

    private class TextureBuilder
    {
        public readonly int W, H;
        public Color[] P;
        public TextureBuilder(int w, int h) { W = w; H = h; P = new Color[w * h]; }
        public TextureBuilder Set(int x, int y, Color c)
        {
            if (x >= 0 && y >= 0 && x < W && y < H) P[y * W + x] = c;
            return this;
        }
        public void FillRect(int x, int y, int w, int h, Color c)
        {
            for (int i = x; i < x + w; i++)
                for (int j = y; j < y + h; j++) Set(i, j, c);
        }
        public void FillCircle(int cx, int cy, int r, Color c)
        {
            for (int j = -r; j <= r; j++)
                for (int i = -r; i <= r; i++)
                    if (i * i + j * j <= r * r) Set(cx + i, cy + j, c);
        }
        public void OutlineRect(int x, int y, int w, int h, Color c)
        {
            FillRect(x, y, w, 1, c);
            FillRect(x, y + h - 1, w, 1, c);
            FillRect(x, y, 1, h, c);
            FillRect(x + w - 1, y, 1, h, c);
        }
        public void Noise(Color baseC, int amount, Random rng, float density = 1f)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (rng.NextDouble() > density) continue;
                    int d = rng.Next(-amount, amount + 1);
                    var c = P[y * W + x];
                    Set(x, y, new Color(
                        (byte)Math.Clamp(c.R + d, 0, 255),
                        (byte)Math.Clamp(c.G + d, 0, 255),
                        (byte)Math.Clamp(c.B + d, 0, 255)));
                }
        }
        public Texture2D Build(GraphicsDevice gd)
        {
            var t = new Texture2D(gd, W, H);
            t.SetData(P);
            return t;
        }
    }

    /// <summary>Lädt ein Bild aus dem Content-Verzeichnis, null wenn es fehlt.</summary>
    private Texture2D LoadOptional(string asset)
    {
        try
        {
            var tex = ScreenManager.Game.Content.Load<Texture2D>(asset);
            if (tex != null)
                _assetOf[tex] = asset;   // für die Winterkleidung (JZ7): Bild → Name
            return tex;
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
            // Das Spiel läuft ohne das Bild weiter - aber der Grund kommt ins
            // Log, sonst verschwindet das Asset unauffindbar (bekanntes
            // Pitfall, siehe docs/Bilder-einbinden.md).
            Diagnostics.GameLog.Warn("Asset fehlt: " + asset);
            return null;
        }
    }

    /// <summary>
    /// Lädt das Gebäudebild asset + colour, falls es das gibt, und merkt sich dazu
    /// sein Fahnentuch (FlagCloth), bei der Mühle die Nabe (MillHubs), seinen Kamin
    /// (ChimneyTops) und bei der Schmiede die Feuerstelle (ForgeFires). All das
    /// gehört zum Bild, nicht zum Gebäudetyp - jedes Zeitalter malt es woanders.
    /// </summary>
    private Texture2D LoadBuildingSprite(string asset, string colour)
    {
        var sprite = LoadOptional(asset + colour);
        if (sprite == null)
            return null;
        if (FlagCloth.TryGetValue(asset, out var cloth))
            _flagCloths[sprite] = cloth;
        if (MillHubs.TryGetValue(asset, out var mill))
            _millHubs[sprite] = mill;
        if (ChimneyTops.TryGetValue(asset, out var chimney))
            _chimneys[sprite] = chimney;
        if (ForgeFires.TryGetValue(asset, out var fire))
            _forgeFires[sprite] = fire;
        return sprite;
    }

    /// <summary>
    /// Das Schlagbild zum Schlagtakt <paramref name="timer"/> (Unit.AttackTimer, C4n).
    /// VERTRAG: f = timer / AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS, auf 0 bis höchstens
    /// 0,9999 begrenzt; Ergebnis ist Frame des letzten Eintrags in AttackTimeline, dessen From
    /// kleiner oder gleich f ist. Also 6 direkt nach einem Treffer, 5 kurz vor dem nächsten.
    /// </summary>
    private int AttackPhase(float timer)
    {
        // Anteil des Schlagtakts seit dem letzten Treffer, auf 0 bis 0,9999 begrenzt
        float f = Math.Clamp(timer / AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS, 0f, 0.9999f);
        // Frame des letzten Eintrags in AttackTimeline, dessen From kleiner oder gleich f ist
        int frame = AttackTimeline[0].Frame;
        foreach (var (from, fr) in AttackTimeline)
        {
            if (from <= f)
                frame = fr;
            else
                break;
        }
        return frame;
    }

    /// <summary>
    /// Die Schlagphasen zu einem Soldatenbild: asset + "_schlag1" + colour bis
    /// asset + "_schlag8" + colour (C4n). VERTRAG: ein Feld mit ATTACK_FRAMES Bildern in dieser
    /// Reihenfolge (LoadOptional je Bild); fehlt eines, null - dann schlägt die Figur wie bisher
    /// mit dem ganzen Körper aus.
    /// </summary>
    private Texture2D[] LoadAttack(string asset, string colour)
    {
        // Die acht Schlagphasen je Bild (C4n); fehlt eines, null - dann schlägt die Figur wie bisher
        // mit dem ganzen Körper aus
        var frames = new Texture2D[ATTACK_FRAMES];
        for (int i = 0; i < frames.Length; i++)
        {
            frames[i] = LoadOptional(asset + "_schlag" + (i + 1) + colour);
            if (frames[i] == null)
                return null;
        }
        return frames;
    }

    /// <summary>
    /// Die Gehphasen zu einem Bild: asset + "_lauf1" + colour bis asset + "_lauf8" + colour
    /// (C4m). VERTRAG: ein Feld mit Gait.WALK_FRAMES Bildern in dieser Reihenfolge (LoadOptional
    /// je Bild); fehlt eines, null - dann gleitet die Figur wie bisher.
    /// </summary>
    private Texture2D[] LoadWalk(string asset, string colour)
    {
        // Die acht Gehphasen je Bild (C4m); fehlt eines, null - dann gleitet die Figur wie bisher
        var frames = new Texture2D[Gait.WALK_FRAMES];
        for (int i = 0; i < frames.Length; i++)
        {
            frames[i] = LoadOptional(asset + "_lauf" + (i + 1) + colour);
            if (frames[i] == null)
                return null;
        }
        return frames;
    }

    /// <summary>
    /// Die Gehphasen zum Dorfbewohner-Standbild stand aus seinem Ordner folder (C4m):
    /// LoadWalk(folder + "dorfbewohner", colour), oder null, wenn stand null ist oder eine Phase
    /// fehlt; dann gleitet die Figur wie bisher. Gehphasen eines anderen Zeitalters passen
    /// nicht zur Kleidung und werden deshalb nicht genommen.
    /// </summary>
    private Texture2D[] VillagerWalkCycle(Texture2D stand, string folder, string colour)
        => stand != null ? LoadWalk(folder + "dorfbewohner", colour) : null;

    /// <summary>Das Bild asset im Ordner des Zeitalters age: aus Gebaeude/haus wird Gebaeude/feudal/haus.</summary>
    private static string AgeAsset(string asset, int age)
        => asset.Replace("Gebaeude/", "Gebaeude/" + AgeFolders[age] + "/");

    /// <summary>
    /// Erzeugt prozedurale Pixel-Art-Texturen für alle Kacheltypen + Wasserframes.
    /// Ruft sich in LoadContent, nachdem graphicsDevice verfügbar ist.
    /// </summary>
    private void BuildAoETextures()
    {
        var gd = graphicsDevice;
        px = new Texture2D(gd, 1, 1);
        px.SetData(new[] { Color.White });

        tileTex[TileType.Grassland] = BuildGrassTexture(gd);
        tileTex[TileType.Sand] = BuildSandTexture(gd);
        tileTex[TileType.Rock] = BuildRockTexture(gd);
        // Wald: dunkler Boden als Kachel, die Baumkronen zeichnet DrawCrowns als
        // eigene Figuren darüber – nur so dürfen sie über Kachelgrenzen ragen
        tileTex[TileType.Forest] = BuildForestFloorTexture(gd);
        crownTex = new Texture2D[CROWN_VARIANTS];
        for (int v = 0; v < CROWN_VARIANTS; v++)
            crownTex[v] = BuildCrownTexture(gd, v);
        tileTex[TileType.Mountain] = BuildMountainTexture(gd);
        tileTex[TileType.GoldMine] = BuildGoldTexture(gd);
        tileTex[TileType.Snow] = BuildSandTexture(gd); // Snow ≈ Sand-Optik

        // Wasser in mehreren Varianten zu je vier Frames (Animation)
        waterTex = new Texture2D[WATER_VARIANTS, WATER_FRAMES];
        for (int v = 0; v < WATER_VARIANTS; v++)
            for (int f = 0; f < WATER_FRAMES; f++)
                waterTex[v, f] = BuildWaterTexture(gd, f, v);
        tileTex[TileType.Water] = waterTex[0, 0];
        tileTex[TileType.Base] = BuildGrassTexture(gd); // Startzone = Gras
        tileTex[TileType.Wall] = BuildRockTexture(gd);

        // Einheiten-Sprites (24x24). Basisfarbe blau; Spieler 2 wird beim Zeichnen rot getönt.
        var unitBase = new Color(70, 110, 190);
        unitTex[UnitType.Villager] = BuildVillagerTexture(gd, unitBase);
        unitTex[UnitType.SpearMan] = BuildSpearManTexture(gd, unitBase);
        unitTex[UnitType.Archer] = BuildArcherTexture(gd, unitBase);
        unitTex[UnitType.Cavalry] = BuildCavalryTexture(gd, unitBase);
    }

    private Texture2D BuildGrassTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        b.FillRect(0, 0, 32, 32, new Color(76, 141, 48));
        b.Noise(new Color(76, 141, 48), 10, _texRng, 0.6f);
        // Einzelne helle Grashalme
        for (int i = 0; i < 14; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            b.Set(x, y, new Color(100, 170, 60));
            if (_texRng.NextDouble() < 0.4) b.Set(x, y - 1, new Color(90, 155, 52));
        }
        // Einzelne dunklere Flecken (Erde)
        for (int i = 0; i < 5; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            b.Set(x, y, new Color(60, 110, 40));
            b.Set(x + 1, y, new Color(65, 118, 44));
        }
        return b.Build(gd);
    }

    /// <summary>
    /// Das Wegbild zur Weg-Stufe level (C12/C16): 1 Pflasterstraße aus Stein und Zement
    /// (Feudalzeit), 2 Erde, Schlamm und Kies (Ritterzeit), 3 verdichteter Schotter
    /// (Imperialzeit). DrawRoads legt es auf alle Wege.
    /// VERTRAG: level &lt; 1: null. Sonst zuerst EnsureRoadTextures() (fehlende Bilder
    /// zeichnet das Spiel prozedural), dann level 2 → _road2Tex, level 3 und höher →
    /// _road3Tex, sonst _road1Tex.
    /// </summary>
    private Texture2D RoadTextureFor(int level)
    {
        // In der Dunklen Zeit (Stufe 0) gibt es noch keine Wege
        if (level < 1)
            return null;
        // Fehlende Bilder zeichnet das Spiel prozedural
        EnsureRoadTextures();
        return level switch
        {
            2 => _road2Tex,
            _ => level >= 3 ? _road3Tex : _road1Tex,
        };
    }

    /// <summary>
    /// Weg-Stufenbilder (C12): Feldweg, befestigter Weg, gepflasterter Weg —
    /// kachelbare Bilder. Fehlt ein Bild, zeichnet das Spiel es prozedural
    /// (wie Gras).
    /// </summary>
    private void EnsureRoadTextures()
    {
        var gd = ScreenManager.Game.GraphicsDevice;
        if (_road1Tex == null)
            _road1Tex = BuildRoadTexture(gd, 1);
        if (_road2Tex == null)
            _road2Tex = BuildRoadTexture(gd, 2);
        if (_road3Tex == null)
            _road3Tex = BuildRoadTexture(gd, 3);
    }

    /// <summary>
    /// Ersatzbild der Weg-Stufe stufe (C16), wenn ihr Wegbild fehlt - 32×32, kachelbar,
    /// in der Reihenfolge der Zeitalter: 1 Pflasterstraße (Feudalzeit), 2 Erde mit Schlamm
    /// und Kies (Ritterzeit), 3 verdichteter Schotter (Imperialzeit). Der Bodenshader legt es
    /// einmal je Kachel; ein Rand um das Bild zeichnete dort ein Gitter.
    /// VERTRAG: b = new TextureBuilder(32, 32), am Ende return b.Build(gd).
    /// - stufe == 1: Zement new Color(176, 174, 166) als Fläche (FillRect 0, 0, 32, 32), darauf
    ///   4 × 4 Steine wie bisher beim Pflaster (Reihe ry, Spalte rx, jede zweite Reihe um 4 versetzt,
    ///   7 × 7 Pixel, hell new Color(188, 186, 180) oder dunkler new Color(152, 152, 148) mit
    ///   derselben Regel wie bisher), danach b.Noise(new Color(150, 150, 148), 8, _texRng, 0.3f).
    /// - sonst Grund, hell und dunkel: stufe 2 new Color(128, 106, 70), new Color(150, 126, 88),
    ///   new Color(92, 74, 50); stufe 3 new Color(150, 146, 136), new Color(184, 180, 170),
    ///   new Color(112, 108, 100). FillRect mit dem Grund, b.Noise(grund, 10, _texRng, 0.5f), dann
    ///   Steinchen wie bisher (Zufallslage, zu 55 % hell, zu 50 % ein zweites Pixel rechts davon,
    ///   (x + 1) % 32) - stufe 2: 20, stufe 3: 60 Stück.
    /// - KEIN Rahmen (die bisherige kante-Schleife entfällt).
    /// </summary>
    private Texture2D BuildRoadTexture(GraphicsDevice gd, int stufe)
    {
        var b = new TextureBuilder(32, 32);
        if (stufe == 1)
        {
            // Pflasterstraße: Zement als Fläche, darauf 4 × 4 Steine
            b.FillRect(0, 0, 32, 32, new Color(176, 174, 166));
            for (int ry = 0; ry < 4; ry++)
                for (int rx = 0; rx < 4; rx++)
                {
                    int ox = (ry % 2) * 4;
                    int px = (rx * 8 + ox) % 32, py = ry * 8;
                    bool koppelHell = (rx + ry) % 2 == 0 || _texRng.NextDouble() < 0.35;
                    b.FillRect(px, py, 7, 7, koppelHell ? new Color(188, 186, 180) : new Color(152, 152, 148));
                }
            b.Noise(new Color(150, 150, 148), 8, _texRng, 0.3f);
            return b.Build(gd);
        }
        // Erde mit Schlamm und Kies (Ritterzeit) bzw. verdichteter Schotter (Imperialzeit)
        var grund = stufe == 2 ? new Color(128, 106, 70) : new Color(150, 146, 136);
        var hell = stufe == 2 ? new Color(150, 126, 88) : new Color(184, 180, 170);
        var dunk = stufe == 2 ? new Color(92, 74, 50) : new Color(112, 108, 100);
        b.FillRect(0, 0, 32, 32, grund);
        b.Noise(grund, 10, _texRng, 0.5f);
        int anzahl = stufe == 2 ? 20 : 60;
        for (int i = 0; i < anzahl; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            bool h = _texRng.NextDouble() < 0.55;
            b.Set(x, y, h ? hell : dunk);
            if (_texRng.NextDouble() < 0.5)
                b.Set((x + 1) % 32, y, h ? hell : dunk);
        }
        return b.Build(gd);
    }

    private Texture2D BuildSandTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        b.FillRect(0, 0, 32, 32, new Color(210, 190, 130));
        b.Noise(new Color(210, 190, 130), 8, _texRng, 0.7f);
        // Kleine Kieselsteine
        for (int i = 0; i < 8; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            b.Set(x, y, new Color(180, 160, 110));
        }
        return b.Build(gd);
    }

    private Texture2D BuildRockTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        b.FillRect(0, 0, 32, 32, new Color(130, 130, 125));
        b.Noise(new Color(130, 130, 125), 15, _texRng, 0.5f);
        // Felsbrocken
        for (int i = 0; i < 4; i++)
        {
            int x = _texRng.Next(28) + 2, y = _texRng.Next(28) + 2;
            b.FillCircle(x, y, _texRng.Next(2, 4), new Color(100, 100, 95));
            b.FillCircle(x - 1, y - 1, 1, new Color(150, 150, 140));
        }
        return b.Build(gd);
    }

    /// <summary>
    /// Wasser mit sanftem Kräuseln aus zwei überlagerten Wellen und kurzen
    /// Glanzlichtern, die je Variante woanders liegen. Der Grund ist in allen
    /// Frames gleich, damit nichts flimmert; beide Wellen schließen an allen
    /// Kachelrändern nahtlos an und laufen je Frame eine Viertelperiode weiter.
    /// </summary>
    private Texture2D BuildWaterTexture(GraphicsDevice gd, int frame, int variant)
    {
        var b = new TextureBuilder(32, 32);
        var deep = new Color(46, 96, 158);
        b.FillRect(0, 0, 32, 32, deep);
        b.Noise(deep, 4, new Random(99), 0.5f);

        var band = new Color(56, 110, 172);
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                double a = 2 * Math.PI * (x + 2 * y) / 32.0 + frame * Math.PI / 2;
                double c = 2 * Math.PI * (3 * x - y) / 32.0 - frame * Math.PI / 2;
                if (Math.Sin(a) + 0.7 * Math.Sin(c) > 1.1)
                    b.Set(x, y, band);
            }
        }

        var glint = new Color(150, 195, 235);
        var rng = new Random(7 + variant * 13);
        for (int i = 0; i < 4; i++)
        {
            int gx = (rng.Next(32) + frame * 2) % 32, gy = rng.Next(32);
            b.FillRect(gx, gy, 2 + rng.Next(2), 1, glint);
        }
        return b.Build(gd);
    }

    /// <summary>
    /// Waldboden: dunkel und leicht verrauscht. Die Bäume stehen nicht in der
    /// Kacheltextur – eine Textur kann nicht über ihren Rand hinaus zeichnen,
    /// und abgeschnittene Kronen zeigten das Kachelraster.
    /// </summary>
    private Texture2D BuildForestFloorTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        b.FillRect(0, 0, 32, 32, new Color(38, 72, 30));
        b.Noise(new Color(38, 72, 30), 8, new Random(4711), 0.7f);
        return b.Build(gd);
    }

    /// <summary>
    /// Eine Baumkrone mit durchsichtigem Grund: Schatten nach rechts unten,
    /// Blattbüschel am Rand und Licht von links oben.
    /// </summary>
    private Texture2D BuildCrownTexture(GraphicsDevice gd, int variant)
    {
        var rng = new Random(815 + variant * 31);
        var b = new TextureBuilder(CROWN_SIZE, CROWN_SIZE);
        int m = CROWN_SIZE / 2;
        b.FillCircle(m + 2, m + 3, 10, new Color(24, 56, 22));
        b.FillCircle(m, m, 10, new Color(40, 98, 34));
        for (int i = 0; i < 6; i++)
            b.FillCircle(m + rng.Next(-7, 8), m + rng.Next(-7, 8), rng.Next(3, 5), new Color(50, 114, 40));
        b.FillCircle(m - 3, m - 4, 4, new Color(78, 140, 52));
        b.Set(m - 5, m - 6, new Color(110, 170, 70));
        return b.Build(gd);
    }

    private Texture2D BuildMountainTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        b.FillRect(0, 0, 32, 32, new Color(130, 125, 120));
        b.Noise(new Color(130, 125, 120), 12, _texRng, 0.6f);

        // Bergkamm: diagonale Felsen
        for (int i = 0; i < 6; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            int sz = _texRng.Next(2, 5);
            b.FillRect(x, y, sz, sz, new Color(110, 105, 100));
            b.Set(x + 1, y, new Color(140, 135, 128)); // Lichtkante
            b.Set(x, y + sz - 1, new Color(80, 78, 72)); // Schattenkante
        }
        // Steinbruch-Spuren (dunkle Punkte)
        for (int i = 0; i < 8; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            b.Set(x, y, new Color(95, 92, 88));
        }
        return b.Build(gd);
    }

    private Texture2D BuildGoldTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        // Brauner Untergrund
        b.FillRect(0, 0, 32, 32, new Color(140, 110, 70));
        b.Noise(new Color(140, 110, 70), 10, _texRng, 0.5f);

        // Goldklumpen
        for (int i = 0; i < 8; i++)
        {
            int x = _texRng.Next(28) + 2, y = _texRng.Next(28) + 2;
            int sz = _texRng.Next(1, 3);
            b.FillRect(x, y, sz, sz, new Color(255, 200, 50));
            if (sz > 1) b.Set(x, y, new Color(255, 230, 120)); // Glanz
        }
        // Fels um die Adern
        for (int i = 0; i < 5; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            b.FillCircle(x, y, _texRng.Next(1, 3), new Color(100, 80, 55));
        }
        return b.Build(gd);
    }

    private Texture2D BuildBerryTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        // Durchsichtiger Grund: darunter liegt das Gras der Karte

        // Büsch: grüner Haufen mit roten Beeren
        int cx = 16, cy = 18;
        b.FillCircle(cx, cy, 8, new Color(50, 110, 40));
        b.FillCircle(cx - 2, cy - 2, 5, new Color(60, 125, 48));
        b.FillCircle(cx + 3, cy + 2, 4, new Color(45, 100, 36));

        // Beeren (kleine rote Punkte)
        for (int i = 0; i < 10; i++)
        {
            int angle = _texRng.Next(360);
            int dist = _texRng.Next(0, 6);
            int x = cx + (int)(Math.Cos(angle * Math.PI / 180) * dist);
            int y = cy + (int)(Math.Sin(angle * Math.PI / 180) * dist);
            b.Set(x, y, new Color(200, 40, 40));
            b.Set(x + 1, y, new Color(180, 30, 30));
        }
        // Glanzpunkt
        b.Set(cx - 1, cy - 3, new Color(255, 100, 100));
        return b.Build(gd);
    }

    private Texture2D BuildSheepTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        var wolle = new Color(238, 236, 228);
        var wolleUnten = new Color(212, 210, 200);
        var dunkel = new Color(92, 78, 68);
        var bein = new Color(70, 58, 52);
        var schnauze = new Color(76, 62, 54);

        // Weicher Schatten auf dem Gras (zweireihig, in der Mitte breiter)
        for (int x = 9; x <= 23; x++)
            b.Set(x, 25, new Color(56, 106, 38, 110));
        for (int x = 11; x <= 21; x++)
            b.Set(x, 26, new Color(56, 106, 38, 60));

        // Vier schmale Beine
        foreach (var lx in new[] { 11, 13, 19, 21 })
            for (int y = 19; y <= 24; y++)
                b.Set(lx, y, bein);

        // Wollkörper aus überlappenden Kreisen - fluffig statt kastig
        b.FillCircle(13, 15, 4, wolle);
        b.FillCircle(17, 14, 5, wolle);
        b.FillCircle(21, 15, 4, wolle);
        b.FillCircle(15, 17, 3, wolle);
        b.FillCircle(19, 17, 3, wolle);
        b.FillCircle(17, 17, 4, wolle);

        // Unterkante etwas dunkler, damit die Wolle Tiefe bekommt
        for (int x = 10; x <= 24; x++) b.Set(x, 19, wolleUnten);
        for (int x = 13; x <= 21; x++) b.Set(x, 20, wolleUnten);

        // Kopf nach rechts, Schnauze schräg nach unten, Ohr und Auge
        b.FillCircle(25, 16, 3, dunkel);
        b.FillRect(26, 17, 3, 2, schnauze);
        b.Set(24, 13, dunkel);            // Ohr
        b.Set(25, 15, new Color(35, 30, 28)); // Auge
        return b.Build(gd);
    }

    private Texture2D BuildDeerTexture(GraphicsDevice gd)
    {
        // Rothirsch: rostbrauner Körper, helle Färbung auf dem Bauch, ein
        // Paar geweihte Antler, schlankes Profil mit Schwanz.
        var b = new TextureBuilder(32, 32);
        var felle = new Color(150, 99, 62);
        var felleHell = new Color(188, 146, 105);
        var bein = new Color(92, 62, 40);
        var antler = new Color(122, 92, 58);
        var weisse = new Color(230, 220, 205);

        // Weicher Schatten auf dem Gras (zweireihig, in der Mitte breiter)
        for (int x = 8; x <= 24; x++)
            b.Set(x, 25, new Color(56, 106, 38, 110));
        for (int x = 10; x <= 22; x++)
            b.Set(x, 26, new Color(56, 106, 38, 60));

        // Vier lange, schlanke Beine
        foreach (var lx in new[] { 10, 12, 19, 21 })
            for (int y = 19; y <= 24; y++)
                b.Set(lx, y, bein);

        // Körper (dünner als ein Schaf, in der Mitte leicht gesenkt)
        b.FillCircle(12, 14, 4, felle);
        b.FillCircle(16, 13, 5, felle);
        b.FillCircle(20, 14, 4, felle);
        b.FillCircle(14, 16, 3, felle);
        b.FillCircle(18, 16, 3, felle);

        // Helle Färbung auf Bauch und Hinterbein (Rothirsch)
        b.FillCircle(16, 17, 3, felleHell);
        b.FillCircle(20, 16, 2, felleHell);

        // Kopf schräg nach rechts unten; Schnauze etwas abgemager
        b.FillCircle(25, 15, 3, felle);
        b.FillRect(27, 16, 2, 2, new Color(88, 56, 36));   // dunkle Schnauze
        b.Set(26, 14, new Color(30, 22, 18));               // Auge

        // Geweihte Antler: ein Paar mit zwei Asteln (einfach, aber erkennbar)
        // Stange rechts
        for (int y = 8; y <= 14; y++)
            b.Set(24, y, antler);
        // Astel oben rechts
        b.Set(25, 10, antler);
        b.Set(26, 9, antler);
        b.Set(27, 9, antler);
        // Astel oben links
        b.Set(23, 10, antler);
        // Spitze
        b.Set(24, 7, antler);

        // Schwanz: kleiner weißer Fleck (Kennzeichen der Rothirsche)
        b.Set(23, 17, weisse);
        b.Set(24, 17, weisse);
        b.Set(23, 18, weisse);
        return b.Build(gd);
    }

    private Texture2D BuildFishTexture(GraphicsDevice gd)
    {
        // Durchsichtiger Grund: der Schwarm liegt über dem animierten Wasser.
        // Nur deckende Farben – halbdurchsichtige hellen bei vormultipliziertem
        // Alpha auf.
        var b = new TextureBuilder(32, 32);
        var body = new Color(175, 195, 205);
        var back = new Color(85, 105, 125);
        var eye = new Color(20, 20, 30);

        // Drei kleine Fische, schräg versetzt
        foreach (var (fx, fy) in new[] { (6, 9), (17, 15), (8, 21) })
        {
            b.FillRect(fx, fy, 7, 3, body);       // Körper
            b.FillRect(fx + 1, fy, 5, 1, back);   // Rücken
            b.Set(fx + 5, fy + 1, eye);           // Auge
            b.Set(fx - 1, fy, body);              // Schwanzflosse oben
            b.Set(fx - 1, fy + 2, body);          // Schwanzflosse unten
        }

        // Kringel an der Oberfläche über dem Schwarm
        for (int x = 20; x < 27; x++)
            b.Set(x, 6, new Color(200, 225, 240));
        return b.Build(gd);
    }

    /// <summary>
    /// Getreidefeld: ein dunklerer Erdfleck mit mehreren senkrechten
    /// Getreidehalmen in Goldgelb. Wird bei voller Ernte hell, bei leerer
    /// Kachel (RegrowCrop) dunkel — die Geometrie bleibt, nur die Farbe wechselt.
    /// </summary>
    private Texture2D BuildFarmTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        // Gras/Erde-Grund (dunkler als Wiese, heller als ein gepflügtes Feld)
        b.FillRect(0, 0, 32, 32, new Color(110, 85, 50));
        b.Noise(new Color(110, 85, 50), 6, _texRng, 0.3f);
        // Getreidehalme: 4–5 senkrechte, mit Ähren an der Spitze
        var stalk = new Color(170, 145, 65);
        var head = new Color(210, 185, 85);
        int[] xs = { 6, 11, 16, 21, 27 };
        foreach (int sx in xs)
        {
            b.FillRect(sx, 12, 2, 16, stalk);
            b.FillRect(sx - 1, 10, 4, 3, head);
            b.FillRect(sx, 9, 2, 2, new Color(230, 215, 115));
        }
        // Erdfurchen zwischen den Halmen
        for (int x = 2; x < 30; x++)
            if ((x + 1) % 5 == 0) b.Set(x, 26, new Color(70, 55, 30));
        return b.Build(gd);
    }

    /// <summary>
    /// Screen-Eingaben: ESC öffnet das Pausenmenü.
    /// </summary>
    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        if (inputState.IsPauseGame(ControllingPlayer))
        {
            // Nicht ExitScreen(): LoadingScreen.Load hat beim Spielstart alle
            // vorherigen Screens beendet, das Hauptmenü existiert also nicht
            // mehr. Ein Schließen hinterließe einen leeren Stack — schwarzes
            // Bild ohne Rückweg. Das Pausenmenü bietet Fortsetzen und einen
            // sauberen Rückweg ins Hauptmenü.
            ScreenManager.AddScreen(new PauseScreen(), ControllingPlayer);
        }
    }
    private Texture2D BuildVillagerTexture(GraphicsDevice gd, Color playerColor)
    {
        var b = new TextureBuilder(24, 24);
        // Figur (10x16 Pixel): horizontal zentriert (x=7..17)
        int x = 7, y = 4;

        // Hautfarbe
        Color skinColor = new Color(225, 190, 150);
        Color outlineColor = new Color(40, 30, 25);

        // Kopf (eine kleine Halbkugel)
        b.FillCircle(x + 4, y + 1, 3, skinColor);
        b.OutlineRect(x + 1, y, 8, 3, outlineColor);

        // Körper (Kappe und Tunika)
        // Kappe (braun)
        b.FillRect(x, y + 4, 10, 2, new Color(139, 69, 19));
        b.OutlineRect(x, y + 4, 10, 2, outlineColor);

        // Tunika in Spielerfarbe
        b.FillRect(x + 1, y + 6, 8, 10, playerColor);
        b.OutlineRect(x + 1, y + 6, 8, 10, outlineColor);

        // Arme (klein, ausgerichtet mit Körper)
        b.FillRect(x - 1, y + 8, 2, 4, playerColor);
        b.FillRect(x + 9, y + 8, 2, 4, playerColor);
        b.OutlineRect(x - 1, y + 8, 2, 4, outlineColor);
        b.OutlineRect(x + 9, y + 8, 2, 4, outlineColor);

        // eine kleine Axt in der rechten Hand
        b.FillRect(x + 10, y + 10, 1, 3, new Color(150, 150, 150)); // Stock
        b.FillRect(x + 11, y + 10, 1, 2, new Color(100, 100, 100)); // Axtkopf

        // Beine (in der Mitte)
        b.FillRect(x + 3, y + 16, 2, 2, skinColor);
        b.FillRect(x + 6, y + 16, 2, 2, skinColor);

        // Schatten unter dem Fuß
        b.FillCircle(x + 4, y + 18, 3, new Color(0, 0, 0, 70));
        b.FillCircle(x + 7, y + 18, 3, new Color(0, 0, 0, 70));

        return b.Build(gd);
    }

    private Texture2D BuildSpearManTexture(GraphicsDevice gd, Color playerColor)
    {
        var b = new TextureBuilder(24, 24);
        // Figur (10x16 Pixel): horizontal zentriert (x=7..17)
        int x = 7, y = 4;

        // Hautfarbe
        Color skinColor = new Color(225, 190, 150);
        Color outlineColor = new Color(40, 30, 25);

        // Helm (Grau)
        b.FillRect(x + 2, y, 6, 2, new Color(150, 150, 160));
        b.OutlineRect(x + 2, y, 6, 2, outlineColor);
        b.FillCircle(x + 4, y + 1, 3, new Color(150, 150, 160));

        // Körper
        b.FillRect(x + 1, y + 4, 8, 10, playerColor); // Tunika in Spielerfarbe
        b.OutlineRect(x + 1, y + 4, 8, 10, outlineColor);

        // Arme (ausgerichtet mit Körper)
        b.FillRect(x - 1, y + 6, 2, 4, playerColor);
        b.FillRect(x + 9, y + 6, 2, 4, playerColor);
        b.OutlineRect(x - 1, y + 6, 2, 4, outlineColor);
        b.OutlineRect(x + 9, y + 6, 2, 4, outlineColor);

        // Speer auf der rechten Seite (1px breit, von 2 bis 21)
        b.FillRect(x + 10, y + 2, 1, 19, new Color(150, 150, 150)); // Speer-Schaft
        b.FillRect(x + 10, y + 1, 1, 1, new Color(200, 200, 200)); // Spitze

        // Beine (in der Mitte)
        b.FillRect(x + 3, y + 14, 2, 2, skinColor);
        b.FillRect(x + 6, y + 14, 2, 2, skinColor);

        // Schatten unter dem Fuß
        b.FillCircle(x + 4, y + 16, 3, new Color(0, 0, 0, 70));
        b.FillCircle(x + 7, y + 16, 3, new Color(0, 0, 0, 70));

        return b.Build(gd);
    }


    /// <summary>
    /// Schwenkt die Kamera per Pfeiltasten und Kantenscrollen (Mauszeiger am
    /// Fensterrand). Die Richtung wird in Bildschirmkoordinaten bestimmt und
    /// bildratenunabhängig über dt umgesetzt; die Division durch cameraZoom
    /// hält die Schwenkgeschwindigkeit auf dem Bildschirm zoomunabhängig.
    /// </summary>
    private void PanCamera(KeyboardState keyboard, MouseState mouse, float dt)
    {
        var dir = Vector2.Zero;

        // Pfeiltasten: Richtung, in die der Ausschnitt wandern soll
        if (keyboard.IsKeyDown(Keys.Left))
            dir.X -= 1;
        if (keyboard.IsKeyDown(Keys.Right))
            dir.X += 1;
        if (keyboard.IsKeyDown(Keys.Up))
            dir.Y -= 1;
        if (keyboard.IsKeyDown(Keys.Down))
            dir.Y += 1;

        // Kantenscrollen: nur wenn der Zeiger im Fenster liegt und keine
        // Auswahl aufgezogen wird oder die Karte gezogen
        bool mouseInWindow = mouse.X >= 0 && mouse.X < screenBounds.Width
                          && mouse.Y >= 0 && mouse.Y < screenBounds.Height;
        if (mouseInWindow && !selectionStart.HasValue && !dragStart.HasValue)
        {
            if (mouse.X < EDGE_SCROLL_MARGIN)
                dir.X -= 1;
            if (mouse.X >= screenBounds.Width - EDGE_SCROLL_MARGIN)
                dir.X += 1;
            if (mouse.Y < EDGE_SCROLL_MARGIN)
                dir.Y -= 1;
            if (mouse.Y >= screenBounds.Height - EDGE_SCROLL_MARGIN)
                dir.Y += 1;
        }

        if (dir != Vector2.Zero)
        {
            dir.Normalize(); // diagonal nicht schneller
            cameraPosition -= dir * _cameraPanSpeed * dt / cameraZoom;
        }
    }

    /// <summary>
    /// Eingabe eines Bildes. Ohne Angabe liest die Methode Tastatur und Maus
    /// selbst; tools/spielablauf übergibt beide, um Klicks nachzustellen.
    /// </summary>
    private void HandleRtsInput(GameTime gameTime, KeyboardState? keyboardInput = null,
                                MouseState? mouseInput = null)
    {
        var keyboard = keyboardInput ?? Keyboard.GetState();
        var mouse = mouseInput ?? Mouse.GetState();

        // Kamera schwenken: Pfeiltasten und Bildrand
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        PanCamera(keyboard, mouse, dt);

        // Zoom
        if (keyboard.IsKeyDown(Keys.OemPlus))
            cameraZoom = Math.Min(cameraZoom + 0.1f, MaxZoom);
        if (keyboard.IsKeyDown(Keys.OemMinus))
            cameraZoom = Math.Max(cameraZoom - 0.1f, MinZoom);

        // Zoom mit dem Mausrad — auf den Cursor zu, nicht auf die Bildmitte.
        // Der Weltpunkt unter dem Zeiger bleibt dabei an Ort und Stelle, so
        // wie man es von Karten kennt.
        if (!scrollInitialised)
        {
            previousScrollWheel = mouse.ScrollWheelValue;
            scrollInitialised = true;
        }

        int wheelDelta = mouse.ScrollWheelValue - previousScrollWheel;
        previousScrollWheel = mouse.ScrollWheelValue;

        if (wheelDelta != 0)
            ZoomAt(new Vector2(mouse.X, mouse.Y), wheelDelta > 0 ? ZOOM_STEP : 1f / ZOOM_STEP);

        // Nach einer Änderung der Fenstergröße können die Grenzen enger sein
        cameraZoom = MathHelper.Clamp(cameraZoom, MinZoom, MaxZoom);

        // Egal ob per Tastatur geschwenkt, per Tastatur oder Mausrad gezoomt:
        // danach darf der Ausschnitt nicht über den Kartenrand hinausragen.
        ClampCamera();

        if (keyboard.IsKeyDown(Keys.OemPeriod) && previousKeyboard.IsKeyUp(Keys.OemPeriod))
            SelectNextIdleVillager();

        // Q: Einheit im ausgewählten Gebäude ausbilden, einmal je Tastendruck.
        // Die Taste gehört dem ausgewählten Gebäude (Products); ist keines
        // ausgewählt, bildet Q wie bisher im Stadtzentrum den Dorfbewohner aus.
        foreach (var entry in Products)
        {
            if (!keyboard.IsKeyDown(entry.Key) || !previousKeyboard.IsKeyUp(entry.Key))
                continue;
            if (selectedBuilding != null && selectedBuilding.Core.BuildingType == entry.Building)
                Train(selectedBuilding, entry.Unit);
        }
        if (keyboard.IsKeyDown(Keys.Q) && previousKeyboard.IsKeyUp(Keys.Q) && selectedBuilding == null)
            TrainVillager();

        // Forschungen (P2): wie die Products darüber, aber nur mit ausgewähltem
        // Gebäude, das die Forschung trägt (TechRules.BuildingOf)
        foreach (var (tech, key) in Researches)
        {
            if (!keyboard.IsKeyDown(key) || !previousKeyboard.IsKeyUp(key))
                continue;
            if (selectedBuilding != null && selectedBuilding.Core.BuildingType == TechRules.BuildingOf(tech))
                Research(selectedBuilding, tech);
        }

        // Markt (F8): mit ausgewähltem Markt kaufen Q, W, E je 100 Nahrung, Holz, Stein,
        // Y, X, C verkaufen sie; mit Shift TRADE_BATCH Lose auf einmal
        if (selectedBuilding is { Core.BuildingType: BuildingType.Market })
        {
            int lots = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift) ? TRADE_BATCH : 1;
            foreach (var (good, buyKey, sellKey) in MarketKeys)
            {
                if (keyboard.IsKeyDown(buyKey) && previousKeyboard.IsKeyUp(buyKey))
                    TradeAtMarket(selectedBuilding, good, true, lots);
                if (keyboard.IsKeyDown(sellKey) && previousKeyboard.IsKeyUp(sellKey))
                    TradeAtMarket(selectedBuilding, good, false, lots);
            }
        }

        // Auswahl-Filter: D1-D9 und D0 wählen in einer gemischten Auswahl die
        // entsprechende Einheitenart. Dieselbe Reihenfolge und derselbe Tastenkürzel
        // steht auf den Filter-Tasten in der unteren Leiste.
        var selectedTypes = selectedUnits.Select(u => u.Type).Distinct()
            .OrderBy(t => (int)t).Take(FilterKeys.Length).ToList();
        if (selectedTypes.Count >= 2)
            for (int i = 0; i < selectedTypes.Count; i++)
            {
                var key = FilterKeys[i];
                if (keyboard.IsKeyDown(key) && previousKeyboard.IsKeyUp(key))
                    SelectOnlyType(selectedTypes[i]);
            }

        // A: Aufstieg ins nächste Zeitalter, ebenfalls im Stadtzentrum
        if (keyboard.IsKeyDown(Keys.A) && previousKeyboard.IsKeyUp(Keys.A))
            AdvanceAge();

        // F15: S baut aufgestellte Triboks der Auswahl ab und aufgebaute auf —
        // nur wenn überhaupt ein Tribok ausgewählt ist, sonst gehört S wie bisher
        // dem Baumenü (Schießstand).
        if (keyboard.IsKeyDown(Keys.S) && previousKeyboard.IsKeyUp(Keys.S)
            && selectedBuilding == null && TryToggleSiegeDeploy())
        { }

        // Baumenü: H Haus, M Mühle, F Holzfällerlager, B Bergbaulager, G Farm,
        // ab der Feudalzeit T Wachturm. Die Gebäude der zweiten Reihe ebenso,
        // je mit dem Buchstaben ihrer Taste (BuildMenu).
        // Dieselbe Taste noch einmal schaltet den Setzmodus aus; identisch
        // erledigen die quadratischen Befehlstasten in der unteren Leiste.
        // Solange ein Gebäude ausgewählt ist, gehören die Buchstaben seinen
        // Ausbildungstasten (Products) - die Bautasten schalten keinen Setzmodus ein
        if (selectedBuilding == null)
        {
            foreach (var entry in BuildMenu)
            {
                if (!keyboard.IsKeyDown(entry.Key) || !previousKeyboard.IsKeyUp(entry.Key))
                    continue;
                TogglePlacing(entry.Type);
            }
        }

        // Maus: rechts markieren (Klick oder Rahmen), links gedrückt halten und
        // ziehen verschiebt die Karte, ein kurzer Linksklick ist ein Befehl.
        // ScreenToWorld ist die Umkehrung von WorldToScreen (pos / zoom - kamera).
        var mousePos = new Vector2(mouse.X, mouse.Y);
        var mouseGridPos = WorldToGrid(ScreenToWorld(mousePos));
        mouseGridCell = mouseGridPos;

        // C17: Was der Linksklick unter dem Zeiger täte - dieselbe Prüfung, nur ohne
        // zu handeln. Die Zeichenschicht hellt das Ziel dadurch leicht auf. Über der
        // Leiste und im Setzmodus hebt der Zeiger nichts.
        _hover = placing != null || IsOverHud(mouse.Position)
            ? default
            : HoverUnder(ScreenToWorld(mousePos));

        // Beim Setzen eines Gebäudes bricht ein Rechtsklick ab, statt zu markieren
        if (placing != null && mouse.RightButton == ButtonState.Pressed
            && previousMouse.RightButton == ButtonState.Released)
        {
            placing = null;
            previousMouse = mouse;
            previousKeyboard = keyboard;
            return;
        }

        // Shift beim Loslassen: ein Klick auf ein Warteschlangen-Feld oder ein Rechtsklick
        // auf die Ausbildungstaste bricht CANCEL_BATCH Ausbildungen ab statt einer
        bool shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);

        // Rechts über der Leiste: markiert nichts; beim Loslassen über der Leiste bricht er
        // auf einer Ausbildungstaste oder einem Warteschlangen-Feld ab (HandleHudRightClick)
        if (mouse.RightButton == ButtonState.Pressed && previousMouse.RightButton == ButtonState.Released
            && IsOverHud(mouse.Position))
        {
            hudRightPressed = true;
        }
        else if (mouse.RightButton == ButtonState.Released && hudRightPressed)
        {
            hudRightPressed = false;
            if (IsOverHud(mouse.Position))
                HandleHudRightClick(mouse.Position, shift);
        }

        // Rechts: markieren
        if (mouse.RightButton == ButtonState.Pressed)
        {
            if (!selectionStart.HasValue && previousMouse.RightButton == ButtonState.Released
                && !IsOverHud(mouse.Position))
            {
                selectionStart = mousePos;
            }

            if (selectionStart.HasValue)
            {
                var minX = Math.Min(selectionStart.Value.X, mousePos.X);
                var minY = Math.Min(selectionStart.Value.Y, mousePos.Y);
                var width = Math.Abs(mousePos.X - selectionStart.Value.X);
                var height = Math.Abs(mousePos.Y - selectionStart.Value.Y);
                selectionRectangle = new Rectangle((int)minX, (int)minY, (int)width, (int)height);
            }
        }
        else if (selectionStart.HasValue)
        {
            if (selectionRectangle.Width > 5 && selectionRectangle.Height > 5)
            {
                // Rahmen: alle eigenen Einheiten darin
                var worldSelection = new Rectangle(
                    (int)(selectionRectangle.X / cameraZoom - cameraPosition.X),
                    (int)(selectionRectangle.Y / cameraZoom - cameraPosition.Y),
                    (int)(selectionRectangle.Width / cameraZoom),
                    (int)(selectionRectangle.Height / cameraZoom));
                SelectUnitsInRectangle(worldSelection);
            }
            else
            {
                // Einzelklick: die Einheit darunter – oder niemand
                SelectSingleUnit(ScreenToWorld(mousePos));
            }

            selectionStart = null;
            selectionRectangle = Rectangle.Empty;
        }

        // Links: gedrückt halten und ziehen verschiebt die Karte. Über der Leiste
        // beginnt kein Ziehen - dort merkt sich hudPressed den Druck, damit das
        // Loslassen die Taste oder die Minimap auslöst.
        if (mouse.LeftButton == ButtonState.Pressed)
        {
            if (!dragStart.HasValue && !hudPressed && previousMouse.LeftButton == ButtonState.Released)
            {
                if (IsOverHud(mouse.Position))
                {
                    hudPressed = true;
                }
                else
                {
                    dragStart = mousePos;
                    dragCameraStart = cameraPosition;
                    isDragging = false;
                }
            }

            if (dragStart.HasValue)
            {
                var offset = mousePos - dragStart.Value;
                if (!isDragging && offset.Length() > DRAG_THRESHOLD)
                    isDragging = true;

                if (isDragging)
                {
                    // Die Karte folgt dem Zeiger: WorldToScreen = (welt + kamera) * zoom
                    cameraPosition = dragCameraStart + offset / cameraZoom;
                    ClampCamera();
                }
            }
        }
        else if (hudPressed)
        {
            // Über der Leiste gedrückt und losgelassen: Taste oder Minimap. Bis
            // 2026-10-03 kam dieser Klick nie an - das Loslassen wurde nur
            // ausgewertet, wenn auf der Karte ein Ziehen begonnen hatte.
            hudPressed = false;
            if (IsOverHud(mouse.Position))
                HandleHudButtons(mouse.Position, shift);
        }
        else if (dragStart.HasValue)
        {
            // Losgelassen ohne zu ziehen: ein Klick auf die Karte
            if (!isDragging && !IsOverHud(mouse.Position))
                LeftClick(mousePos);

            dragStart = null;
            isDragging = false;
        }
        previousMouse = mouse;
        previousKeyboard = keyboard;
    }

    private bool IsOverHud(Point p)
        => p.Y < HUD_TOP_HEIGHT || p.Y >= screenBounds.Height - HUD_BOTTOM_HEIGHT || MinimapPanel().Contains(p);

    /// <summary>
    /// Die Fläche, die eine Einheit in der Welt einnimmt - so, wie DrawUnits sie zeichnet.
    /// Auswahl per Klick und per Rahmen und das Anklicken von Gegnern (EnemyUnitUnder)
    /// prüfen dagegen.
    /// VERTRAG (K5): ein Quadrat mit der Seitenlänge size = (int)(24 * Maßstab), waagrecht
    /// mittig über der Position und mit der Unterkante auf ihr - die Figur steht mit den Füßen
    /// auf der Position: new Rectangle((int)(Position.X - size / 2f), (int)(Position.Y - size),
    /// size, size). Der Maßstab ist der Scale aus SoldierSprites für unit.Type (der Späher zu
    /// Pferd 1,35), für alle anderen Einheiten 1. Bis K5 war die Fläche für alle 24 groß, und
    /// den Späher traf ein Klick auf den Kopf nicht.
    /// </summary>
    private static Rectangle UnitWorldRect(Unit unit)
    {
        // Schiffe sind etwa zwei Kacheln lang (RTSGameplayScreen.Schiffe)
        if (unit.IsShip)
            return ShipWorldRect(unit);
        // Belagerungswaffen so groß wie ihr Standbild (RTSGameplayScreen.Belagerung)
        if (IsSiegeType(unit.Type))
            return SiegeWorldRect(unit);
        // Maßstab der Figur aus SoldierSprites (der Späher zu Pferd 1,35);
        // ohne Eintrag gilt 1
        float scale = 1f;
        foreach (var (unitType, _, s) in SoldierSprites)
        {
            if (unitType == unit.Type)
            {
                scale = s;
                break;
            }
        }
        // Quadrat mit der Unterkante auf den Füßen, waagrecht mittig über ihnen
        int size = (int)(24 * scale);
        return new Rectangle((int)(unit.Position.X - size / 2f), (int)(unit.Position.Y - size), size, size);
    }

    private void SelectUnitsInRectangle(Rectangle selectionRect)
    {
        foreach (var u in units.Where(u => u.OwnerId == 0))
        {
            var unitRect = UnitWorldRect(u);

            if (selectionRect.Intersects(unitRect))
            {
                if (!selectedUnits.Contains(u))
                {
                    selectedUnits.Add(u);
                    u.IsSelected = true;
                }
            }
            else
            {
                u.IsSelected = false;
            }
        }

        // Remove units no longer in list
        selectedUnits.RemoveAll(u => !u.IsSelected);

        // Sind Einheiten ausgewählt, ist kein Gebäude ausgewählt
        if (selectedUnits.Count > 0)
            selectedBuilding = null;
    }

    private void SelectSingleUnit(Vector2 worldPos)
    {
        // Clear previous selection
        foreach (var unit in selectedUnits)
            unit.IsSelected = false;
        selectedUnits.Clear();

        var u = OwnUnitAt(worldPos);
        if (u != null)
        {
            selectedBuilding = null;
            selectedUnits.Add(u);
            u.IsSelected = true;
        }
        else
        {
            // Liegt dort keine eigene Einheit, wählt das Gebäude darunter
            // (oder mit null keins)
            SelectBuilding(BuildingUnder(worldPos));
        }
    }

    /// <summary>Höhe des Gebäudebilds in Weltpixeln - so hoch zeichnet DrawBuilding es
    /// über der Unterkante der Grundfläche; ohne Bild (tools/spielablauf) die Grundfläche.</summary>
    private float BuildingSpriteHeight(Data.Building b)
    {
        float width = b.Width * tileMap.TileSize;
        if (b.IsComplete && _buildingSprites.TryGetValue((b.Type, AgeOf(b.OwnerId), b.OwnerId), out var sprite))
            return Math.Max(b.Height * tileMap.TileSize, width * sprite.Height / sprite.Width);
        return b.Height * tileMap.TileSize;
    }

    /// <summary>
    /// Das Gebäude, das unter <paramref name="worldPos"/> gezeichnet ist, oder null.
    /// VERTRAG:
    /// - Getroffen ist ein Gebäude, wenn der Punkt waagrecht in seiner Grundfläche liegt
    ///   (b.X * TileSize bis (b.X + b.Width) * TileSize) und senkrecht zwischen der Unterkante
    ///   (b.Y + b.Height) * TileSize und BuildingSpriteHeight(b) darüber - das Bild ragt über
    ///   die Grundfläche hinaus, gezählt wird alles, was man vom Gebäude sieht.
    /// - Fremde Gebäude (OwnerId ungleich 0) nur, wenn Spieler 0 mindestens eine Kachel ihrer
    ///   Grundfläche erkundet hat (tileMap.IsTileExplored(x, y, 0)); eigene immer.
    /// - Treffen sich mehrere, gewinnt das mit der größten Unterkante (b.Y + b.Height): es
    ///   steht weiter vorn und überdeckt die anderen.
    /// </summary>
    internal Data.Building BuildingUnder(Vector2 worldPos)
    {
        int ts = tileMap.TileSize;
        Data.Building best = null;
        int bestBottom = int.MinValue;
        foreach (var b in tileMap.Buildings)
        {
            // Waagrecht in der Grundfläche, senkrecht zwischen Unterkante und
            // Bildoberkante: das Bild ragt über die Grundfläche hinaus, gezählt
            // wird alles, was man vom Gebäude sieht
            if (worldPos.X < b.X * ts || worldPos.X >= (b.X + b.Width) * ts)
                continue;
            float bottom = (b.Y + b.Height) * ts;
            if (worldPos.Y < bottom - BuildingSpriteHeight(b) || worldPos.Y >= bottom)
                continue;
            // Fremde Gebäude nur, wenn Spieler 0 mindestens eine Kachel ihrer
            // Grundfläche erkundet hat; eigene immer
            if (b.OwnerId != 0)
            {
                bool explored = false;
                for (int x = b.X; x < b.X + b.Width && !explored; x++)
                    for (int y = b.Y; y < b.Y + b.Height && !explored; y++)
                        explored = tileMap.IsTileExplored(x, y, 0);
                if (!explored)
                    continue;
            }
            // Treffen sich mehrere, gewinnt das mit der größten Unterkante: es
            // steht weiter vorn und überdeckt die anderen
            int bottomRow = b.Y + b.Height;
            if (bottomRow > bestBottom)
            {
                bestBottom = bottomRow;
                best = b;
            }
        }
        return best;
    }

    /// <summary>
    /// Wählt ein Gebäude aus, mit null keins.
    /// VERTRAG: hebt die Auswahl aller Einheiten auf (IsSelected false, selectedUnits leer),
    /// setzt selectedBuilding und beendet einen Setzmodus (placing = null).
    /// </summary>
    internal void SelectBuilding(Data.Building b)
    {
        // Gebäude und Einheiten sind nie zugleich ausgewählt
        foreach (var u in selectedUnits)
            u.IsSelected = false;
        selectedUnits.Clear();
        selectedBuilding = b;
        placing = null;
    }

    /// <summary>
    /// In einer gemischten Auswahl auf eine Einheitenart filtern: alle übrigen
    /// ausgewählten Einheiten werden abgewählt, die Einheiten dieser Art bleiben
    /// ausgewählt (SelectOnlyType hinter den Auswahl-Filter-Tasten in der Leiste).
    /// VERTRAG: selectedUnits enthält danach nur noch Einheiten der Art und
    /// IsSelected ist für alle synchron (true für die Art, false für den Rest);
    /// die Gebäudeauswahl ist bei einer Einheitenwahl ohnehin null und bleibt
    /// es; Einheiten außerhalb der Auswahl — auch derselben Art — bleiben
    /// unberührt.
    /// </summary>
    internal void SelectOnlyType(UnitType type)
    {
        foreach (var u in selectedUnits)
            if (u.Type != type)
                u.IsSelected = false;
        selectedUnits.RemoveAll(u => u.Type != type);
    }

    /// <summary>Das ausgewählte Gebäude, wenn es ein fertiges eigenes Stadtzentrum ist,
    /// sonst null - nur dann gibt es Q (Dorfbewohner) und A (Zeitalter).</summary>
    private Data.Building SelectedOwnTownCenter()
        => selectedBuilding is { OwnerId: 0, IsComplete: true } b && b.Core.BuildingType == BuildingType.TownCenter
            ? b : null;

    /// <summary>
    /// Der Status eines Gebäudes für die Leiste, solange es ausgewählt ist.
    /// VERTRAG - Teile mit drei Leerzeichen "   " getrennt (WrapHudText bricht dort um), nur
    /// Zeichen 32 bis 254 (kein Gedankenstrich, keine Pfeile):
    /// - Zuerst der Name (b.Type), bei fremden Gebäuden (OwnerId ungleich 0) mit " (Gegner)".
    /// - Dann "{b.Health}/{b.MaxHealth} LP".
    /// - Eine Baustelle (nicht IsComplete): dann noch "Bau {p} %" mit p =
    ///   (int)(b.Construction.Progress * 100), sonst nichts.
    /// - Eine Reparatur (b.Repair nicht null): dann noch "Reparatur {p} %" mit
    ///   p = (int)(b.Repair.Progress * 100), sonst nichts.
    /// - Fertig, und es ist ein Stadtzentrum, dessen Besitzer gerade aufsteigt (Ages.Target
    ///   nicht null): "Aufstieg in die {AgeRules.NameOf(Target)} {p} %" mit Ages.Progress.
    /// - Sonst, wenn das Gebäude forscht (b.Research.Current nicht null, P2):
    ///   "forscht: {TechRules.NameOf(Current)} {p} %" mit p aus b.Research.Progress, sonst nichts.
    /// - Sonst, wenn b.Training.Count > 0: steht die Ausbildung (Training.IsBlocked),
    ///   "wartet auf Platz (Häuser bauen)", sonst "bildet aus: {Name} {p} %" mit dem Namen
    ///   der ersten Einheit (CoreUnits.GermanName(Training.Units[0])) und p aus
    ///   Training.Progress; stehen weitere in der Warteschlange, dahinter
    ///   "+{Count - 1} in der Warteschlange".
    /// </summary>
    internal string BuildingStatus(Data.Building b)
    {
        // Name, bei fremden Gebäuden mit Hinweis auf den Gegner
        string text = Lang.T(b.Type) + (b.OwnerId != 0 ? Lang.T(" (Gegner)") : "");
        text += "   " + Lang.F("{0}/{1} LP", b.Health, b.MaxHealth);

        // Baustelle: Bau-Fortschritt
        if (!b.IsComplete)
        {
            text += "   " + Lang.F("Bau {0} %", (int)(b.Construction.Progress * 100));
            return text;
        }

        // Reparatur: Fortschritt der Wiederherstellung
        if (b.Repair is { } repair)
            text += "   " + Lang.F("Reparatur {0} %", (int)(repair.Progress * 100));

        // Fertiges Stadtzentrum, dessen Besitzer gerade aufsteigt
        var ages = (b.OwnerId == 0 ? player1 : player2).Ages;
        if (b.Core.BuildingType == BuildingType.TownCenter && ages.Target is { } target)
        {
            text += "   " + Lang.F("Aufstieg in die {0} {1} %", Lang.T(AgeRules.NameOf(target)), (int)(ages.Progress * 100));
            return text;
        }

        // Forscht das Gebäude gerade, zeigt die Leiste die Forschung (P2)
        if (b.Research.Current is { } tech)
        {
            text += "   " + Lang.F("forscht: {0} {1} %", Lang.T(TechRules.NameOf(tech)), (int)(b.Research.Progress * 100));
            return text;
        }

        // Ausbildung in der Warteschlange
        if (b.Training.Count > 0)
        {
            if (b.Training.IsBlocked)
            {
                text += "   " + Lang.T("wartet auf Platz (Häuser bauen)");
            }
            else
            {
                // Der Name kommt aus CoreUnits (P1: auch Miliz, Bogenschütze, Späher)
                string unitName = UnitName(b.Training.Units[0], b.OwnerId);
                text += "   " + Lang.F("bildet aus: {0} {1} %", Lang.T(unitName), (int)(b.Training.Progress * 100));
                if (b.Training.Count > 1)
                    text += "   " + Lang.F("+{0} in der Warteschlange", b.Training.Count - 1);
            }
        }

        // Fertiger Markt (F8): die Kurse, die für alle gelten - was 100 Stück kosten und bringen
        if (b.Core.BuildingType == BuildingType.Market)
        {
            var m = tileMap.Market;
            text += "   " + Lang.T("je 100 kaufen/verkaufen:");
            foreach (var good in MarketPrices.Goods)
                text += "   " + Lang.F("{0} {1}/{2} Gold", ResourceName(good), m.BuyCost(good), m.SellGain(good));
        }
        // Fertiges eigenes Kloster (F16): seine Reliquien - fremde verrät die Leiste nicht
        if (b.OwnerId == 0)
            text += RelicStatus(b);
        return text;
    }

    /// <summary>
    /// Markierung des ausgewählten Gebäudes, VOR dem Gebäudebild gezeichnet (DrawTileMap):
    /// VERTRAG: ein Rahmen in der Auswahlfarbe der Einheiten (80, 255, 80), Linienstärke
    /// Math.Max(2, (int)(2 * cameraZoom)), um die Grundfläche TileScreenRect(b.X, b.Y, b.Width,
    /// b.Height), nach außen um 3 * cameraZoom Pixel vergrößert - das Bild überdeckt, was
    /// hinter dem Gebäude liegt, vorn und an den Seiten bleibt der Rahmen sichtbar.
    /// </summary>
    private void DrawBuildingSelection(SpriteBatch spriteBatch, Data.Building b)
    {
        // Rahmen in der Auswahlfarbe der Einheiten, um die Grundfläche, nach
        // außen vergrößert: das Bild überdeckt, was hinter dem Gebäude liegt,
        // vorn und an den Seiten bleibt der Rahmen sichtbar
        var rect = TileScreenRect(b.X, b.Y, b.Width, b.Height);
        int pad = (int)(3 * cameraZoom);
        int line = Math.Max(2, (int)(2 * cameraZoom));
        var frame = new Rectangle(rect.X - pad, rect.Y - pad, rect.Width + 2 * pad, rect.Height + 2 * pad);
        var color = new Color(80, 255, 80);
        spriteBatch.Draw(px, new Rectangle(frame.X, frame.Y, frame.Width, line), color);
        spriteBatch.Draw(px, new Rectangle(frame.X, frame.Bottom - line, frame.Width, line), color);
        spriteBatch.Draw(px, new Rectangle(frame.X, frame.Y, line, frame.Height), color);
        spriteBatch.Draw(px, new Rectangle(frame.Right - line, frame.Y, line, frame.Height), color);
    }

    /// <summary>
    /// Lebensbalken über einem Gebäude, NACH allen Gebäudebildern gezeichnet.
    /// VERTRAG: wie bei den Einheiten ein dunkler Balken (20, 20, 20) und darüber der grüne
    /// Anteil b.Health / b.MaxHealth (Color.Green; unter einem Drittel Color.Red), Höhe
    /// Math.Max(4, (int)(4 * cameraZoom)), halb so breit wie die Grundfläche auf dem
    /// Bildschirm und waagrecht mittig über ihr, 6 Pixel über der Oberkante des Bilds (die
    /// Unterkante der Grundfläche minus BuildingSpriteHeight(b) * cameraZoom).
    /// </summary>
    private void DrawBuildingHealth(SpriteBatch spriteBatch, Data.Building b)
    {
        // Dunkler Balken und darüber der grüne Anteil (unter einem Drittel rot),
        // halb so breit wie die Grundfläche und waagerecht mittig über ihr,
        // 6 Pixel über der Oberkante des Bilds
        var rect = TileScreenRect(b.X, b.Y, b.Width, b.Height);
        int barHeight = Math.Max(4, (int)(4 * cameraZoom));
        int barWidth = rect.Width / 2;
        int barX = rect.X + (rect.Width - barWidth) / 2;
        int barY = rect.Bottom - (int)(BuildingSpriteHeight(b) * cameraZoom) - barHeight - 6;
        var barRect = new Rectangle(barX, barY, barWidth, barHeight);
        spriteBatch.Draw(px, barRect, new Color(20, 20, 20));
        float fraction = b.MaxHealth > 0 ? (float)b.Health / b.MaxHealth : 0f;
        int healthWidth = (int)(barWidth * fraction);
        if (healthWidth > 0)
            spriteBatch.Draw(px, new Rectangle(barX, barY, healthWidth, barHeight),
                             fraction < 1f / 3f ? Color.Red : Color.Green);
    }

    /// <summary>
    /// Die eigene Einheit, deren Figur unter <paramref name="worldPos"/> liegt,
    /// oder null. Überlappen sich zwei, gewinnt die mit der größten Position.Y
    /// (die Füße am weitesten unten = in der Tiefenschicht zuletzt gezeichnet,
    /// also vorn); bei gleicher Position.Y die spätere in units. Die Tiefenschicht
    /// zeichnet nicht mehr in der Reihenfolge von units.
    /// </summary>
    private Unit OwnUnitAt(Vector2 worldPos)
    {
        var point = new Point((int)worldPos.X, (int)worldPos.Y);
        Unit best = null;
        foreach (var u in units)
        {
            if (u.OwnerId != 0 || !UnitWorldRect(u).Contains(point))
                continue;
            if (best == null
                || u.Position.Y > best.Position.Y
                || (u.Position.Y == best.Position.Y))
                best = u;
        }
        return best;
    }

    /// <summary>Rand in Weltpixeln, um den die Trefferfläche einer feindlichen Figur beim
    /// Anklicken größer ist als UnitWorldRect - laufende Ziele trifft man sonst schwer (K5).</summary>
    private const int ENEMY_CLICK_SLACK = 4;

    /// <summary>
    /// Die feindliche Einheit, deren Figur unter <paramref name="worldPos"/> liegt, oder null (K5,
    /// Nutzer 2026-10-11: "kann ich den Gegner nur schwer auswählen - es scheint so, dass ich ihn
    /// am Fuß auswählen muss"). EnemyUnitAt sucht nur auf der Kachel unter den Füßen; die Figur
    /// ragt aber 24 Pixel nach oben und 12 zur Seite in die Nachbarkacheln.
    /// VERTRAG:
    /// - In Frage kommen die Einheiten aus units mit OwnerId ungleich 0, die nicht Dead sind und
    ///   deren Fußkachel (tileMap.WorldToGrid(u.Position)) Spieler 0 gerade sieht
    ///   (tileMap.IsTileVisible(x, y, 0)).
    /// - Getroffen ist eine, wenn UnitWorldRect(u), nach allen Seiten um ENEMY_CLICK_SLACK
    ///   vergrößert (Rectangle.Inflate), den Punkt ((int)worldPos.X, (int)worldPos.Y) enthält.
    /// - Treffen sich mehrere, gewinnt die mit der größten Position.Y (sie ist vorn gezeichnet),
    ///   bei gleicher Position.Y die spätere in units.
    /// </summary>
    internal Unit EnemyUnitUnder(Vector2 worldPos)
    {
        var point = new Point((int)worldPos.X, (int)worldPos.Y);
        Unit best = null;
        foreach (var u in units)
        {
            // Nur feindliche, lebende Einheiten, deren Fußkachel Spieler 0 sieht
            if (u.OwnerId == 0 || u.State == UnitState.Dead)
                continue;
            var cell = tileMap.WorldToGrid(u.Position);
            if (!tileMap.IsTileVisible((int)cell.X, (int)cell.Y, 0))
                continue;
            // Trefferfläche: die Figur, nach allen Seiten um ENEMY_CLICK_SLACK vergrößert
            var rect = UnitWorldRect(u);
            rect.Inflate(ENEMY_CLICK_SLACK, ENEMY_CLICK_SLACK);
            if (!rect.Contains(point))
                continue;
            // Treffen sich mehrere, gewinnt die mit der größten Position.Y
            // (vorn gezeichnet); bei gleicher Position.Y die spätere in units
            if (best == null
                || u.Position.Y > best.Position.Y
                || (u.Position.Y == best.Position.Y))
                best = u;
        }
        return best;
    }

    /// <summary>
    /// Ein kurzer Linksklick an <paramref name="screenPos"/>. Beim Setzen eines
    /// Gebäudes legt er die Baustelle an. Auf einer eigenen Einheit wählt er sie
    /// aus, statt sie wegzuschicken - vorher zog ein Klick zum Auswählen einen
    /// Bauarbeiter vom Bau ab. Ohne Auswahl wählt er das Gebäude darunter aus.
    /// VERTRAG (K5, K5b) - nur mit ausgewählten Einheiten (selectedUnits.Count größer 0):
    /// - Liegt unter dem Klick die Figur eines sichtbaren Gegners (EnemyUnitUnder(worldPos)),
    ///   greift die Auswahl ihn an: AttackUnit(selectedUnits, gegner). Geprüft gleich nach dem
    ///   Setzen eines Gebäudes, also VOR der eigenen Einheit (K5b, Nutzer 2026-10-11: "Wenn
    ///   einer meiner Leute selektiert ist und ich klicke auf den Gegner, muss dieser
    ///   angegriffen werden" - stand ein eigener Kämpfer davor, wählte der Klick bis K5b ihn
    ///   aus, und man konnte keinen zweiten zu Hilfe schicken).
    /// - Sonst, nach der eigenen Einheit und dem Gebäude ohne Auswahl: liegt unter dem Klick
    ///   ein fremdes Gebäude (BuildingUnder(worldPos) mit OwnerId ungleich 0), greift die
    ///   Auswahl es an: AttackBuilding(selectedUnits, gebäude) - auch bei einem Klick aufs
    ///   Dach, das über die Grundfläche ragt.
    /// Sonst ist er ein Befehl an die Auswahl (IssueCommand).
    /// </summary>
    private void LeftClick(Vector2 screenPos)
    {
        var worldPos = ScreenToWorld(screenPos);
        var gridPos = WorldToGrid(worldPos);
        if (placing != null)
            PlaceBuilding(placing.Value, gridPos);
        else if (selectedUnits.Count > 0 && EnemyUnitUnder(worldPos) is { } enemy)
            // Mit ausgewählten Einheiten: ein Klick auf die Figur eines sichtbaren
            // Gegners schickt die Auswahl gegen ihn - auch wenn ein eigener
            // Kämpfer davor steht (K5b). Ausgewählte Mönche bekehren ihn (F16).
            EngageUnit(0, selectedUnits, enemy);
        else if (OwnUnitAt(worldPos) is { Type: UnitType.TransportShip } && selectedUnits.Any(u => !u.IsShip))
            // B2 (Nutzer 2026-11-08): Linksklick auf das eigene Transportschiff mit
            // ausgewählten Landeinheiten (Dorfbewohner, Soldaten) = sie steigen ein
            // (IssueCommand → BoardUnits), statt das Schiff auszuwählen. Ohne
            // Auswahl an Landeinheiten bleibt der Linksklick die Schiffswahl.
            IssueCommand(gridPos);
        else if (HealPatientUnder(worldPos) is { } patient)
            // F16: mit ausgewählten Mönchen ist der Klick auf eine eigene verwundete Einheit
            // ein Heilauftrag statt der Auswahl - wie der Klick aufs Transportschiff (B2).
            // Die übrigen Ausgewählten behalten ihren Auftrag.
            HealUnit(SelectedMonks(), patient);
        else if (OwnUnitAt(worldPos) != null)
            SelectSingleUnit(worldPos);
        else if (selectedUnits.Count == 0 && BuildingUnder(worldPos) is { } building)
            // Ist keine Einheit ausgewählt und liegt unter dem Klick ein Gebäude,
            // wählt der Linksklick es aus; mit Dorfbewohnern bleibt er ein Befehl
            SelectBuilding(building);
        else if (selectedUnits.Count > 0 && BuildingUnder(worldPos) is { OwnerId: not 0 } foreign)
            // Sonst ein Klick auf ein fremdes Gebäude (auch aufs Dach): die
            // Auswahl greift es an
            AttackBuilding(selectedUnits, foreign);
        else
            IssueCommand(gridPos);
    }

    /// <summary>
    /// Befehl gegen eine feindliche Einheit: Kämpfer greifen sie an (AttackUnit), Mönche bekehren sie
    /// (ConvertUnits, F16). Sind nur Mönche ausgewählt und lässt sie sich nicht bekehren, sagt es die Leiste.
    /// </summary>
    private void EngageUnit(int ownerId, List<Unit> attackers, Unit enemy)
    {
        AttackUnit(attackers, enemy);
        var monks = attackers.Where(a => AoE.Core.Combat.HealRules.IsHealer(a.Core)).ToList();
        if (monks.Count == 0)
            return;
        ConvertUnits(monks, enemy);
        if (ownerId == 0 && monks.Count == attackers.Count && !AoE.Core.Combat.MonkRules.CanConvert(enemy.Core))
            ShowHudMessage(Lang.T(CONVERT_IMPOSSIBLE_MESSAGE));
    }

    /// <summary>
    /// Schickt Einheiten gegen ein fremdes Gebäude (K2).
    /// VERTRAG: für jede Einheit aus <paramref name="attackers"/> mit Angriff (AttackPower
    /// größer 0): Sammelauftrag und Baustelle ab (Job null, BuildSite null), AttackTarget =
    /// target, AttackTimer = 0. Ihr Standplatz ist AttackStand(unit, target); gibt es keinen,
    /// bleibt sie stehen (AttackTarget null, Idle). Steht sie schon dort (weniger als 2 Pixel),
    /// greift sie sofort an (State Attacking, Path leer); sonst TargetPosition = Standplatz,
    /// Path = tileMap.FindPath(...), State Moving. Ist der Weg leer, steht sie aber schon auf
    /// der Kachel des Standplatzes, ist der Standplatz der einzige Wegpunkt (FindPath kennt
    /// keinen Weg innerhalb einer Kachel); ist der Weg sonst leer, auch AttackTarget null
    /// und Idle.
    /// </summary>
    internal void AttackBuilding(List<Unit> attackers, Building target)
    {
        foreach (var unit in attackers)
        {
            // Nur Einheiten mit einem Angriff greifen an
            if (unit.AttackPower <= 0)
                continue;

            // Schon auf dieses Gebäude angesetzt: derselbe Befehl noch einmal ändert nichts
            if (unit.AttackTarget == target
                && (unit.State == UnitState.Attacking || (unit.State == UnitState.Moving && unit.Path.Count > 0)))
                continue;

            // Sammelauftrag und Baustelle ab; eine laufende Flucht endet (B2)
            StopFlee(unit);
            _marchFactor.Remove(unit);   // B3: ein Befehl macht den Marsch-Tempo-Faktor unbrauchbar
            unit.Job = null;
            unit.BuildSite = null;
            unit.RepairTarget = null;     // F15: auch eine Geräte-Reparatur endet hier
            unit.AttackTarget = target;
            unit.PreyTarget = null;       // Raubtier-Angriff endet (RT)
            unit.AttackTimer = 0f;

            // Standplatz am Gebäude; gibt es keinen, bleibt die Einheit stehen
            var stand = AttackStand(unit, target);
            if (stand == null)
            {
                unit.AttackTarget = null;
                unit.State = UnitState.Idle;
                continue;
            }

            // Steht sie schon dort, greift sie sofort an
            if (Vector2.Distance(unit.Position, stand.Value) < 2f)
            {
                unit.Path.Clear();
                unit.State = UnitState.Attacking;
                continue;
            }

            unit.TargetPosition = stand.Value;
            unit.Path = unit.IsShip ? tileMap.FindShipPath(unit.Position, unit.TargetPosition)
                                    : tileMap.FindPath(unit.Position, unit.TargetPosition);
            // FindPath liefert innerhalb einer Kachel keinen Weg — die Einheit
            // steht aber schon auf der Kachel des Standplatzes. Dann wird der
            // Standplatz der einzige Wegpunkt: sie läuft die letzten Pixel,
            // statt den Angriff zu verlieren.
            if (unit.Path.Count == 0
                && tileMap.WorldToGrid(unit.Position) == tileMap.WorldToGrid(stand.Value))
                unit.Path = new List<Vector2> { stand.Value };
            if (unit.Path.Count > 0)
            {
                unit.State = UnitState.Moving;
            }
            else
            {
                // Kein Weg: der Standplatz ist nicht erreichbar
                unit.AttackTarget = null;
                unit.State = UnitState.Idle;
            }
        }
    }

    /// <summary>
    /// Wo sich eine Einheit hinstellt, um <paramref name="target"/> anzugreifen, in
    /// Weltkoordinaten, oder null.
    /// VERTRAG:
    /// - Kandidaten sind begehbare Kacheln (tileMap.IsWalkable), deren Abstand zur Grundfläche
    ///   des Gebäudes in Kacheln (Chebyshev: max von waagrechtem und senkrechtem Abstand zum
    ///   Rechteck b.X .. b.X + b.Width - 1, b.Y .. b.Y + b.Height - 1) höchstens
    ///   max(1, unit.AttackRange) beträgt - Nahkampf also der Ring direkt um das Gebäude,
    ///   Fernkampf auch weiter weg.
    /// - Davon die, deren Mitte (GridToWorld) der Einheit am nächsten liegt.
    /// - Zurück kommt der Punkt dieser Kachel, der dem Gebäude (dem Rechteck seiner
    ///   Grundfläche in Weltpixeln) am nächsten liegt, mit 2 Pixeln Abstand zu den
    ///   Kachelrändern - die Einheit steht am Gebäude, nicht mitten in der Kachel.
    /// </summary>
    internal Vector2? AttackStand(Unit unit, Building target)
    {
        int ts = tileMap.TileSize;
        int ring = Math.Max(1, unit.AttackRange);
        // F15: Mindestreichweite — der Mangonel nimmt keine Kacheln dentro des
        // inneren Rings (er würde zu nah stehen und nicht werfen können).
        int floorTiles = (int)Math.Ceiling(AoE.Core.Combat.SiegeRules.MinRangeTiles(unit.Core.Type));
        // Ein Schiff steht auf befahrbarem Wasser seines Gewässers statt auf begehbarem Land
        var shipCell = tileMap.WorldToGrid(unit.Position);
        int water = unit.IsShip ? tileMap.WaterRegion((int)shipCell.X, (int)shipCell.Y) : 0;

        // Begehbare Kacheln im Ring um die Grundfläche, deren Mitte der
        // Einheit am nächsten liegt
        Vector2? bestCell = null;
        float bestDistance = float.MaxValue;
        for (int x = target.X - ring; x <= target.X + target.Width - 1 + ring; x++)
        {
            for (int y = target.Y - ring; y <= target.Y + target.Height - 1 + ring; y++)
            {
                // Nur der Ring selbst, nicht das Innere der Grundfläche
                bool onRing = x < target.X || x >= target.X + target.Width
                            || y < target.Y || y >= target.Y + target.Height;
                bool standable = unit.IsShip
                    ? tileMap.IsNavigable(x, y) && tileMap.WaterRegion(x, y) == water
                    : tileMap.IsWalkable(x, y);
                if (!onRing || !standable)
                    continue;

                // F15: Kacheln innerhalb der Mindestreichweite des Geräts sind
                // verbotene Standplätze (Chebyshev-Abstand zur Grundfläche)
                if (floorTiles > 0)
                {
                    int dx = Math.Max(Math.Max(target.X - x, x - (target.X + target.Width - 1)), 0);
                    int dy = Math.Max(Math.Max(target.Y - y, y - (target.Y + target.Height - 1)), 0);
                    if (Math.Max(dx, dy) < floorTiles)
                        continue;
                }

                var cell = new Vector2(x, y);
                float distance = Vector2.DistanceSquared(GridToWorld(cell), unit.Position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestCell = cell;
                }
            }
        }
        if (bestCell == null)
            return null;

        // Punkt in der Kachel, der der Grundfläche am nächsten liegt, mit
        // 2 Pixeln Abstand zu den Kachelrändern
        float left = bestCell.Value.X * ts + 2f;
        float right = (bestCell.Value.X + 1) * ts - 2f;
        float top = bestCell.Value.Y * ts + 2f;
        float bottom = (bestCell.Value.Y + 1) * ts - 2f;
        float px = MathHelper.Clamp(target.X * ts, left, right);
        float py = MathHelper.Clamp((target.Y + target.Height) * ts, top, bottom);
        return new Vector2(px, py);
    }

    /// <summary>
    /// Ein Gebäude ist zerstört (K2).
    /// VERTRAG: tileMap.RemoveBuilding(b); jede Einheit, die es angriff oder an ihm baute
    /// (AttackTarget oder BuildSite gleich b), lässt davon ab (beides null, Path leer,
    /// State Idle); war es ausgewählt, ist nichts mehr ausgewählt (selectedBuilding null);
    /// die Leiste meldet "{b.Type} zerstört" (ShowHudMessage). Forscht es gerade, bricht die
    /// Forschung ab (P2): b.Research.Cancel mit Techs und Resources seines Besitzers - sie ist
    /// wieder offen, die Kosten kommen zurück.
    /// </summary>
    internal void DestroyBuilding(Building b)
    {
        // Es stürzt hörbar ein: die Mitte der Grundfläche in Weltpixeln
        EmitSound("einsturz", new Vector2((b.X + b.Width / 2f) * tileMap.TileSize,
                                         (b.Y + b.Height / 2f) * tileMap.TileSize));
        // Forscht es gerade, bricht die Forschung ab (P2): die Kosten kommen
        // dem Besitzer zurück
        var owner = b.OwnerId == 0 ? player1 : player2;
        b.Research.Cancel(owner.Techs, owner.Resources);
        // Es stürzt sichtbar ein: Staub, dann Trümmer (A2)
        StartCollapse(b);
        tileMap.RemoveBuilding(b);
        // Die Reliquien eines Klosters liegen danach in den Trümmern (F16)
        foreach (var relic in tileMap.Relics.Where(r => r.Home == b).ToList())
            tileMap.DropRelic(relic, BuildingCenter(b));

        // Alle Einheiten, die es angriffen oder an ihm bauten, lassen davon ab
        foreach (var unit in units)
        {
            if (unit.AttackTarget != b && unit.BuildSite != b)
                continue;
            unit.AttackTarget = null;
            unit.BuildSite = null;
            unit.Path.Clear();
            unit.State = UnitState.Idle;
        }

        // War es ausgewählt, ist nichts mehr ausgewählt
        if (selectedBuilding == b)
            selectedBuilding = null;

        ShowHudMessage(Lang.F("{0} zerstört", Lang.T(b.Type)));
    }

    /// <summary>
    /// Die feindliche Einheit auf <paramref name="gridPos"/>, die der
    /// <paramref name="ownerId"/> gerade sieht — die vorderste (größtes y),
    /// damit ein Klick wie bei eigenen Einheiten die oberste Figur trifft.
    /// Null, wenn dort keine sichtbare feindliche Einheit steht.
    /// </summary>
    internal Unit? EnemyUnitAt(Vector2 gridPos, int ownerId)
    {
        int gx = (int)gridPos.X, gy = (int)gridPos.Y;
        if (!tileMap.IsTileVisible(gx, gy, ownerId))
            return null;

        int ts = tileMap.TileSize;
        float min = gridPos.X * ts, max = min + ts;
        float miny = gridPos.Y * ts, maxy = miny + ts;
        Unit best = null;
        foreach (var u in units)
        {
            if (u.OwnerId == ownerId || u.State == UnitState.Dead)
                continue;
            if (u.Position.X < min || u.Position.X > max
                || u.Position.Y < miny || u.Position.Y > maxy)
                continue;
            if (best == null || u.Position.Y >= best.Position.Y)
                best = u;
        }
        return best;
    }

    /// <summary>
    /// Schickt Einheiten gegen eine <paramref name="target"/>-Einheit (K2).
    /// VERTRAG: für jede Einheit aus <paramref name="attackers"/> mit Angriff
    /// (AttackPower größer 0): Sammelauftrag und Baustelle ab (Job null,
    /// BuildSite null), UnitTarget = target. Der Standplatz ist die Kachel
    /// direkt neben dem Ziel (Nahkampf) bzw. im Ring der Reichweite
    /// (Fernkampf); die Einheit läuft dorthin (State Moving) und greift an,
    /// sobald sie in Reichweite ist (UpdateUnits schaltet auf Attacking).
    /// Gibt es keinen Weg, greift sie gleich an, wenn das Ziel schon in
    /// Reichweite steht (<see cref="InAttackRange"/>, etwa auf derselben
    /// Kachel); sonst ist UnitTarget wieder null und sie bleibt untätig.
    /// </summary>
    internal void AttackUnit(List<Unit> attackers, Unit target)
    {
        foreach (var a in attackers)
        {
            if (a.AttackPower <= 0)
                continue;
            // Ein Schiff erreicht vom Land aus nur ein Fernkämpfer
            if (target.IsShip && !a.IsShip && a.AttackRange <= 0)
                continue;

            // F15: Der Tribok wirft nur gegen Gebäude — auf Einheitenbefehl
            // bleibt er, was er war (Gebäudeziele erreicht er weiter über
            // AttackBuilding), und die Leiste sagt es dem Spieler.
            if (AoE.Core.Combat.SiegeRules.OnlyBuildings(a.Core.Type))
            {
                if (a.OwnerId == 0)
                    ShowHudMessage(Lang.T(TRIBOK_BUILDINGS_ONLY));
                continue;
            }

            // Schon auf dieses Ziel angesetzt: derselbe Befehl noch einmal (ungeduldiges Klicken)
            // ändert nichts - sonst begänne der Schlagtakt jedes Mal von vorn
            if (a.UnitTarget == target && a.AttackTarget == null
                && (a.State == UnitState.Attacking || (a.State == UnitState.Moving && a.Path.Count > 0)))
            {
                a.AutoTarget = false;
                continue;
            }

            // Sammelauftrag und Baustelle ab; ein Dorfbewohner, der gerade
            // flieht, kämpft auf diesen Befehl weiter (B2: „auf Befehl kämpft
            // er weiter“) — die Flucht endet hier
            a.BoardShip = null;
            StopFlee(a);
            _marchFactor.Remove(a);   // B3: ein Befehl macht den Marsch-Tempo-Faktor unbrauchbar
            a.Job = null;
            a.BuildSite = null;
            a.RepairTarget = null;     // F15: auch eine Geräte-Reparatur endet hier
            a.AttackTarget = null;     // Gebäude-Angriff endet
            a.PreyTarget = null;       // Raubtier-Angriff endet (RT)
            a.UnitTarget = target;
            a.AutoTarget = false;      // ein Befehl verfolgt bis zum Ende; AutoRespond setzt es danach selbst
            a.AttackTimer = 0f;
            a.TargetPosition = target.Position;
            // Vollständige Karte statt FindPathKnown: das Ziel ist
            // feindlicherweise sichtbar aber nicht unbedingt bekannt —
            // der Weg darf über bekannte Kacheln führen, das Ziel
            // selbst muss nicht bekannt sein, sonst endet der Pfad an
            // einer Nebelkante und die Einheit läuft in den Winkel.
            // Endpunkt ist der STANDPUNKT (Abstand zum Gegner + Platz im
            // Verband), nicht das Ziel selbst — so halten Nahkämpfer
            // Abstand, Bogenschützen die Bogenvorlage, und niemand steht
            // auf dem Gegner (Nutzer 2026-10-11: Schlachten unübersichtlich,
            // alle an der gleichen Stelle). FindPath liefert die leere Liste,
            // wenn die Zielkachel nicht begehbar ist (z. B. Steilkante
            // dahinter) — dann herunterschrauben, bis die Kachel frei wird
            // (maximal bis direkt am Kantenrand), sonst könnte die Einheit
            // auf einer nicht-reichen Distanz stehen bleiben.
            a.Path = PathToAttack(a, target);
            if (a.Path.Count > 0)
                a.State = UnitState.Moving;
            else if (InAttackRange(a, target))
                // Kein Weg, aber das Ziel ist in Reichweite (z. B. dieselbe
                // Kachel): sofort angreifen, statt untätig zu stehen.
                a.State = UnitState.Attacking;
            else
            {
                // Kein Weg und außer Reichweite: kein Angriff. Das Ziel wird
                // zurückgesetzt — sonst bleibt die Einheit untätig mit gesetztem
                // Ziel stehen und bekommt von der KI nie wieder einen Befehl.
                a.UnitTarget = null;
                a.State = UnitState.Idle;
            }
        }
    }

    /// <summary>
    /// Steht <paramref name="target"/> in Angriffreichweite von
    /// <paramref name="unit"/>? Euklidisch, pixelgenau, mit
    /// <see cref="COMBAT_SPACING_TILES"/>-Aufschlag, da der Standpunkt durch
    /// die Verbands-Abweichung bis COMBAT_SPACING_TILES vom idealen Punkt
    /// weichen darf. Der Standpunkt liegt höchstens stop + spacing vom Ziel,
    /// daher muss er hier liegen — die Einheit pendelt nicht zwischen
    /// „zu weit" und „zu nah". Der 0.25-px-Spielraum ist nur ein
    /// Gleitkomma-Sicherheitsrand.
    ///
    /// Euklidisch statt Chebyshev (Nutzer 2026-10-18: „der Soldat hat den
    /// Bogenschützen getroffen, obwohl er mehr als eine Kachel entfernt
    /// stand"): die Diagonale einer Kachel ist 1,41 Kacheln — Chebyshev
    /// zählte sie trotzdem als in Reichweite, der Nahkämpfer griff dann
    /// sichtbar über eine Kachel an. Euklidisch erreicht der Nahkampf
    /// höchstens Anhalt (0,5) + Abstand (0,5) = genau eine Kachel, der
    /// Bogen seinen Ring (4 + 0,5) — Kreise statt Kachel-Quadrate.
    /// </summary>
    private bool InAttackRange(Unit unit, Unit target)
    {
        float range = AttackStopDistance(unit) + _combatSpacingTiles * tileMap.TileSize + 0.25f;
        float dx = target.Position.X - unit.Position.X;
        float dy = target.Position.Y - unit.Position.Y;
        return MathF.Sqrt(dx * dx + dy * dy) <= range;
    }

    /// <summary>
    /// Anhalt-Abstand in Kacheln (Zentrum zu Zentrum): Nahkampf 0.5 Kachel
    /// (bei 32-Pixel-Kacheln 16 px — die Figuren stehen fast berührungnah,
    /// Waffe an Waffe; Nutzer 2026-10-11: „mach lieber 0.5 Kacheln"),
    /// Bogenschützen ihre volle Bogenvorlage (Stats.Range).
    /// </summary>
    private const float MELEE_STOP_TILES = 0.5f;

    /// <summary>Abstand zwischen zwei Kämpfern (Zentrum zu Zentrum,
    /// bei 32-Pixel-Kacheln 0.5 Kachel), ob Verbündete oder Gegner — damit
    /// im Kampf niemand auf einem anderen steht (Nutzer 2026-10-11: „Abstand
    /// nicht nur zu den eigenen Soldaten sondern auch zu den Gegern"), aber
    /// das Gefecht dicht zusammenbleibt. Gleiche Größe wie der Nahkampf-
    /// Anhalt. Dient auch als Rand für die Verbands-Ausweichung, damit die
    /// Einheit in der (stop + spacing)-Reichweite bleiben kann.</summary>
    private const float COMBAT_SPACING_TILES = 0.5f;

    // --- Einstellbare Spielwerte (Hauptmenü → Einstellungen) ----------------
    // Die Felder tragen die für DAS Spiel gültigen Werte. LoadContent liest sie
    // aus den Einstellungen — ohne ScreenManager (headless) behalten sie die
    // Defaults, also genau das bisherige Verhalten.
    // Kampf-Abstand, Verbands-Abstand und Kamera-Tempo sind seit 2026-12-13 keine
    // Optionen mehr (Nutzer: „Kamera pan, Verbands Abstand und Kampfabstand kannst du
    // rausnehmen (auf 0.5 lassen)“) - sie bleiben fest auf den Konstanten oben.
    private readonly float _meleeStopTiles = MELEE_STOP_TILES;
    private readonly float _combatSpacingTiles = COMBAT_SPACING_TILES;
    private readonly float _cameraPanSpeed = CAMERA_PAN_SPEED;
    // JZ2: Jahreslänge eines neuen Spiels in Minuten (Einstellung), 0 = keine Jahreszeiten
    private int _seasonYearMinutes = (int)(SeasonClock.STANDARD_YEAR_SECONDS / 60f);
    private float _unitSpeed = 1f;
    private float _gatherSpeed = 1f;
    private float _productionSpeed = 1f;
    private float _soundVolume = SoundBoard.VOLUME;
    // Musik im Spiel in Prozent der Menümusik (Einstellung „Musik im Spiel“, Standard 50)
    private int _musicPercent = 50;
    private int _populationCap = AoE.Core.Economy.Population.DEFAULT_LIMIT;
    private AoE.Core.Ai.AiProfile _aiProfile = AoE.Core.Ai.AiProfile.Standard;
    private AoE.Core.Economy.StartingCapital _capital = AoE.Core.Economy.StartingCapital.Normal;

    /// <summary>Die für dieses Spiel gültige KI-Schwierigkeit (Menü-Option).</summary>
    internal AoE.Core.Ai.AiProfile AiProfile => _aiProfile;

    /// <summary>Anhalt-Entfernung in Weltpixeln: Nahkampf
    /// <see cref="MELEE_STOP_TILES"/>, Bogenschützen die eigene Bogenvorlage
    /// (Stats.Range in Kacheln) — sie greifen aus der Ferne, statt dicht
    /// ranzugehen (Nutzer 2026-10-11: „Bogenschützen müssen nicht in die
    /// Nähe des Gegners … Sie haben ja die Bogen", „ab zwei Häuser Abstand
    /// können sie schon angreifen").</summary>
    private float AttackStopDistance(Unit unit)
        => (unit.AttackRange > 0 ? unit.AttackRange : _meleeStopTiles) * tileMap.TileSize;

    /// <summary>
    /// Der Punkt, an dem <paramref name="unit"/> gegen <paramref name="target"/>
    /// antritt: auf der Linie Ziel→Einheit in Anhalt-Entfernung, so halten
    /// Nahkämpfer Abstand statt auf dem Gegner zu stehen, und Bogenschützen
    /// schießen aus voller Bogenvorlage. Zusätzlich wird der Punkt radiale
    /// um <see cref="COMBAT_SPACING_TILES"/> von jeder anderen Verbündeten
    /// Einheit abgewichen — aber niemals über die (stop + spacing)-Reichweite,
    /// damit die Einheit dort angreifen kann, statt endlos umherzulaufen.
    /// Der Standpunkt wird bei jedem Pfadplan (AttackUnit, HandleAttack,
    /// StepAlongPath) neu gerechnet.
    /// </summary>
    private Vector2 AttackStandPoint(Unit unit, Unit target)
    {
        var dir = unit.Position - target.Position;
        if (dir.Length() < 0.5f)
            dir = new Vector2(1, 0);        // exakt gleiche Lage: Seitenstand wählen
        dir.Normalize();
        var ideal = target.Position + dir * AttackStopDistance(unit);

        // Mindest-Abstand zu ALLEN anderen Kämpfern halten (2 Pässe, radial
        // begrenzt): Verbündete UND Gegner, sonst steht wieder jemand auf
        // jemandem (Nutzer: „Abstand nicht nur zu den eigenen Soldaten
        // sondern auch zu den Gegnern"). Die Ausweich darf nur so weit vom
        // Idealpunkt weg wie ein Mindest-Abstand, damit die Einheit in der
        // (stop + spacing)-Reichweite bleibt und angreifen kann, statt zu
        // pendeln.
        var stand = ideal;
        float gap = _combatSpacingTiles * tileMap.TileSize;
        for (int i = 0; i < 2; i++)
        {
            var push = Vector2.Zero;
            bool moved = false;
            foreach (var u in units)
            {
                if (ReferenceEquals(u, unit) || u.State == UnitState.Dead)
                    continue;
                var d = stand - u.Position;
                float dist = d.Length();
                if (dist < gap)
                {
                    // radial weg davon (fast gleiche Lage: radial vom Gegner)
                    var away = dist > 0.01f ? d / dist
                        : (stand - target.Position) / Math.Max(1f, (stand - target.Position).Length());
                    push += away * (gap - dist);
                    moved = true;
                }
            }
            if (!moved) break;
            stand += push;
        }

        // Radiale Begrenzung: die Ausweich darf nur so weit vom ideal Punkt
        // weg wie ein Mindest-Abstand (stop + spacing bleibt immer erreichbar)
        var offset = stand - ideal;
        if (offset.Length() > gap)
            stand = ideal + offset / offset.Length() * gap;

        // In der Karte halten
        return new Vector2(Math.Clamp(stand.X, 0f, tileMap.Width * tileMap.TileSize),
                           Math.Clamp(stand.Y, 0f, tileMap.Height * tileMap.TileSize));
    }

    /// <summary>
    /// Weg zum Standpunkt eines Angriffs. FindPath liefert innerhalb derselben Kachel einen
    /// leeren Weg - liegt der Standpunkt in der eigenen Kachel, dann ein einziger Schritt
    /// direkt dorthin. Sonst blieb ein Angreifer 1-2 Kacheln vor dem Gegner untätig stehen
    /// (AttackUnit: kein Weg, nicht in Reichweite) oder lief auf der Stelle (2026-11-01).
    /// </summary>
    private List<Vector2> PathToStand(Unit unit, Vector2 stand)
    {
        // Ein Schiff fährt an die erreichbare Wasserkachel, die dem Standpunkt am nächsten liegt
        if (unit.IsShip)
            return tileMap.FindShipPath(unit.Position, stand);
        var path = tileMap.FindPath(unit.Position, stand);
        if (path.Count == 0 && tileMap.WorldToGrid(unit.Position) == tileMap.WorldToGrid(stand)
            && Vector2.Distance(unit.Position, stand) >= 2f)
            path.Add(stand);
        return path;
    }

    /// <summary>
    /// Der Weg einer <paramref name="unit"/> zum Angriff auf <paramref name="target"/>: zum Standplatz
    /// (AttackStandPoint); ist der versperrt (Baum, Gebäude, Wasser, Steilkante), ein Stück näher heran und
    /// zuletzt auf die Kachel des Gegners selbst - sie hält ohnehin an, sobald sie in Reichweite ist.
    /// Leer nur, wenn kein Weg zum Gegner führt oder die Einheit schon am Platz steht.
    /// </summary>
    private List<Vector2> PathToAttack(Unit unit, Unit target)
    {
        var stand = AttackStandPoint(unit, target);
        var path = PathToStand(unit, stand);
        if (path.Count > 0 || InAttackRange(unit, target))
            return path;
        for (int i = 0; i < 2 && path.Count == 0; i++)
        {
            stand += (target.Position - stand) * 0.5f;
            path = PathToStand(unit, stand);
        }
        return path.Count > 0 ? path : PathToStand(unit, target.Position);
    }

    /// <summary>
    /// Der nächstgelegene lebende Feind einer <paramref name="unit"/> innerhalb
    /// von <paramref name="maxRange"/> Weltpixeln, oder null. Feind heißt:
    /// anderer <c>OwnerId</c>, nicht tot. Dient zum Weiterkämpfen nach dem Tod
    /// des aktuellen Ziels (DestroyUnit): der Soldat fällt sofort auf den
    /// nächsten Gegner in der Nähe zurück, statt untätig zu stehen
    /// (Nutzer 2026-10-11).
    /// </summary>
    internal Unit NearestLiveEnemy(Unit unit, float maxRange)
    {
        Unit best = null;
        float bestDist = maxRange;
        foreach (var u in units)
        {
            if (u.OwnerId == unit.OwnerId || u.State == UnitState.Dead)
                continue;
            float d = Vector2.Distance(u.Position, unit.Position);
            if (d <= bestDist)
            {
                bestDist = d;
                best = u;
            }
        }
        return best;
    }

    /// <summary>
    /// Tötet eine Einheit endgültig ab: aus den Listen (tileMap + Player)
    /// entfernen, alle angreifenden Einheiten abziehen. <paramref name="victim"/>
    /// muss Health 0 / State Dead haben — das prüft der Aufrufer.
    /// </summary>
    internal void DestroyUnit(Unit victim)
    {
        // Wer stirbt, fällt hörbar
        EmitSound("tod", victim.Position);
        victim.State = UnitState.Dead;
        var owner = victim.OwnerId == 0 ? player1 : player2;
        // Sinkt ein Schiff, ertrinken alle an Bord
        if (victim.IsShip)
            SinkPassengers(victim, owner);

        // Aus allen Listen nehmen. Achtung: units ist alias auf
        // tileMap.Units (ein und dieselbe Liste) — daher nur ein Remove.
        owner.RemoveUnit(victim);      // Populations-Zähler + Player-Liste
        if (units.Contains(victim))
            units.Remove(victim);
        // Ein fliehender Dorfbewohner stirbt: sein Flucht-Zustand geht weg (B2)
        _flee.Remove(victim);
        // Ein Mönch stirbt: seine Reliquie fällt zu Boden (F16)
        if (victim.Relic != null)
            tileMap.DropRelic(victim.Relic, victim.Position);

        // Alle, die gegen sie angriffen: nicht einfach aufhören (Idle), sondern
        // solange weiterkämpfen, bis keine Feinde mehr in der Nähe sind
        // (Nutzer 2026-10-11: „Der Soldat darf dann nicht nach dem ersten einfach
        // aufhören solange noch Gegner da sind").
        foreach (var unit in units)
            if (unit.UnitTarget == victim)
                NextTarget(unit);

        if (selectedUnits.Contains(victim))
            selectedUnits.Remove(victim);

        ShowHudMessage(Lang.F("{0} besiegt", Lang.T(UnitName(victim.Type, victim.OwnerId))));
    }

    /// <summary>
    /// Das Ziel dieses Angreifers gibt es nicht mehr (gefallen, oder bekehrt und jetzt auf seiner Seite,
    /// F16): er greift den nächsten Feind in 6 Kacheln an, sonst steht er untätig.
    /// </summary>
    private void NextTarget(Unit unit)
    {
        var next = NearestLiveEnemy(unit, maxRange: 6f * tileMap.TileSize);
        if (next != null)
        {
            // Weitermachen: neues Ziel + Standpunkt, ohne den ganzen
            // Angriffs-Befehl von vorn (AttackUnit würde auch Job/Build
            // rühren).
            unit.UnitTarget = next;
            unit.AttackTimer = 0f;
            unit.TargetPosition = next.Position;
            unit.Path = PathToAttack(unit, next);
            if (unit.Path.Count > 0) unit.State = UnitState.Moving;
            else if (InAttackRange(unit, next)) unit.State = UnitState.Attacking;
            else { unit.UnitTarget = null; unit.State = UnitState.Idle; }
        }
        else
        {
            unit.UnitTarget = null;
            unit.Path.Clear();
            unit.State = UnitState.Idle;
        }
    }

    /// <summary>
    /// Alle untätigen Dorfbewohner von Spieler 0: kein Sammelauftrag und
    /// Zustand Idle, in der Reihenfolge der Liste units.
    /// </summary>
    private List<Unit> IdleVillagers()
    {
        return units.Where(u => u.OwnerId == 0
                               && u.Core is CoreVillager
                               && u.State == UnitState.Idle
                               && u.Job == null).ToList();
    }

    /// <summary>
    /// Setz-Modus für ein Gebäude ein- oder ausschalten. Ein Klick auf die
    /// Befehlstaste (oder der Tastendruck) schaltet um; ohne ausgewählten
    /// Dorfbewohner gibt es einen Hinweis. Wird von Taste und Leiste gleichermaßen
    /// aufgerufen.
    /// </summary>
    /// <summary>Ein Dorfbewohner ist ausgewählt - nur der kann bauen.</summary>
    private bool VillagerSelected() => selectedUnits.Any(u => u.Core is CoreVillager);

    private void TogglePlacing(BuildingType type)
    {
        if (placing == type)
        {
            placing = null;
            return;
        }
        if (!AgeRules.IsUnlocked(type, player1.Ages.Current))
            ShowHudMessage(Lang.F("Erst ab der {0}", Lang.T(AgeRules.NameOf(AgeRules.RequiredAgeOf(type)))));
        else if (type == BuildingType.Farm && !tileMap.CanSow)
            ShowHudMessage(WinterFarmMessage());
        else if (VillagerSelected())
            placing = type;
        else
            ShowHudMessage(Lang.T("Erst einen Dorfbewohner auswählen"));
    }

    /// <summary>
    /// Nächstes untätigen Dorfbewohner wählen und die Kamera darauf ausrichten —
    /// Taste „." und die Leiste „Untätig" tun dasselbe.
    /// </summary>
    private void SelectNextIdleVillager()
    {
        var idle = IdleVillagers();
        if (idle.Count == 0)
            return;
        idleCycleIndex %= idle.Count;
        var villager = idle[idleCycleIndex];
        idleCycleIndex++;
        foreach (var selected in selectedUnits)
            selected.IsSelected = false;
        selectedUnits.Clear();
        selectedBuilding = null;
        villager.IsSelected = true;
        selectedUnits.Add(villager);
        // WorldToScreen = (welt + cameraPosition) * cameraZoom: so landet er in der Bildmitte
        cameraPosition = new Vector2(screenBounds.Width / (2f * cameraZoom),
                                     screenBounds.Height / (2f * cameraZoom)) - villager.Position;
        ClampCamera();
    }

    /// <summary>
    /// Befehl an die Auswahl (kurzer Linksklick). Dorfbewohner auf eine eigene
    /// Baustelle helfen bauen, auf eine Ressource bekommen sie einen
    /// Sammelauftrag; alles andere ist ein Laufbefehl. Jeder Befehl beendet,
    /// was die Einheit vorher tat.
    /// </summary>
    private void IssueCommand(Vector2 gridPos)
    {
        // Menschliche UI-Ebene: die Auswahl gehört zu Spieler 0, deshalb
        // genau dieselben Einheiten, die gerade ausgewählt sind.
        var sel = new List<Unit>();
        foreach (var u in selectedUnits)
        {
            if (u.OwnerId == 0) sel.Add(u);
        }
        if (sel.Count == 0)
        {
            sel.AddRange(selectedUnits);    // Fallback: keine eigenen Einheiten — alle nehmen
        }
        IssueCommand(0, sel, gridPos);
    }

    /// <summary>
    /// Owner-generic Version — die KI-Schnittstelle. <paramref name="ownerId"/>
    /// ist der Spieler, <paramref name="selectedUnits"/> seine Einheiten.
    /// </summary>
    internal void IssueCommand(int ownerId, List<Unit> selectedUnits, Vector2 gridPos)
    {
        // Jeder Befehl beendet ein laufendes Einsteigen und ein geplantes Absetzen,
        // eine laufende Flucht (B2: „ein neuer Befehl beendet die Flucht“)
        // und einen alten Marsch-Tempo-Faktor (B3: Gleichschritt gilt nur für
        // den Marsch, der ihn gesetzt hat)
        foreach (var u in selectedUnits)
        {
            u.BoardShip = null;
            if (u.IsShip)
                u.UnloadAt = null;
            StopFlee(u);
            _marchFactor.Remove(u);
            u.RepairTarget = null;   // F15: jeder neue Befehl beendet eine Geräte-Reparatur
            u.HealTarget = null;     // F16: und das Heilen eines Mönchs
            u.RelicGoal = null;      // F16: und den Weg zu einer Reliquie
        }
        // Klick der Landeinheiten auf das eigene Transportschiff: sie steigen ein
        if (selectedUnits.Any(u => !u.IsShip) && OwnTransportAt(gridPos, ownerId) is { } ferry)
        {
            foreach (var u in selectedUnits)
                u.ConvertTarget = null;
            BoardUnits(selectedUnits.Where(u => !u.IsShip).ToList(), ferry);
            return;
        }

        // Linksklick auf ein erkundetes fremdes Gebäude: die Auswahl greift es an
        var attackTarget = BuildingAt(gridPos);
        if (attackTarget != null && attackTarget.OwnerId != ownerId
            && tileMap.IsTileExplored((int)gridPos.X, (int)gridPos.Y, ownerId))
        {
            AttackBuilding(selectedUnits, attackTarget);
            return;
        }

        // Klick auf eine Kachel mit einer sichtbaren feindlichen EINHEIT:
        // die Auswahl greift sie direkt an (Einheiten sind prioritätshöchste
        // Ziele — sie sind die Armee). Sonst läuft es weiter (Sammeln/Lauf).
        var enemy = EnemyUnitAt(gridPos, ownerId);
        if (enemy != null)
        {
            EngageUnit(ownerId, selectedUnits, enemy);
            return;
        }

        // Klick auf ein lebendes, sichtbares Raubtier: die Auswahl greift es an (RT)
        if (PredatorAt(gridPos, ownerId) is { } beast)
        {
            AttackAnimal(selectedUnits, beast.X, beast.Y);
            return;
        }

        // Jeder andere Befehl bricht einen laufenden Angriff ab
        foreach (var unit in selectedUnits)
        {
            unit.AttackTarget = null;
            unit.UnitTarget = null;
            unit.PreyTarget = null;
            unit.ConvertTarget = null;   // F16: und eine laufende Bekehrung
        }

        // Reliquien (F16): auf eine am Boden, die der Besitzer kennt, geht der nächste freie Mönch der Auswahl
        // sie holen, auf das eigene Kloster bringen Träger ihre hin - der Rest der Auswahl läuft wie sonst
        int cellX = (int)gridPos.X, cellY = (int)gridPos.Y;
        tileMap.UpdateKnownRelics(ownerId);
        if (tileMap.KnownRelics(ownerId).Contains(new Point(cellX, cellY)) && tileMap.RelicAt(cellX, cellY) is { } relic)
        {
            if (FetchRelic(selectedUnits, relic) is { } porter)
                selectedUnits = selectedUnits.Where(u => u != porter).ToList();
        }
        else if (BuildingAt(gridPos) is { } cloister && IsMonasteryOf(cloister, ownerId))
        {
            var carriers = selectedUnits.Where(u => u.Relic != null && SendRelicHome(u, cloister)).ToList();
            selectedUnits = selectedUnits.Where(u => !carriers.Contains(u)).ToList();
        }
        if (selectedUnits.Count == 0)
            return;

        // Schiffe fahren nur auf Wasser und setzen an Land ab (RTSGameplayScreen.Schiffe)
        if (selectedUnits.Any(u => u.IsShip))
        {
            CommandShips(selectedUnits.Where(u => u.IsShip).ToList(), gridPos);
            selectedUnits = selectedUnits.Where(u => !u.IsShip).ToList();
            if (selectedUnits.Count == 0)
                return;
        }

        var tile = tileMap.GetTile((int)gridPos.X, (int)gridPos.Y);
        // Nur Erforschtes lässt sich gezielt ernten; ein Klick in den Nebel ist ein Laufbefehl
        bool isSource = tile != null && tile.ResourceType.HasValue && tile.ResourceAmount > 0
                        && string.IsNullOrEmpty(tile.Building)
                        && tileMap.IsTileExplored((int)gridPos.X, (int)gridPos.Y, ownerId);
        // Eine eigene, noch unfertige Baustelle unter dem Klick
        var site = BuildingAt(gridPos);
        if (site != null && (site.OwnerId != ownerId || site.IsComplete))
            site = null;

        // Klick auf ein eigenes, fertiges Gebäude mit Schaden: die Dorfbewohner
        // reparieren es — Kosten und Dauer anteilig zum fehlenden
        // Schadensvolumen (50 % angeschlagen kostet rund die Hälfte), einmalig
        // pro Auftrag. Ohne Dorfbewohner in der Auswahl bleibt es ein Laufbefehl.
        var repairTarget = BuildingAt(gridPos);
        if (repairTarget is { IsComplete: true }
            && repairTarget.OwnerId == ownerId
            && repairTarget.Health < repairTarget.MaxHealth
            && selectedUnits.Any(u => u.OwnerId == ownerId && u.Core is CoreVillager))
        {
            if (RepairBuildingFor(ownerId, repairTarget, selectedUnits))
                return;
            // Nicht bezahlbar: die Meldung steht in der Leiste (Spieler 0);
            // der Befehl ist ein Laufbefehl wie zuvor.
        }

        // F15: Klick mit Dorfbewohnern auf ein eigenes beschädigtes Belagerungs-
        // gerät: sie reparieren es — Kosten anteilig zum Schaden wie am Gebäude.
        // Ohne Dorfbewohner in der Auswahl bleibt es ein Laufbefehl wie zuvor.
        if (selectedUnits.Any(u => u.OwnerId == ownerId && u.Core is CoreVillager)
            && DamagedDeviceAt(gridPos, ownerId) is { } device
            && RepairDeviceFor(ownerId, device, selectedUnits))
            return;

        // Laufbefehl: eine einzige Einheit läuft auf den exakten
        // angeklickten Punkt; mehrere verteilen sich im Umkreis (je ein
        // Standplatz pro Einheit), damit alle sichtbar bleiben und nicht
        // auf denselben Pixeln übereinander stehen (Nutzer 2026-10-11).
        bool isMove = site == null && !isSource;
        bool spread = isMove && selectedUnits.Count > 1;
        var assigned = new List<Vector2>(selectedUnits.Count);   // bereits vergebene Standplätze
        bool fieldFull = false;

        // Aufstellungs-Marsch (B3, Nutzer 2026-11-08: „…müssten sie immer sich in
        // Formation bewegen und sich hinstellen. Der Zielpunkt ist nur der Zentrum
        // der Aufstellung“): zwei oder mehr Soldaten des Befehls stellen sich wie
        // die KI-Armee um den Klickpunkt auf — die MITTE der Aufstellung liegt auf
        // dem Punkt; der Rest (Dorfbewohner) verteilt sich wie bisher.
        if (isMove)
        {
            var army = selectedUnits.Where(u => u.OwnerId == ownerId && !(u.Core is CoreVillager)).ToList();
            if (army.Count >= 2)
            {
                FormArmyMove(army, gridPos);
                selectedUnits = selectedUnits.Where(u => !army.Contains(u)).ToList();
                if (selectedUnits.Count == 0)
                    return;
                spread = true;
            }
        }

        foreach (var unit in selectedUnits)
        {
            unit.BuildSite = null;
            // Auf einem Feld bekommt jeder Bauer seine eigene Kachel (je Feldkachel einer,
            // Nutzer 2026-11-01): die angeklickte, sonst die nächste freie desselben Felds,
            // sonst eines Felds in der Nähe. Ist keine frei, wartet er neben dem Feld.
            CorePosition? cell = null;
            if (isSource && unit.Core is CoreVillager)
            {
                if (!tile.Farm)
                    cell = new CorePosition((int)gridPos.X, (int)gridPos.Y);
                else if (tileMap.FreeFarmTile((int)gridPos.X, (int)gridPos.Y, unit, GatherJob.SEARCH_RADIUS) is { } free)
                    cell = new CorePosition(free.X, free.Y);
                else
                    fieldFull = true;
            }

            if (site != null && unit.Core is CoreVillager)
            {
                AssignBuilder(unit, site);
            }
            else if (cell is { } source)
            {
                // Gleiche Ressource: die Traglast kommt mit, wie in AoE
                int carrying = unit.Job != null && unit.Job.Resource == tile.ResourceType.Value
                    ? unit.Job.Carrying : 0;
                unit.Job = new GatherJob(unit.OwnerId, tile.ResourceType.Value, source, carrying);
                FollowJob(unit);
            }
            else
            {
                // Laufbefehl - auch für den Bauern, für den das Feld voll ist: er stellt
                // sich daneben wie bei einem Gruppen-Laufbefehl
                bool spreadThis = spread || (isSource && unit.Core is CoreVillager);
                unit.Job = null;
                unit.TargetPosition = spreadThis
                    ? MoveStandPoint(gridPos, assigned.Count, assigned)
                    : GridToWorld(gridPos);
                if (spreadThis)
                    assigned.Add(unit.TargetPosition);
                // geplant nur mit dem Wissen des Spielers, damit ein Klick ins Schwarze nicht verrät, was darunter liegt
                unit.Path = tileMap.FindPathKnown(unit.OwnerId, unit.Position, unit.TargetPosition);
                if (unit.Path.Count == 0)
                    // Ziel-Kachel nicht begehbar (Wasser/Ruin): untätig statt ewig Moving.
                    unit.State = UnitState.Idle;
                else
                    unit.State = UnitState.Moving;
            }
        }

        if (fieldFull && ownerId == 0)
            ShowHudMessage(Lang.T(FIELD_FULL_MESSAGE));
    }

    /// <summary>Meldung, wenn für einen Bauern keine Feldkachel mehr frei ist.</summary>
    internal const string FIELD_FULL_MESSAGE = "Feld voll - je Feldkachel arbeitet ein Bauer";

    /// <summary>
    /// Der Lauf-Standplatz für <paramref name="unit"/> bei einem Mehrheits-
    /// Laufbefehl: ein fächerförmiger (Fibonacci/Sonnenblumen-Spirale)
    /// Posten im Umkreis des angeklickten Punkts — gleichverteilte Ringe,
    /// sodass sich mehrere Einheiten sichtbar um den Punkt verteilen statt
    /// sich darin zu überlagern (Nutzer 2026-10-11: „sie verteilen sich
    /// ein wenig um den angegebenen Punkt herum … eine einzelne läuft
    /// exakt auf den Punkt").
    ///
    /// Regeln:
    /// - Einzelne Einheit (spread=false) oder erster in der Liste → exakt
    ///   der Klickpunkt.
    /// - Mindest-Abstand COMBAT_SPACING_TILES Kacheln zu jeder anderen
    ///   schon vergebenen Einheit aus <paramref name="taken"/>.
    /// - Die Posten wachsen in Abständen von
    ///   COMBAT_SPACING_TILES Kacheln von der Mitte weg (goldener Winkel
    ///   2.3999… rad pro Schritt).
    /// - Wenn die Kachel am Posten nicht begehbar ist, rückt die Einheit
    ///   in einem kleinen Schritt auf einen begehbar Punkt im Nachbar-
    ///   umkreis (Radius 2,5 Kacheln).
    /// </summary>
    private Vector2 MoveStandPoint(Vector2 gridTarget, int index, List<Vector2> assigned)
    {
        // index 0 = auf genau den angeklickten Punkt (Nutzer 2026-10-11:
        // eine einzelne läuft exakt auf den Punkt); jeder weitere bekommt
        // einen eigenen Posten im Umkreis, damit alle sichtbar bleiben.
        var center = GridToWorld(gridTarget);
        if (index == 0)
            return center;

        float spacing = _combatSpacingTiles * tileMap.TileSize;   // ~0.5 Kachel
        float gold = 2.39996323f;    // goldener Winkel (137.5°)
        // radius = sqrt(index) * spacing * 1.4  ->  Sonnenblumen-Spirale
        float radius = MathF.Sqrt(index) * spacing * 1.4f;

        var ideal = center + new Vector2(MathF.Cos(index * gold), MathF.Sin(index * gold)) * radius;

        // Mindest-Abstand zu allen schon vergebenen Standpunkten halten (2 Runden).
        var stand = ideal;
        for (int i = 0; i < 2; i++)
        {
            bool moved = false;
            foreach (var pt in assigned)
            {
                var d = stand - pt;
                float dist = d.Length();
                if (dist < spacing && dist > 0.01f)
                {
                    stand += d / dist * (spacing - dist);
                    moved = true;
                    break;
                }
            }
            if (!moved) break;
        }

        // Begehbare Kachel suchen (2.5 Kacheln Umkreis, kleiner Schritt)
        var cell = tileMap.WorldToGrid(stand);
        int cx = (int)cell.X, cy = (int)cell.Y;
        if (tileMap.IsWalkable(cx, cy) && string.IsNullOrEmpty(tileMap.GetTile(cx, cy).Building))
            return stand;

        // Nachbar-Scan: 8 Nachbar-Kacheln im Ring, dann 3er-Ring
        Vector2[] deltas = {
            new( 1, 0), new(-1, 0), new( 0, 1), new( 0,-1),
            new( 1, 1), new( 1,-1), new(-1, 1), new(-1,-1),
            new( 2, 0), new(-2, 0), new( 0, 2), new( 0,-2),
            new( 2, 2), new( 2,-2), new(-2, 2), new(-2,-2),
        };
        foreach (var d in deltas)
        {
            int nx = cx + (int)d.X, ny = cy + (int)d.Y;
            if (nx < 0 || ny < 0 || nx >= tileMap.Width || ny >= tileMap.Height) continue;
            if (tileMap.IsWalkable(nx, ny) && string.IsNullOrEmpty(tileMap.GetTile(nx, ny).Building))
                return tileMap.GridToWorld(new Vector2(nx, ny));
        }

        // Fallback: der Originalpunkt (FindPathKnown liefert leer → Idle
        // statt ewig Moving), besser als ein nicht begehbarer Punkt.
        return GridToWorld(gridTarget);
    }

    /// <summary>
    /// Setzt um, was der Sammelauftrag als Nächstes verlangt: zum Ziel
    /// laufen, sammeln oder — ist er erledigt — untätig werden.
    /// </summary>
    internal void FollowJob(Unit unit)
    {
        // Fischerboote fahren auf dem Wasser zum Schwarm und zum Hafen (RTSGameplayScreen.Fischerboote)
        if (unit.IsShip)
        {
            FollowBoatJob(unit);
            return;
        }
        var job = unit.Job;
        switch (job.Phase)
        {
            case GatherPhase.Gathering:
                unit.State = UnitState.Gathering;
                break;

            case GatherPhase.ToDropOff:
                // abgeliefert wird direkt vor der Tür
                var door = DropOffStand(job.DropOff.Value, unit);
                unit.TargetPosition = door;
                unit.Path = tileMap.FindPath(unit.Position, door);
                // Schon in der Kachel der Tür: die letzten Pixel direkt. Sonst heißt
                // ein leerer Weg, dass die Tür nicht erreichbar ist
                if (unit.Path.Count == 0 && WorldToGrid(unit.Position) == WorldToGrid(door)
                    && Vector2.Distance(unit.Position, door) >= 2f)
                    unit.Path = new List<Vector2> { door };
                if (unit.Path.Count > 0)
                {
                    unit.State = UnitState.Returning;
                }
                else if (WorldToGrid(unit.Position) == WorldToGrid(door))
                {
                    ArriveWithJob(unit);
                }
                else
                {
                    job.Unreachable();
                    FollowJob(unit);
                }
                break;

            case GatherPhase.ToSource:
                var stand = StandCell(job.Destination.Value, unit.Position);
                if (stand == null)
                {
                    job.Unreachable();
                    FollowJob(unit);
                    break;
                }

                var cellVector = stand.Value;
                // Der Arbeitsstandpunkt: auf der Kachel der Quelle (Feld, Tier) die
                // Kachelmitte wie bisher; sonst eine halbe Kachel von der Quellenmitte
                // entfernt — näher als die frühere volle Kachel.
                var standPoint = WorkStandPoint(cellVector, new Vector2(job.Destination.Value.X, job.Destination.Value.Y));
                unit.TargetPosition = standPoint;
                unit.Path = tileMap.FindPath(unit.Position, standPoint);

                if (unit.Path.Count > 0)
                {
                    unit.State = UnitState.Moving;
                }
                else if (WorldToGrid(unit.Position) == cellVector)
                {
                    // Schon auf der richtigen Kachel: die letzten Pixel direkt,
                    // sonst beginnt die Arbeit sofort.
                    if (Vector2.Distance(unit.Position, standPoint) >= 2f)
                        unit.Path = new List<Vector2> { standPoint };
                    else
                        ArriveWithJob(unit);
                    if (unit.Path.Count > 0)
                        unit.State = UnitState.Moving;
                }
                else
                {
                    job.Unreachable();
                    FollowJob(unit);
                }
                break;

            default:
                unit.Job = null;
                unit.State = UnitState.Idle;
                break;
        }
    }

    /// <summary>
    /// Wo die Tür eines Gebäudes liegt: Mitte der Tür als Anteil seiner Breite von links,
    /// 0 bis 1. Die Türen sitzen auf der Vorderseite (unten), aber je Bild woanders.
    /// VERTRAG:
    /// - Maßgeblich ist das Bild, das DrawBuilding für das Gebäude im Zeitalter seines
    ///   Besitzers (AgeOf) zeichnet: sein Name aus BuildingSprites, für "Mühle" stattdessen
    ///   "Gebaeude/muehle_ohne" (gezeichnet wird die Mühle ohne Flügel, das Flügelkreuz
    ///   dreht sich davor). Mit AgeAsset auf das Zeitalter gebracht ist er der Schlüssel in
    ///   DoorCenters.
    /// - Hat dieses Zeitalter keinen Eintrag, gilt das nächstältere mit Eintrag - wie bei
    ///   den Bildern selbst. Danach dasselbe über DoorFractions (T16, für Bilder ohne
    ///   DoorCenters-Eintrag); gibt es auch dort keinen, 0.5 (Mitte der Vorderseite).
    /// - Nur über Namen, ohne Texturen: tools/spielablauf läuft ohne Grafik.
    /// </summary>
    internal float DoorFraction(Data.Building b)
    {
        // Bildname aus BuildingSprites; die Mühle wird ohne Flügel gezeichnet
        string asset = null;
        foreach (var (type, name) in BuildingSprites)
            if (type == b.Type)
            {
                asset = name;
                break;
            }
        if (asset == null)
            return 0.5f;
        if (b.Type == "Mühle")
            asset = "Gebaeude/muehle_ohne";

        // Zeitalter des Besitzers; fehlt dort ein Eintrag, gilt das
        // nächstältere mit Eintrag - wie bei den Bildern selbst
        int age = (int)AgeOf(b.OwnerId);
        for (int a = age; a >= 0; a--)
            if (DoorCenters.TryGetValue(AgeAsset(asset, a), out float fraction))
                return fraction;
        for (int a = age; a >= 0; a--)
            if (DoorFractions.TryGetValue(AgeAsset(asset, a), out float tuer))
                return tuer;
        return 0.5f;
    }

    /// <summary>
    /// So tief die Türschwelle eines Gebäudes unter die Unterkante der Grundfläche ragt,
    /// als Anteil der GrundflächenHÖHE (b.Height · TileSize) — die Tür steht nicht auf der
    /// Kante, sondern auf der Schwelle in der Fassade (T16).
    /// VERTRAG:
    /// - Der Bildname kommt wie in DoorFraction (BuildingSprites, "Mühle" →
    ///   "Gebaeude/muehle_ohne"), das Zeitalter wie dort (AgeOf(b.OwnerId)).
    /// - Für age a vom Zeitalter herab: der erste Treffer in DoorDepths gewinnt; gibt es
    ///   keinen, 0.12 (Schwelle knapp über der Grundkante).
    /// - Nur über Namen, ohne Texturen: tools/spielablauf läuft ohne Grafik.
    /// </summary>
    internal float DoorDepthOf(Data.Building b)
    {
        string asset = null;
        foreach (var (type, name) in BuildingSprites)
            if (type == b.Type)
            {
                asset = name;
                break;
            }
        if (asset == null)
            return 0.12f;
        if (b.Type == "Mühle")
            asset = "Gebaeude/muehle_ohne";
        int age = (int)AgeOf(b.OwnerId);
        for (int a = age; a >= 0; a--)
            if (DoorDepths.TryGetValue(AgeAsset(asset, a), out float tiefe))
                return tiefe;
        return 0.12f;
    }

    /// <summary>
    /// Der Türweg eines Gebäudes (T16): dort läuft die Straße unter dem Gebäude bis zur
    /// Tür. Null, wenn es nichts zu verlängern gibt.
    /// VERTRAG:
    /// - null, wenn b null ist, !b.IsComplete gilt, b.Core.BuildingType
    ///   BuildingType.PalisadeWall oder BuildingType.StoneWall ist,
    ///   TileMap.LevelOfAge(AgeOf(b.OwnerId)) &lt; 1 (Dunkle Zeit: noch keine Wege),
    ///   tileMap.CurrentRoadLevel &lt; 1 oder auf der Türkachel kein Weg gezeichnet wird
    ///   (RoadDrawnAt).
    /// - Türkachel wie in DropOffStand: doorX = (b.X + DoorFraction(b) * b.Width) * TileSize,
    ///   Spalte Math.Clamp((int)(doorX / TileSize), b.X, b.X + b.Width - 1), Zeile
    ///   b.Y + b.Height.
    /// - Rückgabe (Türkachel, Tiefe = DoorDepthOf(b) * b.Height * TileSize).
    /// </summary>
    internal (Vector2 DoorTile, float Depth)? DoorRoadOf(Data.Building b)
    {
        if (b == null || !b.IsComplete)
            return null;
        if (b.Core.BuildingType == BuildingType.PalisadeWall
            || b.Core.BuildingType == BuildingType.StoneWall
            || b.Core.BuildingType == BuildingType.Dock)
            return null;
        if (TileMap.LevelOfAge(AgeOf(b.OwnerId)) < 1 || tileMap.CurrentRoadLevel < 1)
            return null;
        int ts = tileMap.TileSize;
        int doorCol = DoorColumnOf(b);
        int doorRow = b.Y + b.Height;
        if (!RoadDrawnAt(doorCol, doorRow))
            return null;
        return (new Vector2(doorCol, doorRow), DoorDepthOf(b) * b.Height * ts);
    }

    /// <summary>
    /// Wie weit (in Kacheln) ein Weg höchstens von der Tür entfernt liegen darf, um noch
    /// „vor der Tür zu liegen" und von der Türweite eingezogen zu werden (T16).
    /// </summary>
    private const int DOOR_ROAD_MAX = 12;

    /// <summary>
    /// Die Spalte, in der die Tür eines Gebäudes steht (T16): die Türtiefe als Türanteil der
    /// Bauwerksbreite, begrenzt auf die Breite des Gebäudes. Alle Türweg-Methoden (DoorRoadOf,
    /// ConnectDoorRoad, DoorRoadRects) teilen sich diese, damit sie übereinstimmen, wo die Tür
    /// liegt.
    /// VERTRAG: doorX = (b.X + DoorFraction(b) * b.Width) * tileMap.TileSize;
    /// Rückgabe MathHelper.Clamp((int)(doorX / tileMap.TileSize), b.X, b.X + b.Width - 1).
    /// </summary>
    internal int DoorColumnOf(Data.Building b)
    {
        int ts = tileMap.TileSize;
        float doorX = (b.X + DoorFraction(b) * b.Width) * ts;
        return MathHelper.Clamp((int)(doorX / ts), b.X, b.X + b.Width - 1);
    }

    /// <summary>
    /// Die Türweite eines Gebäudes ausbauen (T16):Der Weg in der Reihe direkt vor dem Gebäude
    /// (Zeile b.Y + b.Height) führt bis an die Tür - die Lücke zwischen bestehendem Wegenetz
    /// und der Tür wird als Weg ausgeglichen. Rückgabe: wie viele Kacheln neu Wege geworden
    /// sind.
    /// VERTRAG:
    /// - 0, wenn b null ist, !b.IsComplete, b.Core.BuildingType PalisadeWall oder StoneWall
    ///   ist, TileMap.LevelOfAge(AgeOf(b.OwnerId)) &lt; 1 (Dunkle Zeit: noch keine Wege),
    ///   tileMap.CurrentRoadLevel &lt; 1 oder auf der Türkachel schon ein Weg gezeichnet wird
    ///   (DoorRoadOf nicht null).
    /// - doorRow = b.Y + b.Height, doorCol = DoorColumnOf(b),
    ///   level = Math.Max(tileMap.CurrentRoadLevel, TileMap.LevelOfAge(AgeOf(b.OwnerId))).
    /// - Start = das dem Türbereich nach Spaltenabstand nächste Kachel (x, doorRow) mit
    ///   RoadDrawnAt(x, doorRow) und |x - doorCol| &lt;= DOOR_ROAD_MAX; keine, dann 0.
    /// - Vom Start aus Kachel für Kachel zur Tür hin: solange die Kachel noch kein Weg ist und
    ///   tileMap.CanCarryRoad(x, doorRow) gilt, tile.RoadLevel =
    ///   Math.Max(tile.RoadLevel, level) setzen und zählen. Bei der ersten Kachel, die schon
    ///   Weg ist oder keinen Weg lässt, aufhören; die gezählte Zahl zurückgeben.
    /// </summary>
    internal int ConnectDoorRoad(Data.Building b)
    {
        // In der Dunklen Zeit gibt es noch keine Wege, und Mauern haben keine Tür
        if (b == null || !b.IsComplete
            || b.Core.BuildingType == BuildingType.PalisadeWall
            || b.Core.BuildingType == BuildingType.StoneWall
            || TileMap.LevelOfAge(AgeOf(b.OwnerId)) < 1
            || tileMap.CurrentRoadLevel < 1)
            return 0;
        if (DoorRoadOf(b) is not null)   // der Weg führt schon bis an die Tür
            return 0;

        int doorRow = b.Y + b.Height;
        int doorCol = DoorColumnOf(b);
        int level = Math.Max(tileMap.CurrentRoadLevel, TileMap.LevelOfAge(AgeOf(b.OwnerId)));

        // Der nächste Weg in der Tür-Reihe, höchstens DOOR_ROAD_MAX Spalten von der Tür
        int nearest = -1, best = int.MaxValue;
        for (int x = 0; x < tileMap.Width; x++)
        {
            if (!RoadDrawnAt(x, doorRow))
                continue;
            int d = Math.Abs(x - doorCol);
            if (d <= DOOR_ROAD_MAX && d < best)
            {
                best = d;
                nearest = x;
            }
        }
        if (nearest < 0)
            return 0;

        // Von dort aus Kachel für Kachel bis zur Tür, nur über Kacheln, die Wege tragen
        int count = 0;
        while (nearest != doorCol)
        {
            int x = nearest + Math.Sign(doorCol - nearest);
            if (!tileMap.CanCarryRoad(x, doorRow))
                break;
            var tile = tileMap.GetTile(x, doorRow);
            tile.RoadLevel = Math.Max(tile.RoadLevel, level);
            count++;
            nearest = x;
        }
        return count;
    }

    /// <summary>
    /// Der Punkt, an den ein Dorfbewohner zum Abliefern läuft: direkt vor die Tür.
    /// <paramref name="dropOff"/> ist die Kachel, die sein Sammelauftrag gewählt hat
    /// (GatherJob.DropOff, eine begehbare Kachel im Ring um die Abgabestelle).
    /// VERTRAG:
    /// - Das Gebäude: ein fertiges (IsComplete) Gebäude des Besitzers der Einheit, das die
    ///   Ressource ihres Auftrags annimmt (TileMapGatherWorld.Accepts mit
    ///   Core.DropOffType) und dessen Ring dropOff enthält, also b.X - 1 &lt;= dropOff.X
    ///   &lt;= b.X + b.Width und b.Y - 1 &lt;= dropOff.Y &lt;= b.Y + b.Height. Gibt es keins: die
    ///   Mitte von dropOff (GridToWorld).
    /// - Die Tür liegt auf der Unterkante der Grundfläche: in Weltkoordinaten
    ///   doorX = (b.X + DoorFraction(b) * b.Width) * TileSize, doorY = (b.Y + b.Height) *
    ///   TileSize. Die Türkachel ist die Kachel direkt darunter, Spalte (int)(doorX /
    ///   TileSize), begrenzt auf b.X bis b.X + b.Width - 1, Zeile b.Y + b.Height.
    /// - Ist die Türkachel begehbar (tileMap.IsWalkable), steht der Dorfbewohner in ihr.
    ///   Sonst in der begehbaren Kachel des Rings um das Gebäude, deren Mitte (GridToWorld)
    ///   der Tür (doorX, doorY) am nächsten liegt; ist keine begehbar, in dropOff.
    /// - Zurück kommt der Punkt dieser Kachel, der (doorX, doorY) am nächsten liegt, mit
    ///   2 Pixeln Abstand zu jedem Kachelrand: vor der Tür also die Füße an der Gebäudekante,
    ///   in einer Ersatzkachel am Gebäude so nah an der Tür wie möglich.
    /// - Damit mehrere Dorfbewohner vor der Tür nicht auf einem Punkt stehen: in der
    ///   Türkachel liegt der Punkt um (units.IndexOf(unit) % 5 - 2) * 0.08 * TileSize
    ///   waagrecht versetzt, bevor er auf die Kachel begrenzt wird.
    /// </summary>
    internal Vector2 DropOffStand(CorePosition dropOff, Unit unit)
    {
        int ts = tileMap.TileSize;

        // Das passende Gebäude: fertig, des Besitzers, nimmt die Ressource an
        // und enthält dropOff im Ring um seine Grundfläche
        Data.Building building = null;
        foreach (var b in tileMap.Buildings)
        {
            if (b.OwnerId != unit.OwnerId || !b.IsComplete)
                continue;
            if (!TileMapGatherWorld.Accepts(b.Core.DropOffType, unit.Job.Resource))
                continue;
            if (dropOff.X < b.X - 1 || dropOff.X > b.X + b.Width
                || dropOff.Y < b.Y - 1 || dropOff.Y > b.Y + b.Height)
                continue;
            building = b;
            break;
        }
        if (building == null)
            return GridToWorld(new Vector2(dropOff.X, dropOff.Y));

        // Tür auf der Unterkante der Grundfläche, in Weltkoordinaten
        float doorX = (building.X + DoorFraction(building) * building.Width) * ts;
        float doorY = (building.Y + building.Height) * ts;

        // Türkachel: direkt unter der Tür, Spalte begrenzt auf die Grundfläche
        int doorCol = MathHelper.Clamp((int)(doorX / ts), building.X, building.X + building.Width - 1);
        int doorRow = building.Y + building.Height;

        // Kachel, in der der Dorfbewohner steht: die Türkachel, wenn begehbar,
        // sonst die begehbare Ringkachel mit der Mitte am nächsten an der Tür
        Vector2 standCell;
        if (tileMap.IsWalkable(doorCol, doorRow))
        {
            standCell = new Vector2(doorCol, doorRow);
        }
        else
        {
            standCell = new Vector2(dropOff.X, dropOff.Y);
            float bestDistance = float.MaxValue;
            for (int x = building.X - 1; x <= building.X + building.Width; x++)
            {
                for (int y = building.Y - 1; y <= building.Y + building.Height; y++)
                {
                    bool onRing = x == building.X - 1 || x == building.X + building.Width
                                || y == building.Y - 1 || y == building.Y + building.Height;
                    if (!onRing || !tileMap.IsWalkable(x, y))
                        continue;
                    var cell = new Vector2(x, y);
                    float distance = Vector2.DistanceSquared(GridToWorld(cell), new Vector2(doorX, doorY));
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        standCell = cell;
                    }
                }
            }
        }

        // Punkt in der Kachel, der der Tür am nächsten liegt, 2 Pixel Abstand
        // zu jedem Kachelrand
        float left = standCell.X * ts + 2f;
        float right = (standCell.X + 1) * ts - 2f;
        float top = standCell.Y * ts + 2f;
        float bottom = (standCell.Y + 1) * ts - 2f;
        float px = MathHelper.Clamp(doorX, left, right);
        float py = MathHelper.Clamp(doorY, top, bottom);

        // Mehrere Dorfbewohner vor der Tür: waagrechter Versatz, bevor der
        // Punkt auf die Kachel begrenzt wird
        if (tileMap.IsWalkable(doorCol, doorRow))
            px += (units.IndexOf(unit) % 5 - 2) * 0.08f * ts;
        px = MathHelper.Clamp(px, left, right);

        return new Vector2(px, py);
    }

    /// <summary>
    /// Die Kachel, auf die sich eine Einheit stellt, um an <paramref name="cell"/>
    /// zu arbeiten. Die Figuren zeigen sich nur von der Seite - wer über oder unter
    /// seiner Arbeit steht, schlägt seitlich ins Leere. Deshalb:
    /// VERTRAG:
    /// - Auf Feldern (Tile.Farm) und bei Tieren (Tile.Animal nicht null) die Kachel
    ///   selbst, wenn sie begehbar ist.
    /// - Sonst (Bäume, Stein, Gold, Beeren, Fisch, alles Unbegehbare) eine begehbare
    ///   Nachbarkachel: bevorzugt eine links oder rechts davon (dx ungleich 0, auch
    ///   schräg), davon die, die <paramref name="from"/> am nächsten liegt; nur wenn
    ///   keine solche begehbar ist, die nächste darüber oder darunter. So wird Fisch vom
    ///   Ufer aus gefangen.
    /// - Ist keine Nachbarkachel begehbar, die Kachel selbst, wenn sie begehbar ist,
    ///   sonst null.
    /// </summary>
    private Vector2? StandCell(CorePosition cell, Vector2 from)
    {
        var source = tileMap.GetTile(cell.X, cell.Y);
        bool onTile = source != null && (source.Farm || source.Animal != null);
        if (tileMap.IsWalkable(cell.X, cell.Y) && onTile)
            return new Vector2(cell.X, cell.Y);

        Vector2? best = null;
        float bestDistance = float.MaxValue;
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                var neighbour = new Vector2(cell.X + dx, cell.Y + dy);
                if ((dx == 0 && dy == 0) || !tileMap.IsWalkable((int)neighbour.X, (int)neighbour.Y))
                    continue;

                float distance = Vector2.DistanceSquared(GridToWorld(neighbour), from);
                // Kacheln darüber oder darunter (dx == 0) zurückstellen: die
                // Figuren zeigen sich nur von der Seite und würden seitlich ins
                // Leere schlagen - sie kommen nur dran, wenn keine seitliche
                // begehbar ist.
                if (dx == 0)
                    distance += 1e9f;
                if (distance < bestDistance)
                {
                    best = neighbour;
                    bestDistance = distance;
                }
            }
        }
        if (best == null && tileMap.IsWalkable(cell.X, cell.Y))
            return new Vector2(cell.X, cell.Y);
        return best;
    }

    /// <summary>
    /// Der Arbeitsstandpunkt des Dorfbewohners an einer Quelle: steht er auf der
    /// Quellenkachel selbst (Feld, Tier), die Kachelmitte wie bisher. Sonst eine
    /// halbe Kachel von der Quellenmitte entfernt — der Mittelpunkt zwischen seiner
    /// Kachel und der Quelle. Das ist näher als die frühere volle Kachel, und die
    /// Kachel unter dem Punkt ist begehbar, denn Wald, Steinbruch, Goldberg und
    /// Beerenbusch sind begehbar. Ist die Kachel unter dem Punkt trotzdem nicht
    /// begehbar (Fisch — Wasser), bleibt es bei der Kachelmitte von <paramref
    /// name="cell"/>, damit FindPath keinen leeren Weg liefert und der Auftrag nicht
    /// „unerreichbar" wird.
    /// VERTRAG: cell == source ? GridToWorld(cell) : midpoint = GridToWorld(cell) +
    /// (GridToWorld(source) - GridToWorld(cell)) * 0.5; IsWalkable(WorldToGrid(midpoint))
    /// ? midpoint : GridToWorld(cell).
    /// </summary>
    private Vector2 WorkStandPoint(Vector2 cell, Vector2 source)
    {
        var cellCenter = GridToWorld(cell);
        if (cell.X == source.X && cell.Y == source.Y)
            return cellCenter;
        var midpoint = cellCenter + (GridToWorld(source) - cellCenter) * 0.5f;
        var tile = WorldToGrid(midpoint);
        return tileMap.IsWalkable((int)tile.X, (int)tile.Y) ? midpoint : cellCenter;
    }

    /// <summary>
    /// Der Arbeitsstandpunkt eines Bauarbeiters an der Baustelle: eine viertel Kachel
    /// von der Wand entfernt — näher als die frühere halbe Kachel. Der Punkt liegt
    /// immer auf der eigenen Ringkachel (begehbar), nie auf einer Kachel des
    /// Gebäudes (nicht begehbar): je berührter Gebäudekante eine viertel Kachel zur
    /// Wand hin.
    /// VERTRAG: p = GridToWorld(cell); cell.X == site.X - 1 → p.X += TileSize/4,
    /// cell.X == site.X + site.Width → p.X -= TileSize/4; cell.Y == site.Y - 1 →
    /// p.Y += TileSize/4, cell.Y == site.Y + site.Height → p.Y -= TileSize/4.
    /// </summary>
    private Vector2 BuildStandPoint(Building site, Vector2 cell)
    {
        var p = GridToWorld(cell);
        if (cell.X == site.X - 1)
            p.X += tileMap.TileSize * 0.25f;
        else if (cell.X == site.X + site.Width)
            p.X -= tileMap.TileSize * 0.25f;
        if (cell.Y == site.Y - 1)
            p.Y += tileMap.TileSize * 0.25f;
        else if (cell.Y == site.Y + site.Height)
            p.Y -= tileMap.TileSize * 0.25f;
        return p;
    }

    /// <summary>
    /// Die Einheit hat das Ziel ihres Sammelauftrags erreicht. An der
    /// Abgabestelle wird die volle Traglast gutgeschrieben — die frühere
    /// Kürzung auf 70 % kennt AoE nicht.
    /// </summary>
    private void ArriveWithJob(Unit unit)
    {
        int delivered = unit.Job.Arrive(GatherWorldFor(unit));
        if (delivered > 0)
            PlayerOf(unit).Resources.Add(unit.Job.Resource, delivered);
        FollowJob(unit);
    }

    internal Data.Player PlayerOf(Unit unit) => unit.OwnerId == 0 ? player1 : player2;

    /// <summary>Das Zeitalter des Spielers owner - danach richtet sich, wie seine Gebäude aussehen.</summary>
    private Age AgeOf(int owner) => (owner == 0 ? player1 : player2).Ages.Current;

    /// <summary>Das Stadtzentrum eines Spielers, oder null.</summary>
    internal Building TownCenterOf(int ownerId)
        => tileMap.Buildings.FirstOrDefault(b => b.OwnerId == ownerId
                                               && b.Core.BuildingType == BuildingType.TownCenter);

    /// <summary>
    /// Das laufende Spiel als Spielstand (Pausenmenü → Spiel speichern). Ändert nichts am Spiel.
    /// VERTRAG: save = SaveGameMapper.Capture(tileMap, player1, player2, _mapSize); dazu
    /// - SavedAt = DateTime.Now, GameSeconds = _gameSeconds, AnimationTime = animationTime,
    ///   YearSeconds = tileMap.Seasons.YearSeconds (JZ2);
    /// - AiDifficulty aus _aiProfile, die Zuordnung von ApplyGameSettings rückwärts:
    ///   AiProfile.LevelOf (Defense 0, Sparta 2, jedes andere 1);
    /// - AiEnabled = AiEnabled, BothSidesAi = BothSidesAi;
    /// - RelativeZoom = cameraZoom / ZoomScale;
    /// - CameraCenterX/CameraCenterY = der Weltpunkt in der Mitte des Spielfelds zwischen den
    ///   Leisten: new Vector2(screenBounds.Width / (2f * cameraZoom), HUD_TOP_HEIGHT / cameraZoom
    ///   + FreeHeight / (2f * cameraZoom)) - cameraPosition;
    /// - der Fluchtzustand fliehender Dorfbewohner: CaptureFlee(save).
    /// - das Lagebild jeder KI-Instanz (F2): save.Players[owner].AiSeen = economy.Seen —
    ///   nach dem Laden kontert die KI sofort weiter, ohne erst wieder Soldaten zu sehen.
    /// Rückgabe: save.
    /// </summary>
    internal SaveGame CaptureSave()
    {
        // Spielstand aus der Welt; die Welt bleibt unangetastet
        var save = SaveGameMapper.Capture(tileMap, player1, player2, _mapSize);
        save.SavedAt = DateTime.Now;
        save.GameSeconds = _gameSeconds;
        save.AnimationTime = animationTime;
        save.YearSeconds = tileMap.Seasons.YearSeconds;   // JZ2: die Jahreszeit folgt aus GameSeconds
        // KI-Schwierigkeit rückwärts aus dem Profil (die Profile sind feste Instanzen)
        save.AiDifficulty = AoE.Core.Ai.AiProfile.LevelOf(_aiProfile);
        save.AiEnabled = AiEnabled;
        save.BothSidesAi = BothSidesAi;
        save.RelativeZoom = cameraZoom / ZoomScale;
        // Weltpunkt in der Mitte des Spielfelds zwischen den Leisten
        save.CameraCenterX = screenBounds.Width / (2f * cameraZoom) - cameraPosition.X;
        save.CameraCenterY = HUD_TOP_HEIGHT / cameraZoom + FreeHeight / (2f * cameraZoom) - cameraPosition.Y;
        // Wer gerade flieht, flieht geladen weiter (Raubflucht, B2)
        CaptureFlee(save);
        // Das Lagebild jeder KI-Instanz in den Stand (F2): die KI nach dem Laden
        // sofort weiterkontern lassen. Je Owner das Bild seiner EconomyAi.
        foreach (var (owner, agent) in _agents)
            if (agent.Ai is AoE.Core.Ai.EconomyAi economy && owner < save.Players.Count)
                save.Players[owner].AiSeen = economy.Seen;
        return save;
    }

    /// <summary>
    /// Baut die Welt aus einem Spielstand statt einer neuen Karte (LoadContent, Spiel laden).
    /// VERTRAG: (tileMap, player1, player2) = SaveGameMapper.Restore(save); _gameSeconds =
    /// save.GameSeconds; animationTime = save.AnimationTime; tileMap.StartSeasons(new
    /// SeasonClock(save.YearSeconds), _gameSeconds) (JZ2); _aiProfile nach save.AiDifficulty
    /// genau wie in ApplyGameSettings (AiProfile.ForLevel: 0 Defense, 1 Normal, ab 2 Sparta); AiEnabled =
    /// save.AiEnabled; BothSidesAi = save.BothSidesAi; zuletzt RestoreFlee(save) (fliehende
    /// Dorfbewohner fliehen weiter); das gespeicherte Lagebild (F2) geht wieder in die KI-
    /// Instanzen, die schon stehen. Sonst nichts - gatherWorld, units, die
    /// Spielerlisten und die Bevölkerung richtet LoadContent danach für beide Wege gleich ein.
    /// </summary>
    private void RestoreWorld(SaveGame save)
    {
        // Die gespeicherte Welt statt einer neuen Karte
        (tileMap, player1, player2) = SaveGameMapper.Restore(save);
        _gameSeconds = save.GameSeconds;
        animationTime = save.AnimationTime;
        // Jahreszeiten (JZ2) nach dem Spielstand; ältere Stände ohne Jahreslänge: aus
        tileMap.StartSeasons(new SeasonClock(save.YearSeconds), _gameSeconds);
        // KI-Schwierigkeit wie in ApplyGameSettings (ältere Spielstände: 3 Extrem = Sparta)
        _aiProfile = AoE.Core.Ai.AiProfile.ForLevel(save.AiDifficulty);
        AiEnabled = save.AiEnabled;
        BothSidesAi = save.BothSidesAi;
        // Fliehende Dorfbewohner fliehen weiter
        RestoreFlee(save);
        // Das gespeicherte Lagebild (F2) geht wieder in die KI-Instanzen, die schon
        // stehen. (Auf dem Ladepfad steht noch keine: die Agenten aktiviert
        // LoadContent erst nach RestoreWorld.)
        foreach (var (owner, agent) in _agents)
            if (agent.Ai is AoE.Core.Ai.EconomyAi economy && owner < save.Players.Count)
                economy.Seen = save.Players[owner].AiSeen;
    }

    /// <summary>
    /// Stellt die gespeicherte Kamera ein (LoadContent, nach dem Startblick auf das Stadtzentrum).
    /// VERTRAG: rel = save.RelativeZoom, 1 wenn nicht größer als 0; cameraZoom =
    /// MathHelper.Clamp(rel * ZoomScale, MinZoom, MaxZoom); _appliedZoomScale = ZoomScale;
    /// cameraPosition = new Vector2(screenBounds.Width / (2f * cameraZoom), HUD_TOP_HEIGHT /
    /// cameraZoom + FreeHeight / (2f * cameraZoom)) - new Vector2(save.CameraCenterX,
    /// save.CameraCenterY) - der gespeicherte Weltpunkt liegt wieder in der Mitte des Spielfelds,
    /// auch bei anderer Fenstergröße; zuletzt ClampCamera().
    /// </summary>
    private void RestoreCamera(SaveGame save)
    {
        // Der gespeicherte Weltpunkt liegt wieder in der Mitte des Spielfelds,
        // auch bei anderer Fenstergröße
        float rel = save.RelativeZoom > 0f ? save.RelativeZoom : 1f;
        cameraZoom = MathHelper.Clamp(rel * ZoomScale, MinZoom, MaxZoom);
        _appliedZoomScale = ZoomScale;
        cameraPosition = new Vector2(screenBounds.Width / (2f * cameraZoom),
                                     HUD_TOP_HEIGHT / cameraZoom + FreeHeight / (2f * cameraZoom))
                         - new Vector2(save.CameraCenterX, save.CameraCenterY);
        ClampCamera();
    }

    // --- Musik im Spiel ---------------------------------------------------------
    // Nutzer 2026-12-13: „Ich würde gerne die Menü Musik (solange die andere Musik nicht
    // vertig ist) auch im Spiel laufen lassen. Aber per default mit 50% der Menü Lautstärke.“
    // Seitdem die eigene Spielmusik je Karte und Zeitalter (docs/Musikliste.md): GameMusic
    // spielt das Standardstück der laufenden Zeit, solange man getroffen wird das
    // Angriffsstück der Karte, und zum Spielende den Sieg-/Niederlage-Einspieler. Das
    // Haupt-Thema bleibt dem Menü vorbehalten (MenuMusic).

    /// <summary>Sekunden, in denen die Musik nach dem Laden einblendet.</summary>
    internal const float MUSIC_FADE_IN_SECONDS = 3f;

    private readonly GameMusic _music = new GameMusic();
    private float _musicFade;

    /// <summary>
    /// Aktuelle Spielmusik-Lautstärke: die der Menümusik mal „Musik im Spiel“
    /// (MenuMusic.GameVolume) mal der Einblend-Transition - die „FX Lautstärke“ zählt hier
    /// nicht (Nutzer 2026-12-16). UpdateMusic und der End-Einspieler (CheckDefeat) teilen sich sie.
    /// </summary>
    private float GameMusicVolume()
    {
        return MenuMusic.GameVolume(_musicPercent, _musicFade * TransitionAlpha);
    }

    /// <summary>
    /// Blendet die Musik nach dem Laden über <see cref="MUSIC_FADE_IN_SECONDS"/> ein und
    /// beim Verlassen des Spiels mit dem Bildschirm (TransitionAlpha) aus; GameMusic.Update
    /// wählt nebenbei das Stück: Standard je Karte und Zeitalter, Angriff unter Beschuss.
    /// </summary>
    private void UpdateMusic(float dt)
    {
        _musicFade = Math.Min(1f, _musicFade + Math.Max(0f, dt) / MUSIC_FADE_IN_SECONDS);
        _music.Update(_gameSeconds, _mapStyle, player1.Ages.Current, GameMusicVolume());
    }

    /// <summary>
    /// Liest die Menü-Einstellungen (Hauptmenü → Einstellungen) in die
    /// Einstellbaren-Spielwerte-Felder ein. Aufruf in LoadContent, WÄHREND die
    /// Welt noch steht: ohne ScreenManager oder Dienst (headless-Tools) bleibt
    /// alles bei den Default-Werten, also genau dem bisherischen Verhalten.
    /// </summary>
    private void ApplyStoredGameSettings()
    {
        try
        {
            if (ScreenManager?.Game is null)
                return;
            var manager = ScreenManager.Game.Services
                .GetService<AgeOfEvolutions.Core.Settings.SettingsManager<AgeOfEvolutions.Core.Settings.AgeOfEvolutionsSettings>>();
            _settingsManager = manager;
            if (manager?.Settings is { } settings)
                ApplyGameSettings(settings);
        }
        catch (Exception)
        {
            // Kein ScreenManager, kein Dienst, kaputtes settings.json: der
            // bisherige Stand (Defaults) bleibt — das Spiel startet trotzdem.
        }
    }

    /// <summary>
    /// Setzt die Einstellbaren-Spielwerte aus einer Settings-Instanz. Reine
    /// Zuweisung, keine Welt — internal, damit tools/spielablauf und tests mit
    /// Reflection gezielt Stufen prüfen können (z. B. dass 150 % Tempo auch
    /// 1,5-mal so schnell ist).
    /// </summary>
    internal void ApplyGameSettings(AgeOfEvolutions.Core.Settings.AgeOfEvolutionsSettings s)
    {
        ApplyVolumeSettings(s);
        // 0 Defense, 1 Normal, 2 This is Sparta (ältere Einstellungen: 3 Extrem = Sparta)
        _aiProfile = AoE.Core.Ai.AiProfile.ForLevel(s.AiDifficulty);
        _capital = s.StartingCapital switch
        {
            0 => AoE.Core.Economy.StartingCapital.Arm,
            2 => AoE.Core.Economy.StartingCapital.Reich,
            _ => AoE.Core.Economy.StartingCapital.Normal,
        };
        _populationCap = Math.Max(1, s.PopulationCap);
        _unitSpeed = Math.Max(0.1f, s.UnitSpeed / 100f);
        _gatherSpeed = Math.Max(0.1f, s.GatherSpeed / 100f);
        _productionSpeed = Math.Max(0.1f, s.ProductionSpeed / 100f);
        _seasonYearMinutes = Math.Max(0, s.SeasonYearMinutes);
    }

    // Die Einstellungen des Spiels (Dienst), gemerkt in ApplyStoredGameSettings: die Lautstärken liest
    // Update daraus in jedem Bild neu; alles andere gilt ab dem nächsten Spiel
    private AgeOfEvolutions.Core.Settings.SettingsManager<AgeOfEvolutions.Core.Settings.AgeOfEvolutionsSettings> _settingsManager;

    /// <summary>
    /// Lautstärken aus den Einstellungen (Nutzer 2026-12-16: „Die Sound (nicht die Musik) lässt sich
    /// zwar im Menü umstellen, hat aber scheinbar keine Wirkung“ - das Spiel las sie nur beim Laden;
    /// dann: „Musik im Spiel hat eine eigene Einstellung … umbenennen in FX Lautstärke“).
    /// VERTRAG: _soundVolume = SoundVolume („FX Lautstärke“, auf 0 bis 100 begrenzt) / 100;
    /// _musicPercent = MusicVolume („Musik im Spiel“, 0 bis 100); ist _sounds geladen,
    /// _sounds.MasterVolume = _soundVolume - das Maximum aller Geräusche, auch der Angriffswarnung;
    /// die Musik (GameMusicVolume) liest allein _musicPercent.
    /// </summary>
    internal void ApplyVolumeSettings(AgeOfEvolutions.Core.Settings.AgeOfEvolutionsSettings s)
    {
        _soundVolume = Math.Clamp(s.SoundVolume, 0, 100) / 100f;
        _musicPercent = Math.Clamp(s.MusicVolume, 0, 100);
        if (_sounds != null)
            _sounds.MasterVolume = _soundVolume;
    }

    /// <summary>Update: die Lautstärken der gemerkten Einstellungen übernehmen (ohne Dienst nichts).</summary>
    private void FollowVolumeSettings()
    {
        if (_settingsManager?.Settings is { } s)
            ApplyVolumeSettings(s);
    }

    /// <summary>
    /// Bevölkerungsgrenze beider Spieler aus ihren fertigen Gebäuden:
    /// Stadtzentrum und Haus geben je 5 Plätze, höchstens 200 (AoE.Core,
    /// Population.Capacity). Eine Baustelle zählt noch nicht.
    /// </summary>
    private void UpdatePopulationLimits()
    {
        foreach (var player in new[] { player1, player2 })
        {
            player.PopulationLimit = Population.Capacity(
                tileMap.Buildings.Where(b => b.OwnerId == player.Id && b.IsComplete)
                                 .Select(b => b.Core.BuildingType),
                _populationCap);
        }
    }

    /// <summary>
    /// Niederlage, Kernregel — der erste Treffer zählt:
    /// (1) Kein eigenes Stadtzentrum mehr (fertig ODER im Bau): das TC ist das
    ///     einzige Gebäude, das neue Dorfbewohner produziert, und ein zweites
    ///     lässt sich nicht bauen (PlaceBuildingFor sperrt das) — der Verlust
    ///     ist endgültig.
    /// (2) Dead-End: weder ein lebender Dorfbewohner noch ein Soldat, kein eigenes
    ///     Gebäude bildet gerade aus, kein fertiges eigenes Gebäude kann eine Einheit
    ///     aus Products bezahlen, die es im Zeitalter <paramref name="age"/> schon gibt,
    ///     und auch der Markt hilft nicht (kein fertiger Markt, oder weder eine Reliquie
    ///     in einem eigenen Kloster noch genug Gold für ein Los Nahrung nach Verkauf
    ///     von Holz und Stein). Dann ist nichts mehr zu tun: niemand sammelt, baut,
    ///     repariert oder kämpft, und keine Produktion ist möglich.
    /// Reine Logik, ohne MonoGame, damit die Regel in tools/spielablauf und
    /// tests/AoE.Tests ohne ScreenManager geprüft werden kann.
    /// <paramref name="resources"/> ist der ResourcePool des Spielers,
    /// <paramref name="market"/> die Marktkurse (null = kein Handel möglich).
    /// Rückgabe-Vertrag: [0,1] = Owner-Id des Verlierers, oder -1 wenn niemand
    /// verloren hat.
    /// </summary>
    internal static int DefeatRule(IEnumerable<Unit> units, IEnumerable<Building> buildings, int playerId,
                                   ResourcePool resources, MarketPrices market, Age age, IEnumerable<Relic> relics)
    {
        bool hasTC = false, hasMarket = false, training = false, affordable = false;
        foreach (var b in buildings)
        {
            if (b.OwnerId != playerId) continue;
            if (b.Core.BuildingType == BuildingType.TownCenter) hasTC = true;
            if (b.Core.BuildingType == BuildingType.Market && b.IsComplete) hasMarket = true;
            if (b.Training.Count > 0) training = true;
            if (b.IsComplete && resources != null && Products.Any(p => p.Building == b.Core.BuildingType && p.From <= age && resources.HasEnough(p.Cost))) affordable = true;
        }

        // (1) Kein Dorfzentrum = verloren.
        if (!hasTC)
            return playerId;

        // (2) Dead-End: erst die eigenen Einheiten zählen.
        int dorf = 0, soldaten = 0;
        foreach (var u in units)
        {
            if (u.OwnerId != playerId) continue;
            if (u.Type == UnitType.Villager) dorf++;
            else soldaten++;
        }
        if (dorf > 0 || soldaten > 0)
            return -1;   // Es lebt noch etwas → weiter.
        if (training || affordable) return -1;   // Kosten der laufenden Ausbildung sind schon bezahlt.

        // Kein Dorf und keine Soldaten: geht ein neuer Dorfbewohner noch?
        if (resources != null && resources[Resource.Food] >= VillagerCost[Resource.Food])
            return -1;   // Ja, direkt ausbilden.

        if (hasMarket && relics != null && relics.Any(r => r.Home != null && r.Home.OwnerId == playerId)) return -1;   // Gold für Nahrung kommt von selbst.
        // Oder über den Markt: Holz/Stein verkaufen → Gold → ein Los Nahrung.
        if (hasMarket && market != null && resources != null)
        {
            int gold = resources[Resource.Gold]
                + (resources[Resource.Wood] / MarketPrices.LOT) * market.SellGain(Resource.Wood)
                + (resources[Resource.Stone] / MarketPrices.LOT) * market.SellGain(Resource.Stone);
            if (gold >= market.BuyCost(Resource.Food))
                return -1;   // Ja, über den Markt auffrischen.
        }

        return playerId;   // Echte Sackgasse → verloren.
    }

    /// <summary>
    /// Niederlag-Prüfung im Frame: ruft die Kernregel für beide Spieler
    /// auf und zeigt bei Treffer den End-Screen (nur wenn ScreenManager
    /// vorhanden ist, sonst bricht Headless-Tests ab). Einmal pro Spiel —
    /// _gameOverShown sichert das.
    /// </summary>
    internal void CheckDefeat()
    {
        if (_gameOverShown) return;

        // Der erste Treffer zählt.
        int loser = DefeatRule(units, tileMap.Buildings, 0, player1.Resources, tileMap.Market, player1.Ages.Current, tileMap.Relics);
        if (loser < 0) loser = DefeatRule(units, tileMap.Buildings, 1, player2.Resources, tileMap.Market, player2.Ages.Current, tileMap.Relics);
        if (loser < 0) return;

        _gameOverShown = true;
        int winnerId  = loser == 0 ? 1 : 0;
        Winner = winnerId;
        var winnerName = (winnerId == 0 ? player1 : player2).Name;
        var loserName  = (loser   == 0 ? player1 : player2).Name;

        // Musik: der Sieg- bzw. Niederlage-Einspieler unterbricht das laufende Lied
        // (docs/Musikliste.md, optional). Fehlt die Datei, bleibt es still.
        _music.PlayEinspieler(winnerId == 0 ? GameMusic.SIEG : GameMusic.NIEDERLAGE, GameMusicVolume());

        try
        {
            ShowHudMessage(Lang.F("{0} hat verloren - {1} gewonnen!", loserName, winnerName));
            ScreenManager?.AddScreen(EndScreen(winnerId), null);
        }
        catch (System.Exception ex)
        {
            // Headless-Tests haben keinen ScreenManager — die Regel selbst
            // hat schon funktioniert; nur die Anzeige fehlt.
            System.Diagnostics.Debug.WriteLine($"[CheckDefeat] Anzeige fehlte: {ex.Message}");
        }
    }

    /// <summary>Der Bildschirm am Spielende: Siegbild, wenn Spieler 0 gewonnen hat, sonst das der Niederlage.</summary>
    internal GameOverScreen EndScreen(int winnerId)
    {
        var winnerName = (winnerId == 0 ? player1 : player2).Name;
        var loserName  = (winnerId == 0 ? player2 : player1).Name;
        return new GameOverScreen(
            Lang.F("{0} gewonnen!", winnerName),
            Lang.F("{0}s Dorfzentrum ist zerstört - ein zweites ließ sich nicht bauen.", loserName),
            winnerId == 0);
    }

    /// <summary>
    /// Reiht im Stadtzentrum von Spieler 0 einen Dorfbewohner ein. Bezahlt
    /// wird sofort; ist die Warteschlange voll oder reicht die Nahrung nicht,
    /// erscheint ein kurzer Hinweis.
    /// </summary>
    private void TrainVillager()
    {
        // Ausgebildet wird im ausgewählten Stadtzentrum, nicht immer im ersten
        var townCenter = SelectedOwnTownCenter();
        if (townCenter == null)
        {
            ShowHudMessage(Lang.T("Erst das Stadtzentrum auswählen"));
            return;
        }

        // Die Prüfungen (Warteschlange, Rohstoffe) stecken jetzt in Train
        Train(townCenter, UnitType.Villager);
    }

    /// <summary>
    /// Bildet im Gebäude <paramref name="b"/> eine Einheit für Spieler 0 aus (P1).
    /// VERTRAG:
    /// - Nur in einem fertigen eigenen Gebäude (OwnerId 0, IsComplete), das laut Products
    ///   diese Einheit ausbildet (Building gleich b.Core.BuildingType, Unit gleich unit),
    ///   und erst ab deren Zeitalter (From kleiner oder gleich player1.Ages.Current); sonst
    ///   false, ohne Meldung.
    /// - Ist die Warteschlange voll (b.Training.Count >= TrainingQueue&lt;UnitType&gt;.MAX_LENGTH):
    ///   ShowHudMessage("Warteschlange voll"), false.
    /// - Sonst b.Training.Enqueue(unit, Cost, Seconds, player1.Resources); scheitert das an den
    ///   Rohstoffen: ShowHudMessage($"Nicht genug Rohstoffe ({CostText(Cost)})"), false.
    ///   Gelingt es: true.
    /// </summary>
    internal bool Train(Data.Building b, UnitType unit)
    {
        // Nur in einem fertigen eigenen Gebäude, das laut Products diese Einheit
        // ausbildet, und erst ab deren Zeitalter - sonst ohne Meldung
        var entry = Products.FirstOrDefault(p => p.Building == b.Core.BuildingType && p.Unit == unit);
        if (b.OwnerId != 0 || !b.IsComplete || entry == default || entry.From > player1.Ages.Current)
            return false;

        if (b.Training.Count >= AoE.Core.Economy.TrainingQueue<UnitType>.MAX_LENGTH)
        {
            ShowHudMessage(Lang.T("Warteschlange voll"));
            return false;
        }

        if (!b.Training.Enqueue(unit, entry.Cost, entry.Seconds, player1.Resources))
        {
            ShowHudMessage(Lang.F("Nicht genug Rohstoffe ({0})", CostText(entry.Cost)));
            return false;
        }
        return true;
    }

    /// <summary>
    /// Bricht im Gebäude <paramref name="b"/> bis zu <paramref name="count"/> eingereihte
    /// Einheiten der Art <paramref name="unit"/> für Spieler 0 ab - Klick auf ein
    /// Warteschlangen-Feld oder Rechtsklick auf die Ausbildungstaste (wie AoE II).
    /// VERTRAG:
    /// - Nur in einem eigenen Gebäude (b nicht null, OwnerId 0); sonst 0, nichts ändert sich.
    /// - Von hinten nach vorn, von der Stelle Math.Min(last, Training.Count - 1) bis zur Stelle
    ///   Math.Max(first, 0): jede Einheit der Art unit nimmt Training.CancelAt heraus und
    ///   erstattet ihre Kosten voll an player1.Resources, bis count abgebrochen sind. Die gerade
    ///   ausgebildete (Stelle 0) kommt so zuletzt an die Reihe; erst ihr Abbruch kostet
    ///   den Fortschritt.
    /// - Rückgabe: die Zahl der abgebrochenen Einheiten.
    /// </summary>
    internal int CancelTraining(Data.Building b, UnitType unit, int count, int first = 0, int last = int.MaxValue)
    {
        if (b == null || b.OwnerId != 0)
            return 0;
        // Von hinten nach vorn: was vor der Stelle i liegt, behält seine Stelle
        var queued = b.Training.Units;
        int cancelled = 0;
        for (int i = Math.Min(last, queued.Count - 1); i >= Math.Max(first, 0) && cancelled < count; i--)
        {
            if (queued[i] == unit && b.Training.CancelAt(i, player1.Resources))
                cancelled++;
        }
        return cancelled;
    }

    /// <summary>
    /// Beginnt im Gebäude <paramref name="b"/> die Forschung <paramref name="tech"/> für
    /// Spieler 0 (P2).
    /// VERTRAG:
    /// - Nur in einem fertigen eigenen Gebäude (OwnerId 0, IsComplete), in dem tech erforscht
    ///   wird (TechRules.BuildingOf(tech) gleich b.Core.BuildingType); sonst false, ohne Meldung.
    /// - Ist tech schon erforscht oder läuft schon (player1.Techs.IsResearched, IsPending) oder
    ///   ist es zu früh (TechRules.RequiredAgeOf(tech) später als player1.Ages.Current) oder fehlt der
    ///   Vorgänger (TechRules.PrerequisiteOf(tech)) - also nicht player1.Techs.CanStart: false,
    ///   ohne Meldung.
    /// - Forscht das Gebäude schon (b.Research.IsBusy) oder ist es ein Stadtzentrum, während
    ///   der Aufstieg läuft (player1.Ages.IsResearching): ShowHudMessage("Das Gebäude ist
    ///   beschäftigt"), false.
    /// - Sonst b.Research.TryStart(tech, player1.Ages.Current, player1.Techs, player1.Resources);
    ///   scheitert das an den Rohstoffen:
    ///   ShowHudMessage($"Nicht genug Rohstoffe ({CostText(TechRules.CostOf(tech))})"), false.
    ///   Gelingt es: true.
    /// </summary>
    internal bool Research(Data.Building b, Tech tech)
    {
        // Nur in einem fertigen eigenen Gebäude, in dem tech erforscht wird,
        // und erst ab dem Zeitalter der Forschung - sonst ohne Meldung
        if (b.OwnerId != 0 || !b.IsComplete || TechRules.BuildingOf(tech) != b.Core.BuildingType)
            return false;
        if (!player1.Techs.CanStart(tech, player1.Ages.Current))
            return false;

        // Forscht das Gebäude schon oder steigt das Stadtzentrum gerade auf:
        // es ist beschäftigt
        if (b.Research.IsBusy || (b.Core.BuildingType == BuildingType.TownCenter && player1.Ages.IsResearching))
        {
            ShowHudMessage(Lang.T("Das Gebäude ist beschäftigt"));
            return false;
        }

        // Kosten und Dauer kommen aus TechRules, bezahlt wird sofort
        if (!b.Research.TryStart(tech, player1.Ages.Current, player1.Techs, player1.Resources))
        {
            ShowHudMessage(Lang.F("Nicht genug Rohstoffe ({0})", CostText(TechRules.CostOf(tech))));
            return false;
        }
        return true;
    }

    /// <summary>
    /// Owner-generic Version der Ausbildung — die KI-Schnittstelle. Der
    /// menschliche Pfad (ohne Parameter) ruft <c>TrainVillager(0)</c>.
    /// </summary>
    internal bool TrainVillager(int ownerId)
    {
        var owner = ownerId == 0 ? player1 : player2;
        var townCenter = TownCenterOf(ownerId);
        if (townCenter == null) return false;
        if (townCenter.Training.Count >= AoE.Core.Economy.TrainingQueue<UnitType>.MAX_LENGTH)
            return false;
        return townCenter.Training.Enqueue(UnitType.Villager, VillagerCost,
                                           VILLAGER_TRAIN_SECONDS, owner.Resources);
    }

    /// <summary>
    /// Owner-generic Version der Soldatenausbildung — die KI-Schnittstelle.
    /// Bildet in <paramref name="b"/> die Einheit <paramref name="unit"/> aus,
    /// wenn das Gebäude laut <see cref="Products"/> diese Einheit ausbildet,
    /// sie fertig ist, das Zeitalter weit genug ist und die Rohstoffe reichen.
    /// false, wenn der Befehl abgelehnt wurde (ohne HUD-Meldung — die gehört
    /// der menschlichen Taste).
    /// </summary>
    internal bool TrainSoldierForOwner(int ownerId, Data.Building b, UnitType unit)
    {
        if (b.OwnerId != ownerId || !b.IsComplete) return false;
        var entry = Products.FirstOrDefault(p => p.Building == b.Core.BuildingType && p.Unit == unit);
        if (entry == default) return false;
        var owner = ownerId == 0 ? player1 : player2;
        if (entry.From > owner.Ages.Current) return false;
        if (b.Research.IsBusy) return false;     // das Gebäude forscht gerade
        if (b.Training.Count >= AoE.Core.Economy.TrainingQueue<UnitType>.MAX_LENGTH)
            return false;
        return b.Training.Enqueue(unit, entry.Cost, entry.Seconds, owner.Resources);
    }

    /// <summary>
    /// Handelt am Markt <paramref name="b"/> für Spieler 0 (F8): Tasten und Tastenkürzel des
    /// ausgewählten Markts.
    /// VERTRAG:
    /// - Nur an einem fertigen eigenen Markt (b nicht null, OwnerId 0, IsComplete, BuildingType
    ///   Market), nur für Nahrung, Holz, Stein (MarketPrices.IsGood) und mit
    ///   <paramref name="lots"/> &gt; 0; sonst 0, ohne Meldung, nichts ändert sich.
    /// - Sonst tileMap.Market.Trade(good, buy, lots, player1.Resources): bis zu lots Lose zu je
    ///   MarketPrices.LOT, jedes zum dann gültigen Kurs. Kam kein Los zustande:
    ///   ShowHudMessage - beim Kauf $"Nicht genug Gold ({BuyCost} Gold für 100 {Gut})", beim
    ///   Verkauf $"Nicht genug {Gut} (100 zum Verkaufen)".
    /// - Rückgabe: die Zahl der gehandelten Lose.
    /// </summary>
    internal int TradeAtMarket(Data.Building b, Resource good, bool buy, int lots)
    {
        if (b == null || b.OwnerId != 0 || !b.IsComplete || b.Core.BuildingType != BuildingType.Market
            || !MarketPrices.IsGood(good) || lots <= 0)
            return 0;
        var market = tileMap.Market;
        int cost = market.BuyCost(good);
        int done = market.Trade(good, buy, lots, player1.Resources);
        if (done == 0)
            ShowHudMessage(buy ? Lang.F("Nicht genug Gold ({0} Gold für 100 {1})", cost, ResourceName(good))
                               : Lang.F("Nicht genug {0} (100 zum Verkaufen)", ResourceName(good)));
        return done;
    }

    /// <summary>
    /// Owner-generic Version des Markthandels — die KI-Schnittstelle (F8). Ein Los von
    /// <paramref name="good"/> kaufen oder verkaufen, wenn <paramref name="ownerId"/> einen
    /// fertigen Markt hat; false, wenn der Handel abgelehnt wurde (ohne HUD-Meldung).
    /// </summary>
    internal bool TradeForOwner(int ownerId, Resource good, bool buy)
    {
        if (!tileMap.Buildings.Any(b => b.OwnerId == ownerId && b.IsComplete
                                        && b.Core.BuildingType == BuildingType.Market))
            return false;
        var owner = ownerId == 0 ? player1 : player2;
        return buy ? tileMap.Market.TryBuy(good, owner.Resources)
                   : tileMap.Market.TrySell(good, owner.Resources);
    }

    /// <summary>
    /// Das Gebäude, in dem Spieler <paramref name="ownerId"/> die Forschung <paramref name="tech"/> jetzt beginnen kann, sonst
    /// null - ohne Blick auf die Rohstoffe (KI-Schnittstelle).
    /// VERTRAG: null, wenn Techs.CanStart(tech, Ages.Current) des Spielers nicht gilt. Sonst unter seinen fertigen
    /// Gebäuden (OwnerId, IsComplete) vom Typ TechRules.BuildingOf(tech), die nicht forschen (Research.IsBusy), das mit der
    /// kürzesten Warteschlange (Training.Count, bei Gleichstand das erste); ein Stadtzentrum zählt nicht, solange
    /// der Aufstieg läuft (Ages.IsResearching).
    /// </summary>
    internal Data.Building ResearchSiteFor(int ownerId, Tech tech)
    {
        var owner = ownerId == 0 ? player1 : player2;
        if (!owner.Techs.CanStart(tech, owner.Ages.Current)) return null;

        return tileMap.Buildings
            .Where(b => b.OwnerId == ownerId && b.IsComplete
                && b.Core.BuildingType == TechRules.BuildingOf(tech)
                && !b.Research.IsBusy
                && !(b.Core.BuildingType == BuildingType.TownCenter && owner.Ages.IsResearching))
            .OrderBy(b => b.Training.Count)
            .FirstOrDefault();
    }

    /// <summary>
    /// Owner-generic Version der Forschung — die KI-Schnittstelle: beginnt <paramref name="tech"/> im Gebäude aus
    /// <see cref="ResearchSiteFor"/> und bezahlt sofort. false ohne HUD-Meldung, wenn keins frei ist oder die Rohstoffe fehlen.
    /// </summary>
    internal bool ResearchForOwner(int ownerId, Tech tech)
    {
        var site = ResearchSiteFor(ownerId, tech);
        if (site == null) return false;

        var owner = ownerId == 0 ? player1 : player2;
        return site.Research.TryStart(tech, owner.Ages.Current, owner.Techs, owner.Resources);
    }

    /// <summary>
    /// Owner-generic Version des Aufstiegs — die KI-Schnittstelle.
    /// </summary>
    internal bool AdvanceAge(int ownerId)
    {
        var owner = ownerId == 0 ? player1 : player2;
        var ages = owner.Ages;
        if (TownCenterOf(ownerId) == null) return false;
        if (TownCenterOf(ownerId).Research.IsBusy) return false;   // das Stadtzentrum forscht gerade (wie beim Spieler)
        if (ages.Target is { } target) return false;
        if (AgeRules.Next(ages.Current) is not { } next) return false;
        return ages.TryStart(owner.Resources);
    }

    /// <summary>
    /// Startet im Stadtzentrum von Spieler 0 den Aufstieg ins nächste Zeitalter
    /// (Taste A). Kosten und Dauer kommen aus AoE.Core (AgeRules), bezahlt wird
    /// sofort. Läuft schon ein Aufstieg, ist die Imperialzeit erreicht oder
    /// reichen die Rohstoffe nicht, erscheint ein kurzer Hinweis.
    /// </summary>
    private void AdvanceAge()
    {
        var ages = player1.Ages;
        // Aufstieg nur im ausgewählten Stadtzentrum, nicht immer im ersten
        if (SelectedOwnTownCenter() == null)
        {
            ShowHudMessage(Lang.T("Erst das Stadtzentrum auswählen"));
            return;
        }

        // Forscht das ausgewählte Stadtzentrum gerade, ist es beschäftigt (P2)
        if (SelectedOwnTownCenter().Research.IsBusy)
        {
            ShowHudMessage(Lang.T("Das Gebäude ist beschäftigt"));
            return;
        }

        if (ages.Target is { } target)
            ShowHudMessage(Lang.F("Aufstieg in die {0} läuft ({1} %)", Lang.T(AgeRules.NameOf(target)), (int)(ages.Progress * 100)));
        else if (AgeRules.Next(ages.Current) is not { } next)
            ShowHudMessage(Lang.T("Letztes Zeitalter erreicht"));
        else if (!ages.TryStart(player1.Resources))
            ShowHudMessage(Lang.F("{0} braucht {1}", Lang.T(AgeRules.NameOf(next)), CostText(AgeRules.CostOf(next))));
    }

    /// <summary>
    /// Aufstieg beider Spieler fortschreiben. Ist er fertig, gilt das neue
    /// Zeitalter, und die obere Leiste meldet es für Spieler 0. Bei jedem
    /// Aufstieg rücken die vorhandenen Trampelpfade zur neuen Weg-Stufe auf
    /// (C12): besser und besser mit jeder Zeit; danach bekommen alle Gebäude
    /// des Spielers ihren Weg bis ans Stadtzentrum (ConnectAllToRoads, C16, C16c).
    /// </summary>
    private void UpdateAges(float dt)
    {
        float dts = dt * _productionSpeed;
        if (player1.Ages.Update(dts))
        {
            ShowHudMessage(Lang.F("{0} erreicht", Lang.T(AgeRules.NameOf(player1.Ages.Current))));
            tileMap.UpgradeRoads(TileMap.LevelOfAge(player1.Ages.Current));
            ConnectAllToRoads(0);
        }
        if (player2.Ages.Update(dts))
        {
            tileMap.UpgradeRoads(TileMap.LevelOfAge(player2.Ages.Current));
            ConnectAllToRoads(1);
        }
    }

    private void ShowHudMessage(string text)
    {
        hudMessage = text;
        hudMessageTimer = HUD_MESSAGE_SECONDS;
    }

    /// <summary>
    /// Rückt die Jahreszeit zur Spielzeit vor (JZ3). Beginnt ein Winter, erfriert die Ernte auf
    /// allen Feldern; trug eines Getreide, sagt es die Leiste.
    /// </summary>
    internal void UpdateSeasons()
    {
        var before = tileMap.Season;
        // JZ6: festhalten, wie das Getreide vor dem Frost stand - es welkt danach noch sichtbar
        if (AoE.Core.World.SeasonRules.FrostAtWinterStart(tileMap.Season, tileMap.Seasons.At(_gameSeconds), tileMap.Climate))
            RememberWheatBeforeFrost();
        else if (_frostWheat != null && _gameSeconds - _frostAt >= FROST_WITHER_SECONDS)
            _frostWheat = null;
        if (tileMap.UpdateSeason(_gameSeconds) > 0)
            ShowHudMessage(Lang.T("Frost – die Ernte ist erfroren. Gesät wird erst wieder im Frühling"));
        // Eis, das trägt: im Winter über den See, bricht es im Frühling, ertrinkt, wer noch darauf steht
        if (tileMap.UpdateLakeIce(_gameSeconds))
            DrownOnBrokenIce();
        else if (before == AoE.Core.World.Season.Winter && tileMap.Season == AoE.Core.World.Season.Spring
                 && tileMap.LakeIceHolds && units.Any(u => u.OwnerId == 0 && OnLake(u)))
            ShowHudMessage(Lang.T(ICE_THAW_MESSAGE));
    }

    /// <summary>Warnung bei Frühlingsbeginn, wenn eigene Einheiten auf dem Eis stehen.</summary>
    internal const string ICE_THAW_MESSAGE = "Das Eis taut – runter vom See, bevor es bricht";

    /// <summary>Steht die Landeinheit auf einer Seekachel, die im Winter zufriert?</summary>
    private bool OnLake(Unit u)
        => u.State != UnitState.Dead && !u.IsShip
           && tileMap.IsFreezingLake((int)(u.Position.X / tileMap.TileSize), (int)(u.Position.Y / tileMap.TileSize));

    /// <summary>
    /// Das Eis ist gebrochen: jede Landeinheit, die noch auf dem See steht, ertrinkt (beide Seiten).
    /// Für eigene Einheiten sagt es die Leiste.
    /// </summary>
    private void DrownOnBrokenIce()
    {
        int own = 0;
        foreach (var u in units.Where(OnLake).ToList())
        {
            if (u.OwnerId == 0) own++;
            DestroyUnit(u);
        }
        if (own > 0)
            ShowHudMessage(own == 1 ? Lang.T("Das Eis ist gebrochen – eine Einheit ist ertrunken")
                                    : Lang.F("Das Eis ist gebrochen – {0} Einheiten sind ertrunken", own));
    }

    /// <summary>Hinweis, warum im Winter keine Farm geht, mit der Zeit bis zum Frühling (JZ3).</summary>
    private string WinterFarmMessage()
    {
        double rest = tileMap.Seasons.SecondsUntil(AoE.Core.World.Season.Spring, _gameSeconds);
        var span = TimeSpan.FromSeconds(Math.Ceiling(double.IsFinite(rest) ? rest : 0));
        return Lang.F("Im Winter wird nicht gesät – Frühling in {0}:{1:00}", (int)span.TotalMinutes, span.Seconds);
    }

    // Fertige Einheiten, die am Gebäude noch keinen Platz fanden (ein Schiff braucht offenes
    // Wasser ohne anderes Schiff darauf) - sie erscheinen, sobald einer frei wird
    private readonly Dictionary<Building, UnitType> _waitingSpawn = new();

    /// <summary>
    /// Bildet in allen Gebäuden aus. Ist die Bevölkerungsgrenze erreicht,
    /// steht die Ausbildung still (TrainingQueue.IsBlocked). Ein fertiger
    /// Dorfbewohner erscheint auf der nächsten freien Kachel am Gebäude.
    /// VERTRAG (zusätzlich): findet die fertige Einheit keinen Platz (SpawnCell bzw. ShipSpawnCell
    /// null), geht sie nicht verloren - sie wartet am Gebäude (_waitingSpawn), das so lange nicht
    /// weiter ausbildet, und erscheint im ersten Update, in dem ein Platz frei ist.
    /// </summary>
    private void UpdateTraining(float dt)
    {
        float dts = dt * _productionSpeed;
        if (_waitingSpawn.Count > 0)
            foreach (var gone in _waitingSpawn.Keys.Where(b => !tileMap.Buildings.Contains(b)).ToList())
                _waitingSpawn.Remove(gone);
        foreach (var building in tileMap.Buildings)
        {
            var player = building.OwnerId == 0 ? player1 : player2;
            if (_waitingSpawn.TryGetValue(building, out var waiting))
            {
                if (Spawn(building, waiting, player))
                    _waitingSpawn.Remove(building);
                continue;
            }
            // Während des Aufstiegs forscht das Stadtzentrum und bildet nicht aus
            if (player.Ages.IsResearching && building.Core.BuildingType == BuildingType.TownCenter)
                continue;
            // Forscht das Gebäude gerade, bildet es nicht aus (P2)
            if (building.Research.IsBusy)
                continue;
            // Die fertige Einheit aufheben: sie erscheint am Gebäude (P1).
            // F15: Belagerungsgeräte belegen mehrere Plätze — die Warteschlange
            // bildet nur aus, wenn der Bedarf der vordersten Einheit noch passt.
            // Wehrpflicht (F17), Soldaten sind schneller ausgebildet.
            if (!building.Training.Update(dts * TechEffects.TrainingFactor(
                player.Techs, building.Core.BuildingType), player.PopulationCount, player.PopulationLimit,
                    t => CoreUnits.PopulationSlots(t), out var finished))
                continue;

            if (!Spawn(building, finished, player))
                _waitingSpawn[building] = finished;   // rundum zugestellt - sie wartet
        }
    }

    /// <summary>Setzt eine fertige Einheit an ihr Gebäude (Schiffe aufs Wasser davor); false, wenn
    /// dort kein Platz frei ist.</summary>
    private bool Spawn(Building building, UnitType type, Player player)
    {
        var cell = Unit.IsShipType(type)
            ? ShipSpawnCell(building)
            : SpawnCell(building);
        if (cell == null)
            return false;
        // Statt eines Dorfbewohners erscheint die ausgebildete Einheit (P1)
        var unit = tileMap.AddUnit(type, (int)cell.Value.X, (int)cell.Value.Y, building.OwnerId);
        player.AddUnit(unit);
        // Was der Spieler schon erforscht hat, gilt auch für die neue Einheit (P2)
        TechEffects.ApplyAll(player.Techs, unit.Core);
        // Ein Fischerboot fährt gleich zum nächsten Schwarm, statt untätig am Hafen zu warten
        if (type == UnitType.FishingBoat)
            SendBoatFishing(unit);
        return true;
    }

    /// <summary>
    /// Forscht in allen Gebäuden (P2).
    /// VERTRAG: für jedes Gebäude b in tileMap.Buildings, für das
    /// b.Research.Update(dt, Techs seines Besitzers, out var tech) true liefert (Besitzer 0 ist
    /// player1, sonst player2): TechEffects.Apply(tech, ...) einmal auf den Core jeder Einheit
    /// in units und jedes Gebäudes in tileMap.Buildings desselben Besitzers (OwnerId gleich
    /// b.OwnerId) - ab jetzt gilt die Wirkung für alles, was er schon hat. Bei Besitzer 0
    /// meldet die Leiste "{TechRules.NameOf(tech)} erforscht" (ShowHudMessage).
    /// </summary>
    private void UpdateResearch(float dt)
    {
        foreach (var b in tileMap.Buildings)
        {
            var owner = b.OwnerId == 0 ? player1 : player2;
            // Forscht das Gebäude und ist die Forschung fertig?
            if (!b.Research.Update(dt * _productionSpeed, owner.Techs, out var tech))
                continue;

            // Die fertige Forschung wirkt auf alles, was der Spieler hat und
            // noch bekommt: jede Einheit und jedes Gebäude desselben Besitzers
            foreach (var unit in units.Where(u => u.OwnerId == b.OwnerId))
                TechEffects.Apply(tech, unit.Core);
            foreach (var building in tileMap.Buildings.Where(x => x.OwnerId == b.OwnerId))
                TechEffects.Apply(tech, building.Core);

            // Für Spieler 0 meldet die Leiste die fertige Forschung
            if (b.OwnerId == 0)
                ShowHudMessage(Lang.F("{0} erforscht", Lang.T(TechRules.NameOf(tech))));
        }
    }

    /// <summary>
    /// Nächste freie Kachel rund um ein Gebäude: Ring um Ring nach außen,
    /// höchstens 8 Kacheln weit, jeweils zeilenweise von oben links. Frei
    /// heißt begehbar und ohne Einheit darauf. null, wenn keine frei ist.
    /// </summary>
    private Vector2? SpawnCell(Building building)
    {
        for (int r = 1; r <= 8; r++)
        {
            int left = building.X - r, right = building.X + building.Width - 1 + r;
            int top = building.Y - r, bottom = building.Y + building.Height - 1 + r;
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    // Nur der Rand des Rings, das Innere ist schon geprüft
                    if (x != left && x != right && y != top && y != bottom)
                        continue;
                    var cell = new Vector2(x, y);
                    if (tileMap.IsWalkable(x, y) && !units.Any(u => WorldToGrid(u.Position) == cell))
                        return cell;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Ob ein Gebäude dieses Typs mit der linken oberen Ecke auf
    /// <paramref name="cell"/> Platz hat: freie, bebaubare Fläche
    /// (TileMap.CanPlaceBuilding), schon einmal gesehen und ohne Einheit
    /// darauf. Ruft mit <c>ownerId = 0</c>.
    /// </summary>
    private bool CanPlace(BuildingType type, Vector2 cell) => CanPlace(0, type, cell);

    /// <summary>
    /// Owner-generic Version — die KI-Schnittstelle.
    /// </summary>
    internal bool CanPlace(int ownerId, BuildingType type, Vector2 cell)
    {
        int x = (int)cell.X, y = (int)cell.Y, size = BuildingRules.SizeOf(type);
        // Der Hafen steht am Strand, halb im Wasser (TileMap.CanPlaceDock), alles andere auf Land
        if (type == BuildingType.Dock ? !DockFits(cell, size) : !tileMap.CanPlaceBuilding(x, y, size))
            return false;
        for (int bx = x; bx < x + size; bx++)
            for (int by = y; by < y + size; by++)
                if (!tileMap.IsTileExplored(bx, by, ownerId) || tileMap.RelicAt(bx, by) != null)
                    return false;   // nie Gesehenes; und auf einer Reliquie (F16) steht nichts
        return !units.Any(u =>
        {
            if (u.OwnerId != ownerId) return false;
            var c = WorldToGrid(u.Position);
            return c.X >= x && c.X < x + size && c.Y >= y && c.Y < y + size;
        });
    }

    /// <summary>
    /// Legt eine Baustelle mit der linken oberen Ecke auf
    /// <paramref name="cell"/> an und bezahlt sie; die ausgewählten
    /// Dorfbewohner gehen bauen. Passt das Gebäude nicht hin oder reichen die
    /// Rohstoffe nicht, bleibt der Setzmodus an und ein Hinweis erscheint.
    /// </summary>
    private void PlaceBuilding(BuildingType type, Vector2 cell)
    {
        // 1) Platz nicht frei ODER Stadtzentrum (es gibt genau EINES — das
        //    Start-Dorfzentrum, PlaceBuildingFor verbietet es): generische
        //    Meldung, der Nutzer sieht ja, wo er hinwollte.
        if (type == BuildingType.TownCenter || !CanPlace(0, type, cell))
        {
            ShowHudMessage(Lang.T("Hier kann nicht gebaut werden"));
            return;
        }
        // JZ3: im Winter wird nicht gesät (der Setzmodus kann aus dem Herbst stammen)
        if (type == BuildingType.Farm && !tileMap.CanSow)
        {
            ShowHudMessage(WinterFarmMessage());
            placing = null;
            return;
        }

        // 2) Rohstoffe fehlen: die fehlenden Mengen benennen, statt
        //    „Hier kann nicht gebaut werden" zu melden (Nutzer 2026-10-11:
        //    „Macht keinen Sinn wenn einfach bestimmte Rohstoffe fehlen").
        var cost = BuildingRules.CostOf(type);
        if (!player1.Resources.HasEnough(cost))
        {
            var fehlt = new System.Collections.Generic.List<string>();
            foreach (var (res, amt) in cost)
            {
                int habe = player1.Resources[res];
                if (habe < amt)
                    fehlt.Add($"{amt} {ResourceName(res)}");
            }
            ShowHudMessage(Lang.T("Fehlende Rohstoffe: ") + string.Join(" + ", fehlt));
            return;
        }

        // 3) Platz + Rohstoffe ok — bauen lassen (KI-Logik in PlaceBuildingFor).
        PlaceBuildingFor(0, type, cell,
                         selectedUnits.Where(u => u.OwnerId == 0).ToList());
    }

    /// <summary>
    /// Owner-generic Baustelle anlegen, bezahlen und die übergebenen
    /// Dorfbewohner schicken — die KI-Schnittstelle. Rückgabe
    /// false, wenn der Platz nicht passt oder die Rohstoffe fehlen.
    /// </summary>
    internal bool PlaceBuildingFor(int ownerId, BuildingType type, Vector2 cell, List<Unit> builders)
    {
        // Dorfzentrum: es gibt genau EINES — das Start-Dorfzentrum. Man kann
        // kein zweites bauen und kein neues, wenn das alte fällt. Damit ist
        // „Dorfzentrum weg" endgültig die Niederlage (DefeatRule): wer ohne
        // Dorfzentrum dasteht, hat verloren und kann die Seite nicht mehr
        // weiterführen (keine Dorfbewohner-Quelle mehr).
        if (type == BuildingType.TownCenter)
            return false;

        if (!CanPlace(ownerId, type, cell))
            return false;
        // JZ3: im Winter keine neue Farm - für Spieler und KI gleich
        if (type == BuildingType.Farm && !tileMap.CanSow)
            return false;
        var owner = ownerId == 0 ? player1 : player2;
        var cost = BuildingRules.CostOf(type);
        if (!owner.Resources.PayCost(cost))
            return false;
        if (ownerId == 0)
        {
            // Nach einem Mauerstück bleibt der Setzmodus an, damit der Spieler
            // mit weiteren Klicks eine Mauerreihe legt; nach jedem anderen
            // Gebäude wird er wie bisher ausgeschaltet.
            if (type != BuildingType.PalisadeWall && type != BuildingType.StoneWall)
                placing = null;   // Setzmodus nur für die menschliche Spielweise
        }

        var villagers = builders.Where(u => u.Core is CoreVillager).ToList();

        // Farm: kein Gebäude, das man baut — ein 3×3-Feld, das man anlegt und
        // das wächst. Die angegebenen Dorfbewohner werden sofort dazu geschickt.
        if (type == BuildingType.Farm)
        {
            // Pferdekummet (P2): die Kachel trägt mehr Vorrat als der Standard
            tileMap.PlantCrop((int)cell.X, (int)cell.Y, BuildingRules.SizeOf(type), TechEffects.FarmFood(owner.Techs, TileMap.FARM_FOOD));
            HarvestFarm((int)cell.X, (int)cell.Y, villagers);
            return true;
        }

        if (!string.IsNullOrEmpty(BuildingNameOrNull(type)))
        {
            // Der Hafen verdrängt Fischschwärme auf seiner Grundfläche (TileMap.CanPlaceDock)
            if (type == BuildingType.Dock)
                tileMap.ClearFish((int)cell.X, (int)cell.Y, BuildingRules.SizeOf(type));
            var site = tileMap.AddBuilding((int)cell.X, (int)cell.Y, BuildingName(type), ownerId, BuildingRules.SizeOf(type));
            site.Construction = new Construction(BuildingRules.BuildSecondsOf(type));
            // Maurerkunst (P2): gilt auch für neue Gebäude
            TechEffects.ApplyAll(owner.Techs, site.Core);
            foreach (var unit in villagers)
                AssignBuilder(unit, site);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Name eines Gebäudetyps aus dem Baumenü, oder null, falls das Gebäude
    /// (noch) nicht im Menü ist — dann kann die KI es nicht bauen.
    /// </summary>
    private static string BuildingNameOrNull(BuildingType type)
    {
        foreach (var entry in BuildMenu)
            if (entry.Type == type) return entry.Name;
        return null;
    }

    /// <summary>
    /// Schickt die ausgewählten Dorfbewohner an das frisch angelegte Feld: jeder
    /// bekommt seine eigene Kachel (je Feldkachel ein Bauer, Nutzer 2026-11-01),
    /// die Mitte zuerst, dann die ihr nächsten; danach nimmt er - über den üblichen
    /// Sammelauftrag - die nächste freie volle Kachel. Wie bei jeder anderen
    /// Nahrungsquelle bleibt die mitgebrachte Traglast erhalten. Wer keine Kachel
    /// mehr bekommt, geht wie bei einem Klick aufs volle Feld (IssueCommand).
    /// </summary>
    private void HarvestFarm(int x, int y, List<Unit> villagers)
    {
        var rest = new List<Unit>();
        foreach (var v in villagers)
        {
            // Mitte des Felds zuerst, garantiert Getreide
            if (tileMap.FreeFarmTile(x + 1, y + 1, v, GatherJob.SEARCH_RADIUS) is not { } free)
            {
                rest.Add(v);
                continue;
            }
            var source = new CorePosition(free.X, free.Y);
            if (v.Job != null && v.Job.Resource == Resource.Food)
                v.Job = new GatherJob(v.OwnerId, Resource.Food, source, v.Job.Carrying);
            else
                v.Job = new GatherJob(v.OwnerId, Resource.Food, source);
            FollowJob(v);
        }
        if (rest.Count > 0)
            IssueCommand(rest[0].OwnerId, rest, new Vector2(x + 1, y + 1));
    }

    /// <summary>Name eines Gebäudetyps aus dem Baumenü, etwa „Mühle".</summary>
    private static string BuildingName(BuildingType type) => BuildMenu.First(e => e.Type == type).Name;

    /// <summary>Kosten als Text, etwa „275 Holz, 100 Stein".</summary>
    private static string CostText(Dictionary<Resource, int> cost)
        => string.Join(", ", cost.Select(c => $"{c.Value} {ResourceName(c.Key)}"));

    /// <summary>Das Gebäude, das die Kachel bedeckt, oder null.</summary>
    private Building BuildingAt(Vector2 cell)
        => tileMap.Buildings.FirstOrDefault(b => cell.X >= b.X && cell.X < b.X + b.Width
                                               && cell.Y >= b.Y && cell.Y < b.Y + b.Height);

    /// <summary>
    /// Schickt einen Dorfbewohner an eine Baustelle: ein laufender
    /// Sammelauftrag endet, er läuft auf eine Kachel am Rand und baut dort
    /// (UpdateConstruction). Ist kein Rand erreichbar, wird er untätig.
    /// VERTRAG (zusätzlich): unter den Randkacheln zählen zuerst nur die, die er zu Fuß erreicht
    /// (TileMap.WalkReach von seiner Kachel aus) - am Hafen schneiden Wasser und Gebäude sonst eine
    /// Seite ab, und er liefe die bevorzugte, aber unerreichbare Seite an; erst wenn keine davon
    /// begehbar ist, gilt SiteStandCell ohne diese Einschränkung.
    /// </summary>
    internal void AssignBuilder(Unit unit, Building site)
    {
        unit.Job = null;
        unit.BuildSite = site;
        var at = WorldToGrid(unit.Position);
        var reach = tileMap.WalkReach(new Point((int)at.X, (int)at.Y), WALK_REACH_LIMIT);
        var stand = SiteStandCell(site, unit, reach) ?? SiteStandCell(site, unit);
        if (stand != null)
        {
            // Der Arbeitsstandpunkt: eine viertel Kachel von der Wand entfernt —
            // näher als die frühere halbe Kachel, immer auf der eigenen
            // (begehbaren) Ringkachel.
            var standPoint = BuildStandPoint(site, stand.Value);
            unit.TargetPosition = standPoint;
            unit.Path = tileMap.FindPath(unit.Position, standPoint);
            if (unit.Path.Count > 0)
            {
                unit.State = UnitState.Moving;
                return;
            }
            if (WorldToGrid(unit.Position) == stand.Value)
            {
                // Schon auf der richtigen Kachel: die letzten Pixel direkt,
                // sonst an die Wand.
                if (Vector2.Distance(unit.Position, standPoint) >= 2f)
                {
                    unit.Path = new List<Vector2> { standPoint };
                    unit.State = UnitState.Moving;
                }
                else
                    unit.State = UnitState.Building;   // steht schon dort
                return;
            }
        }
        unit.BuildSite = null;
        unit.State = UnitState.Idle;
    }

    /// <summary>So viele Kacheln sucht AssignBuilder höchstens ab, um zu wissen, was ein
    /// Dorfbewohner zu Fuß erreicht - mehr als jede Insel und jedes Stück Festland, das er
    /// sinnvoll ablaufen würde.</summary>
    private const int WALK_REACH_LIMIT = 20000;

    /// <summary>
    /// Begehbare Kachel direkt am Rand einer Baustelle, die dem Dorfbewohner
    /// am nächsten liegt. Kacheln, auf die schon ein anderer Bauarbeiter
    /// derselben Baustelle zuläuft, kommen nur dran, wenn keine andere frei
    /// ist - so verteilen sich mehrere um das Gebäude. null, wenn keine
    /// Randkachel begehbar ist.
    /// VERTRAG (zusätzlich): Kacheln links und rechts der Baustelle (Spalten
    /// site.X - 1 und site.X + site.Width) gehen allen anderen vor - die Figuren
    /// zeigen sich nur von der Seite und hämmern sonst ins Leere; erst wenn dort
    /// keine begehbar ist, kommen die Reihen darüber und darunter dran. Ist
    /// <paramref name="allowed"/> gesetzt, zählen nur Kacheln daraus.
    /// </summary>
    private Vector2? SiteStandCell(Building site, Unit unit, ISet<Point> allowed = null)
    {
        Vector2? best = null, bestFree = null;
        float bestDistance = float.MaxValue, bestFreeDistance = float.MaxValue;
        for (int x = site.X - 1; x <= site.X + site.Width; x++)
        {
            for (int y = site.Y - 1; y <= site.Y + site.Height; y++)
            {
                bool onRing = x == site.X - 1 || x == site.X + site.Width
                           || y == site.Y - 1 || y == site.Y + site.Height;
                if (!onRing || !tileMap.IsWalkable(x, y) || allowed?.Contains(new Point(x, y)) == false)
                    continue;

                var cell = new Vector2(x, y);
                float distance = Vector2.DistanceSquared(GridToWorld(cell), unit.Position);
                // Kacheln, die nicht links oder rechts der Baustelle liegen,
                // zurückstellen: die Figuren zeigen sich nur von der Seite und
                // hämmern sonst seitlich ins Leere - erst wenn dort keine
                // begehbar ist, kommen die Reihen darüber und darunter dran.
                if (x != site.X - 1 && x != site.X + site.Width)
                    distance += 1e9f;
                if (distance < bestDistance)
                {
                    best = cell;
                    bestDistance = distance;
                }
                bool taken = units.Any(u => u != unit && u.BuildSite == site
                                            && WorldToGrid(u.TargetPosition) == cell);
                if (!taken && distance < bestFreeDistance)
                {
                    bestFree = cell;
                    bestFreeDistance = distance;
                }
            }
        }
        return bestFree ?? best;
    }

    /// <summary>
    /// Baut an allen Baustellen. Es zählen nur Dorfbewohner, die dort schon
    /// arbeiten (Zustand Building) - wer noch hinläuft, baut noch nicht. Ist
    /// ein Gebäude fertig, verliert es seine Baustelle, FinishConstruction
    /// schickt die Erbauer weiter, und ab der Feudalzeit legt ConnectToRoads
    /// seinen Weg bis ans Stadtzentrum (C16, C16c).
    /// </summary>
    private void UpdateConstruction(float dt)
    {
        foreach (var site in tileMap.Buildings.Where(b => !b.IsComplete).ToList())
        {
            int builders = units.Count(u => u.BuildSite == site && u.State == UnitState.Building);
            // Tretkran (F17). Reparaturen bleiben, wie sie sind.
            if (site.Construction.Update(dt * _productionSpeed * TechEffects.BuildFactor(
                site.OwnerId == 0 ? player1.Techs : player2.Techs), builders))
            {
                site.Construction = null;
                FinishConstruction(site);
                // Ab der Feudalzeit bekommt das fertige Gebäude seinen Weg (C16)
                ConnectToRoads(site);
            }
        }
    }

    /// <summary>
    /// Ein Gebäude ist fertig: seine Erbauer hören auf, auch die, die noch
    /// hinlaufen. Wer ein Lager gebaut hat, sammelt gleich die passende
    /// Ressource in der Nähe - Holzfällerlager Holz, Bergbaulager das nähere
    /// von Gold und Stein, Mühle Nahrung. Wer nichts zu sammeln hat, baut an der
    /// nächsten unfertigen eigenen Baustelle weiter (NearestUnfinishedSite) - so
    /// werden liegengebliebene Baustellen nebenbei fertig. Sonst werden die
    /// Erbauer untätig.
    /// </summary>
    private void FinishConstruction(Building site)
    {
        var center = new CorePosition(site.X + site.Width / 2, site.Y + site.Height / 2);
        CorePosition? source = null;
        var resource = Resource.Food;
        foreach (var candidate in ResourcesFor(site.Core.BuildingType))
        {
            var found = gatherWorld.FindNearestSource(center, candidate, GatherJob.SEARCH_RADIUS);
            if (found != null && (source == null
                                  || found.Value.DistanceSquared(center) < source.Value.DistanceSquared(center)))
            {
                source = found;
                resource = candidate;
            }
        }

        var nextSite = source == null ? NearestUnfinishedSite(site) : null;
        bool onField = source is { } s && tileMap.GetTile(s.X, s.Y) is { Farm: true };
        foreach (var unit in units.Where(u => u.BuildSite == site).ToList())
        {
            unit.BuildSite = null;
            unit.Path.Clear();
            // Auf einem Feld bekommt jeder Erbauer seine eigene Kachel (je Feldkachel ein Bauer)
            var mine = !onField ? source
                : tileMap.FreeFarmTile(source.Value.X, source.Value.Y, unit, GatherJob.SEARCH_RADIUS) is { } free
                    ? new CorePosition(free.X, free.Y) : null;
            if (mine != null)
            {
                unit.Job = new GatherJob(unit.OwnerId, resource, mine.Value);
                FollowJob(unit);
            }
            else if (nextSite != null)
            {
                AssignBuilder(unit, nextSite);
            }
            else
            {
                unit.State = UnitState.Idle;
            }
        }
    }

    /// <summary>
    /// Wege von Gebäuden (C16, C16c): ab der Feudalzeit seines Besitzers bekommt ein fertiges
    /// Gebäude einen Weg bis ans Stadtzentrum (TileMap.ConnectBuilding) - in der Dunklen
    /// Zeit noch nicht. Mauern bleiben ohne Weg.
    /// VERTRAG: nichts, wenn !b.IsComplete, wenn TileMap.LevelOfAge(AgeOf(b.OwnerId)) &lt; 1
    /// oder wenn b.Core.BuildingType PalisadeWall oder StoneWall ist; sonst
    /// tileMap.ConnectBuilding(b, Math.Max(tileMap.CurrentRoadLevel, TileMap.LevelOfAge(AgeOf(b.OwnerId))));
    /// danach ConnectDoorRoad(b), falls die Türweite noch offen steht (T16).
    /// </summary>
    private void ConnectToRoads(Building b)
    {
        // In der Dunklen Zeit (Stufe 0) gibt es noch keine Wege, und Mauern
        // bleiben ohne Weg
        if (!b.IsComplete || TileMap.LevelOfAge(AgeOf(b.OwnerId)) < 1
            || b.Core.BuildingType == BuildingType.PalisadeWall
            || b.Core.BuildingType == BuildingType.StoneWall
            || b.Core.BuildingType == BuildingType.Dock)   // auf dem Wasser kein Weg
            return;
        tileMap.ConnectBuilding(b, Math.Max(tileMap.CurrentRoadLevel, TileMap.LevelOfAge(AgeOf(b.OwnerId))));
        // T16: die Straße endet nicht vor der Tür, sondern führt noch unter das Gebäude
        ConnectDoorRoad(b);
    }

    /// <summary>
    /// Beim Zeitaufstieg (C16): alle Gebäude des Spielers bekommen ihren Weg, die dem
    /// Stadtzentrum nächsten zuerst - so docken die weiter entfernten an die Wege der
    /// näheren an, statt jedes für sich zum Stadtzentrum zu laufen.
    /// VERTRAG: tc = TownCenterOf(ownerId); alle Gebäude aus tileMap.Buildings mit OwnerId ==
    /// ownerId als eigene Liste (ToList), sortiert aufsteigend nach dem Quadrat des Abstands
    /// ihrer Mitte (X + Width / 2f, Y + Height / 2f) zur Mitte von tc (ohne Stadtzentrum: in der
    /// Reihenfolge von tileMap.Buildings); für jedes ConnectToRoads(b) - das prüft Zeitalter,
    /// Fertigstellung und Mauern selbst.
    /// </summary>
    private void ConnectAllToRoads(int ownerId)
    {
        // Die dem Stadtzentrum nächsten Gebäude zuerst: die weiter entfernten
        // docken an die Wege der näheren an, statt jedes für sich zum
        // Stadtzentrum zu laufen
        var tc = TownCenterOf(ownerId);
        var buildings = tileMap.Buildings.Where(b => b.OwnerId == ownerId).ToList();
        if (tc != null)
        {
            var tcCenter = new Vector2(tc.X + tc.Width / 2f, tc.Y + tc.Height / 2f);
            buildings = buildings.OrderBy(b =>
            {
                var center = new Vector2(b.X + b.Width / 2f, b.Y + b.Height / 2f);
                return Vector2.DistanceSquared(center, tcCenter);
            }).ToList();
        }
        foreach (var b in buildings)
            ConnectToRoads(b);
    }

    /// <summary>
    /// So weit (in Kacheln, Mitte zu Mitte) suchen Erbauer nach der nächsten
    /// unfertigen Baustelle - derselbe Umkreis wie beim Sammeln.
    /// </summary>
    private const int SITE_SEARCH_RADIUS = GatherJob.SEARCH_RADIUS;

    /// <summary>
    /// Repariert alle Gebäude mit einem Reparatur-Auftrag. Es zählen nur
    /// Dorfbewohner, die dort schon arbeiten (Zustand Building) - wer noch
    /// hinläuft, repariert noch nicht. Steht kein Arbeiter, steht der Auftrag
    /// still (SpeedFactor 0), bis wieder jemand kommt. Ist die Reparatur
    /// fertig, ist das Gebäude wieder vollstandig (HpAt(1) = MaxHealth), und
    /// ReleaseRepairers schickt die Arbeiter weiter.
    /// </summary>
    private void UpdateRepair(float dt)
    {
        foreach (var b in tileMap.Buildings.Where(b => b.Repair != null).ToList())
        {
            var repair = b.Repair;
            int repairers = units.Count(u => u.BuildSite == b && u.State == UnitState.Building);
            if (repair.Update(dt * _productionSpeed, repairers))
            {
                b.Health = Math.Min(b.MaxHealth, repair.HpAt(repair.Progress, b.MaxHealth));
                b.Repair = null;
                ReleaseRepairers(b);
            }
            else if (repairers > 0)
            {
                // Teilfortschritt: die Standfestigkeit steigt mit dem Fortschritt,
                // nie über die der Baseline (Startpunkt + Auftrag) hinaus.
                int targetHp = repair.HpAt(repair.Progress, b.MaxHealth);
                if (targetHp > b.Health)
                    b.Health = Math.Min(b.MaxHealth, targetHp);
            }
        }
    }

    /// <summary>
    /// Eine Reparatur ist fertig: die Arbeiter hören auf und gehen zur nächsten
    /// unfertigen eigenen Baustelle, wenn es eine gibt; sonst werden sie untätig.
    /// </summary>
    private void ReleaseRepairers(Building b)
    {
        var nextSite = NearestUnfinishedSite(b);
        foreach (var unit in units.Where(u => u.BuildSite == b).ToList())
        {
            unit.BuildSite = null;
            unit.Path.Clear();
            if (nextSite != null)
                AssignBuilder(unit, nextSite);
            else
                unit.State = UnitState.Idle;
        }
    }

    /// <summary>
    /// Owner-generic Reparaturbefehl: das Gebäude muss fertig gebaut sein und
    /// Schaden haben (Health unter MaxHealth). Die Kosten — anteilig zum
    /// fehlenden Schadensvolumen (Baupreis × fehlender Anteil, je Rohstoff
    /// mindestens 1) — werden dem Besitzer VOR dem Auftrag einmalig abgezogen,
    /// wie beim Bauen; kommen sie nicht zusammen, gibt es false und es wird
    /// nicht repariert. Ist der Auftrag bereits angelegt (Worker dazukommen),
    /// kostet es nichts Mehr. <paramref name="workers"/> liefert die
    /// Dorfbewohner, die geschickt werden (nur CoreVillager desselben
    /// Eigentümers, wie AssignBuilder). Rückgabe true, wenn der Auftrag
    /// angelegt (oder beigetreten) wurde.
    /// </summary>
    internal bool RepairBuildingFor(int ownerId, Building target, List<Unit> workers)
    {
        if (target == null || target.OwnerId != ownerId)
            return false;
        if (!target.IsComplete)
            return false;   // Baustellen werden an der Baustelle fertig, nicht repariert
        if (target.Health >= target.MaxHealth)
            return false;   // kein Schaden — nichts zu reparieren (und nichts zu zahlen)

        if (target.Repair == null)
        {
            var owner = ownerId == 0 ? player1 : player2;
            var cost = BuildingRules.RepairCostOf(target.Core.BuildingType, target.Health, target.MaxHealth);
            if (!owner.Resources.PayCost(cost))
            {
                if (ownerId == 0)
                {
                    var fehlt = new List<string>();
                    foreach (var (res, amt) in cost)
                        if (owner.Resources[res] < amt)
                            fehlt.Add($"{amt} {ResourceName(res)}");
                    ShowHudMessage(Lang.F("Zur Reparatur fehlen: {0}", string.Join(" + ", fehlt)));
                }
                return false;
            }
            target.Repair = new AoE.Core.Economy.Repair(
                BuildingRules.RepairSecondsOf(target.Core.BuildingType, target.Health, target.MaxHealth),
                target.MaxHealth - target.Health);
            if (ownerId == 0)
                ShowHudMessage(Lang.F("{0} wird repariert ({1})", Lang.T(target.Type), CostText(cost)));
        }

        var villagers = (workers ?? new List<Unit>())
            .Where(u => u.OwnerId == ownerId && u.Core is CoreVillager).ToList();
        foreach (var u in villagers)
            AssignBuilder(u, target);
        return true;
    }

    /// <summary>
    /// Die unfertige Baustelle desselben Spielers, deren Mitte der Mitte von
    /// <paramref name="from"/> am nächsten liegt, höchstens SITE_SEARCH_RADIUS
    /// Kacheln entfernt, oder null.
    /// </summary>
    private Building NearestUnfinishedSite(Building from)
    {
        var center = new Vector2(from.X + from.Width / 2f, from.Y + from.Height / 2f);
        Building best = null;
        float bestDistance = SITE_SEARCH_RADIUS;
        foreach (var b in tileMap.Buildings)
        {
            if (b == from || b.OwnerId != from.OwnerId || b.IsComplete)
                continue;
            float distance = Vector2.Distance(center, new Vector2(b.X + b.Width / 2f, b.Y + b.Height / 2f));
            if (distance <= bestDistance)
            {
                best = b;
                bestDistance = distance;
            }
        }
        return best;
    }

    /// <summary>Was die Erbauer eines Lagers danach sammeln; leer bei anderen Gebäuden.</summary>
    private static Resource[] ResourcesFor(BuildingType type) => type switch
    {
        BuildingType.LumberCamp => new[] { Resource.Wood },
        BuildingType.MiningCamp => new[] { Resource.Gold, Resource.Stone },
        BuildingType.Mill => new[] { Resource.Food },
        _ => Array.Empty<Resource>()
    };

    /// <summary>Höchstens so viele Kacheln (Luftlinie zur Mitte) steht ein untätiger Soldat von
    /// seinem Stadtzentrum entfernt, damit er es verteidigt (K6).</summary>
    private const float TOWN_DEFENSE_RADIUS = 15f;
    /// <summary>Takt, in dem DefendTownCenters nach Angreifern sucht, in Sekunden (K6).</summary>
    private const float TOWN_DEFENSE_INTERVAL = 0.5f;
    private float _townDefenseTimer;

    /// <summary>Höchstens so viele Kacheln (Luftlinie zum Angreifer) steht ein
    /// untätiger Soldat vom Kampf entfernt, damit er einen sichtbaren, angreifenden
    /// Feind automatisch beantwortet (Auto-Antwort, 2026-10-18).</summary>
    private const float AUTO_RESPONSE_RADIUS_TILES = 6f;
    private float _autoResponseTimer;

    /// <summary>
    /// Untätige Soldaten verteidigen ihr Stadtzentrum (K6, Nutzer 2026-10-11: "Zudem sollten
    /// Soldaten jemanden, der das Dorfzentrum angreift, automatisch angreifen"). Für beide
    /// Spieler gleich; UpdateUnits ruft es zu Beginn jedes Bilds auf.
    /// VERTRAG:
    /// - Gesucht wird nur alle TOWN_DEFENSE_INTERVAL Sekunden: _townDefenseTimer um dt
    ///   verringern; ist er danach größer als 0, nichts weiter tun, sonst auf
    ///   TOWN_DEFENSE_INTERVAL setzen und suchen.
    /// - Angreifer eines Stadtzentrums: jede Einheit aus units mit State Attacking, deren
    ///   AttackTarget ein Stadtzentrum (Core.BuildingType == BuildingType.TownCenter) mit einer
    ///   anderen OwnerId als ihrer eigenen ist, das noch in tileMap.Buildings steht.
    /// - Verteidiger eines angegriffenen Stadtzentrums: die Einheiten seines Besitzers mit
    ///   AttackPower größer 0, die keine Dorfbewohner sind (Core is not CoreVillager), mit State
    ///   Idle oder Guarding, ohne UnitTarget, AttackTarget, Job und BuildSite (alle null), deren
    ///   Position höchstens TOWN_DEFENSE_RADIUS * tileMap.TileSize (Luftlinie) von der Mitte des
    ///   Stadtzentrums ((X + Width / 2f) * TileSize, (Y + Height / 2f) * TileSize) entfernt ist.
    /// - Jeder Verteidiger greift den Angreifer dieses Stadtzentrums an, der ihm am nächsten
    ///   steht: AttackUnit mit einer Liste nur aus dem Verteidiger, und diesem Angreifer.
    /// - Wer läuft, kämpft, sammelt oder baut, bekommt keinen Befehl: ein Befehl des Spielers hat
    ///   Vorrang, und ein neuer Angriffsbefehl setzte den Schlagtakt zurück.
    /// </summary>
    private void DefendTownCenters(float dt)
    {
        // Takt: nur alle TOWN_DEFENSE_INTERVAL Sekunden suchen, das erste Mal
        // gleich im ersten Bild.
        _townDefenseTimer -= dt;
        if (_townDefenseTimer > 0f)
            return;
        _townDefenseTimer = TOWN_DEFENSE_INTERVAL;

        // Angreifer: Einheiten, die gerade zuschlagen (State Attacking) und deren
        // Ziel ein Stadtzentrum eines anderen Besitzers ist, das noch steht.
        var attackers = units
            .Where(u => u.State == UnitState.Attacking
                && u.AttackTarget is { } target
                && target.Core.BuildingType == BuildingType.TownCenter
                && target.OwnerId != u.OwnerId
                && tileMap.Buildings.Contains(target))
            .ToList();

        // Je angegriffenes Stadtzentrum: Mitte, die Angreifer genau dieses
        // Stadtzentrums, die Verteidiger, und für jeden Verteidiger seinen
        // nächsten Angreifer.
        foreach (var townCenter in attackers.Select(a => a.AttackTarget).Distinct().ToList())
        {
            // Mittelpunkt des Stadtzentrums in Weltpixeln.
            var center = new Vector2(
                (townCenter.X + townCenter.Width / 2f) * tileMap.TileSize,
                (townCenter.Y + townCenter.Height / 2f) * tileMap.TileSize);

            // Die Angreifer genau dieses Stadtzentrums.
            var townAttackers = attackers.Where(a => a.AttackTarget == townCenter).ToList();

            // Verteidiger: untätige Soldaten des Eigentümers im Verteidigungsradius
            // (Radius in Kacheln, daher mit TileSize in Pixel umrechnen).
            var defenders = units
                .Where(u => u.OwnerId == townCenter.OwnerId
                    && u.AttackPower > 0
                    && u.Core is not CoreVillager
                    && (u.State == UnitState.Idle || u.State == UnitState.Guarding)
                    && u.UnitTarget == null
                    && u.AttackTarget == null
                    && u.Job == null
                    && u.BuildSite == null
                    && Vector2.Distance(u.Position, center) <= TOWN_DEFENSE_RADIUS * tileMap.TileSize)
                .ToList();

            // Jeder Verteidiger greift den Angreifer an, der ihm am nächsten steht.
            foreach (var defender in defenders)
            {
                var nearestAttacker = townAttackers
                    .MinBy(a => Vector2.DistanceSquared(a.Position, defender.Position));
                AttackUnit(new List<Unit> { defender }, nearestAttacker);
            }
        }
    }

    /// <summary>
    /// Automatische Antwort (Nutzer 2026-10-18: „Wenn die Gegner sichtbar sind
    /// und sie angreifen, sollten meine Soldaten in der Nähe automatisch
    /// angreifen, nicht nur die, die angegriffen werden“): greift ein sichtbarer
    /// Feind eine eigene Einheit ODER ein eigenes Gebäude an, steigen die
    /// untätigen eigenen Soldaten in der Nähe von selbst in den Kampf ein.
    /// Dazu der Sichtkontakt (Nutzer 2026-11-01: „läuft ein Gegnerischer Soldat
    /// zu einem eigenen Soldate, muss er angegriffen werden“): ein feindlicher
    /// Soldat, der einem untätigen Soldaten in die Sichtweite kommt, wird
    /// angegriffen - auch wenn er erst anrückt oder nur vorbeiläuft.
    /// Symmetrisch für beide Spieler; UpdateUnits ruft es zu Beginn jedes
    /// Bilds auf, wie <see cref="DefendTownCenters"/> (K6 bleibt zusätzlich
    /// bestehen: dort ist das Ziel das Stadtzentrum, hier jedes eigene Ziel).
    /// VERTRAG:
    /// - Gesucht wird nur alle TOWN_DEFENSE_INTERVAL Sekunden (gleicher Takt
    ///   wie K6): _autoResponseTimer um dt verringern, über 0 = nichts,
    ///   sonst Takt setzen und suchen.
    /// - Angreifer: Einheit mit State Attacking, deren Ziel (Einheit ODER
    ///   Gebäude) zum anderen Besitzer gehört und noch lebt/hält, oder ein
    ///   Mönch, der gerade eine eigene Einheit bekehrt (State Converting, F16);
    ///   zählt bis AUTO_RESPONSE_RADIUS_TILES Luftlinie vom Verteidiger, der
    ///   Mönch bis zu seiner Bekehrungsreichweite - sonst stünde sein Opfer
    ///   wehrlos da.
    /// - Eindringling: jeder lebende feindliche Soldat (AttackPower größer 0,
    ///   kein Dorfbewohner), gleich in welchem Zustand; zählt bis zur Sichtweite
    ///   des Verteidigers (Core.Stats.VisionRange Kacheln Luftlinie). Feindliche
    ///   Dorfbewohner, die nur vorbeigehen, bleiben unbehelligt.
    /// - Verteidiger: untätiger Soldat des Besitzers — KEINE Dorfbewohner
    ///   (K6-Regel), ohne Einheit-, Gebäude-, Sammel- und Bau-Ziel
    ///   (Befehle des Spielers haben Vorrang, kein Ping-Pong: wer schon ein
    ///   Ziel hat, wird nicht neu befehligt).
    /// - Der Feind muss für den Besitzer SICHTBAR sein (IsTileVisible) — nur
    ///   auf Bekanntem agieren.
    /// - Jeder Verteidiger greift den nächsten sichtbaren Feind an, der als
    ///   Angreifer oder Eindringling in seiner Reichweite steht, über AttackUnit
    ///   — der einzige saubere Angriffskanal; UnitTarget wird gesetzt, der
    ///   Schlagtakt läuft. Danach AutoTarget = true: verliert der Besitzer das
    ///   Ziel aus der Sicht, gibt der Verteidiger auf (HandleAttack), statt einem
    ///   schnellen Späher quer über die Karte nachzulaufen.
    /// </summary>
    private void AutoRespond(float dt)
    {
        _autoResponseTimer -= dt;
        if (_autoResponseTimer > 0f)
            return;
        _autoResponseTimer = TOWN_DEFENSE_INTERVAL;

        foreach (int owner in new[] { 0, 1 })
        {
            // Sichtbare Feinde, die gerade eigene Einheiten oder Gebäude angreifen.
            var attackers = units
                .Where(u => u.OwnerId != owner
                    && (u.State == UnitState.Attacking
                        && (u.UnitTarget is { } ut && ut.State != UnitState.Dead && ut.OwnerId == owner
                            || u.AttackTarget is { } at && at.OwnerId == owner && tileMap.Buildings.Contains(at))
                        || u.State == UnitState.Converting && u.ConvertTarget?.OwnerId == owner))
                .ToHashSet();
            // Feindliche Soldaten überhaupt - im Anmarsch, im Vorbeigehen, im Kampf.
            var intruders = units
                .Where(u => u.OwnerId != owner
                    && u.State != UnitState.Dead
                    && u.AttackPower > 0
                    && u.Core is not CoreVillager)
                .ToList();
            if (attackers.Count == 0 && intruders.Count == 0)
                continue;

            // Untätige Soldaten ohne Auftrag — wie bei K6, nur ohne TC-Ring.
            var defenders = units
                .Where(u => u.OwnerId == owner
                    && u.AttackPower > 0
                    && u.Core is not CoreVillager
                    && (u.State == UnitState.Idle || u.State == UnitState.Guarding)
                    && u.UnitTarget == null
                    && u.AttackTarget == null
                    && u.Job == null
                    && u.BuildSite == null)
                .ToList();

            foreach (var d in defenders)
            {
                // Angreifer zählen bis AUTO_RESPONSE_RADIUS_TILES, jeder andere
                // feindliche Soldat erst in der Sichtweite des Verteidigers.
                float respond = AUTO_RESPONSE_RADIUS_TILES * tileMap.TileSize;
                float sight = d.Core.Stats.VisionRange * tileMap.TileSize;
                Unit nearest = null;
                float best = float.MaxValue;
                foreach (var a in attackers.Concat(intruders))
                {
                    float dist = Vector2.Distance(d.Position, a.Position);
                    float reach = !attackers.Contains(a) ? sight
                        : a.State == UnitState.Converting ? Math.Max(sight, AoE.Core.Combat.MonkRules.CONVERT_RANGE_TILES * tileMap.TileSize)
                        : Math.Max(respond, sight);
                    if (dist > reach || dist >= best)
                        continue;
                    var g = tileMap.WorldToGrid(a.Position);
                    if (!tileMap.IsTileVisible((int)g.X, (int)g.Y, owner))
                        continue;                        // nicht sichtbar: kein Angriff
                    best = dist;
                    nearest = a;
                }
                if (nearest == null)
                    continue;
                AttackUnit(new List<Unit> { d }, nearest);
                // Von selbst gewählt: außer Sicht gibt er auf (HandleAttack)
                if (d.UnitTarget == nearest)
                    d.AutoTarget = true;
            }
        }
    }

    private void UpdateUnits(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Untätige Soldaten verteidigen ihr Stadtzentrum (K6)
        DefendTownCenters(dt);

        // Sichtbare, angreifende Feinde beantworten die nahen Soldaten (2026-10-18)
        AutoRespond(dt);

        // Mönche erholen sich, bringen Reliquien heim, bekehren und heilen von selbst (F16)
        UpdateMonks(dt);

        // Bären und Wölfe schlagen zu, wer ihnen zu nahe kommt; Soldaten wehren sich (RT)
        UpdatePredators(dt);
        UpdateFallen(dt);

        // Wachtürme, Stadtzentren und Burgen schießen auf sichtbare Feinde (F1)
        UpdateBombard(dt);

        // Pfeile fliegen, Einstürze und Trümmer altern (A2, A3)
        UpdateEffects(dt);

        // Beide Spieler: die owner-generic Kernlogik (Sammeln, Bauen,
        // Zurückkehren) unterscheidet sich nicht — nur die UI gehört dem
        // Menschen. Der KI-Gegner (Owner 1) würde sonst stehen bleiben.
        foreach (var unit in units)
        {
            // In diesem Bild gefallen (ein Angreifer weiter vorn in der Liste): nichts mehr tun, der
            // Aufräumer unten nimmt die Einheit heraus. Sonst setzte die Flucht einen Toten wieder
            // auf „läuft“, und er rannte mit 0 Lebenspunkten ewig weiter.
            if (unit.State == UnitState.Dead)
                continue;

            // Flucht (B2): ein fliehender Dorfbewohner flieht weiter, kehrt zur
            // Arbeit zurück oder beendet sie — VOR der Zustandsmaschine, damit
            // ein befohlener Befehl im selben Bild sofort gilt
            UpdateFlee(unit, dt);
            UpdateSiegeDeploy(unit, dt);   // F15: Tribok-Aufbau/-Abbau zählt herunter
            switch (unit.State)
            {
                case UnitState.Moving:
                case UnitState.Returning:
                    // Kommt sein Bekehrungsziel unterwegs in Reichweite, bleibt der Mönch stehen (F16) -
                    // sonst liefe er dem Feind in die Klinge
                    if (unit.ConvertTarget is { } convert0 && InConvertRange(unit, convert0, CONVERT_STAND_TILES))
                    {
                        unit.Path.Clear();
                        unit.State = UnitState.Converting;
                        break;
                    }
                    if (StepAlongPath(unit, dt))
                    {
                        if (unit.Job != null)
                            ArriveWithJob(unit);
                        else if (unit.AttackTarget != null && tileMap.Buildings.Contains(unit.AttackTarget))
                            unit.State = UnitState.Attacking;   // am Gebäude angekommen
                        else if (unit.UnitTarget is { } ut0 && ut0.State != UnitState.Dead
                                 && unit.AttackPower > 0)
                            unit.State = UnitState.Attacking;   // am Einheiten-Ziel angekommen
                        else if (unit.PreyTarget != null && unit.AttackPower > 0)
                        {
                            // am Raubtier angekommen (RT) - oder es ist inzwischen erlegt
                            if (LivePrey(unit) != null)
                                unit.State = UnitState.Attacking;
                            else
                                PreyDone(unit);
                        }
                        else if (unit.BuildSite != null && (!unit.BuildSite.IsComplete || unit.BuildSite.Repair != null))
                            unit.State = UnitState.Building;   // am Bauplatz angekommen (oder zur Reparatur)
                        else if (unit.RepairTarget is { } device && device.State != UnitState.Dead
                                 && Vector2.Distance(unit.Position, device.Position) <= 1.5f * tileMap.TileSize)
                            unit.State = UnitState.Building;   // am Gerät angekommen (F15)
                        else if (unit.HealTarget is { } patient0 && patient0.State != UnitState.Dead)
                            unit.State = UnitState.Healing;    // beim Patienten angekommen (F16) - HandleHeal prüft den Rest
                        else if (unit.ConvertTarget != null)
                            unit.State = UnitState.Converting; // am Standplatz angekommen (F16) - HandleConvert prüft den Rest
                        else if (unit.RelicGoal != null || unit.Relic != null)
                            ArriveWithRelic(unit);             // bei der Reliquie oder mit ihr am Kloster (F16)
                        else
                        {
                            unit.BuildSite = null;
                            unit.RepairTarget = null;   // F15: Gerät doch nicht erreicht - Auftrag fallen lassen
                            unit.HealTarget = null;     // F16: Patient gestorben - der Mönch sucht neu
                            unit.State = UnitState.Idle;
                        }
                    }
                    break;

                case UnitState.Attacking:
                    // Gebäude-Angriff?
                    if (unit.AttackTarget is { } building && tileMap.Buildings.Contains(building))
                    {
                        // F15: Der Tribok wirft erst aus dem Aufbau — ist er noch nicht
                        // bereit, baut er sich von selbst auf (Taste S tut dasselbe
                        // manuell, jeder Laufbefehl baut ihn wieder ab).
                        if (unit.Type == UnitType.Trebuchet && !unit.Deployed)
                        {
                            if (!unit.Deploying)
                            {
                                unit.Deploying = true;
                                unit.DeployTimer = AoE.Core.Combat.SiegeRules.SETUP_SECONDS;
                            }
                            break;
                        }
                        float before = unit.AttackTimer;
                        unit.AttackTimer += dt;
                        // Ein Schütze lässt den Pfeil so los, dass er beim Treffer ankommt (A3)
                        MaybeLaunchArrow(unit, before);
                        if (unit.AttackTimer >= AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS)
                        {
                            unit.AttackTimer -= AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS;
                            // Hörbar beim Angreifer: der Bogen oder der Schlag an der Wand
                            EmitSound(unit.AttackType == AttackType.Ranged ? "bogen" : "gebaeude", unit.Position);
                            // F15: Vor dem Schlag die Hauptschlag-Stärke merken —
                            // die Hälfte davon bekommen Gegner im Einschlagradius ab.
                            int primaryHit = AoE.Core.Combat.BuildingCombat.DamagePerHit(unit.Core, building.Core);
                            bool buildingFalls = AoE.Core.Combat.BuildingCombat.Hit(unit.Core, building.Core);
                            ApplySiegeSplash(unit, new Vector2(
                                    (building.X + building.Width / 2f) * tileMap.TileSize,
                                    (building.Y + building.Height / 2f) * tileMap.TileSize),
                                AoE.Core.Combat.SiegeRules.SplashDamage(primaryHit));
                            if (buildingFalls)
                            {
                                RegisterDamageTaken(building.OwnerId, BuildingCenter(building));
                                DestroyBuilding(building);   // zerstört
                            }
                            else
                                RegisterDamageTaken(building.OwnerId, BuildingCenter(building));
                        }
                    }
                    else if (unit.UnitTarget is not null && unit.UnitTarget.State != UnitState.Dead)
                    {
                        // Einheiten-Angriff: Ziel läuft weiter, Reichweite
                        // prüfen, Schlagtakt, Schaden.
                        HandleAttack(unit, dt);
                    }
                    else if (unit.PreyTarget != null)
                    {
                        // Raubtier-Angriff: heranlaufen, Schlagtakt, Treffer (RT)
                        HandleAnimalAttack(unit, dt);
                    }
                    else
                    {
                        // Beide Ziele weg — aus dem Angriffs-Zustand heraus
                        unit.AttackTarget = null;
                        unit.UnitTarget = null;
                        unit.Path.Clear();
                        unit.State = UnitState.Idle;
                    }
                    break;

                case UnitState.Healing:
                    // Ein Mönch heilt seinen Patienten oder läuft ihm nach (F16)
                    HandleHeal(unit, dt);
                    break;

                case UnitState.Converting:
                    // Ein Mönch bekehrt einen Feind oder läuft ihm nach (F16)
                    HandleConvert(unit, dt);
                    break;

                case UnitState.Building:
                    // Gebaut wird je Baustelle in UpdateConstruction, repariert in
                    // UpdateRepair; Geräte-Reparatur (F15) tickt in UpdateDeviceRepair.
                    // Hier nur aufräumen, wenn die Arbeit weg ist.
                    if (unit.RepairTarget != null)
                    {
                        if (unit.RepairTarget.State == UnitState.Dead || !_deviceRepairs.ContainsKey(unit.RepairTarget))
                        {
                            unit.RepairTarget = null;
                            unit.State = UnitState.Idle;
                        }
                        break;   // der Arbeiter steht am Gerät — UpdateDeviceRepair zählt ihn
                    }
                    if (unit.BuildSite == null || (unit.BuildSite.IsComplete && unit.BuildSite.Repair == null))
                    {
                        unit.BuildSite = null;
                        unit.State = UnitState.Idle;
                    }
                    break;

                case UnitState.Gathering:
                    if (unit.Job == null)
                    {
                        unit.State = UnitState.Idle;
                        break;
                    }
                    // Doppelaxt und Goldbergbau (P2): der Auftrag läuft schneller,
                    // je nach den Forschungen des Besitzers und der gesammelten Ressource
                    // Das Fischerboot fängt schneller als ein Dorfbewohner am Ufer und sucht auf dem Wasser
                    unit.Job.Update(dt * _gatherSpeed * GatherFactorOf(unit)
                                    * TechEffects.GatherFactor(unit.OwnerId == 0 ? player1.Techs : player2.Techs, unit.Job.Resource),
                                    GatherWorldFor(unit));
                    if (unit.Job.Phase != GatherPhase.Gathering)
                        FollowJob(unit);
                    break;
            }
        }

        // Ein- und Aussteigen (Schiffe) - ändert units, deshalb nach der Schleife
        UpdateShips();

        // Tote Einheiten endgültig entfernen. NICHT in der Schleife oben —
        // dann würde units während der Iteration verändert (EnumerationException).
        for (int i = units.Count - 1; i >= 0; i--)
        {
            if (units[i].State != AoE.Core.Entities.UnitState.Dead)
                continue;
            DestroyUnit(units[i]);
        }
    }

    /// <summary>
    /// Bewegt die Einheit ein Stück auf ihrem Weg. Gibt true zurück, sobald
    /// der Weg abgelaufen ist.
    /// </summary>
    /// <summary>
    /// Einheiten-Angriff: eine angreifende Einheit (State Attacking) mit
    /// einem Units-Ziel hält den Schlagtakt (alle BuildingCombat.RELOAD_SECONDS)
    /// ein und führt den Schlag aus (Unit.Attack — Klassenebene, Konter-Dreieck
    /// via DamageCalculator). Tote Einheiten werden nicht hier entfernt (wir
    /// iterieren gerade über units) — der Aufräumer am Ende von UpdateUnits tut das.
    /// </summary>
    private void HandleAttack(Unit unit, float dt)
    {
        if (unit.UnitTarget is not { } target)
        {
            unit.State = UnitState.Idle;
            return;
        }
        if (target.State == UnitState.Dead)
        {
            unit.UnitTarget = null;
            unit.State = UnitState.Idle;
            return;
        }

        if (unit.AttackPower <= 0)
        {
            // Kein Angriff (z. B. Dorfbewohner) — nur stehen
            return;
        }

        // F15: Der Tribok wirft nur gegen Gebäude — ein Einheitenziel (etwa aus
        // einem alten Spielstand) lässt er fallen und steht untätig.
        if (AoE.Core.Combat.SiegeRules.OnlyBuildings(unit.Core.Type))
        {
            unit.UnitTarget = null;
            unit.State = UnitState.Idle;
            return;
        }

        // In Reichweite? (Chebyshev, pixelgenau — gleiche Rechnung wie der
        // Standpunkt, an dem die Einheit hält, siehe InAttackRange)
        bool inRange = InAttackRange(unit, target);

        // F15: Mindestreichweite — steht ein Feind näher als die Mindestwurfweite
        // (Mangonel 3 Kacheln), wirft das Gerät nicht, sondern weicht auf den
        // Abstand zurück; von dort gilt die ganz normale Reichweiten-Regel.
        float minPx = AoE.Core.Combat.SiegeRules.MinRangeTiles(unit.Core.Type) * tileMap.TileSize;
        if (minPx > 0f)
        {
            float ddx = unit.Position.X - target.Position.X;
            float ddy = unit.Position.Y - target.Position.Y;
            float dist = MathF.Sqrt(ddx * ddx + ddy * ddy);
            if (dist < minPx)
            {
                var away = dist > 0.01f ? new Vector2(ddx, ddy) / dist : new Vector2(1f, 0f);
                var back = target.Position + away * (minPx + _combatSpacingTiles * tileMap.TileSize);
                unit.Path = PathToStand(unit, back);
                unit.State = UnitState.Moving;
                return;
            }
        }
        if (!inRange)
        {
            // Von selbst gewähltes Ziel (AutoRespond) außer Sicht des Besitzers:
            // Verfolgung aufgeben, statt ihm in den Nebel nachzulaufen (2026-11-01)
            var seen = tileMap.WorldToGrid(target.Position);
            if (unit.AutoTarget && !tileMap.IsTileVisible((int)seen.X, (int)seen.Y, unit.OwnerId))
            {
                unit.UnitTarget = null;
                unit.AutoTarget = false;
                unit.Path.Clear();
                unit.State = UnitState.Idle;
                return;
            }

            // Zum STANDPUNKT laufen (Abstand zum Gegner, Platz im Verband),
            // nicht auf das Ziel — sonst stapeln sich alle aufeinander,
            // und Bogenschützen ginge die Bogenvorlage verloren.
            unit.Path = PathToAttack(unit, target);
            // Zwischen Wasser und Land führt oft kein Weg in Reichweite: dann aufgeben,
            // statt jedes Bild neu zu planen (Schiffe, RTSGameplayScreen.Schiffe)
            if (unit.Path.Count == 0 && (unit.IsShip || target.IsShip))
            {
                unit.UnitTarget = null;
                unit.AutoTarget = false;
                unit.State = UnitState.Idle;
                return;
            }
            unit.State = UnitState.Moving;
            return;
        }

        float before = unit.AttackTimer;
        unit.AttackTimer += dt;
        // Ein Schütze lässt den Pfeil so los, dass er beim Treffer ankommt (A3)
        MaybeLaunchArrow(unit, before);
        if (unit.AttackTimer >= AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS)
        {
            unit.AttackTimer -= AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS;
            int hitDamage = unit.Attack(target);
            // F15: Flächenschaden — Mangonel und Tribok treffen beim Schlag auch
            // gegnerische Einheiten binnen dem Radius um das Getroffene.
            ApplySiegeSplash(unit, target.Position,
                AoE.Core.Combat.SiegeRules.SplashDamage(hitDamage));
            RegisterDamageTaken(target.OwnerId, target.Position);

            // Der Bogen erklingt beim Schützen, Hieb und Klinge beim Getroffenen
            EmitSound(UnitHitSound(unit, target),
                      unit.AttackType == AttackType.Ranged ? unit.Position : target.Position);

            // AUTOMATISCHE GEGENWEHR (Nutzer 2026-10-11: „wenn ein Soldat
            // angegriffen wird, muss er sich automatisch wehren"). Der
            // Getroffene schlägt zurück, sobald er (a) überhaupt angreifen
            // kann (AttackPower > 0) und (b) noch kein eigenes Ziel hat: dann
            // bricht er aus Sammel-/Baustellung aus und greift den Angreifer
            // an. Ist er schon selbst auf ein Ziel angesetzt (UnitTarget/
            // AttackTarget gesetzt), bleibt sein Ziel unverändert — kein
            // Abbrechen beim laufenden Kampf. Einheit-gegen-Einheit-Schaden
            // läuft an genau dieser Stelle durch (HandleAttack ruft unit.Attack),
            // daher deckt dieser Hook jeden Angriffsablauf ab: Klick-Auswahl,
            // KI-Befehl und die K6-TZ-Defense.
            // DORFBEWOHNER (Nutzer 2026-11-08: „Dorfbewohner sollten flüchten
            // nicht angreifen da sie keine Krieger sind"): statt der Gegenwehr
            // die Flucht (StartFlee); auf Befehl angreifende wehren sich weiter
            // (dann ist UnitTarget gesetzt und dieser Hook greift nicht).
            if (target.OwnerId != unit.OwnerId
                && target.UnitTarget == null
                && target.AttackTarget == null
                && target.State != UnitState.Dead)
            {
                if (target.Core is CoreVillager)
                    StartFlee(target, unit);
                else if (target.AttackPower > 0)
                    AttackUnit(new List<Unit> { target }, unit);
            }

            // Tote Einheit: nicht hier entfernen (Units-Liste wird gerade
            // von UpdateUnits iteriert) — der Aufräumer übernimmt.
        }
    }

    /// <summary>
    /// Flächenschaden der Wurfgeräte (F15): beim Einschlag eines Mangonel- oder
    /// Tribok-Schusses trifft <paramref name="splash"/> (Schadenswert, siehe
    /// SiegeRules.SplashDamage) auch feindliche EINHEITEN binnen
    /// <see cref="AoE.Core.Combat.SiegeRules.SplashRadiusTiles"/> Luftlinie um
    /// <paramref name="center"/> — Schiffe und der Getroffene selbst nicht
    /// (der bekam den vollen Schlag). Tote Einheiten räumt der Aufräumer am
    /// Ende von UpdateUnits; Verbündete bleiben verschont (kein Beschuss
    /// eigener Leute, wie in AoE). Kein Schallsignal pro Nebenperson — das
    /// überhört im Getümmel sonst nichts, rauscht aber bei jedem Wurf.
    /// </summary>
    private void ApplySiegeSplash(Unit attacker, Vector2 center, int splash)
    {
        if (splash <= 0)
            return;
        float radius = AoE.Core.Combat.SiegeRules.SplashRadiusTiles(attacker.Core.Type) * tileMap.TileSize;
        if (radius <= 0f)
            return;
        foreach (var u in units)
        {
            if (u.OwnerId == attacker.OwnerId || u.State == UnitState.Dead || u.IsShip)
                continue;
            if (Vector2.Distance(u.Position, center) > radius)
                continue;
            u.Health = Math.Max(0, u.Health - splash);
            if (u.Health == 0)
                u.State = UnitState.Dead;
            RegisterDamageTaken(u.OwnerId, u.Position);
        }
    }

    /// <summary>
    /// Unsere Seite (Spieler 0) ist gerade getroffen: Warnung oben in der
    /// Leiste — der obere Balken blinkt kurz rot, und ein kurzes Warnsignal
    /// erklingt (alle <see cref="UNDER_ATTACK_SOUND_COOLDOWN"/> Sekunden
    /// höchstens einmal, damit im Dauerfeuer nicht jeder Schlag neu piept).
    /// </summary>
    private void RaiseUnderAttack()
    {
        _underAttackTimer = UNDER_ATTACK_FLASH_SECONDS;
        if (_underAttackSoundReady && _gameSeconds - _underAttackLastSound >= UNDER_ATTACK_SOUND_COOLDOWN)
        {
            _underAttackLastSound = _gameSeconds;
            // Die Warnung spielt in der „FX Lautstärke“ - dem Maximum aller Geräusche, bei 0 still
            try { _alarmSound.Play(Math.Clamp(_soundVolume, 0f, 1f), 0f, 0f); }
            catch { /* kein Audio-Gerät: die Warnung bleibt sichtbar */ }
        }
    }

    /// <summary>
    /// Ein Geräusch der Spielwelt an <paramref name="worldPos"/> (Weltpixel).
    /// VERTRAG: zuerst SoundLog?.Add((name, worldPos)) - immer, auch ohne Ton. Dann nur,
    /// wenn _sounds nicht null ist und Spieler 0 die Kachel unter worldPos gerade sieht
    /// (WorldToGrid, dann tileMap.IsTileVisible(x, y, 0)): Lautstärke und Lage aus SoundMix
    /// mit dem Bildausschnitt ScreenToWorld(Vector2.Zero) bis
    /// ScreenToWorld(new Vector2(screenBounds.Width, screenBounds.Height)) und der
    /// Ausklingstrecke SOUND_FADE_TILES * tileMap.TileSize, die Lautstärke dann mal
    /// ZoomLoudness(cameraZoom, MinZoom, MaxZoom); ist sie größer 0,
    /// _sounds.Play(name, Lautstärke, Lage, _gameSeconds).
    /// </summary>
    internal void EmitSound(string name, Vector2 worldPos)
    {
        // Immer merken, auch ohne Ton - tools/spielablauf prüft die Liste
        SoundLog?.Add((name, worldPos));

        // Nur, wenn das SoundBoard geladen ist und Spieler 0 die Kachel gerade sieht
        if (_sounds == null)
            return;
        var grid = WorldToGrid(worldPos);
        if (!tileMap.IsTileVisible((int)grid.X, (int)grid.Y, 0))
            return;

        // Bildausschnitt in Weltkoordinaten und Ausklingstrecke in Weltpixeln
        var viewMin = ScreenToWorld(Vector2.Zero);
        var viewMax = ScreenToWorld(new Vector2(screenBounds.Width, screenBounds.Height));
        float fade = SOUND_FADE_TILES * tileMap.TileSize;
        var (volume, pan) = SoundMix(worldPos, viewMin, viewMax, fade);
        // Herausgezoomt leiser: ganz nah voll, ganz fern SOUND_ZOOM_FAR
        volume *= ZoomLoudness(cameraZoom, MinZoom, MaxZoom);
        if (volume > 0f)
            _sounds.Play(name, volume, pan, _gameSeconds);
    }

    /// <summary>
    /// Lautstärkefaktor der Weltgeräusche nach dem Zoom: ganz hineingezoomt voll, ganz
    /// herausgezoomt <see cref="SOUND_ZOOM_FAR"/>. Der Zoom wächst je Mausrad-Rastung um einen
    /// festen Faktor (ZOOM_STEP), darum zählt der Logarithmus - jede Rastung macht gleich viel
    /// lauter bzw. leiser.
    /// VERTRAG: ist maxZoom nicht größer als minZoom, 1. Sonst t = 0, wenn zoom &lt;= minZoom;
    /// t = 1, wenn zoom &gt;= maxZoom; dazwischen t = ln(zoom / minZoom) / ln(maxZoom / minZoom).
    /// Rückgabe SOUND_ZOOM_FAR + (1 - SOUND_ZOOM_FAR) * t.
    /// </summary>
    internal static float ZoomLoudness(float zoom, float minZoom, float maxZoom)
    {
        if (maxZoom <= minZoom)
            return 1f;
        float t;
        if (zoom <= minZoom)
            t = 0f;
        else if (zoom >= maxZoom)
            t = 1f;
        else
            t = MathF.Log(zoom / minZoom) / MathF.Log(maxZoom / minZoom);
        return SOUND_ZOOM_FAR + (1f - SOUND_ZOOM_FAR) * t;
    }

    /// <summary>
    /// Wie laut und von wo man ein Geräusch an <paramref name="worldPos"/> hört, wenn der
    /// Bildausschnitt die Welt von <paramref name="viewMin"/> (oben links) bis
    /// <paramref name="viewMax"/> (unten rechts) zeigt.
    /// VERTRAG: d = Abstand von worldPos zum Rechteck viewMin bis viewMax (0, wenn worldPos
    /// darin liegt; sonst der Abstand zum nächsten Punkt des Rechtecks). Volume = 1 - d / fade,
    /// auf 0 bis 1 begrenzt. Pan = (worldPos.X - Mitte des Rechtecks in X) / (halbe Breite
    /// des Rechtecks), auf -1 bis 1 begrenzt, mal SOUND_PAN_WIDTH; ist die Breite nicht
    /// größer 0, ist Pan 0.
    /// </summary>
    internal static (float Volume, float Pan) SoundMix(Vector2 worldPos, Vector2 viewMin, Vector2 viewMax, float fade)
    {
        // Echter Abstand zum Rechteck, auch schräg vor einer Ecke
        float dx = Math.Max(0f, Math.Max(viewMin.X - worldPos.X, worldPos.X - viewMax.X));
        float dy = Math.Max(0f, Math.Max(viewMin.Y - worldPos.Y, worldPos.Y - viewMax.Y));
        float d = MathF.Sqrt(dx * dx + dy * dy);

        // Lautstärke: 1 im Bild, auf 0 nach fade Weltpixeln
        float volume = Math.Clamp(1f - d / fade, 0f, 1f);

        // Lage: Mitte des Bilds 0, Ränder -1 bis 1, auf SOUND_PAN_WIDTH begrenzt
        float width = viewMax.X - viewMin.X;
        float pan = width > 0f
            ? Math.Clamp((worldPos.X - (viewMin.X + viewMax.X) / 2f) / (width / 2f), -1f, 1f) * SOUND_PAN_WIDTH
            : 0f;
        return (volume, pan);
    }

    /// <summary>
    /// Trifft ein Werkzeug zwischen den Animationszeiten t - dt und t auf? SwingAngle
    /// schlägt am Ende jedes Takts auf - dort, wo t * rate eine ganze Zahl erreicht.
    /// VERTRAG: false, wenn dt &lt;= 0; sonst true genau dann, wenn
    /// MathF.Floor(t * rate) größer als MathF.Floor((t - dt) * rate) ist.
    /// </summary>
    internal static bool StrikeLanded(float t, float dt, float rate)
        => dt > 0f && MathF.Floor(t * rate) > MathF.Floor((t - dt) * rate);

    /// <summary>
    /// Welches Geräusch macht <paramref name="unit"/> gerade bei der Arbeit?
    /// VERTRAG: null, wenn unit kein Dorfbewohner ist (unit.Core is not CoreVillager).
    /// State Building: "hammer". Sonst nur in der Sammelphase (unit.Job?.Phase ==
    /// GatherPhase.Gathering), nach unit.Job.Resource: Wood "axt"; Stone und Gold
    /// "spitzhacke"; Food nach der Quelle auf der Kachel unit.Job.Source
    /// (tileMap.GetTile(x, y)?.Food): FoodSource.Farm "erde", FoodSource.Berries "rascheln",
    /// jede andere Quelle null (Angel und Fleisch klingen nicht). In jedem anderen Fall null.
    /// </summary>
    private string WorkSoundFor(Unit unit)
    {
        // Nur Dorfbewohner arbeiten mit Werkzeugen
        if (unit.Core is not CoreVillager)
            return null;

        // Am Bau hämmert es
        if (unit.State == UnitState.Building)
            return "hammer";

        // Sonst nur in der Sammelphase
        if (unit.Job is not { Phase: GatherPhase.Gathering } job)
            return null;

        return job.Resource switch
        {
            Resource.Wood => "axt",
            Resource.Stone or Resource.Gold => "spitzhacke",
            Resource.Food => tileMap.GetTile(job.Source.X, job.Source.Y)?.Food switch
            {
                FoodSource.Farm => "erde",
                FoodSource.Berries => "rascheln",
                _ => null,   // Angel und Fleisch klingen nicht
            },
            _ => null,
        };
    }

    /// <summary>
    /// Werkzeugschläge hörbar machen: jeder arbeitende Dorfbewohner schlägt im Takt seiner
    /// Animation auf (DrawVillager, SwingAngle), und genau dann klingt es.
    /// VERTRAG: für jede Einheit in units mit WorkSoundFor(unit) nicht null, die nicht läuft
    /// (_unitMotion.GetValueOrDefault(unit).MovingFor &lt;= 0): t = animationTime +
    /// (unit.GetHashCode() &amp; 0xFF) / 40f - derselbe Takt wie in DrawVillager -, rate =
    /// ToolStyles[ToolFor(unit)].Rate; gilt StrikeLanded(t, dt, rate), dann
    /// EmitSound(WorkSoundFor(unit), unit.Position). Update ruft es direkt nach
    /// UpdateUnitMotion auf - animationTime ist dann schon um dt weiter.
    /// </summary>
    private void UpdateWorkSounds(float dt)
    {
        foreach (var unit in units)
        {
            // Das Geräusch einmal ermitteln und merken
            if (WorkSoundFor(unit) is not { } sound)
                continue;

            // Wer läuft, schlägt nicht im Takt zu
            if (_unitMotion.GetValueOrDefault(unit).MovingFor > 0f)
                continue;

            // Derselbe Takt wie in DrawVillager
            float t = animationTime + (unit.GetHashCode() & 0xFF) / 40f;
            float rate = ToolStyles[ToolFor(unit)].Rate;
            if (StrikeLanded(t, dt, rate))
                EmitSound(sound, unit.Position);
        }
    }

    /// <summary>
    /// Welches Geräusch macht ein Treffer von <paramref name="attacker"/> auf
    /// <paramref name="target"/>?
    /// VERTRAG: "bogen", wenn attacker ein Fernkämpfer ist (attacker.AttackType ==
    /// AttackType.Ranged). Sonst "schwert", wenn beide bewaffnete Nahkämpfer sind - kein
    /// Dorfbewohner (Core is not CoreVillager), AttackPower &gt; 0 und AttackType ==
    /// AttackType.Melee -, da klirren die Klingen; in jedem anderen Fall "treffer".
    /// </summary>
    internal static string UnitHitSound(Unit attacker, Unit target)
    {
        // Bewaffneter Nahkämpfer: kein Dorfbewohner, AttackPower > 0 und AttackType Melee
        static bool Armed(Unit u)
            => u.Core is not CoreVillager && u.AttackPower > 0 && u.AttackType == AttackType.Melee;

        // Fernkämpfer: der Bogen
        if (attacker.AttackType == AttackType.Ranged)
            return "bogen";
        // Beide bewaffnete Nahkämpfer: da klirren die Klingen
        if (Armed(attacker) && Armed(target))
            return "schwert";
        // In jedem anderen Fall
        return "treffer";
    }

    /// <summary>
    /// Wann hat <paramref name="playerId"/> das letzte Mal Schaden bekommen?
    /// 0 = noch nie getroffen. Die KI vergleicht das mit ihrer eigenen
    /// Taktzeit und wehrt sich automatisch, wenn der Treffer frisch ist.
    /// </summary>
    internal double LastDamageReceivedAt(int playerId)
        => playerId == 0 ? _lastDamageP0 : _lastDamageP1;

    /// <summary>Aktuelle Spielzeit in Sekunden — die Zeitskala, auf der
    /// <see cref="LastDamageReceivedAt(int)"/> und die KI-Welt laufen.</summary>
    internal double GameSeconds => _gameSeconds;

    /// <summary>
    /// Der Spieler <paramref name="playerId"/> hat gerade einen Treffer
    /// kassiert — Uhr aktualisieren und (nur bei Spieler 0) die Alarm-Warnung
    /// setzen, weil die Ansicht dem Menschen gehört, und den Ort
    /// <paramref name="worldPos"/> (Weltpixel: der Getroffene bzw. die Gebäudemitte)
    /// für den Kreis auf der Minikarte melden (AM1).
    /// </summary>
    private void RegisterDamageTaken(int playerId, Vector2 worldPos)
    {
        if (playerId == 0)
        {
            _lastDamageP0 = _gameSeconds;
            RaiseUnderAttack();
            // Die Angriffsmusik läuft, solange Treffer kommen (GameMusic.NotifyHit)
            _music.NotifyHit(_gameSeconds);
            // AM1: der Ort in Kacheln für die Minikarte
            _attackAlerts.Report(worldPos.X / tileMap.TileSize, worldPos.Y / tileMap.TileSize, _gameSeconds);
        }
        else
        {
            _lastDamageP1 = _gameSeconds;
        }
    }

    /// <summary>
    /// Synchronisiert die Wild-Reservierungen mit der Realität: ein Schaf
    /// bzw. Reh bleibt reserviert, nur solange ein eigener Dorfbewohner es
    /// gerade erntet bzw. jagt (Phase <c>Gathering</c>); sonst wird es frei,
    /// damit es wieder wandern kann.
    /// </summary>
    private void UpdateSheepClaims()
    {
        // Schafe und Rehe, die gerade ein eigener Dorfbewohner erntet bzw.
        // jagt — das ist die einzige Reservierung, die zählen soll. Ein Tier
        // gehört für die ganze Zeit zu einem Auftrag, in dem es die Quelle
        // ist (ToSource hinlaufen, Gathering sammeln, ToDropOff abliefern) —
        // nicht nur, wenn der Dörfler gerade am Tier steht.
        var aktiv = new HashSet<(int x, int y)>();
        foreach (var u in units)
        {
            var job = u.Job;
            if (job == null) continue;
            if (job.Phase == GatherPhase.Done) continue;
            if (job.Resource != Resource.Food) continue;
            var srct = tileMap.GetTile(job.Source.X, job.Source.Y);
            var food = srct?.Food;
            if (food is not { } wild || !wild.IsWild()) continue;
            // F11: Ein Sammelauftrag auf ein lebendes Reh oder Wildschwein (aus einem
            // alten Spielstand) ist gegenstandslos - die Ernte öffnet erst das Aas.
            // Der Dorfbewohner fällt auf Untätig zurück und sucht sich neues Werk.
            if (wild.MustBeKilled() && srct.Animal is not { Slaughtered: true })
            {
                u.Job = null;
                u.State = UnitState.Idle;
                continue;
            }
            aktiv.Add((job.Source.X, job.Source.Y));
            // Wer schon daran sammelt, hat das Tier geschlachtet: ab jetzt Fleisch
            if (job.Phase == GatherPhase.Gathering)
                tileMap.Slaughter(job.Source.X, job.Source.Y);
        }
        tileMap.SyncSheepClaims(aktiv);
    }

    private bool StepAlongPath(Unit unit, float dt)
    {
        // Schiffe fahren nur auf Wasser (RTSGameplayScreen.Schiffe)
        if (unit.IsShip)
            return StepShip(unit, dt);

        // F15: Ein Gerät, das wegfährt, verliert seinen Reparatur-Auftrag —
        // die Arbeiter, die dort standen, werden untätig
        if (_deviceRepairs.Remove(unit))
            ReleaseDeviceRepairers(unit);

        // F15: Ein aufgebauter Tribok fährt erst, nachdem er den Balken
        // eingepackt hat — jeder Laufbefehl löst den Abbau aus, und während
        // Auf-/Abbau steht er still (der Weg bleibt erhalten).
        if (unit.Type == UnitType.Trebuchet && (unit.Deployed || unit.Deploying))
        {
            unit.Deployed = false;
            unit.Deploying = false;
            unit.DeployTimer = AoE.Core.Combat.SiegeRules.PACK_SECONDS;
            return false;
        }
        if (unit.Type == UnitType.Trebuchet && unit.DeployTimer > 0f)
            return false;   // Abbau läuft noch

        if (unit.Path.Count == 0)
        {
            unit.Pace = 0f;
            _marchFactor.Remove(unit);   // B3: Marsch vorbei, der Gleichschritt-Faktor wirkt nicht mehr
            return true;
        }

        // Neu geplant wird höchstens alle REPLAN_SECONDS - bei Hunderten Einheiten kostet eine Wegsuche
        // je Bild sonst mehr als alles andere zusammen
        unit.ReplanTimer -= dt;

        // über freies Land geradeaus statt im Zickzack der Kachelmitten
        // ein freier Laufbefehl, kein Sammel- oder Bauweg
        bool free = unit.Job == null && unit.BuildSite == null;

        // Zieh-Angriff zuerst planen: das Ziel läuft (Bogenschütze,
        // Dorfbewohner) oder der Standplatz hat sich verschoben — wenn
        // der aktuelle Ziel-Endpunkt mindestens so nah ist wie der
        // erste Schritt des alten Weges, wird der Weg direkt auf das
        // jetzt-aktuelle Ziel neu geplant. Sonst läuft der Angreifer
        // den ersten Weg bis zum Ende und erreicht ein Ziel, das längst
        // weg ist (das "läuft ins Leere"-Symptom).
        if (free && unit.UnitTarget is { } uTarget && uTarget.State != UnitState.Dead)
        {
            // Re-Plan auf dem STANDPUNKT (Abstand halten + Platz im Verband),
            // nicht auf dem Ziel selbst: der Angreifer hält Abstand
            // (Nahkampf) bzw. Bogenvorlage (Fernkampf) — und läuft nicht
            // auf das Ziel auf, das längst weg ist.
            if (ReplanDue(unit, uTarget.Position))
            {
                var desiredPath = PathToStand(unit, AttackStandPoint(unit, uTarget));
                if (desiredPath.Count > 0)
                    unit.Path = desiredPath;
            }
        }
        else if (free && unit.AttackTarget is not null)
        {
            var b = unit.AttackTarget;
            if (unit.ReplanTimer <= 0f && tileMap.Buildings.Contains(b) && AttackStand(unit, b) is { } stand2
                && ReplanDue(unit, stand2))
            {
                var desiredPath = tileMap.FindPath(unit.Position, stand2);
                if (desiredPath.Count > 0)
                    unit.Path = desiredPath;
            }
        }
        else if (free && unit.PreyTarget is not null && unit.AttackPower > 0)
        {
            // F11: Das fliehende Reh zieht weg - der Jäger plant seinen Weg wie auf
            // ein laufendes Einheitenziel neu auf den aktuellen Standpunkt, sonst
            // steht er am leeren Ort des letzten Sichtkontakts.
            if (unit.ReplanTimer <= 0f && LivePrey(unit) is { } prey)
            {
                Vector2 desired = PreyStandPoint(unit, PreyCenter(prey.X, prey.Y));
                if (ReplanDue(unit, desired))
                {
                    var desiredPath = tileMap.FindPath(unit.Position, desired);
                    if (desiredPath.Count > 0)
                        unit.Path = desiredPath;
                }
            }
        }

        while (unit.Path.Count >= 2 && tileMap.IsSegmentWalkable(unit.Position, unit.Path[1], 6f, free ? unit.OwnerId : null))
            unit.Path.RemoveAt(0);

        var nextPosition = unit.Path[0];
        var direction = nextPosition - unit.Position;
        var distance = direction.Length();

        if (distance < 2)
        {
            unit.Path.RemoveAt(0);
            return false;
        }

        direction.Normalize();
        // anfahren, vor dem Ziel abbremsen
        float remaining = distance;
        for (int i = 1; i < unit.Path.Count; i++)
            remaining += Vector2.Distance(unit.Path[i - 1], unit.Path[i]);
        unit.Pace = Gait.Approach(unit.Pace, Gait.ArrivalSpeed(remaining), dt);
        var before = tileMap.WorldToGrid(unit.Position);
        // Auf Wegen (Stufe 1 und höher, C12) laufen Einheiten 20 % schneller
        // als auf der Wiese — der Status der Kachel unter den Füßen zählt.
        var unterFuss = tileMap.GetTile((int)before.X, (int)before.Y);
        float wegBonus = unterFuss is { RoadLevel: >= 1 } ? 1.2f : 1f;
        // JZ4: Schnee bremst um bis zu 15 % - nicht auf Wegen und Trampelpfaden, nicht auf dem Wasser
        float schnee = unit.IsShip || unterFuss is null or { Type: TileType.Water } ? 1f
            : SeasonRules.SpeedFactor(tileMap.SnowCover, unterFuss.RoadLevel >= 1 || unterFuss.IsPath, tileMap.Climate);
        // B3: Gleichschritt — das Tempo bleibt unter dem Marsch-Faktor
        var next = unit.Position + direction * unit.MovementSpeed * 40 * MarchPace(unit, unit.Pace) * dt * _unitSpeed * wegBonus * schnee;
        var nextCell = tileMap.WorldToGrid(next);
        // dort ist etwas, das die Einheit erst jetzt sieht: nicht betreten, neuen Weg suchen
        if (nextCell != before && !tileMap.IsWalkable((int)nextCell.X, (int)nextCell.Y))
        {
            unit.Path = free ? tileMap.FindPathKnown(unit.OwnerId, unit.Position, unit.TargetPosition)
                             : tileMap.FindPath(unit.Position, unit.TargetPosition);
            return false;
        }
        unit.Position = next;
        // Wer eine Kachel betritt, tritt sie weiter aus - so entstehen Trampelpfade
        var after = tileMap.WorldToGrid(unit.Position);
        if (after != before)
            tileMap.Trample((int)after.X, (int)after.Y);
        return false;
    }

    private void UpdateResources(GameTime gameTime)
    {
        // No natural resource regeneration — resources are finite.
    }

    public override void Draw(GameTime gameTime)
    {
        MeasureDraw();
        var drawWatch = System.Diagnostics.Stopwatch.StartNew();
        spriteBatch = ScreenManager.SpriteBatch;
        // Jahreszeiten (JZ6/JZ7): das Aussehen dieses Bilds und ein paar wartende Auflagen
        _look = CurrentSeasonLook;
        BuildSeasonOverlays();

        // Clear background — alles VOR der Karte (außerhalb ihrer Flächen,
        // an den Leistenrändern) bleibt schwarz. Die Karte selbst malt ihren
        // Boden drüber.
        graphicsDevice.Clear(Color.Black);

        // Deliberately drawn without ScreenManager.GlobalTransformation: this screen
        // renders in raw backbuffer space so that mouse coordinates and drawn pixels
        // line up for unit selection.
        // Der Boden kommt zuerst: Gras, Sand und Wasser aus dem Bodenshader, dann in
        // einem eigenen Durchgang mit wiederholender Abtastung die Felder - siehe
        // DrawGround. Ohne Shader zeichnet DrawGround alles Kachel für Kachel
        if (GroundShaded)
        {
            DrawGroundShaded(spriteBatch);
            // Jahreszeiten (JZ6): Gras getönt, dann Laub, Schnee und Eis - unter den Wegen, die
            // bleiben geräumt, und unter den Feldern (die bekommen ihren Schnee in DrawGround)
            DrawSeasonGround(spriteBatch);
            // Die Wege als eigener Durchgang über dem Boden (C16)
            DrawRoads(spriteBatch);
            // Die Türwege unter den Gebäuden bis zu den Türen (T16)
            DrawDoorRoad(spriteBatch);
        }
        spriteBatch.Begin(samplerState: SamplerState.LinearWrap);
        DrawGround(spriteBatch);
        spriteBatch.End();
        // Der Weizen im Wind über dem Acker, den DrawGround gezeichnet hat.
        if (_wheatEffect != null && _soilTex != null && _wheatTex != null)
            DrawWheat(spriteBatch);

        // Schlagschatten (C7): Haufen und stehende Objekte legen ihre Schatten in einen
        // eigenen Batch, der vor ihnen auf den Bildschirm kommt - so liegen alle Schatten
        // am Boden, auch die nach hinten fallenden unter dem, was dahinter steht
        BeginCastShadows();
        spriteBatch.Begin();

        // Draw tilemap (Boden, Nahrungskacheln, Felder)
        DrawTileMap(spriteBatch);

        // Erlegte Wölfe sinken zu Boden und verblassen (RT)
        DrawFallen(spriteBatch);

        // Tiefenschicht: Bäume, lebende Tiere, Gebäude und Figuren in einem
        // sortierten Zug - wessen Sohle weiter unten im Bild steht, überdeckt,
        // was weiter oben steht (Haufen und Fleisch liegen flach in DrawTileMap)
        DrawUnits(spriteBatch);
        EndCastShadows();

        // Pfeile im Flug über allem, was steht (A3)
        DrawArrows(spriteBatch);
        // Fallender Schnee und Laub (JZ9), unter dem Nebel
        DrawWeather(spriteBatch);

        // Nebel über Karte und Einheiten, unter Auswahlrahmen und Leisten.
        // Eigener linear-gesampelter Batch (fließende/gerundete Nebelkante) —
        // daher die Leisten/Selektion-Draws danach erst wieder im äußeren,
        // Punkt-gesampelten Deferred-Batch.
        spriteBatch.End();
        DrawFog(spriteBatch);
        spriteBatch.Begin();

        // Beim Setzen eines Gebäudes: Grundfläche unter dem Mauszeiger, grün wenn frei
        if (placing != null)
        {
            int size = BuildingRules.SizeOf(placing.Value);
            var ghost = TileScreenRect((int)mouseGridCell.X, (int)mouseGridCell.Y, size, size);
            var ghostColor = CanPlace(placing.Value, mouseGridCell) ? new Color(60, 200, 60) : new Color(220, 50, 40);
            spriteBatch.Draw(px, ghost, ghostColor * 0.4f);
        }

        // Draw selection rectangle
        if (selectionRectangle.Width > 0 && selectionRectangle.Height > 0)
        {
            spriteBatch.Draw(tileTexture, selectionRectangle, new Color(255, 255, 255, 100));
        }

        // Draw UI
        DrawUI(spriteBatch);

        spriteBatch.End();

        // Fade the screen in/out while transitioning.
        if (TransitionPosition > 0)
            ScreenManager.FadeBackBufferToBlack(1f - TransitionAlpha);
        MeasureDrawTime(drawWatch.Elapsed.TotalMilliseconds);
    }

    /// <summary>
    /// Bodenkacheln: Gras, Sand und Wasser aus den großen Bodenbildern, sonst die
    /// gezeichneten Kacheltexturen, am Wasser die Uferlinie. Unter Bäumen, Stein
    /// und Gold liegt Gras, wenn sie als Sprites geladen sind - DrawTree (in der
    /// Tiefenschicht) und DrawPile (in DrawTileMap) stellen sie darauf; der dunkle Waldboden zeigte
    /// neben einzelnen Bäumen sein Kachelquadrat. Draw ruft das in einem eigenen
    /// SpriteBatch mit SamplerState.LinearWrap auf: die Bodenbilder sind
    /// kachelbar, und das treibende Wasser greift über den Bildrand hinaus.
    /// </summary>
    private void DrawGround(SpriteBatch spriteBatch)
    {
        // Schnee auf den Feldern nur, wenn er auch sonst liegt (Jahreszeit-Shader da)
        float fieldSnow = SeasonGroundShaded ? _look.Snow : 0f;
        for (int x = 0; x < tileMap.Width; x++)
        {
            for (int y = 0; y < tileMap.Height; y++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null) continue;
                // Gras, Sand, Wasser und Wege (C16) hat DrawGroundShaded schon gezeichnet
                if (GroundShaded && !tile.Farm) continue;

                var rect = TileScreenRect(x, y);
                if (!rect.Intersects(screenBounds)) continue;

                bool grassUnder = tile.Type == TileType.Grassland || PileSprites(tile.Type).Length > 0
                                  || (tile.Type == TileType.Forest && _treeSprites.Length > 0);
                if (tile.Type == TileType.Water && _waterGroundTex != null)
                    DrawWater(spriteBatch, x, y, rect);
                else if (tile.Farm && _soilTex != null && _wheatTex != null)
                {
                    DrawField(spriteBatch, tile, rect);
                    // Jahreszeiten (JZ6): Schnee auf dem Acker, die Furchen scheinen durch
                    if (fieldSnow > 0f)
                        DrawGroundImage(spriteBatch, _snowTex, x, y, rect, alpha: fieldSnow * 0.85f);
                }
                else if (tile.RoadLevel >= 1)
                {
                    // Wege (C12): Feldweg, befestigt oder gepflastert je Stufe
                    EnsureRoadTextures();
                    var weg = tile.RoadLevel switch { 2 => _road2Tex, 3 => _road3Tex, _ => _road1Tex };
                    if (weg != null)
                        DrawGroundImage(spriteBatch, weg, x, y, rect);
                }
                else if (tile.Type == TileType.Sand && _sandTex != null)
                    DrawGroundImage(spriteBatch, _sandTex, x, y, rect);
                else if (grassUnder && _grassTex != null)
                    DrawGroundImage(spriteBatch, _grassTex, x, y, rect);
                else if (GetTileTexture(tile) is { } tex)
                    spriteBatch.Draw(tex, rect, Color.White);
                if (tile.Type == TileType.Water)
                    DrawShore(spriteBatch, x, y, rect);
            }
        }
    }

    /// <summary>
    /// Ob auf Kachel (x, y) ein Weg gezeichnet wird (C16).
    /// VERTRAG: true genau dann, wenn tileMap.GetTile(x, y) nicht null ist, RoadLevel &gt;= 1, Type
    /// TileType.Grassland oder TileType.Sand, kein Gebäude (string.IsNullOrEmpty(Building)), kein
    /// Feld (Farm false) und kein fester Rohstoff: ResourceType null oder Food.IsWild() - ein
    /// wanderndes Tier unterbricht den Weg nicht.
    /// </summary>
    internal bool RoadDrawnAt(int x, int y)
    {
        // Kachel außerhalb der Karte: kein Weg
        var tile = tileMap.GetTile(x, y);
        if (tile == null)
            return false;
        // Wegkachel: Stufe 1 oder höher, Gras oder Sand, ohne Gebäude, Feld und
        // festen Rohstoff - ein wanderndes Tier unterbricht den Weg nicht
        return tile.RoadLevel >= 1
               && (tile.Type == TileType.Grassland || tile.Type == TileType.Sand)
               && string.IsNullOrEmpty(tile.Building)
               && !tile.Farm
               && (tile.ResourceType == null || tile.Food.IsWild());
    }

    /// <summary>
    /// Die Wegkarte zum Hochladen (C16): das Gesehene (_roadMapData), dazu für zwei nur schräg
    /// benachbarte Wegkacheln eine Kachel dazwischen - der Wege-Shader verbindet nur gerade
    /// Nachbarn, sonst bekäme ein schräg ausgetretener Pfad Lücken.
    /// VERTRAG: _roadDrawData neu anlegen, falls null oder nicht so lang wie _roadMapData; dann
    /// Array.Copy(_roadMapData, _roadDrawData, Länge). Weg(x, y): innerhalb der Karte und
    /// _roadMapData[y * Width + x].R &gt; 127; frei(x, y): _roadMapData[...].G &lt; 128 (kein Gebäude).
    /// Für jede Wegkachel (x, y), y außen und x innen aufsteigend, und zuerst dy = 1, dann dy = -1:
    /// ist (x + 1, y + dy) Weg, aber weder (x + 1, y) noch (x, y + dy), dann in _roadDrawData R = 255
    /// bei (x + 1, y), falls frei, sonst bei (x, y + dy), falls frei, sonst nichts. Geprüft wird nur
    /// gegen _roadMapData (nie gegen schon Aufgefülltes). Keine Arrays oder Listen je Kachel anlegen
    /// (läuft alle 0,25 s über die ganze Karte). Rückgabe _roadDrawData.
    /// </summary>
    internal Color[] RoadDrawData()
    {
        // Die Wegkarte zum Hochladen: das Gesehene, dazu die schrägen Lücken
        if (_roadDrawData == null || _roadDrawData.Length != _roadMapData.Length)
            _roadDrawData = new Color[_roadMapData.Length];
        Array.Copy(_roadMapData, _roadDrawData, _roadMapData.Length);

        int w = tileMap.Width, h = tileMap.Height;
        // Wegkachel: rot im Gesehenen
        bool Weg(int x, int y)
            => x >= 0 && y >= 0 && x < w && y < h && _roadMapData[y * w + x].R > 127;
        // Freie Kachel: kein Gebäude (grün im Gesehenen)
        bool frei(int x, int y)
            => x >= 0 && y >= 0 && x < w && y < h && _roadMapData[y * w + x].G < 128;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (!Weg(x, y))
                    continue;
                // Schräg benachbarte Wegkachel: eine der beiden Kantenkacheln
                // auffüllen, damit der Shader die Diagonale verbindet
                for (int s = 0; s < 2; s++)
                {
                    int dy = s == 0 ? 1 : -1;
                    if (!Weg(x + 1, y + dy))
                        continue;
                    if (Weg(x + 1, y) || Weg(x, y + dy))
                        continue;
                    if (frei(x + 1, y))
                        _roadDrawData[(y) * w + (x + 1)].R = 255;
                    else if (frei(x, y + dy))
                        _roadDrawData[(y + dy) * w + (x)].R = 255;
                }
            }
        }
        return _roadDrawData;
    }

    /// <summary>
    /// Die Wege als eigener Durchgang über dem Boden (C16), Aussehen je Weg-Stufe.
    /// VERTRAG: stufe = tileMap.CurrentRoadLevel; nichts, wenn _roadEffect oder _roadMap null ist oder
    /// stufe &lt; 1. road = RoadTextureFor(stufe); p = _roadEffect.Parameters, alles per ?.SetValue:
    /// MapTiles = new Vector2(tileMap.Width, tileMap.Height); RoadTexture = road; NoiseTexture =
    /// _groundNoise; RoadScale = road.Width &lt;= 64 ? 1f : tileMap.TileSize * ROAD_TEXELS / (float)road.Width;
    /// je Stufe HalfWidth, Curb, Ruts, Crown, Fray und Tint (Vector3):
    /// - 1 (Pflasterstraße mit Randsteinen): 0.24f, 1f, 0f, 0f, 0.4f, (0.80f, 0.79f, 0.74f);
    /// - 2 (Erdweg mit Fahrspuren, ausgefranst): 0.27f, 0f, 1f, 0f, 1f, (1f, 1f, 1f);
    /// - 3 und höher (gewölbter Schotter): 0.30f, 0.35f, 0f, 1f, 0.2f, (0.88f, 0.87f, 0.83f);
    /// VergeColor = new Vector3(0.42f, 0.36f, 0.26f). Dann spriteBatch.Begin(SpriteSortMode.Immediate,
    /// BlendState.AlphaBlend, SamplerState.PointClamp, null, null, _roadEffect); spriteBatch.Draw(_roadMap,
    /// TileScreenRect(0, 0, tileMap.Width, tileMap.Height), Color.White); spriteBatch.End();
    /// ReleaseTextureUnits().
    /// </summary>
    private void DrawRoads(SpriteBatch spriteBatch)
    {
        // Die erreichte Weg-Stufe; in der Dunklen Zeit (Stufe 0) gibt es keine Wege
        int stufe = tileMap.CurrentRoadLevel;
        if (_roadEffect == null || _roadMap == null || stufe < 1)
            return;

        var road = RoadTextureFor(stufe);
        var p = _roadEffect.Parameters;
        p["MapTiles"]?.SetValue(new Vector2(tileMap.Width, tileMap.Height));
        p["RoadTexture"]?.SetValue(road);
        p["NoiseTexture"]?.SetValue(_groundNoise);
        p["RoadScale"]?.SetValue(road.Width <= 64 ? 1f : tileMap.TileSize * ROAD_TEXELS / (float)road.Width);

        // Aussehen je Stufe: Breite, Randsteine, Fahrspuren, Krone, Ausfransung, Ton
        var (halfWidth, curb, ruts, crown, fray, tint) = stufe switch
        {
            1 => (0.24f, 1f, 0f, 0f, 0.4f, new Vector3(0.80f, 0.79f, 0.74f)),
            2 => (0.27f, 0f, 1f, 0f, 1f, new Vector3(1f, 1f, 1f)),
            _ => (0.30f, 0.35f, 0f, 1f, 0.2f, new Vector3(0.88f, 0.87f, 0.83f)),
        };
        p["HalfWidth"]?.SetValue(halfWidth);
        p["Curb"]?.SetValue(curb);
        p["Ruts"]?.SetValue(ruts);
        p["Crown"]?.SetValue(crown);
        p["Fray"]?.SetValue(fray);
        p["Tint"]?.SetValue(tint);
        p["VergeColor"]?.SetValue(new Vector3(0.42f, 0.36f, 0.26f));

        spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, _roadEffect);
        spriteBatch.Draw(_roadMap, TileScreenRect(0, 0, tileMap.Width, tileMap.Height), Color.White);
        spriteBatch.End();
        ReleaseTextureUnits();
    }

    /// <summary>
    /// Die Türwege-Rechtecke in Welt-Pixeln (T16): für jedes Gebäude, an dessen Tür eine
    /// Straße herangelegt ist (DoorRoadOf), ein Rechteck in der Türspalte von der Unterkante
    /// des Gebäudes bis zur Türschwelle, so breit wie das Wegband, das der Wegeschader auf der
    /// erreichten Wegstufe zeichnet - so läuft der Weg nahtlos unter dem Gebäude hindurch bis
    /// an die Tür.
    /// VERTRAG:
    /// - Leere Liste, wenn tileMap.CurrentRoadLevel &lt; 1.
    /// stufe = tileMap.CurrentRoadLevel; halbeBandbreite = je Stufe { 1 => 0.24f, 2 => 0.27f,
    /// _ => 0.30f } (dieselbe halbe Bandbreite wie DrawRoads).
    /// Für jedes Gebäude in tileMap.Buildings, in dieser Reihenfolge: door = DoorRoadOf(b);
    /// null, dann kein Rechteck. Sonst ts = tileMap.TileSize; x = door.DoorTile.X,
    /// y = door.DoorTile.Y:
    /// - links = (x + 0.5f - halbeBandbreite) * ts, breite = 2f * halbeBandbreite * ts,
    /// - oben = y * ts (Unterkante des Gebäudes), hoehe =
    ///   Math.Max(door.Depth, (0.5f - halbeBandbreite) * ts) (mindestens bis an die
    ///   Bandkante des Wegetils in der Türzeile, damit sich beides berührt),
    /// - alle Ränder gerundet zur ganzen Zahl, als Rectangle aufgenommen.
    /// Reine Logik ohne Grafiken: tools/spielablauf läuft ohne Renderer.
    /// </summary>
    internal List<Rectangle> DoorRoadRects()
    {
        var list = new List<Rectangle>();
        // Keine Wege, keine Türwege
        if (tileMap.CurrentRoadLevel < 1)
            return list;
        // Halbe Bandbreite auf der erreichten Wegstufe, wie DrawRoads
        float halbe = tileMap.CurrentRoadLevel switch
        {
            1 => 0.24f,
            2 => 0.27f,
            _ => 0.30f,
        };
        int ts = tileMap.TileSize;
        foreach (var b in tileMap.Buildings)
        {
            if (DoorRoadOf(b) is not { } door)
                continue;
            int x = (int)door.DoorTile.X, y = (int)door.DoorTile.Y;
            int links = (int)Math.Round((x + 0.5f - halbe) * ts);
            int breite = (int)Math.Round(2f * halbe * ts);
            int oben = y * ts;
            int hoehe = (int)Math.Ceiling(Math.Max(door.Depth, (0.5f - halbe) * ts));
            list.Add(new Rectangle(links, oben, breite, hoehe));
        }
        return list;
    }

    /// <summary>
    /// Die Türwege unter den Gebäuden zeichnen (T16): je Türspalte, in der eine Straße bis an
    /// die Tür herangeführt ist, ein Stück des Wegbilds von der Unterkante des Gebäudes bis an
    /// die Türschwelle - der Weg führt an die Tür. Farbe und Breite wie die erreichte Stufe in
    /// DrawRoads.
    /// VERTRAG:
    /// - nichts, wenn _roadEffect oder _roadMap null ist, tileMap.CurrentRoadLevel &lt; 1 oder
    ///   DoorRoadRects() leer ist.
    /// stufe = tileMap.CurrentRoadLevel; road = RoadTextureFor(stufe); null, dann nichts.
    /// Tint = je Stufe { 1 => (0.80f, 0.79f, 0.74f), 2 => (1f, 1f, 1f), _ =>
    /// (0.88f, 0.87f, 0.83f) } - identisch mit DrawRoads.
    /// Maßstab = road.Width &lt;= 64 ? 1f : ROAD_TEXELS (Texturel pro Welt-Pixel, siehe
    /// RoadScale in DrawRoads); für jedes Rechteck r aus DoorRoadRects() (Welt-Pixel): Quellrechteck
    /// ((int)(r.X * Maßstab) % road.Width, (int)(r.Y * Maßstab) % road.Height,
    /// Math.Min(r.Width * Maßstab, road.Width), Math.Min(r.Height * Maßstab, road.Height)) -
    /// der Stoff setzt sich exakt fort, als hätte der Shader ihn abgetastet;
    /// Ziel = r über WorldToScreen auf den Bildschirm gebracht (Ecken abgerundet wie
    /// TileScreenRect), außerhalb von screenBounds nichts; SpriteBatch.Draw(road, Ziel,
    /// Quellrechteck, Tint).
    /// Davor spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
    /// SamplerState.LinearWrap) - das Quellrechteck darf über den Bildrand des kachelbaren
    /// Wegbilds hinausreichen -, danach spriteBatch.End() und ReleaseTextureUnits().
    /// </summary>
    private void DrawDoorRoad(SpriteBatch spriteBatch)
    {
        // Keine Wege, nichts zu malen; ohne Wege-Effekt nichts zu sehen
        if (_roadEffect == null || _roadMap == null)
            return;
        int stufe = tileMap.CurrentRoadLevel;
        if (stufe < 1)
            return;
        var road = RoadTextureFor(stufe);
        if (road == null)
            return;
        var rects = DoorRoadRects();
        if (rects.Count == 0)
            return;

        // Der Wegton der Wegstufe, wie in DrawRoads
        var tint = stufe switch
        {
            1 => new Color(0.80f, 0.79f, 0.74f),
            2 => new Color(1f, 1f, 1f),
            _ => new Color(0.88f, 0.87f, 0.83f),
        };
        // Texturel pro Welt-Pixel: prozedurale 32er-Weg 1:1, sonst ROAD_TEXELS
        float maßstab = road.Width <= 64f ? 1f : ROAD_TEXELS;

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearWrap);
        foreach (var r in rects)
        {
            // r liegt in Welt-Pixeln; gezeichnet wird ohne Kameramatrix, also selbst
            // auf den Bildschirm bringen - sonst landen die Stücke fest auf dem
            // Bildschirm verstreut im Gras, statt unter den Türen
            var oben = WorldToScreen(new Vector2(r.Left, r.Top));
            var unten = WorldToScreen(new Vector2(r.Right, r.Bottom));
            int left = (int)MathF.Floor(oben.X), top = (int)MathF.Floor(oben.Y);
            var ziel = new Rectangle(left, top, (int)MathF.Floor(unten.X) - left, (int)MathF.Floor(unten.Y) - top);
            if (!ziel.Intersects(screenBounds))
                continue;
            // Der Stoff bleibt an der Welt verankert, wie im Wege-Shader
            int sw = Math.Min(road.Width, Math.Max(1, (int)(r.Width * maßstab)));
            int sh = Math.Min(road.Height, Math.Max(1, (int)(r.Height * maßstab)));
            int sx = (int)(r.X * maßstab) % road.Width;
            int sy = (int)(r.Y * maßstab) % road.Height;
            spriteBatch.Draw(road, ziel, new Rectangle(sx, sy, sw, sh), tint);
        }
        spriteBatch.End();
        ReleaseTextureUnits();
    }

    /// <summary>
    /// Gibt nach einem eigenen Shader-Durchgang alle Texture Units frei (C16). Unter OpenGL darf
    /// dasselbe Bild nie an zwei Units zugleich hängen - auch nicht über Durchgänge hinweg (das
    /// Rauschbild nutzen Boden- und Wege-Shader) -, sonst zeichnet der Nebel danach die ganze
    /// Spielfläche schwarz.
    /// VERTRAG: graphicsDevice.Textures[i] = null für i von 0 bis 15.
    /// </summary>
    private void ReleaseTextureUnits()
    {
        // Alle Texture Units leeren, damit kein Bild an zwei Units zugleich hängt
        for (int i = 0; i < 16; i++)
            graphicsDevice.Textures[i] = null;
    }

    /// <summary>Ob der Boden aus dem Bodenshader kommt (Effects/Boden geladen).</summary>
    private bool GroundShaded => _groundControl != null;

    /// <summary>
    /// Gras, Sand und Wasser in einem Zug mit dem Bodenshader: das Steuerbild über
    /// die ganze Karte gelegt, der Shader rechnet daraus jeden Bildpunkt. Felder
    /// legt DrawGround danach darüber.
    /// </summary>
    private void DrawGroundShaded(SpriteBatch spriteBatch)
    {
        var p = _groundEffect.Parameters;
        p["MapTiles"]?.SetValue(new Vector2(tileMap.Width, tileMap.Height));
        p["Time"]?.SetValue(animationTime);
        // DetailScale gilt für Sand, Wasser und Erde: deshalb Breite des Sandbilds (1024), nicht des Grasbilds (1328)
        p["DetailScale"]?.SetValue(tileMap.TileSize * GROUND_TEXELS / (float)_sandTex.Width);
        // Gras bekommt seinen eigenen, feineren Maßstab (GRASS_TEXELS) mit der Breite des Grasbilds
        p["GrassScale"]?.SetValue(tileMap.TileSize * GRASS_TEXELS / (float)_grassTex.Width);
        p["LiveTexture"]?.SetValue(_groundLive);
        p["GrassTexture"]?.SetValue(_grassTex);
        p["SandTexture"]?.SetValue(_sandTex);
        // Dünen und Kies nur, wenn beide Bilder da sind - sonst bleibt der Sand wie bisher
        bool variety = _sandDuneTex != null && _sandGravelTex != null;
        p["SandVariety"]?.SetValue(variety ? 1f : 0f);
        p["DuneTexture"]?.SetValue(_sandDuneTex ?? _sandTex);
        p["GravelTexture"]?.SetValue(_sandGravelTex ?? _sandTex);
        // Fehlt ein Bild, steht das Grundgras dafür
        p["DryGrassTexture"]?.SetValue(_dryGrassTex ?? _grassTex);
        p["LushGrassTexture"]?.SetValue(_lushGrassTex ?? _grassTex);
        p["FlowerGrassTexture"]?.SetValue(_flowerGrassTex ?? _grassTex);
        p["TallGrassTexture"]?.SetValue(_tallGrassTex ?? _grassTex);
        p["BareEarthTexture"]?.SetValue(_bareEarthTex ?? _dryGrassTex ?? _grassTex);
        p["NoiseTexture"]?.SetValue(_groundNoise);

        spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp,
                          null, null, _groundEffect);
        spriteBatch.Draw(_groundControl, TileScreenRect(0, 0, tileMap.Width, tileMap.Height), Color.White);
        spriteBatch.End();
        // Texture Units freigeben, siehe ReleaseTextureUnits
        ReleaseTextureUnits();
    }

    // Das Laubbild (Boden/laub) zeigt nur rund 20 Blätter über die ganze Breite - in der
    // Bilddichte des Grases wäre jedes Blatt so groß wie ein Kopf; so oft öfter wiederholt
    private const float LEAF_TEX_REPEAT = 3f;

    /// <summary>Was man gerade von der Jahreszeit sieht (JZ6); ohne Jahreszeiten wie im Sommer.</summary>
    private SeasonLook CurrentSeasonLook => SeasonLook.At(tileMap.Seasons, _gameSeconds, tileMap.Climate);

    /// <summary>Ob der Boden die Jahreszeit zeigt: Bodenshader, Effects/Jahreszeit und Schneebild da.</summary>
    private bool SeasonGroundShaded => GroundShaded && _seasonEffect != null && _snowTex != null && _lakeMap != null;

    /// <summary>
    /// Die Jahreszeit auf dem Boden (JZ6), zwei Durchgänge von Effects/Jahreszeit über dem
    /// Steuerbild, wie DrawGroundShaded über die ganze Karte.
    /// VERTRAG:
    /// - nichts, wenn SeasonGroundShaded false ist oder CurrentSeasonLook.IsPlain (Sommer, aus);
    /// - Technik Toenung mit MultiplyTwice nur bei Green, Autumn oder Dry über 0; Technik Decke
    ///   mit BlendState.AlphaBlend nur bei Snow, Ice oder Litter über 0;
    /// - Parameter per ?.SetValue: MapTiles, je Bild Scale = TileSize * GROUND_TEXELS / Bildbreite
    ///   (fehlt es: 1; das Laubbild dazu mal LEAF_TEX_REPEAT), die sechs Werte aus SeasonLook, HasIce/HasLeaves/HasSlush 1 oder 0,
    ///   LiveTexture = _groundLive, LakeTexture = _lakeMap, NoiseTexture = _groundNoise, die vier
    ///   Bilder (fehlende als null);
    /// - nach jedem Durchgang ReleaseTextureUnits (C16: die Techniken legen das Rauschbild an
    ///   verschiedene Units).
    /// </summary>
    private void DrawSeasonGround(SpriteBatch spriteBatch)
    {
        if (!SeasonGroundShaded)
            return;
        var look = CurrentSeasonLook;
        if (look.IsPlain)
            return;
        var p = _seasonEffect.Parameters;
        float Scale(Texture2D t) => t == null ? 1f : tileMap.TileSize * GROUND_TEXELS / (float)t.Width;
        p["MapTiles"]?.SetValue(new Vector2(tileMap.Width, tileMap.Height));
        p["SnowScale"]?.SetValue(Scale(_snowTex));
        p["IceScale"]?.SetValue(Scale(_iceTex));
        p["LeafScale"]?.SetValue(Scale(_leafTex) * LEAF_TEX_REPEAT);
        p["SlushScale"]?.SetValue(Scale(_slushTex));
        p["Green"]?.SetValue(look.Green);
        p["Autumn"]?.SetValue(look.Autumn);
        p["Dry"]?.SetValue(look.Dry);
        p["Snow"]?.SetValue(look.Snow);
        p["Ice"]?.SetValue(look.Ice);
        p["Litter"]?.SetValue(look.Litter);
        p["HasIce"]?.SetValue(_iceTex != null ? 1f : 0f);
        p["HasLeaves"]?.SetValue(_leafTex != null ? 1f : 0f);
        p["HasSlush"]?.SetValue(_slushTex != null ? 1f : 0f);
        p["LiveTexture"]?.SetValue(_groundLive);
        p["LakeTexture"]?.SetValue(_lakeMap);
        p["NoiseTexture"]?.SetValue(_groundNoise);
        p["SnowTexture"]?.SetValue(_snowTex);
        p["IceTexture"]?.SetValue(_iceTex);
        p["LeafTexture"]?.SetValue(_leafTex);
        p["SlushTexture"]?.SetValue(_slushTex);

        var rect = TileScreenRect(0, 0, tileMap.Width, tileMap.Height);
        if (look.Green > 0f || look.Autumn > 0f || look.Dry > 0f)
        {
            _seasonEffect.CurrentTechnique = _seasonEffect.Techniques["Toenung"];
            spriteBatch.Begin(SpriteSortMode.Immediate, MultiplyTwice, SamplerState.LinearClamp, null, null, _seasonEffect);
            spriteBatch.Draw(_groundControl, rect, Color.White);
            spriteBatch.End();
            ReleaseTextureUnits();
        }
        if (look.Snow > 0f || look.Ice > 0f || look.Litter > 0f)
        {
            _seasonEffect.CurrentTechnique = _seasonEffect.Techniques["Decke"];
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, _seasonEffect);
            spriteBatch.Draw(_groundControl, rect, Color.White);
            spriteBatch.End();
            ReleaseTextureUnits();
        }
    }

    /// <summary>
    /// Die Farbe einer Kachel auf der Minikarte in der Jahreszeit (JZ6): Wiese herbstlich, dürr
    /// oder frisch, Schnee auf Land, Eis auf den Seen, die ganz zufrieren. Gebäude, Felsen und
    /// Gold bleiben, wie sie sind.
    /// </summary>
    private Color SeasonMinimapColour(Color c, Data.Tile tile, int x, int y, SeasonLook look)
    {
        if (look.IsPlain || !string.IsNullOrEmpty(tile.Building))
            return c;
        var schnee = new Color(232, 237, 242);
        switch (tile.Type)
        {
            case TileType.Water:
                _lakeTiles ??= tileMap.FreezingLakeTiles();
                return _lakeTiles[y * tileMap.Width + x] ? Color.Lerp(c, new Color(200, 222, 234), look.Ice) : c;
            case TileType.Grassland:
                c = Color.Lerp(c, new Color(170, 148, 72), look.Autumn * 0.55f + look.Dry * 0.5f);
                c = Color.Lerp(c, new Color(118, 188, 78), look.Green * 0.3f);
                return Color.Lerp(c, schnee, look.Snow * 0.85f);
            case TileType.Forest:
                c = Color.Lerp(c, new Color(150, 108, 52), look.Autumn * (1f - look.Bare) * 0.35f);
                return Color.Lerp(c, schnee, look.Snow * 0.45f);
            case TileType.Sand:
                return Color.Lerp(c, schnee, look.Snow * 0.7f);
            default:
                return c;
        }
    }

    /// <summary>
    /// Das Steuerbild des Bodenshaders: je Kachel GROUND_CONTROL_TEXELS² Texel, rot
    /// Sand, grün Wasser, blau die Wassertiefe. Jeder Texel mittelt die Kacheln um
    /// sich mit einer Glockenkurve (GROUND_SMOOTHING): auf einer Kachelgrenze steht
    /// so genau die Hälfte, und der Shader zieht dort, mit Rauschen verschoben,
    /// eine weiche, unregelmäßige Grenze statt einer Kachelkante. Die Tiefe wächst
    /// mit dem Abstand zum Land, voll ab vier Kacheln. Sand und Wasser ändern sich
    /// im Spiel nicht - das Bild entsteht einmal je Karte.
    /// </summary>
    private Texture2D BuildGroundControl(GraphicsDevice gd)
    {
        int w = tileMap.Width, h = tileMap.Height, r = GROUND_CONTROL_TEXELS;
        var fields = new float[3, w, h];   // Sand, Wasser, Tiefe je Kachel
        var dist = new int[w, h];          // Abstand zum Land in Schritten, auch schräg
        var queue = new Queue<(int x, int y)>();
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                var type = tileMap.GetTile(x, y).Type;
                fields[0, x, y] = type == TileType.Sand ? 1f : 0f;
                fields[1, x, y] = type == TileType.Water ? 1f : 0f;
                dist[x, y] = type == TileType.Water ? int.MaxValue : 0;
                if (type != TileType.Water)
                    queue.Enqueue((x, y));
            }
        }
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || dist[nx, ny] <= dist[x, y] + 1)
                        continue;
                    dist[nx, ny] = dist[x, y] + 1;
                    queue.Enqueue((nx, ny));
                }
            }
        }
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                fields[2, x, y] = fields[1, x, y] > 0f ? Math.Clamp((dist[x, y] - 1) / 3f, 0f, 1f) : 0f;
                // Stein und Gold am Wasser liegen auf dem Strand - der Kartenbau macht
                // nur Wiese am Ufer zu Sand, und der Haufen stand auf einem Grasfleck
                var type = tileMap.GetTile(x, y).Type;
                if (type is TileType.Mountain or TileType.GoldMine && dist[x, y] == 0 && NextToWater(x, y))
                    fields[0, x, y] = 1f;
            }
        }

        // Gewichte je Lage im Kachelinneren und Nachbarkachel (-2 bis 2)
        var weight = new float[r, 5];
        for (int s = 0; s < r; s++)
        {
            for (int k = 0; k < 5; k++)
            {
                float d = k - 2 + 0.5f - (s + 0.5f) / r;
                weight[s, k] = MathF.Exp(-d * d / (2f * GROUND_SMOOTHING * GROUND_SMOOTHING));
            }
        }
        var data = new Color[w * r * h * r];
        var sum = new float[3];
        for (int ty = 0; ty < h * r; ty++)
        {
            int cy = ty / r, sy = ty % r;
            for (int tx = 0; tx < w * r; tx++)
            {
                int cx = tx / r, sx = tx % r;
                float total = 0f;
                sum[0] = sum[1] = sum[2] = 0f;
                for (int j = 0; j < 5; j++)
                {
                    int ny = Math.Clamp(cy + j - 2, 0, h - 1);
                    for (int i = 0; i < 5; i++)
                    {
                        int nx = Math.Clamp(cx + i - 2, 0, w - 1);
                        float k = weight[sx, i] * weight[sy, j];
                        total += k;
                        for (int f = 0; f < 3; f++)
                            sum[f] += k * fields[f, nx, ny];
                    }
                }
                data[ty * w * r + tx] = new Color(sum[0] / total, sum[1] / total, sum[2] / total, 1f);
            }
        }
        var tex = new Texture2D(gd, w * r, h * r);
        tex.SetData(data);
        return tex;
    }

    /// <summary>Ob eine der acht Nachbarkacheln von (x, y) Wasser ist.</summary>
    private bool NextToWater(int x, int y)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if ((dx != 0 || dy != 0) && tileMap.GetTile(x + dx, y + dy)?.Type == TileType.Water)
                    return true;
        return false;
    }

    /// <summary>Kastenfilter mit Radius r, waagerecht und senkrecht, über den Rand hinweg kachelbar.</summary>
    private static float[] BoxBlurWrap(float[] v, int size, int r)
    {
        var tmp = new float[v.Length];
        var dst = new float[v.Length];
        float inv = 1f / (2 * r + 1);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float acc = 0f;
                for (int k = -r; k <= r; k++)
                    acc += v[y * size + ((x + k) % size + size) % size];
                tmp[y * size + x] = acc * inv;
            }
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float acc = 0f;
                for (int k = -r; k <= r; k++)
                    acc += tmp[((y + k) % size + size) % size * size + x];
                dst[y * size + x] = acc * inv;
            }
        return dst;
    }

    /// <summary>
    /// Kachelbares Rauschen für den Bodenshader, 256² Texel, in jedem Farbkanal ein
    /// eigenes: Wertrauschen in vier Oktaven ab einem 8×8-Gitter, auf gleichmäßig
    /// verteilte Werte von 0 bis 1 gebracht - so trifft eine Schwelle im Shader einen
    /// vorhersehbaren Anteil der Fläche. Mit Mipmaps, damit es beim Herauszoomen
    /// nicht flimmert; fester Seed, derselbe Boden bei jedem Start.
    /// finestCells: das feinste Gitter (64 für den Boden; der Nebel nimmt nur 8 und 16 und ist
    /// darum weich, Nutzer 2026-12-13: „Nebel grösser und weicher“). blur: so viele Texel weit
    /// wird jeder Kanal vor dem Angleichen weichgezeichnet (dreimal Kastenfilter, kachelbar) -
    /// das glättet auch die Knicke des Wertrauschens an den Gitterlinien („noch etwas weicher“).
    /// </summary>
    private static Texture2D BuildNoiseTexture(GraphicsDevice gd, int finestCells = 64, int seed = 4711, int blur = 0)
    {
        const int size = 256;
        var rng = new Random(seed);
        var level = new Vector4[size * size];
        for (int c = 0; c < 4; c++)
        {
            var v = new float[size * size];
            float amp = 1f;
            for (int cells = 8; cells <= finestCells; cells *= 2, amp *= 0.5f)
            {
                var grid = new float[cells * cells];
                for (int i = 0; i < grid.Length; i++)
                    grid[i] = (float)rng.NextDouble();
                float cell = size / (float)cells;
                for (int y = 0; y < size; y++)
                {
                    int y0 = (int)(y / cell), y1 = (y0 + 1) % cells;
                    float fy = MathHelper.SmoothStep(0f, 1f, y / cell - y0);
                    for (int x = 0; x < size; x++)
                    {
                        int x0 = (int)(x / cell), x1 = (x0 + 1) % cells;
                        float fx = MathHelper.SmoothStep(0f, 1f, x / cell - x0);
                        float top = MathHelper.Lerp(grid[y0 * cells + x0], grid[y0 * cells + x1], fx);
                        float bottom = MathHelper.Lerp(grid[y1 * cells + x0], grid[y1 * cells + x1], fx);
                        v[y * size + x] += amp * MathHelper.Lerp(top, bottom, fy);
                    }
                }
            }
            for (int pass = 0; blur > 0 && pass < 3; pass++)
                v = BoxBlurWrap(v, size, blur);
            // Rang statt Wert: gleichmäßig verteilt
            var order = Enumerable.Range(0, v.Length).OrderBy(i => v[i]).ToArray();
            for (int i = 0; i < order.Length; i++)
            {
                float rank = i / (float)(order.Length - 1);
                ref var texel = ref level[order[i]];
                if (c == 0) texel.X = rank;
                else if (c == 1) texel.Y = rank;
                else if (c == 2) texel.Z = rank;
                else texel.W = rank;
            }
        }
        var tex = new Texture2D(gd, size, size, true, SurfaceFormat.Color);
        for (int lv = 0, s = size; lv < tex.LevelCount; lv++, s /= 2)
        {
            tex.SetData(lv, null, level.Select(t => new Color(t)).ToArray(), 0, s * s);
            if (s == 1)
                break;
            // nächste Stufe: je 2×2 Texel gemittelt
            int n = s / 2;
            var next = new Vector4[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    next[y * n + x] = (level[2 * y * s + 2 * x] + level[2 * y * s + 2 * x + 1]
                                       + level[(2 * y + 1) * s + 2 * x] + level[(2 * y + 1) * s + 2 * x + 1]) / 4f;
                }
            }
            level = next;
        }
        return tex;
    }

    /// <summary>
    /// Der Boden, wie Spieler 0 ihn zuletzt gesehen hat (G14): überträgt den Zustand der Karte
    /// ins Lebendbild (_groundLiveData), aber nur für Kacheln, die er gerade sieht. Im Nebel
    /// bleibt der zuletzt gesehene Stand - ein Trampelpfad, den dort ein unsichtbarer Gegner
    /// austritt, ein Weg, den er anlegt, oder ein Tier, das durchs hohe Gras zieht, zeigt sich
    /// erst, wenn wieder jemand hinsieht.
    /// VERTRAG: _groundLiveData = new Color[tileMap.Width * tileMap.Height], falls null oder
    /// kürzer. Dann für jede Kachel (x, y), falls all oder tileMap.IsTileVisible(x, y, 0): der
    /// Eintrag y * tileMap.Width + x = new Color(rot, grün, blau, alpha) mit rot = 0 ohne
    /// Trampelpfad (!tile.IsPath) - einzelne Tritte sieht man nicht -, mit Pfad 1 (immer
    /// gleich, G15), auf einer Wegkachel (RoadDrawnAt) mit Pfad 0.35f - dort nur
    /// niedergetretenes Gras, keine nackte Erde, die Kante zeichnet der Weg selbst (C16);
    /// grün = 1, wenn Type oder GroundType TileType.Forest ist - der Waldboden bleibt, wenn die
    /// Bäume gefällt sind (G15) -, sonst 0;
    /// blau = 1 bei einem Fischschwarm mit Nahrung (Food == FoodSource.Fish und ResourceAmount
    /// &gt; 0), sonst 0; alpha = TallGrassAt(x, y). Ebenso die Wegkarte (C16): _roadMapData wird
    /// angelegt wie _groundLiveData, Eintrag = new Color(RoadDrawnAt(x, y) ? 1f : 0f, Gebäude auf
    /// der Kachel ? 1f : 0f, 0f, 1f). Alle anderen Einträge bleiben unverändert.
    /// </summary>
    internal void UpdateGroundMemory(bool all)
    {
        // Das Lebendbild anlegen, falls es fehlt (ohne Grafik, etwa in tools/spielablauf) oder zu klein ist
        if (_groundLiveData == null || _groundLiveData.Length < tileMap.Width * tileMap.Height)
            _groundLiveData = new Color[tileMap.Width * tileMap.Height];
        // Die Wegkarte wie das Lebendbild anlegen (C16)
        if (_roadMapData == null || _roadMapData.Length < tileMap.Width * tileMap.Height)
            _roadMapData = new Color[tileMap.Width * tileMap.Height];
        int w = tileMap.Width;
        for (int y = 0; y < tileMap.Height; y++)
        {
            for (int x = 0; x < w; x++)
            {
                // Im Nebel bleibt der zuletzt gesehene Stand, außer all (Spielbeginn)
                if (!all && !tileMap.IsTileVisible(x, y, 0))
                    continue;
                var tile = tileMap.GetTile(x, y);
                bool fish = tile.Food == FoodSource.Fish && tile.ResourceAmount > 0;
                bool road = RoadDrawnAt(x, y);
                // Rot: ein Trampelpfad (IsPath), immer gleich - einzelne Tritte
                // sieht man nicht -, unter einem Weg 0.35 (niedergetretenes Gras);
                // Grün: Waldboden, auch wenn die Bäume gefällt sind (G15);
                // Blau: Fischschwarm mit Nahrung, Alpha: das hohe Gras
                float path = tile.IsPath ? (road ? 0.35f : 1f) : 0f;
                bool forest = tile.Type == TileType.Forest || tile.GroundType == TileType.Forest;
                _groundLiveData[y * w + x] = new Color(path, forest ? 1f : 0f, fish ? 1f : 0f, TallGrassAt(x, y));
                // Wegkarte (C16): rot Weg, grün Gebäude
                _roadMapData[y * w + x] = new Color(road ? 1f : 0f, string.IsNullOrEmpty(tile.Building) ? 0f : 1f, 0f, 1f);
            }
        }
    }

    /// <summary>
    /// Wie hoch Spieler 0 das Gras auf Kachel (x, y) zuletzt gesehen hat (G14), 0 bis 1 - so
    /// ändern sich die Büschel im Nebel nicht, wenn dort ein unsichtbares Tier steht oder
    /// jemand einen Pfad austritt.
    /// VERTRAG: außerhalb der Karte 0; ohne Lebendbild (_groundLiveData null - kein
    /// Bodenshader) TallGrassAt(x, y); sonst der Alphawert des Eintrags
    /// y * tileMap.Width + x geteilt durch 255f.
    /// </summary>
    internal float SeenTallGrassAt(int x, int y)
    {
        // Außerhalb der Karte: kein Gras
        if (x < 0 || y < 0 || x >= tileMap.Width || y >= tileMap.Height)
            return 0f;
        // Ohne Lebendbild (kein Bodenshader) wie bisher
        if (_groundLiveData == null)
            return TallGrassAt(x, y);
        // Der Alphawert des zuletzt gesehenen Stands
        return _groundLiveData[y * tileMap.Width + x].A / 255f;
    }

    /// <summary>
    /// Lädt den Boden, wie Spieler 0 ihn zuletzt gesehen hat (UpdateGroundMemory, G14), ins
    /// Lebendbild des Bodenshaders: rot ein Trampelpfad (Tile.IsPath), grün Waldboden, blau ein
    /// Fischschwarm, alpha das hohe Gras. all: auch die Kacheln im Nebel (Spielbeginn).
    /// </summary>
    private void RefreshGroundLive(bool all = false)
    {
        UpdateGroundMemory(all);
        _groundLive.SetData(_groundLiveData);
        _roadMap?.SetData(RoadDrawData());
    }

    /// <summary>
    /// Wertrauschen 0 bis 1: ein fester Wert je ganzzahligem Gitterpunkt, bilinear
    /// mit smootherstep geglättet.
    /// </summary>
    private static float ValueNoise(float fx, float fy, int salt)
    {
        // Fester Wert je Gitterpunkt (gx, gy)
        static float Wert(int gx, int gy, int s)
        {
            return (unchecked(gx * 73856093 ^ gy * 19349663 ^ (s + 1) * 83492791) & 0xFFFF) / 65535f;
        }

        int x0 = (int)MathF.Floor(fx);
        int y0 = (int)MathF.Floor(fy);
        float tx = fx - x0;
        float ty = fy - y0;
        // Smoothstep-Glättung
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);
        // Bilinear
        float oben = MathHelper.Lerp(Wert(x0, y0, salt), Wert(x0 + 1, y0, salt), tx);
        float unten = MathHelper.Lerp(Wert(x0, y0 + 1, salt), Wert(x0 + 1, y0 + 1, salt), tx);
        return MathHelper.Lerp(oben, unten, ty);
    }

    /// <summary>
    /// Wie hoch das Gras auf Kachel (x, y) wächst, 0 (kurz) bis 1 (hüfthoch): Flecken von
    /// etwa 6 x 5 Kacheln, mit der Karte festgelegt (G15). Gras wird nicht zu anderem Gras -
    /// kein Tier und kein einzelner Tritt ändert es. Nur was darübergelegt wird, verdeckt es:
    /// ein Trampelpfad, ein Weg, ein Gebäude, ein Feld, ein Beerenbusch. Wo bei der Erzeugung
    /// Wald, Stein oder Gold war, wächst auch nach dem Fällen und Abbauen kein hohes Gras.
    /// VERTRAG: 0, wenn tileMap.GetTile(x, y) null ist, ihr Type oder ihr GroundType nicht
    /// TileType.Grassland ist, ein Gebäude auf ihr steht (Building nicht null oder leer), Farm
    /// gilt, RoadLevel &gt;= 1 ist, IsPath gilt oder Food == FoodSource.Berries ist. Sonst
    /// v = ValueNoise(x / 6f, y / 5f, 0) * 0.65f + ValueNoise(x / 2.3f, y / 2.1f, 1) * 0.35f,
    /// t = MathHelper.Clamp((v - 0.47f) / 0.16f, 0f, 1f), Rückgabe t * t * (3f - 2f * t) - ohne
    /// Abzug für Tritte (Wear) und unabhängig von Tieren auf der Kachel.
    /// </summary>
    private float TallGrassAt(int x, int y)
    {
        var tile = tileMap.GetTile(x, y);
        // Kein hohes Gras: außerhalb der Karte, kein Grasland (auch nicht mehr,
        // wenn der Wald gefällt ist), Gebäude, Feld, Weg, Pfad oder Beerenbusch
        if (tile == null
            || tile.Type != TileType.Grassland
            || tile.GroundType != TileType.Grassland
            || !string.IsNullOrEmpty(tile.Building)
            || tile.Farm
            || tile.RoadLevel >= 1
            || tile.IsPath
            || tile.Food == FoodSource.Berries)
            return 0f;
        float v = ValueNoise(x / 6f, y / 5f, 0) * 0.65f + ValueNoise(x / 2.3f, y / 2.1f, 1) * 0.35f;
        float t = MathHelper.Clamp((v - 0.47f) / 0.16f, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>
    /// Büschel k (0 bis TUFTS_PER_TILE - 1) der Kachel (x, y): Fuß in Welteinheiten,
    /// Bild (Index in _tuftSprites), Maßstab, Spiegelung, Look und die Wahrscheinlichkeit,
    /// mit der es dort wächst. Alles fest aus Lage und k - sonst zappelten die Büschel.
    /// </summary>
    private (Vector2 Foot, int Sprite, float Scale, bool Flip, int Look, float Chance) TuftSpot(int x, int y, int k)
    {
        int h = unchecked(x * 73856093 ^ y * 19349663 ^ (k + 1) * 83492791) & 0x7FFFFFFF;
        float zelle = tileMap.TileSize / 4f;
        var foot = new Vector2(x * tileMap.TileSize + (k % 4) * zelle + 1 + h % 6,
                               y * tileMap.TileSize + (k / 4) * zelle + 1 + (h >> 7) % 6);
        int r = (h >> 14) % 20;
        int sprite = _tuftSprites.Length == 4
            ? (r < 9 ? 1 : r < 17 ? 0 : r < 19 ? 2 : 3)   // meist grün, selten trocken
            : (h >> 14) % _tuftSprites.Length;
        float scale = 0.9f + ((h >> 17) % 41) / 100f;
        bool flip = ((h >> 24) & 1) == 1;
        float chance = ((h >> 3) % 1000) / 1000f;
        return (foot, sprite, scale, flip, h, chance);
    }

    /// <summary>
    /// Ein Grasbüschel mit dem Fuß unten in der Mitte, im Wind gebogen (Wind.TreeSway,
    /// stärker als ein Baum) und in Streifen gezeichnet (Wind.SwayStrips). Cullt selbst.
    /// </summary>
    private void DrawTuftAt(SpriteBatch spriteBatch, Vector2 foot, Texture2D tex, float scale, bool flip, int look, float alpha)
    {
        int height = (int)(TUFT_HEIGHT * scale * cameraZoom);
        if (height < TUFT_MIN_PIXELS)
            return;
        int width = height * tex.Width / tex.Height;
        var screen = WorldToScreen(foot);
        var target = new Rectangle((int)screen.X - width / 2, (int)screen.Y - height, width, height);
        var cull = new Rectangle(target.Left - height / 4, target.Top, target.Width + height / 2, target.Height);
        if (!screenBounds.Intersects(cull))
            return;
        float sway = 3f * Wind.TreeSway(foot / tileMap.TileSize, animationTime, look);
        // Jahreszeiten (JZ7): im Herbst strohig, ab dem Blattfall dürr, unter dem Schnee weg
        var (herbst, herbstAlpha, fade, duerr, duerrAnteil) = TuftSeason(tex, look);
        alpha *= fade;
        if (alpha <= 0.004f)
            return;
        var effekt = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        int streifen = height < 20 ? 1 : 3;
        float gruen = alpha * (1f - duerrAnteil);
        if (gruen > 0.004f)
        {
            foreach (var strip in Wind.SwayStrips(target, tex.Width, tex.Height, sway, streifen))
            {
                spriteBatch.Draw(tex, strip.Position, strip.Source, Color.White * gruen, 0f, Vector2.Zero, strip.Scale, effekt, 0f);
                if (herbst != null)
                    spriteBatch.Draw(herbst, strip.Position, strip.Source, Color.White * (gruen * herbstAlpha), 0f, Vector2.Zero, strip.Scale, effekt, 0f);
            }
        }
        // das dürre Büschel im selben Rahmen und Wind
        if (duerr != null && alpha * duerrAnteil > 0.004f)
            foreach (var strip in Wind.SwayStrips(target, duerr.Width, duerr.Height, sway, streifen))
                spriteBatch.Draw(duerr, strip.Position, strip.Source, Color.White * (alpha * duerrAnteil), 0f, Vector2.Zero, strip.Scale, effekt, 0f);
    }

    /// <summary>Ein Grasbüschel k der Kachel (x, y) nach TuftSpot, in voller Deckkraft.</summary>
    private void DrawGrassTuft(SpriteBatch spriteBatch, int x, int y, int k)
    {
        var (foot, sprite, scale, flip, look, _) = TuftSpot(x, y, k);
        DrawTuftAt(spriteBatch, foot, _tuftSprites[sprite], scale, flip, look, 1f);
    }

    /// <summary>
    /// Drei Büschel um die Füße einer Figur im hohen Gras: sie steckt bis zur Hüfte
    /// darin, die Halme verdecken ihre Beine. Die Büschel gehen mit der Figur - in
    /// dichtem Gras fällt das nicht auf. alpha wächst mit der Grasöhe (TallGrassAt).
    /// </summary>
    private void DrawGrassAroundFeet(SpriteBatch spriteBatch, Vector2 feet, int seed)
    {
        if (_tuftSprites.Length == 0)
            return;
        float hoch = TallGrassAt((int)MathF.Floor(feet.X / tileMap.TileSize), (int)MathF.Floor(feet.Y / tileMap.TileSize));
        float t = MathHelper.Clamp((hoch - 0.25f) / 0.4f, 0f, 1f);
        if (t <= 0f)
            return;
        for (int i = 0; i < 3; i++)
        {
            int h = unchecked(seed * 31 + i * 7919) & 0x7FFFFFFF;
            var foot = feet + new Vector2((i - 1) * 5f, i == 1 ? 2.5f : 1.5f);
            DrawTuftAt(spriteBatch, foot, _tuftSprites[h % Math.Min(2, _tuftSprites.Length)],
                       1.05f + (h >> 8) % 20 / 100f, ((h >> 4) & 1) == 1, h, t * t * (3f - 2f * t));
        }
    }

    /// <summary>
    /// Fußpunkt des Beerenbuschs auf Kachel (x, y) in Bildschirmpunkten: im unteren
    /// Teil der Kachel, waagrecht leicht versetzt - alles fest aus dem Ortshash.
    /// </summary>
    private Vector2 BerryFoot(int x, int y)
    {
        int h = unchecked(x * 73856093 ^ y * 19349663 ^ 0x2545F491) & 0x7FFFFFFF;
        var rect = TileScreenRect(x, y);
        return new Vector2(rect.Center.X + (h % 7 - 3) * rect.Width / 32f, rect.Bottom - rect.Height * 0.2f);
    }

    /// <summary>
    /// Ein Beerenbusch als Sprite (B2): so breit wie BERRY_WIDTH der Kachel, Höhe im
    /// Seitenverhältnis, Fuß unten in der Mitte (BerryFoot). Cullt selbst.
    /// </summary>
    private void DrawBerryBush(SpriteBatch spriteBatch, int x, int y, bool hover = false)
    {
        int h = unchecked(x * 73856093 ^ y * 19349663 ^ 0x2545F491) & 0x7FFFFFFF;
        int index = (h >> 5) % _berrySprites.Length;
        var tex = _berrySprites[index];
        // Jahreszeiten (JZ7): im Winter kahl und verschneit, im Herbst rotes Laub
        var (seasonTex, auflage, auflageAlpha) = BerrySeason(index, tex, tex.Width / (tileMap.TileSize * BERRY_WIDTH));
        tex = seasonTex;
        int width = (int)(TileScreenRect(x, y).Width * BERRY_WIDTH);
        int height = width * tex.Height / tex.Width;
        var foot = BerryFoot(x, y);
        var target = new Rectangle((int)foot.X - width / 2, (int)foot.Y - height, width, height);
        if (!target.Intersects(screenBounds))
            return;
        var effekt = ((h >> 9) & 1) == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        // Schlagschatten (C7)
        DrawCastShadow(spriteBatch, tex, target, effekt, false, 0, TREE_SHADOW_DENSITY);
        spriteBatch.Draw(tex, target, null, Color.White, 0f, Vector2.Zero, effekt, 0f);
        if (auflage != null)
            spriteBatch.Draw(auflage, target, null, Color.White * auflageAlpha, 0f, Vector2.Zero, effekt, 0f);
        // C17: hover - dasselbe Bild additiv darüber (Alpha 0)
        if (hover)
            spriteBatch.Draw(tex, target, null, HoverLift, 0f, Vector2.Zero, effekt, 0f);
    }

    private void DrawTileMap(SpriteBatch spriteBatch)
    {
        // Den Boden hat DrawGround schon gezeichnet, hier kommt alles darauf.

        // Nahrungskacheln (Schafe, Beeren, Fische) und Getreidefelder als Objekte.
        // Farm-Kacheln bleiben sichtbar, auch wenn ihr Vorschot geerntet ist: sie
        // wachsen nach und werden mit zunehmendem Fortschritt heller gezeichnet.
        for (int x = 0; x < tileMap.Width; x++)
        {
            for (int y = 0; y < tileMap.Height; y++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null) continue;
                bool isFarm = tile.Farm;
                bool isFood = tile.ResourceType == Resource.Food;
                if (!isFarm && !isFood) continue;

                var rect = TileScreenRect(x, y);
                if (!rect.Intersects(screenBounds)) continue;

                // Fische schwimmen im Wasser, das der erste Durchlauf schon
                // gezeichnet hat — Gras-Grund nur unter Schaf und Beerenbusch.
                // Eine Farm hat ihren eigenen Erdfleck; darunter nur ein neutraler
                // dunkler Grund, damit die Halme absetzen.
                bool isFish = tile.Food == FoodSource.Fish;
                bool isSheep = tile.Food == FoodSource.Sheep;
                if (isFarm && _soilTex != null && _wheatTex != null)
                    continue;
                // Schafe und Rehe mit Bild stehen in der Zeilenschicht (DrawAnimal)
                if (AnimalSprites(tile.Food).Length > 0)
                    continue;
                // Ein Raubtier ohne Bild wird nicht als Beerenbusch gezeichnet (RT)
                if (tile.Food.IsPredator())
                    continue;
                // Beerenbüsche mit Bild stehen in der Tiefenschicht (DrawBerryBush)
                if (tile.Food == FoodSource.Berries && _berrySprites.Length > 0)
                    continue;
                if (isFarm)
                    spriteBatch.Draw(px, rect, new Color(70, 55, 30));
                else if (GroundShaded)
                {
                    // Der Grund kommt schon aus dem Bodenshader - ein Grasquadrat
                    // darüber stünde als Flicken in der Wiese
                }
                else if (!isFish && _grassTex != null)
                    DrawGroundImage(spriteBatch, _grassTex, x, y, rect);
                else if (!isFish && tileTex.TryGetValue(TileType.Grassland, out var grass))
                    spriteBatch.Draw(grass, rect, Color.White);

                // Fischschwärme zieht der Bodenshader unter der Wasseroberfläche
                if (isFish && GroundShaded)
                    continue;

                var objTex = isFarm ? BuildFarmTextureCached()
                           : isFish ? BuildFishTextureCached()
                           : isSheep ? BuildSheepTextureCached()
                           : BuildBerryTextureCached();

                // Wachstumsanzeige: Farm-Kachel mit Vorrat zeigt helles Weizenfeld;
                // geerntete (Vorrat 0) dunkle Erde — die Nachwachst-Zeit (100 s)
                // ist sichtbar an der Dunkelheit; ein heller werdendes Feld
                // bedeutet wachsendes Getreide.
                Color tint = Color.White;
                if (isFarm)
                {
                    bool full = tile.ResourceType == Resource.Food && tile.ResourceAmount > 0;
                    tint = full ? new Color(255, 240, 180) : new Color(80, 60, 30);
                }
                if (objTex != null)
                    spriteBatch.Draw(objTex, rect, tint);
            }
        }

        // Flache Objekte im Boden (Stein- und Goldhaufen, Fleisch erlegter
        // Tiere): sie liegen flach auf dem Boden, man läuft darüber — deshalb
        // nehmen sie nicht an der Tiefenordnung teil und verdecken nichts,
        // was hinter ihnen steht. Zeilenweise wie der Boden gezeichnet; die
        // Felder haben ihre eigene Zeile im Nahrungsdurchlauf.
        for (int y = 0; y < tileMap.Height; y++)
        {
            for (int x = 0; x < tileMap.Width; x++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null) continue;
                if (PileSprites(tile.Type).Length > 0)
                {
                    DrawPile(spriteBatch, x, y, PileSprites(tile.Type), HoverWantsTile(x, y));
                }
                else if (MeatOnGround(tile, x, y))
                {
                    // Das Fleisch liegt am Boden (DrawAnimal zeichnet es ruhig
                    // an der Stelle, Schatten inklusive)
                    DrawAnimal(spriteBatch, tile, x, y, AnimalSprites(tile.Food), HoverWantsTile(x, y));
                }
            }
        }

        // Der Auswahlrahmen liegt unter allen Bildern - vorn und an den
        // Seiten bleibt er sichtbar, das Bild überdeckt, was dahinter liegt.
        // Die Lebensbalken zeichnet DrawUnits über alle Bilder der
        // Tiefenschicht. (Bisher lagen sie hier UNTER Bäumen und Gebäuden,
        // die erst danach in DrawUnits kommen.)
        foreach (var b in tileMap.Buildings)
        {
            if (b == selectedBuilding)
                DrawBuildingSelection(spriteBatch, b);
        }
    }

    /// <summary>
    /// Bodenkachel aus einem großen kachelbaren Bodenbild (Gras, Sand, Wasser):
    /// die Kachel (x, y) zeigt ihren eigenen Ausschnitt, GROUND_TEXELS Bildpixel
    /// je Welteinheit - die KI-Bilder sind grob gepixelt, bei einem Bildpixel je
    /// Welteinheit wurden die Halme riesig. Die Bilder wiederholen sich alle acht
    /// Kacheln. Gespiegelt statt wiederholt zeigte das Gras an jeder Spiegelkante
    /// einen Streifen, wo die Halmspitzen aufeinanderstießen. drift verschiebt den
    /// Ausschnitt um so viele Bildpixel; über den Bildrand hinaus geht das nur im
    /// Bodendurchgang mit wiederholender Abtastung (DrawGround).
    /// </summary>
    private void DrawGroundImage(SpriteBatch spriteBatch, Texture2D image, int x, int y, Rectangle rect,
                                 Vector2 drift = default, float alpha = 1f)
    {
        int ts = tileMap.TileSize * GROUND_TEXELS, size = image.Width;
        var source = new Rectangle((x * ts + (int)drift.X) % size, (y * ts + (int)drift.Y) % size, ts, ts);
        spriteBatch.Draw(image, rect, source, Color.White * alpha);
    }

    /// <summary>
    /// Wasser aus dem Wasserbild in zwei Lagen, die langsam in verschiedene
    /// Richtungen treiben: die Kräusel wandern und überlagern sich wie auf einem
    /// See im Wind. Beide Lagen hängen nur an animationTime, nicht an der Kachel -
    /// über Kachelgrenzen hinweg bleibt das Bild so lückenlos.
    /// </summary>
    private void DrawWater(SpriteBatch spriteBatch, int x, int y, Rectangle rect)
    {
        int size = _waterGroundTex.Width;
        float t = animationTime;
        DrawGroundImage(spriteBatch, _waterGroundTex, x, y, rect, new Vector2(t * 6f, t * 2f));
        DrawGroundImage(spriteBatch, _waterGroundTex, x, y, rect,
                        new Vector2(size / 2 + t * 2f, size / 3 + t * 5f), 0.4f);
    }

    /// <summary>Die Haufen-Sprites für Stein- und Goldkacheln, sonst keine: je Bild seine Abbaustufen.</summary>
    private Texture2D[][] PileSprites(TileType type) => type switch
    {
        TileType.Mountain => _stoneSprites,
        TileType.GoldMine => _goldSprites,
        _ => Array.Empty<Texture2D[]>(),
    };

    /// <summary>
    /// Lädt die Haufenbilder samt ihren Abbaustufen (R2): je vollem Bild, das es gibt, ein Feld
    /// mit einem Eintrag je PileStageSuffixes. Fehlt eine Stufe, steht dort das volle Bild.
    /// </summary>
    private Texture2D[][] LoadPileSprites(string[] assets) => assets
        .Select(a => (Voll: LoadOptional(a), Asset: a))
        .Where(a => a.Voll != null)
        .Select(a => PileStageSuffixes.Select(s => s.Length == 0 ? a.Voll : LoadOptional(a.Asset + s) ?? a.Voll).ToArray())
        .ToArray();

    /// <summary>
    /// Eine Feldkachel zeigt ihren Teil des Feldbilds: Felder/weizen und
    /// Felder/acker zeigen jedes das ganze Feld samt Zaun, mit denselben Reihen -
    /// das Ackerbild ist aus dem Weizenbild ausgebessert. Zuerst der abgeerntete
    /// Acker, darüber der Weizen mit Deckkraft und Ton aus WheatLook; jede Kachel
    /// wird für sich geerntet und wächst für sich nach.
    /// </summary>
    private void DrawField(SpriteBatch spriteBatch, Data.Tile tile, Rectangle rect)
    {
        spriteBatch.Draw(_soilTex, rect, FieldPart(tile, _soilTex.Width, _soilTex.Height), Color.White);
        var (growth, tint) = WheatLook(tile);
        // Sonst zeichnet DrawWheat den Weizen im Wind.
        if (growth > 0f && _wheatEffect == null)
            spriteBatch.Draw(_wheatTex, rect, FieldPart(tile, _wheatTex.Width, _wheatTex.Height), tint * growth);
    }

    /// <summary>
    /// Zeichnet den Weizen aller Feldkacheln mit dem Effekt Effects/Weizen, Kachel für Kachel,
    /// weil PartRect und TileOrigin je Kachel gelten.
    /// </summary>
    private void DrawWheat(SpriteBatch spriteBatch)
    {
        _wheatEffect.Parameters["Time"]?.SetValue(animationTime);
        spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, _wheatEffect);
        for (int x = 0; x < tileMap.Width; x++)
        {
            for (int y = 0; y < tileMap.Height; y++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null || !tile.Farm)
                    continue;
                var rect = TileScreenRect(x, y);
                if (!rect.Intersects(screenBounds))
                    continue;
                var (growth, tint) = WheatLook(tile);
                if (growth <= 0f && FrostWither(x, y) is { } welk)
                    (growth, tint) = welk;   // JZ6: erfroren, steht noch kurz grau-braun
                if (growth <= 0f)
                    continue;
                var part = FieldPart(tile, _wheatTex.Width, _wheatTex.Height);
                _wheatEffect.Parameters["PartRect"]?.SetValue(new Vector4(part.X / (float)_wheatTex.Width, part.Y / (float)_wheatTex.Height, part.Width / (float)_wheatTex.Width, part.Height / (float)_wheatTex.Height));
                _wheatEffect.Parameters["TileOrigin"]?.SetValue(new Vector2(x, y));
                spriteBatch.Draw(_wheatTex, rect, part, tint * growth);
            }
        }
        spriteBatch.End();
    }

    // Die Feldbilder zeigen außerhalb des Holzzauns noch einen schmalen Grasrand,
    // der neben dem dunkleren Gras des Bodenshaders als heller Rahmen wirkt.
    private const float FIELD_MARGIN_NEAR = 8f / 384f;   // Grasrand links und oben, Anteil an der Bildgröße
    private const float FIELD_MARGIN_FAR = 3f / 384f;    // Grasrand rechts und unten

    /// <summary>
    /// Der Ausschnitt einer Feldkachel aus einem Bild, das das ganze Feld zeigt -
    /// ohne den Grasrand außerhalb des Zauns;
    /// Spalte FarmCol und Zeile FarmRow von FarmSize × FarmSize gleichen Teilen.
    /// </summary>
    private Rectangle FieldPart(Data.Tile tile, int imageWidth, int imageHeight)
    {
        int size = Math.Max(1, tile.FarmSize);
        int left = (int)MathF.Round(imageWidth * FIELD_MARGIN_NEAR), top = (int)MathF.Round(imageHeight * FIELD_MARGIN_NEAR);
        int right = imageWidth - (int)MathF.Round(imageWidth * FIELD_MARGIN_FAR), bottom = imageHeight - (int)MathF.Round(imageHeight * FIELD_MARGIN_FAR);
        int w = (right - left) / size, h = (bottom - top) / size;
        return new Rectangle(left + tile.FarmCol * w, top + tile.FarmRow * h, w, h);
    }

    /// <summary>
    /// Die Weizendeckkraft und der Weizenton einer Feldkachel. Das stehende
    /// Getreide folgt dem Vorrat: mit jeder geernteten Einheit wird es lichter,
    /// bleibt aber sichtbar, bis die Kachel leer ist. Nach der Ernte wächst es
    /// nach - erst dünn und grün, zuletzt dicht und im Ton des Feldbilds -,
    /// sichtbar über FarmRegrow, bis bei FARM_FOOD wieder voller Weizen steht.
    /// </summary>
    private (float Growth, Color Tint) WheatLook(Data.Tile tile)
    {
        if (tile.ResourceType == Resource.Food && tile.ResourceAmount > 0)
            // Den Weizen am Vorrat der Kachel messen (P2): mit Pferdekummet ist
            // er größer als der Standard, sonst FARM_FOOD
            return (MathHelper.Clamp(0.3f + 0.7f * tile.ResourceAmount / (tile.FarmFood > 0 ? tile.FarmFood : TileMap.FARM_FOOD), 0f, 1f), Color.White);
        float nach = 1f - MathHelper.Clamp(tile.FarmRegrow / TileMap.FARM_REGROW_SECONDS, 0f, 1f);
        if (nach <= 0f) return (0f, Color.White);
        return (nach, Color.Lerp(new Color(150, 200, 90), Color.White, nach));
    }

    /// <summary>
    /// Ein Stein- oder Goldhaufen je Kachel, anderthalb bis gut eindreiviertel
    /// Kachelbreiten groß und gegeneinander versetzt - Nachbarhaufen überlappen
    /// so zu einem Steinbruch oder einer Goldader statt in Reihen zu stehen.
    /// Bild, Größe und Versatz kommen fest aus dem Ortshash der Kachel, sonst
    /// zappelten die Haufen. Wie viel vom Haufen noch steht, zeigt die Abbaustufe
    /// der Kachel (Tile.PileStage, R2): dasselbe Bild, nur niedriger - Größe und Lage
    /// richten sich nach dem vollen Bild, so schrumpft der Haufen an seinem Platz.
    /// </summary>
    private void DrawPile(SpriteBatch spriteBatch, int x, int y, Texture2D[][] sprites, bool hover = false)
    {
        var tileRect = TileScreenRect(x, y);
        int hash = unchecked(x * 73856093 ^ y * 19349663) & 0x7FFFFFFF;
        var stages = sprites[(hash >> 16) % sprites.Length];
        var full = stages[0];
        var tex = stages[Math.Clamp(tileMap.GetTile(x, y)?.PileStage ?? 0, 0, stages.Length - 1)];
        int width = tileRect.Width * (150 + (hash >> 20) % 26) / 100;
        int height = width * full.Height / full.Width;
        int jx = ((hash >> 4) % 11 - 5) * tileRect.Width / 32;
        int jy = ((hash >> 8) % 7 - 3) * tileRect.Width / 32;
        var target = new Rectangle(tileRect.Center.X - width / 2 + jx,
                                   tileRect.Bottom - tileRect.Height / 6 - height + jy, width, height);
        if (target.Intersects(screenBounds))
        {
            // Schlagschatten (C7): von jedem Steinfuß aus
            DrawCastShadow(spriteBatch, tex, target, SpriteEffects.None, true);
            spriteBatch.Draw(tex, target, Color.White);
            // Jahreszeiten (JZ7): Schnee auf den Brocken
            if (PileSnow(tex, target) is { } schnee)
                spriteBatch.Draw(schnee, target, Color.White * _look.Snow);
            // C17: hover - derselbe Haufen additiv darüber (Alpha 0)
            if (hover)
                spriteBatch.Draw(tex, target, HoverLift);
        }
    }

    /// <summary>
    /// Die Bilder für Schafe, Rehe, Kaninchen und Wildschweine: die freigestellten Sprites aus Tiere/,
    /// für Rehe ohne Bild das gezeichnete Reh (BuildDeerTexture). Leer heißt:
    /// das Schaf zeichnet DrawTileMap wie bisher als Kachelbild.
    /// </summary>
    private Texture2D[] AnimalSprites(FoodSource food) => food switch
    {
        FoodSource.Sheep => _sheepSprites,
        FoodSource.Deer => _deerSprites.Length > 0 ? _deerSprites
                         : _deerFallback ??= new[] { BuildDeerTextureCached() },
        FoodSource.Rabbit => _rabbitSprites,
        FoodSource.Boar => _boarSprites,
        FoodSource.Bear => _bearSprites,
        FoodSource.Wolf => _wolfSprites,
        _ => Array.Empty<Texture2D>(),
    };

    /// <summary>
    /// Liegt auf der Kachel ein erlegtes Tier? Dann liegt nur noch sein
    /// Fleisch flach am Boden (DrawAnimal zeichnet es ruhig an der Stelle,
    /// mit Körper-Fallback, falls kein Fleischbild da ist) und gehört in den
    /// Bodendurchlauf (DrawTileMap), nicht in die Tiefenschicht — wie ein
    /// Haufen verdeckt es nichts, was hinter ihm steht. Sichtbar wie im
    /// Nebel: im Dunst, wenn die Kachel bekannt ist (so wie Beerenbüsche).
    /// </summary>
    private bool MeatOnGround(Data.Tile tile, int x, int y)
    {
        if (AnimalSprites(tile.Food).Length <= 0) return false;
        if (!(tile.Animal is { Slaughtered: true })) return false;
        return tileMap.IsTileVisible(x, y, 0)
               || tileMap.IsTileExplored(x, y, 0);
    }

    /// <summary>
    /// Wo die Hufe des Tiers auf Kachel (x, y) stehen, in Bildschirmpunkten: im unteren Teil
    /// der Kachel, versetzt nach WildAnimal.Look, dazu der Teil des Schritts von der alten
    /// Kachel her, der noch fehlt - weich angefahren und abgebremst (Gait.Ease). DrawAnimal
    /// zeichnet dort, die Tiefenschicht (DrawUnits) sortiert danach.
    /// </summary>
    private Vector2 AnimalFoot(Data.Tile tile, int x, int y)
    {
        var tier = tile.Animal ?? new Data.WildAnimal();
        var tileRect = TileScreenRect(x, y);
        int jx = ((tier.Look >> 8) % 9 - 4) * tileRect.Width / 32;
        int jy = ((tier.Look >> 12) % 7 - 3) * tileRect.Width / 32;
        float rest = MathHelper.Clamp(tier.Glide / TileMap.WILD_STEP_SECONDS, 0f, 1f);
        float left = 1f - Gait.Ease(1f - rest);
        return new Vector2(tileRect.Center.X + jx + tier.FromX * left * tileRect.Width,
                           tileRect.Bottom - tileRect.Height / 4 + jy + tier.FromY * left * tileRect.Height);
    }

    /// <summary>
    /// Ein Schaf oder Reh als Sprite in der Zeilenschicht, wie Bäume und Haufen:
    /// es steht mit den Hufen im unteren Teil seiner Kachel, Bild und Versatz
    /// kommen aus WildAnimal.Look und bleiben beim Wandern gleich. Es blickt in
    /// Laufrichtung (die Bilder sind nach rechts gemalt und werden gespiegelt)
    /// und läuft jeden Schritt sichtbar von der alten zur neuen Kachel, weich
    /// angefahren und abgebremst (Gait.Ease): es
    /// setzt dabei die Beine (Laufbilder im Wechsel, WalkPhase) und wippt
    /// leicht. Ein weicher Schatten verankert es auf dem Gras. Ein
    /// geschlachtetes Tier (WildAnimal.Slaughtered) zeigt nur noch sein Fleisch.
    /// Bären und Wölfe (RT) gehen in acht Phasen (PredatorWalkFrame, das Wippen steckt
    /// schon in den Bildern) und greifen in acht an (PredatorAttackFrame) - deren Bilder
    /// sind größer als das Standbild, im selben Maßstab, die Pfoten an derselben Stelle.
    /// </summary>
    private void DrawAnimal(SpriteBatch spriteBatch, Data.Tile tile, int x, int y, Texture2D[] sprites, bool hover = false)
    {
        var tier = tile.Animal ?? new Data.WildAnimal();
        var tileRect = TileScreenRect(x, y);
        // Geschlachtet: nur noch das Fleisch, ruhig an seiner Stelle
        var meat = tile.Food switch
        {
            FoodSource.Deer => _deerMeat,
            FoodSource.Rabbit => _rabbitMeat,
            FoodSource.Boar => _boarMeat,
            FoodSource.Bear => _bearMeat,
            _ => _sheepMeat,
        };
        bool butchered = tier.Slaughtered && meat != null;
        // F11: Das Aas schrumpft mit dem Verderb in Stufen (drei Viertel, Hälfte, Viertel)
        if (butchered && tileMap.MeatStage(x, y) is > 0 and var stage
            && _meatStages.TryGetValue(tile.Food, out var stageTex) && stageTex[stage - 1] is { } shrunk)
            meat = shrunk;
        var stand = butchered ? meat : sprites[tier.Look % sprites.Length];
        var tex = stand;
        // Bär und Wolf (RT): acht Angriffsphasen beim Ausholen und Zuschlagen, sonst acht Laufphasen
        bool predatorGait = !butchered && _animalWalk.TryGetValue(stand, out var gait) && gait.Length == Gait.WALK_FRAMES;
        int attack = butchered ? -1 : PredatorAttackFrame(tier);
        int phase = butchered ? -1 : predatorGait ? PredatorWalkFrame(tile) : WalkPhase(tier.Glide);
        if (attack >= 0 && _animalAttack.TryGetValue(stand, out var attackFrames))
            tex = attackFrames[attack];
        else if (phase >= 0 && _animalWalk.TryGetValue(stand, out var walk))
            tex = walk[phase];
        // F11: Ein fliehendes Reh zeigt den Sprung (reh_flucht1/2) statt der Laufbilder -
        // die Leinwand sitzt im Maßstab des Standbilds, die Hufhöhe stimmt also weiterhin
        if (attack < 0 && !butchered && !predatorGait && tier.Fleeing && tier.Glide > 0f
            && tile.Food == FoodSource.Deer && _deerFlee1 is { } fl1 && _deerFlee2 is { } fl2)
            tex = Gait.Ease(1f - MathHelper.Clamp(tier.Glide / TileMap.WILD_STEP_SECONDS, 0f, 1f)) < 0.5f ? fl1 : fl2;
        int standWidth = (int)(tileRect.Width * tile.Food switch
        {
            FoodSource.Deer => DEER_WIDTH,
            FoodSource.Rabbit => RABBIT_WIDTH,
            FoodSource.Boar => BOAR_WIDTH,
            FoodSource.Bear => BEAR_WIDTH,
            FoodSource.Wolf => WOLF_WIDTH,
            _ => SHEEP_WIDTH,
        });
        // Ein Angriffsbild liegt auf einer größeren Leinwand im Maßstab des Standbilds
        int width = standWidth * tex.Width / stand.Width;
        int height = width * tex.Height / tex.Width;

        float rest = MathHelper.Clamp(tier.Glide / TileMap.WILD_STEP_SECONDS, 0f, 1f);
        float progress = 1f - rest;
        // Die Hufe aus AnimalFoot, rest ist der Teil des Schritts, der noch fehlt.
        var foot = AnimalFoot(tile, x, y);
        // Es wippt im Takt der Beine und nur, solange es Fahrt hat (Bär und Wolf schon im
        // Bild; das fliehende Reh trägt den Sprung im Bild - ein Wippen wäre Doppelarbeit).
        float bob = rest > 0f && !predatorGait && !(tier.Fleeing && tile.Food == FoodSource.Deer)
            ? MathF.Abs(MathF.Sin(Gait.Ease(progress) * MathF.PI * 2f * WALK_CYCLES_PER_STEP)) * 1.5f * cameraZoom * Gait.EaseSpeed(progress) : 0f;

        var target = new Rectangle((int)(foot.X - width / 2f), (int)(foot.Y - height - bob), width, height);
        if (!target.Intersects(screenBounds))
            return;
        // Schlagschatten (C7): am Boden unter den Hufen, er wippt nicht mit
        DrawCastShadow(spriteBatch, tex, new Rectangle(target.X, (int)(foot.Y - height), width, height),
                       tier.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, false);
        spriteBatch.Draw(tex, target, null, Color.White, 0f, Vector2.Zero,
                         tier.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        // C17: hover - dasselbe Bild additiv darüber (Alpha 0)
        if (hover)
            spriteBatch.Draw(tex, target, null, HoverLift, 0f, Vector2.Zero,
                             tier.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        // Lebensbalken eines verwundeten Raubtiers (RT) - über dem Standbild, er springt beim Angriff nicht mit
        int standHeight = standWidth * stand.Height / stand.Width;
        DrawPredatorHealth(spriteBatch, tile, new Rectangle((int)(foot.X - standWidth / 2f), (int)(foot.Y - standHeight - bob), standWidth, standHeight));
    }

    /// <summary>
    /// Ein Gebäudebild mit wehender Fahne: alles außer dem Fahnentuch wird wie
    /// gemalt gezeichnet (vier Teile rund um das Tuch), das Tuch in senkrechten
    /// Streifen, die eine Welle hebt und senkt - am Mast fest, zum freien Ende
    /// hin stärker (FlagWave). Alle Teile runden ihre Bildkoordinaten gleich, damit
    /// keine Fugen entstehen; jeder Streifen ist mindestens einen Bildschirmpixel breit.
    /// </summary>
    private void DrawWavingFlag(SpriteBatch spriteBatch, Texture2D sprite, Rectangle area, Rectangle cloth, float phase)
    {
        float scale = area.Width / (float)sprite.Width;
        int X(int sx) => area.X + (int)MathF.Round(sx * scale);
        int Y(int sy) => area.Y + (int)MathF.Round(sy * scale);
        void Part(Rectangle src, int dy)
        {
            if (src.Width <= 0 || src.Height <= 0) return;
            var dest = new Rectangle(X(src.Left), Y(src.Top) + dy, X(src.Right) - X(src.Left), Y(src.Bottom) - Y(src.Top));
            if (dest.Width > 0 && dest.Height > 0)
                spriteBatch.Draw(sprite, dest, src, Color.White);
        }

        Part(new Rectangle(0, 0, sprite.Width, cloth.Top), 0);
        Part(new Rectangle(0, cloth.Bottom, sprite.Width, sprite.Height - cloth.Bottom), 0);
        Part(new Rectangle(0, cloth.Top, cloth.Left, cloth.Height), 0);
        Part(new Rectangle(cloth.Right, cloth.Top, sprite.Width - cloth.Right, cloth.Height), 0);

        int strip = Math.Max(1, (int)MathF.Ceiling(1f / scale));
        float amplitude = cloth.Height * FLAG_WAVE * scale;
        for (int sx = 0; sx < cloth.Width; sx += strip)
        {
            float frei = (sx + strip / 2f) / cloth.Width;
            int dy = (int)MathF.Round(FlagWave(frei, animationTime + phase) * amplitude);
            Part(new Rectangle(cloth.Left + sx, cloth.Top, Math.Min(strip, cloth.Width - sx), cloth.Height), dy);
        }
    }

    /// <summary>
    /// Wie weit das Fahnentuch an der Stelle frei (0 am Mast, 1 am freien Ende) zur
    /// Zeit time ausschlägt, als Anteil an FLAG_WAVE Tuchhöhen: eine Welle läuft vom
    /// Mast zum Ende, am Mast steht das Tuch fest, am Ende schlägt es am weitesten aus.
    /// </summary>
    private float FlagWave(float frei, float time)
        => MathF.Sin(time * FLAG_SPEED - frei * MathF.PI * 2f) * frei;

    /// <summary>
    /// Das Flügelkreuz der Mühle dreht sich vor dem Mühlenbild um die Nabe
    /// (mill.Hub, am Bild gemessen), mill.Size Mühlenbreiten groß.
    /// </summary>
    private void DrawMillSails(SpriteBatch spriteBatch, Rectangle area, float phase, (Vector2 Hub, float Size) mill)
    {
        var hub = new Vector2(area.X + area.Width * mill.Hub.X, area.Y + area.Height * mill.Hub.Y);
        float scale = area.Width * mill.Size / _millSails.Width;
        var origin = new Vector2(_millSails.Width / 2f, _millSails.Height / 2f);
        spriteBatch.Draw(_millSails, hub, null, Color.White, MillSailAngle(animationTime + phase), origin, scale,
                         SpriteEffects.None, 0f);
    }

    /// <summary>Drehwinkel des Windrads zur Zeit time: MILL_SAIL_SPEED Bogenmaß je Sekunde, 0 bis 2π.</summary>
    private float MillSailAngle(float time) => (time * MILL_SAIL_SPEED) % MathHelper.TwoPi;

    /// <summary>
    /// Welches Laufbild ein Tier zeigt, das noch glide Sekunden unterwegs ist:
    /// 0 bis 3 für Schritt, Stand, Gegenschritt, Stand, WALK_CYCLES_PER_STEP
    /// Durchgänge je Kachelschritt; -1, solange es steht.
    /// </summary>
    private int WalkPhase(float glide)
    {
        if (glide <= 0f) return -1;
        // Die Beine folgen der weich gegangenen Strecke, sonst rutschten sie beim Anfahren und Abbremsen.
        float gelaufen = Gait.Ease(1f - MathHelper.Clamp(glide / TileMap.WILD_STEP_SECONDS, 0f, 1f));
        return Math.Min((int)(gelaufen * WALK_CYCLES_PER_STEP * 4), WALK_CYCLES_PER_STEP * 4 - 1) % 4;
    }

    /// <summary>
    /// Drei Bäume je Waldkachel - als Sprite mit Stamm, wenn geladen, sonst als
    /// gezeichnete Krone. Lage und Variante kommen fest aus dem Ortshash der
    /// Kachel – sonst zappelten die Bäume von Frame zu Frame.
    /// </summary>
    private void DrawCrowns(SpriteBatch spriteBatch, int x, int y)
    {
        int crownSize = (int)(CROWN_SIZE * cameraZoom);
        var tileRect = TileScreenRect(x, y);
        // Kronen ragen bis zu einer halben Krone über die Kachel hinaus, Bäume
        // mit Stamm bis zu drei Kronen nach oben
        var reach = new Rectangle(tileRect.X - crownSize, tileRect.Y - 3 * crownSize,
                                  tileRect.Width + 2 * crownSize, tileRect.Height + 4 * crownSize);
        if (!reach.Intersects(screenBounds))
            return;



        int hash = unchecked(x * 73856093 ^ y * 19349663) & 0x7FFFFFFF;
        for (int k = 0; k < CrownSpots.Length; k++)
        {
            int jx = (hash >> (k * 4)) % 7 - 3;
            int jy = (hash >> (k * 4 + 2)) % 7 - 3;
            var tex = crownTex[(hash >> k) % crownTex.Length];
            var center = WorldToScreen(new Vector2(x * tileMap.TileSize + CrownSpots[k].X + jx,
                                                   y * tileMap.TileSize + CrownSpots[k].Y + jy));
            spriteBatch.Draw(tex, new Rectangle((int)center.X - crownSize / 2, (int)center.Y - crownSize / 2,
                                                crownSize, crownSize), Color.White);
        }
    }

    /// <summary>
    /// Baum k (Index in TreeSpots) der Waldkachel (x, y): Stammfuß in Welteinheiten,
    /// Baumart (Index in _treeSprites) und Look. Alles fest aus Lage und k - sonst
    /// zappelten die Bäume von Bild zu Bild. Die Sorte folgt den Hainen: zwei von
    /// fünf Hainen sind Nadelhaine, jeder sechste Baum ist von der anderen Sorte.
    /// </summary>
    private (Vector2 Foot, int Sprite, int Look) TreeSpot(int x, int y, int k)
    {
        int hash = unchecked(x * 73856093 ^ y * 19349663) & 0x7FFFFFFF;
        int look = unchecked(hash ^ (k + 1) * 7919 * 31337) & 0x7FFFFFFF;
        var foot = new Vector2(x * tileMap.TileSize + TreeSpots[k].X + look % 11 - 5,
                               y * tileMap.TileSize + TreeSpots[k].Y + (look >> 4) % 9 - 4);
        // Haine von etwa 6 x 5 Kacheln, je Band von 5 Zeilen um 3 Kacheln versetzt.
        int grove = unchecked((x + y / 5 * 3) / 6 * 83492791 ^ y / 5 * 19349663) & 0x7FFFFFFF;
        bool conifer = grove % 5 < 2;
        if ((look >> 8) % 6 == 0) conifer = !conifer;
        // Unter den Baumarten der Sorte der ((look >> 12) % Anzahl)-te; fehlt die Sorte,
        // einfach der ((look >> 12) % Gesamtnummer)-te.
        int count = 0;
        for (int i = 0; i < _treeSprites.Length; i++)
            if (_treeSprites[i].Conifer == conifer) count++;
        int sprite;
        if (count > 0)
        {
            int pick = (look >> 12) % count;
            sprite = 0;
            for (int i = 0; i < _treeSprites.Length; i++)
            {
                if (_treeSprites[i].Conifer == conifer)
                {
                    if (pick == 0) { sprite = i; break; }
                    pick--;
                }
            }
        }
        else
        {
            sprite = (look >> 12) % _treeSprites.Length;
        }
        return (foot, sprite, look);
    }

    /// <summary>
    /// Ein Baum als Sprite: so hoch, wie seine Art in TreeAssets sagt, mit dem
    /// Stammfuß unten in der Mitte. Cullt selbst (die Krone schwingt bis zu 5 %
    /// der Höhe zur Seite). Wiegt sich im Wind, in Streifen gezeichnet
    /// (Wind.TreeSway, Wind.SwayStrips).
    /// </summary>
    private void DrawTree(SpriteBatch spriteBatch, int x, int y, int k, bool hover = false)
    {
        var (foot, sprite, look) = TreeSpot(x, y, k);
        var (tex, height, _) = _treeSprites[sprite];
        // Wird an der Kachel Holz geschlagen, fällt ein Baum nach dem anderen (Tile.TreeStage)
        int stage = tileMap.GetTile(x, y)?.TreeStage(FellOrder(x, y, k), TreeSpots.Length) ?? Data.Tile.TREE_STANDING;
        if (stage != Data.Tile.TREE_STANDING && sprite < _treeFellSprites.Length
            && _treeFellSprites[sprite][stage - 1] is { } fell)
        {
            DrawFelledTree(spriteBatch, SeasonFelled(sprite, stage, fell), tex, height, foot, FellsLeft(look), hover);
            return;
        }
        var screen = WorldToScreen(foot);
        int treeHeight = (int)(height * cameraZoom);
        int treeWidth = treeHeight * tex.Width / tex.Height;
        var target = new Rectangle((int)screen.X - treeWidth / 2, (int)screen.Y - treeHeight,
                                   treeWidth, treeHeight);
        // Cullen: die Krone schwingt bis zu 5 % der Höhe zur Seite.
        var cull = new Rectangle(target.Left - treeHeight / 16, target.Top,
                                 target.Width + treeHeight / 8, target.Height);
        if (!screenBounds.Intersects(cull)) return;
        float sway = Wind.TreeSway(foot / tileMap.TileSize, animationTime, look);
        // Schlagschatten (C7, Wind): der Schatten wiegt sich mit dem Baum - jedes Band
        // rückt genau so, wie der Baumstreifen auf seiner Höhe; im Winter wirft der kahle Baum ihn
        DrawSwayCastShadow(spriteBatch, TreeShadowTex(sprite), target, SpriteEffects.None, 0, TREE_SHADOW_DENSITY, sway);
        // Jahreszeiten (JZ7): kahl, Herbstlaub und Schnee als gleich große Schichten übereinander
        var layers = TreeLayers(sprite);
        var shown = TreeShadowTex(sprite);
        foreach (var strip in Wind.SwayStrips(target, tex.Width, tex.Height, sway))
        {
            foreach (var (layer, alpha) in layers)
                spriteBatch.Draw(layer, strip.Position, strip.Source, Color.White * alpha, 0f, Vector2.Zero, strip.Scale, SpriteEffects.None, 0f);
            // C17: hover - derselbe Streifen noch einmal additiv (Alpha 0) dar
            if (hover)
                spriteBatch.Draw(shown, strip.Position, strip.Source, HoverLift, 0f, Vector2.Zero, strip.Scale, SpriteEffects.None, 0f);
        }
    }

    /// <summary>
    /// In welcher Reihenfolge die Bäume der Waldkachel (x, y) fallen: 0 zuerst. Fest aus der
    /// Lage, damit derselbe Baum fällt, so oft das Bild auch gezeichnet wird.
    /// VERTRAG: first = ((x * 73856093 ^ y * 19349663) &amp; 0x7FFFFFFF) &gt;&gt; 7 mod TreeSpots.Length
    /// (unchecked); Ergebnis (k - first + TreeSpots.Length) mod TreeSpots.Length.
    /// </summary>
    internal static int FellOrder(int x, int y, int k)
    {
        int hash = unchecked(x * 73856093 ^ y * 19349663) & 0x7FFFFFFF;
        int first = (hash >> 7) % TreeSpots.Length;
        return (k - first + TreeSpots.Length) % TreeSpots.Length;
    }

    /// <summary>Fällt der Baum mit diesem Look nach links (sonst nach rechts)? Fest aus dem
    /// Look, damit ein liegender Baum nie die Seite wechselt.</summary>
    internal static bool FellsLeft(int look) => ((look >> 17) & 1) == 1;

    /// <summary>
    /// Wo ein Bild einer Fällstufe liegt: der Stammfuß (FELL_ANCHOR im Bild) auf
    /// <paramref name="footScreen"/>, ein Bildpunkt = height / standingHeight / FELL_TEX_SCALE
    /// Welteinheiten. Fällt der Baum nach links, wird gespiegelt gezeichnet - der Anker wandert
    /// auf texWidth - FELL_ANCHOR.X.
    /// VERTRAG: px = height / standingHeight / FELL_TEX_SCALE * zoom; ax = (left ? texWidth -
    /// FELL_ANCHOR.X : FELL_ANCHOR.X) * px; Ergebnis new Rectangle((int)MathF.Round(footScreen.X -
    /// ax), (int)MathF.Round(footScreen.Y - FELL_ANCHOR.Y * px), (int)MathF.Round(texWidth * px),
    /// (int)MathF.Round(texHeight * px)). Reine Rechnung ohne Grafik.
    /// </summary>
    internal static Rectangle FelledTreeRect(Vector2 footScreen, int texWidth, int texHeight, float height,
                                             int standingHeight, float zoom, bool left)
    {
        float px = height / standingHeight / FELL_TEX_SCALE * zoom;
        float ax = (left ? texWidth - FELL_ANCHOR.X : FELL_ANCHOR.X) * px;
        return new Rectangle((int)MathF.Round(footScreen.X - ax), (int)MathF.Round(footScreen.Y - FELL_ANCHOR.Y * px),
                             (int)MathF.Round(texWidth * px), (int)MathF.Round(texHeight * px));
    }

    /// <summary>
    /// Ein gefällter Baum in einer Stufe (Bild <paramref name="tex"/>): Stumpf am Stammfuß,
    /// daneben der liegende Baum oder die Stammstücke - im Maßstab des stehenden Baums
    /// <paramref name="standing"/>, ohne Wind, mit dünnem Konturschatten.
    /// </summary>
    private void DrawFelledTree(SpriteBatch spriteBatch, Texture2D tex, Texture2D standing, float height,
                                Vector2 foot, bool left, bool hover)
    {
        var target = FelledTreeRect(WorldToScreen(foot), tex.Width, tex.Height, height, standing.Height, cameraZoom, left);
        if (!screenBounds.Intersects(target)) return;
        var effects = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        DrawCastShadow(spriteBatch, tex, target, effects, contour: true, density: FELL_SHADOW_DENSITY);
        spriteBatch.Draw(tex, target, null, Color.White, 0f, Vector2.Zero, effects, 0f);
        if (hover)
            spriteBatch.Draw(tex, target, null, HoverLift, 0f, Vector2.Zero, effects, 0f);
    }

    // Gedächtnis-Texturen für wiederkehrende Nahrungsobjekte
    private Texture2D _sheepTex;
    private Texture2D _berryTex;
    private Texture2D _fishTex;
    private Texture2D _farmTex;
    private Texture2D _deerTex;

    private Texture2D BuildDeerTextureCached()
    {
        if (_deerTex == null) _deerTex = BuildDeerTexture(graphicsDevice);
        return _deerTex;
    }
    private Texture2D BuildSheepTextureCached()
    {
        if (_sheepTex == null) _sheepTex = BuildSheepTexture(graphicsDevice);
        return _sheepTex;
    }
    private Texture2D BuildBerryTextureCached()
    {
        if (_berryTex == null) _berryTex = BuildBerryTexture(graphicsDevice);
        return _berryTex;
    }
    private Texture2D BuildFishTextureCached()
    {
        if (_fishTex == null) _fishTex = BuildFishTexture(graphicsDevice);
        return _fishTex;
    }

    private Texture2D BuildFarmTextureCached()
    {
        if (_farmTex == null) _farmTex = BuildFarmTexture(graphicsDevice);
        return _farmTex;
    }

    private Texture2D GetTileTexture(Data.Tile tile)
    {
        // Wasser nutzt den animierten Frame
        if (tile.Type == TileType.Water && waterTex.Length > 0)
        {
            // Variante fest nach Lage, damit sich die Glanzlichter nicht Kachel
            // für Kachel an derselben Stelle wiederholen
            int variant = (unchecked(tile.X * 73856093 ^ tile.Y * 19349663) & 0x7FFFFFFF) % WATER_VARIANTS;
            return waterTex[variant, waterAnimationFrameCounter];
        }

        if (tileTex.TryGetValue(tile.Type, out var tex))
            return tex;

        return tileTex.Values.FirstOrDefault();
    }

    /// <summary>
    /// Ufer: an jeder Kante, hinter der Land liegt, eine hellere
    /// Flachwasserkante mit Schaumlinie. So sieht man, wo das Wasser aufhört,
    /// ohne eigene Uferkacheln.
    /// </summary>
    private void DrawShore(SpriteBatch spriteBatch, int x, int y, Rectangle rect)
    {
        int shallow = Math.Max(2, rect.Width / 6);
        int foam = Math.Max(1, rect.Width / 32);
        // Halbdurchsichtig, damit die Wellen des Wasserbilds durchscheinen - deckend
        // war die Kante neben ihnen ein flaches hellblaues Band
        var shallowColor = new Color(80, 145, 200) * 0.55f;
        var foamColor = new Color(205, 228, 240) * 0.8f;

        if (IsLand(x, y - 1))   // oben
        {
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Y, rect.Width, shallow), shallowColor);
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Y, rect.Width, foam), foamColor);
        }
        if (IsLand(x, y + 1))   // unten
        {
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Bottom - shallow, rect.Width, shallow), shallowColor);
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Bottom - foam, rect.Width, foam), foamColor);
        }
        if (IsLand(x - 1, y))   // links
        {
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Y, shallow, rect.Height), shallowColor);
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Y, foam, rect.Height), foamColor);
        }
        if (IsLand(x + 1, y))   // rechts
        {
            spriteBatch.Draw(px, new Rectangle(rect.Right - shallow, rect.Y, shallow, rect.Height), shallowColor);
            spriteBatch.Draw(px, new Rectangle(rect.Right - foam, rect.Y, foam, rect.Height), foamColor);
        }
    }

    private bool IsLand(int x, int y)
    {
        var tile = tileMap.GetTile(x, y);
        return tile != null && tile.Type != TileType.Water;
    }

    private void DrawBuilding(SpriteBatch spriteBatch, Data.Building b, bool hover = false)
    {
        // Nur Gebäude mit bekanntem Typ zeichnen (erstmal: Stadtzentrum)
        Rectangle rect = TileScreenRect(b.X, b.Y, b.Width, b.Height);

        // Sprites ragen nach oben über die Grundfläche hinaus (der Wachturm um
        // fast eine weitere Grundfläche) - der Sichtbereich prüft das mit
        if (rect.Intersects(screenBounds) == false &&
            new Rectangle(rect.X - 32, rect.Y - rect.Height - 32, rect.Width + 64, rect.Height * 2 + 64).Intersects(screenBounds) == false)
            return;

        bool isPlayer1 = b.OwnerId == 0;

        // Baustellen zeigen den Fortschritt, fertige Gebäude ihre eigene Grafik;
        // was hier fehlt, sieht aus wie das Stadtzentrum
        if (!b.IsComplete)
        {
            // Bauphasen mit dem Bild des fertigen Gebäudes (A1)
            DrawConstructionStages(spriteBatch, b, rect, b.Construction.Progress);
            return;
        }

        // Sprite so breit wie die Grundfläche und unten bündig mit ihr - hohe
        // Gebäude wie Turm und Mühle ragen über die Kacheln dahinter hinaus
        // Jedes Zeitalter hat eigene Bilder: gezeichnet wird das des Besitzers
        var age = AgeOf(b.OwnerId);
        if (_buildingSprites.TryGetValue((b.Type, age, b.OwnerId), out var sprite))
        {
            // Die Mühle ohne gemalte Flügel, wenn das Flügelkreuz da ist und ihre
            // Nabe gemessen - es dreht sich davor
            Texture2D bare = null;
            bool windmill = b.Type == "Mühle" && _millSails != null
                            && _millBare.TryGetValue((age, b.OwnerId), out bare) && _millHubs.ContainsKey(bare);
            if (windmill)
                sprite = bare;
            int spriteHeight = rect.Width * sprite.Height / sprite.Width;
            var area = new Rectangle(rect.X, rect.Bottom - spriteHeight, rect.Width, spriteHeight);
            float phase = (b.X * 7 + b.Y * 13) * 0.37f;   // jedes Gebäude im eigenen Takt
            // Schlagschatten (C7): das Gebäude ohne Flügelkreuz und Rauch
            DrawCastShadow(spriteBatch, sprite, area, SpriteEffects.None, true);
            if (_flagCloths.TryGetValue(sprite, out var cloth))
                DrawWavingFlag(spriteBatch, sprite, area, cloth, phase);
            else
                spriteBatch.Draw(sprite, area, Color.White);
            // Jahreszeiten (JZ7): Schnee auf Dächern und Simsen
            if (BuildingSnow(sprite, area) is { } schnee)
                spriteBatch.Draw(schnee, area, Color.White * _look.Snow);
            // C17: hover - das Gebäudebild additiv darüber (Alpha 0); die wehende
            // Fahne steht dabei still, bei 40/255 Aufhellung unsichtbar anders
            if (hover)
                spriteBatch.Draw(sprite, area, HoverLift);
            if (windmill)
                DrawMillSails(spriteBatch, area, phase, _millHubs[bare]);
            // Feuer der Schmiede und Rauch aus den Kaminen (A5)
            DrawForgeFire(spriteBatch, sprite, area, phase);
            DrawChimneySmoke(spriteBatch, sprite, area, new Vector2(b.X, b.Y), phase);
            return;
        }
        switch (b.Core.BuildingType)
        {
            case BuildingType.House:
                DrawHouse(spriteBatch, rect, isPlayer1);
                return;
            case BuildingType.Mill:
                DrawMill(spriteBatch, rect, isPlayer1);
                return;
            case BuildingType.LumberCamp:
                DrawLumberCamp(spriteBatch, rect, isPlayer1);
                return;
            case BuildingType.MiningCamp:
                DrawMiningCamp(spriteBatch, rect, isPlayer1);
                return;
            case BuildingType.Tower:
                DrawTower(spriteBatch, rect, isPlayer1);
                return;
        }

        // Fundament (grün/braun)
        Color foundation = isPlayer1 ? new Color(120, 100, 70) : new Color(140, 90, 70);
        Color roof = isPlayer1 ? new Color(170, 160, 140) : new Color(180, 140, 120);
        Color wood = isPlayer1 ? new Color(100, 80, 55) : new Color(110, 75, 55);

        // Entworfen für 4 × 4 Kacheln = 128 × 128 Pixel bei Zoom 1. BuildingPart
        // rechnet jede Entwurfsangabe auf die tatsächliche Größe um – vorher
        // wuchs nur die Grundplatte mit, und bei Zoom 2 blieb das Haus ein
        // kleiner Fleck im großen Erdplatz.

        // Grundplatte
        spriteDraw(spriteBatch, px, rect, foundation);
        // Innenfläche (hellere Erde)
        spriteDraw(spriteBatch, px, BuildingPart(rect, 6, 6, 116, 116), new Color(140, 125, 90));

        // Hauptgebäude (Mittelslot): 80×80
        spriteDraw(spriteBatch, px, BuildingPart(rect, 24, 24, 80, 80), wood);
        // Dach (heller, nach oben schmaler)
        spriteDraw(spriteBatch, px, BuildingPart(rect, 30, 30, 68, 40), roof);
        // Dachschrägen
        for (int i = 0; i < 40; i++)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 30 + i / 2, 70 + i, 68 - i, 2),
                       i % 8 < 4 ? new Color(190, 180, 150) : new Color(160, 150, 130));
        // Tür
        spriteDraw(spriteBatch, px, BuildingPart(rect, 58, 80, 12, 24), new Color(60, 45, 30));
        // Fenster
        spriteDraw(spriteBatch, px, BuildingPart(rect, 38, 82, 10, 10), new Color(200, 200, 220));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 80, 82, 10, 10), new Color(200, 200, 220));

        // Ecktürme (kleine Türme in den 4 Ecken), 20 × 20 im Entwurf
        foreach (var (cx, cy) in new[] { (0, 0), (108, 0), (0, 108), (108, 108) })
        {
            spriteDraw(spriteBatch, px, BuildingPart(rect, cx, cy, 20, 20), wood);
            // Kuppel (halbrund, durch Stapeln)
            for (int i = 0; i < 8; i++)
                spriteDraw(spriteBatch, px, BuildingPart(rect, cx + i, cy - i, 20 - i * 2, 2), roof);
        }

        // Pfad von der Tür nach unten. Die frühere Fassung rechnete hier eine
        // negative Höhe aus und zeichnete ihn nie.
        spriteDraw(spriteBatch, px, BuildingPart(rect, 56, 104, 16, 12), new Color(160, 145, 100));
    }

    /// <summary>
    /// Haus, 2 × 2 Kacheln: Fachwerk unter einem Satteldach, am First ein
    /// Wimpel in Spielerfarbe. Entworfen im selben 128er-Raster wie das
    /// Stadtzentrum, BuildingPart rechnet es auf die Größe um.
    /// </summary>
    private void DrawHouse(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1)
    {
        Color wood = isPlayer1 ? new Color(100, 80, 55) : new Color(110, 75, 55);
        Color plaster = new Color(200, 185, 150);
        Color flag = isPlayer1 ? new Color(70, 110, 210) : new Color(200, 60, 50);

        // Grund
        spriteDraw(spriteBatch, px, BuildingPart(rect, 10, 100, 108, 20), new Color(140, 125, 90));
        // Wände mit Fachwerk
        spriteDraw(spriteBatch, px, BuildingPart(rect, 18, 58, 92, 56), plaster);
        foreach (int bx in new[] { 18, 62, 106 })
            spriteDraw(spriteBatch, px, BuildingPart(rect, bx, 58, 4, 56), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 18, 84, 92, 3), wood);
        // Satteldach in Streifen, nach unten breiter
        for (int i = 0; i < 48; i += 2)
        {
            int half = 6 + (int)(i * 1.2f);
            spriteDraw(spriteBatch, px, BuildingPart(rect, 64 - half, 14 + i, 2 * half, 2),
                       i % 16 < 8 ? new Color(150, 70, 50) : new Color(130, 60, 45));
        }
        // Tür und Fenster
        spriteDraw(spriteBatch, px, BuildingPart(rect, 56, 86, 16, 28), new Color(60, 45, 30));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 28, 72, 14, 12), new Color(200, 200, 220));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 86, 72, 14, 12), new Color(200, 200, 220));
        // Wimpel in Spielerfarbe am First
        spriteDraw(spriteBatch, px, BuildingPart(rect, 63, 2, 3, 14), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 66, 2, 12, 7), flag);
    }

    /// <summary>
    /// Baustelle: ein abgesteckter Bauplatz, auf dem die Mauern mit dem
    /// Fortschritt wachsen, davor ein Gerüst, darüber ein Fortschrittsbalken.
    /// Gilt für jede Größe, BuildingPart rechnet um.
    /// </summary>
    private void DrawConstructionSite(SpriteBatch spriteBatch, Rectangle rect, float progress)
    {
        // Bauplatz mit Rand
        var plot = new Color(165, 145, 105);
        var edge = new Color(135, 115, 80);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 4, 36, 120, 88), plot);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 4, 36, 120, 3), edge);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 4, 121, 120, 3), edge);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 4, 36, 3, 88), edge);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 121, 36, 3, 88), edge);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 6, 96, 116, 26), new Color(150, 130, 95));
        // Mauern wachsen mit dem Fortschritt
        int wall = (int)(56 * progress);
        if (wall > 0)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 18, 114 - wall, 92, wall), new Color(185, 160, 115));
        // Gerüst
        var pole = new Color(115, 90, 55);
        foreach (int bx in new[] { 12, 62, 112 })
            spriteDraw(spriteBatch, px, BuildingPart(rect, bx, 44, 4, 72), pole);
        foreach (int by in new[] { 64, 88 })
            spriteDraw(spriteBatch, px, BuildingPart(rect, 10, by, 108, 3), pole);
        // Fortschrittsbalken
        spriteDraw(spriteBatch, px, BuildingPart(rect, 14, 4, 100, 8), new Color(30, 30, 30));
        int done = (int)(100 * progress);
        if (done > 0)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 14, 4, done, 8), new Color(230, 200, 70));
    }

    /// <summary>
    /// Mühle, 2 × 2 Kacheln: Mauer unter einem Strohdach, davor das
    /// Flügelkreuz, daneben ein Wimpel in Spielerfarbe.
    /// </summary>
    private void DrawMill(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1)
    {
        Color wood = isPlayer1 ? new Color(100, 80, 55) : new Color(110, 75, 55);
        Color flag = isPlayer1 ? new Color(70, 110, 210) : new Color(200, 60, 50);

        // Grund und Mauer
        spriteDraw(spriteBatch, px, BuildingPart(rect, 10, 100, 108, 20), new Color(140, 125, 90));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 30, 58, 68, 56), new Color(195, 180, 145));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 30, 58, 4, 56), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 94, 58, 4, 56), wood);
        // Strohdach in Streifen, nach unten breiter
        for (int i = 0; i < 26; i += 2)
        {
            int half = 10 + i;
            spriteDraw(spriteBatch, px, BuildingPart(rect, 64 - half, 34 + i, 2 * half, 2),
                       i % 8 < 4 ? new Color(170, 130, 65) : new Color(150, 112, 55));
        }
        // Tür und Fenster
        spriteDraw(spriteBatch, px, BuildingPart(rect, 56, 88, 16, 26), new Color(60, 45, 30));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 40, 72, 10, 10), new Color(200, 200, 220));
        // Flügelkreuz um die Nabe, mit Lattenwerk
        var canvas = new Color(230, 220, 190);
        var lattice = new Color(150, 120, 80);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 60, 2, 8, 56), canvas);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 34, 26, 60, 8), canvas);
        for (int k = 0; k < 56; k += 8)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 60, 4 + k, 8, 2), lattice);
        for (int k = 0; k < 60; k += 8)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 36 + k, 26, 2, 8), lattice);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 59, 25, 10, 10), new Color(90, 65, 40));
        // Wimpel in Spielerfarbe
        spriteDraw(spriteBatch, px, BuildingPart(rect, 104, 40, 3, 18), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 107, 40, 12, 7), flag);
    }

    /// <summary>
    /// Wachturm, 2 × 2 Kacheln: ein Steinschaft mit Fugen, Schießscharte und
    /// Tür, oben eine vorkragende Plattform mit vier Zinnen und ein Wimpel in
    /// Spielerfarbe. Licht von links wie bei den übrigen Gebäuden.
    /// </summary>
    private void DrawTower(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1)
    {
        Color wood = isPlayer1 ? new Color(100, 80, 55) : new Color(110, 75, 55);
        Color flag = isPlayer1 ? new Color(70, 110, 210) : new Color(200, 60, 50);
        var stone = new Color(150, 148, 140);
        var stoneDark = new Color(118, 116, 110);
        var stoneLight = new Color(175, 172, 162);

        // Grund
        spriteDraw(spriteBatch, px, BuildingPart(rect, 24, 106, 80, 16), new Color(140, 125, 90));
        // Schaft mit Steinfugen, links Licht, rechts Schatten
        spriteDraw(spriteBatch, px, BuildingPart(rect, 40, 36, 48, 80), stone);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 40, 36, 6, 80), stoneLight);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 80, 36, 8, 80), stoneDark);
        for (int fy = 48; fy < 116; fy += 12)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 40, fy, 48, 2), stoneDark);
        // Schießscharte und Tür
        spriteDraw(spriteBatch, px, BuildingPart(rect, 61, 54, 6, 18), new Color(40, 35, 30));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 56, 94, 16, 22), new Color(60, 45, 30));
        // Plattform, vorkragend, mit vier Zinnen
        spriteDraw(spriteBatch, px, BuildingPart(rect, 32, 24, 64, 14), stone);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 32, 36, 64, 3), stoneDark);
        foreach (int zx in new[] { 32, 50, 68, 86 })
            spriteDraw(spriteBatch, px, BuildingPart(rect, zx, 14, 10, 10), stone);
        // Wimpel in Spielerfarbe
        spriteDraw(spriteBatch, px, BuildingPart(rect, 63, 0, 3, 14), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 66, 0, 12, 7), flag);
    }

    /// <summary>
    /// Offener Unterstand der beiden Lager: Grund, Rückwand, Pultdach, zwei
    /// Pfosten und ein Wimpel in Spielerfarbe. Davor legen DrawLumberCamp und
    /// DrawMiningCamp ihren Vorrat.
    /// </summary>
    private void DrawShed(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1,
                          Color wall, Color roof, Color roofTop)
    {
        Color wood = isPlayer1 ? new Color(100, 80, 55) : new Color(110, 75, 55);
        Color flag = isPlayer1 ? new Color(70, 110, 210) : new Color(200, 60, 50);

        spriteDraw(spriteBatch, px, BuildingPart(rect, 6, 100, 116, 22), new Color(140, 125, 90));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 14, 52, 100, 50), wall);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 6, 38, 116, 16), roof);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 6, 38, 116, 3), roofTop);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 14, 54, 6, 50), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 108, 54, 6, 50), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 110, 20, 3, 18), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 113, 20, 12, 7), flag);
    }

    /// <summary>Holzfällerlager: Unterstand mit Holzstapel, daneben Hackklotz und Axt.</summary>
    private void DrawLumberCamp(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1)
    {
        DrawShed(spriteBatch, rect, isPlayer1,
                 new Color(110, 85, 55), new Color(95, 70, 45), new Color(130, 100, 65));
        // Holzstapel von vorn: Stirnseiten als Pyramide, 4-3-2-1
        int[] perRow = { 4, 3, 2, 1 };
        for (int row = 0; row < perRow.Length; row++)
        {
            for (int k = 0; k < perRow[row]; k++)
            {
                int lx = 24 + row * 7 + k * 14, ly = 90 - row * 11;
                spriteDraw(spriteBatch, px, BuildingPart(rect, lx, ly, 13, 12), new Color(125, 82, 45));
                spriteDraw(spriteBatch, px, BuildingPart(rect, lx + 2, ly + 2, 9, 8), new Color(215, 180, 125));
                spriteDraw(spriteBatch, px, BuildingPart(rect, lx + 5, ly + 5, 3, 3), new Color(160, 120, 75));
            }
        }
        // Hackklotz mit Axt
        spriteDraw(spriteBatch, px, BuildingPart(rect, 92, 92, 14, 12), new Color(125, 90, 55));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 92, 90, 14, 3), new Color(190, 150, 100));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 98, 76, 2, 15), new Color(150, 110, 60));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 99, 76, 7, 5), new Color(175, 175, 185));
    }

    /// <summary>
    /// Bergbaulager: Unterstand mit einer Halde Gold und einer Halde Stein,
    /// dazwischen eine Spitzhacke.
    /// </summary>
    private void DrawMiningCamp(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1)
    {
        DrawShed(spriteBatch, rect, isPlayer1,
                 new Color(105, 92, 75), new Color(90, 85, 85), new Color(130, 125, 125));
        // Zwei Halden, je drei Stufen mit Glanzpunkten: links Gold, rechts Stein
        foreach (var (x0, color, shine) in new[]
                 {
                     (24, new Color(215, 180, 60), new Color(240, 215, 110)),
                     (66, new Color(160, 160, 165), new Color(200, 200, 205)),
                 })
        {
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0, 96, 36, 8), color);
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0 + 4, 90, 28, 6), color);
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0 + 9, 85, 18, 5), color);
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0 + 12, 86, 4, 3), shine);
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0 + 6, 97, 4, 3), shine);
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0 + 22, 92, 4, 3), shine);
        }
        // Spitzhacke
        spriteDraw(spriteBatch, px, BuildingPart(rect, 61, 66, 2, 30), new Color(150, 110, 60));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 54, 64, 16, 3), new Color(175, 175, 185));
    }

    /// <summary>
    /// Rechnet ein Rechteck aus dem 128 × 128-Entwurf eines Gebäudes auf dessen
    /// tatsächliche Bildschirmgröße um. Mindestens 1 Pixel, damit schmale
    /// Streifen beim Herauszoomen nicht verschwinden.
    /// </summary>
    private static Rectangle BuildingPart(Rectangle rect, int x, int y, int width, int height)
    {
        float sx = rect.Width / 128f, sy = rect.Height / 128f;
        return new Rectangle(rect.X + (int)(x * sx), rect.Y + (int)(y * sy),
                             Math.Max(1, (int)(width * sx)), Math.Max(1, (int)(height * sy)));
    }

    private void spriteDraw(SpriteBatch sb, Texture2D tex, Rectangle r, Color c)
    {
        if (tex == null) return;
        // Clipping auf ScreenBounds, um GPU-Load zu sparen
        var clipped = Rectangle.Intersect(r, new Rectangle(0, 0, screenBounds.Width, screenBounds.Height));
        if (clipped.Width <= 0 || clipped.Height <= 0) return;
        // Zeichnen mit Tinting (px-Texture = weißes 1×1-Pixel)
        sb.Draw(tex, clipped, c);
    }

    // Tiefenschicht: die stehenden Objekte (Bäume, lebende Tiere, Gebäude,
    // Figuren) werden in einem gemeinsamen, nach Bildschirm-y (Sohle)
    // sortierten Zug gezeichnet. So verdeckt ein Objekt weiter unten im Bild
    // (größer y), was weiter oben steht, und wird selbst von dem überdeckt,
    // das noch tiefer steht — exakt wie in AoE.
    //
    // Flache Objekte (Stein-/Goldhaufen, Fleisch erlegter Tiere, Felder)
    // gehören NICHT hierher: sie liegen am Boden, man läuft darüber, und sie
    // dürfen nichts verdecken, was hinter ihnen steht. Sie werden im
    // Bodendurchlauf (DrawTileMap) gezeichnet, bevor diese Schicht kommt.
    //
    // Die Liste wird je Frame neu gefüllt, sortiert und abgearbeitet.
    private struct DepthEntry
    {
        public float Depth;   // Bildschirm-y der Sohle (weiter unten = später)
        public int Kind;      // TREE=0, ANIMAL=2, BUILDING=3, UNIT=4, Reliquie 8 (F16)
        public int Seq;       // Reihenfolge des Eintragens: entscheidet bei gleicher Sohle und Art
        public int X;         // Kachel-x (TREE, ANIMAL) oder -
        public int Y;         // Kachel-y (TREE, ANIMAL) oder -
        public int Spot;      // Baum: Index in TreeSpots
        public Data.Building Building;
        public Unit Unit;
        public Data.Tile Tile;
        public Collapse Collapse;   // Einsturz (A2)
    }
    private readonly List<DepthEntry> _depth = new();

    /// <summary>
    /// Sortiert die stehenden Objekte nach ihrer Sohle und zeichnet sie in
    /// dieser Ordnung. Wird von Draw zwischen DrawTileMap und DrawFog
    /// gerufen — damit Nebel über allen Objekten liegt, und die UI darüber.
    ///
    /// Arten-Reihenfolge bei gleicher Sohle (gleiche Bildschirm-y):
    ///   Bäume (0) < Tiere (2) < Gebäude (3) < Figuren (4)
    ///
    /// Sohlen je Art:
    ///   Bäume (TREE):       Stammfuß (Kronenmitte + halbe Krone) = Kachelboden
    ///   Tiere (ANIMAL):     Hufe (DrawAnimal: tileBottom - tileH/4 + Versatz)
    ///   Gebäude (BUILDING): untere Kachelkante der Grundfläche
    ///   Figuren (UNIT):     Füße (screenPos.Y)
    /// </summary>
    private void DrawUnits(SpriteBatch spriteBatch)
    {
        var list = _depth;
        list.Clear();

        // — Stille Objekte: Bäume (Sohle = Stammfuß) und lebende Tiere
        // (Sohle = Hufe). Flache Objekte (Stein-/Goldhaufen, Fleisch,
        // Felder) stehen NICHT hier — sie liegen am Boden und verdecken
        // nichts, was hinter ihnen steht; sie kommen im Bodendurchlauf
        // (DrawTileMap) davor. —
        // Bäume ragen bis zu drei Kacheln nach oben und eine zur Seite,
        // deshalb unten 4 und seitlich 2 Kacheln Zugabe - der Rest der Karte
        // kann nicht ins Bild reichen.
        var oben = ScreenToWorld(Vector2.Zero) / tileMap.TileSize;
        var unten = ScreenToWorld(new Vector2(screenBounds.Right, screenBounds.Bottom)) / tileMap.TileSize;
        int x0 = Math.Max(0, (int)MathF.Floor(oben.X) - 2);
        int x1 = Math.Min(tileMap.Width - 1, (int)unten.X + 2);
        int y0 = Math.Max(0, (int)MathF.Floor(oben.Y) - 1);
        int y1 = Math.Min(tileMap.Height - 1, (int)unten.Y + 4);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null) continue;

                if (tile.Type == TileType.Forest)
                {
                    if (_treeSprites.Length > 0)
                    {
                        // Baumbilder geladen: jeder Baum ein eigener Eintrag, nach seinem
                        // eigenen Stammfuß einsortiert.
                        for (int k = 0; k < TreeSpots.Length; k++)
                        {
                            list.Add(new DepthEntry
                            {
                                Depth = WorldToScreen(TreeSpot(x, y, k).Foot).Y,
                                Kind = 1, X = x, Y = y, Spot = k,
                            });
                        }
                    }
                    else
                    {
                        // Ohne Baumbilder: ein Eintrag für die ganze Kachel (gezeichnete Kronen),
                        // Sohle: unterer Rand der Kachel.
                        var rect = TileScreenRect(x, y);
                        list.Add(new DepthEntry
                        {
                            Depth = rect.Bottom,
                            Kind = 0, X = x, Y = y,
                        });
                    }
                }
                else
                {
                    var animals = AnimalSprites(tile.Food);
                    // Lebende Tiere: mit Hufen in der Tiefenschicht.
                    // Erlegte (Slaughtered) zeigen nur das Fleisch — das liegt
                    // flach am Boden und gehört in DrawTileMap, nicht hier.
                    bool live = (tile.Animal is null)
                               || (!tile.Animal.Slaughtered);
                    // Lebende nur, wenn sie gerade sichtbar sind.
                    if (animals is { Length: > 0 } && live
                        && tileMap.IsTileVisible(x, y, 0))
                    {
                        // Sohle = Hufe (AnimalFoot)
                        list.Add(new DepthEntry
                        {
                            Depth = AnimalFoot(tile, x, y).Y,
                            Kind = 2, X = x, Y = y, Tile = tile,
                        });
                    }
                }
            }

        // — Hohes Gras und Beerenbüsche (G13, B2) —
        // Büschel nur, wenn sie groß genug gezeichnet werden (sonst nur Punkte)
        bool buschel = _tuftSprites.Length > 0 && TUFT_HEIGHT * 0.9f * cameraZoom >= TUFT_MIN_PIXELS;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null) continue;
                if (buschel)
                {
                    // Im Nebel die Büschel, wie man sie zuletzt gesehen hat - ein unsichtbares
                    // Tier drückt sie nicht weg (G14)
                    float hoch = SeenTallGrassAt(x, y);
                    if (hoch > 0f)
                    {
                        for (int k = 0; k < TUFTS_PER_TILE; k++)
                        {
                            var spot = TuftSpot(x, y, k);
                            if (spot.Chance < hoch)
                            {
                                list.Add(new DepthEntry
                                {
                                    Depth = WorldToScreen(spot.Foot).Y,
                                    Kind = 5, X = x, Y = y, Spot = k,
                                });
                            }
                        }
                    }
                }
                // Beerenbusch mit Vorrat: ein Eintrag, Sohle = Fuß (BerryFoot)
                if (tile.Food == FoodSource.Berries && tile.ResourceType == Resource.Food && _berrySprites.Length > 0)
                {
                    list.Add(new DepthEntry
                    {
                        Depth = BerryFoot(x, y).Y,
                        Kind = 6, X = x, Y = y,
                    });
                }
            }

        // — Gebäude —
        foreach (var b in tileMap.Buildings)
        {
            // Sohle: untere Kachelkante der Grundfläche
            var rect = TileScreenRect(b.X, b.Y, b.Width, b.Height);
            list.Add(new DepthEntry
            {
                Depth = rect.Bottom,
                Kind = 3, Building = b,
            });
        }

        // — Einstürzende Gebäude und Trümmer (A2): Sohle wie beim Gebäude —
        foreach (var c in _collapses)
        {
            var rect = TileScreenRect(c.X, c.Y, c.Width, c.Height);
            list.Add(new DepthEntry { Depth = rect.Bottom, Kind = 7, Collapse = c });
        }

        // — Reliquien am Boden (F16), wo Spieler 0 sie kennt —
        foreach (var spot in tileMap.KnownRelics(0))
            list.Add(new DepthEntry { Depth = RelicFoot(spot.X, spot.Y).Y, Kind = 8, X = spot.X, Y = spot.Y });

        // — Figuren —
        foreach (var unit in units)
        {
            if (unit.OwnerId != 0)
            {
                var cell = tileMap.WorldToGrid(unit.Position);
                if (!tileMap.IsTileVisible((int)cell.X, (int)cell.Y, 0))
                    continue;
            }
            list.Add(new DepthEntry
            {
                Depth = WorldToScreen(unit.Position).Y,
                Kind = 4, Unit = unit,
            });
        }

        // Sortiere: aufsteigende Sohle (kleine Sohle = weiter oben = zuerst).
        // Bei gleicher Sohle: Bäume < Tiere < Gebäude < Figuren. Bei gleicher
        // Art entscheidet Seq (die Kartenreihenfolge). List.Sort ist nicht
        // stabil - ohne Seq tauschten sich überlappende Bäume derselben Zeile
        // von Bild zu Bild, weil die Teilung der Sortierung von allen anderen
        // Einträgen abhängt (Haufen gibt es hier nicht mehr).
        for (int i = 0; i < list.Count; i++)
        {
            var entry = list[i];
            entry.Seq = i;
            list[i] = entry;
        }
        list.Sort((first, second) =>
        {
            int byDepth = first.Depth.CompareTo(second.Depth);
            if (byDepth != 0) return byDepth;
            int byKind = first.Kind.CompareTo(second.Kind);
            if (byKind != 0) return byKind;
            return first.Seq.CompareTo(second.Seq);
        });

        // — Zeichnen in Reihenfolge —
        var margin = new Rectangle(screenBounds.X - 32, screenBounds.Y - 32,
                                   screenBounds.Width + 64, screenBounds.Height + 64);
        foreach (var obj in list)
        {
            switch (obj.Kind)
            {
                case 0: // gezeichnete Kronen ohne Baumbilder
                {
                    // DrawCrowns cullt selbst (pixelbasiert, mit Erreichung)
                    DrawCrowns(spriteBatch, obj.X, obj.Y);
                    break;
                }
                case 1: // ein Baum
                {
                    // DrawTree cullt selbst
                    DrawTree(spriteBatch, obj.X, obj.Y, obj.Spot, HoverWantsTile(obj.X, obj.Y));
                    break;
                }
                case 5: // Grasbüschel
                {
                    DrawGrassTuft(spriteBatch, obj.X, obj.Y, obj.Spot);
                    break;
                }
                case 6: // Beerenbusch
                {
                    DrawBerryBush(spriteBatch, obj.X, obj.Y, HoverWantsTile(obj.X, obj.Y));
                    break;
                }
                case 2: // Tier
                {
                    DrawAnimal(spriteBatch, obj.Tile, obj.X, obj.Y, AnimalSprites(obj.Tile.Food),
                               HoverWantsTile(obj.X, obj.Y));
                    break;
                }
                case 8: // Reliquie (F16)
                {
                    DrawRelic(spriteBatch, obj.X, obj.Y, HoverWantsTile(obj.X, obj.Y));
                    break;
                }
                case 7: // Einsturz und Trümmer (A2)
                {
                    DrawCollapse(spriteBatch, obj.Collapse);
                    break;
                }
                case 3: // Gebäude
                {
                    DrawBuilding(spriteBatch, obj.Building, HoverWantsBuilding(obj.Building));
                    break;
                }
                case 4: // Figur
                {
                    var unit = obj.Unit;
                    var screenPos = WorldToScreen(unit.Position);
                    var size = (int)(24 * cameraZoom);
                    if (!margin.Contains((int)screenPos.X, (int)screenPos.Y))
                        continue;

                    var tex = unitTex.GetValueOrDefault(unit.Type);
                    var tint = unit.OwnerId == 0 ? Color.White : new Color(255, 180, 180);
                    bool unitHover = _hover.Kind == HoverKind.Unit && ReferenceEquals(_hover.Unit, unit);
                    if (unit.IsShip)
                    {
                        DrawShip(spriteBatch, unit, screenPos, unitHover);
                        break;
                    }
                    if (unit.Type == UnitType.Villager
                        && _villagerSprites.TryGetValue((AgeOf(unit.OwnerId), unit.OwnerId), out var figure))
                    {
                        DrawVillager(spriteBatch, unit, figure, screenPos, size, unitHover);
                    }
                    else if (_siegeSprites.TryGetValue((unit.Type, unit.OwnerId), out var siegeFigure))
                    {
                        // Rammbock, Katapult, Tribok (F15): rollen statt zu wippen
                        DrawSiege(spriteBatch, unit, siegeFigure, screenPos, unitHover);
                    }
                    else if (_unitSprites.TryGetValue(FigureOf(unit), out var soldierFigure))
                    {
                        // Soldaten (P1): wie Dorfbewohner gezeichnet, mit ihrem Bild
                        // und ihrer Größe aus SoldierSprites (der Späher zu Pferd)
                        var scale = SoldierSprites.First(s => s.Unit == unit.Type).Scale;
                        DrawVillager(spriteBatch, unit, soldierFigure, screenPos, (int)(size * scale), unitHover);
                    }
                    else if (tex != null)
                    {
                        spriteBatch.Draw(tex, screenPos - new Vector2(size / 2, size), null, tint, 0f, Vector2.Zero, cameraZoom, SpriteEffects.None, 0f);
                        if (unitHover)
                            spriteBatch.Draw(tex, screenPos - new Vector2(size / 2, size), null, HoverLift, 0f, Vector2.Zero, cameraZoom, SpriteEffects.None, 0f);
                    }
                    else
                    {
                        spriteBatch.Draw(px, screenPos - new Vector2(6, 6), null, tint, 0f, Vector2.Zero, 12 * cameraZoom, SpriteEffects.None, 0f);
                    }
                    // Im hohen Gras steckt die Figur bis zur Hüfte: Halme vor den Beinen
                    DrawGrassAroundFeet(spriteBatch, unit.Position, unit.Id.GetHashCode());
                    break;
                }
            }
        }

        // Lebensbalken der Gebäude über allen Bildern der Tiefenschicht -
        // das ausgewählte Gebäude und jedes fertige, beschädigte; fremde nur,
        // wenn Spieler 0 sie gerade sieht.
        foreach (var b in tileMap.Buildings)
        {
            bool show = b == selectedBuilding
                        || (b.IsComplete && b.Health < b.MaxHealth
                            && (b.OwnerId == 0 || tileMap.IsTileVisible(b.X, b.Y, 0)));
            if (show)
                DrawBuildingHealth(spriteBatch, b);
        }
        // Mönche heilen: grüne Kreuze über den Patienten (F16)
        DrawHealing(spriteBatch);
        DrawConverting(spriteBatch);
        // — UI über den Figuren: Auswahlrahmen und Lebensbalken —
        foreach (var obj in list)
        {
            if (obj.Kind != 4) continue;
            var unit = obj.Unit;
            var screenPos = WorldToScreen(unit.Position);
            var size = (int)(24 * cameraZoom);
            if (!margin.Contains((int)screenPos.X, (int)screenPos.Y)) continue;

            // Schiffe und Belagerungswaffen: Rahmen und Balken über die ganze Trefferfläche
            // (ShipWorldRect, SiegeWorldRect)
            int sizeY = size;
            if (unit.IsShip || IsSiegeType(unit.Type))
            {
                var area = UnitWorldRect(unit);
                size = (int)(area.Width * cameraZoom);
                sizeY = (int)(area.Height * cameraZoom);
                screenPos = WorldToScreen(new Vector2(area.Center.X, area.Bottom));
            }
            if (unit.IsSelected)
            {
                var ringRect = new Rectangle((int)(screenPos.X - size / 2), (int)(screenPos.Y - sizeY), size, sizeY);
                int line = Math.Max(1, (int)cameraZoom);
                var ringColor = new Color(80, 255, 80);
                spriteBatch.Draw(px, new Rectangle(ringRect.X, ringRect.Y, size, line), null, ringColor);
                spriteBatch.Draw(px, new Rectangle(ringRect.X, ringRect.Bottom - line, size, line), null, ringColor);
                spriteBatch.Draw(px, new Rectangle(ringRect.X, ringRect.Y, line, sizeY), null, ringColor);
                spriteBatch.Draw(px, new Rectangle(ringRect.Right - line, ringRect.Y, line, sizeY), null, ringColor);
            }

            if (unit.Health < unit.MaxHealth || unit.IsSelected)
            {
                int barHeight = Math.Max(3, (int)(3 * cameraZoom));
                var barRect = new Rectangle((int)(screenPos.X - size / 2), (int)(screenPos.Y - sizeY) - barHeight - 2,
                                            size, barHeight);
                spriteBatch.Draw(px, barRect, null, new Color(20, 20, 20));
                var healthWidth = (int)(barRect.Width * ((float)unit.Health / unit.MaxHealth));
                spriteBatch.Draw(px, new Rectangle(barRect.X, barRect.Y, healthWidth, barHeight), null, Color.Green);
            }
            DrawFaithBar(spriteBatch, unit, screenPos, size, sizeY);
        }
    }

    /// <summary>
    /// Merkt sich je Einheit, ob und wohin sie sich seit dem letzten Update
    /// bewegt hat - daraus wählt DrawVillager Gehen, Arbeiten oder Stehen und die
    /// Blickrichtung. Die kurze Nachlaufzeit verhindert Flackern, wenn eine
    /// Einheit ein einzelnes Bild lang stillsteht.
    /// </summary>
    private void UpdateUnitMotion(float dt)
    {
        animationTime += dt;
        foreach (var unit in units)
        {
            if (!_unitMotion.TryGetValue(unit, out var motion))
                motion.Last = unit.Position;
            var delta = unit.Position - motion.Last;
            bool moved = delta.LengthSquared() > 0.0001f;
            if (moved)
            {
                motion.Walked += delta.Length();
                motion.MovingFor = 0.15f;
            }
            else
            {
                motion.MovingFor = Math.Max(0f, motion.MovingFor - dt);
            }
            // Blickrichtung: die Figuren zeigen sich nur von der Seite, also
            // blickt die Einheit in die Seite, in die sie geht - und bei der
            // Arbeit zu dem, woran sie arbeitet, statt in die zuletzt gehabte
            // Richtung. toward ist der Weg zu dem Punkt, auf den sie zugeht
            // oder an dem sie arbeitet.
            var toward = Vector2.Zero;
            if (unit.Path.Count > 0)
                toward = unit.Path[unit.Path.Count - 1] - unit.Position;
            else if (unit.Job?.Phase == GatherPhase.Gathering)
                toward = GridToWorld(new Vector2(unit.Job.Source.X, unit.Job.Source.Y)) - unit.Position;
            else if (unit.State == UnitState.Attacking && unit.AttackTarget is { } target)
            {
                // Blickrichtung zum Ziel: Mitte der Grundfläche des Gebäudes
                var center = new Vector2((target.X + target.Width / 2f) * tileMap.TileSize,
                                         (target.Y + target.Height / 2f) * tileMap.TileSize);
                toward = center - unit.Position;
            }
            else if (unit.State == UnitState.Attacking && unit.UnitTarget is { } foe)
            {
                // Blickrichtung zum angegriffenen Gegner (K7)
                toward = foe.Position - unit.Position;
            }
            else if (unit.State == UnitState.Attacking && LivePrey(unit) is { } prey)
            {
                // Blickrichtung zum angegriffenen Raubtier (RT)
                toward = PreyCenter(prey.X, prey.Y) - unit.Position;
            }
            else if (unit.State == UnitState.Healing && unit.HealTarget is { } patient)
            {
                // Der Mönch blickt den an, den er heilt (F16)
                toward = patient.Position - unit.Position;
            }
            else if (unit.State == UnitState.Converting && unit.ConvertTarget is { } convert)
            {
                // ... und den, den er bekehrt
                toward = convert.Position - unit.Position;
            }
            else if (unit.State == UnitState.Building && unit.BuildSite is { } site)
            {
                var center = new Vector2((site.X + site.Width / 2f) * tileMap.TileSize,
                                         (site.Y + site.Height / 2f) * tileMap.TileSize);
                toward = center - unit.Position;
            }
            motion.FacingLeft = Gait.FacingLeft(moved ? delta : Vector2.Zero, toward, motion.FacingLeft);
            motion.Last = unit.Position;
            _unitMotion[unit] = motion;
        }
    }

    /// <summary>
    /// Dorfbewohner als Sprite mit Bewegung aus dem Code: beim Gehen wippt und
    /// pendelt er, beim Sammeln und Bauen holt er im Takt mit dem Werkzeug aus,
    /// im Stehen atmet er. Er blickt in Laufrichtung, steht mit den Füßen auf
    /// screenPos und ist size Pixel groß wie die Auswahl- und Trefferfläche.
    /// Was er trägt, zeigt ein Bündel in der Farbe des Rohstoffs auf dem Rücken.
    /// </summary>
    private void DrawVillager(SpriteBatch spriteBatch, Unit unit, Texture2D figure, Vector2 screenPos, int size, bool hover = false)
    {
        var motion = _unitMotion.GetValueOrDefault(unit);
        bool moving = motion.MovingFor > 0f;
        bool working = !moving && (unit.Job?.Phase == GatherPhase.Gathering || unit.State == UnitState.Building || unit.State == UnitState.Attacking);
        // Jede Einheit im eigenen Takt, sonst wippt das ganze Dorf im Gleichschritt
        float t = animationTime + (unit.GetHashCode() & 0xFF) / 40f;
        var tool = ToolFor(unit);
        // Ein Werkzeug haben nur Dorfbewohner - Soldaten tragen ihre Waffe im Bild
        bool hasTool = unit.Core is CoreVillager && _toolSprites.ContainsKey(tool);

        // Gehphasen: die eines Dorfbewohners kommen wie bisher aus _villagerWalk,
        // die anderer Einheiten aus _unitWalk (P1)
        var walk = unit.Core is CoreVillager
            ? _villagerWalk.GetValueOrDefault((AgeOf(unit.OwnerId), unit.OwnerId))
            : _unitWalk.GetValueOrDefault(FigureOf(unit));
        // Ein Mönch mit Reliquie trägt sie im Arm (F16)
        if (unit.Relic != null && _relicMonk.TryGetValue(unit.OwnerId, out var carrier))
        {
            figure = carrier.Stand;
            walk = carrier.Walk;
        }
        int phase = VillagerWalkPhase(motion.Walked);
        // Ein Soldat, der ein Gebäude oder eine Einheit angreift, schwingt seine Waffe (C4n, K7)
        var attack = unit.Core is CoreVillager ? null : _unitAttack.GetValueOrDefault(FigureOf(unit));
        // ... und ein Mönch, der heilt oder bekehrt, segnet mit erhobener Hand (F16)
        bool blessing = IsBlessing(unit);
        bool striking = !moving && attack != null && (IsStriking(unit) || blessing);
        // Ein arbeitender Dorfbewohner zeigt die Bilder seiner Arbeit, in denen Rumpf, Arme und
        // Werkzeug zusammen gehen (AR1) - dann zeichnet DrawTool kein Werkzeug dazu
        var stand = figure;
        var workFrames = working && WorkFor(unit) is { } work
            ? _villagerWork.GetValueOrDefault((AgeOf(unit.OwnerId), unit.OwnerId, work))
            : null;

        float bob = 0f, tilt = 0f, stretch = 1f, hub = 0f;
        if (moving)
        {
            // er neigt sich beim Gehen leicht nach vorn, statt von Seite zu Seite zu kippeln
            tilt = Gait.Lean(unit.Pace);
            if (walk != null)
            {
                // das Auf und Ab steckt im Bild (C4m): wie weit der Körper in dieser
                // Phase tiefer steht, nur Werkzeug und Traglast gehen mit
                hub = VillagerWalkHub[phase] * size;
            }
            else
            {
                // ohne Gehphasen wippt er im Takt seiner Schritte, nach der gelaufenen Strecke
                bob = Gait.Bob(motion.Walked, Gait.VILLAGER_STRIDE) * 1.2f * cameraZoom;
            }
        }
        else if (working && !hasTool && !striking && workFrames == null)
        {
            // Ohne Werkzeugbild holt die ganze Figur aus: kräftig nach vorn, verhalten zurück
            float swing = MathF.Sin(t * 7f);
            tilt = (swing > 0f ? swing : swing * 0.3f) * 0.2f;
        }
        else if (!working)
        {
            stretch = 1f + MathF.Sin(t * 2.2f) * 0.02f;
        }

        // Beim Gehen setzt er die Beine, nach der gelaufenen Strecke (C4m)
        if (moving && walk != null)
            figure = walk[phase];
        // Beim Schlagen zeigt das passende Schlagbild (C4n)
        if (striking)
            // ein Fernkämpfer zeigt die Schussbilder im Takt seines Abschusses (Bogenschuss)
            figure = attack[blessing ? BlessFrame(t, attack.Length)
                            : unit.AttackType == AttackType.Ranged ? ShotPhase(unit) : AttackPhase(unit.AttackTimer)];
        // Bei der Arbeit im Takt des Werkzeugs: Bild 0 beim Aufschlag, wo es auch klingt
        // (UpdateWorkSounds rechnet mit demselben t und derselben Rate)
        if (workFrames != null)
            figure = workFrames[WorkFrame(t, ToolStyles[tool].Rate, workFrames.Length)];
        // Winterkleidung (JZ7): wer bei diesem Schnee schon umgezogen ist, zeigt dasselbe Bild in
        // Winterkleidung (gleiche Größe, gleiche Lage - Schatten, Werkzeug und Maßstab bleiben)
        figure = DressedForWeather(unit, figure);
        // Schlag- und Arbeitsbilder haben eine größere Leinwand im Maßstab des Standbilds (C4n, AR1)
        int standHeight = striking ? _unitSprites[FigureOf(unit)].Height
                        : workFrames != null ? stand.Height
                        : figure.Height;

        // Schlagschatten (C7): die Figur im Maßstab ihres Bilds an den Füßen - er bleibt
        // am Boden, während die Figur wippt
        float shadowScale = (float)size / standHeight;
        int shadowWidth = (int)(figure.Width * shadowScale), shadowHeight = (int)(figure.Height * shadowScale);
        DrawCastShadow(spriteBatch, figure,
                       new Rectangle((int)screenPos.X - shadowWidth / 2, (int)screenPos.Y - shadowHeight, shadowWidth, shadowHeight),
                       motion.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, false);

        // Das Werkzeug liegt hinter der Figur: die Faust umschließt den Stiel, Kopf
        // und Hut verdecken ihn auf der Schulter. Beim Arbeiten holt es aus und
        // schlägt zu, die Figur selbst steht dabei still. In den Arbeitsbildern (AR1) steckt
        // das Werkzeug schon in der Hand.
        if (hasTool && workFrames == null)
        {
            float angle = working ? SwingAngle(ToolStyles[tool], t) : TOOL_REST;
            // das Werkzeug geht mit dem Körper um hub nach unten (C4m)
            DrawTool(spriteBatch, tool, angle, figure, screenPos - new Vector2(0, bob - hub), size, stretch,
                     tilt, motion.FacingLeft);
        }

        // Das Sprite blickt nach rechts; nach links gespiegelt kippt es auch gespiegelt.
        // Beim Schlagen und Arbeiten gilt der Maßstab des Standbilds: die Schlag- und Arbeitsbilder
        // haben eine größere Leinwand (das ausgeholte Schwert, die Axt ragt hinaus), im selben
        // Maßstab (C4n, AR1)
        float scale = (float)size / standHeight;
        spriteBatch.Draw(figure, screenPos - new Vector2(0, bob), null, Color.White,
                         motion.FacingLeft ? -tilt : tilt,
                         new Vector2(figure.Width / 2f, figure.Height),
                         new Vector2(scale, scale * stretch),
                         motion.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        // C17: hover - dieselbe Figur in derselben Lage noch einmal additiv (Alpha 0)
        if (hover)
            spriteBatch.Draw(figure, screenPos - new Vector2(0, bob), null, HoverLift,
                             motion.FacingLeft ? -tilt : tilt,
                             new Vector2(figure.Width / 2f, figure.Height),
                             new Vector2(scale, scale * stretch),
                             motion.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);

        if (unit.CarryingResource is { } carried)
        {
            var colour = carried switch
            {
                Resource.Wood => new Color(140, 92, 48),
                Resource.Food => new Color(205, 70, 55),
                Resource.Gold => new Color(232, 192, 60),
                _ => new Color(160, 160, 165),   // Stein
            };
            int bundle = Math.Max(3, (int)(size * 0.28f));
            float side = motion.FacingLeft ? 0.22f : -0.22f;   // auf dem Rücken, gegen die Laufrichtung
            int bx = (int)(screenPos.X + side * size) - bundle / 2;
            // die Traglast geht mit dem Körper um hub nach unten (C4m)
            int by = (int)(screenPos.Y - size * 0.72f - bob + hub) - bundle / 2;
            spriteBatch.Draw(px, new Rectangle(bx - 1, by - 1, bundle + 2, bundle + 2), new Color(40, 28, 16));
            spriteBatch.Draw(px, new Rectangle(bx, by, bundle, bundle), colour);
        }
    }

    /// <summary>
    /// Schlägt die Einheit gerade zu? Dann zeigt DrawVillager ihre Schlagbilder (C4n), statt sie
    /// als Ganzes vor- und zurückkippen zu lassen (K7, Nutzer 2026-10-11: "wieso wippt der
    /// Soldat, wenn er einen gegnerischen Dorfbewohner angreift, anstatt wie bei einem Gebäude
    /// die Waffe zu schwingen"). Bis K7 zählte nur ein Gebäude als Ziel.
    /// VERTRAG: true, wenn unit.State Attacking ist und die Einheit ein Ziel hat: ein Gebäude
    /// (AttackTarget nicht null), eine Einheit (UnitTarget nicht null und deren State nicht
    /// Dead) oder ein lebendes Raubtier (LivePrey(unit) nicht null, RT); sonst false. Ob sie gerade
    /// läuft und ob es Schlagbilder gibt, prüft DrawVillager.
    /// </summary>
    internal bool IsStriking(Unit unit)
        => unit.State == UnitState.Attacking
           && (unit.AttackTarget != null
               || (unit.UnitTarget is { } foe && foe.State != UnitState.Dead)
               || LivePrey(unit) != null);

    /// <summary>
    /// Welches Laufbild eine Figur zeigt, die walked Welteinheiten gegangen ist:
    /// das Laufbild 0 bis Gait.WALK_FRAMES - 1, je Doppelschritt (2 * Gait.VILLAGER_STRIDE)
    /// alle acht Gehphasen - nach der Strecke, nicht nach der Uhr, damit die Füße nicht rutschen.
    /// </summary>
    private int VillagerWalkPhase(float walked) => Gait.WalkFrame(walked, Gait.VILLAGER_STRIDE, Gait.WALK_FRAMES);

    /// <summary>
    /// Das Werkzeug zur Arbeit: Hammer am Bau, Axt im Wald, Spitzhacke an Stein
    /// und Gold, Hacke auf dem Feld, Angel am Fischgrund, Sichel an Beeren und
    /// Schafen. Ohne Auftrag trägt der Dorfbewohner die Hacke.
    /// </summary>
    private Tool ToolFor(Unit unit)
    {
        if (unit.State == UnitState.Building)
            return Tool.Hammer;
        // Wer angreift, schlägt mit der Axt zu
        if (unit.State == UnitState.Attacking)
            return Tool.Axe;
        if (unit.Job is not { } job)
            return Tool.Hoe;
        return job.Resource switch
        {
            Resource.Wood => Tool.Axe,
            Resource.Stone or Resource.Gold => Tool.Pickaxe,
            _ => tileMap.GetTile(job.Source.X, job.Source.Y)?.Food switch
            {
                FoodSource.Farm => Tool.Hoe,
                FoodSource.Fish => Tool.Rod,
                _ => Tool.Sickle,
            },
        };
    }

    /// <summary>
    /// Winkel des Werkzeugs beim Arbeiten: langsam ausholen (70 % des Takts),
    /// schnell und beschleunigt zuschlagen (30 %) - so liest sich der Hieb.
    /// </summary>
    private static float SwingAngle(ToolStyle style, float t)
    {
        float phase = t * style.Rate % 1f;
        return phase < 0.7f
            ? MathHelper.SmoothStep(style.Strike, style.Raised, phase / 0.7f)
            : MathHelper.Lerp(style.Raised, style.Strike, MathF.Pow((phase - 0.7f) / 0.3f, 2f));
    }

    /// <summary>
    /// Zeichnet das Werkzeug, um die Faust gedreht. angle gilt für eine nach rechts
    /// blickende Figur; die Faust folgt der Figur mit Wippen, Neigen und Spiegeln.
    /// Gespiegelt liegt der Griff im Bild rechts - der Ursprung spiegelt mit.
    /// </summary>
    private void DrawTool(SpriteBatch spriteBatch, Tool tool, float angle, Texture2D figure, Vector2 feet,
                          int size, float stretch, float tilt, bool facingLeft)
    {
        var tex = _toolSprites[tool];
        var grip = _toolGrips[tool];
        float scale = (float)size / figure.Height;
        var fist = new Vector2((VillagerFist.X - 0.5f) * figure.Width * scale,
                               (VillagerFist.Y - 1f) * figure.Height * scale * stretch);
        if (facingLeft)
            fist.X = -fist.X;
        fist = Vector2.Transform(fist, Matrix.CreateRotationZ(facingLeft ? -tilt : tilt));

        float toolScale = size * ToolStyles[tool].Length / tex.Width;
        spriteBatch.Draw(tex, feet + fist, null, Color.White,
                         facingLeft ? -(angle + tilt) : angle + tilt,
                         facingLeft ? new Vector2(tex.Width - grip.X, grip.Y) : grip,
                         toolScale, facingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
    }

    /// <summary>
    /// Griffpunkt eines Werkzeugbilds: ein Zwölftel der Breite vom linken
    /// Stielende, in der Mitte der dort deckenden Pixel - die Werkzeuge liegen
    /// waagerecht, aber nicht jeder Stiel genau auf halber Höhe.
    /// </summary>
    private static Vector2 ToolGrip(Texture2D tex)
    {
        var pixels = new Color[tex.Width * tex.Height];
        tex.GetData(pixels);
        int column = tex.Width / 12, sum = 0, count = 0;
        for (int y = 0; y < tex.Height; y++)
        {
            if (pixels[y * tex.Width + column].A > 128)
            {
                sum += y;
                count++;
            }
        }
        return new Vector2(column, count > 0 ? (float)sum / count : tex.Height / 2f);
    }



    /// <summary>
    /// Nebel des Krieges für Spieler 0: nie Gesehenes unter ziehendem Nebel (Effects/Nebel,
    /// Nutzer 2026-12-13: „können wir den Teil als animierten Nebel darstellen?“; ohne den
    /// Shader schwarz wie früher), einmal Gesehenes abgedunkelt – dort zeigt die Karte den
    /// letzten bekannten Stand.
    /// Weiche, fließende Kante + abgerundete Ecken (Nutzer 2026-10-11): 1-Farb-
    /// Textur pro Kachel wird GPU-bilinear hochskaliert – die weiche Mischzone
    /// liegt dabei auf der Kachel selbst (nicht auf dem schwarzen Bereich).
    /// VERTRAG mit Effects/Nebel: Maske r = nie entdeckt, g = gerade nicht sichtbar (beide
    /// weichgezeichnet), Parameter MapTiles, Time = animationTime, Drift = Wind.Direction,
    /// Darken = FOG_DARKEN, NoiseTexture; danach ReleaseTextureUnits.
    /// </summary>
    private void DrawFog(SpriteBatch spriteBatch)
    {
        int tw = tileMap.Width, th = tileMap.Height;
        int mw = tw, mh = th;   // 1 Pixel pro Kachel – die Weichheit kommt aus
                                // der geglätteten Maske + dem linearen Sampler

        if (_fogMask == null || _fogMask.Width != mw || _fogMask.Height != mh)
        {
            _fogMask?.Dispose();
            _fogMask = new Texture2D(graphicsDevice, mw, mh);
            _fogMaskBuf = new Color[mw * mh];
        }

        // Masken: nie entdeckt (r) und gerade nicht sichtbar (g), je 0 oder 1 je Kachel.
        // Der Gauß-Weichzug rundet alle Kanten/Ecken, dadurch
        // ist kein hartes Rechteck mehr sichtbar (Nutzer 2026-10-11:
        // „Übergang fließender ins Schwarze, Ecken runder").
        BuildFogMaskBlur();
        bool drifting = _fogEffect != null;
        for (int i = 0; i < mw * mh; i++)
            _fogMaskBuf[i] = drifting
                ? new Color((int)(_fogBlur[i] * 255f + 0.5f), (int)(_fogDarkBlur[i] * 255f + 0.5f), 0, 255)
                // ohne Shader wie früher: 0 sichtbar, FOG_DARKEN bekannt, 1 nie entdeckt
                : new Color(0, 0, 0, (int)((FOG_DARKEN * _fogDarkBlur[i] + (1f - FOG_DARKEN) * _fogBlur[i]) * 255f));
        _fogMask.SetData(_fogMaskBuf);

        var mapRect = TileScreenRect(0, 0, tw, th);
        if (!mapRect.Intersects(screenBounds)) return;

        if (drifting)
        {
            // eigenes, weiches Rauschen: nur die groben Oktaven, keine feine Körnung
            _fogNoise ??= BuildNoiseTexture(graphicsDevice, finestCells: 16, seed: 4712, blur: 5);
            var p = _fogEffect.Parameters;
            p["MapTiles"]?.SetValue(new Vector2(tw, th));
            p["Time"]?.SetValue(animationTime);
            p["Drift"]?.SetValue(Wind.Direction);
            p["Darken"]?.SetValue(FOG_DARKEN);
            p["NoiseTexture"]?.SetValue(_fogNoise);
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend,
                              SamplerState.LinearClamp, null, null, _fogEffect);
            spriteBatch.Draw(_fogMask, mapRect, Color.White);
            spriteBatch.End();
            ReleaseTextureUnits();
            return;
        }

        // Eigener Batch mit linearem Sampler: so interpoliert die GPU über jede
        // Grenze hinweg → fließender Übergang + runde Ecken. (Eigene Begin/End,
        // dasselbe Muster wie DrawWheat/DrawGround; der Nebel ist semi-transparent
        // und deckt die darunter schon gezeichneten Karte+Einheiten ab.)
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                          SamplerState.LinearClamp, null, null, null);
        spriteBatch.Draw(_fogMask, mapRect, Color.White);
        spriteBatch.End();
    }

    /// <summary>So stark dunkelt der Nebel des Krieges bekanntes, gerade nicht sichtbares Land ab.</summary>
    internal const float FOG_DARKEN = 0.43f;

    /// <summary>
    /// Macht aus den harten pro-Kachel-Masken weiche, fließende Grenzen: _fogBlur = nie
    /// entdeckt (1) oder nicht, _fogDarkBlur = gerade nicht sichtbar (1, auch wo nie entdeckt)
    /// oder sichtbar (0). Ein separabler Gauß-Blauf (Kern 1,4,6,4,1, einmal waagrecht + einmal
    /// senkrecht) glättet jede Kante. So "fließt" der Nebel in die bekannte Fläche hinein und
    /// die Kachel-Ecken werden zu sanften Rundungen (Nutzer 2026-10-11).
    /// </summary>
    private void BuildFogMaskBlur()
    {
        int tw = tileMap.Width, th = tileMap.Height, n = tw * th;
        if (_fogRaw  == null || _fogRaw.Length   != n) _fogRaw  = new float[n];
        if (_fogBlur == null || _fogBlur.Length  != n) _fogBlur = new float[n];
        if (_fogTemp == null || _fogTemp.Length  != n) _fogTemp = new float[n];
        if (_fogDarkRaw == null || _fogDarkRaw.Length != n) _fogDarkRaw = new float[n];
        if (_fogDarkBlur == null || _fogDarkBlur.Length != n) _fogDarkBlur = new float[n];

        // 1) Quelle befragen
        for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                bool explored = tileMap.IsTileExplored(x, y, 0);
                _fogRaw[y * tw + x] = explored ? 0f : 1f;
                _fogDarkRaw[y * tw + x] = explored && tileMap.IsTileVisible(x, y, 0) ? 0f : 1f;
            }
        BlurFog(_fogRaw, _fogBlur);
        BlurFog(_fogDarkRaw, _fogDarkBlur);
    }

    /// <summary>Gauß 1,4,6,4,1 waagerecht und senkrecht von src nach dst (über _fogTemp).</summary>
    private void BlurFog(float[] src, float[] dst)
    {
        int tw = tileMap.Width, th = tileMap.Height;

        // 2) waagerechter Gauss-Pass (Kern 1,4,6,4,1, /16)  -> _fogTemp
        float[] w = { 1f, 4f, 6f, 4f, 1f };
        float inv = 1f / 16f;
        for (int y = 0; y < th; y++)
        {
            for (int x = 0; x < tw; x++)
            {
                float acc = 0f;
                for (int k = -2; k <= 2; k++)
                {
                    int xx = x + k;
                    if (xx < 0) xx = 0; else if (xx >= tw) xx = tw - 1;
                    acc += w[k + 2] * src[y * tw + xx];
                }
                _fogTemp[y * tw + x] = acc * inv;
            }
        }

        // 3) senkrechter Gauss-Pass auf _fogTemp -> _fogBlur
        for (int x = 0; x < tw; x++)
        {
            for (int y = 0; y < th; y++)
            {
                float acc = 0f;
                for (int k = -2; k <= 2; k++)
                {
                    int yy = y + k;
                    if (yy < 0) yy = 0; else if (yy >= th) yy = th - 1;
                    acc += w[k + 2] * _fogTemp[yy * tw + x];
                }
                dst[y * tw + x] = acc * inv;
            }
        }
    }

    private Texture2D _fogMask;
    private Color[]   _fogMaskBuf;
    private float[]   _fogBlur;
    private float[]   _fogRaw;
    private float[]   _fogTemp;
    private float[]   _fogDarkRaw;
    private float[]   _fogDarkBlur;

    private void DrawUI(SpriteBatch spriteBatch)
    {
        if (ScreenManager.Font == null) return;

        // Obere Leiste
        var topBarRect = new Rectangle(0, 0, screenBounds.Width, HUD_TOP_HEIGHT);
        DrawPanel(spriteBatch, topBarRect);
        spriteBatch.Draw(px, new Rectangle(0, HUD_TOP_HEIGHT - 2, screenBounds.Width, 2), new Color(52, 40, 24));

        // Angriffswarnung: die Leiste glüht rot, während _underAttackTimer
        // läuft — zuletzt getroffen zählt, kurz vor dem Ausklingen wird sie
        // schwächer („leichtes Blinken" statt Dauerrot).
        if (_underAttackTimer > 0f)
        {
            float t = Math.Min(1f, _underAttackTimer / (UNDER_ATTACK_FLASH_SECONDS * 0.9f));
            float fade = _underAttackTimer < 0.6f ? _underAttackTimer / 0.6f : 1f;
            float alpha = 0.30f * t * fade;
            float pulse = 0.5f + 0.5f * Math.Abs(MathF.Sin((float)_gameSeconds * 6f));
            float alphaByte = alpha * (0.45f + 0.55f * pulse) * 255f;
            spriteBatch.Draw(px, topBarRect,
                new Color(220, 40, 30, (int)Math.Clamp(alphaByte, 0f, 255f)));
        }

        // Ressourcen: je Rohstoff sein Symbol, senkrecht mittig in der Leiste, daneben der Vorrat;
        // ohne Bild das farbige Quadrat
        int startX = 10;
        int spacing = 6;
        int resourceWidth = 130;
        for (int i = 0; i < ResourceIcons.Length; i++)
        {
            (Resource res, _, Color fallback) = ResourceIcons[i];
            int x = startX + resourceWidth * i;
            var iconRect = new Rectangle(x, (HUD_TOP_HEIGHT - RESOURCE_ICON_SIZE) / 2, RESOURCE_ICON_SIZE, RESOURCE_ICON_SIZE);
            var tex = _resourceIconTex[i];
            if (tex != null)
            {
                float s = Math.Min(iconRect.Width / (float)tex.Width, iconRect.Height / (float)tex.Height);
                var dest = new Rectangle(
                    iconRect.X + (iconRect.Width - (int)(tex.Width * s)) / 2,
                    iconRect.Y + (iconRect.Height - (int)(tex.Height * s)) / 2,
                    (int)(tex.Width * s),
                    (int)(tex.Height * s));
                spriteBatch.Draw(tex, dest, Color.White);
            }
            else
            {
                spriteBatch.Draw(px, new Rectangle(iconRect.X + 7, iconRect.Y + 7, 12, 12), fallback);
            }
            var resText = player1.Resources[res].ToString();
            // Schriftvertikal mittel, um der höheren Leiste; die Werte stehen
            // neben dem Symbol
            float resTextY = (HUD_TOP_HEIGHT - ScreenManager.Font.LineSpacing) / 2f;
            spriteBatch.DrawString(ScreenManager.Font, resText, new Vector2(x + RESOURCE_ICON_SIZE + spacing, resTextY), Color.White);
        }


        // Bevölkerung und Zeitalter
        var popText = Lang.F("Bev. {0}/{1}", player1.PopulationCount, player1.PopulationLimit);
        var ageText = Lang.T(AgeRules.NameOf(player1.Ages.Current));
        var popSize = ScreenManager.Font.MeasureString(popText);
        var ageSize = ScreenManager.Font.MeasureString(ageText);
        var textX = screenBounds.Width - 10 - popSize.X - ageSize.X - 10;
        // Rot, sobald das Limit erreicht ist - dann steht die Produktion
        var popColor = player1.PopulationCount >= player1.PopulationLimit ? LimitColor : Color.White;
        float topTextY = (HUD_TOP_HEIGHT - ScreenManager.Font.LineSpacing) / 2f;
        spriteBatch.DrawString(ScreenManager.Font, popText, new Vector2(textX, topTextY), popColor);
        spriteBatch.DrawString(ScreenManager.Font, ageText, new Vector2(textX + popSize.X + 10, topTextY), Color.White);
        // Jahreszeit (JZ9) links neben Bevölkerung und Zeitalter
        DrawSeasonHud(spriteBatch, textX - 24, topTextY);

        // Mitte der oberen Leiste: Hinweis oder Ausbildung im Stadtzentrum
        string centerText = null;
        var centerColor = Color.White;
        var townCenter = TownCenterOf(0);
        if (hudMessageTimer > 0f)
        {
            centerText = hudMessage;
            centerColor = Color.Orange;
        }
        else if (player1.Ages.Target is { } ageTarget)
        {
            // Aufstieg im Stadtzentrum - die Ausbildung wartet so lange
            centerText = Lang.F("Aufstieg in die {0} {1} %", Lang.T(AgeRules.NameOf(ageTarget)), (int)(player1.Ages.Progress * 100));
            if (townCenter != null && townCenter.Training.Count > 0)
                centerText += "  " + Lang.F("(Dorfbewohner warten: {0})", townCenter.Training.Count);
        }
        else if (townCenter != null && townCenter.Training.Count > 0)
        {
            if (townCenter.Training.IsBlocked)
            {
                centerText = Lang.T("Bevölkerungslimit erreicht - Haus bauen mit H");
                centerColor = LimitColor;
            }
            else
            {
                centerText = Lang.F("Dorfbewohner {0} %", (int)(townCenter.Training.Progress * 100));
                if (townCenter.Training.Count > 1)
                    centerText += $"  (+{townCenter.Training.Count - 1})";
            }
        }
        if (centerText != null)
        {
            var centerSize = ScreenManager.Font.MeasureString(centerText);
            spriteBatch.DrawString(ScreenManager.Font, centerText,
                new Vector2((screenBounds.Width - centerSize.X) / 2f, topTextY), centerColor);
        }

        // Untere Leiste wie in der Spezifikation (Kommandoleiste) und im
        // Referenzbild docs/overview.jpg: Befehlstasten links, Einheiteninfo in
        // der Mitte, Minimap rechts. Klicks hier gelten nie der Karte (IsOverHud).
        int barY = screenBounds.Height - HUD_BOTTOM_HEIGHT;
        var bottomBarRect = new Rectangle(0, barY, screenBounds.Width, HUD_BOTTOM_HEIGHT);
        DrawPanel(spriteBatch, bottomBarRect);
        spriteBatch.Draw(px, new Rectangle(0, barY, screenBounds.Width, 2), PanelEdge[(int)AgeOf(0)]);

        // Die erhöhte Fläche hinter der Minimap, im Stoff der Leiste mit heller Kante
        var minimapPanel = MinimapPanel();
        DrawPanel(spriteBatch, minimapPanel);
        spriteBatch.Draw(px, new Rectangle(minimapPanel.X, minimapPanel.Y, minimapPanel.Width, 2), PanelEdge[(int)AgeOf(0)]);
        spriteBatch.Draw(px, new Rectangle(minimapPanel.X, minimapPanel.Y, 2, minimapPanel.Height), PanelEdge[(int)AgeOf(0)]);

        var minimapRect = MinimapRect();
        DrawMinimap(spriteBatch, minimapRect);

        // Quadratische Befehlstasten — dieselbe Wirkung wie Q / H / M / F / B / G / .
        LayoutButtons();
        var cursor = new Point(Mouse.GetState().X, Mouse.GetState().Y);
        foreach (var b in _buttons)
            DrawCommandButton(spriteBatch, b, cursor);

        // Einheiteninfo in der Mitte, zwischen Tasten und Minimap. Zeigt die
        // Maus auf eine Befehlstaste, steht hier ihr Name mit Kürzel und Kosten -
        // die Tasten selbst tragen nur Symbol und Buchstaben
        var hovered = _buttons.FirstOrDefault(b => b.Rect.Contains(cursor));
        var queueSlots = QueueSlots();
        int slotIndex = queueSlots.FindIndex(s => s.Rect.Contains(cursor));
        string infoLine;
        if (slotIndex >= 0)
        {
            // Zeiger auf einem Warteschlangen-Feld: was ein Klick dort tut
            var slot = queueSlots[slotIndex];
            infoLine = Lang.F("{0}: {1} in der Warteschlange", Lang.T(UnitName(slot.Unit, 0)), slot.Count)
                     + "   " + Lang.F("Klick bricht eine Ausbildung ab   Shift+Klick {0}   die Kosten kommen voll zurück", CANCEL_BATCH);
        }
        else if (hovered.Name != null)
            infoLine = (hovered.Label == hovered.Name ? Lang.T(hovered.Name) : $"{Lang.T(hovered.Name)} ({hovered.Label})")
                     + $": {hovered.LiveHint?.Invoke() ?? hovered.Hint}";
        else if (selectedBuilding != null && selectedUnits.Count == 0)
            infoLine = BuildingStatus(selectedBuilding);
        else if (selectedUnits.Count > 1)
            infoLine = Lang.F("{0} Einheiten ausgewählt", selectedUnits.Count);
        else if (selectedUnits.Count == 1)
        {
            var u = selectedUnits[0];
            infoLine = Lang.T(UnitName(u.Type, u.OwnerId)) + "  " + Lang.F("{0}/{1} LP", u.Health, u.MaxHealth)
                       + MonkStatus(u);
            if (u.Job != null)
                infoLine += "   " + Lang.F("Traglast {0}/{1} {2}", u.CarryingAmount, u.Job.Capacity, ResourceName(u.Job.Resource));
            if (u.BuildSite is { IsComplete: false } site)
                infoLine += "   " + Lang.F("baut {0} {1} %", Lang.T(site.Type), (int)(site.Construction.Progress * 100));
            if (u.Type == UnitType.TransportShip)
                infoLine += "   " + Lang.F("an Bord {0}/{1}   Linksklick auf Land: absetzen", u.Passengers.Count, AoE.Core.Entities.TransportShip.CAPACITY);
        }
        else if (placing != null)
        {
            var entry = BuildMenu.First(e => e.Type == placing.Value);
            infoLine = Lang.F("{0} setzen: Linksklick ({1})   Abbrechen: Rechtsklick", Lang.T(entry.Name), CostText(BuildingRules.CostOf(entry.Type)));
        }
        else
        {
            infoLine = Lang.T("Links: bewegen/sammeln/bauen   Rechts: auswählen   Ziehen: Karte   Buchstaben: Befehle links unten   A: Zeitalter   .: untätig");
        }
        // Im kleinsten Fenster ist der Platz schmaler als der Hilfetext - dann
        // bricht er an den Dreifach-Leerzeichen um, statt unter die Minimap zu laufen
        // Rechts neben der breitesten Tastenreihe: die letzte Taste liegt jetzt
        // in der zweiten Reihe, die erste kann breiter sein
        var (infoLeft, infoWidth) = InfoArea();
        var lines = WrapHudText(infoLine, infoWidth);
        // Dunkles Feld hinter dem Hilfetext: auf hellem Stein und Marmor bliebe weiße Schrift sonst kaum lesbar
        var infoField = new Rectangle(infoLeft - 10, barY + 10, (int)infoWidth + 20, HUD_BOTTOM_HEIGHT - 20);
        spriteBatch.Draw(px, infoField, new Color(0, 0, 0) * 0.45f);
        spriteBatch.Draw(px, new Rectangle(infoField.X, infoField.Bottom - 1, infoField.Width, 1), PanelEdge[(int)AgeOf(0)] * 0.6f);
        for (int i = 0; i < lines.Count; i++)
            spriteBatch.DrawString(ScreenManager.Font, lines[i],
                new Vector2(infoLeft, barY + 18 + i * ScreenManager.Font.LineSpacing), Color.White);

        // Warteschlange des ausgewählten Gebäudes unten im Feld: je Lauf gleicher Einheiten
        // ein Feld mit Symbol und Anzahl - ein Klick bricht ab
        foreach (var slot in queueSlots)
            DrawQueueSlot(spriteBatch, slot, cursor);
    }

    /// <summary>
    /// Zeichnet eine Leistenflaeche im Stoff des Zeitalters von Spieler 0. Fehlt das Bild,
    /// bleibt die Flaeche wie bisher einfarbig braun. Das kachelbare Bild wird in Kacheln
    /// von PANEL_TILE x PANEL_TILE Bildschirmpunkten ab der linken oberen Ecke gelegt; am
    /// rechten und unteren Rand wird die letzte Kachel abgeschnitten, nicht gestaucht.
    /// </summary>
    private void DrawPanel(SpriteBatch spriteBatch, Rectangle area)
    {
        var tex = _panelTex[(int)AgeOf(0)];
        if (tex == null)
        {
            spriteBatch.Draw(px, area, new Color(94, 76, 48));
            return;
        }
        for (var y = area.Top; y < area.Bottom; y += PANEL_TILE)
        {
            for (var x = area.Left; x < area.Right; x += PANEL_TILE)
            {
                var w = Math.Min(PANEL_TILE, area.Right - x);
                var h = Math.Min(PANEL_TILE, area.Bottom - y);
                var source = new Rectangle(0, 0, tex.Width * w / PANEL_TILE, tex.Height * h / PANEL_TILE);
                spriteBatch.Draw(tex, new Rectangle(x, y, w, h), source, Color.White);
            }
        }
    }

    /// <summary>
    /// Zerlegt einen Leistentext an seinen Dreifach-Leerzeichen in Zeilen von
    /// höchstens <paramref name="maxWidth"/> Pixeln. Ein einzelner zu langer
    /// Abschnitt bleibt eine eigene Zeile.
    /// </summary>
    private List<string> WrapHudText(string text, float maxWidth)
    {
        var lines = new List<string>();
        string line = "";
        foreach (var part in text.Split("   "))
        {
            string candidate = line.Length == 0 ? part : line + "   " + part;
            if (line.Length > 0 && ScreenManager.Font.MeasureString(candidate).X > maxWidth)
            {
                lines.Add(line);
                line = part;
            }
            else
            {
                line = candidate;
            }
        }
        if (line.Length > 0)
            lines.Add(line);
        return lines;
    }

    // Befehlstasten in der unteren Leiste: ein mal anlegen (LayoutButtons),
    // dann nur noch den Zustand zeichnen. Der goldene Rahmen folgt placing.
    private void LayoutButtons()
    {
        // Neu anlegen, wenn sich die Fensterhöhe geändert hat - sonst blieben
        // die Tasten nach dem Vergrößern an der alten Stelle über der Karte -
        // oder die Auswahl: die Bautasten gibt es nur, solange ein Dorfbewohner
        // ausgewählt ist. Q (Stadtzentrum) und „." brauchen keine Auswahl.
        // Ebenso beim Zeitalter: es schaltet Gebäude frei, und A (Aufstieg)
        // gibt es nur, solange ein nächstes Zeitalter folgt.
        bool builders = VillagerSelected();
        var age = player1.Ages.Current;
        // Die Auswahl-Filter-Tasten (eigene Reihe unten) hängen an den in der
        // Auswahl vertretenen Einheitenarten — die gehören zum Layout-Zustand
        var selectedTypes = selectedUnits.Select(u => u.Type).Distinct().ToList();
        // Die Formationstasten (Angriff/Verteidigung) hängen an der Zahl der
        // Soldaten in der Auswahl (wie der Aufstellungs-Marsch in IssueCommand:
        // alles außer Dorfbewohnern und Schiffen) — zwei zeigen die Tasten, einer nicht
        int armyCount = selectedUnits.Count(u => u.OwnerId == 0 && !u.IsShip && !(u.Core is CoreVillager));
        if (_buttons.Count > 0 && _buttonsLayoutHeight == screenBounds.Height
            && _buttonsLayoutBuilders == builders && _buttonsLayoutAge == age
            && _buttonsLayoutBuilding == selectedBuilding
            && _buttonsLayoutTechs == player1.Techs.Version
            && _buttonsLayoutSelectionTypes.SequenceEqual(selectedTypes)
            && _buttonsLayoutArmy == armyCount)
            return;
        _buttons.Clear();
        _buttonsLayoutHeight = screenBounds.Height;
        _buttonsLayoutBuilders = builders;
        _buttonsLayoutAge = age;
        _buttonsLayoutBuilding = selectedBuilding;
        _buttonsLayoutTechs = player1.Techs.Version;
        _buttonsLayoutSelectionTypes = selectedTypes;
        _buttonsLayoutArmy = armyCount;
        int size = 60, gap = 6;
        int x = 10, y = screenBounds.Height - HUD_BOTTOM_HEIGHT + 14;
        // Q (Dorfbewohner) und A (Zeitalter) gibt es nur mit ausgewähltem
        // eigenem Stadtzentrum
        // Ausbildungstasten: ist ein fertiges eigenes Gebäude ausgewählt,
        // bekommt es seine Einheiten aus Products (ab deren Zeitalter); die
        // Taste Q heißt je Gebäude etwas anderes
        if (selectedBuilding is { OwnerId: 0, IsComplete: true } building)
        {
            foreach (var entry in Products.Where(p => p.Building == building.Core.BuildingType && p.From <= age))
            {
                // Rechtsklick nimmt die zuletzt eingereihte dieser Art wieder heraus
                var b = building;
                AddButton(ref x, size, gap, y, entry.Key.ToString(),
                          UnitName(entry.Unit, 0),
                          Lang.F("{0}, {1} s   Rechtsklick bricht eine Ausbildung ab", CostText(entry.Cost),
                              (int)MathF.Round(entry.Seconds / TechEffects.TrainingFactor(
                                  player1.Techs, entry.Building))),
                          null, () => Train(b, entry.Unit),
                          n => CancelTraining(b, entry.Unit, n));
            }
            // Forschungen (P2): je Forschung des Gebäudes, die der Spieler in
            // seinem Zeitalter starten darf, eine Taste mit Kosten, Dauer und Wirkung
            foreach (var (tech, key) in Researches.Where(r => TechRules.BuildingOf(r.Tech) == building.Core.BuildingType
                                                             && player1.Techs.CanStart(r.Tech, age)))
            {
                var b = building;
                AddButton(ref x, size, gap, y, key.ToString(),
                          TechRules.NameOf(tech),
                          $"{CostText(TechRules.CostOf(tech))}, {(int)TechRules.SecondsOf(tech)} s   {Lang.T(TechRules.EffectOf(tech))}",
                          () => Research(b, tech));
            }
            // Markt (F8): je Gut oben die Kaufen-, direkt darunter die Verkaufen-Taste
            if (building.Core.BuildingType == BuildingType.Market)
            {
                int xSell = x;
                foreach (var (good, buyKey, sellKey) in MarketKeys)
                {
                    AddMarketButton(ref x, size, gap, y, building, good, true, buyKey);
                    AddMarketButton(ref xSell, size, gap, y + size + gap, building, good, false, sellKey);
                }
            }
        }
        // A (Zeitalter) gibt es nur mit ausgewähltem eigenem Stadtzentrum und
        // solange ein nächstes Zeitalter folgt
        if (SelectedOwnTownCenter() != null && AgeRules.Next(age) is { } next)
            AddButton(ref x, size, gap, y, "A", "Zeitalter",
                      $"{Lang.T(AgeRules.NameOf(next))}, {CostText(AgeRules.CostOf(next))}", AdvanceAge);
        if (builders)
        {
            // Erste Tastenreihe: nur die Einträge mit Row 0
            foreach (var e in BuildMenu.Where(e => e.Row == 0 && AgeRules.IsUnlocked(e.Type, age)))
                AddButton(ref x, size, gap, y, e.Key.ToString().ToUpperInvariant(),
                          e.Name, CostText(BuildingRules.CostOf(e.Type)), e.Type,
                          () => TogglePlacing(e.Type));
        }
        AddButton(ref x, size, gap, y, ".", "Untätig", Lang.T("nächster untätiger Dorfbewohner"),
                  SelectNextIdleVillager);
        // Zweite Reihe: nur wenn builders, direkt unter der ersten, links bündig
        if (builders)
        {
            int x2 = 10;
            int y2 = y + size + gap;
            foreach (var e in BuildMenu.Where(e => e.Row == 1 && AgeRules.IsUnlocked(e.Type, age)))
                AddButton(ref x2, size, gap, y2, e.Key.ToString().ToUpperInvariant(),
                          e.Name, CostText(BuildingRules.CostOf(e.Type)), e.Type,
                          () => TogglePlacing(e.Type));
        }

        // Auswahl-Filter-Tasten: die Auswahl mischt zwei oder mehr Einheitenarten,
        // dann liegt unter den Befehlstasten eine eigene Reihe mit einer Taste je
        // Art (Dorfbewohner, Miliz, Bogenschütze, ...). Der Klick wählt aus der
        // aktuellen Auswahl nur diese Art (SelectOnlyType); die übrigen Einheiten
        // bleiben auf der Karte, nur ihre Auswahl hebt sich auf.
        //
        // Formationstasten: sind zwei oder mehr Soldaten ausgewählt, stehen in
        // derselben untersten Reihe — rechts neben den Filtertasten, mit etwas
        // Abstand — die Tasten der Aufstellungen (Angriff, Verteidigung). Der Klick
        // wählt die Aufstellung des nächsten Aufstellungs-Marsches
        // (SetSelectedFormation); die gewählte Taste ist gold markiert
        // (DrawCommandButton, _selectedFormation). Eine eigene vierte Reihe gibt es
        // nicht: die Leiste hat nur drei, die Filterreihe läge sonst auf der
        // zweiten Bautastenreihe, sobald Dorfbewohner mit in der Auswahl sind.
        int xBottom = 10;
        int yBottom = screenBounds.Height - 6 - size;   // unterste Reihe, 6 px über dem Fensterboden
        if (selectedTypes.Count >= 2)
        {
            for (int i = 0; i < selectedTypes.Count && i < FilterKeys.Length; i++)
            {
                var t = selectedTypes.OrderBy(t => (int)t).ElementAt(i);
                string name = UnitName(t, 0);
                string key = FilterKeys[i].ToString().Replace("D", "");
                AddButton(ref xBottom, size, gap, yBottom, key, name,
                          Lang.F("wählt in der Auswahl nur: {0}", Lang.T(name)),
                          null, () => SelectOnlyType(t), hotkey: key);
            }
            xBottom += 2 * gap;   // sichtbare Lücke zwischen Filter- und Formationstasten
        }
        if (armyCount >= 2)
        {
            AddButton(ref xBottom, size, gap, yBottom, "Angriff", "Angriff",
                      Lang.T("Nahkämpfer vorn, Schützen dahinter — gilt für den nächsten Marsch"),
                      null, () => SetSelectedFormation(AoE.Core.Ai.FormationLayout.Angriff),
                      null, AoE.Core.Ai.FormationLayout.Angriff);
            AddButton(ref xBottom, size, gap, yBottom, "Verteidigung", "Verteidigung",
                      Lang.T("Schusslinie vorn, Schild dahinter — gilt für den nächsten Marsch"),
                      null, () => SetSelectedFormation(AoE.Core.Ai.FormationLayout.Verteidigung),
                      null, AoE.Core.Ai.FormationLayout.Verteidigung);
        }
    }

    private static readonly Keys[] FilterKeys =
    {
        Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5,
        Keys.D6, Keys.D7, Keys.D8, Keys.D9, Keys.D0,
    };

    private void AddButton(ref int x, int size, int gap, int y, string label, string name,
                           string hint, Action action, string? hotkey = null)
    {
        AddButton(ref x, size, gap, y, label, name, hint, null, action, hotkey: hotkey);
    }

    private void AddButton(ref int x, int size, int gap, int y, string label, string name,
                           string hint, BuildingType? type, Action action, Action<int> rightAction = null,
                           AoE.Core.Ai.FormationLayout? formation = null, string? hotkey = null)
    {
        // Mit Symbol quadratisch - Name und Kosten nennt die Leiste beim Zeigen.
        // Ohne Symbol (Datei fehlt, tools/spielablauf) so breit wie der Name:
        // „Bergbaulager" ist breiter als eine quadratische Taste
        // Das Symbol zuerst nach dem Namen holen: dieselbe Taste Q heißt je
        // Gebäude etwas anderes (Dorfbewohner, Miliz, Bogenschütze, Späher);
        // nur wenn es dort keins gibt, nach der Taste
        if (!_nameIcons.TryGetValue(name, out var icon))
            _buttonIcons.TryGetValue(label, out icon);
        int width = icon != null
            ? size
            : Math.Max(size, (int)(ScreenManager?.Font?.MeasureString(Lang.T(name)).X ?? 0f) + 8);
        _buttons.Add(new CommandButton
        {
            Rect = new Rectangle(x, y, width, size),
            Label = label, Name = name, Hint = hint, Hotkey = hotkey,
            Type = type, Action = action, RightAction = rightAction, Icon = icon,
            Formation = formation,
        });
        x += width + gap;
    }

    /// <summary>
    /// Eine Markttaste (F8) für das Gut <paramref name="good"/>: kaufen oder verkaufen. Ein Klick
    /// handelt ein Los, Shift+Klick TRADE_BATCH (BatchAction); der Hinweis nennt den Kurs, wie
    /// er gerade steht (LiveHint). Symbol ist das Rohstoffsymbol der oberen Leiste.
    /// </summary>
    private void AddMarketButton(ref int x, int size, int gap, int y, Data.Building market,
                                 Resource good, bool buy, Keys key)
    {
        // Der Name bleibt deutsch (Kennung wie bei allen Tasten), übersetzt wird beim Zeichnen
        string name = $"{ResourceNameDe(good)} {(buy ? "kaufen" : "verkaufen")}";
        var icon = ResourceIconOf(good);
        int width = icon != null
            ? size
            : Math.Max(size, (int)(ScreenManager?.Font?.MeasureString(Lang.T(name)).X ?? 0f) + 8);
        Action<int> trade = lots => TradeAtMarket(market, good, buy, lots);
        _buttons.Add(new CommandButton
        {
            Rect = new Rectangle(x, y, width, size),
            Label = key.ToString(), Name = name, Hint = "",
            LiveHint = () => MarketHint(good, buy),
            Action = () => trade(1), BatchAction = trade,
            Icon = icon, IconOnDark = true, TradeArrow = buy ? 1 : -1,
        });
        x += width + gap;
    }

    /// <summary>Hinweis einer Markttaste (F8) mit dem gerade gültigen Preis eines Loses.</summary>
    private string MarketHint(Resource good, bool buy)
    {
        var m = tileMap.Market;
        int batch = TRADE_BATCH * MarketPrices.LOT;
        return buy
            ? Lang.F("100 {0} für {1} Gold   Shift: {2}   jeder Kauf macht {0} teurer", ResourceName(good), m.BuyCost(good), batch)
            : Lang.F("100 {0} für {1} Gold   Shift: {2}   jeder Verkauf macht {0} billiger", ResourceName(good), m.SellGain(good), batch);
    }

    /// <summary>Das Rohstoffsymbol der oberen Leiste, oder null, wenn das Bild fehlt.</summary>
    private Texture2D ResourceIconOf(Resource resource)
    {
        int i = Array.FindIndex(ResourceIcons, e => e.Res == resource);
        return i >= 0 ? _resourceIconTex[i] : null;
    }

    /// <summary>
    /// Pfeil unten rechts auf einer Markttaste (F8): grün nach oben fürs Kaufen, rot nach unten
    /// fürs Verkaufen - ein Dreieck aus waagrechten Linien auf einem Schaft, schwarz umrandet.
    /// </summary>
    private void DrawTradeArrow(SpriteBatch sb, Rectangle r, bool up)
    {
        int h = Math.Max(5, r.Height / 7);          // Höhe der Spitze, bei 60 px Taste 8
        int stem = Math.Max(3, h * 3 / 4);          // Höhe des Schafts
        int stemW = Math.Max(3, h * 3 / 4);
        int right = r.Right - 5, bottom = r.Bottom - 5;
        int cx = right - h;                         // Mitte des Pfeils
        int top = bottom - h - stem;
        var fill = up ? new Color(96, 226, 96) : new Color(238, 84, 64);
        void Shape(int dx, int dy, Color c)
        {
            for (int i = 0; i < h; i++)
            {
                int half = up ? i : h - 1 - i;
                int rowY = up ? top + i : top + stem + i;
                sb.Draw(px, new Rectangle(cx - half + dx, rowY + dy, 2 * half + 1, 1), c);
            }
            int stemY = up ? top + h : top;
            sb.Draw(px, new Rectangle(cx - stemW / 2 + dx, stemY + dy, stemW, stem), c);
        }
        foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
            Shape(dx, dy, Color.Black);
        Shape(0, 0, fill);
    }

    private void DrawCommandButton(SpriteBatch sb, CommandButton b, Point cursor)
    {
        var r = b.Rect;
        bool active = b.Type.HasValue && placing == b.Type.Value
            || b.Formation.HasValue && b.Formation.Value == _selectedFormation;
        bool hover = r.Contains(cursor);
        bool pressed = hover && Mouse.GetState().LeftButton == ButtonState.Pressed;
        sb.Draw(px, new Rectangle(r.Left - 1, r.Top - 1, r.Width + 2, r.Height + 2),
                active ? new Color(120, 92, 40) : new Color(38, 28, 16));
        var face = active
            ? new Color(150, 118, 55)
            : pressed ? new Color(96, 76, 46)
            : hover   ? new Color(140, 116, 76)
                      : new Color(118, 94, 58);
        sb.Draw(px, r, face);
        if (b.Icon != null)
        {
            // Symbol bis auf einen schmalen Rand; beim Zeigen heller, gedrückt dunkler
            var inner = new Rectangle(r.Left + 3, r.Top + 3, r.Width - 6, r.Height - 6);
            var tint = pressed ? new Color(170, 170, 170)
                     : hover || active ? Color.White
                                       : new Color(222, 222, 222);
            if (b.IconOnDark)
            {
                // Rohstoffsymbol (F8): dunkles Feld wie bei den gemalten Symbolen, das Bild darin
                // mittig mit seinem Seitenverhältnis, nicht auf das Quadrat gestreckt
                sb.Draw(px, inner, new Color(46, 32, 22));
                float scale = Math.Min(inner.Width / (float)b.Icon.Width, inner.Height / (float)b.Icon.Height) * 0.84f;
                int w = (int)(b.Icon.Width * scale), h = (int)(b.Icon.Height * scale);
                sb.Draw(b.Icon, new Rectangle(inner.Center.X - w / 2, inner.Center.Y - h / 2, w, h), tint);
            }
            else
                sb.Draw(b.Icon, inner, tint);
            // Tastenbuchstabe oben links, mit Schatten lesbar auf dem Bild. Die
            // Formationstasten haben kein Kürzel: ihr Name läge quer über der oberen
            // Reihe des Symbols (wer vorn steht) und ragte in die Nachbartaste — er
            // steht beim Zeigen in der Leiste, die gewählte Taste trägt den Goldrahmen
            if (!string.IsNullOrEmpty(b.Hotkey) || !b.Formation.HasValue)
            {
                var at = new Vector2(r.Left + 5, r.Top + 2);
                string key = b.Hotkey ?? ButtonLabel(b);
                sb.DrawString(ScreenManager.Font, key, at + new Vector2(1, 1), Color.Black);
                sb.DrawString(ScreenManager.Font, key, at, active ? new Color(255, 228, 120) : Color.White);
            }
            if (b.TradeArrow != 0)
                DrawTradeArrow(sb, r, b.TradeArrow > 0);
            if (active)
            {
                // Setzmodus: goldener Rahmen um die Taste
                var gold = new Color(255, 215, 0);
                sb.Draw(px, new Rectangle(r.Left, r.Top, r.Width, 2), gold);
                sb.Draw(px, new Rectangle(r.Left, r.Bottom - 2, r.Width, 2), gold);
                sb.Draw(px, new Rectangle(r.Left, r.Top, 2, r.Height), gold);
                sb.Draw(px, new Rectangle(r.Right - 2, r.Top, 2, r.Height), gold);
            }
            return;
        }
        if (!string.IsNullOrEmpty(b.Hotkey))
        {
            var at = new Vector2(r.Left + 5, r.Top + 2);
            sb.DrawString(ScreenManager.Font, b.Hotkey, at + new Vector2(1, 1), Color.Black);
            sb.DrawString(ScreenManager.Font, b.Hotkey, at, active ? new Color(255, 228, 120) : Color.White);
        }
        else
        {
            string label = ButtonLabel(b);
            var labelSize = ScreenManager.Font.MeasureString(label);
            sb.DrawString(ScreenManager.Font, label,
                new Vector2(r.Left + (r.Width - labelSize.X) / 2f, r.Top + 4),
                active ? new Color(255, 228, 120) : Color.White);
        }
        // Unterkante des Namens auf die Unterkante der Taste - mit festen
        // 13 px ragte die gut 20 px hohe Schrift unten hinaus
        string shownName = Lang.T(b.Name);
        var nameSize = ScreenManager.Font.MeasureString(shownName);
        sb.DrawString(ScreenManager.Font, shownName,
            new Vector2(r.Left + (r.Width - nameSize.X) / 2f, r.Bottom - nameSize.Y),
            active ? new Color(240, 210, 140) : new Color(214, 200, 170));
        if (active)
        {
            // gewählte Formation: goldener Rahmen um die Taste (wie im Setzmodus,
            // nur hier ohne Symbol)
            var gold = new Color(255, 215, 0);
            sb.Draw(px, new Rectangle(r.Left, r.Top, r.Width, 2), gold);
            sb.Draw(px, new Rectangle(r.Left, r.Bottom - 2, r.Width, 2), gold);
            sb.Draw(px, new Rectangle(r.Left, r.Top, 2, r.Height), gold);
            sb.Draw(px, new Rectangle(r.Right - 2, r.Top, 2, r.Height), gold);
        }
    }

    /// <summary>
    /// Klicks auf die Leiste — einmal beim Loslassen, kein Drag. Ein Warteschlangen-Feld
    /// bricht eine Ausbildung seines Laufs ab, mit <paramref name="shift"/> CANCEL_BATCH.
    /// </summary>
    private void HandleHudButtons(Point cursor, bool shift = false)
    {
        if (CancelAtQueueSlot(cursor, shift))
            return;
        foreach (var b in _buttons)
            if (b.Rect.Contains(cursor))
            {
                // Markttasten (F8) handeln mit Shift TRADE_BATCH Lose
                if (b.BatchAction != null)
                    b.BatchAction(shift ? TRADE_BATCH : 1);
                else
                    b.Action();
                return;
            }
        if (_minimapRect != Rectangle.Empty && _minimapRect.Contains(cursor))
            CenterCameraOnMinimapPoint(cursor);
    }

    /// <summary>
    /// Rechtsklick auf die Leiste, beim Loslassen. VERTRAG: auf einem Warteschlangen-Feld wie
    /// der Linksklick (CancelAtQueueSlot); sonst auf einer Taste mit RightAction deren Aufruf
    /// mit 1, mit <paramref name="shift"/> CANCEL_BATCH (die Ausbildungstasten brechen so ab);
    /// anderswo nichts - auch keine Auswahl.
    /// </summary>
    private void HandleHudRightClick(Point cursor, bool shift)
    {
        if (CancelAtQueueSlot(cursor, shift))
            return;
        foreach (var b in _buttons)
            if (b.Rect.Contains(cursor))
            {
                b.RightAction?.Invoke(shift ? CANCEL_BATCH : 1);
                return;
            }
    }

    /// <summary>
    /// Liegt <paramref name="cursor"/> auf einem Warteschlangen-Feld (QueueSlots), bricht
    /// CancelTraining im ausgewählten Gebäude eine Einheit des Felds ab, mit
    /// <paramref name="shift"/> CANCEL_BATCH - von hinten, nur innerhalb des Laufs. Rückgabe:
    /// ob ein Feld getroffen war (auch wenn nichts mehr abzubrechen war).
    /// </summary>
    private bool CancelAtQueueSlot(Point cursor, bool shift)
    {
        foreach (var slot in QueueSlots())
        {
            if (!slot.Rect.Contains(cursor))
                continue;
            CancelTraining(selectedBuilding, slot.Unit, shift ? CANCEL_BATCH : 1, slot.First, slot.Last);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Das dunkle Infofeld der unteren Leiste zwischen Befehlstasten und Minimap: linke Kante
    /// des Texts und seine Breite. Rechts neben der breitesten Tastenreihe (24 px Abstand, ohne
    /// Tasten ab x = 10), bis 24 px vor der Minimap.
    /// </summary>
    private (int Left, float Width) InfoArea()
    {
        int left = (_buttons.Count > 0 ? _buttons.Max(b => b.Rect.Right) : 10) + 24;
        return (left, MinimapRect().Left - 24 - left);
    }

    /// <summary>
    /// Die Felder der Warteschlange in der Leiste - Klick oder Rechtsklick bricht ab
    /// (HandleHudButtons, HandleHudRightClick).
    /// VERTRAG:
    /// - Leer, außer ein fertiges eigenes Gebäude ist ausgewählt (selectedBuilding mit
    ///   OwnerId 0, IsComplete) und Training.Count &gt; 0.
    /// - Je Lauf gleicher Einheiten in Training.Units (die gerade ausgebildete zuerst) ein
    ///   Feld, in derselben Reihenfolge, mit Unit und den Stellen First bis Last.
    /// - Die Felder sind quadratisch, QUEUE_SLOT_SIZE groß mit QUEUE_SLOT_GAP Abstand,
    ///   schmaler, wenn sie sonst nicht in die Breite des Infofelds (InfoArea) passen
    ///   (mindestens 16); sie beginnen an dessen linker Kante, ihre Unterkante liegt 18 px
    ///   über dem Fensterboden - unten im dunklen Feld, unter dem Statustext.
    /// </summary>
    private List<QueueSlot> QueueSlots()
    {
        var slots = new List<QueueSlot>();
        if (selectedBuilding is not { OwnerId: 0, IsComplete: true } b || b.Training.Count == 0)
            return slots;

        // Läufe gleicher Einheiten: [Dorfbewohner x 12] ist ein Feld
        var units = b.Training.Units;
        var runs = new List<(UnitType Unit, int First, int Last)>();
        for (int i = 0; i < units.Count; i++)
        {
            if (runs.Count > 0 && runs[^1].Unit == units[i])
                runs[^1] = (units[i], runs[^1].First, i);
            else
                runs.Add((units[i], i, i));
        }

        // Passen sie nicht nebeneinander ins Infofeld, werden sie schmaler
        var (left, width) = InfoArea();
        int size = Math.Max(16, Math.Min(QUEUE_SLOT_SIZE, (int)((width + QUEUE_SLOT_GAP) / runs.Count) - QUEUE_SLOT_GAP));
        int y = screenBounds.Height - 18 - size;
        for (int i = 0; i < runs.Count; i++)
            slots.Add(new QueueSlot(new Rectangle(left + i * (size + QUEUE_SLOT_GAP), y, size, size),
                                    runs[i].Unit, runs[i].First, runs[i].Last));
        return slots;
    }

    /// <summary>
    /// Zeichnet ein Warteschlangen-Feld: Rahmen und Fläche wie eine Befehlstaste (beim Zeigen
    /// heller), das Symbol der Einheit (ohne Symbol die ersten drei Buchstaben ihres Namens),
    /// oben rechts die Anzahl, wenn es mehr als eine ist, und im Feld der gerade ausgebildeten
    /// (First 0) unten ein Fortschrittsbalken - rot, solange die Ausbildung auf Platz wartet.
    /// Beim Zeigen zusätzlich ein heller Rahmen, 2 px.
    /// </summary>
    private void DrawQueueSlot(SpriteBatch sb, QueueSlot slot, Point cursor)
    {
        var r = slot.Rect;
        bool hover = r.Contains(cursor);
        sb.Draw(px, new Rectangle(r.Left - 1, r.Top - 1, r.Width + 2, r.Height + 2), new Color(38, 28, 16));
        sb.Draw(px, r, hover ? new Color(140, 116, 76) : new Color(118, 94, 58));
        var font = ScreenManager.Font;
        string name = UnitName(slot.Unit, 0);
        if (_nameIcons.TryGetValue(name, out var icon))
        {
            sb.Draw(icon, new Rectangle(r.Left + 2, r.Top + 2, r.Width - 4, r.Height - 4),
                    hover ? Color.White : new Color(222, 222, 222));
        }
        else
        {
            string shown = Lang.T(name);
            string kurz = shown.Length > 3 ? shown[..3] : shown;
            var kurzSize = font.MeasureString(kurz);
            sb.DrawString(font, kurz, new Vector2(r.Left + (r.Width - kurzSize.X) / 2f, r.Top + (r.Height - kurzSize.Y) / 2f),
                          new Color(214, 200, 170));
        }

        // Anzahl oben rechts, mit Schatten lesbar auf dem Bild
        if (slot.Count > 1)
        {
            string text = slot.Count.ToString();
            var at = new Vector2(r.Right - 4 - font.MeasureString(text).X, r.Top + 1);
            sb.DrawString(font, text, at + new Vector2(1, 1), Color.Black);
            sb.DrawString(font, text, at, Color.White);
        }

        // Die gerade ausgebildete: Fortschritt als Balken am unteren Rand
        if (slot.First == 0 && selectedBuilding is { } b)
        {
            var bar = new Rectangle(r.Left + 3, r.Bottom - 7, r.Width - 6, 4);
            sb.Draw(px, bar, Color.Black * 0.65f);
            sb.Draw(px, new Rectangle(bar.X, bar.Y, (int)(bar.Width * MathHelper.Clamp(b.Training.Progress, 0f, 1f)), bar.Height),
                    b.Training.IsBlocked ? LimitColor : new Color(96, 220, 96));
        }

        // Beim Zeigen ein heller Rahmen - das Symbol füllt das Feld fast ganz, eine hellere
        // Fläche allein sähe man kaum
        if (hover)
        {
            var hell = new Color(255, 228, 120);
            sb.Draw(px, new Rectangle(r.Left, r.Top, r.Width, 2), hell);
            sb.Draw(px, new Rectangle(r.Left, r.Bottom - 2, r.Width, 2), hell);
            sb.Draw(px, new Rectangle(r.Left, r.Top, 2, r.Height), hell);
            sb.Draw(px, new Rectangle(r.Right - 2, r.Top, 2, r.Height), hell);
        }
    }

    // --- Minimap (C6) -----------------------------------------------------------
    // Dieselbe Ansicht wie die Spielkarte - Draufsicht, Norden oben: der
    // Kartenpunkt (x, y) in Kacheln liegt im Feld r bei
    //     px = r.Left + x * r.Width / mapW ,  py = r.Top + y * r.Height / mapH
    // Oben links die Ecke (0, 0), unten rechts (mapW, mapH).

    /// <summary>
    /// Feld der Minimap rechts unten: MINIMAP_SIZE Pixel bei jeder Kartengröße,
    /// unten bündig in der Leiste und nach oben über sie hinaus - 80 % größer als
    /// die frühere, die in die 200-px-Leiste passen musste. Je Kachel sind das
    /// Bruchteile von Pixeln; DrawMinimap setzt jede Kachel aus ihren Eckpunkten
    /// zusammen, lückenlos. MinimapPanel ist die Fläche dahinter.
    /// </summary>
    private Rectangle MinimapRect()
    {
        int mapMax = Math.Max(tileMap.Width, tileMap.Height);
        int w = MINIMAP_SIZE * tileMap.Width / mapMax, h = MINIMAP_SIZE * tileMap.Height / mapMax;
        return new Rectangle(screenBounds.Width - w - 12, screenBounds.Height - MINIMAP_MARGIN - h, w, h);
    }

    /// <summary>
    /// Die erhöhte Fläche hinter der Minimap bis zum Fensterrand: sieht aus wie die
    /// Leiste und zählt für Klicks zu ihr (IsOverHud), auch wo sie über die Leiste
    /// hinausragt.
    /// </summary>
    private Rectangle MinimapPanel()
    {
        var r = MinimapRect();
        int rand = MINIMAP_MARGIN + 6;
        return new Rectangle(r.Left - rand, r.Top - rand, screenBounds.Width - r.Left + rand,
                             screenBounds.Height - r.Top + rand);
    }

    /// <summary>Kartenpunkt (Kacheln) → Bildschirmkoordinaten innerhalb der Minimap.</summary>
    private Vector2 MinimapPoint(float x, float y, Rectangle r)
        => new Vector2(r.Left + x * r.Width / tileMap.Width,
                       r.Top + y * r.Height / tileMap.Height);

    /// <summary>
    /// Klick in die Minimap: die Kamera mittig über den angeklickten Kartenpunkt.
    /// Umkehrung von MinimapPoint.
    /// </summary>
    private void CenterCameraOnMinimapPoint(Point cursor)
    {
        var r = _minimapRect;
        float gx = MathHelper.Clamp((cursor.X - r.Left) * (float)tileMap.Width / r.Width, 0f, tileMap.Width);
        float gy = MathHelper.Clamp((cursor.Y - r.Top) * (float)tileMap.Height / r.Height, 0f, tileMap.Height);
        var world = new Vector2(gx, gy) * tileMap.TileSize;
        cameraPosition = new Vector2(screenBounds.Width / (2f * cameraZoom),
                                     screenBounds.Height / (2f * cameraZoom)) - world;
        ClampCamera();
    }

    /// <summary>
    /// Zeichnet die Minimap: dunkler Grund, erkundetes Gelände, eigene Einheiten
    /// weiß, fremde rot (nur in Sicht), Kameraausschnitt als weißer Rahmen.
    /// </summary>
    private void DrawMinimap(SpriteBatch sb, Rectangle r)
    {
        sb.Draw(px, new Rectangle(r.Left - 2, r.Top - 2, r.Width + 4, r.Height + 4),
                new Color(30, 22, 12));
        sb.Draw(px, r, new Color(12, 12, 12));

        int mapW = tileMap.Width, mapH = tileMap.Height;
        var look = CurrentSeasonLook;
        for (int y = 0; y < mapH; y++)
        {
            for (int x = 0; x < mapW; x++)
            {
                if (!tileMap.IsTileExplored(x, y, 0))
                    continue;
                var tile = tileMap.GetTile(x, y);
                Color c = string.IsNullOrEmpty(tile.Building) ? IsoCol[(int)tile.Type] : IsoBuilding;
                if (tile.Food == FoodSource.Sheep && tile.ResourceAmount > 0)
                    c = IsoSheep;
                else if (tile.Farm && tile.ResourceAmount > 0)
                    c = IsoFarm;
                c = SeasonMinimapColour(c, tile, x, y, look);
                if (!tileMap.IsTileVisible(x, y, 0))
                    c = new Color(c.R * 96 / 255, c.G * 96 / 255, c.B * 96 / 255);
                // Aus den Eckpunkten der Kachel - schließt lückenlos an die Nachbarn an
                var a = MinimapPoint(x, y, r);
                var b = MinimapPoint(x + 1, y + 1, r);
                sb.Draw(px, new Rectangle((int)a.X, (int)a.Y, (int)b.X - (int)a.X, (int)b.Y - (int)a.Y), c);
            }
        }

        // Einheiten - Position ist die Mitte der Figur in Weltpixeln. Fremde
        // nur in Sicht, sonst verriete die Minimap, was der Nebel verbirgt.
        // Im Test-Modus (--test) gibt es keinen Nebel: alle Einheiten zählen.
        float ts = tileMap.TileSize;
        foreach (var u in units)
        {
            float ux = u.Position.X / ts, uy = u.Position.Y / ts;
            if (u.OwnerId != 0 && !Data.TileMap.TestNoFog
                && !tileMap.IsTileVisible((int)ux, (int)uy, 0))
                continue;
            var p = MinimapPoint(ux, uy, r);
            sb.Draw(px, new Rectangle((int)p.X - 1, (int)p.Y - 1, 3, 3),
                    u.OwnerId == 0 ? Color.White : new Color(235, 70, 60));
        }

        // Reliquien am Boden (F16)
        DrawMinimapRelics(sb, r);
        // Angriffsorte (AM1): über Gelände und Einheiten, unter dem Kameraausschnitt
        DrawAttackAlerts(sb, r);

        // Kameraausschnitt: der Kartenbereich zwischen den beiden Leisten
        float gx0 = MathHelper.Clamp(-cameraPosition.X / ts, 0f, mapW);
        float gx1 = MathHelper.Clamp((-cameraPosition.X + screenBounds.Width / cameraZoom) / ts, 0f, mapW);
        float gy0 = MathHelper.Clamp((-cameraPosition.Y + HUD_TOP_HEIGHT / cameraZoom) / ts, 0f, mapH);
        float gy1 = MathHelper.Clamp((-cameraPosition.Y + (screenBounds.Height - HUD_BOTTOM_HEIGHT) / cameraZoom) / ts, 0f, mapH);
        var topLeft = MinimapPoint(gx0, gy0, r);
        var bottomRight = MinimapPoint(gx1, gy1, r);
        DrawMinimapFrame(sb, new Rectangle((int)topLeft.X, (int)topLeft.Y,
                                           (int)bottomRight.X - (int)topLeft.X,
                                           (int)bottomRight.Y - (int)topLeft.Y), Color.White);

        _minimapRect = r;
    }

    /// <summary>Rahmen aus vier 1-px-Linien, innen am Rechteck entlang.</summary>
    private void DrawMinimapFrame(SpriteBatch sb, Rectangle f, Color color)
    {
        sb.Draw(px, new Rectangle(f.Left, f.Top, f.Width, 1), color);
        sb.Draw(px, new Rectangle(f.Left, f.Bottom - 1, f.Width, 1), color);
        sb.Draw(px, new Rectangle(f.Left, f.Top, 1, f.Height), color);
        sb.Draw(px, new Rectangle(f.Right - 1, f.Top, 1, f.Height), color);
    }

    /// <summary>
    /// Scheibe für den Angriffskreis (AM1), weiß, einmal angelegt: innen zu 70 % gedeckt, ein
    /// ALERT_RIM Bildschirmpixel breiter Rand voll, die Kante 1 Bildschirmpixel weich - so bleibt
    /// der Kreis auch über rotem Einheitengewimmel als Kreis erkennbar. ALERT_SUPERSAMPLE-fach
    /// feiner als gezeichnet, damit das Pulsieren glatt skaliert.
    /// VERTRAG: ist _alertDisc nicht null, _alertDisc. Sonst k = ALERT_SUPERSAMPLE; n = 2 *
    /// ALERT_RADIUS * k; je Bildpunkt (x, y): d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f),
    /// new Vector2(n / 2f, n / 2f)); edge = MathHelper.Clamp((n / 2f - d) / k, 0f, 1f); fill = d >=
    /// n / 2f - ALERT_RIM * k ? 1f : 0.7f; Farbe Color.White * (edge * fill). _alertDisc = new
    /// Texture2D(graphicsDevice, n, n) mit SetData dieser Farben (Zeile für Zeile, Index y * n + x);
    /// Rückgabe _alertDisc.
    /// </summary>
    private Texture2D AlertDiscTexture()
    {
        if (_alertDisc != null)
            return _alertDisc;
        int k = ALERT_SUPERSAMPLE;
        int n = 2 * ALERT_RADIUS * k;
        Color[] data = new Color[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                float edge = MathHelper.Clamp((n / 2f - d) / k, 0f, 1f);
                float fill = d >= n / 2f - ALERT_RIM * k ? 1f : 0.7f;
                data[y * n + x] = Color.White * (edge * fill);
            }
        }
        _alertDisc = new Texture2D(graphicsDevice, n, n);
        _alertDisc.SetData(data);
        return _alertDisc;
    }

    /// <summary>
    /// Die Angriffsorte auf der Minikarte (AM1, Nutzer 2026-11-27: „Wird man angegriffen sollte
    /// auf der Minikarte angezeigt werden wo der Angriff stattfindet“, „darf etwas dicker sein der
    /// rote kreis und leicht pulsierend“): je Ort ein roter, leicht durchsichtiger Kreis um seine
    /// Mitte, der leicht pulsiert - über Gelände und Einheiten, unter dem Kameraausschnitt; er
    /// blendet aus, wenn keine Treffer mehr kommen.
    /// VERTRAG: disc = AlertDiscTexture(); origin = new Vector2(disc.Width / 2f, disc.Height / 2f);
    /// foreach spot in _attackAlerts.Spots: a = AoE.Core.Combat.AttackAlerts.Alpha(spot,
    /// _gameSeconds); ist a nicht größer als 0f, weiter mit dem nächsten; c = MinimapPoint(spot.X,
    /// spot.Y, r); scale = ALERT_RADIUS * AoE.Core.Combat.AttackAlerts.Pulse(spot, _gameSeconds) /
    /// origin.X; sb.Draw(disc, c, null, AlertColor * (ALERT_OPACITY * a), 0f, origin, scale,
    /// SpriteEffects.None, 0f).
    /// </summary>
    private void DrawAttackAlerts(SpriteBatch sb, Rectangle r)
    {
        var disc = AlertDiscTexture();
        var origin = new Vector2(disc.Width / 2f, disc.Height / 2f);
        foreach (var spot in _attackAlerts.Spots)
        {
            float a = AoE.Core.Combat.AttackAlerts.Alpha(spot, _gameSeconds);
            if (a <= 0f)
                continue;
            var c = MinimapPoint(spot.X, spot.Y, r);
            float scale = ALERT_RADIUS * AoE.Core.Combat.AttackAlerts.Pulse(spot, _gameSeconds) / origin.X;
            sb.Draw(disc, c, null, AlertColor * (ALERT_OPACITY * a), 0f, origin, scale, SpriteEffects.None, 0f);
        }
    }

    // --- Ende Minimap ------------------------------------------------------------


        private static string ResourceName(Resource resource) => Lang.T(ResourceNameDe(resource));

    /// <summary>Der deutsche Rohstoffname - Kennung (Tastennamen), angezeigt über <see cref="ResourceName"/>.</summary>
    private static string ResourceNameDe(Resource resource) => resource switch
    {
        Resource.Food => "Nahrung",
        Resource.Wood => "Holz",
        Resource.Gold => "Gold",
        Resource.Stone => "Stein",
        _ => resource.ToString()
    };

    /// <summary>Der Tastentext: das Kürzel, wie es ist; trägt die Taste ihren Namen als Text
    /// (Auswahl-Filter, Aufstellung), der übersetzte Name.</summary>
    private static string ButtonLabel(CommandButton b) => b.Label == b.Name ? Lang.T(b.Label) : b.Label;

    private Texture2D BuildArcherTexture(GraphicsDevice gd, Color playerColor)
    {
        var b = new TextureBuilder(24, 24);

        // Körper
        int bodyX = 7, bodyY = 6, bodyW = 10, bodyH = 14;
        b.FillRect(bodyX, bodyY, bodyW, bodyH, new Color(225, 190, 150)); // Haut
        b.OutlineRect(bodyX, bodyY, bodyW, bodyH, new Color(40, 30, 25)); // Umriss

        // Tunika über dem Unterkörper (Haut bleibt nur als Kopf/Arme sichtbar)
        b.FillRect(bodyX + 1, bodyY + 4, bodyW - 2, bodyH - 5, playerColor);

        // Kapuze
        b.FillRect(bodyX - 1, bodyY - 2, bodyW + 2, 3, playerColor);

        // Bogen (vertikaler Halbbogen links)
        int bowX = 2, bowY = 6;
        b.FillCircle(bowX, bowY + 5, 4, new Color(120, 80, 40)); // Bogen
        b.FillRect(bowX - 1, bowY + 3, 1, 5, new Color(220, 210, 190)); // Sehne

        // Schatten
        b.FillRect(6, 21, 12, 2, new Color(0, 0, 0, 70));

        return b.Build(gd);
    }

    private Texture2D BuildCavalryTexture(GraphicsDevice gd, Color playerColor)
    {
        var b = new TextureBuilder(24, 24);

        // Pferd
        int horseX = 3, horseY = 8, horseW = 16, horseH = 8;
        b.FillRect(horseX, horseY, horseW, horseH, new Color(110, 75, 50)); // Pferdekörper
        b.OutlineRect(horseX, horseY, horseW, horseH, new Color(40, 30, 25)); // Umriss

        // Beine
        b.FillRect(horseX + 1, horseY + 7, 2, 2, new Color(110, 75, 50));
        b.FillRect(horseX + 5, horseY + 7, 2, 2, new Color(110, 75, 50));
        b.FillRect(horseX + 9, horseY + 7, 2, 2, new Color(110, 75, 50));
        b.FillRect(horseX + 13, horseY + 7, 2, 2, new Color(110, 75, 50));

        // Kopf
        b.FillRect(horseX + 16, horseY + 4, 3, 3, new Color(110, 75, 50));

        // Schweif
        b.FillRect(horseX - 1, horseY + 6, 2, 1, new Color(110, 75, 50));

        // Reiter
        int riderX = 9, riderY = 4;
        b.FillRect(riderX, riderY, 6, 4, playerColor); // Oberkörper
        b.FillRect(riderX + 2, riderY - 1, 2, 2, new Color(150, 150, 160)); // Helm

        // Schatten
        b.FillRect(4, 21, 16, 2, new Color(0, 0, 0, 70));

        return b.Build(gd);
    }

    private Vector2 WorldToScreen(Vector2 worldPos)
    {
        return new Vector2(
            (worldPos.X + cameraPosition.X) * cameraZoom,
            (worldPos.Y + cameraPosition.Y) * cameraZoom);
    }

    /// <summary>
    /// Bildschirmrechteck eines Kachelbereichs, aus den Weltecken berechnet – so schließen benachbarte Kacheln bei jedem Zoom lückenlos aneinander und liegen genau dort, wo Maus und Einheiten sie erwarten.
    /// </summary>
    private Rectangle TileScreenRect(int x, int y, int width = 1, int height = 1)
    {
        var topLeft = WorldToScreen(new Vector2(x * tileMap.TileSize, y * tileMap.TileSize));
        var bottomRight = WorldToScreen(new Vector2((x + width) * tileMap.TileSize,
                                                    (y + height) * tileMap.TileSize));
        int left = (int)MathF.Floor(topLeft.X);
        int top = (int)MathF.Floor(topLeft.Y);
        return new Rectangle(left, top,
                             (int)MathF.Floor(bottomRight.X) - left,
                             (int)MathF.Floor(bottomRight.Y) - top);
    }

    /// <summary>
    /// Hält den sichtbaren Ausschnitt innerhalb der Karte.
    ///
    /// Aus <c>WorldToScreen(w) = (w + cameraPosition) * cameraZoom</c> folgt,
    /// dass der sichtbare Weltbereich bei <c>-cameraPosition</c> beginnt und
    /// <c>screenBounds / cameraZoom</c> breit ist. Daraus ergeben sich die
    /// Grenzen unten.
    ///
    /// Ist die Karte kleiner als das Fenster — bei 64×32 = 2048 Pixeln und
    /// Zoom 1 der Normalfall —, wird sie stattdessen zentriert. Ohne das
    /// klebte die Karte in einer Ecke und der Rest blieb leere Fläche.
    /// </summary>
    private void ClampCamera()
    {
        float mapWidth = tileMap.Width * tileMap.TileSize;
        float mapHeight = tileMap.Height * tileMap.TileSize;

        float viewWidth = screenBounds.Width / cameraZoom;

        cameraPosition.X = viewWidth >= mapWidth
            ? (viewWidth - mapWidth) / 2f
            : MathHelper.Clamp(cameraPosition.X, viewWidth - mapWidth, 0f);

        // Sichtbarer Kartenbereich: der freie Streifen ZWISCHEN oberer (Ressourcenanzeige)
        // und unterer (Befehlsleiste) Menüleiste, also die Bildzeilen
        // [HUD_TOP, Height - HUD_BOTTOM]. Welt→Bildschirm: (weltY + camY) * zoom.
        //   - Ist die Karte HÖHER als der Streifen (in Welteinheiten), bleibt sie
        //     zwischen beiden Leisten eingespannt: oben kann die Kartenoberkante
        //     höchstens bei HUD_TOP liegen, unten die Kartenunterkante höchstens
        //     beim Streifenende — der Spieler pans das Spielfeld ab.
        //   - Ist sie KÜRZER, wird sie im Streifen zentriert: oben und unten bleibt
        //     gleich viel freie (schwarze) Fläche.
        float stripTop    = HUD_TOP_HEIGHT;
        float stripBottom = screenBounds.Height - HUD_BOTTOM_HEIGHT;
        float stripHoch   = (stripBottom - stripTop) / cameraZoom;   // freie Höhe, Welteinheiten
        if (mapHeight <= stripHoch)
        {
            float mitte = (stripTop + stripBottom) / 2f;
            cameraPosition.Y = mitte / cameraZoom - mapHeight / 2f;
        }
        else
        {
            // camY so, dass oben Kartenoberkante ≥ HUD_TOP und unten Kartenunterkante
            // ≤ Streifenende gilt:
            //   camY ≤ HUD_TOP / zoom            (Kartenoberkante nicht über der oberen Leiste)
            //   camY ≥ (Streifenende / zoom) - Karte (Kartenunterkante nicht unter der unteren Leiste)
            cameraPosition.Y = MathHelper.Clamp(cameraPosition.Y,
                                                 stripBottom / cameraZoom - mapHeight,
                                                 stripTop / cameraZoom);
        }
    }

    /// <summary>
    /// Hält den sichtbaren Ausschnitt gleich groß, wenn sich die Fensterhöhe
    /// ändert: der Zoom wächst und schrumpft im Verhältnis von ZoomScale. Das
    /// zählt schon beim Start - DesktopGL gibt dem Fenster seine Größe mitunter
    /// erst nach LoadContent, dann begann das Spiel mit Zoom 1 statt 1,25.
    /// </summary>
    private void SyncZoomToWindow()
    {
        float scale = ZoomScale;
        if (scale == _appliedZoomScale)
            return;
        cameraZoom *= scale / _appliedZoomScale;
        _appliedZoomScale = scale;
    }

    /// <summary>
    /// Zoomt um <paramref name="factor"/> auf den Bildschirmpunkt
    /// <paramref name="cursor"/> zu, innerhalb von MinZoom und MaxZoom. Der
    /// Weltpunkt unter dem Zeiger bleibt dabei an Ort und Stelle.
    /// </summary>
    private void ZoomAt(Vector2 cursor, float factor)
    {
        var worldUnderCursor = ScreenToWorld(cursor);
        float newZoom = MathHelper.Clamp(cameraZoom * factor, MinZoom, MaxZoom);
        if (newZoom == cameraZoom)
            return;
        cameraZoom = newZoom;

        // Kamera so nachführen, dass derselbe Weltpunkt wieder unter dem
        // Cursor liegt. Umkehrung von ScreenToWorld:
        //   welt = bildschirm / zoom - kamera
        cameraPosition = cursor / cameraZoom - worldUnderCursor;
    }

    private Vector2 ScreenToWorld(Vector2 screenPos)
    {
        return new Vector2(
            screenPos.X / cameraZoom - cameraPosition.X,
            screenPos.Y / cameraZoom - cameraPosition.Y);
    }

    private Vector2 WorldToGrid(Vector2 worldPos)
    {
        return tileMap.WorldToGrid(worldPos);
    }

    private Vector2 GridToWorld(Vector2 gridPos)
    {
        return tileMap.GridToWorld(gridPos);
    }

    private Color GetTileColor(AgeOfEvolutions.Core.Data.Tile tile)
    {
        return tile.Type switch
        {
            TileType.Water => Color.Blue,
            TileType.Forest => new Color(34, 139, 34),
            TileType.Mountain => new Color(105, 105, 105),
            TileType.GoldMine => Color.Gold,
            TileType.Base => Color.Peru,
            _ => new Color(22, 79, 45) // Grass
        };
    }
}
