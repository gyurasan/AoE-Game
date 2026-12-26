using System.Numerics;

namespace AgeOfEvolutions.Net;

/// <summary>Was ein Objekt der Welt ist; bestimmt die Bedeutung seiner Felder.</summary>
public enum EntityKind : byte { Unit, Building, Animal, Relic }

/// <summary>Felder einer Einheit. Oft geänderte zuerst: Die ersten sieben kosten im Delta nur ein Maskenbyte.</summary>
public static class UnitField
{
    public const int X = 0, Y = 1, State = 2, Hp = 3, Target = 4, Flags = 5, Carry = 6, Type = 7, Owner = 8, MaxHp = 9, Ship = 10, Count = 11;
}

public static class BuildingField
{
    /// <summary>Progress: Baufortschritt in Prozent, 100 = fertig.</summary>
    public const int Hp = 0, Progress = 1, Flags = 2, Owner = 3, MaxHp = 4, Type = 5, X = 6, Y = 7, Size = 8, Count = 9;
}

public static class AnimalField
{
    public const int X = 0, Y = 1, Flags = 2, Hp = 3, Food = 4, Kind = 5, Look = 6, Count = 7;
}

public static class RelicField
{
    public const int X = 0, Y = 1, Count = 2;
}

/// <summary>Bits von <see cref="UnitField.Flags"/>.</summary>
[Flags]
public enum UnitFlags { None = 0, Deployed = 1, Deploying = 2, HasRelic = 4, Resting = 8, Working = 16 }

[Flags]
public enum BuildingFlags { None = 0, Repairing = 1, HasRelic = 2 }

[Flags]
public enum AnimalFlags { None = 0, FacingLeft = 1, Slaughtered = 2, Fleeing = 4, Engaged = 8, Striking = 16 }

/// <summary>Ein sichtbares Objekt: seine Nummer und seine Felder als ganze Zahlen (Positionen in 1/16 Kachel).</summary>
public sealed record Entity(EntityKind Kind, int NetId, int[] Fields)
{
    public static int FieldCount(EntityKind kind) => kind switch
    {
        EntityKind.Unit => UnitField.Count,
        EntityKind.Building => BuildingField.Count,
        EntityKind.Animal => AnimalField.Count,
        EntityKind.Relic => RelicField.Count,
        _ => throw new ProtocolException($"unbekannte Objektart {(int)kind}"),
    };
}

/// <summary>Kachelfelder. Tiere und Gebäude stehen nicht darin, sie sind eigene Objekte.</summary>
public static class TileField
{
    public const int Amount = 0, FarmFood = 1, FarmRegrow = 2, Road = 3, Resource = 4, Start = 5, Food = 6, Type = 7, Flags = 8, Farm = 9, Ground = 10, Count = 11;
}

/// <summary>Was seit dem letzten Schnappschuss dieses Clients anders ist.</summary>
public sealed record SnapshotInfo(uint Tick, double GameSeconds, IReadOnlyList<int> Gone, IReadOnlyList<int> Hidden, IReadOnlyList<int> ChangedTiles);

/// <summary>
/// Die Seite des Servers: merkt sich, was dieser Client zuletzt bekommen hat, und schreibt nur den Unterschied.
/// Das geht ohne Bestätigungen, weil die Verbindung nichts verliert und die Reihenfolge hält. Bekommt ein langsamer Client einen
/// Schnappschuss nicht, wird für ihn auch keiner geschrieben - der nächste enthält dann beides.
/// </summary>
public sealed class SnapshotEncoder(int tileCount)
{
    private Dictionary<int, Entity> _last = new();
    private readonly int[] _tiles = new int[tileCount * TileField.Count];

    /// <summary>Die Kacheln, wie der Client sie kennt.</summary>
    public ReadOnlySpan<int> Tiles => _tiles;

    public void SetTiles(ReadOnlySpan<int> tiles) => tiles.CopyTo(_tiles);

    /// <summary>Der Client fängt neu an (Wiederverbinden): Er kennt kein Objekt mehr, die Kacheln schon.</summary>
    public void ForgetEntities() => _last = new();

