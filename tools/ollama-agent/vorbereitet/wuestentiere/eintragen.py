"""Wüstentiere (WT, Nutzer 2026-12-21): Krokodile und Schlangen statt Bären und Wölfen auf Ägypten,
keine Bären auf Wiking. Trägt WT1 bis WT7 in tools/ollama-agent/tasks.json ein (vorhandene WT* werden
ersetzt) und prüft vorher, dass jeder SUCHTEXT in seiner Datei genau einmal vorkommt.
Aufruf aus dem Wurzelordner: python3 tools/ollama-agent/vorbereitet/wuestentiere/eintragen.py [--nur-pruefen]

Ablauf: WT1, WT2 laufen lassen; dann WuestentiereTests.cs nach tests/AoE.Tests/ kopieren; dann WT3 bis WT7."""
import json
import sys
from pathlib import Path

HIER = Path(__file__).resolve().parent
WURZEL = HIER.parents[3]
BAU = "dotnet build AgeOfEvolutions/AgeOfEvolutions.DesktopGL/AgeOfEvolutions.DesktopGL.csproj -v q --nologo"
TEST = "dotnet test tests/AoE.Tests/AoE.Tests.csproj --nologo -v q"
ALT = "FullyQualifiedName~RaubtiereTests|FullyQualifiedName~RaubfluchtTests|FullyQualifiedName~WildschweinStaerkeTests"
KURZ = ("Rufe read_file und list_dir NICHT auf. Beginne gleich mit replace_in_file. Jede Ersetzung genau wie angegeben, "
        "nichts anderes ändern, danach sofort finish.")

CORE = "AgeOfEvolutions/AgeOfEvolutions.Core/"
NEU_DATEI = ("Rufe read_file und list_dir NICHT auf. Beginne gleich mit write_file. Nichts anderes ändern, "
             "danach sofort finish.")

# --------------------------------------------------------------------------------------------
# WT1 Tile.cs
# --------------------------------------------------------------------------------------------
WT1 = [
    ("public enum FoodSource { None, Sheep, Berries, Fish, Farm, Deer, Rabbit, Boar, Bear, Wolf }",
     "// Krokodil und Schlange (WT, Ägypten) hinten angehängt: ein Spielstand speichert die Zahl.\n"
     "public enum FoodSource { None, Sheep, Berries, Fish, Farm, Deer, Rabbit, Boar, Bear, Wolf, Crocodile, Snake }"),
    ("                or FoodSource.Bear or FoodSource.Wolf;",
     "                or FoodSource.Bear or FoodSource.Wolf or FoodSource.Crocodile or FoodSource.Snake;"),
    ("    /// Ob das Tier ein Raubtier ist (RT): Bär oder Wolf. Es greift an, wer ihm zu nahe kommt,",
     "    /// Ob das Tier ein Raubtier ist (RT): Bär oder Wolf, auf Ägypten Krokodil oder Schlange (WT).\n"
     "    /// Es greift an, wer ihm zu nahe kommt,"),
    ("    public static bool IsPredator(this FoodSource food) => food is FoodSource.Bear or FoodSource.Wolf;",
     "    public static bool IsPredator(this FoodSource food)\n"
     "        => food is FoodSource.Bear or FoodSource.Wolf or FoodSource.Crocodile or FoodSource.Snake;\n"
     "\n"
     "    /// <summary>\n"
     "    /// Ob das Raubtier groß ist (WT): Bär oder Krokodil. Sein Schlag trifft auch Dorfbewohner voll, und\n"
     "    /// erlegt bleibt es als Fleisch liegen. Wolf und Schlange sind klein: sie beißen Dorfbewohner\n"
     "    /// gedämpft (TileMap.Zivilistenschaden) und verschwinden, wenn sie erlegt sind.\n"
     "    /// </summary>\n"
     "    public static bool IsBigPredator(this FoodSource food) => food is FoodSource.Bear or FoodSource.Crocodile;"),
    ("        => food is FoodSource.Deer or FoodSource.Boar or FoodSource.Bear;",
     "        => food is FoodSource.Deer or FoodSource.Boar or FoodSource.Bear or FoodSource.Crocodile;"),
]

