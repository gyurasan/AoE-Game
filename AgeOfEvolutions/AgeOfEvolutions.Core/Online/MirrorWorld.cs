using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using AoE.Core.Combat;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using Position = AoE.Core.Entities.Position;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Online;

/// <summary>
/// Die Welt eines Zuschauers: eine <see cref="GameSimulation"/>, die nie selbst rechnet, sondern den Schnappschüssen des Servers
/// folgt. So zeichnet der Spielbildschirm sie wie jedes andere Spiel. Zwischen zwei Schnappschüssen laufen nur Bewegung, Schlagtakt
/// und Jahreszeit weiter. Gegenstück zu <see cref="WorldFeed"/>.
/// </summary>
public sealed class MirrorWorld
{
    /// <summary>So träge folgt eine Figur ihrem Ziel (Sekunden): glättet die Sechzehntel-Schritte des Protokolls.</summary>
    private const float FOLLOW_SECONDS = 0.08f;

    /// <summary>Weiter läuft niemand von einem Schnappschuss zum nächsten: Das ist ein Sprung (Aussteigen, Aufholen).</summary>
    private const float JUMP_TILES = 3f;

    private sealed class Walker
    {
        public Unit Unit;
        public Vector2 From, To;
        public int Ship;
    }

    private sealed class Beast
    {
        public WildAnimal Animal;
        public int X, Y;
        public FoodSource Kind;
    }

    public GameSimulation Sim { get; }
    private readonly TileMap _map;
    private readonly SnapshotDecoder _state;
    private readonly Dictionary<int, Walker> _units = new();
    private readonly Dictionary<int, Building> _buildings = new();
    private readonly Dictionary<int, Beast> _beasts = new();
    private readonly Dictionary<int, Unit> _fallen = new();        // eben verschwunden: Ihr Ereignis kommt erst nach dem Schnappschuss
    private readonly Dictionary<int, Building> _ruins = new();
    private double _before, _latest;   // Spielzeit der beiden letzten Schnappschüsse

    /// <summary>Hat der Server schon gesagt, was auf der Karte steht?</summary>
    public bool IsFilled { get; private set; }

    /// <summary>Spielzeit des letzten angewandten Schnappschusses.</summary>
    public double Time => _latest;

    /// <exception cref="ProtocolException">Der Spielstart passt nicht zu diesem Spiel.</exception>
    public MirrorWorld(GameStart start)
    {
        if (!Enum.IsDefined((MapSize)start.MapSize) || !Enum.IsDefined((MapStyle)start.MapStyle) || start.Players.Length is < 1 or > Player.MAX_PLAYERS)
            throw new ProtocolException("unbekannte Karte");
        var (size, style) = ((MapSize)start.MapSize, (MapStyle)start.MapStyle);
        _state = new SnapshotDecoder(start.Tiles);
        _map = TileMap.CreateBlank(start.Width, start.Height, start.TileSize, MapSettings.ForStyle(style, size), style);
        Sim = new GameSimulation(size, style)
        {
            tileMap = _map,
            players = start.Players.Select((p, i) => new Player(i, p.Name, p.Civilization)).ToArray(),
            EndsWithViewer = false,
            _populationCap = start.PopulationCap,
            _gameSeconds = start.GameSeconds,
        };
        for (int i = 0; i < start.Width * start.Height; i++)
            ApplyTile(i);
        _map.InvalidateNavigation();
        _map.StartSeasons(new AoE.Core.World.SeasonClock((float)start.YearSeconds), start.GameSeconds);
        _map.RevealTo(0);   // die Ansicht gehört Spieler 0: Zuschauer sehen ohne Nebel
        Sim.EnterWorld();
        _before = _latest = start.GameSeconds;
    }

    // ---- Nachrichten des Servers ----

