using System.Buffers.Binary;
using System.Text;

namespace AgeOfEvolutions.Net;

/// <summary>Schreibt eine Nachricht. Zahlen haben wechselnde Länge: kleine kosten ein Byte.</summary>
public sealed class PacketWriter
{
    private byte[] _data = new byte[256];

    public int Length { get; private set; }

    public PacketWriter() { }
    public PacketWriter(MessageType type) => Byte((byte)type);

    private Span<byte> Next(int count)
    {
        if (Length + count > _data.Length)
            Array.Resize(ref _data, Math.Max(_data.Length * 2, Length + count));
        var span = _data.AsSpan(Length, count);
        Length += count;
        return span;
    }

    public void Byte(byte value) => Next(1)[0] = value;
    public void Bool(bool value) => Byte(value ? (byte)1 : (byte)0);

    /// <summary>Eine Zahl ab 0.</summary>
    public void UInt(uint value)
    {
        while (value >= 0x80)
        {
            Byte((byte)(value | 0x80));
            value >>= 7;
        }
        Byte((byte)value);
    }

    /// <summary>Eine Zahl mit Vorzeichen; nahe 0 kurz.</summary>
    public void Int(int value) => UInt((uint)((value << 1) ^ (value >> 31)));

    public void Long(long value) => BinaryPrimitives.WriteInt64LittleEndian(Next(8), value);

    public void Bytes(ReadOnlySpan<byte> value)
    {
        UInt((uint)value.Length);
        value.CopyTo(Next(value.Length));
    }

    public void Text(string value) => Bytes(Encoding.UTF8.GetBytes(value));

    public void Ints(ReadOnlySpan<int> values)
    {
        UInt((uint)values.Length);
        foreach (int v in values)
            Int(v);
    }

    /// <summary>Hängt die Bytes eines anderen Schreibers an, ohne Länge davor.</summary>
    public void Raw(PacketWriter part) => part._data.AsSpan(0, part.Length).CopyTo(Next(part.Length));

    public byte[] ToArray() => _data.AsSpan(0, Length).ToArray();
}

/// <summary>Liest eine Nachricht. Traut ihr nicht: Jede Länge wird gegen den Rest geprüft, sonst <see cref="ProtocolException"/>.</summary>
public ref struct PacketReader(ReadOnlySpan<byte> data)
{
    private ReadOnlySpan<byte> _rest = data;

    public readonly int Remaining => _rest.Length;

    private ReadOnlySpan<byte> Take(int count)
    {
        if (count < 0 || count > _rest.Length)
            throw new ProtocolException("Nachricht zu kurz");
        var part = _rest[..count];
        _rest = _rest[count..];
        return part;
    }

    public byte Byte() => Take(1)[0];
    public bool Bool() => Byte() != 0;

    public uint UInt()
    {
        uint value = 0;
        for (int shift = 0; shift < 35; shift += 7)
        {
            byte b = Byte();
            value |= (uint)(b & 0x7F) << shift;
            if (b < 0x80)
                return value;
        }
        throw new ProtocolException("Zahl zu lang");
    }

    public int Int()
    {
        uint v = UInt();
        return (int)(v >> 1) ^ -(int)(v & 1);
    }

    public long Long() => BinaryPrimitives.ReadInt64LittleEndian(Take(8));

    /// <summary>Eine Anzahl von Einträgen, die je mindestens ein Byte brauchen.</summary>
    public int Count()
    {
        uint n = UInt();
        if (n > (uint)_rest.Length)
            throw new ProtocolException("Anzahl größer als die Nachricht");
        return (int)n;
    }

    public ReadOnlySpan<byte> Bytes() => Take(Count());
    public string Text() => Encoding.UTF8.GetString(Bytes());

    public int[] Ints()
    {
        var values = new int[Count()];
        for (int i = 0; i < values.Length; i++)
            values[i] = Int();
        return values;
    }

    /// <summary>Die Nachricht muss hier zu Ende sein.</summary>
    public readonly void End()
    {
        if (_rest.Length != 0)
            throw new ProtocolException($"{_rest.Length} Bytes zu viel");
    }
}