# --------------------------------------------------------------------------------------------
# WT2 MapSettings.cs
# --------------------------------------------------------------------------------------------
WT2 = [
    ("    public float WolfWanderSecondsMin { get; set; } = 4.0f;\n"
     "    public float WolfWanderSecondsMax { get; set; } = 9.0f;\n",
     "    public float WolfWanderSecondsMin { get; set; } = 4.0f;\n"
     "    public float WolfWanderSecondsMax { get; set; } = 9.0f;\n"
     "\n"
     "    // --- Wüstentiere auf Ägypten: Krokodile und Schlangen (WT) -----------\n"
     "    // Nutzer 2026-12-21: „auf der Egypten Karte machen bären und wölfe keinen sinn. Hier müssten\n"
     "    // wir Tiere wie Krokodile verwenden und Schlangen verwenden\". Das Krokodil lebt am Oasenufer\n"
     "    // und ist stark wie der Bär, die Schlange liegt im Sand und beißt schwach wie der Wolf. Ohne\n"
     "    // ForStyle(Egypten) gibt es keine (Gruppen 0).\n"
     "    /// <summary>Krokodile auf der Karte - Einzelgänger am Oasenufer - und Krokodile je Gruppe (Min/Max, inclusive).</summary>\n"
     "    public int CrocodileGroupsMin { get; set; } = 0;\n"
     "    public int CrocodileGroupsMax { get; set; } = 0;\n"
     "    public int CrocodilesPerGroupMin { get; set; } = 1;\n"
     "    public int CrocodilesPerGroupMax { get; set; } = 1;\n"
     "    /// <summary>Schlangengruppen auf der Karte und Schlangen je Gruppe: allein oder zu zweit (Min/Max, inclusive).</summary>\n"
     "    public int SnakeGroupsMin { get; set; } = 0;\n"
     "    public int SnakeGroupsMax { get; set; } = 0;\n"
     "    public int SnakesPerGroupMin { get; set; } = 1;\n"
     "    public int SnakesPerGroupMax { get; set; } = 2;\n"
     "    /// <summary>Nahrung eines erlegten Krokodils, wie beim Bären. Eine erlegte Schlange verschwindet.</summary>\n"
     "    public int CrocodileFood { get; set; } = 400;\n"
     "    /// <summary>Lebenspunkte, Schaden je Biss und Sekunden zwischen zwei Bissen des Krokodils (wie der Bär).</summary>\n"
     "    public int CrocodileHealth { get; set; } = 80;\n"
     "    public int CrocodileDamage { get; set; } = 6;\n"
     "    public float CrocodileReloadSeconds { get; set; } = 2.0f;\n"
     "    /// <summary>Lebenspunkte, Schaden je Biss und Sekunden zwischen zwei Bissen der Schlange (wie der Wolf).</summary>\n"
     "    public int SnakeHealth { get; set; } = 20;\n"
     "    public int SnakeDamage { get; set; } = 3;\n"
     "    public float SnakeReloadSeconds { get; set; } = 1.5f;\n"
     "    /// <summary>Sekunden bis Krokodil und Schlange weiterziehen (Min/Max) - wie Bär und Wolf.</summary>\n"
     "    public float CrocodileWanderSecondsMin { get; set; } = 6.0f;\n"
     "    public float CrocodileWanderSecondsMax { get; set; } = 12.0f;\n"
     "    public float SnakeWanderSecondsMin { get; set; } = 4.0f;\n"
     "    public float SnakeWanderSecondsMax { get; set; } = 9.0f;\n"
     "    /// <summary>So weit (Kacheln, Chebyshev) entfernt sich ein Krokodil höchstens vom Wasser - beim Aufstellen und beim Wandern.</summary>\n"
     "    public int CrocodileWaterTiles { get; set; } = 3;\n"),
    ("                s.SheepHerdsMax = Math.Max(1, (int)Math.Ceiling(s.SheepHerdsMax * 1.5f));\n"
     "                break;\n"
     "            case MapStyle.Wiking:\n",
     "                s.SheepHerdsMax = Math.Max(1, (int)Math.Ceiling(s.SheepHerdsMax * 1.5f));\n"
     "                // Wüstentiere (WT, Nutzer 2026-12-21: „auf der Egypten Karte machen bären und wölfe\n"
     "                // keinen sinn\"): Krokodile statt Bären - so viele Gruppen wie sonst Bären, am Oasenufer -\n"
     "                // und Schlangen statt Wolfsrudeln: allein oder zu zweit, dafür anderthalbmal so viele\n"
     "                // Gruppen, damit etwa so viele Bisse drohen wie von den Wölfen.\n"
     "                s.CrocodileGroupsMin = s.BearGroupsMin;\n"
     "                s.CrocodileGroupsMax = s.BearGroupsMax;\n"
     "                s.SnakeGroupsMin = (int)MathF.Ceiling(s.WolfPacksMin * 1.5f);\n"
     "                s.SnakeGroupsMax = (int)MathF.Ceiling(s.WolfPacksMax * 1.5f);\n"
     "                s.BearGroupsMin = 0;\n"
     "                s.BearGroupsMax = 0;\n"
     "                s.WolfPacksMin = 0;\n"
     "                s.WolfPacksMax = 0;\n"
     "                break;\n"
     "            case MapStyle.Wiking:\n"
     "                // Keine Bären auf den Inseln (Nutzer 2026-12-21: „auch auf der Wikinger Karte kann man\n"
     "                // Bären weglassen\"); die Wolfsrudel bleiben.\n"
     "                s.BearGroupsMin = 0;\n"
     "                s.BearGroupsMax = 0;\n"),
]

