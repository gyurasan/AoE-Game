using System;
using System.Collections.Generic;
using System.Linq;
using AoE.Core.Ai;
using AoE.Core.Combat;
using AoE.Core.Entities;
using Microsoft.Xna.Framework;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using Age = AoE.Core.Economy.Age;

namespace AgeOfEvolutions.Core.AI;

/// <summary>
/// Brücke von der AI-Schnittstelle (<see cref="IWorldState"/>,
/// <see cref="IWorldActions"/> aus AoE.Core) auf den <see cref="GameSimulation"/>.
///
/// Sie übersetzt AI-Befehle in die owner-generic Screen-Methoden und stellt
/// den Weltzustand als Snapshots bereit. Die Brücke hält keine eigene Logik —
/// nur Übersetzung.
///
/// WICHTIG: Die Bridge wird IM SPIEL-FADEN aufgerufen (die eingebaute KI tickt
/// aus <c>Update()</c>). Sie ruft die Screen-Methoden direkt, so dass die
/// Wirkung sofort sichtbar ist. Für externe Steuerungen aus anderen Fäden
/// (REST-API) steht <see cref="GameSimulation.EnqueueOrder"/> bereit; das
/// ruft dann dieselben Methoden nur im nächsten Frame.
/// </summary>
public sealed class AiBridge : IWorldState, IWorldActions
{
    private readonly GameSimulation _sim;

    public AiBridge(GameSimulation sim)
        => _sim = sim ?? throw new ArgumentNullException(nameof(sim));

    /// <summary>Der Spieler, den die Brücke repräsentiert. Standard: 1 (KI/Gegner).</summary>
    public int Owner { get; set; } = 1;

    /// <summary>Optionales Debug-Log (vom Agenten gesetzt); Standard: null.</summary>
    public Action<string>? DebugLog { get; set; }

    // ------------------- IWorldState -------------------

    public int Width => _sim.tileMap.Width;
    public int Height => _sim.tileMap.Height;

    private Player OwnerPlayer => _sim.PlayerById(Owner);
    // Schiffe führt die KI (noch) nicht wie Soldaten - sie fahren nur auf Wasser
    private IEnumerable<Unit> OwnUnits => _sim.units.Where(u => u.OwnerId == Owner && !u.IsShip);
    private IEnumerable<Building> OwnBuildings => _sim.tileMap.Buildings.Where(b => b.OwnerId == Owner);

    public bool CampWoodMissing => OwnerPlayer.Resources[Resource.Wood] < Outpost.WoodHold;

    public ResourceVector Resources
    {
        get
        {
            var pool = OwnerPlayer.Resources;
            return new ResourceVector(
                pool[Resource.Food],
                Math.Max(0, pool[Resource.Wood] - Outpost.WoodHold),   // fürs Lager auf der anderen Insel zurückgelegt
                pool[Resource.Gold],
                pool[Resource.Stone]);
        }
    }

    public Age Age => OwnerPlayer.Ages.Current;
    public Age? AgeTarget => OwnerPlayer.Ages.Target;
    public float AgeProgress => OwnerPlayer.Ages.Progress;
    public int PopulationCount => OwnerPlayer.PopulationCount;
    public int PopulationCapacity => OwnerPlayer.PopulationLimit;

    public int VillagerTrainingCount
    {
        get
        {
            var b = OwnBuildings.FirstOrDefault(x => x.Core.BuildingType == BuildingType.TownCenter);
            return b is null ? 0 : b.Training.Count;
        }
    }

    public BuildingSnapshot? TownCenter
        => OwnBuildings.FirstOrDefault(b => b.Core.BuildingType == BuildingType.TownCenter)
            is { } b ? ToBuilding(b) : null;

    // Wer an Bord eines eigenen Transportschiffs ist, steht nicht in _sim.units - für die KI
    // bleibt er da (an der Stelle des Schiffs, unterwegs), sonst hielte die Armeeführung die Welle
    // auf See für aufgerieben. Mönche stehen für sich (Monks, F16): sie kämpfen nicht.
    public IReadOnlyList<UnitSnapshot> Units
        => _keeps ? _units ??= Snapshots(u => !HealRules.IsHealer(u.Core)) : Snapshots(u => !HealRules.IsHealer(u.Core));

    // Im Zug der KI ändert sich die Welt nur durch ihre eigenen Befehle: Bis zum nächsten gelten Einheiten und Gebäude
    // weiter, statt bei jeder Frage neu zusammengestellt zu werden (lange Schritte auf dem Server, 2026-12-26)
    private bool _keeps;
    private IReadOnlyList<UnitSnapshot>? _units;
    private IReadOnlyList<BuildingSnapshot>? _buildings;

