using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Resource = AoE.Core.Entities.Resource;
using MarketPrices = AoE.Core.Economy.MarketPrices;
using MapGrid = AoE.Core.Map.MapGrid;
using Age = AoE.Core.Economy.Age;
using CorePosition = AoE.Core.Entities.Position;
using CorePathfinding = AoE.Core.Pathfinding.Pathfinding;
using CoreVisibility = AoE.Core.Map.VisibilitySystem;
using TileVisibility = AoE.Core.Map.TileVisibility;
using UnitEntity = AoE.Core.Entities.UnitEntity;
using BuildingEntity = AoE.Core.Entities.BuildingEntity;

namespace AgeOfEvolutions.Core.Data;
public partial class TileMap
{
    public int Width { get; set; }
    public int Height { get; set; }
    public int TileSize { get; set; }
    
    private Tile[,] tiles;
    
    // Resources - List of resource patches
    public List<Resource> Resources { get; set; } = new List<Resource>();
    
    // Units on the map
    public List<Unit> Units { get; set; } = new List<Unit>();
    
    // Buildings on the map
    public List<Building> Buildings { get; set; } = new List<Building>();

    /// <summary>
    /// Die Rohstoff-Mengen dieser Karte (Klumpen, Schafe, Fisch). Ein Menü
    /// setzt eigene Werte und erzeugt daraus eine neue Karte — die Generatoren
    /// in diesem Typ lesen nur <see cref="MapSettings"/>.
    /// </summary>
    public MapSettings Settings { get; }

    /// <summary>
    /// Der Kartenstil (Europa, Ägypten, Wiking), mit dem die Karte erzeugt wurde.
    /// Er steuert nur die Erzeugung (Boden, Seen, Inseln) und das Zeichnen
    /// (Palmen auf Ägypten); ein Spielstand merkt ihn sich im SaveGame.
    /// </summary>
    public MapStyle Style { get; }

    // Constructor
    public TileMap(int width, int height, int tileSize = 32, MapSettings settings = null,
                   MapStyle style = MapStyle.Europa, int players = 2)
        : this(width, height, tileSize, settings, style, true, players)
    {
    }