    /// <summary>Der nächste Schnappschuss; Figuren gehen von da an auf ihre neuen Orte zu (<see cref="Move"/>).</summary>
    public void Apply(byte[] snapshot)
    {
        var info = _state.Apply(snapshot);
        (_before, _latest) = (_latest, info.GameSeconds);
        _fallen.Clear();
        _ruins.Clear();

        bool built = false, beasts = false;
        var bare = new HashSet<int>(info.ChangedTiles);
        foreach (int id in info.Gone.Concat(info.Hidden))
        {
            if (_units.Remove(id, out var w))
                _fallen[id] = w.Unit;
            else if (_buildings.Remove(id, out var b))
            {
                _ruins[id] = b;
                Demolish(b, bare);
                built = true;
            }
            else if (_beasts.Remove(id, out var a))
            {
                Vacate(a, bare);
                beasts = true;
            }
        }

        foreach (var e in _state.Entities.Values)
        {
            if (e.Kind == EntityKind.Building)
                built |= Update(e, bare);
            else if (e.Kind == EntityKind.Unit)
                Update(e);
        }
        // Erst alle Kacheln räumen, dann besetzen: Ein Tier kann dorthin ziehen, wo eben noch eines stand
        foreach (var e in _state.Entities.Values)
            if (e.Kind == EntityKind.Animal && _beasts.TryGetValue(e.NetId, out var a)
                && (a.X != e.Fields[AnimalField.X] || a.Y != e.Fields[AnimalField.Y] || a.Kind != (FoodSource)e.Fields[AnimalField.Kind]))
            {
                Vacate(a, bare);
                beasts = true;
            }
        foreach (int tile in bare)
            ApplyTile(tile);
        foreach (var e in _state.Entities.Values)
            if (e.Kind == EntityKind.Animal)
                beasts |= UpdateBeast(e);
        if (beasts)
            _map.RebuildWildAnimals();

        PlaceUnits();
        UpdateRelics();
        foreach (var (id, w) in _units)
            Aim(w.Unit, _state.Entities[id].Fields);
        if (built)
            Sim.UpdatePopulationLimits();
        IsFilled = true;
    }

    public void Apply(PlayerList list)
    {
        foreach (var info in list.Players)
        {
            if (info.Owner < 0 || info.Owner >= Sim.players.Length)
                continue;
            var p = Sim.players[info.Owner];
            p.Defeated = info.Defeated;
            p.PopulationCount = info.Population ?? p.PopulationCount;
            if (info.Resources is { Length: 4 } goods)
                for (int i = 0; i < Goods.Length; i++)
                {
                    p.Resources.Remove(Goods[i], p.Resources[Goods[i]]);
                    p.Resources.Add(Goods[i], Math.Max(0, goods[i]));
                }
            if (info.Age is { } age && Enum.IsDefined((Age)age))
            {
                var next = info.Advance == null ? null : AgeRules.Next((Age)age);
                p.Ages.Restore(new AgeProgressState((Age)age, next, next is { } n ? AgeRules.ResearchSecondsOf(n) * info.Advance.Value / 100f : 0f));
            }
            if (info.Techs is { } techs && techs.Length != p.Techs.ToState().Researched.Count)
                p.Techs.Restore(new TechProgressState(techs.Select(t => (Tech)t).Where(t => Enum.IsDefined(t)).ToList(), new List<Tech>(), p.Techs.Version + 1));
        }
    }

    private static readonly Resource[] Goods = { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone };

    /// <summary>Was geschehen ist, als Ereignisse der <see cref="Sim"/>: Der Bildschirm zeigt sie wie im eigenen Spiel.</summary>
    public void Apply(IEnumerable<NetEvent> events)
    {
        foreach (var e in events)
            if (Translate(e) is { } known)
                Sim.Emit(known);
    }

