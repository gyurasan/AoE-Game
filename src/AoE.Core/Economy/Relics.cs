namespace AoE.Core.Economy;

/// <summary>
/// Regeln der Reliquien (F16) - reine Logik ohne MonoGame. Reliquien liegen bei Spielbeginn auf
/// der Karte, fern beider Startplätze und für beide etwa gleich weit. Nur ein Mönch kann eine
/// tragen; im eigenen Kloster bringt jede laufend Gold - auch dann noch, wenn die Goldminen
/// längst leer sind.
/// </summary>
public static class RelicRules
{
    /// <summary>Gold je Sekunde für jede Reliquie in einem eigenen Kloster (30 je Minute).</summary>
    public const float GOLD_PER_SECOND = 0.5f;

    /// <summary>Reliquien auf der Standardkarte (90 × 90 Kacheln).</summary>
    public const int STANDARD_COUNT = 5;

    /// <summary>Seitenlänge der Standardkarte in Kacheln, Bezug für <see cref="CountFor"/>.</summary>
    public const int STANDARD_SIDE = 90;

    /// <summary>Mindestabstand einer Reliquie zu jedem Startplatz, in Kacheln (Luftlinie).</summary>
    public const int MIN_START_DISTANCE = 15;

    /// <summary>Mindestabstand zweier Reliquien, in Kacheln (Luftlinie).</summary>
    public const int MIN_SPACING = 8;

    /// <summary>
    /// Höchster Unterschied der Abstände zu den beiden Startplätzen, als Anteil am größeren der
    /// beiden - keine Reliquie liegt einem Spieler deutlich näher als dem anderen.
    /// </summary>
    public const float MAX_FAIRNESS_GAP = 0.2f;

    /// <summary>
    /// Wie viele Reliquien eine Karte bekommt.
    /// VERTRAG: Math.Max(2, (int)Math.Round(STANDARD_COUNT * Math.Sqrt((double)width * height) /
    /// STANDARD_SIDE)) - Standard (90²) 5, Kontinent (128²) 7, World (181²) 10, Test (32²) 2.
    /// Ist width oder height nicht größer als 0: 0.
    /// </summary>
    public static int CountFor(int width, int height)
    {
        if (width <= 0 || height <= 0)
            return 0;
        return Math.Max(2, (int)Math.Round(STANDARD_COUNT * Math.Sqrt((double)width * height) / STANDARD_SIDE));
    }

    /// <summary>
    /// Wählt die Kacheln für <paramref name="count"/> Reliquien.
    /// VERTRAG:
    /// - Kandidaten sind alle Kacheln (x, y) mit 0 &lt;= x &lt; width, 0 &lt;= y &lt; height und
    ///   free(x, y) true, gesammelt in der Reihenfolge Zeile für Zeile (y außen, x innen).
    /// - Es gibt bis zu drei Durchgänge. Jeder arbeitet auf einer frischen Kopie der ganzen
    ///   Kandidatenliste: solange weniger als count Plätze gewählt sind und die Kopie nicht leer
    ///   ist, i = rng.Next(Anzahl in der Kopie), Kandidat i aus der Kopie nehmen (RemoveAt) und
    ///   wählen, wenn er die Bedingungen des Durchgangs erfüllt. Durchgang 2 und 3 laufen nur,
    ///   wenn danach noch Plätze fehlen.
    /// - d1, d2 sind die Luftlinien (Math.Sqrt, double) von (x, y) zu den beiden nächsten Plätzen aus
    ///   <paramref name="starts"/> (mindestens zwei), gap der Abstand (Luftlinie) zu jedem schon gewählten Platz.
    /// - Durchgang 1: Math.Min(d1, d2) &gt;= MIN_START_DISTANCE, Math.Abs(d1 - d2) &lt;=
    ///   MAX_FAIRNESS_GAP * Math.Max(d1, d2), gap &gt;= MIN_SPACING zu jedem gewählten Platz.
    /// - Durchgang 2: Math.Min(d1, d2) &gt;= MIN_START_DISTANCE / 2.0, gap &gt;= MIN_SPACING / 2.0
    ///   (ohne Fairness).
    /// - Durchgang 3: gap &gt;= 1 (nur verschiedene Kacheln).
    /// - Rückgabe: die gewählten Plätze in der Reihenfolge ihrer Wahl, höchstens count, bei
    ///   count &lt;= 0 eine leere Liste ohne einen Aufruf von rng.
    /// </summary>
    public static List<(int X, int Y)> ChoosePlaces(int width, int height, Func<int, int, bool> free,
        IReadOnlyList<(int X, int Y)> starts, int count, Random rng)
    {
        var chosen = new List<(int X, int Y)>();
        if (count <= 0)
            return chosen;

        var candidates = new List<(int X, int Y)>();
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (free(x, y))
                    candidates.Add((x, y));

        static double Dist((int X, int Y) a, (int X, int Y) b) =>
            Math.Sqrt((double)(a.X - b.X) * (a.X - b.X) + (double)(a.Y - b.Y) * (a.Y - b.Y));

        for (int pass = 1; pass <= 3 && chosen.Count < count; pass++)
        {
            var list = new List<(int X, int Y)>(candidates);
            while (chosen.Count < count && list.Count > 0)
            {
                int i = rng.Next(list.Count);
                var c = list[i];
                list.RemoveAt(i);

                double d1 = double.MaxValue, d2 = double.MaxValue;
                foreach (var start in starts)
                {
                    double d = Dist(c, start);
                    if (d < d1) (d1, d2) = (d, d1);
                    else if (d < d2) d2 = d;
                }

                bool ok;
                if (pass == 1)
                    ok = Math.Min(d1, d2) >= MIN_START_DISTANCE
                        && Math.Abs(d1 - d2) <= MAX_FAIRNESS_GAP * Math.Max(d1, d2)
                        && !chosen.Any(p => Dist(p, c) < MIN_SPACING);
                else if (pass == 2)
                    ok = Math.Min(d1, d2) >= MIN_START_DISTANCE / 2.0
                        && !chosen.Any(p => Dist(p, c) < MIN_SPACING / 2.0);
                else
                    ok = !chosen.Any(p => Dist(p, c) < 1);

                if (ok)
                    chosen.Add(c);
            }
        }

        return chosen;
    }

    /// <summary>Wie oben, für zwei Startplätze.</summary>
    public static List<(int X, int Y)> ChoosePlaces(int width, int height, Func<int, int, bool> free,
        (int X, int Y) start1, (int X, int Y) start2, int count, Random rng)
        => ChoosePlaces(width, height, free, new[] { start1, start2 }, count, rng);
}
