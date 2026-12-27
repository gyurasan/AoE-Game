using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace AgeOfEvolutions.Net;

/// <summary>
/// Die Anmeldung des Admins auf einer Weboberfläche: ein Passwort, danach ein zufälliger Schlüssel als Cookie. Ohne
/// Passwort gibt es keinen Admin. Die Schlüssel liegen nur im Speicher, ein Neustart meldet alle ab.
/// </summary>
public sealed class AdminAccess(string password)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(12);

    // Bremst Durchprobieren für alle zusammen: Hinter einem Proxy käme jeder von derselben Adresse
    private readonly RateLimit _attempts = new(0.5, 10);
    private readonly ConcurrentDictionary<string, DateTime> _keys = new();

    public bool IsEnabled => password.Length > 0;

    public enum Result { Ok, Wrong, TooMany }

    /// <summary>Prüft nur das Passwort, ohne einen Schlüssel auszugeben (Anmeldung aus dem Spiel).</summary>
    public Result Check(string? given)
    {
        lock (_attempts)
            if (!_attempts.Allow())
                return Result.TooMany;
        return IsEnabled && SamePassword(password, given) ? Result.Ok : Result.Wrong;
    }

    public Result Login(string? given, out string key)
    {
        key = "";
        if (Check(given) is not Result.Ok and var refused)
            return refused;
        foreach (var (old, until) in _keys)
            if (until < DateTime.UtcNow)
                _keys.TryRemove(old, out _);
        key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _keys[key] = DateTime.UtcNow + Lifetime;
        return Result.Ok;
    }

    public void Logout(string? key)
    {
        if (key != null)
            _keys.TryRemove(key, out _);
    }

    public bool Knows(string? key) => key != null && _keys.TryGetValue(key, out var until) && until >= DateTime.UtcNow;

    /// <summary>Vergleicht in gleichbleibender Zeit, damit die Dauer nichts verrät.</summary>
    public static bool SamePassword(string expected, string? given)
        => CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(expected)), SHA256.HashData(Encoding.UTF8.GetBytes(given ?? "")));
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