    /// <summary>
    /// <paramref name="visible"/>: alles, was der Client gerade sehen darf. <paramref name="destroyed"/> sagt für ein
    /// verschwundenes Objekt, ob der Spieler gesehen hat, dass es nicht mehr da ist - sonst liegt es nur im Nebel.
    /// <paramref name="visibleTiles"/>: Nummern sichtbarer Kacheln, aufsteigend; <paramref name="tiles"/> der Stand aller.
    /// </summary>
    public byte[] Encode(uint tick, double gameSeconds, List<Entity> visible, Func<Entity, bool> destroyed,
                         IEnumerable<int> visibleTiles, ReadOnlySpan<int> tiles)
    {
        var w = new PacketWriter(MessageType.Snapshot);
        w.UInt(tick);
        w.UInt((uint)Math.Round(gameSeconds * 1000));

        visible.Sort((a, b) => a.NetId.CompareTo(b.NetId));
        var now = new Dictionary<int, Entity>(visible.Count);
        foreach (var e in visible)
            now[e.NetId] = e;

        var missing = _last.Values.Where(e => !now.ContainsKey(e.NetId)).OrderBy(e => e.NetId).ToList();
        w.UInt((uint)missing.Count);
        int previous = 0;
        foreach (var e in missing)
        {
            w.UInt((uint)(e.NetId - previous) << 1 | (destroyed(e) ? 1u : 0u));
            previous = e.NetId;
        }

        var body = new PacketWriter();
        uint count = 0;
        previous = 0;
        foreach (var e in visible)
        {
            _last.TryGetValue(e.NetId, out var old);
            if (old != null && old.Kind == e.Kind)
            {
                uint mask = Mask(old.Fields, e.Fields);
                if (mask == 0)
                    continue;
                body.UInt((uint)(e.NetId - previous) << 1);
                Changes(body, mask, old.Fields, e.Fields);
            }
            else
            {
                body.UInt((uint)(e.NetId - previous) << 1 | 1);
                body.Byte((byte)e.Kind);
                foreach (int f in e.Fields)
                    body.Int(f);
            }
            previous = e.NetId;
            count++;
        }
        w.UInt(count);
        w.Raw(body);
        _last = now;

        body = new PacketWriter();
        count = 0;
        previous = 0;
        foreach (int t in visibleTiles)
        {
            var known = _tiles.AsSpan(t * TileField.Count, TileField.Count);
            var real = tiles.Slice(t * TileField.Count, TileField.Count);
            if (known.SequenceEqual(real))
                continue;
            body.UInt((uint)(t - previous));
            Changes(body, Mask(known, real), known, real);
            real.CopyTo(known);
            previous = t;
            count++;
        }
        w.UInt(count);
        w.Raw(body);
        return w.ToArray();
    }

    private static uint Mask(ReadOnlySpan<int> old, ReadOnlySpan<int> now)
    {
        uint mask = 0;
        for (int i = 0; i < now.Length; i++)
            if (old[i] != now[i])
                mask |= 1u << i;
        return mask;
    }

    private static void Changes(PacketWriter w, uint mask, ReadOnlySpan<int> old, ReadOnlySpan<int> now)
    {
        w.UInt(mask);
        for (uint rest = mask; rest != 0; rest &= rest - 1)
        {
            int i = BitOperations.TrailingZeroCount(rest);
            w.Int(now[i] - old[i]);
        }
    }
}

/// <summary>Die Seite des Clients: der Stand der Welt, wie der Server ihn zuletzt gemeldet hat.</summary>
public sealed class SnapshotDecoder(int[] tiles)
{
    private readonly Dictionary<int, Entity> _entities = new();

    public IReadOnlyDictionary<int, Entity> Entities => _entities;

    /// <summary>Je Kachel <see cref="TileField.Count"/> Werte.</summary>
    public int[] Tiles { get; } = tiles;

    /// <summary>Die Spielzeit eines Schnappschusses in Sekunden, ohne ihn anzuwenden.</summary>
    public static double TimeOf(ReadOnlySpan<byte> message)
    {
        var r = new PacketReader(message);
        r.Byte();
        r.UInt();
        return r.UInt() / 1000.0;
    }