    private SimEvent Translate(NetEvent e)
    {
        var v = e.Values;
        Vector2 At(int i) => ToWorld(v[i], v[i + 1]);
        switch ((NetEventKind)e.Kind)
        {
            case NetEventKind.Message when e.Text != null:
                return new SimEvent.HudMessage(SimEvent.AnyOwner, e.Text);
            case NetEventKind.Sound when v.Length >= 2 && e.Text != null:
                return new SimEvent.Sound(e.Text, At(0));
            case NetEventKind.BuildingDestroyed when v.Length >= 6:
                return _ruins.TryGetValue(v[0], out var ruin) || _buildings.TryGetValue(v[0], out ruin) ? new SimEvent.BuildingDestroyed(ruin) : null;
            case NetEventKind.UnitDied when v.Length >= 5:
                return FindUnit(v[0]) is { } dead ? new SimEvent.UnitRemoved(dead) : null;
            case NetEventKind.UnitConverted when v.Length >= 2:
                return FindUnit(v[0]) is { } convert ? new SimEvent.UnitConverted(convert) : null;
            case NetEventKind.UnitBoarded when v.Length >= 2:
                return FindUnit(v[0]) is { } guest && FindUnit(v[1]) is { } ship ? new SimEvent.UnitBoarded(guest, ship) : null;
            case NetEventKind.Projectile when v.Length >= 7:
                var (from, to, flight) = (At(0), At(2), v[4] / 1000f);
                // Der Schlagtakt läuft hier frei; ein Schuss sagt, wo der Schütze darin wirklich steht
                if (Shooter(from) is { } shooter)
                    shooter.AttackTimer = Math.Max(0f, BuildingCombat.RELOAD_SECONDS - flight);
                return new SimEvent.Projectile(from, to, Math.Max(0.02f, flight), v[5] != 0, v[6]);
            case NetEventKind.PredatorFell when v.Length >= 5:
                return new SimEvent.PredatorFell((FoodSource)v[0], v[1], v[2], new WildAnimal { Look = Math.Max(0, v[3]), FacingLeft = v[4] != 0 });
            default:
                return null;
        }
    }

    private Unit FindUnit(int id) => _units.TryGetValue(id, out var w) ? w.Unit : _fallen.GetValueOrDefault(id);

    private Unit Shooter(Vector2 from)
    {
        Unit best = null;
        float reach = 1.5f * _map.TileSize;
        foreach (var u in Sim.units)
            if (u.State == UnitState.Attacking && u.AttackType == AttackType.Ranged && Vector2.Distance(u.Position, from) is var d && d < reach)
                (best, reach) = (u, d);
        return best;
    }

    // ---- zwischen den Schnappschüssen ----

    /// <summary>Zeigt den Stand zur Spielzeit <paramref name="now"/>; <paramref name="dt"/>: Sekunden seit dem vorigen Bild.</summary>
    public void Move(double now, float dt)
    {
        Sim._gameSeconds = now;
        Sim.FollowSeasons();
        float t = _latest > _before ? (float)Math.Clamp((now - _before) / (_latest - _before), 0, 1) : 1f;
        float pull = 1f - MathF.Exp(-dt / FOLLOW_SECONDS);
        foreach (var w in _units.Values)
        {
            var u = w.Unit;
            var step = (Vector2.Lerp(w.From, w.To, t) - u.Position) * pull;
            // Der letzte Rest eines Wegs ist zu kurz, um dafür noch die Beine zu bewegen
            bool walks = step.LengthSquared() > 0.01f;
            if (walks)
                u.Position += step;
            u.Pace = walks && dt > 0f ? Math.Min(1f, step.Length() / (dt * 40f * Math.Max(0.1f, u.MovementSpeed))) : 0f;
            u.AttackTimer = u.State == UnitState.Attacking ? (u.AttackTimer + dt) % BuildingCombat.RELOAD_SECONDS : 0f;
            if (u.State == UnitState.Converting)
                u.ConvertTime += dt;
            if (u.RestTimer > 0f)
                u.RestTimer = Math.Max(0.1f, u.RestTimer - dt);
        }
        foreach (var a in _beasts.Values)
        {
            a.Animal.Glide = Math.Max(0f, a.Animal.Glide - dt);
            a.Animal.Strike = Math.Max(0f, a.Animal.Strike - dt);
        }
    }

    // ---- Objekte ----

    // Der Server rundet ab: die Mitte des Sechzehntels
    private Vector2 ToWorld(int x, int y) => new Vector2(x + 0.5f, y + 0.5f) * _map.TileSize / WorldFeed.STEPS_PER_TILE;

