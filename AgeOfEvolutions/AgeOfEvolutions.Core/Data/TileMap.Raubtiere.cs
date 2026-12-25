using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Ein Schlag eines Raubtiers gegen eine Einheit (RT) - der Spielbildschirm spielt dazu den Ton,
/// warnt den Spieler und lässt Soldaten sich wehren. X, Y: Kachel des Raubtiers; Damage: die
/// abgezogenen Lebenspunkte; Killed: die Einheit hat danach 0 Lebenspunkte (State Dead).
/// </summary>
public readonly record struct PredatorStrike(FoodSource Kind, int X, int Y, Unit Victim, int Damage, bool Killed);

// -----------------------------------------------------------------
// Raubtiere: Bären und Wölfe (RT)
// -----------------------------------------------------------------
// Wunsch des Nutzers (2026-10-23): „Bären und Wölfe in hoher qualität. Kommen Dorfbewohner oder
// Soldaten den Tieren zu nahe werden sie von ihnen angegriffen. Wie Wildschweine (nur seltener)
// laufen sie herum aber von Gebäuden halten sie Abstand (mindestens 4-5 Kacheln)" und „Sie
// verfolgen aber dann keine Menschen wenn man davon läuft nur wenn man zu nahe zu Ihnen hinläuft".
// Raubtiere stehen wie das übrige Wild auf einer Kachel (Food Bear/Wolf, WildAnimal mit
// Lebenspunkten). Lebend trägt die Kachel keine Nahrung; ein erlegter Bär liegt als Fleisch da
// (Slaughtered, BearFood Nahrung), ein erlegter Wolf verschwindet.
public partial class TileMap
{
    /// <summary>Sekunden, die ein Raubtier nach jedem Schlag zuschlägt und zurücknimmt (WildAnimal.Strike).</summary>
    public const float PREDATOR_STRIKE_SECONDS = 0.45f;

    /// <summary>
    /// Wie weit (Kacheln, Chebyshev) ein Raubtier, das zu nah an einem Gebäude steht, nach einem
    /// Ausweg mit genug Abstand sucht - um Wald und Felsen herum (PredatorStep).
    /// </summary>
    public const int PREDATOR_ESCAPE_TILES = 12;

    private readonly List<(int x, int y)> _bearCoords = new List<(int, int)>();
    private readonly List<(int x, int y)> _wolfCoords = new List<(int, int)>();
    private readonly List<(int x, int y)> _crocodileCoords = new List<(int, int)>();
    private readonly List<(int x, int y)> _snakeCoords = new List<(int, int)>();

    /// <summary>Anzahl der Bären und der Wölfe auf dieser Karte (auch erlegte Bären, solange ihr Fleisch liegt).</summary>
    public int BearCount => _bearCoords.Count;
    public int WolfCount => _wolfCoords.Count;

    /// <summary>Anzahl der Krokodile (auch erlegte, solange ihr Fleisch liegt) und der Schlangen (WT, Ägypten).</summary>
    public int CrocodileCount => _crocodileCoords.Count;
    public int SnakeCount => _snakeCoords.Count;

    /// <summary>Kacheln und Anzahl der Leoparden (LE, Ägypten).</summary>
    private readonly List<(int x, int y)> _leopardCoords = new List<(int, int)>();
    public int LeopardCount => _leopardCoords.Count;