    /// <summary>Der Zug der KI beginnt (wahr) oder ist zu Ende. Nur dazwischen hebt die Brücke Einheiten und Gebäude auf.</summary>
    public void KeepSnapshots(bool on)
    {
        _keeps = on;
        Changed();
    }

    // Jeder Befehl der KI ruft das zuerst
    private void Changed()
    {
        _units = null;
        _buildings = null;
    }

    /// <summary>Alle eigenen Einheiten samt Mönchen - für die REST-Schnittstelle.</summary>
    public IReadOnlyList<UnitSnapshot> UnitsWithMonks => Snapshots(_ => true);

    private List<UnitSnapshot> Snapshots(Func<Unit, bool> wanted)
        => OwnUnits.Where(wanted).Select(u => ToUnit(u))
                   .Concat(Riders().Where(r => wanted(r.Rider)).Select(r => ToUnit(r.Rider, r.Ship))).ToList();

    // Mönche und Reliquien (F16)
    public IReadOnlyList<MonkSnapshot> Monks
        => OwnUnits.Where(u => u.State != AoE.Core.Entities.UnitState.Dead && HealRules.IsHealer(u.Core)).Select(u =>
        {
            var grid = _sim.tileMap.WorldToGrid(u.Position);
            return new MonkSnapshot
            {
                Id = u.NetId,
                X = (int)grid.X,
                Y = (int)grid.Y,
                Idle = u.State is AoE.Core.Entities.UnitState.Idle or AoE.Core.Entities.UnitState.Guarding
                       && u.BoardShip == null,
                CarriesRelic = u.Relic != null,
                FetchesRelic = u.RelicGoal is { } r ? (r.X, r.Y) : null,
            };
        }).ToList();

    public IReadOnlyList<(int X, int Y)> KnownRelics
        => _sim.tileMap.KnownRelics(Owner).Select(p => (p.X, p.Y)).ToList();

    /// <summary>Die Fahrgäste der eigenen Schiffe, je mit ihrem Schiff.</summary>
    private IEnumerable<(Unit Rider, Unit Ship)> Riders()
        => _sim.units.Where(s => s.OwnerId == Owner && s.IsShip && s.Passengers.Count > 0)
                        .SelectMany(s => s.Passengers.Select(p => (p, s)));

    /// <summary>
    /// Landmasse nach TileMap.LandRegionAround: eine Wasserkachel am Strand (Hafenfläche, ein Schiff
    /// beim Anlegen) zählt zur Insel daneben, offene See zu keiner (false).
    /// </summary>
    public bool SameLand(int ax, int ay, int bx, int by)
    {
        var map = _sim.tileMap;
        int a = map.LandRegionAround(ax, ay);
        return a != 0 && a == map.LandRegionAround(bx, by);
    }

    public IReadOnlyList<BuildingSnapshot> Buildings => _keeps ? _buildings ??= AllBuildings() : AllBuildings();

    private List<BuildingSnapshot> AllBuildings()
    {
        // Bauarbeiter einmal für alle Gebäude zählen, nicht je Gebäude alle Einheiten
        var builders = new Dictionary<Building, int>();
        foreach (var u in OwnUnits)
            if (u.BuildSite is { } site && IsBuilder(u))
                builders[site] = builders.GetValueOrDefault(site) + 1;
        return OwnBuildings.Select(b => ToBuilding(b, builders.GetValueOrDefault(b))).ToList();
    }

    public bool IsExplored(int x, int y) => _sim.tileMap.IsTileExplored(x, y, Owner);

    // Jahreszeiten (JZ5): die KI sät nicht kurz vor dem Frost und legt im Herbst Vorrat an
    public AoE.Core.World.Season Season => _sim.tileMap.Season;
    public bool CanSow => _sim.tileMap.CanSow;

    public int TransportsMissing => UseFerry ? Ferry.TransportsMissing : 0;

    private double _spentAt = double.NegativeInfinity;
    private bool _spent;

    public bool MapSpent
    {
        get
        {
            // Die ganze Karte absuchen: das genügt alle 20 Sekunden
            if (_sim._gameSeconds - _spentAt < 20) return _spent;
            _spentAt = _sim._gameSeconds;
            _spent = true;
            for (int x = 0; x < Width && _spent; x++)
                for (int y = 0; y < Height && _spent; y++)
                    if (_sim.tileMap.GetTile(x, y) is { ResourceType: Resource.Wood or Resource.Gold, ResourceAmount: > 0 }
                        && IsExplored(x, y))
                        _spent = false;
            return _spent;
        }
    }
    public double SecondsUntilWinter
        => AoE.Core.World.SeasonRules.HasWinter(_sim.tileMap.Climate)
            ? _sim.tileMap.Seasons.SecondsUntil(AoE.Core.World.Season.Winter, _sim.GameSeconds)
            : double.PositiveInfinity;