    private void Update(Entity e)
    {
        var f = e.Fields;
        var (type, owner) = ((UnitType)f[UnitField.Type], f[UnitField.Owner]);
        if (!Enum.IsDefined(type) || owner < 0 || owner >= Sim.players.Length)
            throw new ProtocolException("unbekannte Einheit");
        var to = ToWorld(f[UnitField.X], f[UnitField.Y]);
        if (!_units.TryGetValue(e.NetId, out var w) || w.Unit.Type != type)
            _units[e.NetId] = w = new Walker { Unit = new Unit(type, owner) { NetId = e.NetId, Position = to }, To = to };
        var u = w.Unit;
        if (u.OwnerId != owner)
            u.ChangeOwner(owner);
        w.Ship = f[UnitField.Ship];
        w.From = w.To;
        w.To = to;
        if (Vector2.Distance(u.Position, to) > JUMP_TILES * _map.TileSize)
            u.Position = w.From = to;
        u.Core.Stats.HitPoints = f[UnitField.MaxHp];
        u.Health = f[UnitField.Hp];
        u.State = (UnitState)f[UnitField.State];

        var flags = (UnitFlags)f[UnitField.Flags];
        u.Deployed = flags.HasFlag(UnitFlags.Deployed);
        u.Deploying = flags.HasFlag(UnitFlags.Deploying);
        if (!flags.HasFlag(UnitFlags.Resting))
            u.RestTimer = 0f;
        else if (u.RestTimer <= 0f)
            u.RestTimer = MonkRules.REST_SECONDS;
    }

    /// <summary>Womit die Einheit beschäftigt ist: Danach richten sich Blick, Werkzeug, Last und Wirkung.</summary>
    private void Aim(Unit u, int[] f)
    {
        int target = f[UnitField.Target], carry = f[UnitField.Carry];
        var before = u.ConvertTarget;
        u.AttackTarget = u.BuildSite = null;
        u.UnitTarget = u.HealTarget = u.ConvertTarget = u.RepairTarget = null;
        u.PreyTarget = null;
        if (target > 0)
        {
            if (_buildings.TryGetValue(target, out var building))
            {
                if (building.OwnerId == u.OwnerId) u.BuildSite = building;
                else u.AttackTarget = building;
            }
            else if (_units.TryGetValue(target, out var other))
            {
                if (other.Unit.OwnerId != u.OwnerId)
                {
                    if (u.Type == UnitType.Monk) u.ConvertTarget = other.Unit;
                    else u.UnitTarget = other.Unit;
                }
                else if (other.Unit.IsShip) u.RepairTarget = other.Unit;
                else u.HealTarget = other.Unit;
            }
            else if (_beasts.TryGetValue(target, out var beast))
                u.PreyTarget = beast.Animal;
        }
        if (u.ConvertTarget == null || u.ConvertTarget != before)
            u.ConvertTime = 0f;
        u.ConvertNeed = MonkRules.CONVERT_MAX_SECONDS;

        // Der Sammelauftrag: Quelle, Last und ob er gerade schlägt
        int source = target < 0 ? -target - 1 : -1;
        if (source >= _map.Width * _map.Height)
            throw new ProtocolException("Kachel gibt es nicht");
        if (source < 0 && carry == 0)
        {
            u.Job = null;
            return;
        }
        var at = source >= 0 ? new Position(source % _map.Width, source / _map.Width)
            : new Position((int)(u.Position.X / _map.TileSize), (int)(u.Position.Y / _map.TileSize));
        var good = carry > 0 ? (Resource)(carry % 8 - 1) : _map.GetTile(at.X, at.Y)?.ResourceType ?? u.Job?.Resource ?? Resource.Food;
        var phase = ((UnitFlags)f[UnitField.Flags]).HasFlag(UnitFlags.Working) ? GatherPhase.Gathering
            : source < 0 ? GatherPhase.Done : u.State == UnitState.Returning ? GatherPhase.ToDropOff : GatherPhase.ToSource;
        if (u.Job is { } job && job.Phase == phase && job.Carrying == carry / 8 && job.Resource == good && job.Source.X == at.X && job.Source.Y == at.Y)
            return;
        u.Job = GatherJob.FromState(new GatherJobState(u.OwnerId, good, at, null, phase, carry / 8, 0f), Math.Max(GatherJob.CARRY_CAPACITY, carry / 8));
    }