# --------------------------------------------------------------------------------------------
# WT3 TileMap.Raubtiere.cs
# --------------------------------------------------------------------------------------------
HILFEN_WT3 = '''    private readonly List<(int x, int y)> _bearCoords = new List<(int, int)>();
    private readonly List<(int x, int y)> _wolfCoords = new List<(int, int)>();
    private readonly List<(int x, int y)> _crocodileCoords = new List<(int, int)>();
    private readonly List<(int x, int y)> _snakeCoords = new List<(int, int)>();

    /// <summary>Anzahl der Bären und der Wölfe auf dieser Karte (auch erlegte Bären, solange ihr Fleisch liegt).</summary>
    public int BearCount => _bearCoords.Count;
    public int WolfCount => _wolfCoords.Count;

    /// <summary>Anzahl der Krokodile (auch erlegte, solange ihr Fleisch liegt) und der Schlangen (WT, Ägypten).</summary>
    public int CrocodileCount => _crocodileCoords.Count;
    public int SnakeCount => _snakeCoords.Count;

    /// <summary>
    /// Die Raubtierarten in der Reihenfolge, in der UpdatePredators sie taktet: Bär, Wolf und seit WT
    /// die Wüstentiere Krokodil und Schlange (Nutzer 2026-12-21).
    /// </summary>
    private static readonly FoodSource[] PredatorKinds =
        { FoodSource.Bear, FoodSource.Wolf, FoodSource.Crocodile, FoodSource.Snake };

    /// <summary>
    /// Mindestabstand (Kacheln, Chebyshev) zwischen den Mitten zweier Krokodil- oder Schlangengruppen
    /// beim Aufstellen (PlaceGroundGroups) - die Krokodile verteilen sich so auf mehrere Oasen.
    /// </summary>
    public const int PREDATOR_GROUP_SPACING_TILES = 10;

    /// <summary>Schaden je Schlag einer Raubtierart, vor Rüstung und Zivilistenregel.</summary>
    private int PredatorDamage(FoodSource kind) => kind switch
    {
        FoodSource.Bear => Settings.BearDamage,
        FoodSource.Crocodile => Settings.CrocodileDamage,
        FoodSource.Snake => Settings.SnakeDamage,
        _ => Settings.WolfDamage,
    };

    /// <summary>Sekunden zwischen zwei Schlägen einer Raubtierart.</summary>
    private float PredatorReload(FoodSource kind) => kind switch
    {
        FoodSource.Bear => Settings.BearReloadSeconds,
        FoodSource.Crocodile => Settings.CrocodileReloadSeconds,
        FoodSource.Snake => Settings.SnakeReloadSeconds,
        _ => Settings.WolfReloadSeconds,
    };

    /// <summary>Sekunden, bis ein Raubtier der Art weiterzieht (Min, Max).</summary>
    private (float Min, float Max) PredatorWander(FoodSource kind) => kind switch
    {
        FoodSource.Bear => (Settings.BearWanderSecondsMin, Settings.BearWanderSecondsMax),
        FoodSource.Crocodile => (Settings.CrocodileWanderSecondsMin, Settings.CrocodileWanderSecondsMax),
        FoodSource.Snake => (Settings.SnakeWanderSecondsMin, Settings.SnakeWanderSecondsMax),
        _ => (Settings.WolfWanderSecondsMin, Settings.WolfWanderSecondsMax),
    };

    /// <summary>
    /// Ob ein Raubtier der Art kind auf dem Boden der Kachel n stehen darf - beim Aufstellen und beim
    /// Wandern (WT): Bär und Wolf auf Wiese, das Krokodil auf Wiese oder Sand höchstens
    /// Settings.CrocodileWaterTiles Kacheln (Chebyshev, NearWater) vom Wasser, die Schlange nur auf
    /// Sand. Gebäude, Felder, Rohstoffe und anderes Wild prüft der Aufrufer. n null: false.
    /// </summary>
    private bool PredatorGround(FoodSource kind, Tile n)
    {
        if (n is null)
            return false;
        return kind switch
        {
            FoodSource.Crocodile => (n.Type == TileType.Grassland || n.Type == TileType.Sand)
                                    && NearWater(n.X, n.Y, Settings.CrocodileWaterTiles),
            FoodSource.Snake => n.Type == TileType.Sand,
            _ => n.Type == TileType.Grassland,
        };
    }
'''

