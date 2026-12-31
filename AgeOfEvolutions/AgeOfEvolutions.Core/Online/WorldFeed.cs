using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using Microsoft.Xna.Framework;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Online;

using Tile = AgeOfEvolutions.Core.Data.Tile;   // nicht das alte AgeOfEvolutions.Core.Tile

/// <summary>
/// Der Stand einer <see cref="GameSimulation"/> in der Form des Protokolls, einmal für alle Zuschauer und Spieler gerechnet
/// (<see cref="Refresh"/>). Was davon jemand sehen darf, entscheidet <see cref="PlayerFeed"/>.
/// </summary>
public sealed class WorldFeed
{
    /// <summary>Positionen gehen in Sechzehntel-Kacheln übers Netz.</summary>
    public const int STEPS_PER_TILE = 16;

    // Reliquien haben keine NetId: eigener Bereich weit über allen anderen
    private const int RELIC_BASE = 1_000_000_000;

    internal const int REGROW_STEPS = 32;

    internal readonly GameSimulation Sim;
    internal readonly List<(Entity Entity, int Owner)> Entities = new();
    private readonly int[] _tiles;

    /// <summary>Alle Kacheln, je <see cref="TileField.Count"/> Werte.</summary>
    internal ReadOnlySpan<int> Tiles => _tiles;

    internal int TileCount => Sim.tileMap.Width * Sim.tileMap.Height;

    public WorldFeed(GameSimulation sim)
    {
        Sim = sim;
        _tiles = new int[TileCount * TileField.Count];
        Refresh();
        RefreshTiles();
    }

    // Abgerundet: so bleibt die Kachel dieselbe wie in der Simulation (WorldToGrid)
    internal static int Quantise(float world, int tileSize) => (int)MathF.Floor(world * STEPS_PER_TILE / tileSize);

    /// <summary>Alle Objekte der Welt neu ablesen.</summary>
    public void Refresh()
    {
        var map = Sim.tileMap;
        Entities.Clear();
        foreach (var u in Sim.units)
        {
            if (u.State == UnitState.Dead)
                continue;
            Entities.Add((UnitEntity(u, 0), u.OwnerId));
            if (u.IsShip)
                foreach (var p in u.Passengers)
                    Entities.Add((UnitEntity(p, u.NetId), p.OwnerId));
        }
        foreach (var b in map.Buildings)
            Entities.Add((BuildingEntity(b), b.OwnerId));
        for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
                if (map.GetTile(x, y) is { Animal: { } a } t && t.Food.IsWild())
                    Entities.Add((AnimalEntity(t, a), -1));
        for (int i = 0; i < map.Relics.Count; i++)
            if (map.Relics[i] is { OnGround: true } r)
                Entities.Add((new Entity(EntityKind.Relic, RELIC_BASE + i, new[] { r.X, r.Y }), -1));
    }

    private Entity UnitEntity(Unit u, int ship)
    {
        int size = Sim.tileMap.TileSize;
        var f = new int[UnitField.Count];
        f[UnitField.X] = Quantise(u.Position.X, size);
        f[UnitField.Y] = Quantise(u.Position.Y, size);
        f[UnitField.State] = (int)u.State;
        f[UnitField.Hp] = u.Health;
        f[UnitField.MaxHp] = u.MaxHealth;
        f[UnitField.Type] = (int)u.Type;
        f[UnitField.Owner] = u.OwnerId;
        f[UnitField.Ship] = ship;
        f[UnitField.Target] = TargetOf(u);
        f[UnitField.Carry] = u.CarryingResource is { } good ? u.CarryingAmount * 8 + (int)good + 1 : 0;
        var flags = UnitFlags.None;
        if (u.Deployed) flags |= UnitFlags.Deployed;
        if (u.Deploying) flags |= UnitFlags.Deploying;
        if (u.Relic != null) flags |= UnitFlags.HasRelic;
        if (u.RestTimer > 0f) flags |= UnitFlags.Resting;
        if (u.Job?.Phase == GatherPhase.Gathering) flags |= UnitFlags.Working;
        f[UnitField.Flags] = (int)flags;
        return new Entity(EntityKind.Unit, u.NetId, f);
    }

    /// <summary>Womit eine Einheit beschäftigt ist: die NetId ihres Ziels, eine Kachel als -(Nummer + 1), sonst 0.</summary>
    private int TargetOf(Unit u)
    {
        int id = u.UnitTarget?.NetId ?? u.AttackTarget?.NetId ?? u.PreyTarget?.NetId ?? u.HealTarget?.NetId
                 ?? u.ConvertTarget?.NetId ?? u.RepairTarget?.NetId ?? u.BuildSite?.NetId ?? 0;
        return id == 0 && u.Job is { } job ? -(job.Source.Y * Sim.tileMap.Width + job.Source.X + 1) : id;
    }