    public SnapshotInfo Apply(ReadOnlySpan<byte> message)
    {
        var r = new PacketReader(message);
        if (r.Byte() != (byte)MessageType.Snapshot)
            throw new ProtocolException("kein Schnappschuss");
        uint tick = r.UInt();
        double seconds = r.UInt() / 1000.0;

        var gone = new List<int>();
        var hidden = new List<int>();
        int id = 0;
        for (int n = r.Count(); n > 0; n--)
        {
            uint head = r.UInt();
            id += (int)(head >> 1);
            if (!_entities.Remove(id))
                throw new ProtocolException($"Objekt {id} war nicht da");
            ((head & 1) != 0 ? gone : hidden).Add(id);
        }

        id = 0;
        for (int n = r.Count(); n > 0; n--)
        {
            uint head = r.UInt();
            id += (int)(head >> 1);
            if ((head & 1) != 0)
            {
                var kind = (EntityKind)r.Byte();
                var fields = new int[Entity.FieldCount(kind)];
                for (int i = 0; i < fields.Length; i++)
                    fields[i] = r.Int();
                _entities[id] = new Entity(kind, id, fields);
            }
            else if (_entities.TryGetValue(id, out var old))
            {
                var fields = (int[])old.Fields.Clone();
                Changes(ref r, fields);
                _entities[id] = old with { Fields = fields };
            }
            else
                throw new ProtocolException($"Änderung an unbekanntem Objekt {id}");
        }

        var changed = new List<int>();
        int tile = 0;
        for (int n = r.Count(); n > 0; n--)
        {
            tile += (int)r.UInt();
            if (tile < 0 || tile >= Tiles.Length / TileField.Count)
                throw new ProtocolException($"Kachel {tile} gibt es nicht");
            Changes(ref r, Tiles.AsSpan(tile * TileField.Count, TileField.Count));
            changed.Add(tile);
        }
        r.End();
        return new SnapshotInfo(tick, seconds, gone, hidden, changed);
    }

    private static void Changes(ref PacketReader r, Span<int> fields)
    {
        for (uint rest = r.UInt(); rest != 0; rest &= rest - 1)
        {
            int i = BitOperations.TrailingZeroCount(rest);
            if (i >= fields.Length)
                throw new ProtocolException($"Feld {i} gibt es nicht");
            fields[i] += r.Int();
        }
    }
}

/// <summary>Eine Zahlenreihe, die als Unterschied zur vorigen verschickt wird (private Spielerdaten).</summary>
public static class IntDelta
{
    /// <summary>null: nichts hat sich geändert.</summary>
    public static byte[]? Encode(MessageType type, int[] old, int[] now)
    {
        if (old.AsSpan().SequenceEqual(now))
            return null;
        var w = new PacketWriter(type);
        w.UInt((uint)now.Length);
        int previous = 0;
        for (int i = 0; i < now.Length; i++)
        {
            int before = i < old.Length ? old[i] : 0;
            if (now[i] == before)
                continue;
            w.UInt((uint)(i - previous));
            w.Int(now[i] - before);
            previous = i;
        }
        return w.ToArray();
    }

    public static int[] Decode(MessageType type, int[] old, ReadOnlySpan<byte> message)
    {
        var r = new PacketReader(message);
        if (r.Byte() != (byte)type)
            throw new ProtocolException("falsche Nachricht");
        uint length = r.UInt();
        if (length > Protocol.MAX_SERVER_MESSAGE / sizeof(int))
            throw new ProtocolException("Zahlenreihe zu lang");
        var now = new int[length];
        old.AsSpan(0, Math.Min(old.Length, now.Length)).CopyTo(now);
        for (uint i = 0; r.Remaining > 0;)
        {
            i += r.UInt();
            if (i >= length)
                throw new ProtocolException("Stelle außerhalb der Zahlenreihe");
            now[i] += r.Int();
        }
        return now;
    }
}

/// <summary>Etwas ist geschehen, das man hört oder sieht; die Bedeutung der Zahlen hängt an der Art (siehe NetEvents im Spiel).</summary>
public sealed record NetEvent(byte Kind, int[] Values, string? Text = null)
{
    public static byte[] Encode(IReadOnlyCollection<NetEvent> events)
    {
        var w = new PacketWriter(MessageType.Events);
        w.UInt((uint)events.Count);
        foreach (var e in events)
        {
            w.Byte(e.Kind);
            w.Ints(e.Values);
            w.Text(e.Text ?? "");
        }
        return w.ToArray();
    }

    public static NetEvent[] Decode(ReadOnlySpan<byte> message)
    {
        var r = new PacketReader(message);
        if (r.Byte() != (byte)MessageType.Events)
            throw new ProtocolException("keine Ereignisse");
        var events = new NetEvent[r.Count()];
        for (int i = 0; i < events.Length; i++)
        {
            byte kind = r.Byte();
            var values = r.Ints();
            string text = r.Text();
            events[i] = new NetEvent(kind, values, text.Length == 0 ? null : text);
        }
        r.End();
        return events;
    }
}