PLACE_GROUND = '''    /// <summary>
    /// Krokodile und Schlangen beim Erzeugen der Karte (WT). Anders als Bär und Wolf nicht über
    /// zufällige Zentren auf der ganzen Karte, sondern aus allen Kacheln, auf denen die Art stehen
    /// darf - Oasenufer gibt es wenige, 40 Würfe träfen sie selten.
    /// VERTRAG: groups kleiner oder gleich 0: nichts. cand = alle (x, y) mit 2 bis Width - 3 und
    /// 2 bis Height - 3 (x außen, y innen), deren Kachel PredatorGround(kind, ...) erfüllt und frei ist
    /// (kein Gebäude, keine Farm, Food None, ResourceType null), nicht TooCloseToStart(x, y,
    /// Settings.PredatorStartDistance) und mit BuildingDistance(x, y) mindestens
    /// Settings.PredatorBuildingDistance. Je Gruppe: cand leer, dann Schluss; (cx, cy) =
    /// cand[_random.Next(cand.Count)]; n = count(); für i von 0 bis n - 1: i == 0 gibt (cx, cy), sonst
    /// cx + _random.Next(-1, 2), cy + _random.Next(-1, 2); hat diese Kachel genug Abstand zu Gebäuden
    /// und Startplätzen, PlacePredator(kind, sx, sy). Danach aus cand alle Kacheln entfernen, deren
    /// Chebyshev-Abstand zu (cx, cy) kleiner PREDATOR_GROUP_SPACING_TILES ist.
    /// </summary>
    private void PlaceGroundGroups(FoodSource kind, int groups, Func<int> count)
    {
        if (groups <= 0)
            return;
        int limit = Settings.PredatorBuildingDistance;

        // Alle Kacheln, auf denen die Art stehen darf - frei, fern von Gebäuden und Startplätzen.
        var cand = new List<(int x, int y)>();
        for (int x = 2; x < Width - 2; x++)
        {
            for (int y = 2; y < Height - 2; y++)
            {
                Tile t = GetTile(x, y);
                if (!PredatorGround(kind, t)
                    || !string.IsNullOrEmpty(t.Building)
                    || t.Farm
                    || t.Food != FoodSource.None
                    || t.ResourceType is not null)
                    continue;
                if (TooCloseToStart(x, y, Settings.PredatorStartDistance))
                    continue;
                if (BuildingDistance(x, y) < limit)
                    continue;
                cand.Add((x, y));
            }
        }

        // Je Gruppe eine Mitte aus den Kandidaten, die übrigen Tiere dicht daneben.
        for (int g = 0; g < groups && cand.Count > 0; g++)
        {
            (int cx, int cy) = cand[_random.Next(cand.Count)];
            int n = count();
            for (int i = 0; i < n; i++)
            {
                int sx = i == 0 ? cx : cx + _random.Next(-1, 2);
                int sy = i == 0 ? cy : cy + _random.Next(-1, 2);
                if (BuildingDistance(sx, sy) < limit || TooCloseToStart(sx, sy, Settings.PredatorStartDistance))
                    continue;
                PlacePredator(kind, sx, sy);
            }
            // Die nächste Gruppe liegt woanders - bei den Krokodilen meist an einer anderen Oase.
            cand.RemoveAll(c => Math.Max(Math.Abs(c.x - cx), Math.Abs(c.y - cy)) < PREDATOR_GROUP_SPACING_TILES);
        }
    }

    /// <summary>
    /// Taktet alle Raubtiere: sie schlagen zu'''