    private Entity BuildingEntity(Building b)
    {
        var f = new int[BuildingField.Count];
        f[BuildingField.Type] = (int)b.Core.BuildingType;
        f[BuildingField.Owner] = b.OwnerId;
        f[BuildingField.X] = b.X;
        f[BuildingField.Y] = b.Y;
        f[BuildingField.Size] = b.Width;
        f[BuildingField.Hp] = b.Health;
        f[BuildingField.MaxHp] = b.MaxHealth;
        f[BuildingField.Progress] = b.IsComplete ? 100 : Math.Min(99, (int)(b.Construction.Progress * 100));
        var flags = BuildingFlags.None;
        if (b.Repair != null) flags |= BuildingFlags.Repairing;
        if (Sim.tileMap.Relics.Any(r => r.Home == b)) flags |= BuildingFlags.HasRelic;
        f[BuildingField.Flags] = (int)flags;
        return new Entity(EntityKind.Building, b.NetId, f);
    }

    private static Entity AnimalEntity(Tile t, WildAnimal a)
    {
        var f = new int[AnimalField.Count];
        f[AnimalField.X] = t.X;
        f[AnimalField.Y] = t.Y;
        f[AnimalField.Hp] = a.Health;
        f[AnimalField.Food] = t.ResourceAmount;
        f[AnimalField.Kind] = (int)t.Food;
        f[AnimalField.Look] = a.Look;
        var flags = AnimalFlags.None;
        if (a.FacingLeft) flags |= AnimalFlags.FacingLeft;
        if (a.Slaughtered) flags |= AnimalFlags.Slaughtered;
        if (a.Fleeing) flags |= AnimalFlags.Fleeing;
        if (a.Engaged) flags |= AnimalFlags.Engaged;
        if (a.Strike > 0f) flags |= AnimalFlags.Striking;
        f[AnimalField.Flags] = (int)flags;
        return new Entity(EntityKind.Animal, a.NetId, f);
    }

    /// <summary>
    /// Alle Kacheln neu ablesen. Tiere und Gebäude hinterlassen darin keine Spur: Die Karte geht beim Start vollständig an jeden
    /// Spieler und verriete sonst, wo die anderen stehen.
    /// </summary>
    public void RefreshTiles()
    {
        var map = Sim.tileMap;
        for (int y = 0, i = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++, i += TileField.Count)
            {
                var t = map.GetTile(x, y);
                bool animal = t.Food.IsWild(), built = t.Building != null;
                _tiles[i + TileField.Type] = (int)t.Type;
                _tiles[i + TileField.Ground] = (int)t.GroundType;
                bool walkable = built ? t.Type != TileType.Water : t.Walkable;
                bool buildable = built ? t.Type != TileType.Water : t.Buildable;
                _tiles[i + TileField.Flags] = (walkable ? 1 : 0) | (buildable ? 2 : 0);
                _tiles[i + TileField.Resource] = !animal && t.ResourceType is { } good ? (int)good + 1 : 0;
                _tiles[i + TileField.Amount] = animal ? 0 : t.ResourceAmount;
                _tiles[i + TileField.Start] = animal ? 0 : t.ResourceStart;
                _tiles[i + TileField.Food] = animal ? 0 : (int)t.Food;
                _tiles[i + TileField.Road] = t.RoadLevel * 2 + (t.IsPath ? 1 : 0);
                _tiles[i + TileField.Farm] = t.Farm ? 1 + t.FarmCol + (t.FarmRow << 4) + (t.FarmSize << 8) : 0;
                _tiles[i + TileField.FarmFood] = t.FarmFood;
                _tiles[i + TileField.FarmRegrow] = t.Farm ? (int)MathF.Ceiling(t.FarmRegrow * REGROW_STEPS / TileMap.FARM_REGROW_SECONDS) : 0;
            }
    }
}

/// <summary>
/// Was ein einzelner Client von der Welt erfährt. Ein Spieler bekommt seine eigenen Objekte und die fremden auf Kacheln, die er gerade
/// sieht; ein Zuschauer (<see cref="SPECTATOR"/>) alles. Hier entsteht jede Nachricht über die Welt - was hier nicht durchkommt,
/// verlässt den Server nicht.
/// </summary>
public sealed class PlayerFeed
{
    public const int SPECTATOR = -1;

    private readonly WorldFeed _world;
    private readonly SnapshotEncoder _encoder;
    private int[] _private = Array.Empty<int>();

    public int Owner { get; }

    public PlayerFeed(WorldFeed world, int owner)
    {
        _world = world;
        Owner = owner;
        _encoder = new SnapshotEncoder(world.TileCount);
        _encoder.SetTiles(world.Tiles);
    }