    /// <summary>
    /// Die Raubtierarten in der Reihenfolge, in der UpdatePredators sie taktet: Bär, Wolf und seit WT
    /// die Wüstentiere Krokodil und Schlange (Nutzer 2026-12-21).
    /// </summary>
    private static readonly FoodSource[] PredatorKinds =
        { FoodSource.Bear, FoodSource.Wolf, FoodSource.Crocodile, FoodSource.Snake, FoodSource.Leopard };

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
            FoodSource.Leopard => n.Type == TileType.Grassland || n.Type == TileType.Sand,
            _ => n.Type == TileType.Grassland,
        };
    }

    /// <summary>
    /// Die Kachelliste einer Tierart, die erlegt werden muss: Bear, Wolf, und seit F11 auch
    /// das Wildschwein (es wehrt sich nach derselben Logik). Andere Arten liefern null.
    /// </summary>
    private List<(int x, int y)> PredatorCoords(FoodSource kind) => kind switch
    {
        FoodSource.Bear => _bearCoords,
        FoodSource.Wolf => _wolfCoords,
        FoodSource.Crocodile => _crocodileCoords,
        FoodSource.Snake => _snakeCoords,
        FoodSource.Leopard => _leopardCoords,
        FoodSource.Boar => _boarCoords,
        _ => null,
    };

    /// <summary>
    /// Volle Lebenspunkte einer Raubtier- oder Jagdwildart (F11: auch Reh und Wildschwein).
    /// VERTRAG: Bear → Settings.BearHealth, Wolf → Settings.WolfHealth, Boar →
    /// Settings.BoarHealth, Deer → Settings.DeerHealth, jede andere Art → 0.
    /// </summary>
    public int PredatorMaxHealth(FoodSource kind)
    {
        // Jede kampfbereite Art hat je eigene volle Lebenspunkte, jede andere zählt nicht.
        return kind switch
        {
            FoodSource.Bear => Settings.BearHealth,
            FoodSource.Wolf or FoodSource.Leopard => Settings.WolfHealth,
            FoodSource.Crocodile => Settings.CrocodileHealth,
            FoodSource.Snake => Settings.SnakeHealth,
            FoodSource.Boar => Settings.BoarHealth,
            FoodSource.Deer => Settings.DeerHealth,
            FoodSource.Cattle => Settings.CattleHealth,
            _ => 0,
        };
    }

    /// <summary>
    /// Steht auf (x, y) ein lebendes Raubtier?
    /// VERTRAG: true genau dann, wenn GetTile(x, y) nicht null ist, ihr Food.IsPredator() gilt,
    /// ihr Animal nicht null ist, Animal.Slaughtered false ist und Animal.Health größer 0.
    /// </summary>
    public bool IsLivePredator(int x, int y)
    {
        // Lebend heißt: Kachel vorhanden, Raubtier, Tier nicht null, nicht erlegt und Lebenspunkte da.
        Tile t = GetTile(x, y);
        return t is not null
            && t.Food.IsPredator()
            && t.Animal is { Slaughtered: false } tier
            && tier.Health > 0;
    }

    /// <summary>
    /// Um so viele Kacheln reicht die Gefahrenzone eines Raubtiers über seine Bissweite
    /// (Settings.PredatorReachTiles) hinaus: ein Dorfbewohner steht bis zu 0,71 Kacheln neben
    /// der Mitte seiner Quelle - beißt ihn das Tier dort, liegt die Quelle höchstens
    /// 1,25 + 0,71 Kacheln vom Tier entfernt.
    /// </summary>
    public const float PREDATOR_DANGER_EXTRA_TILES = 1f;

    /// <summary>
    /// Ob auf der Kachel (x, y) zu arbeiten heißt, von einem Raubtier gebissen zu werden
    /// (Nutzer 2026-11-13: „Raubtiere können übrigens auch Flucht auslösen“ - ein geflohener
    /// Dorfbewohner sucht sich danach eine Quelle außerhalb dieser Zone, statt immer wieder
    /// in den Biss zurückzulaufen).
    /// VERTRAG: true genau dann, wenn ein lebendes Raubtier (Bär oder Wolf, IsLivePredator) auf
    /// einer Kachel (px, py) aus _bearCoords oder _wolfCoords steht, deren Abstand
    /// MathF.Sqrt((px - x)² + (py - y)²) kleiner oder gleich Settings.PredatorReachTiles +
    /// PREDATOR_DANGER_EXTRA_TILES ist. Wildschweine zählen nicht (sie sind selbst Jagdbeute).
    /// Erlegte Bären (Slaughtered) und Kacheln, auf denen das Tier nicht mehr steht, zählen nicht.
    /// Ändert nichts.
    /// </summary>
    public bool InPredatorDanger(int x, int y)
    {
        float radius = Settings.PredatorReachTiles + PREDATOR_DANGER_EXTRA_TILES;
        foreach (FoodSource kind in PredatorKinds)
        {
            foreach ((int px, int py) in PredatorCoords(kind))
            {
                if (!IsLivePredator(px, py))
                    continue;
                float dx = px - x;
                float dy = py - y;
                if (MathF.Sqrt(dx * dx + dy * dy) <= radius)
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Schaden, den ein Wolf oder Wildschwein auf <paramref name="victim"/> trägt
    /// (Nutzer 2026-11-07): für Dorfbewohner (Arbeiter, Zivilist) höchstens die Hälfte
    /// ihres eigenen Schlages - der Dorfbewohner wehrt sich also mindestens doppelt so
    /// stark, wie das Tier sich ihm gegenüber. Mindestens 1, damit der Biss auch was tut.
    /// Soldaten und Bären gehen durch diese Funktion nicht (volle Artenschläge).
    /// </summary>
    private static int Zivilistenschaden(Unit victim, int damage)
    {
        if (victim.Category is not (UnitCategory.Worker or UnitCategory.Civilian))
            return damage;
        return Math.Max(1, Math.Min(damage, victim.AttackPower / 2));
    }

    /// <summary>
    /// Steht auf (x, y) ein Tier, das erst erlegt werden muss - Raubtier (Bär, Wolf) oder
    /// Jagdwild (Reh, Wildschwein, F11) - und lebt es? Das ist die Frage aller Jagd- und
    /// Gegenwehrpfade (AttackAnimal, LivePrey, Gesundheitsbalken).
    /// </summary>
    public bool IsLiveHuntable(int x, int y)
    {
        Tile t = GetTile(x, y);
        return t is not null
            && t.Food.MustBeKilled()
            && t.Animal is { Slaughtered: false } tier
            && tier.Health > 0;
    }

    /// <summary>
    /// Abstand der Kachel (x, y) zum nächsten Gebäude in Kacheln - Chebyshev bis zur nächsten
    /// Gebäudekachel, 0 auf einem Gebäude. Zählt jedes Gebäude in Buildings, beider Spieler, auch
    /// Baustellen.
    /// VERTRAG: für jedes b in Buildings: dx = Math.Max(0, Math.Max(b.X - x, x - (b.X + b.Width - 1))),
    /// dy = Math.Max(0, Math.Max(b.Y - y, y - (b.Y + b.Height - 1))), d = Math.Max(dx, dy);
    /// Rückgabe das kleinste d, ohne Gebäude int.MaxValue.
    /// </summary>
    public int BuildingDistance(int x, int y)
    {
        // Chebyshev-Abstand zur nächsten Gebäudekachel; auf einem Gebäude selbst 0.
        int best = int.MaxValue;
        foreach (Building b in Buildings)
        {
            int dx = Math.Max(0, Math.Max(b.X - x, x - (b.X + b.Width - 1)));
            int dy = Math.Max(0, Math.Max(b.Y - y, y - (b.Y + b.Height - 1)));
            best = Math.Min(best, Math.Max(dx, dy));
        }
        return best;
    }

    /// <summary>
    /// Stellt ein lebendes Raubtier der Art kind auf die Kachel (x, y) - beim Erzeugen der Karte
    /// (PlacePredators) und für Tests.
    /// VERTRAG: false und nichts ändern, wenn kind.IsPredator() nicht gilt, GetTile(x, y) null ist,
    /// ihr Type nicht TileType.Grassland ist, sie ein Gebäude trägt (!string.IsNullOrEmpty(Building)),
    /// Farm true ist, Food nicht FoodSource.None ist oder ResourceType nicht null ist. Sonst:
    /// Food = kind, ResourceType = null, ResourceAmount = 0, Animal = NewAnimal(max) mit
    /// max = Settings.BearWanderSecondsMax (Bär) bzw. Settings.WolfWanderSecondsMax (Wolf), danach
    /// Animal.Health = PredatorMaxHealth(kind); (x, y) an PredatorCoords(kind) anhängen; true.
    /// </summary>
    public bool PlacePredator(FoodSource kind, int x, int y)
    {
        // Nur auf freier Graslandkachel ohne Gebäude, Farm, Rohstoff und anderem Wild.
        if (!kind.IsPredator())
            return false;
        Tile t = GetTile(x, y);
        if (t is null
            || !PredatorGround(kind, t)
            || !string.IsNullOrEmpty(t.Building)
            || t.Farm
            || t.Food != FoodSource.None
            || t.ResourceType is not null)
            return false;

        // Wanderzeit je nach Art, danach volle Lebenspunkte.
        float max = PredatorWander(kind).Max;
        t.Food = kind;
        t.ResourceType = null;
        t.ResourceAmount = 0;
        t.Animal = NewAnimal(max);
        t.Animal.Health = PredatorMaxHealth(kind);
        PredatorCoords(kind).Add((x, y));
        return true;
    }

    /// <summary>
    /// Bären und Wolfsrudel beim Erzeugen der Karte; InitializeRandomMap ruft es zuletzt auf, nach
    /// PlaceStartingPositions - dann stehen die Stadtzentren schon, und BuildingDistance hält die
    /// Raubtiere auch von ihnen fern. Sie stehen weit weg von beiden Startplätzen und jedem Gebäude.
    /// VERTRAG: erst die Bären, dann die Wölfe. Bären: groups = LandScaled(_random.Next(Settings.BearGroupsMin,
    /// Settings.BearGroupsMax + 1)) (auf der Wiking-Karte nur der Landanteil), je Gruppe count = _random.Next(Settings.BearsPerGroupMin,
    /// Settings.BearsPerGroupMax + 1). Wölfe ebenso mit WolfPacksMin/Max und WolvesPerPackMin/Max.
    /// Je Gruppe bis zu 40 Versuche: cx = _random.Next(2, Width - 2), cy = _random.Next(2, Height - 2);
    /// verwerfen (nächster Versuch), wenn TooCloseToStart(cx, cy, Settings.PredatorStartDistance),
    /// wenn GetTile(cx, cy)?.Type nicht TileType.Grassland ist oder wenn BuildingDistance(cx, cy)
    /// kleiner als Settings.PredatorBuildingDistance ist. Sonst count-mal: sx = cx + _random.Next(-2, 3),
    /// sy = cy + _random.Next(-2, 3); nur wenn BuildingDistance(sx, sy) mindestens
    /// Settings.PredatorBuildingDistance ist, PlacePredator(art, sx, sy). Hat mindestens ein
    /// PlacePredator der Gruppe true geliefert, ist die Gruppe fertig (keine weiteren Versuche).
    /// </summary>
    private void PlacePredators()
    {
        // Erst die Bären, dann die Wölfe; je Gruppe ein Zentrum und ein Rudel drumherum.
        PlacePredatorGroup(FoodSource.Bear,
            LandScaled(_random.Next(Settings.BearGroupsMin, Settings.BearGroupsMax + 1)),
            () => _random.Next(Settings.BearsPerGroupMin, Settings.BearsPerGroupMax + 1));
        PlacePredatorGroup(FoodSource.Wolf,
            LandScaled(_random.Next(Settings.WolfPacksMin, Settings.WolfPacksMax + 1)),
            () => _random.Next(Settings.WolvesPerPackMin, Settings.WolvesPerPackMax + 1));

        // Wüstentiere (WT, Ägypten): Krokodile am Oasenufer, Schlangen im Sand. Ohne Gruppen
        // (Europa, Wiking) zieht das keine Zufallszahl - deren Karten bleiben, wie sie waren.
        if (Settings.CrocodileGroupsMax > 0)
            PlaceGroundGroups(FoodSource.Crocodile,
                _random.Next(Settings.CrocodileGroupsMin, Settings.CrocodileGroupsMax + 1),
                () => _random.Next(Settings.CrocodilesPerGroupMin, Settings.CrocodilesPerGroupMax + 1));
        if (Settings.SnakeGroupsMax > 0)
            PlaceGroundGroups(FoodSource.Snake,
                _random.Next(Settings.SnakeGroupsMin, Settings.SnakeGroupsMax + 1),
                () => _random.Next(Settings.SnakesPerGroupMin, Settings.SnakesPerGroupMax + 1));
        // LE: Leoparden streifen allein umher
        if (Settings.LeopardsMax > 0)
            PlaceGroundGroups(FoodSource.Leopard, _random.Next(Settings.LeopardsMin, Settings.LeopardsMax + 1), () => 1);

        // Eine Gruppe: bis zu 40 Zentren suchen, dann das Rudel drumherum aufstellen.
        void PlacePredatorGroup(FoodSource kind, int groups, Func<int> count)
        {
            for (int g = 0; g < groups; g++)
            {
                bool placed = false;
                for (int attempt = 0; attempt < 40 && !placed; attempt++)
                {
                    int cx = _random.Next(2, Width - 2);
                    int cy = _random.Next(2, Height - 2);
                    if (TooCloseToStart(cx, cy, Settings.PredatorStartDistance))
                        continue;
                    if (GetTile(cx, cy)?.Type != TileType.Grassland)
                        continue;
                    if (BuildingDistance(cx, cy) < Settings.PredatorBuildingDistance)
                        continue;

                    // Das Rudel: um das Zentrum herum, aber immer mit genug Abstand zu Gebäuden.
                    int n = count();
                    for (int i = 0; i < n; i++)
                    {
                        int sx = cx + _random.Next(-2, 3);
                        int sy = cy + _random.Next(-2, 3);
                        if (BuildingDistance(sx, sy) < Settings.PredatorBuildingDistance)
                            continue;
                        if (PlacePredator(kind, sx, sy))
                            placed = true;
                    }
                }
            }
        }
    }

    /// <summary>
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
    /// Taktet alle Raubtiere: sie schlagen zu, wenn ihnen eine Einheit zu nahe ist, und wandern
    /// sonst - seltener als die Wildschweine und nie näher als Settings.PredatorBuildingDistance
    /// an ein Gebäude heran; wer zu nah steht, zieht sich zurück. Sie verfolgen niemanden.
    /// Aufruf: jedes Bild aus dem Spielbildschirm (UpdateUnits) mit allen Einheiten.
    /// VERTRAG: strikes = neue Liste. Für kind in der Reihenfolge Bear, Wolf: coords =
    /// PredatorCoords(kind); coords.RemoveAll(c => GetTile(c.x, c.y)?.Food != kind). Dann für
    /// i = 0 bis coords.Count - 1: (sx, sy) = coords[i], t = GetTile(sx, sy), tier = t.Animal;
    /// überspringen, wenn tier null ist, Slaughtered gilt oder Health kleiner oder gleich 0 ist.
    /// 1. tier.Glide, tier.Strike und tier.AttackCooldown je um dt senken, nicht unter 0.
    /// 2. Opfer suchen, nur wenn tier.Glide gleich 0 ist (mitten im Schritt schlägt es nicht):
    ///    center = GridToWorld(new Vector2(sx, sy)), reach = Settings.PredatorReachTiles * TileSize;
    ///    das Opfer ist unter allen u aus units mit u.State != UnitState.Dead und u.Health größer 0
    ///    das mit dem kleinsten Vector2.Distance(u.Position, center), sofern dieser Abstand kleiner
    ///    oder gleich reach ist (bei Gleichstand das erste in units).
    ///    tier.Engaged = (es gibt ein Opfer).
    /// 3. Mit Opfer: ist victim.Position.X != center.X, dann tier.FacingLeft = victim.Position.X
    ///    kleiner center.X. Ist tier.AttackCooldown kleiner oder gleich 0: damage = Math.Max(1,
    ///    (Bear: Settings.BearDamage, Wolf: Settings.WolfDamage) - victim.Armor), und bei Wolf
    ///    danach Zivilistenschaden(victim, damage): für Arbeiter und Zivilisten höchstens
    ///    victim.AttackPower / 2 (mindestens 1) - der Dorfbewohner wehrt sich mindestens
    ///    doppelt so stark wie das Tier sich ihm gegenüber. Bären und Soldaten unbeeinflusst.
    ///    victim.Health =
    ///    Math.Max(0, victim.Health - damage); ist sie 0, victim.State = UnitState.Dead;
    ///    tier.AttackCooldown = Settings.BearReloadSeconds bzw. Settings.WolfReloadSeconds;
    ///    tier.Strike = PREDATOR_STRIKE_SECONDS; strikes.Add(new PredatorStrike(kind, sx, sy, victim,
    ///    damage, victim.Health == 0)). Mit Opfer wandert das Tier nicht (WanderTimer bleibt) -
    ///    weiter mit dem nächsten Tier.
    /// 4. Ohne Opfer: tier.WanderTimer -= dt; near = BuildingDistance(sx, sy) kleiner
    ///    Settings.PredatorBuildingDistance. Ist (tier.WanderTimer kleiner oder gleich 0 oder near)
    ///    und tier.Glide kleiner oder gleich 0: tier.WanderTimer = _RandomRange(_wildRng, min, max)
    ///    mit Settings.BearWanderSecondsMin/Max bzw. WolfWanderSecondsMin/Max; liefert
    ///    PredatorStep(t, kind) eine Kachel, wird sie coords[i].
    /// 5. Zuletzt takten die Wildschweine (UpdateBoars, F11) - ihre Schläge kommen in
    ///    dieselbe strikes-Liste.
    /// Rückgabe strikes.
    /// </summary>
    public List<PredatorStrike> UpdatePredators(float dt, IReadOnlyList<Unit> units)
    {
        List<PredatorStrike> strikes = new List<PredatorStrike>();
        foreach (FoodSource kind in PredatorKinds)
        {
            List<(int x, int y)> coords = PredatorCoords(kind);
            // Kacheln, auf denen das Tier nicht mehr steht (erlegt, umgezogen), fallen raus.
            coords.RemoveAll(c => GetTile(c.x, c.y)?.Food != kind);

            for (int i = 0; i < coords.Count; i++)
            {
                (int sx, int sy) = coords[i];
                Tile t = GetTile(sx, sy);
                WildAnimal tier = t.Animal;
                if (tier is null || tier.Slaughtered || tier.Health <= 0)
                    continue;

                // 1. Animationen und Abkühlungen ablaufen lassen.
                tier.Glide = Math.Max(0, tier.Glide - dt);
                tier.Strike = Math.Max(0, tier.Strike - dt);
                tier.AttackCooldown = Math.Max(0, tier.AttackCooldown - dt);

                // 2. Opfer suchen - nur mitten im Schritt (Glide 0) schlägt es zu.
                Unit victim = null;
                Vector2 center = GridToWorld(new Vector2(sx, sy));
                if (tier.Glide == 0)
                {
                    float reach = Settings.PredatorReachTiles * TileSize;
                    float best = float.MaxValue;
                    foreach (Unit u in units)
                    {
                        if (u.State == UnitState.Dead || u.Health <= 0)
                            continue;
                        float d = Vector2.Distance(u.Position, center);
                        if (d <= reach && d < best)
                        {
                            best = d;
                            victim = u;
                        }
                    }
                }

                // Ausholen zeigt das Bild nur, solange jemand in Reichweite steht.
                tier.Engaged = victim is not null;

                // 3. Mit Opfer: zuschlagen, aber niemandem folgen.
                if (victim is not null)
                {
                    if (victim.Position.X != center.X)
                        tier.FacingLeft = victim.Position.X < center.X;
                    if (tier.AttackCooldown <= 0)
                    {
                        int raw = PredatorDamage(kind);
                        int damage = Math.Max(1, raw - victim.Armor);
                        // Zivilisten-Regel (Nutzer 2026-11-07): Wolf und Wildschwein dürfen
                        // einem Dorfbewohner (Arbeiter, Zivilist) höchstens die Hälfte dessen
                        // abtragen, was der Dorfbewohner dem Tier je Schlag zufügt - er wehrt
                        // sich also mindestens doppelt so stark wie umgekehrt. Der Biss trägt
                        // weiterhin Schaden ab (mindestens 1); Bär und Soldaten sind ausgenommen.
                        if (!kind.IsBigPredator())   // Wolf und Schlange (WT)
                            damage = Zivilistenschaden(victim, damage);
                        victim.Health = Math.Max(0, victim.Health - damage);
                        if (victim.Health == 0)
                            victim.State = UnitState.Dead;
                        tier.AttackCooldown = PredatorReload(kind);
                        tier.Strike = PREDATOR_STRIKE_SECONDS;
                        strikes.Add(new PredatorStrike(kind, sx, sy, victim, damage, victim.Health == 0));
                    }
                    // Mit Opfer wandert es nicht - WanderTimer bleibt stehen.
                    continue;
                }

                // 4. Ohne Opfer: im eigenen Takt wandern; zu nah an einem Gebäude zieht es sich zurück.
                tier.WanderTimer -= dt;
                bool near = BuildingDistance(sx, sy) < Settings.PredatorBuildingDistance;
                if ((tier.WanderTimer <= 0 || near) && tier.Glide <= 0)
                {
                    (float min, float max) = PredatorWander(kind);
                    tier.WanderTimer = _RandomRange(_wildRng, min, max);
                    if (PredatorStep(t, kind) is { } next)
                        coords[i] = next;
                }
            }
        }
        // F11: die Wildschweine schlagen ebenfalls zu - und folgen ihren Angreifern.
        UpdateBoars(dt, units, strikes);
        return strikes;
    }

    /// <summary>
    /// Die Wildschweine (F11): sie wandern wie zuvor gemächlich, schlagen aber jedem
    /// Opfer in Reichweite in den Rücken wie die Raubtiere - und wer sie verletzt, wird
    /// eine Weile verfolgt (Settings.BoarProvokedSeconds, höchstens
    /// Settings.BoarChaseRadiusTiles weit). Anders als Bär und Wolf halten sie dabei
    /// keinen Abstand zu Gebäuden: ein Dorfbewohner, der eine unverhoffte Sau ärgert,
    /// zieht sie vors eigene Stadtzentrum.
    /// VERTRAG: coords = _boarCoords; coords.RemoveAll(c => GetTile(c.x, c.y)?.Food != Boar).
    /// Pro Tier (überspringen wenn tier null, Slaughtered oder Health <= 0): Glide, Strike,
    /// AttackCooldown und ProvokedSeconds um dt senken (nicht unter 0); ProvokedSeconds 0
    /// ⇒ ProvokedBy null. Ist die verfolgte Einheit tot oder weiter als BoarChaseRadiusTiles
    /// (Chebyshev-Kachelabstand) entfernt, ist sie vergessen. Opfer = verfolgte Einheit,
    /// sonst die nächste lebende Einheit in Settings.PredatorReachTiles (wie die Raubtiere).
    /// Mit Opfer: zugewandt; in Reichweite und AttackCooldown <= 0 ⇒ Schlag
    /// (Settings.BoarDamage - Rüstung, mindestens 1, für Arbeiter/Zivilisten danach
    /// Zivilistenschaden: höchstens victim.AttackPower / 2), AttackCooldown = BoarReloadSeconds,
    /// Strike = PREDATOR_STRIKE_SECONDS, Eintrag in strikes. Außerhalb der Reichweite und
    /// nur während der Verfolgung: alle 0,6 s ein Schritt auf die freie Nachbarkachel mit
    /// dem kleinsten Abstand zum Opfer (BoarStep). Ohne Opfer: Wandertakt wie zuvor
    /// (BoarWanderSecondsMin/Max), Schritt auf eine freie Nachbarkachel ohne
    /// Gebäudeabstand (BoarStep(null)). tier.Engaged = Opfer in Reichweite.
    /// </summary>
    private void UpdateBoars(float dt, IReadOnlyList<Unit> units, List<PredatorStrike> strikes)
    {
        _boarCoords.RemoveAll(c => GetTile(c.x, c.y)?.Food != FoodSource.Boar);
        for (int i = 0; i < _boarCoords.Count; i++)
        {
            (int sx, int sy) = _boarCoords[i];
            Tile t = GetTile(sx, sy);
            WildAnimal tier = t.Animal;
            if (tier is null || tier.Slaughtered || tier.Health <= 0)
                continue;

            tier.Glide = Math.Max(0, tier.Glide - dt);
            tier.Strike = Math.Max(0, tier.Strike - dt);
            tier.AttackCooldown = Math.Max(0, tier.AttackCooldown - dt);
            tier.ProvokedSeconds = Math.Max(0, tier.ProvokedSeconds - dt);
            if (tier.ProvokedSeconds == 0)
                tier.ProvokedBy = null;

            // Die verfolgte Einheit: lebt sie noch und bleibt sie in Rufweite der Sau?
            Unit chased = tier.ProvokedBy;
            if (chased is not null)
            {
                var cg = WorldToGrid(chased.Position);
                if (chased.State == AoE.Core.Entities.UnitState.Dead || chased.Health <= 0
                    || Math.Max(Math.Abs(cg.X - sx), Math.Abs(cg.Y - sy)) > Settings.BoarChaseRadiusTiles)
                {
                    chased = null;
                    tier.ProvokedBy = null;
                }
            }

            // Ohne Verfolgung: schlägt das nächste Opfer in Reichweite zu (wie Bär und Wolf).
            Unit victim = chased;
            Vector2 center = GridToWorld(new Vector2(sx, sy));
            Unit inReach = null;
            float best = float.MaxValue;
            if (tier.Glide == 0)
            {
                float reach = Settings.PredatorReachTiles * TileSize;
                foreach (Unit u in units)
                {
                    if (u.State == AoE.Core.Entities.UnitState.Dead || u.Health <= 0)
                        continue;
                    float d = Vector2.Distance(u.Position, center);
                    if (d <= reach && d < best)
                    {
                        best = d;
                        inReach = u;
                    }
                }
            }
            tier.Engaged = chased is not null && Vector2.Distance(chased.Position, center)
                           <= Settings.PredatorReachTiles * TileSize || inReach is not null;

            if (victim is null)
                victim = inReach;

            if (victim is not null)
            {
                if (victim.Position.X != center.X)
                    tier.FacingLeft = victim.Position.X < center.X;
                bool reachable = victim == inReach
                    || (chased is not null && Vector2.Distance(chased.Position, center)
                        <= Settings.PredatorReachTiles * TileSize && tier.Glide == 0);
                if (reachable && tier.AttackCooldown <= 0)
                {
                    // Zivilisten-Regel wie beim Wolf: höchstens die Hälfte des Dorfbewohners
                    // eigenen Schlages (siehe Zivilistenschaden)
                    int damage = Zivilistenschaden(victim, Math.Max(1, Settings.BoarDamage - victim.Armor));
                    victim.Health = Math.Max(0, victim.Health - damage);
                    if (victim.Health == 0)
                        victim.State = AoE.Core.Entities.UnitState.Dead;
                    tier.AttackCooldown = Settings.BoarReloadSeconds;
                    tier.Strike = PREDATOR_STRIKE_SECONDS;
                    strikes.Add(new PredatorStrike(FoodSource.Boar, sx, sy, victim, damage, victim.Health == 0));
                }
                else if (chased is not null && !reachable)
                {
                    // Verfolgung: ein Schritt Richtung Angreifer, Gebäude sind ihr egal.
                    tier.WanderTimer -= dt;
                    if (tier.WanderTimer <= 0 && tier.Glide <= 0)
                    {
                        tier.WanderTimer = 0.6f;
                        if (BoarStep(t, victim.Position) is { } next)
                            _boarCoords[i] = next;
                    }
                }
                continue;
            }

            // Kein Opfer: gemächliche Wanderung ohne Gebäudeabstand.
            tier.WanderTimer -= dt;
            if (tier.WanderTimer <= 0 && tier.Glide <= 0)
            {
                tier.WanderTimer = _RandomRange(_wildRng, Settings.BoarWanderSecondsMin, Settings.BoarWanderSecondsMax);
                if (BoarStep(t, null) is { } next)
                    _boarCoords[i] = next;
            }
        }
    }

    /// <summary>
    /// Ein Schritt eines Wildschweins auf eine freie Nachbarkachel (zulässig wie bei
    /// WanderStep, Gebäudeabstand wie immer egal): mit Ziel (Weltkoordinaten) die Kachel
    /// mit dem kleinsten Abstand dorthin, ohne Ziel eine zufällige (Seitenanteil zuerst,
    /// wie WanderStep). Gibt die neue Kachel zurück oder null.
    /// </summary>
    private (int x, int y)? BoarStep(Tile t, Vector2? toward)
    {
        if (toward is { } goal)
        {
            Tile best = null;
            float bestD = float.MaxValue;
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0)
                        continue;
                    Tile n = GetTile(t.X + dx, t.Y + dy);
                    if (!FreeWildTile(n))
                        continue;
                    float d = Vector2.DistanceSquared(GridToWorld(new Vector2(n.X, n.Y)), goal);
                    if (d < bestD)
                    {
                        bestD = d;
                        best = n;
                    }
                }
            }
            return best is null ? null : MoveAnimal(t, best.X - t.X, best.Y - t.Y, FoodSource.Boar);
        }

        for (int attempt = 0; attempt < 12; attempt++)
        {
            int dx = _wildRng.Next(-1, 2);
            int dy = _wildRng.Next(-1, 2);
            if (dx == 0 && dy == 0)
                continue;
            if (dx == 0 && attempt < 8)
                continue;
            if (!FreeWildTile(GetTile(t.X + dx, t.Y + dy)))
                continue;
            return MoveAnimal(t, dx, dy, FoodSource.Boar);
        }
        return null;
    }

    /// <summary>
    /// Ein Schritt eines Raubtiers auf eine Nachbarkachel. Gibt die neue Kachel zurück, oder null.
    /// Zulässig ist eine Nachbarkachel (dx, dy je -1 bis 1, nicht beide 0), wenn GetTile sie
    /// liefert, ihr Type TileType.Grassland ist, kein Gebäude (string.IsNullOrEmpty(Building)),
    /// Farm false, kein Rohstoff (nicht: ResourceType nicht null und ResourceAmount größer 0) und
    /// Food gleich FoodSource.None.
    /// VERTRAG: own = BuildingDistance(t.X, t.Y), limit = Settings.PredatorBuildingDistance.
    /// a) own kleiner limit (zu nah an einem Gebäude): der erste Schritt auf dem kürzesten Weg
    ///    hinaus - Breitensuche ab (t.X, t.Y) über zulässige Kacheln (Nachbarn in der Reihenfolge
    ///    dx außen, dy innen, je von -1 bis 1), nur Kacheln mit Chebyshev-Abstand höchstens
    ///    PREDATOR_ESCAPE_TILES zu (t.X, t.Y); den Vorgänger jeder erreichten Kachel in einem
    ///    Dictionary&lt;(int, int), (int, int)&gt; merken (kein Sentinel-Wert). Die zuerst erreichte
    ///    Kachel mit BuildingDistance mindestens limit ist das Ziel; von dort über die Vorgänger
    ///    zurück bis zur Kachel, deren Vorgänger (t.X, t.Y) ist - dorthin geht der Schritt (dx, dy).
    ///    Kein Ziel erreichbar: null.
    /// b) sonst wie WanderStep mit radius 1: bis zu 12 Versuche dx = _wildRng.Next(-1, 2),
    ///    dy = _wildRng.Next(-1, 2); dx und dy beide 0 → nächster Versuch; dx == 0 und Versuch
    ///    kleiner 8 → nächster Versuch; unzulässige Kachel oder BuildingDistance(nx, ny) kleiner
    ///    limit → nächster Versuch; sonst dorthin. Nach 12 Versuchen null.
    /// Dorthin ziehen: tier = t.Animal; tier.FromX = -dx, tier.FromY = -dy, tier.Glide =
    /// WILD_STEP_SECONDS, bei dx != 0 tier.FacingLeft = dx kleiner 0; neue Kachel: Food = kind,
    /// ResourceType = null, ResourceAmount = 0, Animal = tier; alte Kachel t: Food = FoodSource.None,
    /// ResourceType = null, ResourceAmount = 0, Animal = null; Rückgabe (nx, ny).
    /// </summary>
    private (int x, int y)? PredatorStep(Tile t, FoodSource kind)
    {
        // Zulässige Kachel: Grasland, frei von Gebäude, Farm, Rohstoff und anderem Wild.
        // WT: der Boden je Art - das Krokodil bleibt am Wasser, die Schlange im Sand (PredatorGround).
        bool Free(Tile n) => PredatorGround(kind, n)
            && string.IsNullOrEmpty(n.Building)
            && !n.Farm
            && !(n.ResourceType is not null && n.ResourceAmount > 0)
            && n.Food == FoodSource.None;

        int own = BuildingDistance(t.X, t.Y);
        int limit = Settings.PredatorBuildingDistance;
        int dx, dy;

        if (own < limit)
        {
            // a) Zu nah an einem Gebäude: über die Breitensuche den ersten Schritt hinaus finden.
            Queue<(int x, int y)> queue = new Queue<(int, int)>();
            Dictionary<(int, int), (int, int)> cameFrom = new Dictionary<(int, int), (int, int)>();
            queue.Enqueue((t.X, t.Y));
            (int, int)? target = null;
            while (queue.Count > 0 && target is null)
            {
                (int qx, int qy) = queue.Dequeue();
                for (int ddx = -1; ddx <= 1; ddx++)
                {
                    for (int ddy = -1; ddy <= 1; ddy++)
                    {
                        if (ddx == 0 && ddy == 0)
                            continue;
                        int px = qx + ddx;
                        int py = qy + ddy;
                        if (Math.Max(Math.Abs(px - t.X), Math.Abs(py - t.Y)) > PREDATOR_ESCAPE_TILES)
                            continue;
                        if (cameFrom.ContainsKey((px, py)))
                            continue;
                        if (!Free(GetTile(px, py)))
                            continue;
                        cameFrom[(px, py)] = (qx, qy);
                        if (BuildingDistance(px, py) >= limit)
                        {
                            target = (px, py);
                            break;
                        }
                        queue.Enqueue((px, py));
                    }
                    if (target is not null)
                        break;
                }
            }
            if (target is null)
                return null;

            // Von der Zielkachel über die Vorgänger zurück bis direkt hinter (t.X, t.Y).
            (int cx, int cy) = target.Value;
            while (cameFrom[(cx, cy)] != (t.X, t.Y))
                (cx, cy) = cameFrom[(cx, cy)];
            dx = cx - t.X;
            dy = cy - t.Y;
        }
        else
        {
            // b) Wie WanderStep mit Radius 1: bis zu 12 zufällige Nachbarkacheln versuchen.
            for (int attempt = 0; attempt < 12; attempt++)
            {
                int rdx = _wildRng.Next(-1, 2);
                int rdy = _wildRng.Next(-1, 2);
                if (rdx == 0 && rdy == 0)
                    continue;
                if (rdx == 0 && attempt < 8)
                    continue;
                int cx = t.X + rdx;
                int cy = t.Y + rdy;
                if (!Free(GetTile(cx, cy)))
                    continue;
                if (BuildingDistance(cx, cy) < limit)
                    continue;
                dx = rdx;
                dy = rdy;
                goto move;
            }
            return null;
        }

    move:
        // Umziehen: das Tier wandert von der alten Kachel zur neuen.
        WildAnimal tier = t.Animal;
        tier.FromX = -dx;
        tier.FromY = -dy;
        tier.Glide = WILD_STEP_SECONDS;
        if (dx != 0)
            tier.FacingLeft = dx < 0;
        Tile n = GetTile(t.X + dx, t.Y + dy);
        n.Food = kind;
        n.ResourceType = null;
        n.ResourceAmount = 0;
        n.Animal = tier;
        t.Food = FoodSource.None;
        t.ResourceType = null;
        t.ResourceAmount = 0;
        t.Animal = null;
        return (t.X + dx, t.Y + dy);
    }

    /// <summary>
    /// Eine Einheit trifft das Tier auf (x, y) - Raubtier (Bär, Wolf) oder Jagdwild
    /// (Reh, Wildschwein, F11). Gibt true zurück, wenn dieser Treffer es erlegt hat.
    /// Ein Treffer auf ein Wildschwein durch <paramref name="attacker"/> macht es
    /// sauer: es verfolgt den Angreifer für Settings.BoarProvokedSeconds (F11, Locken).
    /// VERTRAG: IsLiveHuntable(x, y) false → false, nichts ändern. Sonst t = GetTile(x, y),
    /// tier = t.Animal; Wildschwein und attacker nicht null → tier.ProvokedBy = attacker,
    /// tier.ProvokedSeconds = Settings.BoarProvokedSeconds; tier.Health = Math.Max(0,
    /// tier.Health - Math.Max(1, damage)); größer 0 → false. Bei 0 ist es erlegt:
    /// tier.Glide = 0, tier.Strike = 0, tier.ProvokedSeconds = 0, tier.ProvokedBy = null.
    /// Bär (t.Food Bear): tier.Slaughtered = true, t.ResourceType = Resource.Food,
    /// t.ResourceAmount = Settings.BearFood - er bleibt in _bearCoords und liegt als
    /// Fleisch da. Reh und Wildschwein (F11): tier.Slaughtered = true; die Kachel behält
    /// ihre Nahrung (DeerFood, BoarFood), das Aas verdirbt langsam (UpdateSpoilage) und
    /// das Tier bleibt in seiner Kachelliste. Wolf: _wolfCoords.Remove((x, y)),
    /// t.Food = FoodSource.None, t.ResourceType = null, t.ResourceAmount = 0,
    /// t.Animal = null. Dann true.
    /// </summary>
    public bool DamageAnimal(int x, int y, int damage, Unit attacker = null)
    {
        // Nur ein lebendes Tier, das erlegt werden muss, kann getroffen werden.
        if (!IsLiveHuntable(x, y))
            return false;
        Tile t = GetTile(x, y);
        WildAnimal tier = t.Animal;

        // F11: Das Wildschwein vergisst nicht, wer es verletzt hat - es folgt ihm.
        // Der lange Wandertakt wird sofort auf das kurze Verfolgungstempo gestellt.
        if (t.Food == FoodSource.Boar && attacker is not null)
        {
            tier.ProvokedBy = attacker;
            tier.ProvokedSeconds = Settings.BoarProvokedSeconds;
            if (tier.WanderTimer > 0.6f)
                tier.WanderTimer = 0.6f;
        }

        tier.Health = Math.Max(0, tier.Health - Math.Max(1, damage));
        if (tier.Health > 0)
            return false;

        // Erlegt: keine Animation mehr, keine Verfolgung mehr.
        tier.Glide = 0;
        tier.Strike = 0;
        tier.ProvokedSeconds = 0;
        tier.ProvokedBy = null;
        if (t.Food.IsBigPredator())
        {
            // Bär und Krokodil (WT) bleiben als Fleisch liegen und werden in der Kachelliste behalten.
            tier.Slaughtered = true;
            t.ResourceType = Resource.Food;
            t.ResourceAmount = t.Food == FoodSource.Crocodile ? Settings.CrocodileFood : Settings.BearFood;
        }
        else if (t.Food.IsHuntable())
        {
            // Reh und Wildschwein (F11): die Kachel trug ihre Nahrung schon lebend -
            // jetzt liegt sie als Aas da (Slaughtered öffnet die Ernte, F11) und
            // verdirbt langsam. Das Tier bleibt in seiner Wanderliste stehen.
            tier.Slaughtered = true;
            tier.Fleeing = false;
            t.ResourceType = Resource.Food;
        }
        else
        {
            // Wolf und Schlange (WT) verschwinden ganz.
            PredatorCoords(t.Food)?.Remove((x, y));
            t.Food = FoodSource.None;
            t.ResourceType = null;
            t.ResourceAmount = 0;
            t.Animal = null;
        }
        return true;
    }

    /// <summary>
    /// Wo steht dieses Tier gerade? Es zieht mit seiner Kachel um, die Einheit, die es
    /// angreift, hält nur das WildAnimal.
    /// VERTRAG: animal null → null. Sonst _bearCoords, _wolfCoords, _deerCoords und
    /// _boarCoords (F11: auch das fliehende Reh und das verfolgende Wildschwein) der Reihe
    /// nach: die erste Kachel (x, y), deren GetTile(x, y)?.Animal per ReferenceEquals gleich
    /// animal ist, liefert (x, y). Keine → null.
    /// </summary>
    public (int X, int Y)? LocatePredator(WildAnimal? animal)
    {
        // Das Tier zieht mit seiner Kachel um; die Kachel finden wir über die Kachellisten.
        if (animal is null)
            return null;
        foreach (List<(int x, int y)> coords in new[] { _bearCoords, _wolfCoords, _crocodileCoords, _snakeCoords, _leopardCoords, _deerCoords, _boarCoords, _cattleCoords })
        {
            foreach ((int x, int y) in coords)
            {
                if (ReferenceEquals(GetTile(x, y)?.Animal, animal))
                    return (x, y);
            }
        }
        return null;
    }
}
