using System.IO.Compression;

namespace AgeOfEvolutions.Net;

/// <summary><paramref name="Team"/>: Wer dieselbe Nummer hat, ist verbündet.</summary>
public sealed record StartPlayer(string Name, string Civilization, int Team);

/// <summary>
/// Was ein Client zum Beginn eines Spiels bekommt (auch beim Wiederkommen und Zuschauen): wer er ist und die ganze Karte,
/// so wie er sie kennt. <paramref name="Owner"/> -1: Zuschauer. <paramref name="Tiles"/>: je Kachel <see cref="TileField.Count"/> Werte.
/// </summary>
public sealed record GameStart(int Owner, int MapSize, int MapStyle, int Width, int Height, int TileSize, int PopulationCap,
                               double YearSeconds, double GameSeconds, StartPlayer[] Players, bool[] Explored, int[] Tiles)
{
    // Mehr Kacheln hat keine Karte: Schutz vor einer Nachricht, die ausgepackt riesig wird
    private const int MAX_TILES = 512 * 512;

    public byte[] Encode()
    {
        var w = new PacketWriter();
        w.Int(Owner);
        w.Int(MapSize);
        w.Int(MapStyle);
        w.UInt((uint)Width);
        w.UInt((uint)Height);
        w.UInt((uint)TileSize);
        w.UInt((uint)PopulationCap);
        w.Long(BitConverter.DoubleToInt64Bits(YearSeconds));
        w.Long(BitConverter.DoubleToInt64Bits(GameSeconds));
        w.UInt((uint)Players.Length);
        foreach (var p in Players)
        {
            w.Text(p.Name);
            w.Text(p.Civilization);
            w.Int(p.Team);
        }
        for (int i = 0; i < Explored.Length; i += 8)
        {
            int bits = 0;
            for (int b = 0; b < 8 && i + b < Explored.Length; b++)
                if (Explored[i + b])
                    bits |= 1 << b;
            w.Byte((byte)bits);
        }
        // Feld für Feld über alle Kacheln: Gleiches liegt beieinander und packt sich gut
        for (int f = 0; f < TileField.Count; f++)
            for (int i = f, previous = 0; i < Tiles.Length; previous = Tiles[i], i += TileField.Count)
                w.Int(Tiles[i] - previous);

        using var packed = new MemoryStream();
        packed.WriteByte((byte)MessageType.GameStart);
        using (var brotli = new BrotliStream(packed, CompressionLevel.Optimal, leaveOpen: true))
            brotli.Write(w.ToArray());
        return packed.ToArray();
    }

    public static GameStart Decode(ReadOnlySpan<byte> message)
    {
        if (message.Length < 2 || message[0] != (byte)MessageType.GameStart)
            throw new ProtocolException("kein Spielstart");
        const int limit = MAX_TILES * TileField.Count * 5;
        var unpacked = new MemoryStream();
        try
        {
            using var brotli = new BrotliStream(new MemoryStream(message[1..].ToArray()), CompressionMode.Decompress);
            var buffer = new byte[64 * 1024];
            for (int n; (n = brotli.Read(buffer)) > 0;)
            {
                if (unpacked.Length + n > limit)
                    throw new ProtocolException("Spielstart zu groß");
                unpacked.Write(buffer, 0, n);
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException)   // je nachdem, wo die Daten kaputt sind
        {
            throw new ProtocolException("Spielstart ist nicht lesbar");
        }

        var r = new PacketReader(unpacked.GetBuffer().AsSpan(0, (int)unpacked.Length));
        int owner = r.Int(), size = r.Int(), style = r.Int();
        uint width = r.UInt(), height = r.UInt(), tileSize = r.UInt(), cap = r.UInt();
        if (width == 0 || height == 0 || (ulong)width * height > MAX_TILES)
            throw new ProtocolException("ungültige Kartengröße");
        double year = BitConverter.Int64BitsToDouble(r.Long()), seconds = BitConverter.Int64BitsToDouble(r.Long());
        var players = new StartPlayer[r.Count()];
        for (int i = 0; i < players.Length; i++)
            players[i] = new StartPlayer(r.Text(), r.Text(), r.Int());
        var explored = new bool[width * height];
        for (int i = 0; i < explored.Length; i += 8)
        {
            byte bits = r.Byte();
            for (int b = 0; b < 8 && i + b < explored.Length; b++)
                explored[i + b] = (bits >> b & 1) != 0;
        }
        var tiles = new int[explored.Length * TileField.Count];
        for (int f = 0; f < TileField.Count; f++)
            for (int i = f, previous = 0; i < tiles.Length; i += TileField.Count)
                tiles[i] = previous += r.Int();
        r.End();
        return new GameStart(owner, size, style, (int)width, (int)height, (int)tileSize, (int)cap, year, seconds, players, explored, tiles);
    }
}