WT3 = [
    ("    private readonly List<(int x, int y)> _bearCoords = new List<(int, int)>();\n"
     "    private readonly List<(int x, int y)> _wolfCoords = new List<(int, int)>();\n"
     "\n"
     "    /// <summary>Anzahl der Bären und der Wölfe auf dieser Karte (auch erlegte Bären, solange ihr Fleisch liegt).</summary>\n"
     "    public int BearCount => _bearCoords.Count;\n"
     "    public int WolfCount => _wolfCoords.Count;\n",
     HILFEN_WT3),
    ("        FoodSource.Wolf => _wolfCoords,\n"
     "        FoodSource.Boar => _boarCoords,\n",
     "        FoodSource.Wolf => _wolfCoords,\n"
     "        FoodSource.Crocodile => _crocodileCoords,\n"
     "        FoodSource.Snake => _snakeCoords,\n"
     "        FoodSource.Boar => _boarCoords,\n"),
    ("            FoodSource.Wolf => Settings.WolfHealth,\n",
     "            FoodSource.Wolf => Settings.WolfHealth,\n"
     "            FoodSource.Crocodile => Settings.CrocodileHealth,\n"
     "            FoodSource.Snake => Settings.SnakeHealth,\n"),
    ("        foreach (List<(int x, int y)> coords in new[] { _bearCoords, _wolfCoords })\n"
     "        {\n"
     "            foreach ((int px, int py) in coords)\n",
     "        foreach (FoodSource kind in PredatorKinds)\n"
     "        {\n"
     "            foreach ((int px, int py) in PredatorCoords(kind))\n"),
    ("            || t.Type != TileType.Grassland\n",
     "            || !PredatorGround(kind, t)\n"),
    ("        float max = kind == FoodSource.Bear ? Settings.BearWanderSecondsMax : Settings.WolfWanderSecondsMax;\n"
     "        t.Food = kind;\n",
     "        float max = PredatorWander(kind).Max;\n"
     "        t.Food = kind;\n"),
    ("            () => _random.Next(Settings.WolvesPerPackMin, Settings.WolvesPerPackMax + 1));\n",
     "            () => _random.Next(Settings.WolvesPerPackMin, Settings.WolvesPerPackMax + 1));\n"
     "\n"
     "        // Wüstentiere (WT, Ägypten): Krokodile am Oasenufer, Schlangen im Sand. Ohne Gruppen\n"
     "        // (Europa, Wiking) zieht das keine Zufallszahl - deren Karten bleiben, wie sie waren.\n"
     "        if (Settings.CrocodileGroupsMax > 0)\n"
     "            PlaceGroundGroups(FoodSource.Crocodile,\n"
     "                _random.Next(Settings.CrocodileGroupsMin, Settings.CrocodileGroupsMax + 1),\n"
     "                () => _random.Next(Settings.CrocodilesPerGroupMin, Settings.CrocodilesPerGroupMax + 1));\n"
     "        if (Settings.SnakeGroupsMax > 0)\n"
     "            PlaceGroundGroups(FoodSource.Snake,\n"
     "                _random.Next(Settings.SnakeGroupsMin, Settings.SnakeGroupsMax + 1),\n"
     "                () => _random.Next(Settings.SnakesPerGroupMin, Settings.SnakesPerGroupMax + 1));\n"),
    ("    /// <summary>\n"
     "    /// Taktet alle Raubtiere: sie schlagen zu",
     PLACE_GROUND),
    ("        foreach (FoodSource kind in new[] { FoodSource.Bear, FoodSource.Wolf })\n",
     "        foreach (FoodSource kind in PredatorKinds)\n"),
    ("                        int raw = kind == FoodSource.Bear ? Settings.BearDamage : Settings.WolfDamage;\n",
     "                        int raw = PredatorDamage(kind);\n"),
    ("                        if (kind == FoodSource.Wolf)\n"
     "                            damage = Zivilistenschaden(victim, damage);\n",
     "                        if (!kind.IsBigPredator())   // Wolf und Schlange (WT)\n"
     "                            damage = Zivilistenschaden(victim, damage);\n"),
    ("                        tier.AttackCooldown = kind == FoodSource.Bear ? Settings.BearReloadSeconds : Settings.WolfReloadSeconds;\n",
     "                        tier.AttackCooldown = PredatorReload(kind);\n"),
    ("                    float min = kind == FoodSource.Bear ? Settings.BearWanderSecondsMin : Settings.WolfWanderSecondsMin;\n"
     "                    float max = kind == FoodSource.Bear ? Settings.BearWanderSecondsMax : Settings.WolfWanderSecondsMax;\n",
     "                    (float min, float max) = PredatorWander(kind);\n"),
    ("        bool Free(Tile n) => n is not null\n"
     "            && n.Type == TileType.Grassland\n",
     "        // WT: der Boden je Art - das Krokodil bleibt am Wasser, die Schlange im Sand (PredatorGround).\n"
     "        bool Free(Tile n) => PredatorGround(kind, n)\n"),
    ("        if (t.Food == FoodSource.Bear)\n"
     "        {\n"
     "            // Bär bleibt als Fleisch liegen und wird in der Kachelliste behalten.\n"
     "            tier.Slaughtered = true;\n"
     "            t.ResourceType = Resource.Food;\n"
     "            t.ResourceAmount = Settings.BearFood;\n"
     "        }\n",
     "        if (t.Food.IsBigPredator())\n"
     "        {\n"
     "            // Bär und Krokodil (WT) bleiben als Fleisch liegen und werden in der Kachelliste behalten.\n"
     "            tier.Slaughtered = true;\n"
     "            t.ResourceType = Resource.Food;\n"
     "            t.ResourceAmount = t.Food == FoodSource.Crocodile ? Settings.CrocodileFood : Settings.BearFood;\n"
     "        }\n"),
    ("            // Wolf verschwindet ganz.\n"
     "            _wolfCoords.Remove((x, y));\n",
     "            // Wolf und Schlange (WT) verschwinden ganz.\n"
     "            PredatorCoords(t.Food)?.Remove((x, y));\n"),
    ("        foreach (List<(int x, int y)> coords in new[] { _bearCoords, _wolfCoords, _deerCoords, _boarCoords })\n",
     "        foreach (List<(int x, int y)> coords in new[] { _bearCoords, _wolfCoords, _crocodileCoords, _snakeCoords, _deerCoords, _boarCoords })\n"),
]