    public int FarmTiles
    {
        get
        {
            if (TownCenter is not { } tc)
                return 0;
            int cx = tc.X + tc.Width / 2, cy = tc.Y + tc.Height / 2;
            int reach = EconomyAi.BuildSpotRadius + AoE.Core.Economy.BuildingRules.SizeOf(BuildingType.Farm);
            int tiles = 0;
            for (int x = cx - reach; x <= cx + reach; x++)
                for (int y = cy - reach; y <= cy + reach; y++)
                    if (_sim.tileMap.GetTile(x, y) is { Farm: true })
                        tiles++;
            return tiles;
        }
    }

    public bool IceThaws => _sim.tileMap.LakeIceHolds && _sim.tileMap.Season == AoE.Core.World.Season.Spring;

    public IReadOnlyList<(int UnitId, int X, int Y)> OnThawingIce
    {
        get
        {
            var result = new List<(int UnitId, int X, int Y)>();
            if (!IceThaws)
                return result;
            var map = _sim.tileMap;
            var home = HomeShore();
            foreach (var u in OwnUnits)
            {
                var at = map.WorldToGrid(u.Position);
                int x = (int)at.X, y = (int)at.Y;
                if (u.State == AoE.Core.Entities.UnitState.Dead || u.IsShip || home.Contains(new Point(x, y)))
                    continue;
                bool onIce = map.IsFreezingLake(x, y);
                if (ShoreNear(x, y, home, !onIce) is { } shore)
                    result.Add((u.NetId, shore.X, shore.Y));
            }
            return result;
        }
    }