    /// <summary>Wer an Bord ist, steht beim Schiff, alle anderen auf der Karte - in der Reihenfolge des Servers.</summary>
    private void PlaceUnits()
    {
        Sim.units.Clear();
        foreach (var w in _units.Values)
            if (w.Unit.IsShip)
                w.Unit.Passengers.Clear();
        foreach (var (_, w) in _units.OrderBy(p => p.Key))
        {
            if (w.Ship != 0 && _units.TryGetValue(w.Ship, out var ship))
                ship.Unit.Passengers.Add(w.Unit);
            else
                Sim.units.Add(w.Unit);
        }
    }

    private bool Update(Entity e, HashSet<int> bare)
    {
        var f = e.Fields;
        var (type, owner, x, y, size) = ((BuildingType)f[BuildingField.Type], f[BuildingField.Owner], f[BuildingField.X], f[BuildingField.Y], f[BuildingField.Size]);
        bool changed = false;
        if (_buildings.TryGetValue(e.NetId, out var b) && (b.Core.BuildingType != type || b.OwnerId != owner || b.X != x || b.Y != y || b.Width != size))
        {
            Demolish(b, bare);
            b = null;
        }
        if (b == null)
        {
            if (!Enum.IsDefined(type) || owner < 0 || owner >= Sim.players.Length || size < 1 || x < 0 || y < 0 || x + size > _map.Width || y + size > _map.Height)
                throw new ProtocolException("unbekanntes Gebäude");
            _buildings[e.NetId] = b = _map.AddBuilding(x, y, GameSimulation.BuildingName(type), owner, size);
            b.NetId = e.NetId;
            changed = true;
        }
        b.Core.Stats.HitPoints = f[BuildingField.MaxHp];
        b.Health = f[BuildingField.Hp];
        float progress = f[BuildingField.Progress] / 100f;
        if (progress >= 1f)
        {
            changed |= b.Construction != null;
            b.Construction = null;
        }
        else if (b.Construction == null || Math.Abs(b.Construction.Progress - progress) > 0.001f)
            b.Construction = Construction.FromState(new ConstructionState(BuildingRules.BuildSecondsOf(type), progress));
        if (!((BuildingFlags)f[BuildingField.Flags]).HasFlag(BuildingFlags.Repairing))
            b.Repair = null;
        else
            b.Repair ??= new Repair(1f, 1);
        return changed;
    }

    private void Demolish(Building b, HashSet<int> bare)
    {
        _map.RemoveBuilding(b);
        for (int x = 0; x < b.Width; x++)
            for (int y = 0; y < b.Height; y++)
                bare.Add((b.Y + y) * _map.Width + b.X + x);
    }

    private void Vacate(Beast a, HashSet<int> bare)
    {
        if (_map.GetTile(a.X, a.Y) is { } t && t.Animal == a.Animal)
            t.Animal = null;
        bare.Add(a.Y * _map.Width + a.X);
    }

