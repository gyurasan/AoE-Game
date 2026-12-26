using System;
using System.Collections.Generic;
using System.Linq;

namespace AgeOfEvolutions.Core.Online;

/// <summary>
/// Steuert die Wiedergabe von Server-Schnappschüssen mit kleinem Rückstand. Er ist nötig, damit Bewegungen nicht stocken, wenn einer
/// etwas später kommt. Beim Zuschauen ist er fest, beim Mitspielen (<see cref="ForPlayer"/>) so klein, wie die Verbindung es zulässt.
/// </summary>
public sealed class PlaybackClock
{
    /// <summary>Rückstand beim Zuschauen in Sekunden.</summary>
    public const double DELAY = 0.6;

    /// <summary>Der größte Rückstand beim Mitspielen: Bei schlechter Verbindung stockt es lieber einmal, als dass jeder Befehl träge wird.</summary>
    public const double MAX_PLAYER_DELAY = 0.3;

    /// <summary>Weiter zurück wird nicht aufgeholt, sondern gesprungen.</summary>
    public const double MAX_LAG = 3;

    private const double WINDOW = 3;   // so lange zählt eine verspätete Ankunft

    private readonly bool _adapts;
    private readonly Queue<(double At, double Time)> _arrivals = new();
    private double _wall;
    private bool _received;

    public PlaybackClock() { }

    private PlaybackClock(bool adapts) => (_adapts, Delay) = (adapts, 0.1);

    /// <summary>Eine Uhr, die sich nach der Verbindung richtet.</summary>
    public static PlaybackClock ForPlayer() => new(adapts: true);

    /// <summary>Der angestrebte Rückstand in Sekunden.</summary>
    public double Delay { get; private set; } = DELAY;

    /// <summary>Spielzeit, die gerade gezeigt wird, in Sekunden.</summary>
    public double Now { get; private set; }

    /// <summary>Spielzeit des neuesten empfangenen Schnappschusses in Sekunden.</summary>
    public double Latest { get; private set; }

    /// <summary>Ob die Wiedergabe läuft.</summary>
    public bool Running { get; private set; }

    /// <summary>Nimmt einen empfangenen Schnappschuss entgegen.</summary>
    /// <param name="time">Spielzeit des Schnappschusses in Sekunden.</param>
    public void Receive(double time)
    {
        if (!_received)
            Now = Latest = time;
        _received = true;
        Latest = Math.Max(Latest, time);
        if (_adapts)
            Measure(time);
    }

    /// <summary>Der nötige Rückstand: ein Abstand zwischen zwei Schnappschüssen und so viel, wie der späteste dem pünktlichsten nachkam.</summary>
    private void Measure(double time)
    {
        _arrivals.Enqueue((_wall, time));
        while (_wall - _arrivals.Peek().At > WINDOW)
            _arrivals.Dequeue();
        if (_arrivals.Count < 2)
            return;
        double gap = (time - _arrivals.Peek().Time) / (_arrivals.Count - 1);
        double late = _arrivals.Max(a => a.At - a.Time) - _arrivals.Min(a => a.At - a.Time);
        Delay = Math.Min(gap + late, MAX_PLAYER_DELAY);
    }

    /// <summary>Bewegt die Wiedergabe um die angegebene Zeit weiter.</summary>
    /// <param name="dt">Verstrichene Zeit in Sekunden.</param>
    public void Advance(double dt)
    {
        _wall += dt;
        if (!_received)
            return;

        double lag = Latest - Now;
        if (!Running)
        {
            if (lag < Delay)
                return;
            Running = true;
        }
        if (lag > MAX_LAG)
        {
            Now = Latest - Delay;
            return;
        }

        double rate = 1 + Math.Clamp((lag - Delay) * 0.5, -0.1, 0.5);
        Now = Math.Min(Latest, Now + dt * rate);
    }
}