    /// <summary>
    /// Gemeinsamer Konstruktor: <paramref name="generate"/> true erzeugt eine zufällige
    /// Karte, false eine leere Karte (CreateBlank). <paramref name="players"/> Spieler (2 bis 8)
    /// bekommen je einen Startplatz.
    /// </summary>
    private TileMap(int width, int height, int tileSize, MapSettings settings, MapStyle style, bool generate, int players = 2)
    {
        if (players < 2 || players > Player.MAX_PLAYERS)
            throw new ArgumentOutOfRangeException(nameof(players), players, "2 bis 8 Spieler");
        _starts = new (int x, int y)[players];
        Array.Fill(_starts, (3, 3));
        Width = width;
        Height = height;
        TileSize = tileSize;
        Settings = settings ?? MapSettings.Default;
        Style = style;
        tiles = new Tile[width, height];
        if (generate)
        {
            InitializeRandomMap();
            // Den erzeugten Boden festhalten - die Wiese ändert sich danach nicht mehr (G15).
            RememberGround();
        }
        else
        {
            // Leere Karte: jede Kachel ist Wiese, keine Zufallserzeugung.
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    tiles[x, y] = new Tile(x, y, TileType.Grassland) { Changes = _walkChanges };
                }
            }
        }
    }

    /// <summary>
    /// Eine leere Karte für einen Spielstand, ohne Zufallserzeugung.
    /// VERTRAG: Width, Height und TileSize wie übergeben, Settings = <paramref name="settings"/>
    /// oder MapSettings.Default; Style = <paramref name="style"/> (davon hängt das Klima ab: kein
    /// Schnee auf Ägypten); jede Kachel ist new Tile(x, y, TileType.Grassland); keine
    /// Einheiten, keine Gebäude, keine Tiere (SheepCount, DeerCount, RabbitCount, BoarCount 0).
    /// InitializeRandomMap läuft NICHT. Dafür ein privater Konstruktor
    /// TileMap(int width, int height, int tileSize, MapSettings settings, bool generate), den der
    /// öffentliche Konstruktor mit generate = true aufruft.
    /// </summary>
    public static TileMap CreateBlank(int width, int height, int tileSize, MapSettings settings,
                                      MapStyle style = MapStyle.Europa)
        => new TileMap(width, height, tileSize, settings, style, generate: false);

    /// <summary>
    /// Merkt sich nach der Kartenerzeugung den Boden jeder Kachel (Tile.GroundType, G15):
    /// fällt später ein Baum oder ist ein Steinbruch leer, ändert sich die Wiese darunter
    /// nicht. Der Konstruktor ruft es mit generate true direkt nach InitializeRandomMap auf.
    /// VERTRAG: für jede Kachel tile.GroundType = tile.Type.
    /// </summary>
    private void RememberGround()
    {
        // Den Boden der Kartenerzeugung festhalten (G15): die Wiese ändert sich danach nicht mehr.
        foreach (var tile in tiles)
            tile.GroundType = tile.Type;
    }

    /// <summary>
    /// Baut die Wander-Bestände der Tiere aus den Kacheln neu auf (nach dem Laden eines Spielstands).
    /// VERTRAG: leert _sheepCoords, _deerCoords, _rabbitCoords, _boarCoords, _bearCoords, _wolfCoords
    /// und _claimed; geht dann alle Kacheln durch (x außen, y innen, je aufsteigend) und trägt jede
    /// Kachel mit Food Sheep in _sheepCoords, Deer in _deerCoords, Rabbit in _rabbitCoords, Boar in
    /// _boarCoords, Bear in _bearCoords und Wolf in _wolfCoords ein (RT). Andere Kacheln bleiben außen vor.
    /// </summary>
    public void RebuildWildAnimals()
    {
        // Alte Bestände und Reservierungen verwerfen, dann aus den Kacheln neu aufbauen.
        _sheepCoords.Clear();
        _deerCoords.Clear();
        _rabbitCoords.Clear();
        _boarCoords.Clear();
        _bearCoords.Clear();
        _wolfCoords.Clear();
        _crocodileCoords.Clear();
        _snakeCoords.Clear();
        _cattleCoords.Clear();
        _leopardCoords.Clear();
        _claimed.Clear();

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                var t = tiles[x, y];
                switch (t.Food)
                {
                    case FoodSource.Sheep:
                        _sheepCoords.Add((x, y));
                        break;
                    case FoodSource.Deer:
                        // F11: ältere Stände kennen keine Reh-Lebenspunkte - ein lebendes Reh
                        // bekommt sie jetzt, sonst wäre es beim Laden bereits erlegt.
                        if (t.Animal is { Slaughtered: false } reh && reh.Health <= 0)
                            reh.Health = Settings.DeerHealth;
                        _deerCoords.Add((x, y));
                        break;
                    case FoodSource.Rabbit:
                        _rabbitCoords.Add((x, y));
                        break;
                    case FoodSource.Boar:
                        if (t.Animal is { Slaughtered: false } eber && eber.Health <= 0)
                            eber.Health = Settings.BoarHealth;
                        _boarCoords.Add((x, y));
                        break;
                    case FoodSource.Bear:
                        _bearCoords.Add((x, y));
                        break;
                    case FoodSource.Wolf:
                        _wolfCoords.Add((x, y));
                        break;
                    case FoodSource.Crocodile:
                        _crocodileCoords.Add((x, y));
                        break;
                    case FoodSource.Snake:
                        _snakeCoords.Add((x, y));
                        break;
                    case FoodSource.Cattle:
                        _cattleCoords.Add((x, y));
                        break;
                    case FoodSource.Leopard:
                        _leopardCoords.Add((x, y));
                        break;
                }
            }
        }
    }

    // Initialize a random map
    // Zufallszahlengenerator für Kartengenerierung (vorher: DateTime.Now.Ticks % Range
    // → in einer eng takteten Schleife nahezu konstante Werte, alle Flecken übereinander)
    private readonly Random _random = TestSeed is int seed ? new Random(seed) : new Random();
    
    private void InitializeRandomMap()
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                tiles[x, y] = new Tile(x, y, GetRandomTileType(x, y)) { Changes = _walkChanges };
            }
        }

        if (Style == MapStyle.Wiking)
        {
            // Wiking: der Boden ist Wasser, das Land sind Inseln. Die Startinseln
            // stehen auf diagonal gegenüberliegenden Ecken, die Startplätze darauf.
            // Keine Brücken (Nutzer 2026-11-07): von Insel zu Insel geht es nur mit
            // dem Transportschiff aus dem Hafen.
            PlaceIslands();
            ChooseStartPositionsOnIslands();
            AddResourcePatches();
            PlaceStartingPositions();
            PlacePredators();
            return;
        }

        // Startplätze zuerst würfeln (SZ1) - Seen, Klumpen und Wild umgehen sie.
        ChooseStartPositions();

        // Add resource patches
        AddResourcePatches();

        // Place starting positions
        PlaceStartingPositions();

        // Bären und Wölfe zuletzt: dann stehen die Stadtzentren, und die Raubtiere halten
        // auch von ihnen Abstand (RT)
        PlacePredators();
    }
    
    private TileType GetRandomTileType(int x, int y)
    {
        // Nahezu reine Graskarte: nur einzelne Bäume,
        // keine Rohstoff-Kacheln (die kommen als Klumpen in AddResourcePatches).
        // Graue Deko-Felsen gibt es nicht mehr – sie sahen aus wie Stein, trugen aber nie eine Ressource.
        // Ortsfester Hash, damit dieselbe Karte reproduzierbar bleibt.
        //
        // unchecked + Vorzeichenbit ausmaskieren ist hier zwingend: die
        // Multiplikation läuft ab x = 30 über int.MaxValue und wird negativ,
        // und % liefert in C# bei negativem Dividenden ein negatives Ergebnis.
        // Damit traf 'rand < 4' immer zu — die Spalten x = 30..58 waren zu
        // 100 % Wald und der Waldanteil lag bei 47,8 % statt bei 4 %.
        int hash = unchecked(x * 73856093) ^ unchecked(y * 19349663);
        int rand = (hash & 0x7FFFFFFF) % 100;

        if (Style == MapStyle.Wiking)
            return TileType.Water;
        if (Style == MapStyle.Egypten)
            return rand < 15 ? TileType.Grassland : TileType.Sand;
        if (rand < 4) return TileType.Forest;
        return TileType.Grassland;
    }

    // --- Wiking: Inseln, nur per Schiff verbunden ---------------------------

    /// <summary>Alle Inseln der Wiking-Karte (inkl. der beiden Startinseln an den
    /// diagonalen Ecken), in der Reihenfolge der Erzeugung — die Startinseln
    /// stehen auf den ersten beiden Plätzen.</summary>
    private List<(int x, int y, int radius)> _islands = new();

    /// <summary>
    /// Anteil der Kacheln, die Land sind (0..1) - auf der Wiking-Karte nach PlaceIslands gemessen,
    /// sonst 1. Die Zahl der Herden und Rudel richtet sich danach (<see cref="LandScaled"/>).
    /// </summary>
    private float _landShare = 1f;

    /// <summary>
    /// Wie viele von <paramref name="n"/> Herden oder Rudeln die Karte trägt: auf der Wiking-Karte
    /// nur der Landanteil (Nutzer 2026-11-07: „achte darauf das auf den inseln nicht zu viele Tiere
    /// sind“ - die Mengen gelten für eine Landkarte, die Inseln sind aber nur ein Viertel davon),
    /// gerundet, mindestens <paramref name="atLeast"/> (höchstens n); sonst n.
    /// </summary>
    private int LandScaled(int n, int atLeast = 0)
        => Style == MapStyle.Wiking ? Math.Max(Math.Min(atLeast, n), (int)Math.Round(n * _landShare)) : n;

    /// <summary>Wasserkacheln, die zwischen zwei Inseln mindestens liegen (Nutzer
    /// 2026-11-07: „Die Inseln müssen komplett von Wasser umgeben sein und man wird
    /// nur mit Booten von einer zur nächsten Insel kommen“).</summary>
    public const int ISLAND_GAP = 3;

    /// <summary>Wasserkacheln, die mindestens zwischen einer Insel und dem Kartenrand liegen.</summary>
    public const int ISLAND_EDGE = 2;

    /// <summary>
    /// Radius der beiden Startinseln: 22 % der kürzeren Kartenseite, 6 bis 24 Kacheln —
    /// auf der Standardkarte (120 × 68) 15. Darauf passt ein ganzes Dorf: Stadtzentrum,
    /// Startrohstoffe, Häuser, Lager, Kaserne, Schießstand, Stall und Hafen, jedes mit einer
    /// Kachel Abstand. Mit 16 % (Radius 11, rund 380 Kacheln) war die Insel nach Häusern und
    /// Lagern voll, und die KI fand keinen Platz mehr für die Kaserne (gemessen 2026-11-07:
    /// This is Sparta blieb mit 60 Dorfbewohnern in der Dunklen Zeit).
    /// </summary>
    public static int StartIslandRadius(int width, int height)
        => Math.Clamp((int)Math.Round(Math.Min(width, height) * 0.22), 6, 24);

    /// <summary>
    /// Stempelt das Land der Wiking-Karte: die beiden Startinseln auf diagonal
    /// gegenüberliegenden Ecken (<see cref="StartIslandRadius"/>) und die zusätzlichen
    /// Inseln aus <see cref="MapSettings.IslandsMin"/> bis <see cref="MapSettings.IslandsMax"/>
    /// (Radien aus IslandRadiusMin/Max), verteilt über die Karte.
    /// VERTRAG: jede Insel ist ein weicher Kreis aus Wiese (InSoftCircle reicht höchstens
    /// Radius + 0,5 weit); zwischen zwei Inseln liegen mindestens <see cref="ISLAND_GAP"/>
    /// Wasserkacheln (Mittenabstand ≥ r1 + r2 + ISLAND_GAP + 1), zum Kartenrand mindestens
    /// <see cref="ISLAND_EDGE"/> (Mitte ≥ r + ISLAND_EDGE + 1 vom Rand). Eine Insel, die
    /// keinen Platz findet, entfällt - solange noch keine IslandsMin zusätzlichen stehen, versucht
    /// sie es vorher mit kleinerem Radius (bis 3); die Startinseln schrumpfen auf sehr kleinen
    /// Karten, bis sie sich nicht berühren. Danach behält jede Insel nur ihr größtes
    /// zusammenhängendes Stück (vier Richtungen, wie LandRegion), und jedes Stück unter
    /// <see cref="ISLAND_MIN_TILES"/> Kacheln wird wieder Wasser: der ausgefranste Rand lässt sonst
    /// Kacheln über Eck stehen, die als eigene Insel zählen und zu Fuß nicht erreichbar sind - so
    /// gibt es genau so viele Landmassen wie Inseln.
    /// </summary>
    private void PlaceIslands()
    {
        if (_starts.Length > 2)
            PlaceStartIslandRing();
        else
            PlaceStartIslandPair();

        int count = _random.Next(Settings.IslandsMin, Settings.IslandsMax + 1);
        // Die Gesamtzahl der Inseln bleibt: mehr Startinseln, weniger zusätzliche (mindestens IslandsMin)
        count = Math.Max(Settings.IslandsMin, count - (_starts.Length - 2));
        int placed = 0;
        for (int i = 0; i < count; i++)
        {
            int r = _random.Next(Settings.IslandRadiusMin, Settings.IslandRadiusMax + 1);
            // Die Mindestzahl muss stehen: wer keinen Platz findet, versucht es kleiner
            int smallest = placed < Settings.IslandsMin ? 3 : r;
            for (; r >= smallest; r--)
            {
                if (TryPlaceIsland(r))
                {
                    placed++;
                    break;
                }
            }
        }
        foreach (var (cx, cy, r) in _islands)
            StampLand(cx, cy, r);
        RemoveLandSpecks();
        int landTiles = 0;
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (tiles[x, y].Type != TileType.Water) landTiles++;
        _landShare = landTiles / (float)Math.Max(1, Width * Height);
    }

    /// <summary>
    /// Mehr als zwei Startinseln, gleichmäßig auf einem Ring (<see cref="RingPlaces"/>). Alle sind gleich
    /// groß: so groß wie zu zweit, oder so viel kleiner, dass ISLAND_GAP Wasser dazwischen liegt.
    /// </summary>
    private void PlaceStartIslandRing()
    {
        for (int rs = StartIslandRadius(Width, Height); ; rs--)
        {
            int edge = rs + ISLAND_EDGE + 1;
            double need = 2 * rs + ISLAND_GAP + 1;
            for (int attempt = 0; attempt < 20; attempt++)
            {
                var places = RingPlaces(_starts.Length, edge, Math.Max(edge, Width - 1 - edge), edge, Math.Max(edge, Height - 1 - edge));
                if (MinDistance(places) < need && rs > 3)
                    continue;
                foreach (var (x, y) in places)
                    _islands.Add((x, y, rs));
                return;
            }
        }
    }

    /// <summary>Zwei Startinseln auf diagonal gegenüberliegenden Ecken.</summary>
    private void PlaceStartIslandPair()
    {
        int rs = StartIslandRadius(Width, Height);
        int jitter = Math.Max(1, Math.Min(Width, Height) / 30);
        (int x, int y) a, b;
        while (true)
        {
            int rand = rs + ISLAND_EDGE + 1;
            a = (rand + _random.Next(0, jitter + 1), rand + _random.Next(0, jitter + 1));
            b = (Width - 1 - rand - _random.Next(0, jitter + 1), Height - 1 - rand - _random.Next(0, jitter + 1));
            double dx = a.x - b.x, dy = a.y - b.y;
            if (Math.Sqrt(dx * dx + dy * dy) >= 2 * rs + ISLAND_GAP + 1 || rs <= 3)
                break;
            rs--;   // sehr kleine Karte: Startinseln verkleinern, bis Wasser dazwischen liegt
        }
        _islands.Add((a.x, a.y, rs));
        _islands.Add((b.x, b.y, rs));
    }

    /// <summary>Landstücke mit weniger Kacheln sind keine Insel, sondern Splitter (PlaceIslands).</summary>
    public const int ISLAND_MIN_TILES = 8;

    /// <summary>Behält je Insel aus _islands nur das größte Landstück (vier Richtungen) und macht
    /// alle anderen sowie jedes unter ISLAND_MIN_TILES Kacheln zu Wasser.</summary>
    private void RemoveLandSpecks()
    {
        var seen = new bool[Width, Height];
        var pieces = new List<List<(int x, int y)>>();
        var queue = new Queue<(int x, int y)>();
        for (int sx = 0; sx < Width; sx++)
        {
            for (int sy = 0; sy < Height; sy++)
            {
                if (seen[sx, sy] || tiles[sx, sy].Type == TileType.Water) continue;
                var piece = new List<(int x, int y)>();
                pieces.Add(piece);
                seen[sx, sy] = true;
                queue.Enqueue((sx, sy));
                while (queue.Count > 0)
                {
                    var (x, y) = queue.Dequeue();
                    piece.Add((x, y));
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                        if (seen[nx, ny] || tiles[nx, ny].Type == TileType.Water) continue;
                        seen[nx, ny] = true;
                        queue.Enqueue((nx, ny));
                    }
                }
            }
        }

        // Jedes Stück gehört zu der Insel, in deren Kreis es am tiefsten hineinreicht (über alle seine
        // Kacheln; nach der ersten allein verschwand eine ganze Startinsel, sobald an der anderen ein
        // Waldzipfel zu ihr hin wuchs) - der mit dem kleinsten Abstand zur Mitte minus Radius (zwischen zwei Inseln liegen ISLAND_GAP
        // Wasserkacheln; nach der Mitte allein gewönne neben einer großen Insel die kleine)
        var keep = new Dictionary<int, List<(int x, int y)>>();
        foreach (var piece in pieces)
        {
            if (piece.Count < ISLAND_MIN_TILES) continue;
            int owner = Enumerable.Range(0, _islands.Count)
                .OrderBy(i => piece.Min(p => Math.Sqrt((_islands[i].x - p.x) * (_islands[i].x - p.x) + (_islands[i].y - p.y) * (_islands[i].y - p.y))) - _islands[i].radius)
                .DefaultIfEmpty(-1).First();
            if (!keep.TryGetValue(owner, out var best) || piece.Count > best.Count)
                keep[owner] = piece;
        }
        var kept = new HashSet<List<(int x, int y)>>(keep.Values);
        foreach (var piece in pieces)
        {
            if (kept.Contains(piece)) continue;
            foreach (var (x, y) in piece)
            {
                var t = tiles[x, y];
                t.Type = TileType.Water;
                t.ResourceType = null;
                t.ResourceAmount = 0;
                t.Food = FoodSource.None;
                t.Walkable = false;
                t.Buildable = false;
            }
        }
        _regionsDirty = true;
    }

    /// <summary>Sucht in bis zu 60 Würfen einen Platz für eine Insel mit Radius r (Abstand zu
    /// Rand und Inseln wie in <see cref="PlaceIslands"/>) und merkt sie sich.</summary>
    private bool TryPlaceIsland(int r)
    {
        int rand = r + ISLAND_EDGE + 1;
        if (Width - 1 - rand < rand || Height - 1 - rand < rand) return false;
        for (int tries = 0; tries < 60; tries++)
        {
            int cx = _random.Next(rand, Width - rand);
            int cy = _random.Next(rand, Height - rand);
            if (IslandConflict(cx, cy, r)) continue;
            _islands.Add((cx, cy, r));
            return true;
        }
        return false;
    }

    /// <summary>Kommt die Insel einer vorhandenen zu nahe (weniger als
    /// <see cref="ISLAND_GAP"/> Wasserkacheln dazwischen)?</summary>
    private bool IslandConflict(int cx, int cy, int r)
    {
        foreach (var (ox, oy, oradius) in _islands)
        {
            double dx = cx - ox, dy = cy - oy;
            if (Math.Sqrt(dx * dx + dy * dy) < r + oradius + ISLAND_GAP + 1) return true;
        }
        return false;
    }

    /// <summary>Stempelt eine Insel: weicher Kreis aus Wiese (begehbar, bebaubar)
    /// ohne Ressourcen — Wasser und Sand darunter bleiben, was nicht getroffen
    /// wird, berührt.</summary>
    private void StampLand(int cx, int cy, int radius)
    {
        for (int x = cx - radius; x <= cx + radius; x++)
        {
            for (int y = cy - radius; y <= cy + radius; y++)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                if (!InSoftCircle(x, y, cx, cy, radius, _random)) continue;
                var t = tiles[x, y];
                t.Type = TileType.Grassland;
                t.ResourceType = null;
                t.ResourceAmount = 0;
                t.Food = FoodSource.None;
                t.Walkable = true;
                t.Buildable = true;
            }
        }
    }

    /// <summary>
    /// Die Startplätze der Wiking-Karte: das 4 × 4-Stadtzentrum steht mittig auf seiner
    /// Startinsel (linke obere Ecke = Inselmitte − 2, höchstens eine Kachel daneben) —
    /// so liegen ClearStartArea, die Dorfbewohner und die Startrohstoffe
    /// (<see cref="PlaceIslandStartResources"/>) auf der Insel. Die zwei Startinseln liegen
    /// auf diagonalen Ecken, ihr Abstand übersteigt damit die halbe Kartenbreite (SZ1).
    /// </summary>
    private void ChooseStartPositionsOnIslands()
    {
        (int x, int y) Pick((int x, int y, int radius) island)
        {
            int px = island.x - 2 + _random.Next(-1, 2);
            int py = island.y - 2 + _random.Next(-1, 2);
            return (Math.Clamp(px, 0, Math.Max(0, Width - 4)), Math.Clamp(py, 0, Math.Max(0, Height - 4)));
        }
        for (int i = 0; i < _starts.Length; i++)
            _starts[i] = Pick(_islands[i]);
    }

    /// <summary>
    /// Startrohstoffe der Wiking-Karte: Steinbruch, Goldmine und zwei kleine Wälder wie
    /// <see cref="PlaceStartResources"/>, aber dichter am Stadtzentrum, damit sie auf der
    /// Startinsel bleiben (Abstand der Mitten Inselradius − 3, 5 bis 8 — außerhalb der
    /// Startzone). Anders als PlaceStartCluster macht diese Fassung kein Wasser zu Land:
    /// ein Klumpen, der über das Ufer ragt, wird nur kleiner, und keine Brücke entsteht.
    /// VERTRAG (zusätzlich): jeder der vier Klumpen landet mit mindestens
    /// <see cref="ISLAND_START_MIN_TILES"/> Kacheln auf der Insel und außerhalb der Startzone
    /// (ClearStartArea). Reicht die bevorzugte Stelle dafür nicht (kleine Startinsel auf der
    /// Testkarte), kommen die übrigen sieben Himmelsrichtungen und kleinere Abstände (bis 4) dran;
    /// Kacheln, die schon eine andere Ressource tragen, zählen dabei nicht als frei (ein Fischschwarm schon). Findet sich so
    /// keine Stelle, ragt der Klumpen in dieselben Richtungen ins Wasser und macht es zu Land (Wald,
    /// Fels, Gold) - nur wo im Umkreis von 5 Kacheln um seine Mitte kein Land einer anderen Insel
    /// liegt, damit keine Landbrücke entsteht; was er dabei abgetrennt im Wasser lässt, wird wieder
    /// Wasser (RemoveLandSpecks). Gezählt werden nur Kacheln, die mit der Startinsel zusammenhängen.
    /// </summary>
    private void PlaceIslandStartResources(int tcX, int tcY, int dirX, int dirY, int islandRadius)
    {
        int mx = tcX + 2, my = tcY + 2;
        int d = Math.Max(5, Math.Min(8, islandRadius - 3));
        int w = Math.Max(4, d - 2);
        // Bevorzugte Richtungen wie zuvor: Stein fast waagerecht, Gold fast senkrecht, die
        // Wälder auf den beiden Diagonalen
        StampNearStart(mx, my, (dirX * d, -dirY), d, TileType.Mountain, Resource.Stone, STONE_AMOUNT, tcX, tcY);
        StampNearStart(mx, my, (-dirX, dirY * d), d, TileType.GoldMine, Resource.Gold, GOLD_AMOUNT, tcX, tcY);
        StampNearStart(mx, my, (dirX, dirY), w, TileType.Forest, Resource.Wood, FOREST_AMOUNT, tcX, tcY);
        StampNearStart(mx, my, (-dirX, -dirY), w, TileType.Forest, Resource.Wood, FOREST_AMOUNT, tcX, tcY);
    }

    /// <summary>So viele Kacheln eines Startrohstoffs liegen auf der Wiking-Startinsel mindestens.</summary>
    public const int ISLAND_START_MIN_TILES = 4;

    /// <summary>
    /// Stempelt einen Startklumpen (Radius 2) in Richtung <paramref name="prefer"/> im Abstand
    /// <paramref name="distance"/> von (mx, my) - oder, wenn dort nicht genug Insel frei ist, an der
    /// nächstbesten Stelle (Vertrag in PlaceIslandStartResources).
    /// </summary>
    private void StampNearStart(int mx, int my, (int x, int y) prefer, int distance, TileType type,
                                Resource resource, int amount, int tcX, int tcY)
    {
        bool InStart(int x, int y) => x >= tcX - 2 && x <= tcX + 5 && y >= tcY - 2 && y <= tcY + 5;
        int Count(int cx, int cy, Func<Tile, bool> ok)
        {
            int n = 0;
            for (int x = cx - 2; x <= cx + 2; x++)
                for (int y = cy - 2; y <= cy + 2; y++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= 4 && !InStart(x, y)
                        && GetTile(x, y) is { } t && ok(t))
                        n++;
            return n;
        }
        // Die Nummern der Landmassen ändern sich, wenn neues Land entsteht - immer frisch fragen
        bool OnHome(int x, int y) => LandRegion(x, y) is var r && r != 0 && r == LandRegion(mx, my);

        bool Foreign(int cx, int cy, int gap)
        {
            for (int x = cx - gap; x <= cx + gap; x++)
                for (int y = cy - gap; y <= cy + gap; y++)
                    if (LandRegion(x, y) != 0 && !OnHome(x, y))
                        return true;
            return false;
        }

        double angle0 = Math.Atan2(prefer.y, prefer.x);
        // Erst nur auf Land; dann darf der Klumpen ins Wasser ragen, 5 Kacheln vor jeder anderen
        // Insel; zuletzt bis auf 3 heran (der Klumpen reicht 2 weit, es bleibt Wasser dazwischen)
        foreach (int gap in new[] { 0, 5, 3 })
        {
            bool overWater = gap > 0;
            for (int dist = distance; dist >= 4; dist--)
            {
                for (int k = 0; k < 8; k++)
                {
                    // Die bevorzugte Richtung zuerst, dann abwechselnd links und rechts davon
                    int step = (k + 1) / 2 * (k % 2 == 1 ? 1 : -1);
                    double angle = angle0 + step * Math.PI / 4;
                    // Chebyshev-Abstand wie früher (mx ± d, my ± d), nicht euklidisch - sonst
                    // rückten die Wälder auf der Diagonale in die Startzone
                    double c = Math.Cos(angle), s = Math.Sin(angle);
                    double scale = dist / Math.Max(Math.Abs(c), Math.Abs(s));
                    int cx = mx + (int)Math.Round(c * scale);
                    int cy = my + (int)Math.Round(s * scale);
                    if (overWater)
                    {
                        if (Foreign(cx, cy, gap)
                            || Count(cx, cy, t => t.Building == null
                                                  && (t.ResourceType == null || t.ResourceType == resource
                                                      || t.Food == FoodSource.Fish))   // der Schwarm weicht
                               < ISLAND_START_MIN_TILES + 1)
                            continue;
                    }
                    else if (Count(cx, cy, t => t.Type != TileType.Water && t.Building == null
                                                && (t.ResourceType == null || t.ResourceType == resource))
                             < ISLAND_START_MIN_TILES + 1)
                        continue;
                    StampResource(cx, cy, 2, type, resource, amount, overWater, keepOthers: true);
                    if (overWater)
                        RemoveLandSpecks();   // abgetrennte Kacheln im Wasser wieder zu Wasser
                    if (Count(cx, cy, t => t.Type == type && OnHome(t.X, t.Y)) >= ISLAND_START_MIN_TILES)
                        return;
                }
            }
        }
    }

    // --- Landmassen und Gewässer -------------------------------------------

    private int[,] _landRegion;
    private int[,] _waterRegion;
    private bool _regionsDirty = true;

    /// <summary>Meldet, dass sich Land und Wasser geändert haben (Spielstand, Prüfungen,
    /// die Kacheln umbauen); die nächste Abfrage rechnet die Regionen neu.</summary>
    public void InvalidateRegions() => _regionsDirty = true;

    /// <summary>
    /// Nummer der Landmasse unter (x, y): zusammenhängende Kacheln, die kein Wasser sind
    /// (vier Richtungen, wie die Wegsuche), tragen dieselbe Nummer ab 1 — auf der Wiking-Karte
    /// eine je Insel. Wasser und Orte außerhalb der Karte liefern 0. Gebäude, Wald und Felsen
    /// zählen zum Land (die Region sagt, was ohne Schiff überhaupt erreichbar sein kann).
    /// </summary>
    public int LandRegion(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return 0;
        EnsureRegions();
        return _landRegion[x, y];
    }

    /// <summary>Nummer des Gewässers unter (x, y): zusammenhängendes Wasser (vier Richtungen)
    /// ab 1, Land und außerhalb 0. Ein Schiff erreicht nur Kacheln seines Gewässers.</summary>
    public int WaterRegion(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return 0;
        EnsureRegions();
        return _waterRegion[x, y];
    }

    /// <summary>Liegen beide Kacheln auf derselben Landmasse (beide Land)?</summary>
    public bool SameLand(int ax, int ay, int bx, int by)
    {
        int a = LandRegion(ax, ay);
        return a != 0 && a == LandRegion(bx, by);
    }

    private void EnsureRegions()
    {
        if (!_regionsDirty && _landRegion != null) return;
        _landRegion = new int[Width, Height];
        _waterRegion = new int[Width, Height];
        int land = 0, water = 0;
        var queue = new Queue<(int x, int y)>();
        for (int sx = 0; sx < Width; sx++)
        {
            for (int sy = 0; sy < Height; sy++)
            {
                bool isWater = tiles[sx, sy].Type == TileType.Water;
                var regions = isWater ? _waterRegion : _landRegion;
                if (regions[sx, sy] != 0) continue;
                int id = isWater ? ++water : ++land;
                regions[sx, sy] = id;
                queue.Enqueue((sx, sy));
                while (queue.Count > 0)
                {
                    var (x, y) = queue.Dequeue();
                    foreach (var (dx, dy) in FourDirs)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                        if (regions[nx, ny] != 0 || (tiles[nx, ny].Type == TileType.Water) != isWater) continue;
                        regions[nx, ny] = id;
                        queue.Enqueue((nx, ny));
                    }
                }
            }
        }
        _regionsDirty = false;
    }

    private static readonly (int dx, int dy)[] FourDirs = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    // --- Naturformen ------------------------------------------------------
    
    // Weicher Kreis (Radius^2-Dämpfung an den Rändern), wie natürliche Seen.
    private bool InSoftCircle(int x, int y, int cx, int cy, float radius, Random rng)
    {
        int dx = x - cx, dy = y - cy;
        float dist = (float)Math.Sqrt(dx * dx + dy * dy);
        if (dist < radius - 1.5f) return true;
        if (dist > radius + 0.5f) return false;
        return rng.NextDouble() < 0.5;
    }
    
    private void AddLakes()
    {
        int count = _random.Next(Settings.LakesMin, Settings.LakesMax + 1);
        for (int i = 0; i < count; i++)
        {
            // Kein See in die Startzonen: ClearStartArea räumte ihn danach zu einem
            // Quadrat aus Wiese aus, mit schnurgeraden Ufern und Stränden. Ein See,
            // der hineinreicht, wird neu ausgewürfelt
            // Radius 3 bis 5 Kacheln mal LakeScale (Europa 1,4); reach ist der ganzzahlige
            // Umkreis, bis zu dem der weiche Rand reichen kann
            float r;
            int reach, cx, cy, tries = 0;
            do
            {
                r = _random.Next(3, 6) * Settings.LakeScale;
                reach = (int)MathF.Ceiling(r);
                cx = _random.Next(4, Width - 4 - reach);
                cy = _random.Next(4, Height - 4 - reach);
                // Passt der große See nirgends neben die Startplätze (kleine Karte, Oasen in doppelter
                // Größe), wird er nach je 20 Würfen kleiner, bis zur Grundgröße - statt auszufallen
                if (tries >= 20)
                    r = tries >= 100 ? 3f : MathF.Max(3f, r * MathF.Pow(0.8f, tries / 20));
            } while (NearStartArea(cx, cy, r) && ++tries < 120);
            if (NearStartArea(cx, cy, r))
                continue;
            reach = (int)MathF.Ceiling(r);
            for (int x = cx - reach; x <= cx + reach; x++)
            {
                for (int y = cy - reach; y <= cy + reach; y++)
                {
                    if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                    if (!InSoftCircle(x, y, cx, cy, r, _random)) continue;
                    var t = tiles[x, y];
                    t.Type = TileType.Water;
                    t.ResourceType = null;
                    t.ResourceAmount = 0;
                    // Wasser ist nicht begehbar: Walkable wird beim Kachel-
                    // Konstruktor (Wiese) einmalig gesetzt und folgt einer
                    // späten Umstellung auf Wasser nicht von selbst. Ohne
                    // diese Zeile liefen Einheiten über den See, weil die
                    // Wegsuche Walkable fragt.
                    t.Walkable = false;
                    t.Buildable = false;
                }
            }
        }
    }
    
    /// <summary>
    /// Ob ein See um (cx, cy) mit Radius r in eine der Startzonen reicht
    /// (ClearStartArea: 8 × 8 Kacheln ab zwei Kacheln vor dem Stadtzentrum) - mit
    /// Luft für den ausgefransten Rand und den Strand.
    /// </summary>
    private bool NearStartArea(int cx, int cy, float r)
    {
        foreach (var start in _starts)
        {
            float dx = cx - (start.x + 1.5f), dy = cy - (start.y + 1.5f);
            if (dx * dx + dy * dy < (r + 7f) * (r + 7f))
                return true;
        }
        return false;
    }

    // Sandstrand um jede Wasserkante (wie in AoE1). Auf der Ägypten-Karte nicht:
    // dort soll rund um das Wasser mehr Grün stehen (AddGreenBanks) - Nutzer 2026-11-07.
    private void AddBeaches()
    {
        if (Style == MapStyle.Egypten)
            return;
        bool[,] isWater = new bool[Width, Height];
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                isWater[x, y] = tiles[x, y].Type == TileType.Water;
        
        var sand = new List<(int x, int y)>();
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                if (isWater[x, y]) continue;
                if (tiles[x, y].Type != TileType.Grassland) continue;
                if (IsAdjacentWater(x, y, isWater)) sand.Add((x, y));
            }
        }
        foreach (var (x, y) in sand)
            tiles[x, y].Type = TileType.Sand;
    }
    
    private bool IsAdjacentWater(int x, int y, bool[,] water)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                int nx = x + dx, ny = y + dy;
                if (nx >= 0 && ny >= 0 && nx < Width && ny < Height && water[nx, ny])
                    return true;
            }
        return false;
    }

    // --- Ägypten: Oasen — grünes Ufer, Palmen am Wasser -----------------------

    /// <summary>
    /// Tiefe des grünen Oasenufers auf der Ägypten-Karte in Kacheln (Chebyshev):
    /// so weit vom Wasser wird Sand zu Wiese (Nutzer 2026-11-07: „und um das wasser
    /// etwas mehr grün drum herum“).
    /// </summary>
    public const int GREEN_BANK_DEPTH = 6;   // Nutzer 2026-12-25: Oasen etwa 80 % größer, vorher 4

    /// <summary>
    /// Entfernung in Kacheln (Chebyshev), innerhalb derer die Palmen auf der
    /// Ägypten-Karte das Wasser sehen dürfen (Nutzer 2026-11-07: „auf der Egypt
    /// Karte sollte in der nähe von Palmen auch meist etwas Wasser sein“).
    /// </summary>
    public const int PALM_WATER_RANGE = 3;

    /// <summary>
    /// Ägypten: das grüne Oasenufer. Sandkacheln, die in Chebyshev-Abstand
    /// <see cref="GREEN_BANK_DEPTH"/> ein Wasser tragen, werden zu Wiese. Kacheln
    /// mit Ressource oder Nahrung (Schafherden stehen auf dem Sand) bleiben. Auf der
    /// Ägypten-Karte baut <see cref="AddBeaches"/> ohnehin keinen Sandstrand, sodass
    /// das Wasser einen Wiesensaum trägt und erst dahinter die Wüste.
    /// </summary>
    private void AddGreenBanks()
    {
        var umbauen = new List<(int x, int y)>();
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                var t = tiles[x, y];
                if (t.Type != TileType.Sand) continue;
                if (t.ResourceType is not null || t.Food != FoodSource.None) continue;
                if (NearWater(x, y, GREEN_BANK_DEPTH))
                    umbauen.Add((x, y));
            }
        }
        foreach (var (x, y) in umbauen)
            tiles[x, y].Type = TileType.Grassland;
    }

    /// <summary>Ob in Chebyshev-Abstand höchstens <paramref name="dist"/> Kacheln um (x, y) eine Wasserkachel liegt.</summary>
    private bool NearWater(int x, int y, int dist)
    {
        for (int dx = -dist; dx <= dist; dx++)
        {
            for (int dy = -dist; dy <= dist; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                if (tiles[nx, ny].Type == TileType.Water)
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Ägypten: die Palmenhaine am Oasenufer. Mindestens die Hälfte der Zentren steht
    /// auf Wiese, die das Wasser in <see cref="PALM_WATER_RANGE"/> sieht („in der nähe
    /// von Palmen auch meist etwas Wasser sein“, Nutzer 2026-11-07); bleiben Uferkacheln
    /// aus, rutschen die restlichen Haine wie sonst irgendwo in die Wüste. Zentren
    /// halten wie in <see cref="PlaceClusterCenters"/> Abstand voneinander und zu den
    /// Startplätzen.
    /// </summary>
    private List<(int x, int y)> PlacePalmCenters(int count, int minSize)
    {
        var ufer = new List<(int x, int y)>();
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                if (tiles[x, y].Type != TileType.Grassland) continue;
                if (TooCloseToStart(x, y, minSize + 3)) continue;
                if (NearWater(x, y, PALM_WATER_RANGE))
                    ufer.Add((x, y));
            }
        }
        // mischen, damit nicht immer die linke obere Ecke das Ufer abräumt
        for (int i = ufer.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (ufer[i], ufer[j]) = (ufer[j], ufer[i]);
        }
        var centers = new List<(int x, int y)>();
        foreach (var (x, y) in ufer)
        {
            if (centers.Count >= count) break;
            if (centers.Any(c => Math.Abs(c.Item1 - x) + Math.Abs(c.Item2 - y) < minSize * 3)) continue;
            centers.Add((x, y));
        }
        if (centers.Count < (count + 1) / 2)
        {
            // „meist“: mindestens die Hälfte am Ufer; der Rest darf in die Wüste
            foreach (var (x, y) in PlaceClusterCenters(count - centers.Count, minSize))
                if (!centers.Any(c => Math.Abs(c.Item1 - x) + Math.Abs(c.Item2 - y) < minSize * 3))
                    centers.Add((x, y));
        }
        return centers;
    }
    
    /// <summary>So viele Palmen stehen mindestens an jeder Oase der Ägypten-Karte.</summary>
    public const int OASIS_PALMS_MIN = 6;

    /// <summary>Ab so vielen Wasserkacheln ist ein Gewässer eine Oase und kein Spritzer am ausgefransten Seerand.</summary>
    public const int OASIS_TILES_MIN = 9;

    /// <summary>
    /// Ägypten: Palmen an jeder Oase (Nutzer 2026-12-25: „da sollten dann auch immer ein paar Palmen sein in der Wasser
    /// nähe“). Hat eine Oase höchstens <see cref="PALM_WATER_RANGE"/> Kacheln vom Ufer weniger als
    /// <see cref="OASIS_PALMS_MIN"/> Palmen, kommen kleine Haine auf freie Uferwiese dazu, möglichst abseits der
    /// vorhandenen. Andere Rohstoffe und die Startplätze bleiben frei.
    /// </summary>
    private void PlaceOasisPalms()
    {
        InvalidateRegions();   // die Seen sind neu
        var shores = new Dictionary<int, HashSet<(int X, int Y)>>();
        var sizes = new Dictionary<int, int>();
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                if (WaterRegion(x, y) is not (> 0 and var lake)) continue;
                if (!shores.TryGetValue(lake, out var shore)) shores[lake] = shore = new();
                sizes[lake] = sizes.GetValueOrDefault(lake) + 1;
                for (int dx = -PALM_WATER_RANGE; dx <= PALM_WATER_RANGE; dx++)
                    for (int dy = -PALM_WATER_RANGE; dy <= PALM_WATER_RANGE; dy++)
                        if (GetTile(x + dx, y + dy) is { } t && t.Type != TileType.Water)
                            shore.Add((x + dx, y + dy));
            }
        foreach (var shore in shores.Where(s => sizes[s.Key] >= OASIS_TILES_MIN).OrderBy(s => s.Key).Select(s => s.Value))
        {
            var palms = shore.Where(p => tiles[p.X, p.Y].Type == TileType.Forest).ToList();
            var free = shore.Where(p => tiles[p.X, p.Y] is { Type: TileType.Grassland, ResourceType: null, Building: null, Food: FoodSource.None }
                                        && TreePoint(p.X, p.Y) != null && !TooCloseToStart(p.X, p.Y, 5))
                            .OrderBy(p => p).ToList();
            while (palms.Count < OASIS_PALMS_MIN && free.Count > 0)
            {
                var away = free.Where(p => palms.All(q => Math.Max(Math.Abs(p.X - q.X), Math.Abs(p.Y - q.Y)) > 5)).ToList();
                if (away.Count == 0) away = free;
                var (cx, cy) = away[_random.Next(away.Count)];
                // Die Mitte wird sicher Palme, der Rand des Hains ist zufällig
                StampResource(cx, cy, 2, TileType.Forest, Resource.Wood, FOREST_AMOUNT, keepOthers: true);
                palms = shore.Where(p => tiles[p.X, p.Y].Type == TileType.Forest).ToList();
                free.RemoveAll(p => tiles[p.X, p.Y].Type == TileType.Forest);
            }
        }
    }

    // --- Ressourcenklumpen -------------------------------------------------
    
    // Klumpenzentren an zufälligen freien Stellen, die weit weg von beiden
    // Startpositionen liegen. Rückkehrwert: Liste der Zentren (für Tiere).
    // <paramref name="needLand"/> true verlangt eine Wiesenkachel auf der Zentrale —
    // die Wiking-Karte, deren Klumpen sonst im Wasser liegen würden.
    private List<(int x, int y)> PlaceClusterCenters(int count, int minSize, bool needLand = false)
    {
        var centers = new List<(int, int)>();
        for (int i = 0; i < count; i++)
        {
            for (int attempt = 0; attempt < 60; attempt++)
            {
                int cx = _random.Next(minSize, Width - minSize);
                int cy = _random.Next(minSize, Height - minSize);
                if (TooCloseToStart(cx, cy, minSize + 3)) continue;
                if (centers.Any(c => Math.Abs(c.Item1 - cx) + Math.Abs(c.Item2 - cy) < minSize * 3)) continue;
                if (needLand && GetTile(cx, cy)?.Type != TileType.Grassland) continue;
                centers.Add((cx, cy));
                break;
            }
        }
        return centers;
    }
    
    private bool TooCloseToStart(int x, int y, int dist)
    {
        foreach (var start in _starts)
            if (Math.Abs(x - start.x) + Math.Abs(y - start.y) < dist * 2) return true;
        return false;
    }

    /// <summary>
    /// Grundvorrat einer Stein- und einer Goldkachel: StampResource legt bis zur Hälfte
    /// zufällig darauf, im Mittel also das Fünfviertelfache. Stein liegt auf halber Fläche doppelt so dicht (StampStones).
    /// </summary>
    public const int STONE_AMOUNT = 80;
    public const int GOLD_AMOUNT = 60;

    /// <summary>Grundvorrat einer Waldkachel (zwei Bäume): ein Einzelbaum trägt genau so viel,
    /// ein Waldklumpen bis zur Hälfte mehr.</summary>
    public const int WOOD_AMOUNT = 100;

    /// <summary>Grundvorrat einer Kachel in einem Waldklumpen: der Wald steht locker (<see cref="TreePoint"/>),
    /// dafür trägt jeder Baum mehr - das Holz eines Waldes bleibt gleich.</summary>
    public const int FOREST_AMOUNT = 160;

    // Abstand der Bäume im Wald in Kacheln: versetzte Reihen, im Mittel 1,8-mal so weit wie zwei Bäume je Kachel
    private const float TREE_COLUMN = 1.369f, TREE_ROW = 1.186f;

    /// <summary>
    /// Wo im Wald auf der Kachel (x, y) ein Baum steht, als Anteil der Kachel (0 bis 1); null: hier bleibt der
    /// Wald offen. Fest aus der Lage: versetzte Reihen mit etwas Streuung, höchstens ein Baum je Kachel.
    /// </summary>
    public static (float X, float Y)? TreePoint(int x, int y)
    {
        int row0 = (int)MathF.Floor(y / TREE_ROW);
        for (int row = row0 - 1; row <= row0 + 1; row++)
        {
            float shift = (row & 1) * 0.5f;
            int col0 = (int)MathF.Floor(x / TREE_COLUMN - shift);
            for (int col = col0 - 1; col <= col0 + 1; col++)
            {
                int hash = unchecked(col * 73856093 ^ row * 19349663) & 0x7FFFFFFF;
                float px = (col + shift) * TREE_COLUMN + (hash % 21 - 10) * 0.015f;
                float py = row * TREE_ROW + ((hash >> 5) % 21 - 10) * 0.015f;
                if ((int)MathF.Floor(px) == x && (int)MathF.Floor(py) == y)
                    // Der Stamm bleibt vom Rand der Kachel weg - sonst stünde er am Ufer im Wasser
                    return (Math.Clamp(px - x, 0.2f, 0.8f), Math.Clamp(py - y, 0.2f, 0.8f));
            }
        }
        return null;
    }

    private void StampResource(int cx, int cy, int radius, TileType type,
                               Resource resource, int baseAmount, bool overWater = false, bool keepOthers = false)
    {
        var stones = new List<(int X, int Y)>();
        for (int x = cx - radius; x <= cx + radius; x++)
        {
            for (int y = cy - radius; y <= cy + radius; y++)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                if (!InSoftCircle(x, y, cx, cy, radius, _random)) continue;
                var t = tiles[x, y];
                if (t.Building != null) continue;
                // Ein Startklumpen löscht keinen anderen Rohstoff aus (ein Fischschwarm weicht)
                if (keepOthers && t.ResourceType != null && t.ResourceType != resource && t.Food != FoodSource.Fish) continue;
                if (t.Type == TileType.Water)
                {
                    // Nur im Notfall (StampNearStart): das Wasser wird Land, kein Fisch mehr
                    if (!overWater) continue;
                    t.Walkable = true;
                    t.Buildable = false;
                    t.ResourceType = null;
                    if (resource == Resource.Stone)
                    {
                        t.Type = TileType.Grassland;
                        t.Food = FoodSource.None;
                    }
                }
                if (resource == Resource.Stone)
                {
                    if (t.ResourceType != Resource.Stone) stones.Add((x, y));
                    continue;   // StampStones setzt nur die innere Hälfte
                }
                // Zwischen den Bäumen bleibt der Wald offen (Nutzer 2026-12-23: „80% weiter auseinander“)
                if (type == TileType.Forest && TreePoint(x, y) == null)
                {
                    if (t.Type == TileType.Water) t.Type = TileType.Grassland;
                    continue;
                }
                t.Type = type;
                // Die Ressource kommt vom Klumpen, nicht aus dem Konstruktor der
                // Kachel – sonst war Stein nie abbaubar und trug Holz, wo vorher
                // ein Einzelbaum stand. Überlappen sich zwei gleiche Klumpen,
                // bleibt die Menge des ersten.
                if (t.ResourceType != resource)
                {
                    t.ResourceType = resource;
                    t.ResourceAmount = baseAmount + _random.Next(0, baseAmount / 2);
                    // Der Startvorrat: daran misst der Haufen, wie weit er abgetragen ist (R2)
                    t.ResourceStart = t.ResourceAmount;
                }
                t.Food = FoodSource.None;
            }
        }
        StampStones(stones, cx, cy, type, baseAmount);
    }
    
    /// <summary>
    /// Steinfelder auf halber Fläche mit gleicher Menge (Nutzer 2026-12-25: „Lieber Fläche halbieren aber "Menge" sollte
    /// dann gleicht bleiben“): Von den Kacheln eines Felds wird nur die innere Hälfte Stein (mindestens
    /// <see cref="ISLAND_START_MIN_TILES"/>, soweit vorhanden), und sie trägt den Vorrat der äußeren mit.
    /// </summary>
    private void StampStones(List<(int X, int Y)> cells, int cx, int cy, TileType type, int baseAmount)
    {
        if (cells.Count == 0) return;
        int total = cells.Sum(_ => baseAmount + _random.Next(0, baseAmount / 2));
        int keep = Math.Max(Math.Min(cells.Count, ISLAND_START_MIN_TILES), (cells.Count + 1) / 2);
        var inner = cells.OrderBy(c => (c.X - cx) * (c.X - cx) + (c.Y - cy) * (c.Y - cy)).Take(keep).ToList();
        // Ungleich verteilt wie bisher, die letzte Kachel gleicht auf die Summe aus
        int rest = total;
        for (int i = 0; i < inner.Count; i++)
        {
            int left = inner.Count - i, even = rest / left;
            int amount = left == 1 ? rest : even + _random.Next(-even / 6, even / 6 + 1);
            rest -= amount;
            var t = tiles[inner[i].X, inner[i].Y];
            t.Type = type;
            t.ResourceType = Resource.Stone;
            t.ResourceAmount = amount;
            t.ResourceStart = amount;   // der Startvorrat (R2)
            t.Food = FoodSource.None;
        }
    }

    // Kleine Gras-Inseln im Wald (aufsammlbar ohne Bäume fällen zu müssen)
    private void StampClearing(int cx, int cy, int radius)
    {
        for (int x = cx - radius; x <= cx + radius; x++)
        {
            for (int y = cy - radius; y <= cy + radius; y++)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                var t = tiles[x, y];
                if (t.Type == TileType.Forest && InSoftCircle(x, y, cx, cy, radius, _random))
                    t.Type = TileType.Grassland;
            }
        }
    }
    
    private void AddResourcePatches()
    {
        // Natürliche Gewässer zuerst, dann Strände.
        AddLakes();
        AddBeaches();
        // Ägypten: rund um das Wasser mehr Grün statt Sand (Nutzer 2026-11-07:
        // „und um das wasser etwas mehr grün drum herum“)
        if (Style == MapStyle.Egypten)
            AddGreenBanks();

        // Fische an der Küste – nach den Stränden, damit feststeht, wo Land ist
        PlaceFish();

        // Wälder (Holz): Klumpen mit Lichtung für Nahrungsklumpen. Die Zahlen
        // kommen aus MapSettings. Jeder Wald trägt seinen Radius mit sich,
        // damit die Beerenbüsche an den Rand gestellt werden können. Auf Ägypten
        // sind es Palmen am Oasenufer — die Haine stehen meist in Wasserlage
        // (Nutzer 2026-11-07: „in der nähe von Palmen auch meist etwas Wasser sein“).
        int woodCount = _random.Next(Settings.WoodClustersMin, Settings.WoodClustersMax + 1);
        var woodCenters = Style == MapStyle.Egypten
            ? PlacePalmCenters(woodCount, 3)
            : PlaceClusterCenters(woodCount, 3, Style == MapStyle.Wiking);
        var woods = new List<(int x, int y, int radius)>();
        foreach (var (cx, cy) in woodCenters)
        {
            int r = _random.Next(Settings.WoodRadiusMin, Settings.WoodRadiusMax + 1);
            woods.Add((cx, cy, r));
            StampResource(cx, cy, r, TileType.Forest, Resource.Wood, FOREST_AMOUNT);
            if (_random.NextDouble() < 0.7)
            {
                // Lichtung am Rand des Waldes
                int ox = cx + _random.Next(-1, 2) * (r + 1);
                int oy = cy + _random.Next(-1, 2) * (r + 1);
                StampClearing(ox, oy, 1);
            }
        }

        // Steinbrüche: 4–7 Klumpen (vorher 3–4), je etwas größer
        foreach (var (cx, cy) in PlaceClusterCenters(_random.Next(Settings.StoneClustersMin, Settings.StoneClustersMax + 1), 2,
                                                     Style == MapStyle.Wiking))
            StampResource(cx, cy, _random.Next(Settings.StoneRadiusMin, Settings.StoneRadiusMax + 1), TileType.Mountain, Resource.Stone, STONE_AMOUNT);

        // Goldklumpen: 3–6 kleine, wertvollere Klumpen (vorher 2–3)
        foreach (var (cx, cy) in PlaceClusterCenters(_random.Next(Settings.GoldClustersMin, Settings.GoldClustersMax + 1), 2,
                                                     Style == MapStyle.Wiking))
            StampResource(cx, cy, _random.Next(Settings.GoldRadiusMin, Settings.GoldRadiusMax + 1), TileType.GoldMine, Resource.Gold, GOLD_AMOUNT);

        // Startrohstoffe in Laufweite aller Stadtzentren, zur Kartenmitte hin -
        // auf der Wiking-Karte enger, damit sie auf der Startinsel liegen
        for (int i = 0; i < _starts.Length; i++)
        {
            var (sx, sy) = _starts[i];
            int dirX = sx * 2 < Width ? 1 : -1, dirY = sy * 2 < Height ? 1 : -1;
            if (Style == MapStyle.Wiking && _islands.Count >= _starts.Length)
                PlaceIslandStartResources(sx, sy, dirX, dirY, _islands[i].radius);
            else
                PlaceStartResources(sx, sy, dirX, dirY);
        }

        if (Style == MapStyle.Egypten)
            PlaceOasisPalms();   // nach allen anderen Klumpen, damit keiner die Palmen überdeckt

        // Nahrung: Schafherden auf der Wiese + Rehe als Wild + Beerenbüsche
        PlaceSheep(woodCenters);
        PlaceDeer(woodCenters);
        PlaceSmallGame(FoodSource.Rabbit, _rabbitCoords, Settings.RabbitGroupsMin, Settings.RabbitGroupsMax,
                       Settings.RabbitsPerGroupMin, Settings.RabbitsPerGroupMax, Settings.RabbitFood,
                       Settings.RabbitWanderSecondsMax);
        PlaceSmallGame(FoodSource.Boar, _boarCoords, Settings.BoarGroupsMin, Settings.BoarGroupsMax,
                       Settings.BoarsPerGroupMin, Settings.BoarsPerGroupMax, Settings.BoarFood,
                       Settings.BoarWanderSecondsMax);
        // Rinder (RI, Ägypten). Ohne Gruppen zieht das keine Zufallszahl - die anderen Karten bleiben gleich.
        if (Settings.CattleGroupsMax > 0)
            PlaceSmallGame(FoodSource.Cattle, _cattleCoords, Settings.CattleGroupsMin, Settings.CattleGroupsMax,
                           Settings.CattlePerGroupMin, Settings.CattlePerGroupMax, Settings.CattleFood,
                           Settings.DeerWanderSecondsMax);
        PlaceBerryBushes(woods);
    }

    /// <summary>
    /// Fischschwärme an der Küste: auf Wasserkacheln mit Land daneben. Von dort
    /// aus fängt ein Dorfbewohner – laut Spezifikation rund 200 Nahrung je Schwarm.
    /// </summary>
    private void PlaceFish()
    {
        float chance = Settings.FishChance;
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                var t = tiles[x, y];
                if (t.Type != TileType.Water || !IsCoast(x, y)) continue;
                if (_random.NextDouble() > chance) continue;
                t.ResourceType = Resource.Food;
                t.ResourceAmount = 200;
                t.Food = FoodSource.Fish;
            }
        }
    }

    /// <summary>Wasserkachel mit mindestens einer Landkachel unter den acht Nachbarn.</summary>
    private bool IsCoast(int x, int y)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                var n = GetTile(x + dx, y + dy);
                if (n != null && n.Type != TileType.Water) return true;
            }
        }
        return false;
    }
    
    // --- Startrohstoffe ---------------------------------------------------

    /// <summary>
    /// Startrohstoffe wie in AoE: jeder Spieler bekommt einen Steinbruch, eine
    /// Goldmine und eine Holzlichtung in Laufweite seines Stadtzentrums, zur
    /// Kartenmitte hin. Die zufälligen Klumpen halten Abstand zu den Startplätzen –
    /// ohne das lag der nächste Stein im Schnitt 33 Kacheln entfernt, Gold bis zu 98,
    /// und der nächste Wald teils weit über 30 Kacheln weg — auf der Ägypten-Karte
    /// ein Marsch quer durch die Wüste.
    /// </summary>
    private void PlaceStartResources(int tcX, int tcY, int dirX, int dirY)
    {
        int mx = tcX + 2, my = tcY + 2;   // Mitte des 4 × 4-Stadtzentrums
        PlaceStartCluster(mx + dirX * 8, my + dirY * 2, TileType.Mountain, Resource.Stone, STONE_AMOUNT);
        PlaceStartCluster(mx + dirX * 2, my + dirY * 8, TileType.GoldMine, Resource.Gold, GOLD_AMOUNT);
        // Holzlichtung: kleiner, normaler Wald (Radius 3) statt Einzelkachel,
        // damit das Fällen mit Fällstufen auch am Startort Spaß macht.
        // Platz (10, 10): außerhalb der Fußstapfen von Stein (8,2) und Gold (2,8),
        // sonst würde sie deren Kacheln überstempeln.
        // Liegt dort ein See, kommen die anderen Diagonalen dran, dann näher heran - ohne Holz in Laufweite geht nichts.
        foreach (var (fx, fy) in new[] { (dirX * 10, dirY * 10), (-dirX * 10, dirY * 10), (dirX * 10, -dirY * 10), (-dirX * 10, -dirY * 10),
                                         (dirX * 8, dirY * 8), (-dirX * 8, dirY * 8), (dirX * 8, -dirY * 8), (-dirX * 8, -dirY * 8) })
        {
            int cx = mx + fx, cy = my + fy;
            StampResource(cx, cy, 3, TileType.Forest, Resource.Wood, FOREST_AMOUNT);
            int trees = 0;
            for (int x = cx - 3; x <= cx + 3; x++)
                for (int y = cy - 3; y <= cy + 3; y++)
                    if (GetTile(x, y) is { ResourceType: Resource.Wood }) trees++;
            if (trees >= START_WOOD_MIN_TILES)
                break;
        }
    }

    /// <summary>So viele Bäume hat das Startholz mindestens, sonst kommt eine weitere Stelle dazu.</summary>
    private const int START_WOOD_MIN_TILES = 4;

    /// <summary>
    /// Ein Klumpen mit Radius 2. Liegt auf der Mittelkachel Wasser, wird sie
    /// vorher zu Wiese – StampResource überspringt Wasser, und ohne Mittelkachel
    /// könnte der Klumpen ganz ausfallen.
    /// </summary>
    private void PlaceStartCluster(int cx, int cy, TileType type, Resource resource, int baseAmount)
    {
        var center = GetTile(cx, cy);
        if (center == null) return;
        if (center.Type == TileType.Water)
        {
            center.Type = TileType.Grassland;
            center.Walkable = true;
        }
        StampResource(cx, cy, 2, type, resource, baseAmount);
    }

    // Schafherden: 6–9 Stellen je 6–14 Schafe, nur auf Gras. Die Schaf-Kacheln
    // landen in _sheepCoords — die Wanderung (UpdateSheep) bewegt genau diese.
    // Die Aufstellung verteilt eine Herde über ein 5×5-Feld, damit die
    // verdoppelte Menge nicht auf dieselben Kacheln gestapelt wird.
    private void PlaceSheep(List<(int x, int y)> woodCenters)
    {
        int herds = LandScaled(_random.Next(Settings.SheepHerdsMin, Settings.SheepHerdsMax + 1), 1);
        var herdCenters = PlaceClusterCenters(herds, 2, Style == MapStyle.Wiking);
        foreach (var (cx, cy) in herdCenters)
        {
            int count = _random.Next(Settings.SheepPerHerdMin, Settings.SheepPerHerdMax + 1);
            for (int i = 0; i < count; i++)
            {
                int sx = cx + _random.Next(-2, 3);
                int sy = cy + _random.Next(-2, 3);
                var t = GetTile(sx, sy);
                // In der Wüste weiden die Schafe auch auf dem Sand — die Wiese ist dort
                // so knapp, dass eine Karte sonst ohne Nahrung auskäme
                if (t == null || (t.Type != TileType.Grassland && !(Style == MapStyle.Egypten && t.Type == TileType.Sand))) continue;
                if (t.Food == FoodSource.Sheep) continue;   // eine Kachel pro Schaf
                t.ResourceType = Resource.Food;
                t.ResourceAmount = Settings.SheepFood;
                t.Food = FoodSource.Sheep;
                t.Animal = NewAnimal(Settings.SheepWanderSecondsMax);
                _sheepCoords.Add((sx, sy));
            }
        }
    }

    // Rehe: etwas weniger als die Schafe (~70 % der Dichte, seit 2026-10-04), in Herden
    // auf Gras über je 5×5 Kacheln, ein Reh je Kachel; die Wanderung (UpdateDeer) bewegt
    // diese. Die ersten Herden stehen je eine in Reichweite eines Stadtzentrums (DeerStartDistanceMin bis
    // -Max Kacheln, wie die Startjagd in AoE), die übrigen irgendwo auf der Karte.
    // Eine Herde, die keinen Platz auf Gras findet, sucht sich eine neue Stelle -
    // vorher blieb rund jede 75. Karte ganz ohne Rehe.
    private void PlaceDeer(List<(int x, int y)> woodCenters)
    {
        // Die beiden Startherden bleiben auch auf der Wiking-Karte
        int herds = LandScaled(_random.Next(Settings.DeerHerdsMin, Settings.DeerHerdsMax + 1), 2);
        var starts = _starts;
        if (starts.Length > 2)
            herds = Math.Max(herds, starts.Length);   // eine Startherde je Spieler
        for (int h = 0; h < herds; h++)
        {
            int count = _random.Next(Settings.DeerPerHerdMin, Settings.DeerPerHerdMax + 1);
            for (int attempt = 0; attempt < 40; attempt++)
            {
                var (cx, cy) = h < starts.Length ? NearStart(starts[h].x, starts[h].y)
                                                 : (_random.Next(2, Width - 2), _random.Next(2, Height - 2));
                if (h >= starts.Length && TooCloseToStart(cx, cy, 5)) continue;
                if (GetTile(cx, cy)?.Type != TileType.Grassland) continue;
                if (PlaceDeerHerd(cx, cy, count) > 0) break;
            }
        }
    }

    /// <summary>
    /// Eine Stelle DeerStartDistanceMin bis -Max Kacheln (waagerecht plus
    /// senkrecht) vom Startplatz (sx, sy) entfernt, zur Kartenmitte hin.
    /// </summary>
    private (int x, int y) NearStart(int sx, int sy)
    {
        int d = _random.Next(Settings.DeerStartDistanceMin, Settings.DeerStartDistanceMax + 1);
        int dx = _random.Next(0, d + 1), dy = d - dx;
        int x = sx < Width / 2 ? sx + dx : sx - dx;
        int y = sy < Height / 2 ? sy + dy : sy - dy;
        return (Math.Clamp(x, 2, Width - 3), Math.Clamp(y, 2, Height - 3));
    }

    /// <summary>
    /// Stellt bis zu count Rehe auf freie Wiese im 5×5-Feld um (cx, cy), ein Reh je
    /// Kachel; gibt zurück, wie viele es geworden sind.
    /// </summary>
    private int PlaceDeerHerd(int cx, int cy, int count)
    {
        int placed = 0;
        for (int i = 0; i < count; i++)
        {
            int sx = cx + _random.Next(-2, 3);
            int sy = cy + _random.Next(-2, 3);
            var t = GetTile(sx, sy);
            if (t == null || t.Type != TileType.Grassland) continue;
            if (t.Food != FoodSource.None || !string.IsNullOrEmpty(t.Building)) continue;
            t.ResourceType = Resource.Food;
            t.ResourceAmount = Settings.DeerFood;
            t.Food = FoodSource.Deer;
            t.Animal = NewAnimal(Settings.DeerWanderSecondsMax);
            t.Animal.Health = Settings.DeerHealth;   // F11: erst erlegen, dann ernten
            _deerCoords.Add((sx, sy));
            placed++;
        }
        return placed;
    }

    /// <summary>
    /// Kaninchen und Wildschweine: groupsMin bis groupsMax Gruppen auf Gras, irgendwo
    /// auf der Karte außer an den Startplätzen, je Gruppe perMin bis perMax Tiere über
    /// 5×5 Kacheln, ein Tier je Kachel. Findet eine Gruppe keinen Platz auf Gras,
    /// sucht sie sich eine neue Stelle.
    /// </summary>
    private void PlaceSmallGame(FoodSource source, List<(int x, int y)> coords, int groupsMin, int groupsMax,
                                int perMin, int perMax, int food, float maxSeconds)
    {
        int groups = LandScaled(_random.Next(groupsMin, groupsMax + 1));
        for (int g = 0; g < groups; g++)
        {
            int count = _random.Next(perMin, perMax + 1);
            for (int attempt = 0; attempt < 40; attempt++)
            {
                int cx = _random.Next(2, Width - 2), cy = _random.Next(2, Height - 2);
                if (TooCloseToStart(cx, cy, 4)) continue;
                if (GetTile(cx, cy)?.Type != TileType.Grassland) continue;
                int placed = 0;
                for (int i = 0; i < count; i++)
                {
                    int sx = cx + _random.Next(-2, 3), sy = cy + _random.Next(-2, 3);
                    var t = GetTile(sx, sy);
                    if (t == null || t.Type != TileType.Grassland) continue;
                    if (t.Food != FoodSource.None || !string.IsNullOrEmpty(t.Building)) continue;
                    t.ResourceType = Resource.Food;
                    t.ResourceAmount = food;
                    t.Food = source;
                    t.Animal = NewAnimal(maxSeconds);
                    // F11: Wildschweine wehren sich - sie brauchen Lebenspunkte wie die Raubtiere.
                    if (source == FoodSource.Boar)
                        t.Animal.Health = Settings.BoarHealth;
                    else if (source == FoodSource.Cattle)
                        t.Animal.Health = Settings.CattleHealth;
                    coords.Add((sx, sy));
                    placed++;
                }
                if (placed > 0) break;
            }
        }
    }
    
    // Beerenbüsche: rings um jeden Wald, im Band direkt am Rand (auch auf
    // gestampften Lichtungen) — die Wahrscheinlichkeit je Wald und die Büsche
    // je Wald kommen aus MapSettings (0..1). Früher um die Klumpenmitte:
    // der Klumpen trägt Radius 3–5, die ±2-Kiste lag also fast komplett im
    // eigenen Wald und wurde dort als „keine Wiese“ verworfen — die Karte
    // trug im Schnitt nur ~13 Büsche statt der ~130, die eingestellt sind.
    private void PlaceBerryBushes(List<(int x, int y, int radius)> woods)
    {
        foreach (var (cx, cy, r) in woods)
        {
            if (_random.NextDouble() > Settings.BerryChance) continue;
            int count = _random.Next(Settings.BerriesMin, Settings.BerriesMax + 1);
            for (int i = 0; i < count; i++)
            {
                for (int attempt = 0; attempt < 20; attempt++)
                {
                    float winkel = (float)_random.NextDouble() * MathF.Tau;
                    int d = r + 1 + _random.Next(0, 2);   // Band am Rand: sicher außerhalb des Soft-Kreis
                    int bx = cx + (int)MathF.Round(MathF.Cos(winkel) * d);
                    int by = cy + (int)MathF.Round(MathF.Sin(winkel) * d);
                    var t = GetTile(bx, by);
                    // Wiese oder Sand: die Wüsten- und Wiking-Karten tragen rund um
                    // den Wald sonst fast nur ihren Grundboden, und dort müssten
                    // die Büsche sonst auf eine Grasinsel hoffen
                    if (t == null || (t.Type != TileType.Grassland && t.Type != TileType.Sand)) continue;
                    if (!string.IsNullOrEmpty(t.Building)) continue;
                    if (t.Food != FoodSource.None) continue;   // Schaf/Reh/Wild bleibt stehen
                    t.ResourceType = Resource.Food;
                    t.ResourceAmount = 125;
                    t.Food = FoodSource.Berries;
                    break;
                }
            }
        }
    }
    
    // --- Startplätze (SZ1) --------------------------------------------------

    // Linke obere Ecke des 4 × 4-Stadtzentrums je Spieler, pro Karte zufällig
    // gewählt (ChooseStartPositions). Der leeren Karte (CreateBlank) genügen die
    // alten Werte - dort kommen die Stadtzentren ohnehin aus dem Spielstand.
    // Index = OwnerId, die Länge ist die Spielerzahl.
    private readonly (int x, int y)[] _starts;

    /// <summary>
    /// Die linke obere Ecke des Stadtzentrums von Spieler <paramref name="owner"/>
    /// in Kacheln (Index = OwnerId).
    /// </summary>
    public (int x, int y) StartPosition(int owner) => _starts[owner];

    /// <summary>Alle Startplätze, Index = OwnerId.</summary>
    public IReadOnlyList<(int x, int y)> StartPositions => _starts;

    /// <summary>
    /// <paramref name="n"/> Plätze gleichmäßig auf dem Rand des Rechtecks, jeder zufällig bis zu einem Zehntel
    /// nach innen gerückt; Drehung und Reihenfolge sind zufällig. Von bis zu 40 Drehungen gewinnt die erste,
    /// in der je zwei Plätze mindestens 80 % ihres Abstands auf dem Rand auseinanderliegen, sonst die beste.
    /// </summary>
    private List<(int x, int y)> RingPlaces(int n, int loX, int hiX, int loY, int hiY)
    {
        double w = hiX - loX, h = hiY - loY, ring = 2 * (w + h), step = ring / n;
        var best = new List<(int x, int y)>();
        double bestDistance = -1;
        for (int attempt = 0; attempt < 40 && bestDistance < step * 0.8; attempt++)
        {
            double phase = _random.NextDouble() * step;
            var places = new List<(int x, int y)>();
            for (int i = 0; i < n; i++)
            {
                double t = (phase + i * step) % ring;
                double inX = _random.NextDouble() * w / 10, inY = _random.NextDouble() * h / 10;
                var (x, y) = t < w ? (t, inY)
                    : t < w + h ? (w - inX, t - w)
                    : t < 2 * w + h ? (2 * w + h - t, h - inY)
                    : (inX, ring - t);
                places.Add((loX + (int)Math.Round(x), loY + (int)Math.Round(y)));
            }
            double distance = MinDistance(places);
            if (distance > bestDistance)
                (best, bestDistance) = (places, distance);
        }
        for (int i = n - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (best[i], best[j]) = (best[j], best[i]);
        }
        return best;
    }

    /// <summary>Der kleinste Abstand (Luftlinie) zwischen je zwei Plätzen.</summary>
    private static double MinDistance(IReadOnlyList<(int x, int y)> places)
    {
        double min = double.MaxValue;
        for (int i = 0; i < places.Count; i++)
            for (int j = i + 1; j < places.Count; j++)
            {
                double dx = places[i].x - places[j].x, dy = places[i].y - places[j].y;
                min = Math.Min(min, Math.Sqrt(dx * dx + dy * dy));
            }
        return min;
    }

    /// <summary>
    /// Wählt die Startplätze zufällig. InitializeRandomMap ruft das vor
    /// AddResourcePatches auf, damit Seen, Rohstoffklumpen und Wild die
    /// Startplätze von Anfang an umgehen.
    /// VERTRAG:
    /// 1) Der erlaubte Bereich ist x von 3 bis Width - 7 und y von 3 bis
    ///    Height - 7 (darin passen ClearStartArea von x - 2 bis x + 5 und die
    ///    Dorfbewohner-Versätze bis x + 5); ist die Karte so klein, dass die
    ///    obere Grenze unter der 3 läge, ist sie die 3.
    /// 2) Die euklidische Entfernung der beiden Plätze zueinander beträgt
    ///    mindestens die halbe Kartenbreite (Width / 2,0).
    /// 3) Gewürfelt wird bis zu 400 Mal: beide Plätze unabhängig und
    ///    gleichverteilt im erlaubten Bereich; das erste Paar mit dem
    ///    Mindestabstand gewinnt.
    /// 4) Findet kein Wurf ein Paar (sehr kleine Karten), stehen die beiden
    ///    Plätze auf einander gegenüberliegenden Ecken des erlaubten Bereichs:
    ///    (3, 3) und (obere Grenzen) - die größtmögliche Entfernung.
    /// 5) _starts[0] trägt den ersten Platz (Spieler 1), _starts[1] den zweiten
    ///    (Spieler 2).
    /// 6) Bei mehr als zwei Spielern gilt statt 2) bis 5) <see cref="RingPlaces"/> im
    ///    erlaubten Bereich.
    /// </summary>
    private void ChooseStartPositions()
    {
        int loX = 3, hiX = Math.Max(3, Width - 7);
        int loY = 3, hiY = Math.Max(3, Height - 7);
        if (_starts.Length > 2)
        {
            RingPlaces(_starts.Length, loX, hiX, loY, hiY).CopyTo(_starts);
            return;
        }
        double mindestens = Width / 2.0;
        for (int versuch = 0; versuch < 400; versuch++)
        {
            var a = (x: _random.Next(loX, hiX + 1), y: _random.Next(loY, hiY + 1));
            var b = (x: _random.Next(loX, hiX + 1), y: _random.Next(loY, hiY + 1));
            double dx = a.x - b.x, dy = a.y - b.y;
            if (Math.Sqrt(dx * dx + dy * dy) >= mindestens)
            {
                _starts[0] = a;
                _starts[1] = b;
                return;
            }
        }
        // Sehr kleine Karten: die gegenüberliegenden Ecken des erlaubten Bereichs
        // sind die größtmögliche Entfernung, die geht immer.
        _starts[0] = (loX, loY);
        _starts[1] = (hiX, hiY);
    }

    private void PlaceStartingPositions()
    {
        // Je Spieler ein Stadtzentrum auf seinem gewürfelten Startplatz (SZ1)
        for (int owner = 0; owner < _starts.Length; owner++)
        {
            var (x, y) = _starts[owner];
            ClearStartArea(x, y);
            AddBuilding(x, y, "Stadtzentrum", owner);
        }

        // Vier Dorfbewohner je Spieler
        for (int owner = 0; owner < _starts.Length; owner++)
        {
            var (x, y) = _starts[owner];
            foreach (var (dx, dy) in owner == 0 ? new[] { (4, 3), (5, 3), (3, 4), (4, 4) } : new[] { (-1, 0), (-2, 0), (0, -1), (-1, -1) })
                AddVillager(x + dx, y + dy, owner);
        }
    }
    
    /// <summary>
    /// Räumt die Startzone eines Spielers frei: jede Kachel von (x - 2, y - 2)
    /// bis einschließlich (x + 5, y + 5) wird zu begehbarer, bebaubarer Wiese
    /// ohne Ressourcen — Stadtzentrum plus zwei Kacheln Rand. Kacheln
    /// außerhalb der Karte werden übersprungen (GetTile liefert dort null).
    /// </summary>
    private void ClearStartArea(int x, int y)
    {
        for (int tx = x - 2; tx <= x + 5; tx++)
        {
            for (int ty = y - 2; ty <= y + 5; ty++)
            {
                var tile = GetTile(tx, ty);
                if (tile == null) continue;
                tile.Type = TileType.Grassland;
                tile.ResourceType = null;
                tile.ResourceAmount = 0;
                tile.Food = FoodSource.None;
                tile.Animal = null;
                tile.Walkable = true;
                tile.Buildable = true;
            }
        }
        // Wild, das hier stand, ist weg - auch aus den Beständen (sonst zählten sie es weiter mit)
        RebuildWildAnimals();
    }
    
    /// <summary>
    /// Setzt eine Einheit des Typs <paramref name="type"/> auf die Mitte der Kachel (x, y),
    /// nimmt sie in <see cref="Units"/> auf und gibt sie zurück - wie AddVillager, für jeden
    /// Typ (P1: ausgebildete Soldaten).
    /// </summary>
    public Unit AddUnit(UnitType type, int x, int y, int ownerId)
    {
        // Wie AddVillager, nur mit dem übergebenen Typ (P1: ausgebildete Soldaten)
        var unit = new Unit(type, ownerId)
        {
            NetId = NewNetId(),
            Position = new Vector2(x * TileSize + TileSize / 2, y * TileSize + TileSize / 2)
        };
        Units.Add(unit);
        return unit;
    }

    /// <summary>
    /// Setzt einen Dorfbewohner auf die Mitte der Kachel (x, y), nimmt ihn in
    /// <see cref="Units"/> auf und gibt ihn zurück.
    /// </summary>
    public Unit AddVillager(int x, int y, int ownerId)
    {
        var villager = new Unit(UnitType.Villager, ownerId)
        {
            NetId = NewNetId(),
            Position = new Vector2(x * TileSize + TileSize / 2, y * TileSize + TileSize / 2)
        };
        Units.Add(villager);
        return villager;
    }

    // Netzwerkspiel, Etappe 1: die nächste freie NetId für Einheiten, Gebäude und Tiere
    private int _nextNetId = 1;

    /// <summary>Die nächste freie NetId - fortlaufend ab 1, nie wiederverwendet.</summary>
    public int NextNetId => _nextNetId;

    /// <summary>Vergibt die nächste NetId (Einheit, Gebäude oder Tier).</summary>
    internal int NewNetId() => _nextNetId++;

    /// <summary>
    /// Nach dem Laden: jede Einheit (auch an Bord), jedes Gebäude und jedes Tier hat eine
    /// eindeutige NetId größer 0, und die nächste freie liegt über allen und mindestens bei
    /// <paramref name="atLeast"/> (gespeicherte <see cref="NextNetId"/>). Ältere Spielstände
    /// ohne NetIds (0) und doppelte bekommen neue, in der Reihenfolge Einheiten, Passagiere,
    /// Gebäude, Tiere (Kacheln zeilenweise).
    /// </summary>
    internal void RepairNetIds(int atLeast)
    {
        var objects = new List<(int Id, Action<int> Set)>();
        foreach (var u in Units)
            objects.Add((u.NetId, id => u.NetId = id));
        foreach (var p in Units.Where(s => s.IsShip).SelectMany(s => s.Passengers))
            objects.Add((p.NetId, id => p.NetId = id));
        foreach (var b in Buildings)
            objects.Add((b.NetId, id => b.NetId = id));
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (GetTile(x, y)?.Animal is { } a)
                    objects.Add((a.NetId, id => a.NetId = id));

        var taken = new HashSet<int>();
        var missing = new List<Action<int>>();
        foreach (var (id, set) in objects)
            if (id <= 0 || !taken.Add(id))
                missing.Add(set);
        _nextNetId = Math.Max(Math.Max(1, atLeast), taken.Count == 0 ? 1 : taken.Max() + 1);
        foreach (var set in missing)
            set(_nextNetId++);
    }
    
    /// <summary>
    /// Setzt ein quadratisches Gebäude mit der linken oberen Ecke auf (x, y)
    /// und gibt es zurück: <paramref name="size"/> Kacheln je Seite, das
    /// Stadtzentrum 4, ein Haus 2. Fertig ist es sofort - wer eine Baustelle
    /// will, setzt danach <see cref="Building.Construction"/>.
    /// </summary>
    public Building AddBuilding(int x, int y, string buildingType, int ownerId, int size = 4)
    {
        // Die Sicht rechnet von der Mitte der Grundfläche aus
        var center = new CorePosition(x + size / 2, y + size / 2);
        var building = new Building(CoreBuildings.Create(buildingType, ownerId, center))
        {
            NetId = NewNetId(),
            X = x,
            Y = y,
            Type = buildingType,
            OwnerId = ownerId,
            Width = size,
            Height = size
        };
        Buildings.Add(building);

        // Mark tiles as occupied
        for (int bx = x; bx < x + building.Width && bx < Width; bx++)
        {
            for (int by = y; by < y + building.Height && by < Height; by++)
            {
                tiles[bx, by].Building = buildingType;
                // Ein Gebäude sperrt den Weg: die Wegsuchbarkeit (NavGrid)
                // liest Walkable, und Einheiten laufen nicht durch Stein und
                // Holz. Die Kacheleigenschaft selbst bleibt, weil die
                // Bauplatz- und Arbeitbarkeits-Prüfungen danach sehen.
                tiles[bx, by].Walkable = false;
                tiles[bx, by].Buildable = false;
                _navDirty = true;
            }
        }

        // Am Gitter der Kernbibliothek anmelden — dort spendet das Gebäude Sicht
        NavGrid.AddBuilding(building.Core);
        return building;
    }
    
    /// <summary>
    /// Nimmt ein zerstörtes Gebäude von der Karte (K2).
    /// VERTRAG: entfernt es aus Buildings; jede Kachel seiner Grundfläche trägt danach kein
    /// Gebäude mehr (Building null) und ist wieder begehbar und bebaubar (Walkable und
    /// Buildable true - unter Gebäuden liegt nur Wiese oder Sand); die Wegsuche erfährt es
    /// (_navDirty = true), und das Sichtsystem vergisst das Gebäude
    /// (NavGrid.RemoveBuilding(building.Core)). Ein Gebäude, das nicht auf der Karte steht,
    /// ändert nichts.
    /// </summary>
    public void RemoveBuilding(Building building)
    {
        // Nicht auf der Karte: nichts tun
        if (!Buildings.Remove(building))
            return;

        // Kacheln der Grundfläche freigeben: kein Gebäude mehr, wieder begehbar
        // und bebaubar - unter Gebäuden liegt Wiese oder Sand, unter einem Hafen
        // Wasser, das wieder Wasser wird (nicht begehbar, nicht bebaubar)
        for (int bx = building.X; bx < building.X + building.Width && bx < Width; bx++)
        {
            for (int by = building.Y; by < building.Y + building.Height && by < Height; by++)
            {
                bool water = tiles[bx, by].Type == TileType.Water;
                tiles[bx, by].Building = null;
                tiles[bx, by].Walkable = !water;
                tiles[bx, by].Buildable = !water;
                _navDirty = true;
            }
        }

        // Das Sichtsystem vergisst das Gebäude
        NavGrid.RemoveBuilding(building.Core);
    }

    /// <summary>
    /// Ob ein quadratisches Gebäude mit der linken oberen Ecke auf (x, y) Platz
    /// hat: jede Kachel der Grundfläche liegt auf der Karte, ist Wiese oder
    /// Sand, begehbar und bebaubar und trägt weder Gebäude noch Ressource.
    /// Einheiten und Nebel prüft der Aufrufer. Ein Tier, für das <paramref name="ignores"/> wahr liefert, zählt nicht -
    /// es weicht beim Bauen aus (<see cref="ShooAnimals"/>).
    /// </summary>
    public bool CanPlaceBuilding(int x, int y, int size, Func<Tile, bool> ignores = null)
    {
        for (int bx = x; bx < x + size; bx++)
        {
            for (int by = y; by < y + size; by++)
            {
                var tile = GetTile(bx, by);
                if (tile == null || !tile.Walkable || !tile.Buildable
                    || !TileMapHelper.CanBuildOn(tile.Type)
                    || !string.IsNullOrEmpty(tile.Building)
                    || tile.ResourceType.HasValue && !(tile.Food.IsWild() && ignores?.Invoke(tile) == true)
                    || tile.Farm)
                    return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Verscheucht die Tiere von einem Bauplatz: Jedes zieht auf die nächste freie Wiese daneben, höchstens
    /// <see cref="SHOO_RADIUS"/> Kacheln weit. Ist dort nirgends Platz, verschwindet es.
    /// </summary>
    public void ShooAnimals(int x, int y, int size)
    {
        bool moved = false;
        for (int bx = x; bx < x + size; bx++)
            for (int by = y; by < y + size; by++)
            {
                if (GetTile(bx, by) is not { } t || !t.Food.IsWild())
                    continue;
                moved = true;
                t.Animal ??= new WildAnimal { NetId = NewNetId() };
                if (ShooTarget(bx, by, x, y, size) is { } to)
                {
                    var animal = t.Animal;
                    MoveAnimal(t, to.X - bx, to.Y - by, t.Food);
                    if (Math.Max(Math.Abs(to.X - bx), Math.Abs(to.Y - by)) > 2)
                        animal.Glide = 0f;   // zu weit für einen Schritt
                    continue;
                }
                t.Food = FoodSource.None;
                t.ResourceType = null;
                t.ResourceAmount = 0;
                t.Animal = null;
            }
        if (moved)
            RebuildWildAnimals();
    }

    /// <summary>So weit weicht ein Tier einem Bauplatz höchstens aus, in Kacheln.</summary>
    public const int SHOO_RADIUS = 8;

    private (int X, int Y)? ShooTarget(int ax, int ay, int x, int y, int size)
    {
        for (int r = 1; r <= SHOO_RADIUS; r++)
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                {
                    var (tx, ty) = (ax + dx, ay + dy);
                    bool onSite = tx >= x && tx < x + size && ty >= y && ty < y + size;
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == r && !onSite && FreeWildTile(GetTile(tx, ty)))
                        return (tx, ty);
                }
        return null;
    }

    public Tile GetTile(int x, int y)
    {
        if (x >= 0 && x < Width && y >= 0 && y < Height)
            return tiles[x, y];
        return null;
    }

    /// <summary>
    /// Macht aus einer erschöpften Quelle normales Gelände: gefällter Wald,
    /// leerer Steinbruch und leere Goldmine werden zu Wiese und bebaubar.
    /// Vorher blieb die Kachel als Wald ohne Holz stehen. Die Begehbarkeit
    /// ändert sich nicht — auch Wald und Minen sind begehbar.
    /// </summary>
    public void ClearResource(Tile tile)
    {
        if (tile.Farm)
        {
            // Eine geerntete Farm-Kachel bleibt Feld: der Vorrat ist leer und sie
            // wächst wieder nach (RegrowCrop). Sie wird nicht zu Wiese abgebaut wie
            // ein gefällter Baum würde.
            tile.ResourceType = null;
            tile.ResourceAmount = 0;
            return;
        }
        tile.ResourceType = null;
        tile.ResourceAmount = 0;
        tile.Food = FoodSource.None;
        if (tile.Type is TileType.Forest or TileType.Mountain or TileType.GoldMine)
            tile.Type = TileType.Grassland;
        tile.Buildable = string.IsNullOrEmpty(tile.Building) && TileMapHelper.CanBuildOn(tile.Type);
    }

    /// <summary>
    /// Ein geleertes Schaf oder Reh verlässt den Wander-Bestand, damit es
    /// nicht als „leere" Kachel weiterwandert. Reservierungen bleiben an der
    /// Kachel hängen, hindern aber nichts mehr — sie wird ohnehin übersprungen.
    /// </summary>
    public void ClearResourceAndRemoveSheep(Tile tile)
    {
        if (tile.Food.IsWild())
            RemoveSheep(tile.X, tile.Y);
        tile.Animal = null;
        ClearResource(tile);
    }
    
    public bool IsWalkable(int x, int y)
    {
        var tile = GetTile(x, y);
        return tile != null && tile.Walkable && string.IsNullOrEmpty(tile.Building);
    }

    /// <summary>
    /// Ob Spieler <paramref name="playerId"/> die Kachel (x, y) für begehbar halten darf:
    /// hat er sie noch nie gesehen, ja - sonst verriete die Wegsuche, was im Dunkeln
    /// liegt; hat er sie gesehen, wie sie ist (IsWalkable).
    /// VERTRAG: !IsTileExplored(x, y, playerId) || IsWalkable(x, y); außerhalb der Karte false.
    /// </summary>
    public bool IsKnownWalkable(int x, int y, int playerId)
    {
        return GetTile(x, y) != null && (!IsTileExplored(x, y, playerId) || IsWalkable(x, y));
    }

    /// <summary>
    /// Der Weg für einen Laufbefehl von Spieler <paramref name="playerId"/> - geplant nur
    /// mit dem, was er weiß (IsKnownWalkable). Ein Klick ins Schwarze wirkt so immer,
    /// egal was darunter liegt, und der Weg macht keinen Bogen um ein Hindernis, das
    /// noch niemand gesehen hat. Stößt die Einheit unterwegs darauf, plant der
    /// Spielbildschirm neu.
    /// VERTRAG:
    /// - Gesucht wird auf einem eigenen MapGrid (Width × Height), dessen IsPassable genau
    ///   IsKnownWalkable(x, y, playerId) ist, mit CorePathfinding.FindPath (vier Richtungen,
    ///   schräg nur durch Mauerlücken, IsWallGap).
    /// - Das Ziel ist die Kachel unter <paramref name="end"/>, wenn sie von der Kachel unter
    ///   <paramref name="start"/> aus auf diesem Gitter erreichbar ist; sonst die erreichbare
    ///   Kachel, die ihr am nächsten liegt (Abstand der Kachelmitten; bei Gleichstand die,
    ///   die die Breitensuche vom Start aus zuerst findet). Erreichbar heißt: per
    ///   Breitensuche in vier Richtungen über passierbare Kacheln.
    /// - Rückgabe wie FindPath: Wegpunkte als Kachelmitten (GridToWorld) ohne die
    ///   Startkachel; ist das Ziel die Kachel unter end, liegt der letzte Wegpunkt genau
    ///   auf end. Ist das Ziel die Startkachel selbst, eine leere Liste.
    /// </summary>
    public List<Vector2> FindPathKnown(int playerId, Vector2 start, Vector2 end)
    {
        var path = new List<Vector2>();
        var grid = KnownGrid(playerId);

        // Startkachel, auf die Karte begrenzt
        var gridStart = WorldToGrid(start);
        int startX = Math.Clamp((int)gridStart.X, 0, Width - 1);
        int startY = Math.Clamp((int)gridStart.Y, 0, Height - 1);

        // Zielkachel unter end, ebenfalls begrenzt
        int zielX = Math.Clamp((int)MathF.Floor(end.X / TileSize), 0, Width - 1);
        int zielY = Math.Clamp((int)MathF.Floor(end.Y / TileSize), 0, Height - 1);

        // Die erreichbare Kachel, die dem Ziel am nächsten liegt
        var from = new CorePosition(startX, startY);
        var best = AoE.Core.Pathfinding.GridSearch.Nearest(grid, from, new CorePosition(zielX, zielY), IsWall);

        // Beste Kachel ist die Startkachel: kein Weg
        if (best.X == startX && best.Y == startY)
            return path;

        var steps = CorePathfinding.FindPath(grid, from, best, IsWall);

        if (steps == null || steps.Count == 0)
            return path;

        // Die erste Kachel ist die, auf der die Einheit bereits steht.
        AddWaypoints(path, steps);

        // Ist die beste Kachel genau die Zielkachel, den letzten Wegpunkt
        // durch end ersetzen, damit die Einheit genau dort ankommt.
        if (best.X == zielX && best.Y == zielY && path.Count > 0)
            path[path.Count - 1] = end;

        return path;
    }

    // Was ein Spieler für begehbar hält, als Gitter. Schickt die KI vierzig Leute auf einmal los, fragt jeder nach
    // demselben: neu gefüllt wird es erst, wenn ein anderer Spieler sucht oder sich Sicht oder Kacheln geändert haben.
    private MapGrid _knownGrid;
    private (int Player, int Fog, int Walk, bool SeesAll) _knownFor = (-1, 0, 0, false);
    private readonly Tile.WalkChanges _walkChanges = new();

    private MapGrid KnownGrid(int playerId)
    {
        var state = (playerId, FogVersion, _walkChanges.Count, SeesAll(playerId));
        if (_knownGrid != null && _knownFor == state)
            return _knownGrid;
        _knownGrid ??= new MapGrid(Width, Height);
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                _knownGrid.GetTile(x, y).IsPassable = IsKnownWalkable(x, y, playerId);
        _knownFor = state;
        return _knownGrid;
    }

    /// <summary>
    /// Ob eine Figur geradeaus von <paramref name="from"/> nach <paramref name="to"/>
    /// gehen kann (Weltkoordinaten), ohne Wasser, Wald, Felsen oder Gebäude zu streifen.
    /// Damit laufen Dorfbewohner über freies Land gerade, statt dem Zickzack der
    /// Kachelmitten zu folgen.
    /// VERTRAG: die Strecke wird in gleichen Schritten von höchstens 4 Welteinheiten
    /// abgetastet, Anfang und Ende eingeschlossen; an jeder Stelle liegen der Punkt
    /// selbst und die beiden Punkte im Abstand <paramref name="clearance"/> quer zur
    /// Strecke (links und rechts) auf begehbaren Kacheln (IsWalkable von WorldToGrid).
    /// Punkte mit negativer Koordinate gelten als nicht begehbar - WorldToGrid schneidet
    /// dort zur Null hin ab und landete sonst auf Kachel 0. Sind from und to gleich,
    /// zählt nur dieser Punkt (ohne Querpunkte).
    /// Mit <paramref name="playerId"/> zählt statt IsWalkable, was dieser Spieler für
    /// begehbar halten darf (IsKnownWalkable) - für Laufbefehle, die nichts verraten sollen.
    /// </summary>
    public bool IsSegmentWalkable(Vector2 from, Vector2 to, float clearance, int? playerId = null)
    {
        // Ist playerId gesetzt, zählt, was dieser Spieler für begehbar halten darf;
        // sonst die echte Begehbarkeit.
        bool Frei(Vector2 p) => p.X >= 0 && p.Y >= 0 && (playerId is int pid
            ? IsKnownWalkable((int)(p.X / TileSize), (int)(p.Y / TileSize), pid)
            : IsWalkable((int)(p.X / TileSize), (int)(p.Y / TileSize)));

        var d = to - from;
        float len = d.Length();
        if (len < 0.0001f)
            return Frei(from);

        int n = (int)MathF.Ceiling(len / 4f);
        var quer = new Vector2(-d.Y, d.X) / len * clearance;
        for (int i = 0; i <= n; i++)
        {
            var p = from + d * (i / (float)n);
            if (!Frei(p) || !Frei(p + quer) || !Frei(p - quer))
                return false;
        }
        return true;
    }

    /// <summary>Vorrat einer vollen Farm-Kachel (AoE II: jede Zeile ist eine 175-Nahrungsquelle).</summary>
    public const int FARM_FOOD = 175;
    /// <summary>Sekunden, bis eine geerntete Farm-Kachel wieder voll ist.</summary>
    public const float FARM_REGROW_SECONDS = 100f;

    /// <summary>
    /// Plantet ein 3×3-Getreidefeld auf der linken oberen Ecke (x, y). Jede
    /// Kachel ist eine unabhängige Nahrungskachel mit dem Vorrat <paramref name="food"/>
    /// (Standard FARM_FOOD, mit Pferdekummet mehr) und wächst nach Ernte über
    /// FARM_REGROW_SECONDS wieder nach. Die Kacheln bleiben begehbar
    /// — wie ein Beerenbusch —, nur <c>Buildable</c> wird gesperrt, damit nichts
    /// anderes darauf baut. Im harten Winter (<see cref="CanSow"/> false, JZ3) bleibt
    /// das neue Feld brach: kein Vorrat, der Countdown steht voll und läuft erst im
    /// Frühling (das Spiel lässt dann gar keine Farm anlegen; das gilt für jeden Weg hierher).
    /// </summary>
    public void PlantCrop(int x, int y, int size, int food = FARM_FOOD)
    {
        bool sow = CanSow;
        for (int bx = x; bx < x + size && bx < Width; bx++)
        {
            for (int by = y; by < y + size && by < Height; by++)
            {
                var t = GetTile(bx, by);
                if (t == null) continue;
                t.Farm = true;
                t.FarmRegrow = sow ? 0f : FARM_REGROW_SECONDS;
                t.FarmCol = bx - x;
                t.FarmRow = by - y;
                t.FarmSize = size;
                t.ResourceType = sow ? AoE.Core.Entities.Resource.Food : null;
                t.FarmFood = food;
                t.ResourceAmount = sow ? food : 0;
                t.Food = FoodSource.Farm;
                t.Walkable = true;
                t.Buildable = false;
            }
        }
    }

    /// <summary>
    /// Lässt geerntete Farm-Kacheln nachwachsen: jede Kachel mit <c>Farm ==
    /// true</c> und leerem Vorrat zählt <see cref="Tile.FarmRegrow"/> herunter;
    /// bei Null füllt sich die Kachel wieder auf 175. Eine gerade geerntete
    /// Kachel (Regrow = 0, Vorrat 0) startet den Countdown hier. Im harten Winter
    /// (<see cref="CanSow"/> false, JZ3) wächst nichts: der Countdown ruht.
    /// </summary>
    public void RegrowCrop(float dt)
    {
        if (!CanSow)
            return;
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                var t = GetTile(x, y);
                if (t == null || !t.Farm) continue;
                bool full = t.ResourceType == AoE.Core.Entities.Resource.Food && t.ResourceAmount > 0;
                if (full) continue;
                // Kachel geerntet, noch nicht gestartet: Countdown starten
                if (t.FarmRegrow <= 0f) t.FarmRegrow = FARM_REGROW_SECONDS;
                t.FarmRegrow -= dt * CropGrowth;
                if (t.FarmRegrow <= 0f)
                {
                    t.ResourceType = AoE.Core.Entities.Resource.Food;
                    // Die Kachel wächst bis zu ihrem eigenen Vorrat nach (mit Pferdekummet größer), sonst Standard
                    t.ResourceAmount = t.FarmFood > 0 ? t.FarmFood : FARM_FOOD;
                    t.FarmRegrow = 0f;   // voll, Regrow zurückgesetzt (wird beim nächsten Erntetakt neu gesetzt)
                }
            }
        }
    }

    // -----------------------------------------------------------------
    // Wege (C12): Trampelpfade rücken bei jedem Zeitaufstieg auf
    // -----------------------------------------------------------------
    // Ein Trampelpfad entsteht, wo Dorfbewohner oft abliefern (NoteDelivery). Bei einem
    // Aufstieg wird jeder vorhandene Pfad (IsPath) oder jede frühere Stufe zum neuen
    // Niveau hochgezogen; neue Arbeitswege entstehen direkt auf der
    // Stufe, die bis dahin erreicht war. Die Stufen: Feudal 1 (Pflasterstraße
    // aus Stein und Zement), Ritter 2 (Erde, Schlamm und Kies), Imperial 3
    // (verdichteter Schotter). Auf Stufe ≥ 1 laufen Einheiten 20 % schneller
    // als auf der Wiese (Spielbildschirm).

    /// <summary>
    /// Weg-Stufe, die mit einem Zeitalter einhergeht: Dunkel 0, Feudal 1,
    /// Ritter 2, Imperial 3.
    /// </summary>
    public static int LevelOfAge(Age age) => age switch
    {
        Age.Feudal => 1,
        Age.Castle => 2,
        Age.Imperial => 3,
        _ => 0
    };

    /// <summary>
    /// Die bislang erreichte Weg-Stufe (Dunkelzeit 0). Der Bildschirm setzt
    /// sie bei jedem Zeitaufstieg auf das neue Niveau.
    /// </summary>
    public int CurrentRoadLevel { get; set; }

    /// <summary>
    /// Die Kurse am Markt (F8) - wie in AoE II einer für alle Spieler: wer kauft, macht das
    /// Gut für beide teurer. Der Spielbildschirm lässt sie je Bild zurückkehren (Update).
    /// </summary>
    public MarketPrices Market { get; } = new();

    /// <summary>
    /// Ab diesem Wert von Tile.Wear ist eine Kachel ein Trampelpfad (LayPath setzt ihn). Vergleiche mit
    /// ROAD_WEAR_MIN - 0.001f: ältere Spielstände haben ihn aus sechs Tritten zu 0,05f, das ist nicht genau 0,3.
    /// </summary>
    public const float ROAD_WEAR_MIN = 0.3f;

    /// <summary>
    /// Zeitaufstieg: alle vorhandenen Trampelpfade (Wear mindestens ROAD_WEAR_MIN, C16)
    /// und alle früheren Wege steigen auf <paramref name="level"/> auf,
    /// falls sie darunter liegen — es fällt nichts ab. VERTRAG: außerhalb der
    /// Karte nichts; <paramref name="level"/> 0..3.
    /// </summary>
    public void UpgradeRoads(int level)
    {
        if (level <= 0)
            return;
        CurrentRoadLevel = Math.Max(CurrentRoadLevel, level);
        foreach (var tile in tiles)
        {
            if ((tile.Wear >= ROAD_WEAR_MIN - 0.001f || tile.RoadLevel > 0) && tile.RoadLevel < level)
                tile.RoadLevel = level;
        }
    }

    // -----------------------------------------------------------------
    // Wege von Gebäuden (C16, C16c): ab der Feudalzeit führt von jedem fertigen
    // Gebäude ein Weg bis an das Stadtzentrum seines Besitzers
    // -----------------------------------------------------------------

    /// <summary>
    /// Kosten einer Kachel, die für den Weg eines Gebäudes neu Weg werden müsste (C16c); eine
    /// Kachel, die schon Weg ist, kostet 1. Ein vorhandener Weg wird deshalb mitbenutzt, solange
    /// er höchstens dreimal so lang ist wie die neuen Kacheln, die er erspart - so bündeln sich
    /// die Wege zu Straßen ins Dorfzentrum, statt dicht nebeneinander zu laufen.
    /// </summary>
    public const int ROAD_NEW_TILE_COST = 3;

    /// <summary>
    /// Ob auf der Kachel (x, y) ein Weg angelegt werden darf (C16): Wiese oder Sand,
    /// begehbar, ohne Gebäude, ohne Rohstoff und kein Feld.
    /// VERTRAG: true genau dann, wenn GetTile(x, y) nicht null ist, ihr Type
    /// TileType.Grassland oder TileType.Sand ist, IsWalkable(x, y) gilt, ihr
    /// ResourceType null ist und Farm false - sonst false (auch außerhalb der Karte).
    /// </summary>
    public bool CanCarryRoad(int x, int y)
    {
        var tile = GetTile(x, y);
        if (tile == null)
            return false;
        if (tile.Type != TileType.Grassland && tile.Type != TileType.Sand)
            return false;
        if (!IsWalkable(x, y))
            return false;
        if (tile.ResourceType != null)
            return false;
        if (tile.Farm)
            return false;
        return true;
    }

    /// <summary>
    /// Legt einen Weg von der Vorderseite des Gebäudes <paramref name="building"/> bis an ein
    /// Stadtzentrum seines Besitzers (C16c) und gibt zurück, wie viele Kacheln dabei Weg geworden
    /// oder aufgestiegen sind. Eine Höchstlänge gibt es nicht: auch ein Lager weit draußen bekommt
    /// seinen Weg, solange einer möglich ist. Vorhandene Wege und Trampelpfade werden mitbenutzt,
    /// wo sie sich lohnen (ROAD_NEW_TILE_COST); ein Weg, der nicht zum Stadtzentrum führt, ist
    /// aber kein Ende mehr. Neue Kacheln laufen schräg auf das Stadtzentrum zu statt im Winkel.
    /// VERTRAG:
    /// - level &lt;= 0 (Dunkle Zeit) oder building.Core.BuildingType ==
    ///   AoE.Core.Entities.BuildingType.TownCenter: nichts ändern, Rückgabe 0.
    /// - Zentren: alle ANDEREN Gebäude aus Buildings mit demselben OwnerId wie building und
    ///   Core.BuildingType == AoE.Core.Entities.BuildingType.TownCenter. Keins: nichts ändern,
    ///   Rückgabe 0.
    /// - Ring eines Gebäudes g: alle Kacheln mit x von g.X - 1 bis g.X + g.Width und y von
    ///   g.Y - 1 bis g.Y + g.Height, ohne die Grundfläche (x von g.X bis g.X + g.Width - 1 und
    ///   zugleich y von g.Y bis g.Y + g.Height - 1).
    /// - Startkacheln: die Reihe direkt unter der Grundfläche (y = building.Y + building.Height,
    ///   x von building.X bis building.X + building.Width - 1, aufsteigend), soweit CanCarryRoad.
    ///   Ist dort keine frei, alle Kacheln aus dem Ring von building (x außen aufsteigend, darin
    ///   y aufsteigend), soweit CanCarryRoad. Gibt es auch dort keine: nichts ändern, Rückgabe 0.
    /// - Kosten(x, y): 1, wenn die Kachel RoadLevel &gt;= 1 hat oder Trampelpfad ist, sonst ROAD_NEW_TILE_COST.
    /// - Abstand dist(x, y), kürzeste Kosten zum Ring eines Zentrums (Dijkstra mit
    ///   PriorityQueue, dist als int[Width, Height], unerreicht int.MaxValue): jede Kachel aus dem
    ///   Ring eines Zentrums mit CanCarryRoad hat dist = Kosten(x, y); jede andere Kachel mit
    ///   CanCarryRoad hat dist = das kleinste dist ihrer vier Nachbarn + Kosten(x, y); Kacheln ohne
    ///   CanCarryRoad bleiben unerreicht. Die Suche darf enden, sobald eine Kachel aus der
    ///   Warteschlange kommt, deren dist größer ist als das einer schon herausgenommenen
    ///   Startkachel. Ist keine Startkachel erreicht: nichts ändern, Rückgabe 0.
    /// - Nähe(x, y): Quadrat des Abstands von (x + 0.5f, y + 0.5f) zur Mitte
    ///   (X + Width / 2f, Y + Height / 2f) des Zentrums, dessen Mitte der Mitte von building am
    ///   nächsten liegt (bei Gleichstand das erste in Buildings).
    /// - Erste Kachel des Wegs: unter den Startkacheln mit dem kleinsten dist die mit der kleinsten
    ///   Nähe, bei Gleichstand die erste in der Reihenfolge der Startkacheln.
    /// - Weg: von der ersten Kachel aus, solange dist(aktuell) &gt; Kosten(aktuell), weiter zu dem
    ///   Nachbarn (rechts x + 1, links x - 1, unten y + 1, oben y - 1) mit CanCarryRoad und
    ///   dist == dist(aktuell) - Kosten(aktuell); gibt es mehrere, der mit der kleinsten Nähe, bei
    ///   Gleichstand der erste in dieser Reihenfolge. Die Kachel mit dist == Kosten liegt am Ring
    ///   eines Zentrums und ist die letzte. Erst den ganzen Weg bestimmen, dann ändern: Kosten und
    ///   dist gelten für den Stand vor der ersten Änderung.
    /// - Jede Kachel des Wegs bekommt RoadLevel = Math.Max(RoadLevel, level). Rückgabe: die Zahl
    ///   der Kacheln, deren RoadLevel sich dabei geändert hat.
    /// </summary>
    public int ConnectBuilding(Building building, int level)
    {
        // (a) Dunkle Zeit oder das Gebäude selbst ein Stadtzentrum: nichts tun.
        if (level <= 0 || building.Core.BuildingType == AoE.Core.Entities.BuildingType.TownCenter)
            return 0;

        // Zentren des Besitzers (ohne das Gebäude selbst).
        var centers = Buildings
            .Where(g => g != building && g.OwnerId == building.OwnerId
                && g.Core.BuildingType == AoE.Core.Entities.BuildingType.TownCenter)
            .ToList();
        if (centers.Count == 0)
            return 0;

        // (c) Startkacheln: erst die Reihe unter der Grundfläche, sonst der Ring.
        var starts = new List<(int X, int Y)>();
        for (int x = building.X; x < building.X + building.Width; x++)
        {
            int y = building.Y + building.Height;
            if (CanCarryRoad(x, y))
                starts.Add((x, y));
        }
        if (starts.Count == 0)
        {
            for (int x = building.X - 1; x <= building.X + building.Width; x++)
            {
                for (int y = building.Y - 1; y <= building.Y + building.Height; y++)
                {
                    if (!InRing(building, x, y)) continue;
                    if (CanCarryRoad(x, y))
                        starts.Add((x, y));
                }
            }
        }
        if (starts.Count == 0)
            return 0;

        // Das Zentrum, dessen Mitte der Mitte von building am nächsten liegt.
        var target = centers
            .OrderBy(c => (c.X + c.Width / 2f - (building.X + building.Width / 2f)) * (c.X + c.Width / 2f - (building.X + building.Width / 2f))
                        + (c.Y + c.Height / 2f - (building.Y + building.Height / 2f)) * (c.Y + c.Height / 2f - (building.Y + building.Height / 2f)))
            .First();

        // Erst den ganzen Weg bestimmen, dann ändern: jede Kachel auf mindestens level heben.
        int changed = 0;
        foreach (var (x, y) in RoadRoute(starts, centers, target))
        {
            var tile = GetTile(x, y);
            if (tile == null) continue;
            int neu = Math.Max(tile.RoadLevel, level);
            if (neu != tile.RoadLevel)
            {
                tile.RoadLevel = neu;
                changed++;
            }
        }
        return changed;
    }

    /// <summary>Der Rahmen von einer Kachel um die Grundfläche eines Gebäudes.</summary>
    private static bool InRing(Building g, int x, int y)
    {
        bool inX = x >= g.X - 1 && x <= g.X + g.Width;
        bool inY = y >= g.Y - 1 && y <= g.Y + g.Height;
        bool inFootprint = x >= g.X && x <= g.X + g.Width - 1
            && y >= g.Y && y <= g.Y + g.Height - 1;
        return inX && inY && !inFootprint;
    }

    /// <summary>
    /// Der billigste Weg von einer der Startkacheln bis an den Ring eines der Gebäude <paramref name="centers"/>, wie im
    /// Vertrag von <see cref="ConnectBuilding"/>; unter gleich billigen der, der schräg auf <paramref name="target"/>
    /// zuläuft. Leer, wenn keiner möglich ist. Ändert nichts.
    /// </summary>
    private List<(int X, int Y)> RoadRoute(List<(int X, int Y)> starts, List<Building> centers, Building target)
    {
        var path = new List<(int X, int Y)>();
        if (starts.Count == 0)
            return path;

        // (d) Kosten einer Kachel: vorhandener Weg ist billig, neue Kachel teuer.
        int Cost(int x, int y)
        {
            var tile = GetTile(x, y);
            return tile != null && (tile.RoadLevel >= 1 || tile.IsPath) ? 1 : ROAD_NEW_TILE_COST;
        }

        // (e) Dijkstra: kürzeste Kosten vom Ring eines Zentrums aus.
        var dist = new int[Width, Height];
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                dist[x, y] = int.MaxValue;

        var queue = new PriorityQueue<(int X, int Y), int>();
        foreach (var center in centers)
        {
            for (int x = center.X - 1; x <= center.X + center.Width; x++)
            {
                for (int y = center.Y - 1; y <= center.Y + center.Height; y++)
                {
                    if (!InRing(center, x, y)) continue;
                    if (!CanCarryRoad(x, y)) continue;
                    if (dist[x, y] != int.MaxValue) continue;
                    dist[x, y] = Cost(x, y);
                    queue.Enqueue((x, y), dist[x, y]);
                }
            }
        }

        var startSet = new HashSet<(int X, int Y)>(starts);
        int best = int.MaxValue;
        while (queue.TryDequeue(out var p, out int d))
        {
            // Veralteter Eintrag: überspringen.
            if (d != dist[p.X, p.Y])
                continue;
            // Besser als jede erreichte Startkachel: abbrechen.
            if (d > best)
                break;
            if (startSet.Contains(p))
                best = d;
            // Vier Nachbarn.
            foreach (var (nx, ny) in new[] { (p.X + 1, p.Y), (p.X - 1, p.Y), (p.X, p.Y + 1), (p.X, p.Y - 1) })
            {
                if (!CanCarryRoad(nx, ny)) continue;
                int nd = d + Cost(nx, ny);
                if (nd < dist[nx, ny])
                {
                    dist[nx, ny] = nd;
                    queue.Enqueue((nx, ny), nd);
                }
            }
        }

        // (f) Keine Startkachel erreicht: nichts ändern.
        if (best == int.MaxValue)
            return path;

        // Nähe einer Kachel zur Mitte des Zentrums (quadratischer Abstand).
        float Near(int x, int y)
        {
            float dx = x + 0.5f - (target.X + target.Width / 2f);
            float dy = y + 0.5f - (target.Y + target.Height / 2f);
            return dx * dx + dy * dy;
        }

        // (h) Den Weg bestimmen: von der besten Startkachel aus dem dist-Gradienten folgen.
        var current = starts.Where(s => dist[s.X, s.Y] == best).OrderBy(s => Near(s.X, s.Y)).First();
        path.Add(current);
        while (dist[current.X, current.Y] > Cost(current.X, current.Y))
        {
            int rest = dist[current.X, current.Y] - Cost(current.X, current.Y);
            var next = new[] { (current.X + 1, current.Y), (current.X - 1, current.Y), (current.X, current.Y + 1), (current.X, current.Y - 1) }
                .Where(n => CanCarryRoad(n.Item1, n.Item2) && dist[n.Item1, n.Item2] == rest)
                .OrderBy(n => Near(n.Item1, n.Item2))
                .First();
            current = next;
            path.Add(current);
        }
        return path;
    }

    // -----------------------------------------------------------------
    // Schaf- und Reh-Wanderung (Wild)
    // -----------------------------------------------------------------
    // Schafe (FoodSource.Sheep, 100 Nahrung) und Rehe (FoodSource.Deer,
    // 150 Nahrung) sind Nahrungskacheln, die über die Wiese wandern. Jede
    // Tierart hat ihre eigene Koordinatenliste, jedes Tier seinen eigenen
    // Takt (WildAnimal auf der Kachel); beide Arten teilen
    // sich die Reservierung _claimed — ist eine Kachel reserviert (ein
    // Dorfbewohner erntet bzw. jagt gerade), bleibt das Tier stehen, damit
    // der Dorfbewohner es nicht im Stich lässt.
    private readonly List<(int x, int y)> _sheepCoords = new List<(int, int)>();
    private readonly List<(int x, int y)> _deerCoords = new List<(int, int)>();
    private readonly List<(int x, int y)> _rabbitCoords = new List<(int, int)>();
    private readonly List<(int x, int y)> _boarCoords = new List<(int, int)>();
    private readonly List<(int x, int y)> _cattleCoords = new List<(int, int)>();
    private readonly HashSet<(int x, int y)> _claimed = new HashSet<(int, int)>();
    private readonly Random _wildRng = TestSeed is int seed ? new Random(seed + 1) : new Random();

    /// <summary>Sekunden, die ein Tier für einen Schritt auf die Nachbarkachel braucht.</summary>
    public const float WILD_STEP_SECONDS = 1.0f;

    /// <summary>
    /// Ein frisch aufgestelltes Tier: zufälliges Aussehen und Blickrichtung, der
    /// erste Schritt zu einer zufälligen Zeit im Takt - sonst zöge die ganze
    /// Herde im Gleichschritt los.
    /// </summary>
    private WildAnimal NewAnimal(float maxSeconds) => new WildAnimal
    {
        NetId = NewNetId(),
        Look = _wildRng.Next(int.MaxValue),
        FacingLeft = _wildRng.Next(2) == 0,
        WanderTimer = _RandomRange(_wildRng, 0f, maxSeconds),
    };

    /// <summary>Anzahl der Schafe auf dieser Karte (auch reservierte).</summary>
    public int SheepCount => _sheepCoords.Count;

    /// <summary>Anzahl der Rehe auf dieser Karte (auch reservierte).</summary>
    public int DeerCount => _deerCoords.Count;

    /// <summary>Anzahl der Kaninchen und der Wildschweine auf dieser Karte.</summary>
    public int RabbitCount => _rabbitCoords.Count;
    public int BoarCount => _boarCoords.Count;

    /// <summary>Anzahl der Rinder auf dieser Karte (RI, Ägypten).</summary>
    public int CattleCount => _cattleCoords.Count;

    /// <summary>Ob <c>(x, y)</c> eine reservierte Wild-Kachel ist.</summary>
    public bool IsClaimed(int x, int y) => _claimed.Contains((x, y));

    /// <summary>
    /// Bearbeitet schon ein anderer Dorfbewohner als <paramref name="except"/> die Feldkachel
    /// (x, y)? Je Feldkachel arbeitet höchstens einer - ein Feld trägt so viele Bauern, wie es
    /// Kacheln hat (Nutzer 2026-11-01). Die Kachel gehört ihm, solange sie die Quelle seines
    /// laufenden Nahrungsauftrags ist (Phase nicht Done), auch auf dem Weg zur Abgabe und zurück.
    /// Aus den Aufträgen gerechnet, nicht gespeichert - so stimmt es auch nach dem Laden.
    /// </summary>
    public bool IsFarmTaken(int x, int y, Unit except = null)
    {
        foreach (var u in Units)
        {
            if (ReferenceEquals(u, except) || u.State == AoE.Core.Entities.UnitState.Dead)
                continue;
            if (u.Job is { } job && job.Phase != AoE.Core.Economy.GatherPhase.Done
                && job.Resource == Resource.Food && job.Source.X == x && job.Source.Y == y)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Die Feldkachel, die <paramref name="farmer"/> bearbeiten darf, möglichst nah an (x, y):
    /// eine Feldkachel mit Vorrat, die kein anderer bearbeitet (<see cref="IsFarmTaken"/>).
    /// VERTRAG: zuerst die Kacheln desselben Felds wie (x, y) - (x, y) selbst, wenn frei -,
    /// dann die jedes anderen Felds höchstens <paramref name="maxDistance"/> Kacheln
    /// (Chebyshev) von (x, y); je nach Luftlinie zu (x, y). Keine frei: null.
    /// </summary>
    public (int X, int Y)? FreeFarmTile(int x, int y, Unit farmer, int maxDistance)
    {
        // Ein Feld erkennt man an seiner linken oberen Ecke
        var start = GetTile(x, y);
        (int, int)? field = start is { Farm: true } ? (x - start.FarmCol, y - start.FarmRow) : null;

        (int X, int Y)? best = null;
        (int, long) bestKey = (int.MaxValue, long.MaxValue);
        for (int cx = x - maxDistance; cx <= x + maxDistance; cx++)
        {
            for (int cy = y - maxDistance; cy <= y + maxDistance; cy++)
            {
                var t = GetTile(cx, cy);
                if (t is not { Farm: true } || t.ResourceType != Resource.Food || t.ResourceAmount <= 0
                    || !IsWalkable(cx, cy))
                    continue;
                // Desselbe Feld vor jedem anderen, darin nach Abstand
                var key = (field == (cx - t.FarmCol, cy - t.FarmRow) ? 0 : 1,
                           (long)(cx - x) * (cx - x) + (long)(cy - y) * (cy - y));
                if (key.CompareTo(bestKey) >= 0 || IsFarmTaken(cx, cy, farmer))
                    continue;
                best = (cx, cy);
                bestKey = key;
            }
        }
        return best;
    }

    /// <summary>
    /// Synchronisiert die Reservierungen mit der Realität: <paramref name="aktiv"/>
    /// sind die Schaf- und Reh-Kacheln, die gerade ein Dorfbewohner erntet bzw.
    /// jagt (Phase Gathering). Genau die bleiben stehen; alle anderen
    /// Reservierungen verfallen, damit die freilaufenden Tiere wieder wandern
    /// dürfen.
    /// </summary>
    public void SyncSheepClaims(HashSet<(int x, int y)> aktiv)
    {
        foreach (var p in _claimed)
            if (!aktiv.Contains(p))
                _claimed.Remove(p);
        foreach (var p in aktiv)
            _claimed.Add(p);
    }

    /// <summary>
    /// Schlachtet das Schaf bzw. Reh auf (x, y): ein Dorfbewohner hat angefangen,
    /// es abzubauen. Es bleibt sofort stehen, auch mitten im Schritt, und wandert
    /// nie mehr weiter - auch nicht, wenn der Dorfbewohner abliefert oder
    /// abgezogen wird.
    /// </summary>
    public void Slaughter(int x, int y)
    {
        var t = GetTile(x, y);
        if (t == null || !t.Food.IsWild()) return;
        t.Animal ??= new WildAnimal { NetId = NewNetId() };
        t.Animal.Slaughtered = true;
        t.Animal.Glide = 0f;
    }

    /// <summary>
    /// Taktet die Schaf-Wanderung. Aufruf: jedes Frame mit
    /// <c>gameTime.ElapsedGameTime.TotalSeconds</c>.
    /// </summary>
    public void UpdateSheep(float dt)
    {
        UpdateWild(_sheepCoords, dt, Settings.SheepWanderSecondsMin, Settings.SheepWanderSecondsMax,
                   Settings.SheepWanderRadius, FoodSource.Sheep);
    }

    /// <summary>
    /// Taktet die Reh-Wanderung — eigene Herde, eigener Takt. Seit F11 fliehen Rehe: steht
    /// eine lebende Einheit höchstens Settings.DeerFleeRadiusTiles (Chebyshev) von ihrer
    /// Kachel, treten sie ihr im Fluchttempo (Settings.DeerFleeStepSeconds) einen Schritt
    /// weit von ihr weg und zeigen dabei die Sprungbilder (WildAnimal.Fleeing) - aber nur,
    /// solange sie unverletzt sind (Health mindestens Settings.DeerHealth). Fluchttempo
    /// und Verletztes-Stehenholen zusammen holen: ein Dorfbewohner ist schneller und kann
    /// sie erlegen (AttackAnimal). Geschlachtete und reservierte Rehe stehen wie zuvor.
    /// VERTRAG: wie UpdateWild, nur dass vor dem Wandertakt die Flucht geprüft wird;
    /// Fluchtschritte nehmen die freie Nachbarkachel mit dem größten Abstand zur Bedrohung
    /// (FleeStep), und WildAnimal.Fleeing steht genau während eines Fluchtschritts.
    /// </summary>
    public void UpdateDeer(float dt, IReadOnlyList<Unit> units)
    {
        // Die Kachel jeder lebenden Einheit einmal je Takt, nicht je Tier
        _fleeThreats.Clear();
        foreach (Unit u in units)
        {
            if (u.State == AoE.Core.Entities.UnitState.Dead || u.Health <= 0)
                continue;
            var g = WorldToGrid(u.Position);
            _fleeThreats.Add((u, (int)g.X, (int)g.Y));
        }
        UpdateFleeing(_deerCoords, FoodSource.Deer, dt);
        UpdateFleeing(_cattleCoords, FoodSource.Cattle, dt);   // RI: Rinder fliehen wie Rehe
    }

    private readonly List<(Unit Unit, int X, int Y)> _fleeThreats = new();

    /// <summary>Der Takt einer fliehenden Tierart (Reh, Rind) - Vertrag siehe UpdateDeer.</summary>
    private void UpdateFleeing(List<(int x, int y)> coords, FoodSource source, float dt)
    {
        coords.RemoveAll(c => GetTile(c.x, c.y)?.Food != source);
        for (int i = 0; i < coords.Count; i++)
        {
            var (sx, sy) = coords[i];
            var t = GetTile(sx, sy);
            t.Animal ??= NewAnimal(Settings.DeerWanderSecondsMax);
            var tier = t.Animal;
            tier.Glide = Math.Max(0f, tier.Glide - dt);
            if (tier.Slaughtered || _claimed.Contains((sx, sy)) || t.ResourceAmount <= 0)
            {
                tier.Fleeing = false;
                continue;
            }

            // Die nächste lebende Einheit in Fluchtradius - nur ihre Kachel zählt sie.
            Unit threat = null;
            int bestD = int.MaxValue;
            foreach (var (u, ux, uy) in _fleeThreats)
            {
                int d = Math.Max(Math.Abs(ux - sx), Math.Abs(uy - sy));
                if (d < bestD)
                {
                    bestD = d;
                    threat = u;
                }
            }

            // F11: nur das unverletzte Reh flieht - ein Treffer sitzt, und es steht, bis
            // es erlegt ist. Sonst flöhen ihm die Rehe auf freier Wiese für immer davon.
            if (threat != null && bestD <= Settings.DeerFleeRadiusTiles && tier.Health >= PredatorMaxHealth(source))
            {
                tier.Fleeing = true;
                if (tier.Glide > 0f)
                    continue;   // mitten im Sprung wird nicht umgebogen
                // Der lange Wandertakt darf die Flucht nicht bremsen - höchstens eine
                // Fluchttrittzeit bis zum nächsten Sprung.
                if (tier.WanderTimer > Settings.DeerFleeStepSeconds)
                    tier.WanderTimer = Settings.DeerFleeStepSeconds;
                tier.WanderTimer -= dt;
                if (tier.WanderTimer > 0f)
                    continue;
                tier.WanderTimer = _RandomRange(_wildRng,
                    Settings.DeerFleeStepSeconds * 0.85f, Settings.DeerFleeStepSeconds * 1.15f);
                if (FleeStep(t, threat.Position, source) is { } flucht)
                    coords[i] = flucht;
                continue;
            }

            // Keine Bedrohung: wie zuvor in Ruhe äsend umherziehen.
            tier.Fleeing = false;
            tier.WanderTimer -= dt;
            if (tier.WanderTimer > 0f || tier.Glide > 0f)
                continue;
            tier.WanderTimer = _RandomRange(_wildRng, Settings.DeerWanderSecondsMin, Settings.DeerWanderSecondsMax);
            if (WanderStep(t, Settings.DeerWanderRadius, source) is { } ziel)
                coords[i] = ziel;
        }
    }

    /// <summary>Taktet das Hoppeln der Kaninchen - flink, kurzer Takt.</summary>
    public void UpdateRabbits(float dt)
    {
        UpdateWild(_rabbitCoords, dt, Settings.RabbitWanderSecondsMin, Settings.RabbitWanderSecondsMax,
                   Settings.RabbitWanderRadius, FoodSource.Rabbit);
    }

    // Die Wanderung der Wildschweine takten seit F11 in TileMap.UpdatePredators mit -
    // sie wehren sich und verfolgen ihre Angreifer, das braucht die Einheitenliste.

    /// <summary>
    /// Der gemeinsame Wandertakt: jedes freie Tier hat seinen eigenen Zähler
    /// und macht, wenn er abgelaufen und der letzte Schritt beendet ist, einen
    /// Schritt auf eine freie Nachbarwiese; danach wartet es wieder min bis max
    /// Sekunden. Reservierte Tiere (ein Dorfbewohner erntet bzw. jagt sie
    /// gerade) bleiben stehen; ein laufender Schritt endet trotzdem.
    /// </summary>
    private void UpdateWild(List<(int x, int y)> coords, float dt, float min, float max, int radius,
                            FoodSource source)
    {
        coords.RemoveAll(c => GetTile(c.x, c.y)?.Food != source);
        for (int i = 0; i < coords.Count; i++)
        {
            var (sx, sy) = coords[i];
            var t = GetTile(sx, sy);
            t.Animal ??= NewAnimal(max);
            var tier = t.Animal;
            tier.Glide = Math.Max(0f, tier.Glide - dt);
            if (tier.Slaughtered || _claimed.Contains((sx, sy)) || t.ResourceAmount <= 0)
                continue;   // geschlachtet, reserviert bzw. leer: bleibt stehen
            tier.WanderTimer -= dt;
            if (tier.WanderTimer > 0f || tier.Glide > 0f)
                continue;
            tier.WanderTimer = _RandomRange(_wildRng, min, max);
            if (WanderStep(t, radius, source) is { } ziel)
                coords[i] = ziel;
        }
    }

    /// <summary>
    /// Ein Schritt eines Tiers auf eine freie Wiesen-Kachel im Umkreis radius:
    /// Nahrung und Tier ziehen um, die alte Kachel wird Wiese. Das Tier blickt
    /// in Schrittrichtung und merkt sich, woher es kam (FromX, FromY, Glide).
    /// Gibt die neue Kachel zurück, oder null, wenn kein Ziel frei war.
    /// VERTRAG (zusätzlich): die ersten acht Versuche verwerfen Schritte ohne
    /// Seitenanteil (dx == 0) - das Tier zeigt sich nur von der Seite und ginge sonst
    /// seitwärts gewandt nach oben oder unten; erst danach sind sie erlaubt.
    /// </summary>
    private (int x, int y)? WanderStep(Tile t, int radius, FoodSource source)
    {
        for (int attempt = 0; attempt < 12; attempt++)
        {
            int dx = _wildRng.Next(-radius, radius + 1);
            int dy = _wildRng.Next(-radius, radius + 1);
            if (dx == 0 && dy == 0) continue;
            // Die ersten acht Versuche verwerfen Schritte ohne Seitenanteil
            // (dx == 0): das Tier zeigt sich nur von der Seite und ginge sonst
            // seitwärts gewandt nach oben oder unten; erst danach sind sie erlaubt.
            if (dx == 0 && attempt < 8) continue;
            if (!FreeWildTile(GetTile(t.X + dx, t.Y + dy))) continue;
            return MoveAnimal(t, dx, dy, source);
        }
        return null;
    }

    /// <summary>
    /// Ein Fluchtschritt des Rehs (F11): die freie Nachbarkachel (zulässig wie bei
    /// WanderStep) mit dem größten Abstand zum Flucht punkt <paramref name="threatPos"/> -
    /// diagonal gemessen, Luftlinie von Kachelmitte zu Kachelmitte. Liegt kein freier
    /// Schritt weiter weg als die eigene Kachel, bleibt das Tier stehen (null).
    /// </summary>
    private (int x, int y)? FleeStep(Tile t, Vector2 threatPos, FoodSource source)
    {
        Vector2 own = GridToWorld(new Vector2(t.X, t.Y));
        float bestD = Vector2.DistanceSquared(own, threatPos);
        int bestDx = 0, bestDy = 0;
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                if (!FreeWildTile(GetTile(t.X + dx, t.Y + dy))) continue;
                Vector2 n = GridToWorld(new Vector2(t.X + dx, t.Y + dy));
                float d = Vector2.DistanceSquared(n, threatPos);
                if (d > bestD)
                {
                    bestD = d;
                    bestDx = dx;
                    bestDy = dy;
                }
            }
        }
        return bestDx == 0 && bestDy == 0 ? null : MoveAnimal(t, bestDx, bestDy, source);
    }

    /// <summary>
    /// Zieht das Tier auf (dx, dy) um: Nahrung und WildAnimal ziehen mit, die alte Kachel
    /// wird Wiese. Das Tier merkt sich den Schritt (FromX, FromY, Glide) und blickt in
    /// Schrittrichtung. Gibt die neue Kachel zurück.
    /// </summary>
    private (int x, int y) MoveAnimal(Tile t, int dx, int dy, FoodSource source)
    {
        var tier = t.Animal;
        tier.FromX = -dx;
        tier.FromY = -dy;
        tier.Glide = WILD_STEP_SECONDS;
        if (dx != 0) tier.FacingLeft = dx < 0;
        var target = GetTile(t.X + dx, t.Y + dy);
        target.Food = source;
        target.ResourceType = Resource.Food;
        target.ResourceAmount = t.ResourceAmount;
        target.Animal = tier;
        t.Food = FoodSource.None;
        t.ResourceType = null;
        t.ResourceAmount = 0;
        t.Animal = null;
        return (target.X, target.Y);
    }

    /// <summary>
    /// Freie Wiese für einen Tiertritt: Grasland ohne Gebäude, Farm, Rohstoff und
    /// anderes Wild (dieselben Regeln, die WanderStep bisher inline prüfte).
    /// </summary>
    private static bool FreeWildTile(Tile n)
        => n != null
            && n.Type == TileType.Grassland
            && string.IsNullOrEmpty(n.Building)
            && !n.Farm
            && !(n.ResourceType != null && n.ResourceAmount > 0)
            && n.Food == FoodSource.None;

    // --- Aas verdirbt (F11) -------------------------------------------------------------
    private float _spoilCarry;

    /// <summary>
    /// Erlegtes Wild verliert langsam Nahrung (F11): von einer erlegten Sau, einem Reh
    /// oder Bär gehen Settings.MeatSpoilPerSecond Nahrung je Sekunde weg - die Sammel-
    /// mannschaft muss groß genug sein. Ist das Aas leer, verschwindet die Kachel wie ein
    /// leer gesammelter Rohstoff (ClearResourceAndRemoveSheep). Aufgerufen aus dem
    /// Spielbildschirm (UpdateUnits) jedes Bild.
    /// VERTRAG: Nahrung wird ganzzahlig abgezogen; der Rest bleibt über die Bilder
    /// hinweg stehen (_spoilCarry). Leere Aaskacheln fallen aus den Wander-Beständen.
    /// </summary>
    public void UpdateSpoilage(float dt)
    {
        if (Settings.MeatSpoilPerSecond <= 0f)
            return;
        _spoilCarry += Settings.MeatSpoilPerSecond * dt;
        int n = (int)_spoilCarry;
        if (n <= 0)
            return;
        _spoilCarry -= n;

        foreach (var coords in new[] { _deerCoords, _boarCoords, _bearCoords, _crocodileCoords, _cattleCoords })
        {
            for (int i = coords.Count - 1; i >= 0; i--)
            {
                var t = GetTile(coords[i].x, coords[i].y);
                if (t?.Food.Spoils() != true || t.Animal is not { Slaughtered: true })
                    continue;
                if (t.ResourceType != Resource.Food || t.ResourceAmount <= 0)
                    continue;
                if (t.ResourceAmount > n)
                {
                    t.ResourceAmount -= n;
                    continue;
                }
                // Leer: das Aas ist weg, die Kachel wird wieder Wiese.
                ClearResourceAndRemoveSheep(t);
            }
        }
    }

    /// <summary>
    /// Die Aas-Stufe der Kachel (F11): 0 volles Fleisch, 1 drei Viertel, 2 die Hälfte,
    /// 3 das letzte Viertel - gemessen an der vollen Nahrung seiner Art (Settings.DeerFood,
    /// BoarFood, BearFood), dieselben angebrochenen Viertel wie Tile.PileStage (R2).
    /// Liegt kein Aas, 0.
    /// </summary>
    public int MeatStage(int x, int y)
    {
        var t = GetTile(x, y);
        if (t?.Food.Spoils() != true || t.Animal is not { Slaughtered: true } || t.ResourceType != Resource.Food)
            return 0;
        int full = t.Food switch
        {
            FoodSource.Deer => Settings.DeerFood,
            FoodSource.Boar => Settings.BoarFood,
            FoodSource.Bear => Settings.BearFood,
            FoodSource.Crocodile => Settings.CrocodileFood,
            FoodSource.Cattle => Settings.CattleFood,
            _ => 0,
        };
        if (full <= 0 || t.ResourceAmount >= full)
            return 0;
        int quarters = Math.Max(1, (4 * Math.Max(0, t.ResourceAmount) + full - 1) / full);
        return 4 - quarters;
    }

    /// <summary>
    /// Entfernt ein Wild endgültig — es wurde leer gesammelt bzw. gejagt.
    /// Wird von <see cref="ClearResource"/> aufgerufen, wenn die Kachel leer
    /// ist und Schaf oder Reh trägt.
    /// </summary>
    public void RemoveSheep(int x, int y)
    {
        _sheepCoords.Remove((x, y));
        _deerCoords.Remove((x, y));
        _rabbitCoords.Remove((x, y));
        _boarCoords.Remove((x, y));
        _bearCoords.Remove((x, y));
        _wolfCoords.Remove((x, y));
        _crocodileCoords.Remove((x, y));
        _snakeCoords.Remove((x, y));
        _cattleCoords.Remove((x, y));
        _leopardCoords.Remove((x, y));
    }

    /// <summary>Zufallszahl in [min, max) mit gegebenem Generator.</summary>
    internal static float _RandomRange(Random rng, float min, float max)
        => min + (float)(rng.NextDouble() * (max - min));
    
    public Vector2 WorldToGrid(Vector2 worldPosition)
    {
        return new Vector2(
            (int)(worldPosition.X / TileSize),
            (int)(worldPosition.Y / TileSize)
        );
    }
    
    public Vector2 GridToWorld(Vector2 gridPosition)
    {
        return new Vector2(
            gridPosition.X * TileSize + TileSize / 2,
            gridPosition.Y * TileSize + TileSize / 2
        );
    }
    
    // --- Navigation ------------------------------------------------------
    // Die Wegfindung liegt in AoE.Core (A* mit Manhattan-Heuristik). Hier
    // wird nur die Begehbarkeit der Spielkarte in ein MapGrid gespiegelt.

    private MapGrid _navGrid;
    private bool _navDirty = true;

    /// <summary>
    /// Navigationsgitter für die Kernbibliothek. Wird nur neu aufgebaut,
    /// wenn sich die Begehbarkeit geändert hat — bei 100×100 Kacheln lohnt
    /// es sich, das nicht bei jedem Rechtsklick zu tun.
    /// </summary>
    private MapGrid NavGrid
    {
        get
        {
            _navGrid ??= new MapGrid(Width, Height);
            if (_navDirty)
            {
                // Nur die Begehbarkeit auffrischen. Das Gitter selbst bleibt
                // bestehen, weil daran die Sichtbarkeitszustände und die
                // angemeldeten Einheiten hängen.
                for (int x = 0; x < Width; x++)
                {
                    for (int y = 0; y < Height; y++)
                    {
                        var navTile = _navGrid.GetTile(x, y);
                        if (navTile != null)
                        {
                            // Wasser und jede besetzte (Gebäude-)Kachel sind
                            // für die Wegsuche gesperrt. Die reine Begehbar-
                            // keits-Prüfung <see cref="IsWalkable"/> bleibt
                            // für Steh- und Arbeitbarkeits-Entscheidungen
                            // (Fisch vom Ufer, Bau am Rand) — die Wegsuche
                            // selbst braucht das härtere Kriterium.
                            bool besetzt = GetTile(x, y)?.Building != null;
                            navTile.IsPassable = IsWalkable(x, y) && !besetzt;
                        }
                    }
                }
                _navDirty = false;
            }
            return _navGrid;
        }
    }

    /// <summary>
    /// Meldet, dass sich die Begehbarkeit geändert hat (etwa durch ein
    /// neu gesetztes Gebäude). Der nächste Wegfindungsaufruf baut neu auf.
    /// </summary>
    public void InvalidateNavigation()
    {
        _navDirty = true;
        _regionsDirty = true;   // wer Kacheln umbaut, kann auch Land und Wasser getauscht haben
    }

    /// <summary>
    /// Sucht einen begehbaren Weg von <paramref name="start"/> nach
    /// <paramref name="end"/> und gibt ihn als Weltkoordinaten zurück.
    /// Ist das Ziel nicht erreichbar, kommt eine leere Liste zurück —
    /// die Einheit bleibt dann stehen, statt in ein Hindernis zu laufen.
    /// </summary>
    public List<Vector2> FindPath(Vector2 start, Vector2 end)
    {
        var path = new List<Vector2>();

        var gridStart = WorldToGrid(start);
        var gridEnd = WorldToGrid(end);

        if (!IsWalkable((int)gridEnd.X, (int)gridEnd.Y))
            return path;

        var steps = CorePathfinding.FindPath(
            NavGrid,
            new CorePosition((int)gridStart.X, (int)gridStart.Y),
            new CorePosition((int)gridEnd.X, (int)gridEnd.Y),
            IsWall);

        if (steps == null || steps.Count == 0)
            return path;

        // Die erste Kachel ist die, auf der die Einheit bereits steht.
        AddWaypoints(path, steps);

        // Letzten Wegpunkt auf das genaue Ziel legen, damit die Einheit
        // nicht nur bis zur Kachelmitte läuft.
        if (path.Count > 0)
            path[path.Count - 1] = end;

        return path;
    }
    
    private int RandomInt(int min, int max)
    {
        if (max <= min) return min;
        return _random.Next(min, max);
    }
    
    // --- Sichtbarkeit ----------------------------------------------------
    // Der Nebel des Krieges kommt aus AoE.Core.Map.VisibilitySystem. Das
    // liefert die drei Zustände der Spezifikation: unerforscht, erforscht
    // (letzter bekannter Stand) und aktuell sichtbar.

    private CoreVisibility _visibility;
    private readonly List<UnitEntity> _registeredUnits = new List<UnitEntity>();

    /// <summary>
    /// Rechnet die Sicht eines Spielers neu. Die Einheiten werden dafür an
    /// der Karte angemeldet und ihre Kachelposition nachgezogen — die
    /// Sichtrechnung arbeitet auf Gitter-, nicht auf Weltkoordinaten.
    /// </summary>
    public void UpdateFogOfWarForPlayer(int playerId, List<Unit> units)
    {
        FogVersion++;
        var grid = NavGrid;
        _visibility ??= new CoreVisibility(grid);

        foreach (var stale in _registeredUnits)
            grid.RemoveUnit(stale);
        _registeredUnits.Clear();

        foreach (var unit in units)
        {
            if (unit?.Core == null)
                continue;

            var cell = WorldToGrid(unit.Position);
            unit.Core.Position = new CorePosition((int)cell.X, (int)cell.Y);
            unit.Core.OwnerId = unit.OwnerId;

            grid.AddUnit(unit.Core);
            _registeredUnits.Add(unit.Core);
        }

        // Baustellen sehen noch nichts. AoE.Core kennt die Baustelle selbst nicht,
        // nur ob das Gebäude im Bau ist - das wird vor jeder Sichtrechnung abgeglichen
        foreach (var building in Buildings)
            building.Core.IsUnderConstruction = !building.IsComplete;

        _visibility.UpdateVisibility(playerId, Enumerable.Range(0, Player.MAX_PLAYERS).Where(o => SharesSight(playerId, o)).ToHashSet());
    }

    /// <summary>Ob der erste Spieler auch sieht, was der zweite sieht (Verbündete). Vorgabe: jeder nur das Eigene.</summary>
    public Func<int, int, bool> SharesSight { get; set; } = (a, b) => a == b;

    /// <summary>Zählt jede Neuberechnung der Sicht - die Nebelmaske wird nur bei einem neuen Stand neu gebaut.</summary>
    public int FogVersion { get; private set; }

    /// <summary>
    /// Was der Spieler schon von der Karte kennt, für einen Spielstand.
    /// VERTRAG: eine Zeichenkette der Länge Width · Height; das Zeichen an Index y · Width + x ist
    /// '1', wenn NavGrid.GetTile(x, y).GetVisibility(playerId) nicht TileVisibility.Unexplored
    /// ist (erkundet oder gerade sichtbar), sonst '0'. Unabhängig von <see cref="TestNoFog"/>.
    /// Ändert nichts.
    /// </summary>
    public string ExploredMask(int playerId)
    {
        var mask = new char[Width * Height];
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                // '1' erkundet oder gerade sichtbar, '0' unerforscht.
                mask[y * Width + x] = NavGrid.GetTile(x, y).GetVisibility(playerId) != TileVisibility.Unexplored
                    ? '1'
                    : '0';
            }
        }
        return new string(mask);
    }

    /// <summary>
    /// Übernimmt eine Maske aus <see cref="ExploredMask"/> (Spielstand laden).
    /// VERTRAG: für jede Kachel setzt NavGrid.GetTile(x, y).SetVisibility(playerId, …) den
    /// Zustand TileVisibility.Explored, wenn das Zeichen an Index y · Width + x '1' ist, sonst
    /// TileVisibility.Unexplored. Fehlt das Zeichen (Maske zu kurz oder null), gilt '0'. Was
    /// gerade sichtbar ist, rechnet der nächste <see cref="UpdateFogOfWarForPlayer"/>.
    /// </summary>
    public void RestoreExplored(int playerId, string? mask)
    {
        FogVersion++;
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                // Fehlt das Zeichen (Maske zu kurz oder null), gilt '0'.
                int index = y * Width + x;
                bool explored = mask != null && index < mask.Length && mask[index] == '1';
                NavGrid.GetTile(x, y).SetVisibility(playerId,
                    explored ? TileVisibility.Explored : TileVisibility.Unexplored);
            }
        }
    }

    // Wer ausgeschieden ist, schaut zu und sieht die ganze Karte
    private readonly bool[] _seesAll = new bool[Player.MAX_PLAYERS];

    /// <summary>Ab jetzt liegt für diesen Spieler kein Nebel mehr auf der Karte (er schaut nur noch zu).</summary>
    public void RevealTo(int playerId)
    {
        _seesAll[playerId] = true;
        FogVersion++;
    }

    private bool SeesAll(int playerId) => _testNoFog || _seesAll[playerId];

    /// <summary>Kachel ist gerade einsehbar.</summary>
    public bool IsTileVisible(int x, int y, int playerId = 0)
        => SeesAll(playerId) || NavGrid.GetTile(x, y)?.GetVisibility(playerId) == TileVisibility.Visible;

    /// <summary>
    /// Kachel wurde schon einmal gesehen. Schließt den Zustand
    /// „erforscht, aber veraltet" mit ein — der wird abgedunkelt gezeichnet.
    /// </summary>
    public bool IsTileExplored(int x, int y, int playerId = 0)
        => SeesAll(playerId) || (NavGrid.GetTile(x, y)?.GetVisibility(playerId)
            ?? TileVisibility.Unexplored) != TileVisibility.Unexplored;

    /// <summary>
    /// Die Erkundungs-Front des Spielers <paramref name="playerId"/>:
    /// je Hauptrichtung (nord, nordost, ost, …) eine Kachel direkt am Rand
    /// des bereits Erkundeten, aber noch außerhalb davon. Die KI schickt
    /// Einheiten dorthin — jeder Schritt über eine unerkundete Kachel deckt
    /// mehr auf.
    ///
    /// Rückgabe: bis zu 8 Kacheln (je Richtung). Leere Liste, wenn der
    /// Spieler noch nichts gesehen hat oder jede Richtung schon am
    /// Kartenrand ist.
    /// </summary>
    public IReadOnlyList<(int X, int Y)> FrontierTargets(int playerId, (int X, int Y) home)
    {
        if (_testNoFog) return Array.Empty<(int, int)>();
        var targets = new List<(int X, int Y)>();
        foreach (var (dx, dy) in new[] { (0,-1), (1,-1), (1,0), (1,1),
                                         (0,1), (-1,1), (-1,0), (-1,-1) })
        {
            // Schritt für Schritt weg von home, solange die Kachel noch
            // erkundet ist. Die letzte erkundete Kachel ist der Rand;
            // das Ziel ist die Kachel direkt dahinter.
            int sx = home.X + dx, sy = home.Y + dy;
            (int X, int Y) frontier = (home.X, home.Y);
            while (true)
            {
                if (sx < 0 || sy < 0 || sx >= Width || sy >= Height) break;
                if (!IsTileExplored(sx, sy, playerId)) break;
                frontier = (sx, sy);
                sx += dx; sy += dy;
            }
            int tx = frontier.X + dx, ty = frontier.Y + dy;
            if (tx < 0 || ty < 0 || tx >= Width || ty >= Height) continue;
            if (tx == home.X && ty == home.Y) continue;
            if (!IsTileExplored(tx, ty, playerId)) targets.Add((tx, ty));
        }
        return targets;
    }

    /// <summary>
    /// Test-Modus (CLI --test): der Nebel des Krieges ist vollständig
    /// aufgehoben — alle Kacheln gelten als sichtbar. Dadurch bleiben auch
    /// fremde Einheiten sichtbar, und die Minimap zeigt die ganze Karte mitsamt
    /// den gegnerischen Einheiten und Gebäuden. Standard: aus.
    /// </summary>
    public static bool TestNoFog = false;

    /// <summary>
    /// Testschalter (tools/ai-pruefung, 2026-11-27): fester Startwert für Kartenerzeugung und Wild
    /// (<c>_random</c>, <c>_wildRng</c>). Gilt für jede danach erzeugte Karte; mit fester KI-Saat
    /// (AiContext) wird ein Spiel KI gegen KI damit wiederholbar — Stufen und Varianten lassen sich
    /// auf denselben Karten vergleichen. Standard: null (zufällig, wie im Spiel). Gilt nur im Faden, der ihn setzt:
    /// Sonst bekämen gleichzeitig laufende Tests dieselbe Saat ab.
    /// </summary>
    [ThreadStatic] public static int? TestSeed;
    private static bool _testNoFog => TestNoFog;
}