# --------------------------------------------------------------------------------------------
# WT4 TileMap.cs
# --------------------------------------------------------------------------------------------
WT4 = [
    ("        _bearCoords.Clear();\n"
     "        _wolfCoords.Clear();\n",
     "        _bearCoords.Clear();\n"
     "        _wolfCoords.Clear();\n"
     "        _crocodileCoords.Clear();\n"
     "        _snakeCoords.Clear();\n"),
    ("                    case FoodSource.Wolf:\n"
     "                        _wolfCoords.Add((x, y));\n"
     "                        break;\n",
     "                    case FoodSource.Wolf:\n"
     "                        _wolfCoords.Add((x, y));\n"
     "                        break;\n"
     "                    case FoodSource.Crocodile:\n"
     "                        _crocodileCoords.Add((x, y));\n"
     "                        break;\n"
     "                    case FoodSource.Snake:\n"
     "                        _snakeCoords.Add((x, y));\n"
     "                        break;\n"),
    ("        foreach (var coords in new[] { _deerCoords, _boarCoords, _bearCoords })\n",
     "        foreach (var coords in new[] { _deerCoords, _boarCoords, _bearCoords, _crocodileCoords })\n"),
    ("            FoodSource.Bear => Settings.BearFood,\n"
     "            _ => 0,\n",
     "            FoodSource.Bear => Settings.BearFood,\n"
     "            FoodSource.Crocodile => Settings.CrocodileFood,\n"
     "            _ => 0,\n"),
    ("        _wolfCoords.Remove((x, y));\n"
     "    }\n",
     "        _wolfCoords.Remove((x, y));\n"
     "        _crocodileCoords.Remove((x, y));\n"
     "        _snakeCoords.Remove((x, y));\n"
     "    }\n"),
]