    /// <summary>Setzt ein Tier auf seine Kachel. true: Es ist neu oder umgezogen.</summary>
    private bool UpdateBeast(Entity e)
    {
        var f = e.Fields;
        var (x, y, kind) = (f[AnimalField.X], f[AnimalField.Y], (FoodSource)f[AnimalField.Kind]);
        if (_map.GetTile(x, y) is not { } tile || !kind.IsWild())
            throw new ProtocolException("unbekanntes Tier");
        bool isNew = !_beasts.TryGetValue(e.NetId, out var b), moved = isNew || b.X != x || b.Y != y || b.Kind != kind;
        if (isNew)
            _beasts[e.NetId] = b = new Beast { Animal = new WildAnimal { NetId = e.NetId } };
        else if (b.X != x || b.Y != y)
        {
            (b.Animal.FromX, b.Animal.FromY) = (b.X - x, b.Y - y);   // der Schritt zurück, nicht der alte Ort
            b.Animal.Glide = Math.Max(Math.Abs(b.X - x), Math.Abs(b.Y - y)) <= 2 ? TileMap.WILD_STEP_SECONDS : 0f;
        }
        (b.X, b.Y, b.Kind) = (x, y, kind);

        var a = b.Animal;
        var flags = (AnimalFlags)f[AnimalField.Flags];
        a.Health = f[AnimalField.Hp];
        a.Look = Math.Max(0, f[AnimalField.Look]);
        a.FacingLeft = flags.HasFlag(AnimalFlags.FacingLeft);
        a.Slaughtered = flags.HasFlag(AnimalFlags.Slaughtered);
        a.Fleeing = flags.HasFlag(AnimalFlags.Fleeing);
        a.Engaged = flags.HasFlag(AnimalFlags.Engaged);
        if (flags.HasFlag(AnimalFlags.Striking) && a.Strike <= 0f)
            a.Strike = TileMap.PREDATOR_STRIKE_SECONDS;
        tile.Animal = a;
        tile.Food = kind;
        tile.ResourceType = f[AnimalField.Food] > 0 ? Resource.Food : null;   // Wölfe und Schlangen geben nichts
        tile.ResourceAmount = f[AnimalField.Food];
        return moved;
    }

    private void UpdateRelics()
    {
        _map.Relics.Clear();
        foreach (var u in _units.Values)
            u.Unit.Relic = null;
        foreach (var e in _state.Entities.Values)
        {
            if (e.Kind == EntityKind.Relic)
            {
                var relic = new Relic { X = e.Fields[RelicField.X], Y = e.Fields[RelicField.Y] };
                relic.Seen[0] = new Point(relic.X, relic.Y);
                _map.Relics.Add(relic);
            }
            else if (e.Kind == EntityKind.Unit && ((UnitFlags)e.Fields[UnitField.Flags]).HasFlag(UnitFlags.HasRelic))
            {
                var bearer = _units[e.NetId].Unit;
                _map.Relics.Add(bearer.Relic = new Relic { Carrier = bearer });
            }
            else if (e.Kind == EntityKind.Building && ((BuildingFlags)e.Fields[BuildingField.Flags]).HasFlag(BuildingFlags.HasRelic))
                _map.Relics.Add(new Relic { Home = _buildings[e.NetId] });
        }
    }

    private void ApplyTile(int index)
    {
        var t = _map.GetTile(index % _map.Width, index / _map.Width);
        var f = _state.Tiles.AsSpan(index * TileField.Count, TileField.Count);
        t.Type = (TileType)f[TileField.Type];
        t.GroundType = (TileType)f[TileField.Ground];
        t.Walkable = (f[TileField.Flags] & 1) != 0 && t.Building == null;
        t.Buildable = (f[TileField.Flags] & 2) != 0 && t.Building == null;
        t.ResourceType = f[TileField.Resource] > 0 ? (Resource)(f[TileField.Resource] - 1) : null;
        t.ResourceAmount = f[TileField.Amount];
        t.ResourceStart = f[TileField.Start];
        t.Food = (FoodSource)f[TileField.Food];
        t.RoadLevel = f[TileField.Road] / 2;
        t.Wear = (f[TileField.Road] & 1) != 0 ? TileMap.ROAD_WEAR_MIN : 0f;
        int farm = f[TileField.Farm] - 1;
        t.Farm = farm >= 0;
        (t.FarmCol, t.FarmRow, t.FarmSize) = t.Farm ? (farm & 15, farm >> 4 & 15, farm >> 8) : (0, 0, 0);
        t.FarmFood = f[TileField.FarmFood];
        t.FarmRegrow = f[TileField.FarmRegrow] * TileMap.FARM_REGROW_SECONDS / WorldFeed.REGROW_STEPS;
    }
}