/// <summary>
/// Represents a building in the game
/// </summary>
public class Building
{
    public int X { get; set; }
    public int Y { get; set; }
    public string Type { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public int OwnerId { get; set; }

    /// <summary>
    /// Das zugehörige Gebäude aus AoE.Core, wie <see cref="Unit.Core"/> bei
    /// Einheiten. Lebenspunkte, Sichtweite und Abgabestelle kommen von dort —
    /// vorher führte das Spiel eigene Werte (pauschal 1000 Lebenspunkte).
    /// </summary>
    public BuildingEntity Core { get; }

    /// <summary>
    /// Stabile Identität der Baustelle. Die KI-Brücke nutzt sie, um eine
    /// Einheiten-ID einer Baustelle-ID zuzuordnen.
    /// </summary>
    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>
    /// Kompakte, für die Lebensdauer feste Nummer des Gebäudes, vergeben von der Welt
    /// (<see cref="TileMap.AddBuilding"/>) - wie <see cref="Unit.NetId"/>.
    /// </summary>
    public int NetId { get; set; }

    public int Health
    {
        get => Core.CurrentHp;
        set => Core.CurrentHp = value;
    }
    public int MaxHealth => Core.Stats.HitPoints;

    /// <summary>
    /// Ausbildungs-Warteschlange aus AoE.Core. Bisher bildet nur das
    /// Stadtzentrum aus, und zwar Dorfbewohner (Taste Q).
    /// </summary>
    public AoE.Core.Economy.TrainingQueue<UnitType> Training { get; } = new();

    /// <summary>
    /// Die Forschung in diesem Gebäude (P2), aus AoE.Core. Ein Gebäude forscht höchstens
    /// eine zur Zeit; solange es forscht, bildet es nicht aus.
    /// </summary>
    public AoE.Core.Economy.ResearchSlot Research { get; } = new();

    /// <summary>
    /// Die Baustelle, solange das Gebäude nicht fertig ist; null bei fertigen
    /// Gebäuden. Eine Baustelle sperrt ihre Kacheln schon, zählt aber weder
    /// als Wohnraum noch als Abgabestelle.
    /// </summary>
    public AoE.Core.Economy.Construction Construction { get; set; }

    /// <summary>
    /// Der Reparatur-Auftrag, solange ein beschädigtes Gebäude wieder
    /// hergestellt wird; null bei unverletzten Gebäuden und während der
    /// Reparatur fertig ist. Kostet und dauert anteilig zum fehlenden
    /// Schadensvolumen (AOE-Kern-Repair).
    /// </summary>
    public AoE.Core.Economy.Repair Repair { get; set; }

    /// <summary>Fertig gebaut: keine Baustelle mehr oder die Baustelle ist abgeschlossen.</summary>
    public bool IsComplete => Construction == null || Construction.IsComplete;

    /// <summary>
    /// Sekunden seit dem letzten Pfeil dieses Gebäudes (F1); ein Schuss alle
    /// <see cref="AoE.Core.Combat.BuildingCombat.BOMBARD_SECONDS"/>. Nur für
    /// schießende Gebäude gepflegt und nicht im Spielstand — nach dem Laden
    /// beginnt der Takt von vorn, was höchstens einen halben Sekundenbruchteil
    /// Versatz kostet.
    /// </summary>
    public float BombardTimer { get; set; }

    public Building(BuildingEntity core)
    {
        Core = core;
    }
}
