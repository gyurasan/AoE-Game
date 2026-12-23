using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Age = AoE.Core.Economy.Age;
using SeasonClock = AoE.Core.World.SeasonClock;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Testmodus (--test): die ganze Karte auf einen Blick — der minimale Zoom
    // darf dann so weit heraus, dass Karte und Leisten ins Fenster passen.
    private float _testFit = 0f;   // 0 = aus; >0 = passender Gesamtzoom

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
        // Abriss (Nutzer 2026-12-21): Taste beim ausgewählten eigenen Gebäude und bei der Baustelle
        ("Abriss", "Icons/abriss"),
    };

    private readonly Dictionary<string, Texture2D> _nameIcons = new();

    // Schlüssel ist FigureOf(unit): Stage ist die Stufe der Aufstiegslinie (F14, UnitLines), sonst 0
    private readonly Dictionary<(UnitType Unit, int Stage, int Owner), Texture2D> _unitSprites = new();

    private readonly Dictionary<(UnitType Unit, int Stage, int Owner), Texture2D[]> _unitWalk = new();

    // Schlagphasen der Soldaten (C4n, tools/bilder/schlag.py: _schlag1 bis _schlag8), auf einer
    // größeren Leinwand im Maßstab des Standbilds - das ausgeholte Schwert ragt weit hinaus
    private readonly Dictionary<(UnitType Unit, int Stage, int Owner), Texture2D[]> _unitAttack = new();

    private SoundEffect _alarmSound;

    private bool _underAttackSoundReady;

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

    private static readonly string[] AgeFolders = { "dunkel", "feudal", "ritter", "imperial" };   // Index = Age

    // Leisten im Stoff des Zeitalters (tools/bilder, Gruppe leiste), Index = Age: rohe Holzbohlen
    // in der Dunklen Zeit, beschlagene Eichenbohlen in der Feudalzeit, Burgmauer in der
    // Ritterzeit, dunkler Marmor mit Goldfugen in der Imperialzeit. Die Bilder sind kachelbar
    private static readonly string[] PanelAssets = { "Leiste/dunkel", "Leiste/feudal", "Leiste/ritter", "Leiste/imperial" };

    private readonly Texture2D[] _panelTex = new Texture2D[4];

    private readonly Dictionary<(string Type, Age Age, int Owner), Texture2D> _buildingSprites = new();

    private readonly Dictionary<(Age Age, int Owner), Texture2D> _millBare = new();

    private Texture2D _millSails;

    // Dorfbewohner als Sprite (tools/bilder, Gruppe einheiten), je Spieler blau
    // oder rot; die Bewegung kommt aus dem Code, siehe DrawVillager. Ab der
    // Feudalzeit trägt er die Kleidung seines Zeitalters (Einheiten/<ordner>/,
    // dieselbe Figur umgekleidet, die Faust an derselben Stelle); fehlt ein Bild,
    // die des Zeitalters davor. Schlüssel ist Zeitalter und Spieler
    private readonly Dictionary<(Age Age, int Owner), Texture2D> _villagerSprites = new();

    // Gehphasen (dorfbewohner_lauf1 bis _lauf8 im Ordner des Standbilds, aus tools/bilder/gang.py),
    // deckungsgleich mit dem Standbild zugeschnitten; das Auf und Ab steckt im Bild (C4m)
    private readonly Dictionary<(Age Age, int Owner), Texture2D[]> _villagerWalk = new();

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

    private static readonly string[] StoneAssets = { "Rohstoffe/stein", "Rohstoffe/stein2" };

    private static readonly string[] GoldAssets = { "Rohstoffe/gold", "Rohstoffe/gold2" };

    // Schafe und Rehe aus tools/bilder (Gruppe tiere), nach rechts blickend. Ihre
    // Breite als Anteil an der Kachel - ein Dorfbewohner ist 24 von 32 Welteinheiten hoch
    private static readonly string[] SheepAssets = { "Tiere/schaf", "Tiere/schaf2" };

    private static readonly string[] DeerAssets = { "Tiere/reh", "Tiere/reh2" };

    private static readonly string[] RabbitAssets = { "Tiere/kaninchen", "Tiere/kaninchen2" };

    private static readonly string[] BoarAssets = { "Tiere/wildschwein", "Tiere/wildschwein2" };

    private static readonly string[] CattleAssets = { "Tiere/rind", "Tiere/rind2" };


    // Sandsorten (2026-12-16): Dünenrippeln und Kies mischen sich im Bodenshader in den Sand
    private Texture2D _sandDuneTex;

    private Texture2D _sandGravelTex;

    // Die drei weiteren Grassorten für die Wiese im Bodenshader
    private Texture2D _dryGrassTex, _lushGrassTex, _flowerGrassTex;

    // Hohes Gras und ausgedörrte Erde (G12)
    private Texture2D _tallGrassTex, _bareEarthTex;

    private Texture2D _waterGroundTex;    // Wasserbild; waterTex sind die gezeichneten Wasserkacheln

    private Texture2D _soilTex;           // abgeerntetes Feld (Felder/acker), ein Bild je Feld

    private Texture2D _wheatTex;          // dasselbe Feld mit reifem Weizen (Felder/weizen)

    private Texture2D _soilSnowTex;       // das abgeerntete Feld unter Schnee (Felder/acker_schnee), null in der Wüste

    // Jahreszeiten auf dem Boden (JZ6): Effects/Jahreszeit über dem Bodenshader, die Bilder dazu
    // und die Seenkarte (ein Texel je Kachel, weiß: friert ganz zu). Fehlen Effekt oder Schneebild,
    // bleibt der Boden wie im Sommer - die Regeln (Frost, Saat, Schnee bremst) gelten trotzdem.
    private Effect _seasonEffect;

    // Nebel des Krieges als ziehender Nebel (Effects/Nebel); fehlt er, bleibt das Schwarz
    private Effect _fogEffect;

    private bool[] _lakeTiles;

    private (Texture2D Tex, float Height, bool Conifer)[] _treeSprites = Array.Empty<(Texture2D, float, bool)>();

    // Je Baumart in _treeSprites ihre Fällstufen [Art][Tile.TreeStage - 1]; null = fehlt
    private Texture2D[][] _treeFellSprites = Array.Empty<Texture2D[]>();

    private readonly Texture2D[] _resourceIconTex = new Texture2D[4];

    // Hohes Gras (G13): stehende Büschel aus tools/bilder (Gruppe bueschel), etwa ein Drittel
    // so hoch wie ein Dorfbewohner (24); sie wachsen, wo TallGrassAt hohes Gras meldet - dort
    // malt der Bodenshader auch das hohe Gras (Alphakanal des Lebendbilds)
    private static readonly string[] TuftAssets =
        { "Gras/bueschel_hoch", "Gras/bueschel_hoch2", "Gras/bueschel_misch", "Gras/bueschel_trocken" };

    // Beerenbüsche (B2) aus tools/bilder (Gruppe beeren), Breite als Anteil an der Kachel
    private static readonly string[] BerryAssets =
        { "Nahrung/beerenbusch", "Nahrung/beerenbusch2", "Nahrung/beerenbusch3" };

    private Texture2D[] _berrySprites = Array.Empty<Texture2D>();

    // Je Haufenbild seine Abbaustufen: [Bild][Tile.PileStage]
    private Texture2D[][] _stoneSprites = Array.Empty<Texture2D[]>();

    private Texture2D[][] _goldSprites = Array.Empty<Texture2D[]>();

    private Texture2D[] _sheepSprites = Array.Empty<Texture2D>();

    private Texture2D[] _deerSprites = Array.Empty<Texture2D>();

    private Texture2D[] _rabbitSprites = Array.Empty<Texture2D>();

    private Texture2D[] _boarSprites = Array.Empty<Texture2D>();

    private Texture2D[] _cattleSprites = Array.Empty<Texture2D>();


    // Laufbilder je Standbild (Tiere/<name>_lauf1, _lauf2), deckungsgleich mit ihm
    // zugeschnitten: Schritt, Stand, Gegenschritt, Stand
    private readonly Dictionary<Texture2D, Texture2D[]> _animalWalk = new();

    // Fleisch eines geschlachteten Tiers (Tiere/fleisch_schaf, Tiere/fleisch_reh)
    private Texture2D _sheepMeat;

    private Texture2D _deerMeat;

    private Texture2D _rabbitMeat;

    private Texture2D _boarMeat;

    private Texture2D _cattleMeat;


    // F11: Aasstufen - das geschrumpfte Fleisch je verderbender Art (Reh, Wildschwein,
    // Bär) bei drei Vierteln, der Hälfte und dem letzten Viertel der vollen Nahrung
    // (TileMap.MeatStage); Werte: [_75, _50, _25]
    private readonly Dictionary<FoodSource, Texture2D[]> _meatStages = new();

    // F11: die Sprünge des fliehenden Rehs (Tiere/reh_flucht1, _flucht2) - eigene
    // Leinwand im Maßstab des Rehs, der Rumpf an derselben Stelle
    private Texture2D _deerFlee1, _deerFlee2;

    // Boden aus einem Guss (Effects/Boden): Gras, Sand und Wasser gehen weich
    // ineinander über, das Wasser hat Tiefe, Wellen und Schaum, viel begangene
    // Kacheln zeigen Trampelpfade. Fehlt der Effekt oder ein Bodenbild, zeichnet
    // DrawGround den Boden wie bisher Kachel für Kachel.
    private Effect _groundEffect;

    // Wege (C16): eigener Durchgang über dem Boden (Effects/Wege) mit einer Wegkarte, ein Texel je
    // Kachel - _roadMapData ist das von Spieler 0 Gesehene, _roadDrawData das Hochgeladene
    private Effect _roadEffect;

    private readonly MapSize _mapSize;   // Kartengröße aus dem Hauptmenü

    // JZ2: Jahreslänge eines neuen Spiels in Minuten (Einstellung), 0 = keine Jahreszeiten
    private int _seasonYearMinutes = (int)(SeasonClock.STANDARD_YEAR_SECONDS / 60f);

    private AoE.Core.Economy.StartingCapital _capital = AoE.Core.Economy.StartingCapital.Normal;
}
