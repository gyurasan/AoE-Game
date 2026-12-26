using System;

namespace AgeOfEvolutions.Core.Online;

/// <summary>
/// Steuert die Wiedergabe von Server-Schnappschüssen mit kleinem Rückstand.
/// </summary>
public sealed class PlaybackClock
{
    /// <summary>
    /// Gewünschter Rückstand der Wiedergabe in Sekunden.
    /// </summary>
    public const double DELAY = 0.6;

    /// <summary>
    /// Maximal zulässige Verzögerung in Sekunden.
    /// </summary>
    public const double MAX_LAG = 3;

    private bool _received;

    /// <summary>
    /// Spielzeit, die gerade gezeigt wird, in Sekunden.
    /// </summary>
    public double Now { get; private set; }

    /// <summary>
    /// Spielzeit des neuesten empfangenen Schnappschusses in Sekunden.
    /// </summary>
    public double Latest { get; private set; }

    /// <summary>
    /// Ob die Wiedergabe läuft.
    /// </summary>
    public bool Running { get; private set; }

    /// <summary>
    /// Nimmt einen empfangenen Schnappschuss entgegen.
    /// </summary>
    /// <param name="time">Spielzeit des Schnappschusses in Sekunden.</param>
    public void Receive(double time)
    {
        if (!_received)
        {
            Now = time;
            Latest = time;
            _received = true;
            return;
        }

        Latest = Math.Max(Latest, time);
    }

    /// <summary>
    /// Bewegt die Wiedergabe um die angegebene Zeit weiter.
    /// </summary>
    /// <param name="dt">Verstrichene Zeit in Sekunden.</param>
    public void Advance(double dt)
    {
        if (!_received)
        {
            return;
        }

        if (!Running)
        {
            if (Latest - Now < DELAY)
            {
                return;
            }

            Running = true;
        }

        double lag = Latest - Now;
        if (lag > MAX_LAG)
        {
            Now = Latest - DELAY;
            return;
        }

        double rate = 1 + Math.Clamp((lag - DELAY) * 0.5, -0.1, 0.5);
        Now = Math.Min(Latest, Now + dt * rate);
    }
}