# --------------------------------------------------------------------------------------------
# WT5 RTSGameplayScreen.Raubtiere.cs
# --------------------------------------------------------------------------------------------
WT5 = [
    ("        if (kind == FoodSource.Wolf)\n"
     "            AddFallen(x, y, animal);\n",
     "        if (kind is FoodSource.Wolf or FoodSource.Snake)   // WT: die Schlange sinkt wie der Wolf\n"
     "            AddFallen(kind, x, y, animal);\n"),
    ("    private const float BEAR_WIDTH = 1.3f;\n"
     "    private const float WOLF_WIDTH = 1.0f;\n",
     "    private const float BEAR_WIDTH = 1.3f;\n"
     "    private const float WOLF_WIDTH = 1.0f;\n"
     "    // Wüstentiere auf Ägypten (WT): das Krokodil ist lang und flach, die Schlange so breit wie ein Wolf\n"
     "    private static readonly string[] CrocodileAssets = { \"Tiere/krokodil\", \"Tiere/krokodil2\" };\n"
     "    private static readonly string[] SnakeAssets = { \"Tiere/schlange\", \"Tiere/schlange2\" };\n"
     "    private const float CROCODILE_WIDTH = 1.5f;\n"
     "    private const float SNAKE_WIDTH = 1.0f;\n"),
    ("    private const float WOLF_STRIDE = 6.0f;\n",
     "    private const float WOLF_STRIDE = 6.0f;\n"
     "    // WT, vorläufig - die Werte aus tieranim.py (Krokodil) und schlangenanim.py kommen mit den Bildern\n"
     "    private const float CROCODILE_STRIDE = 5.0f;\n"
     "    private const float SNAKE_STRIDE = 6.0f;\n"),
    ("    private Texture2D _bearMeat;\n",
     "    private Texture2D _bearMeat;\n"
     "    private Texture2D[] _crocodileSprites = Array.Empty<Texture2D>();\n"
     "    private Texture2D[] _snakeSprites = Array.Empty<Texture2D>();\n"
     "    private Texture2D _crocodileMeat;\n"),
    ("        _bearMeat = LoadOptional(\"Tiere/fleisch_baer\");\n",
     "        _bearMeat = LoadOptional(\"Tiere/fleisch_baer\");\n"
     "        _crocodileSprites = CrocodileAssets.Select(LoadOptional).Where(t => t != null).ToArray();\n"
     "        _snakeSprites = SnakeAssets.Select(LoadOptional).Where(t => t != null).ToArray();\n"
     "        _crocodileMeat = LoadOptional(\"Tiere/fleisch_krokodil\");\n"),
    ("        foreach (string asset in BearAssets.Concat(WolfAssets).Concat(BoarAssets))\n",
     "        foreach (string asset in BearAssets.Concat(WolfAssets).Concat(CrocodileAssets).Concat(SnakeAssets).Concat(BoarAssets))\n"),
    ("            FoodSource.Bear => BEAR_STRIDE,\n",
     "            FoodSource.Bear => BEAR_STRIDE,\n"
     "            FoodSource.Crocodile => CROCODILE_STRIDE,\n"
     "            FoodSource.Snake => SNAKE_STRIDE,\n"),
    ("    private void AddFallen(int x, int y, WildAnimal animal)\n"
     "    {\n"
     "        if (animal is null || _wolfSprites.Length == 0)\n"
     "            return;\n"
     "        _fallen.Add(new FallenAnimal\n"
     "        {\n"
     "            Sprite = _wolfSprites[animal.Look % _wolfSprites.Length],\n",
     "    private void AddFallen(FoodSource kind, int x, int y, WildAnimal animal)\n"
     "    {\n"
     "        // WT: die Schlange sinkt mit ihrem eigenen Bild und ihrer Breite, sonst wie der Wolf.\n"
     "        Texture2D[] sprites = kind == FoodSource.Snake ? _snakeSprites : _wolfSprites;\n"
     "        if (animal is null || sprites.Length == 0)\n"
     "            return;\n"
     "        _fallen.Add(new FallenAnimal\n"
     "        {\n"
     "            Sprite = sprites[animal.Look % sprites.Length],\n"),
    ("            Width = WOLF_WIDTH * tileMap.TileSize,\n",
     "            Width = (kind == FoodSource.Snake ? SNAKE_WIDTH : WOLF_WIDTH) * tileMap.TileSize,\n"),
]

# --------------------------------------------------------------------------------------------
# WT6 TiereZeichnen.cs + LadenInhalte.cs
# --------------------------------------------------------------------------------------------
WT6_ZEICHNEN = [
    ("        FoodSource.Wolf => _wolfSprites,\n",
     "        FoodSource.Wolf => _wolfSprites,\n"
     "        FoodSource.Crocodile => _crocodileSprites,\n"
     "        FoodSource.Snake => _snakeSprites,\n"),
    ("            FoodSource.Bear => _bearMeat,\n",
     "            FoodSource.Bear => _bearMeat,\n"
     "            FoodSource.Crocodile => _crocodileMeat,\n"),
    ("            FoodSource.Wolf => WOLF_WIDTH,\n",
     "            FoodSource.Wolf => WOLF_WIDTH,\n"
     "            FoodSource.Crocodile => CROCODILE_WIDTH,\n"
     "            FoodSource.Snake => SNAKE_WIDTH,\n"),
]
WT6_LADEN = [
    ("            (FoodSource.Bear, \"Tiere/fleisch_baer\"),\n",
     "            (FoodSource.Bear, \"Tiere/fleisch_baer\"),\n"
     "            (FoodSource.Crocodile, \"Tiere/fleisch_krokodil\"),\n"),
]

# --------------------------------------------------------------------------------------------
# WT7 tools/spielablauf/Pruefungen.Landart.cs
# --------------------------------------------------------------------------------------------
WT7 = [
    ("                                    if (kt.Food is FoodSource.Sheep or FoodSource.Deer or FoodSource.Boar or FoodSource.Rabbit\n"
     "                                        or FoodSource.Bear or FoodSource.Wolf)\n",
     "                                    if (kt.Food.IsWild())   // WT: auch Krokodil und Schlange\n"),
]