    /// <summary>Alles, was vom Stadtzentrum aus zu Fuß erreichbar ist, ohne über Eis zu gehen.</summary>
    private HashSet<Point> HomeShore()
    {
        var map = _sim.tileMap;
        var seen = new HashSet<Point>();
        var queue = new Queue<Point>();
        void Visit(int x, int y)
        {
            if (map.IsWalkable(x, y) && !map.IsFreezingLake(x, y) && seen.Add(new Point(x, y)))
                queue.Enqueue(new Point(x, y));
        }
        if (TownCenter is { } tc)
            for (int x = tc.X - 1; x <= tc.X + tc.Width; x++)
                for (int y = tc.Y - 1; y <= tc.Y + tc.Height; y++)
                    Visit(x, y);
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            Visit(p.X + 1, p.Y);
            Visit(p.X - 1, p.Y);
            Visit(p.X, p.Y + 1);
            Visit(p.X, p.Y - 1);
        }
        return seen;
    }

    /// <summary>
    /// Die zu Fuß nächste Kachel aus <paramref name="home"/> (Festland am Stadtzentrum). Gibt es keine, die nächste
    /// begehbare, die nicht zum See gehört - auf einem Inselchen im See säße die Einheit nach dem Tauen fest (Bugliste
    /// 2026-12-25-2). Mit <paramref name="homeOnly"/> (die Einheit steht schon an Land) dann null.
    /// </summary>
    private Point? ShoreNear(int x, int y, HashSet<Point> home, bool homeOnly)
    {
        var map = _sim.tileMap;
        Point? other = null;
        var seen = new HashSet<Point> { new(x, y) };
        var queue = new Queue<Point>(seen);
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            if (home.Contains(p))
                return p;
            if (!homeOnly && other == null && !map.IsFreezingLake(p.X, p.Y))
                other = p;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var n = new Point(p.X + dx, p.Y + dy);
                if (map.IsWalkable(n.X, n.Y) && seen.Add(n))
                    queue.Enqueue(n);
            }
        }
        return other;
    }

    /// <summary>Ein kleineres abgeschnittenes Stück gilt als Falle (<see cref="CutsOff"/>).</summary>
    private const int TRAP_TILES = 60;

    /// <summary>
    /// Schnitte ein Gebäude auf (x, y) mit <paramref name="size"/> Kacheln Kante begehbare Nachbarkacheln vom Rest ab?
    /// Dort säßen Dorfbewohner fest (Bugliste 2026-12-25-2).
    /// </summary>
    private bool CutsOff(int x, int y, int size)
        => AoE.Core.Pathfinding.TrapCheck.CutsOff(_sim.tileMap.IsWalkable, x, y, size, TRAP_TILES);

    public bool CanPlace(BuildingType type, int x, int y, int size)
    {
        if (!_sim.CanPlace(Owner, type, new Vector2(x, y)))
            return false;
        // Auf einer fremden Insel erreichen die Dorfbewohner die Baustelle nicht (Wiking-Karte)
        if (type != BuildingType.Dock
            && OwnBuildings.FirstOrDefault(b => b.Core.BuildingType == BuildingType.TownCenter) is { } tc)
            return _sim.tileMap.SameLand(x, y, tc.X + tc.Width / 2, tc.Y + tc.Height / 2)
                   && (type == BuildingType.Farm || !CutsOff(x, y, size));
        return true;
    }

    /// <summary>
    /// Ob Move und Attack auf eine andere Insel über den Fährdienst laufen (AiFerry). Nur der
    /// AiAgent schaltet ihn ein - er tickt ihn auch; eine Brücke der REST-Schnittstelle lebt nur
    /// für einen Aufruf.
    /// </summary>
    public bool UseFerry { get; set; }

    private AiFerry? _ferry;

    /// <summary>Der Fährdienst dieses Spielers (Hafen, Transportschiffe, Übersetzen).</summary>
    public AiFerry Ferry => _ferry ??= new AiFerry(_sim, Owner);

    private AiOutpost? _outpost;

    /// <summary>Die Außenposten dieses Spielers auf Inselkarten (AiOutpost, Plan Inselerweiterung).</summary>
    public AiOutpost Outpost => _outpost ??= new AiOutpost(_sim, Ferry, Owner);

    // Wartet auf die Fähre oder ist für einen Außenposten eingeteilt: für die KI unterwegs, ohne Sammelauftrag
    private bool InTransit(Unit u) => (_ferry?.IsWaiting(u) ?? false) || (_outpost?.IsReserved(u) ?? false);

    // Liegt das Ziel auf einer anderen Insel, übernimmt der Fährdienst den Befehl; sonst fährt die
    // Einheit nicht (mehr) mit
    private bool Ferried(Unit u, int x, int y)
    {
        if (!UseFerry)
            return false;
        if (Ferry.NeedsFerry(u, x, y))
        {
            Ferry.Request(u, x, y);
            return true;
        }
        Ferry.Cancel(u);
        return false;
    }

    /// <summary>Begehbar nach dem Wissen des Owners (Nebel gilt als begehbar) - wie die
    /// Wegsuche der Laufbefehle (<see cref="TileMap.IsKnownWalkable"/>).</summary>
    public bool IsWalkable(int x, int y) => _sim.tileMap.IsKnownWalkable(x, y, Owner);

    // Zu Fuß zusammenhängende Stücke, je Takt neu (NewTick)
    private readonly List<HashSet<Point>> _reach = new();

    /// <summary>Ein neuer Takt der KI: was zu Fuß zusammenhängt, wird neu berechnet.</summary>
    public void NewTick() => _reach.Clear();

    private HashSet<Point> Reach(Point from)
    {
        foreach (var known in _reach)
            if (known.Contains(from)) return known;
        var found = _sim.tileMap.WalkReach(from, int.MaxValue);
        _reach.Add(found);
        return found;
    }

    /// <summary>
    /// VERTRAG: Der Ausgangspunkt ist (fromX, fromY), auf einer gesperrten Kachel (Gebäude) die nächste begehbare
    /// höchstens drei Kacheln weit auf derselben Landmasse (LandRegionAround); ohne eine null. Ohne eigene fertige
    /// Abgabestelle für den Rohstoff auf dieser Landmasse (FindNearestDropOff), deren Kachel von dort zu Fuß
    /// erreichbar ist, null. Sonst die nächste Quelle wie FindSource, die der Besitzer kennt und die
    /// selbst oder mit einer Nachbarkachel zu Fuß erreichbar ist.
    /// </summary>
    public (int X, int Y)? FindWorkSource(Resource resource, int fromX, int fromY, int maxDistance)
    {
        var map = _sim.tileMap;
        var start = new Point(fromX, fromY);
        if (!map.IsWalkable(fromX, fromY))
        {
            int region = map.LandRegionAround(fromX, fromY), bestDist = int.MaxValue;
            for (int dx = -3; dx <= 3; dx++)
                for (int dy = -3; dy <= 3; dy++)
                {
                    int d = dx * dx + dy * dy;
                    if (d >= bestDist || !map.IsWalkable(fromX + dx, fromY + dy) || map.LandRegion(fromX + dx, fromY + dy) != region) continue;
                    bestDist = d;
                    start = new Point(fromX + dx, fromY + dy);
                }
            if (bestDist == int.MaxValue) return null;
        }
        var from = new Position(start.X, start.Y);
        if (_sim.gatherWorld.FindNearestDropOff(from, Owner, resource) is not { } door) return null;
        var reach = Reach(start);
        if (!reach.Contains(new Point(door.X, door.Y))) return null;
        bool Near(int x, int y)
        {
            if (!map.IsTileExplored(x, y, Owner)) return false;
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (reach.Contains(new Point(x + dx, y + dy))) return true;
            return false;
        }
        var pos = _sim.gatherWorld.FindNearestSource(from, resource, maxDistance, Near);
        return pos is null ? null : (pos.Value.X, pos.Value.Y);
    }

    public (int X, int Y)? FindSource(Resource resource, int fromX, int fromY, int maxDistance)
    {
        var pos = _sim.gatherWorld.FindNearestSource(
            new Position(fromX, fromY), resource, maxDistance);
        return pos is null ? null : (pos.Value.X, pos.Value.Y);
    }

    /// <summary>
    /// Die Erkundungs-Front des Spielers: eine Zielkachel je Hauptrichtung
    /// am Rand des Bereichs, den er schon einmal gesehen hat. Die KI schickt
    /// Einheiten dorthin — der Weg wird nur über bekannte Kacheln geplant,
    /// und jeder Schritt deckt neue auf.
    /// </summary>
    public IReadOnlyList<(int X, int Y)> ExploreTargets()
    {
        var tc = TownCenter;
        if (tc is null) return Array.Empty<(int, int)>();
        var home = (tc.X + tc.Width / 2, tc.Y + tc.Height / 2);
        return _sim.tileMap.FrontierTargets(Owner, home);
    }

    /// <summary>
    /// Alle Feinde, die der Spieler gerade mit eigenen Augen sieht —
    /// feindliche Einheiten und Gebäude. Die KI darf nur gegen was
    /// anschlagen, was sie tatsächlich sieht.
    /// </summary>
    public IReadOnlyList<EnemyInfo> VisibleEnemies()
    {
        var visible = new List<EnemyInfo>();
        foreach (var u in _sim.units)
        {
            if (_sim.Allied(u.OwnerId, Owner) || u.State == AoE.Core.Entities.UnitState.Dead) continue;
            // Schiffe erreicht die Landarmee nicht - die KI jagt ihnen nicht nach
            if (u.IsShip) continue;
            var grid = _sim.tileMap.WorldToGrid(u.Position);
            int x = (int)grid.X, y = (int)grid.Y;
            if (!_sim.tileMap.IsTileVisible(x, y, Owner)) continue;
            // IsAttackingUs: die feindliche Einheit greift gerade etwas des
            // Owners an — ihr Gebäude- oder Einheiten-Ziel gehört dem Owner.
            // Damit erkennt die KI einen Angriff auch fern vom Stadtzentrum.
            bool attackingUs = (u.AttackTarget is { } at && at.OwnerId == Owner)
                             || (u.UnitTarget is { } ut && ut.OwnerId == Owner)
                             || (u.ConvertTarget is { } ct && ct.OwnerId == Owner);   // F16: bekehrt eine der Unseren
            visible.Add(new EnemyInfo(x, y, IsBuilding: false, Health: u.Health, IsAttackingUs: attackingUs,
                                      Kind: KindOf(u), Owner: u.OwnerId));
        }
        foreach (var b in _sim.tileMap.Buildings)
        {
            if (_sim.Allied(b.OwnerId, Owner) || b.Core.CurrentHp <= 0) continue;
            bool seen = false;
            for (int x = b.X; x < b.X + b.Width && !seen; x++)
                for (int y = b.Y; y < b.Y + b.Height && !seen; y++)
                    if (_sim.tileMap.IsTileVisible(x, y, Owner)) seen = true;
            if (!seen) continue;
            // IsArmed (F1): das fertige Gebäude schießt selbst zurück - die
            // Welle weicht solchen Gebäuden aus, solange es andere gibt.
            visible.Add(new EnemyInfo(b.X + b.Width / 2, b.Y + b.Height / 2,
                                       IsBuilding: true, Health: b.Health,
                                       IsTownCenter: b.Core.BuildingType == BuildingType.TownCenter,
                                       IsArmed: b.IsComplete && BuildingCombat.Shoots(b.Core),
                                       Owner: b.OwnerId));
        }
        return visible;
    }

    public bool IsDefeated(int owner) => _sim.PlayerById(owner).Defeated;

    /// <summary>
    /// Wann hat die KI zuletzt Schaden genommen — in der selben Zeiteinheit,
    /// mit der die KI tickt (Sekunden seit Spielstart). Das Spiel führt die
    /// Uhr für beide Spieler; wenn noch nie getroffen: 0 (also „vor dem
    /// Spielbeginn").
    /// </summary>
    public double LastDamageAt => _sim.LastDamageReceivedAt(Owner);

    /// <summary>Weltzeit (Sekunden) — gleiche Skala wie
    /// <see cref="LastDamageAt"/>, damit die KI die Frische eines
    /// Treffers berechnen kann.</summary>
    public double WorldTime => _sim.GameSeconds;

    // Kurse am Markt (F8) - einer für alle Spieler, auf der Karte
    public int MarketBuyCost(Resource good) => _sim.tileMap.Market.BuyCost(good);
    public int MarketSellGain(Resource good) => _sim.tileMap.Market.SellGain(good);

    // Forschung (2026-12-18): was der Spieler gerade beginnen kann, und wie vielen Einheiten es hilft - auch denen an Bord
    public bool CanResearch(AoE.Core.Economy.Tech tech) => _sim.ResearchSiteFor(Owner, tech) != null;

    public int SoldiersImprovedBy(AoE.Core.Economy.Tech tech) =>
        OwnUnits.Count(u => u.State != AoE.Core.Entities.UnitState.Dead
            && AoE.Core.Economy.TechEffects.Affects(tech, u.Core))
        + Riders().Count(r => r.Rider.State != AoE.Core.Entities.UnitState.Dead
            && AoE.Core.Economy.TechEffects.Affects(tech, r.Rider.Core));

    // ------------------- IWorldActions -------------------

    public void Gather(int unitId, int x, int y)
    {
        Changed();
        if (RiderOf(unitId) is { } rider)
        {
            // an Bord: nur das Ziel der Fahrt ändert sich (gilt beim nächsten Anlegen)
            if (UseFerry) Ferry.Request(rider, x, y);
            return;
        }
        var u = UnitOf(unitId);
        if (u is null) return;
        // Plan Inselerweiterung: liegt die Quelle auf einer anderen Insel, bringt der Fährdienst den Sammler
        // hin; beim Absetzen wird daraus ein Sammelauftrag
        if (Ferried(u, x, y)) return;

        // IssueCommand ist owner-generic: es prüft Nebel und Quelle aus Sicht
        // des Owners. Für ein Dorf (Quelle bekannt, sichtbar) wird es zu einem
        // Sammelauftrag; für einen Lauf ist es ein Bewegungsbefehl.
        _sim.IssueCommand(Owner, new List<Unit> { u }, new Vector2(x, y), board: false);
    }

    public void Move(int unitId, int x, int y)
    {
        Changed();
        if (RiderOf(unitId) is { } rider)
        {
            // an Bord: nur das Ziel der Fahrt ändert sich (gilt beim nächsten Anlegen)
            if (UseFerry) Ferry.Request(rider, x, y);
            return;
        }
        var u = UnitOf(unitId);
        if (u is null) return;
        if (Ferried(u, x, y)) return;
        // Lauf = IssueCommand auf eine Kachel, die keine Quelle ist — der
        // Screen erkennt das selbst (tile.ResourceType ist null).
        _sim.IssueCommand(Owner, new List<Unit> { u }, new Vector2(x, y), board: false);
    }

    public int? Build(BuildingType type, int x, int y, int[] builderIds)
    {
        Changed();
        var builders = new List<Unit>();
        foreach (var id in builderIds ?? Array.Empty<int>())
        {
            if (UnitOf(id) is { } u) builders.Add(u);
        }

        if (!_sim.PlaceBuildingFor(Owner, type, new Vector2(x, y), builders))
        {
            DebugLog?.Invoke($"Build ABGELEHNT: {type} bei ({x},{y}), {builders.Count} Arbeiter");
            return null;
        }

        // Das neue Gebäude ist das letzte der Liste des Owners (AddBuilding
        // hängt hinten an).
        var newest = _sim.tileMap.Buildings.LastOrDefault(b => b.OwnerId == Owner);
        DebugLog?.Invoke($"Build OK: {type} bei ({x},{y}), {builders.Count} Arbeiter");
        return newest?.NetId;
    }

    public void TrainVillager()
    {
        Changed();
        _sim.TrainVillager(Owner);
    }

    public void AdvanceAge()
    {
        Changed();
        _sim.AdvanceAge(Owner);
    }

    public void AssignBuilder(int unitId, int buildingId)
    {
        Changed();
        var u = UnitOf(unitId);
        if (u is null) return;
        var b = OwnBuildings.FirstOrDefault(b => b.NetId == buildingId);
        if (b is null) return;
        _sim.AssignBuilder(u, b);
    }

    /// <summary>
    /// Greift den Feind bei (<paramref name="x"/>, <paramref name="y"/>) an —
    /// im Idealfall ein sichtbares feindliches Gebäude an genau der Kachel.
    /// Findet sich dort kein Gebäude, das der Owner greifen kann, fällt der
    /// Befehl auf eine Bewegung zurück (IssueCommand-Verhalten).
    /// </summary>
    public void Attack(int unitId, int x, int y)
    {
        Changed();
        if (RiderOf(unitId) is { } rider)
        {
            if (UseFerry) Ferry.Request(rider, x, y);
            return;
        }
        var u = UnitOf(unitId);
        if (u is null) return;
        if (Ferried(u, x, y)) return;
        _sim.IssueCommand(Owner, new List<Unit> { u }, new Vector2(x, y), board: false);
        DebugLog?.Invoke($"Attack: Einheit {unitId} auf ({x},{y})");
    }

    /// <summary>
    /// Bildet einen Soldaten aus. Die Bridge übersetzt <paramref name="soldier"/>
    /// auf den Spiel-<see cref="AoE.Core.Entities.UnitType"/> und ruft die
    /// owner-generic Screen-Methode auf. Scheitert still, wenn das Gebäude
    /// nicht ausbildet, nicht fertig ist, forscht oder kein Zeitalter erreicht
    /// ist — der Aufrufer liest dann die Warteschlange weiter.
    /// </summary>
    public void TrainSoldier(BuildingType building, UnitKind soldier)
    {
        Changed();
        Data.UnitType? unitType = soldier switch
        {
            UnitKind.Militia  => Data.UnitType.Militia,
            UnitKind.Spearman => Data.UnitType.SpearMan,
            // F17: Langbogenschütze kommt aus der Burg
            UnitKind.Archer when building == BuildingType.Castle => Data.UnitType.Longbowman,
            UnitKind.Archer   => Data.UnitType.Archer,
            UnitKind.Cavalry  => Data.UnitType.Scout,
            UnitKind.Catapult => Data.UnitType.Catapult,   // F15: Katapult aus der Belagerungswerkstatt
            UnitKind.Skirmisher => Data.UnitType.Skirmisher,   // F2: Plänkler aus dem Schießstand
            UnitKind.Knight => Data.UnitType.Cavalry,          // F2: Ritter aus dem Stall (Ritterzeit)
            UnitKind.Monk => Data.UnitType.Monk,               // F16: Mönch aus dem Kloster (Ritterzeit)
            _                 => null,
        };
        if (unitType is null) return;
        // Das Gebäude finden: eigenes, fertig, und es bildet genau diese
        // Einheit aus. Fehlt das, bleibt die KI untätig — die Screen-Prüfung
        // verwarf die Aktion sonst mit einer Meldung, die niemand liest.
        var b = OwnBuildings.FirstOrDefault(x => x.Core.BuildingType == building
                                                 && x.IsComplete);
        if (b is null) return;
        _sim.TrainSoldierForOwner(Owner, b, unitType.Value);
    }

    /// <summary>Ein Los am eigenen fertigen Markt handeln (F8); ohne Markt bleibt es still.</summary>
    public void Trade(Resource good, bool buy)
    {
        Changed();
        _sim.TradeForOwner(Owner, good, buy);
    }

    /// <summary>Eine Forschung im eigenen freien Gebäude beginnen; geht es nicht, bleibt es still.</summary>
    public void Research(AoE.Core.Economy.Tech tech)
    {
        Changed();
        _sim.ResearchForOwner(Owner, tech);
    }

    // ------------------- Snapshots -------------------

    private Unit UnitOf(int unitId)
        => _sim.units.FirstOrDefault(u => u.OwnerId == Owner && u.NetId == unitId);

    /// <summary>Der Fahrgast mit dieser Id an Bord eines eigenen Schiffs, oder null.</summary>
    private Unit? RiderOf(int unitId)
        => Riders().Select(r => r.Rider).FirstOrDefault(u => u.NetId == unitId);

    /// <summary>Die Einheit aus Sicht der KI; an Bord (<paramref name="ship"/> nicht null) an der Stelle
    /// des Schiffs, unterwegs, ohne Auftrag.</summary>
    private UnitSnapshot ToUnit(Unit u, Unit? ship = null)
    {
        var grid = _sim.tileMap.WorldToGrid((ship ?? u).Position);
        if (ship != null)
        {
            return new UnitSnapshot
            {
                Id = u.NetId,
                Owner = u.OwnerId,
                Kind = KindOf(u),
                X = (int)grid.X,
                Y = (int)grid.Y,
                State = UnitStateKind.Moving,
                Health = u.Health,
                MaxHealth = u.MaxHealth,
            };
        }

        (int X, int Y, Resource)? gathering = (u.Job is { } job)
            && (u.State == AoE.Core.Entities.UnitState.Gathering
                || u.State == AoE.Core.Entities.UnitState.Returning
                || u.State == AoE.Core.Entities.UnitState.Moving)
            ? (job.Source.X, job.Source.Y, job.Resource)
            : null;

        return new UnitSnapshot
        {
            Id = u.NetId,
            Owner = u.OwnerId,
            Kind = KindOf(u),
            X = (int)grid.X,
            Y = (int)grid.Y,
            // Plan Inselerweiterung: wer auf die Fähre wartet, ist unterwegs - sonst schickt EconomyAi ihn
            // jede halbe Sekunde woanders hin, und er fällt aus der Fahrt
            State = InTransit(u) ? UnitStateKind.Moving : FromState(u.State),
            Gathering = InTransit(u) ? null : gathering,
            BuildingId = u.BuildSite is { } s ? s.NetId : null,
            Health = u.Health,
            MaxHealth = u.MaxHealth,
            HasAttack = u.AttackTarget is not null || u.UnitTarget is not null,
            AttacksBuilding = u.AttackTarget is not null && u.UnitTarget is null
        };
    }

    /// <summary>
    /// Die Art einer Einheit aus Sicht der KI, nach ihrer Kerneinheit: Dorfbewohner;
    /// Bogen- und Plänkler als Schützen (Archer); Späher, Ritter und Kamelreiter als
    /// Reiter (Cavalry); Speerkämpfer; Rammbock, Mangonel, Trebuchet als Belagerung
    /// (Catapult); Mönch (Monk, F16); alles andere (Miliz und ihre Linie) als Nahkämpfer (Militia).
    /// Bis 2026-11-07 war jeder Soldat „Miliz" - die KI konnte Schützen nicht von
    /// Nahkämpfern unterscheiden.
    /// </summary>
    public int QueuedSoldiers(UnitKind kind)
        => OwnBuildings.Where(b => b.Core.BuildingType != BuildingType.TownCenter)
                       .Sum(b => b.Training.Units.Count(t => KindOf(t) == kind));

    /// <summary>Die KI-Art eines Einheitentyps aus der Warteschlange - dieselbe Einteilung wie
    /// <see cref="KindOf(Unit)"/>.</summary>
    internal static UnitKind KindOf(Data.UnitType t) => t switch
    {
        Data.UnitType.Villager => UnitKind.Villager,
        Data.UnitType.Archer or Data.UnitType.Skirmisher or Data.UnitType.Longbowman
            or Data.UnitType.CavalryArcher => UnitKind.Archer,
        Data.UnitType.Scout or Data.UnitType.Cavalry or Data.UnitType.CamelRider
            or Data.UnitType.Paladin or Data.UnitType.ImperialCamel => UnitKind.Cavalry,
        Data.UnitType.SpearMan => UnitKind.Spearman,
        Data.UnitType.Ram or Data.UnitType.Catapult or Data.UnitType.Trebuchet => UnitKind.Catapult,
        Data.UnitType.Monk => UnitKind.Monk,
        _ => UnitKind.Militia,
    };

    internal static UnitKind KindOf(Unit u) => u.Core switch
    {
        Villager => UnitKind.Villager,
        AoE.Core.Entities.Archer or Skirmisher or AoE.Core.Entities.Longbowman => UnitKind.Archer,
        Scout or Knight or CamelRider => UnitKind.Cavalry,
        SpearMan => UnitKind.Spearman,
        Ram or Mangonel or Trebuchet => UnitKind.Catapult,
        Monk => UnitKind.Monk,
        _ => UnitKind.Militia,
    };

    private static bool IsBuilder(Unit u)
        => u.State is AoE.Core.Entities.UnitState.Building or AoE.Core.Entities.UnitState.Moving;

    private BuildingSnapshot ToBuilding(Building b)
        => ToBuilding(b, OwnUnits.Count(u => u.BuildSite == b && IsBuilder(u)));

    private static BuildingSnapshot ToBuilding(Building b, int active)
    {
        return new BuildingSnapshot
        {
            Id = b.NetId,
            Owner = b.OwnerId,
            Type = b.Core.BuildingType,
            X = b.X,
            Y = b.Y,
            Width = b.Width,
            Height = b.Height,
            IsComplete = b.IsComplete,
            ConstructionProgress = b.Construction?.Progress ?? 0f,
            ActiveBuilders = active,
            Health = b.Health,
            MaxHealth = b.MaxHealth
        };
    }

    private static UnitStateKind FromState(AoE.Core.Entities.UnitState s) => s switch
    {
        AoE.Core.Entities.UnitState.Idle      => UnitStateKind.Idle,
        AoE.Core.Entities.UnitState.Gathering => UnitStateKind.Gathering,
        AoE.Core.Entities.UnitState.Building  => UnitStateKind.Building,
        AoE.Core.Entities.UnitState.Moving    => UnitStateKind.Moving,
        AoE.Core.Entities.UnitState.Returning => UnitStateKind.Returning,
        AoE.Core.Entities.UnitState.Dead      => UnitStateKind.Dead,
        _                                     => UnitStateKind.Idle
    };
}
