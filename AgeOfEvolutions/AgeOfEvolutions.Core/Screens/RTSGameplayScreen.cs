using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Audio;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BuildingType = AoE.Core.Entities.BuildingType;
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
    // Standardkarte und Bildschirm passen zusammen: ganz herausgezoomt füllt sie die Breite genau. Der Testmodus
    // darf auf großen Karten weiter heraus, aber auch nur bildschirmfüllend (FillZoom).
    private float MinZoom => _testFit > 0f
        ? Math.Min(MIN_ZOOM * ZoomScale, _testFit)
        : MIN_ZOOM * ZoomScale;

    /// <summary>Der Zoom, bei dem die Karte den Bereich zwischen den Leisten gerade ganz füllt, ohne schwarzen Rand.</summary>
    private float FillZoom => Math.Max(
        screenBounds.Width / (float)(tileMap.Width * tileMap.TileSize),
        FreeHeight / (float)(tileMap.Height * tileMap.TileSize));
    private float MaxZoom => MAX_ZOOM * ZoomScale;

    // Kamera-Schwenken: Geschwindigkeit in Bildschirmpixeln pro Sekunde und
    // der Randstreifen am Fensterrand, der das Kantenscrollen auslöst.
    private const float CAMERA_PAN_SPEED = 800f;   // Bildschirmpixel pro Sekunde
    private Rectangle screenBounds;

    // Game state
    internal TileMap tileMap;
    /// <summary>Alle Spieler, Index = OwnerId: 0 ist der Mensch, danach die Gegner (2 bis
    /// <see cref="Data.Player.MAX_PLAYERS"/>).</summary>
    internal Data.Player[] players = new Data.Player[2];
    internal Data.Player player1 { get => players[0]; set => players[0] = value; }
    internal Data.Player player2 { get => players[1]; set => players[1] = value; }

    // So viele Spieler hat ein neues Spiel (2 bis MapSizes.MaxPlayers der Kartengröße)
    private readonly int _playerCount;

    // Die Völker, den Spielern reihum zugeteilt
    private static readonly string[] Civilizations = { "Briten", "Azteken", "Franken", "Mongolen" };

    /// <summary>Der Spieler mit dieser OwnerId.</summary>
    internal Data.Player PlayerById(int ownerId) => players[ownerId];
    internal List<Unit> units;

    // Selection
    private List<Unit> selectedUnits = new List<Unit>();
    // Die ganze Auswahl, solange nur eine Gruppe daraus (selectedUnits) den nächsten Befehl bekommt,
    // sonst null (SelectOnlyType, RestoreSelection)
    private List<Unit> _fullSelection;
    // Das ausgewählte Gebäude, oder null. Gebäude und Einheiten sind nie zugleich
    // ausgewählt (SelectBuilding, SelectSingleUnit, SelectUnitsInRectangle)
    internal Data.Building selectedBuilding;

    // Rendering (prozedural generierte AoE1-artige Texturen)
    private Texture2D px;                     // 1x1-Pixel für FillRect/DrawLine
    private Dictionary<TileType, Texture2D> tileTex = new();
    private Dictionary<UnitType, Texture2D> unitTex = new();
    private Texture2D[,] waterTex = new Texture2D[0, 0];
    private Texture2D[] crownTex = Array.Empty<Texture2D>();
    private List<Unit> drawList = new();

    // Sammeln: die Karte aus Sicht der Sammelaufträge (GatherJob, AoE.Core)
    internal TileMapGatherWorld gatherWorld;

    /// <summary>Alle aktiven KI-Instanzen, je eine pro Owner (0 oder 1).</summary>
    public IReadOnlyDictionary<int, AgeOfEvolutions.Core.AI.AiAgent> Agents => _agents;

    /// <summary>Für Tests/Reflexion: der Owner-1-Agent (der „Gegner"), oder null.</summary>
    public AgeOfEvolutions.Core.AI.AiAgent ActiveAgent
        => _agents.TryGetValue(1, out var a) ? a
         : _agents.TryGetValue(0, out var b) ? b
         : null;

    // Höhe der oberen und unteren Leiste aus DrawUI — Klicks dort gelten
    // nicht der Karte. Die untere Leiste trägt Befehlstasten, Einheiteninfo
    // und die Minimap rechts unten
    // 56 statt 34: die +80 % vergrößerten Rohstoffsymbole (47 px) brauchen Platz,
    // sonst ragen sie aus der Leiste und werden oben abgeschnitten
    private const int HUD_TOP_HEIGHT = 56;

    /// <summary>
    /// So viele Kacheln lässt sich die Karte oben über ihren Rand hinaus schieben (ClampCamera). Dort liegt ein
    /// Nebel, der nie verschwindet (DrawTopFog, Nutzer 2026-12-25), davor stehen Dächer und Baumkronen.
    /// </summary>
    private const int MAP_TOP_MARGIN = 1;

    /// <summary>Die ganze Karte auf dem Bildschirm, oben um den Streifen MAP_TOP_MARGIN verlängert.</summary>
    private Rectangle MapRectWithMargin => TileScreenRect(0, -MAP_TOP_MARGIN, tileMap.Width, tileMap.Height + MAP_TOP_MARGIN);

    /// <summary>Der Ausschnitt eines Bilds über die ganze Karte dazu; oberhalb wiederholt der Sampler (Clamp) die oberste Reihe.</summary>
    private Rectangle SourceWithMargin(Texture2D map)
    {
        int margin = MAP_TOP_MARGIN * map.Height / tileMap.Height;
        return new Rectangle(0, -margin, map.Width, map.Height + margin);
    }
    private const int HUD_BOTTOM_HEIGHT = 200;
    private float hudMessageTimer;

    // Angriffswarnung: eigene Einheiten oder Gebäude im Umkreis des eigenen
    // Stadtzentrums werden getroffen — der obere Balken blinkt kurz rot und
    // ein Warnsignal erklingt. Cooldown, damit im Dauerfeuer nicht jeder
    // einzelne Schlag neu alarmiert.
    private float _underAttackTimer;
    private double _gameSeconds;

    // Angriffsorte für die Minikarte (AM1): jeder Treffer gegen Spieler 0 meldet seinen Ort
    // (RegisterDamageTaken), die Minikarte zeichnet je Ort einen kleinen roten Kreis.
    private readonly AoE.Core.Combat.AttackAlerts _attackAlerts = new();
    // So viele Ausbildungen bricht Shift+Klick auf einmal ab (wie AoE II)
    private const int CANCEL_BATCH = 5;

    // Markt (F8): so viele Lose handelt Shift+Klick oder Shift+Taste auf einmal - 500 Stück wie AoE II
    private const int TRADE_BATCH = 5;
    private const float TUFT_HEIGHT = 8f;    // Welteinheiten, je Büschel 0,9- bis 1,3-mal
    private Texture2D _roadMap;
    private Texture2D _groundLive;        // je Kachel: ausgetreten, Wald - ändert sich im Spiel
    private Texture2D _groundNoise;
    private readonly Dictionary<Unit, UnitMotion> _unitMotion = new();
    private float animationTime;   // Sekunden seit Spielbeginn, Takt der Animation
    private List<CommandButton> _buttons = new();
    private Rectangle _minimapRect;      // das gezeichnete Minimap-Feld (Klickfläche)
    private BuildingType? placing;   // was gerade gesetzt wird, oder null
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

    public RTSGameplayScreen(MapSize mapSize = MapSize.Standard, MapStyle style = MapStyle.Europa, int playerCount = 2)
    {
        _playerCount = Math.Clamp(playerCount, 2, MapSizes.MaxPlayers(mapSize));
        _mapSize = mapSize;
        _mapStyle = style;
        TransitionOnTime = TimeSpan.FromSeconds(1.5);
        TransitionOffTime = TimeSpan.FromSeconds(0.5);
    }

    /// <summary>Setzt ein gespeichertes Spiel fort (Hauptmenü → Spiel laden); Größe UND Landart
    /// kommen aus dem Spielstand, falls er sie trägt (ältere Stände: Europa).</summary>
    public RTSGameplayScreen(SaveGame save)
        : this(save?.MapSize ?? MapSize.Standard, save?.MapStyle ?? MapStyle.Europa)
    {
        _loadedSave = save ?? throw new ArgumentNullException(nameof(save));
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
    private readonly float _combatSpacingTiles = COMBAT_SPACING_TILES;
    private float _unitSpeed = 1f;
    private float _productionSpeed = 1f;
    private float _soundVolume = SoundBoard.VOLUME;

    /// <summary>Die für dieses Spiel gültige KI-Schwierigkeit (Menü-Option).</summary>
    internal AoE.Core.Ai.AiProfile AiProfile => _aiProfile;

    private readonly GameMusic _music = new GameMusic();

    /// <summary>Aktuelle Spielzeit in Sekunden — die Zeitskala, auf der
    /// <see cref="LastDamageReceivedAt(int)"/> und die KI-Welt laufen.</summary>
    internal double GameSeconds => _gameSeconds;

    /// <summary>Ob der Boden aus dem Bodenshader kommt (Effects/Boden geladen).</summary>
    private bool GroundShaded => _groundControl != null;

    /// <summary>Was man gerade von der Jahreszeit sieht (JZ6); ohne Jahreszeiten wie im Sommer.</summary>
    private SeasonLook CurrentSeasonLook => SeasonLook.At(tileMap.Seasons, _gameSeconds, tileMap.Climate);

    /// <summary>Ob der Boden die Jahreszeit zeigt: Bodenshader, Effects/Jahreszeit und Schneebild da.</summary>
    private bool SeasonGroundShaded => GroundShaded && _seasonEffect != null && _snowTex != null && _lakeMap != null;
}