    private TileMap Map => _world.Sim.tileMap;

    internal bool Sees(int x, int y) => Owner == SPECTATOR || Map.IsTileVisible(x, y, Owner);

    private bool SeesPoint(Vector2 world)
    {
        var c = Map.WorldToGrid(world);
        return Sees((int)c.X, (int)c.Y);
    }

    internal bool Sees(Entity e, int owner)
    {
        if (Owner == SPECTATOR || owner == Owner)
            return true;
        var f = e.Fields;
        switch (e.Kind)
        {
            case EntityKind.Unit:
                // Wer an Bord ist, sieht nur der eigene Spieler
                return f[UnitField.Ship] == 0 && Sees(f[UnitField.X] / WorldFeed.STEPS_PER_TILE, f[UnitField.Y] / WorldFeed.STEPS_PER_TILE);
            case EntityKind.Building:
                for (int x = 0; x < f[BuildingField.Size]; x++)
                    for (int y = 0; y < f[BuildingField.Size]; y++)
                        if (Sees(f[BuildingField.X] + x, f[BuildingField.Y] + y))
                            return true;
                return false;
            case EntityKind.Animal:
                return Sees(f[AnimalField.X], f[AnimalField.Y]);
            default:
                return Sees(f[RelicField.X], f[RelicField.Y]);
        }
    }

    /// <summary>Der Spielstart für diesen Client. Beim Wiederkommen mit den Kacheln, wie er sie zuletzt gesehen hat.</summary>
    public byte[] Start()
    {
        _encoder.ForgetEntities();
        _private = Array.Empty<int>();
        var sim = _world.Sim;
        var explored = new bool[_world.TileCount];
        for (int i = 0; i < explored.Length; i++)
            explored[i] = Owner == SPECTATOR || Map.IsTileExplored(i % Map.Width, i / Map.Width, Owner);
        return new GameStart(Owner, (int)sim._mapSize, (int)sim._mapStyle, Map.Width, Map.Height, Map.TileSize, sim._populationCap,
                             Map.Seasons.YearSeconds, sim.GameSeconds,
                             sim.players.Select(p => new StartPlayer(p.Name, p.Civilization, p.Team)).ToArray(), explored, _encoder.Tiles.ToArray()).Encode();
    }

    /// <summary>Der nächste Schnappschuss; <paramref name="tiles"/>: auch die sichtbaren Kacheln vergleichen.</summary>
    public byte[] Snapshot(uint tick, bool tiles)
    {
        var visible = new List<Entity>(_world.Entities.Count);
        var alive = new HashSet<int>(_world.Entities.Count);
        var shown = new HashSet<int>();
        foreach (var (e, owner) in _world.Entities)
        {
            alive.Add(e.NetId);
            if (!Sees(e, owner))
                continue;
            visible.Add(e);
            shown.Add(e.NetId);
        }
        if (Owner != SPECTATOR)
            for (int i = 0; i < visible.Count; i++)
                if (visible[i].Kind == EntityKind.Unit && visible[i].Fields[UnitField.Owner] != Owner)
                    visible[i] = Foreign(visible[i], shown);

        return _encoder.Encode(tick, _world.Sim.GameSeconds, visible,
                               e => !alive.Contains(e.NetId) && Sees(e, e.Kind switch
                               {
                                   EntityKind.Unit => e.Fields[UnitField.Owner],
                                   EntityKind.Building => e.Fields[BuildingField.Owner],
                                   _ => SPECTATOR - 1,
                               }),
                               tiles ? VisibleTiles() : Array.Empty<int>(), _world.Tiles);
    }

    private IEnumerable<int> VisibleTiles()
    {
        for (int y = 0; y < Map.Height; y++)
            for (int x = 0; x < Map.Width; x++)
                if (Sees(x, y))
                    yield return y * Map.Width + x;
    }

    /// <summary>Eine fremde Einheit ohne das, was man ihr nicht ansieht: ein Ziel im Nebel und wie viel sie genau trägt.</summary>
    private Entity Foreign(Entity e, HashSet<int> shown)
    {
        var f = (int[])e.Fields.Clone();
        int target = f[UnitField.Target];
        if (target > 0 ? !shown.Contains(target) : target < 0 && !Sees((-target - 1) % Map.Width, (-target - 1) / Map.Width))
            f[UnitField.Target] = 0;
        if (f[UnitField.Carry] != 0)
            f[UnitField.Carry] = 8 + f[UnitField.Carry] % 8;
        return e with { Fields = f };
    }

    /// <summary>
    /// Was nur diesen Spieler angeht, als Zahlenreihe (gelesen von <see cref="PrivateState.Read"/>), oder null: nichts Neues.
    /// Zuschauer haben nichts Eigenes.
    /// </summary>
    public byte[] Private()
    {
        if (Owner == SPECTATOR)
            return null;
        var now = PrivateState.Write(_world.Sim, Owner);
        var message = IntDelta.Encode(MessageType.PrivateState, _private, now);
        _private = now;
        return message;
    }