def ersetzungen(datei: str, liste) -> str:
    """Prüft jeden SUCHTEXT gegen die Datei (genau einmal, nacheinander angewendet) und baut den Prompt-Teil."""
    text = (WURZEL / datei).read_text(encoding="utf-8")
    teile = []
    for i, (alt, neu) in enumerate(liste, 1):
        n = text.count(alt)
        if n != 1:
            sys.exit(f"{datei}: SUCHTEXT {i} kommt {n}-mal vor:\n{alt}")
        text = text.replace(alt, neu)
        teile.append(f"ERSETZUNG {i}\nSUCHTEXT:\n{alt.rstrip(chr(10))}\n\nERSATZ:\n{neu.rstrip(chr(10))}\n")
    return "\n".join(teile)


def auftrag(tid, titel, dateien, verify, max_turns=None):
    """dateien: Liste (pfad, ersetzungen)."""
    kopf = f"Aufgabe {tid}: {titel}. "
    teile = []
    for pfad, liste in dateien:
        teile.append(f"Datei {pfad} (NICHT lesen): {len(liste)} Ersetzungen mit replace_in_file, in dieser "
                     f"Reihenfolge. Jeder SUCHTEXT kommt genau einmal vor; übernimm SUCHTEXT und ERSATZ Zeichen für "
                     f"Zeichen (Einrückung mit Leerzeichen).\n\n" + ersetzungen(pfad, liste))
    gesamt = sum(len(l) for _, l in dateien)
    return {
        "id": tid, "title": "Wüstentiere: " + titel, "auto": False,
        "max_turns": max_turns or gesamt + 4, "think": "low", "context_files": [],
        "allow_write": [p for p, _ in dateien],
        "verify": verify,
        "prompt": kopf + "\n\n".join(teile) + "\n" + KURZ,
    }


def alle():
    f = lambda filt: TEST + f' --filter "{filt}"'
    return [
        auftrag("WT1", "Krokodil und Schlange als Arten (Tile.cs)", [(CORE + "Data/Tile.cs", WT1)],
                [BAU, f(ALT)]),
        auftrag("WT2", "Einstellungen und Kartenstile (MapSettings.cs)", [(CORE + "Data/MapSettings.cs", WT2)],
                [BAU, f(ALT + "|FullyQualifiedName~SeenTests")]),
        auftrag("WT3", "Aufstellen, Wandern, Beißen, Erlegen (TileMap.Raubtiere.cs)",
                [(CORE + "Data/TileMap.Raubtiere.cs", WT3)],
                [BAU, f("(FullyQualifiedName~WuestentiereTests&FullyQualifiedName!~Stand_)|" + ALT)]),
        auftrag("WT4", "Laden, Aas, Abräumen (TileMap.cs)", [(CORE + "Data/TileMap.cs", WT4)],
                [BAU, f("FullyQualifiedName~WuestentiereTests|FullyQualifiedName~SaveSlotsTests|" + ALT)]),
        auftrag("WT5", "Bilder laden, Schritt, umfallende Schlange (RTSGameplayScreen.Raubtiere.cs)",
                [(CORE + "Screens/RTSGameplayScreen.Raubtiere.cs", WT5)],
                [BAU, "dotnet run --project tools/spielablauf -- raubtiere raubtieranim"]),
        auftrag("WT6", "Zeichnen und Aasstufen (TiereZeichnen.cs, LadenInhalte.cs)",
                [(CORE + "Screens/RTSGameplayScreen.TiereZeichnen.cs", WT6_ZEICHNEN),
                 (CORE + "Screens/RTSGameplayScreen.LadenInhalte.cs", WT6_LADEN)],
                [BAU, "dotnet run --project tools/spielablauf -- raubtiere raubtieranim"]),
        auftrag("WT7", "Tierdichte zählt alle Wildtiere (Pruefungen.Landart.cs)",
                [("tools/spielablauf/Pruefungen.Landart.cs", WT7)],
                ["dotnet build tools/spielablauf/Spielablauf.csproj -v q --nologo"]),
    ]


if __name__ == "__main__":
    neu = alle()
    if "--nur-pruefen" in sys.argv:
        for t in neu:
            print(t["id"], len(t["prompt"]), "Zeichen", t["verify"])
        sys.exit(0)
    pfad = WURZEL / "tools/ollama-agent/tasks.json"
    daten = json.loads(pfad.read_text(encoding="utf-8"))
    daten["tasks"] = [t for t in daten["tasks"] if not t["id"].startswith("WT")] + neu
    pfad.write_text(json.dumps(daten, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("eingetragen:", ", ".join(t["id"] for t in neu))
