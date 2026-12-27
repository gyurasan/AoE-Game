using System.Diagnostics;
using System.Security.Cryptography;
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Server;

/// <summary>Ein Mensch am Server. Bricht seine Verbindung ab, während er mitspielt, bleibt die Sitzung bestehen: Mit
/// <see cref="Key"/> kommt er mit einer neuen Verbindung auf seinen Platz zurück.</summary>
public sealed class Session(string name, IConnection connection)
{
    public string Key { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    public string Name { get; } = name;

    /// <summary>Das Konto, wenn er über den Eingang im Internet kommt, sonst null.</summary>
    public string? Account { get; init; }

    /// <summary>Die jetzige Verbindung; null: getrennt.</summary>
    public IConnection? Connection { get; set; } = connection;

    public bool IsConnected => Connection is { IsOpen: true };

    public Room? Room { get; set; }
    /// <summary>Der Platz im Raum, null: Zuschauer.</summary>
    public int? Slot { get; set; }
    public bool IsReady { get; set; }

    /// <summary>Hat sich mit dem Admin-Passwort angemeldet: darf bei jedem Spiel zusehen, sonst nichts.</summary>
    public bool IsAdmin { get; set; }

    private int _pingMs;
    public int PingMs => Volatile.Read(ref _pingMs);

    public void Send(byte[] message) => Connection?.Send(message);
    public void Send<T>(MessageType type, T message) => Send(Json.Write(type, message));

    public void SendPing()
    {
        var w = new PacketWriter(MessageType.Ping);
        w.Long(Stopwatch.GetTimestamp());
        Send(w.ToArray());
    }

    public void ReceivePong(ReadOnlySpan<byte> message)
    {
        var r = new PacketReader(message[1..]);
        long sent = r.Long();
        r.End();
        double ms = Stopwatch.GetElapsedTime(sent).TotalMilliseconds;
        if (ms is >= 0 and < 60_000)   // sonst hat der Client die Zahl erfunden
            Volatile.Write(ref _pingMs, (int)Math.Round(ms));
    }
}

/// <summary>Ein Eimer mit Marken: <paramref name="perSecond"/> kommen je Sekunde nach, jede Nachricht nimmt eine.</summary>
public sealed class RateLimit(double perSecond, double burst)
{
    private readonly double _burst = burst;
    private double _tokens = burst;
    private long _last = Stopwatch.GetTimestamp();

    public bool Allow()
    {
        long now = Stopwatch.GetTimestamp();
        _tokens = Math.Min(_burst, _tokens + Stopwatch.GetElapsedTime(_last, now).TotalSeconds * perSecond);
        _last = now;
        if (_tokens < 1)
            return false;
        _tokens--;
        return true;
    }
}
