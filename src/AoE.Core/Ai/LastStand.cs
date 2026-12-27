namespace AoE.Core.Ai;

/// <summary>
/// Regeln für die Endlage ohne Holz und Gold: große Welle nach Wartezeit,
/// kleine Welle danach, Abbruch nur bei zu schwacher Truppe.
/// </summary>
public sealed class LastStand
{
    /// <summary>Soldaten für den großen Angriff.</summary>
    public const int BigWave = 40;

    /// <summary>Soldaten, die nach langem Warten genügen.</summary>
    public const int SmallWave = 28;

    /// <summary>So groß darf die Armee werden.</summary>
    public const int Army = 70;

    /// <summary>So viele Schiffe gehen vor neuen Soldaten, sobald eine Heimwache steht.</summary>
    public const int ShipsFirst = 5;

    /// <summary>Die Heimwache, die auch beim Sparen auf Schiffe ausgebildet wird.</summary>
    public const int Guard = 12;

    /// <summary>Wartezeit auf die große Welle in Sekunden.</summary>
    public const double PatienceSeconds = 600;

    /// <summary>Maximale Zahl weiterer Dorfbewohner.</summary>
    public const int Villagers = 60;

    /// <summary>Holz für ein Transportschiff oder einen neuen Hafen, samt der Rücklage von 50.</summary>
    public const int ShipWood = 200;

    /// <summary>So viel Nahrung verkauft sie nicht, damit die Ausbildung weitergeht.</summary>
    public const int FoodKeep = 300;

    /// <summary>So viele Lose handelt sie höchstens auf einmal: Zum Tiefstkurs bringt eines kaum etwas ein.</summary>
    public const int MaxLots = 10;

    /// <summary>Ab so vielen bewaffneten Gegnern im Dorf gilt es als große Landung.</summary>
    public const int BigLanding = 8;

    /// <summary>So viele Soldaten genügen für den Gegenstoß nach einer abgewehrten großen Landung.</summary>
    public const int CounterWave = 14;

    /// <summary>So lange (Sekunden) danach lohnt der Gegenstoß: Der Gegner hat seine Armee gerade verloren.</summary>
    public const double CounterSeconds = 120;

    private double _since;
    private double _landingAt = double.NegativeInfinity;

    /// <summary>Ob die Endlage gerade gilt.</summary>
    public bool Active { get; private set; }

    /// <summary>
    /// Setzt die Lage bei aufgebrauchtem Holz und Gold; der Startzeitpunkt
    /// wird nur beim Wechsel in die Lage gesetzt.
    /// </summary>
    public void Update(bool spent, double now)
    {
        if (!Active && spent)
        {
            _since = now;
        }

        Active = spent;
    }

    /// <summary>Startet die Wartezeit nach einer beendeten Welle neu.</summary>
    public void WaveEnded(double now)
    {
        _since = now;
    }

    /// <summary>Meldet die bewaffneten Gegner im Dorf.</summary>
    public void Intruders(int armed, double now)
    {
        if (armed >= BigLanding) _landingAt = now;
    }

    /// <summary>
    /// Liefert die nötige Truppenstärke: große Welle während der Wartezeit,
    /// sonst kleine Welle.
    /// </summary>
    public int RequiredWave(double now)
    {
        if (now - _landingAt <= CounterSeconds) return CounterWave;
        return now - _since < PatienceSeconds ? BigWave : SmallWave;
    }

    /// <summary>
    /// Ob der Kurs gehalten wird: aktive Lage, positive Welle und mindestens
    /// doppelt so viele Soldaten wie Eindringlinge. Ein paar Gegner im Dorf
    /// brechen den Angriff nicht ab.
    /// </summary>
    public bool HoldsCourse(int intruders, int wave)
    {
        return Active && wave > 0 && 2 * intruders <= wave;
    }
}