    /// <summary>Die Ereignisse, die dieser Client erfahren darf, oder null.</summary>
    public byte[] Events(IReadOnlyList<SimEvent> events)
    {
        var mine = events.Select(Translate).Where(e => e != null).ToList();
        return mine.Count == 0 ? null : NetEvent.Encode(mine);
    }

    private NetEvent Translate(SimEvent e)
    {
        int Q(float v) => WorldFeed.Quantise(v, Map.TileSize);
        switch (e)
        {
            case SimEvent.HudMessage m when (m.Owner == SimEvent.AnyOwner || m.Owner == Owner) && (m.At is not { } at || SeesPoint(at)):
                return new NetEvent((byte)NetEventKind.Message, Array.Empty<int>(), m.Text);
            case SimEvent.Sound s when SeesPoint(s.WorldPos):
                return new NetEvent((byte)NetEventKind.Sound, new[] { Q(s.WorldPos.X), Q(s.WorldPos.Y) }, s.Name);
            case SimEvent.DamageTaken d when d.Owner == Owner:
                return new NetEvent((byte)NetEventKind.DamageTaken, new[] { Q(d.WorldPos.X), Q(d.WorldPos.Y), d.ByAnimal ? 1 : 0 });
            case SimEvent.BuildingDestroyed { Building: var b } when b.OwnerId == Owner || Enumerable.Range(0, b.Width * b.Height).Any(i => Sees(b.X + i % b.Width, b.Y + i / b.Width)):
                return new NetEvent((byte)NetEventKind.BuildingDestroyed, new[] { b.NetId, (int)b.Core.BuildingType, b.OwnerId, b.X, b.Y, b.Width });
            case SimEvent.UnitRemoved { Unit: var u } when u.OwnerId == Owner || SeesPoint(u.Position):
                return new NetEvent((byte)NetEventKind.UnitDied, new[] { u.NetId, (int)u.Type, u.OwnerId, Q(u.Position.X), Q(u.Position.Y) });
            case SimEvent.UnitConverted { Unit: var u } when u.OwnerId == Owner || SeesPoint(u.Position):
                return new NetEvent((byte)NetEventKind.UnitConverted, new[] { u.NetId, u.OwnerId });
            case SimEvent.UnitBoarded { Unit: var u, Ship: var ship } when u.OwnerId == Owner || Owner == SPECTATOR:
                return new NetEvent((byte)NetEventKind.UnitBoarded, new[] { u.NetId, ship.NetId });
            case SimEvent.Projectile p when SeesPoint(p.From) || SeesPoint(p.To):
                return new NetEvent((byte)NetEventKind.Projectile, new[] { Q(p.From.X), Q(p.From.Y), Q(p.To.X), Q(p.To.Y), (int)(p.Flight * 1000), p.Fletched ? 1 : 0, p.Stone });
            case SimEvent.PredatorFell p when Sees(p.X, p.Y):
                return new NetEvent((byte)NetEventKind.PredatorFell, new[] { (int)p.Kind, p.X, p.Y, p.Animal.Look, p.Animal.FacingLeft ? 1 : 0 });
            case SimEvent.BuildingPlaced p when p.Owner == Owner:
                return new NetEvent((byte)NetEventKind.BuildingPlaced, new[] { (int)p.Type });
            default:
                return null;   // geht ihn nichts an (GameOver hat eine eigene Nachricht)
        }
    }
}

/// <summary>Arten von <see cref="NetEvent"/> und ihre Zahlen (Positionen in 1/16 Kachel, Gebäude und Tiere in Kacheln).</summary>
public enum NetEventKind : byte
{
    /// <summary>Text</summary>
    Message = 1,
    /// <summary>x, y; Text = Klang</summary>
    Sound = 2,
    /// <summary>x, y, durch ein Tier</summary>
    DamageTaken = 3,
    /// <summary>NetId, Art, Besitzer, x, y, Größe</summary>
    BuildingDestroyed = 4,
    /// <summary>NetId, Art, Besitzer, x, y</summary>
    UnitDied = 5,
    /// <summary>NetId, neuer Besitzer</summary>
    UnitConverted = 6,
    /// <summary>NetId, NetId des Schiffs</summary>
    UnitBoarded = 7,
    /// <summary>von x, y, nach x, y, Flugzeit in ms, befiedert, Stein</summary>
    Projectile = 8,
    /// <summary>Art, x, y, Aussehen, schaut nach links</summary>
    PredatorFell = 9,
    /// <summary>Art</summary>
    BuildingPlaced = 10,
}
