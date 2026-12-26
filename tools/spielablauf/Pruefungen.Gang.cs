using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Simulation;
using Microsoft.Xna.Framework;

static partial class Pruefungen
{
    // Gang (H1): die Rechnungen fürs Gehen (Gait) und die gerade Strecke über freies Land
    // (TileMap.IsSegmentWalkable), jede gegen ihren Vertrag.
    internal static void Gang(List<string> verstoesse)
    {
        const string wer = "Gang";
        int vorher = verstoesse.Count;
        void Soll(bool ok, string was)
        {
            if (!ok) verstoesse.Add($"{wer}: {was}");
        }

        // WalkFrame: Viertel eines Doppelschritts, walked = 0 mitten im Bild 0
        foreach (var (s, bild) in new[] { (0f, 0), (2.4f, 0), (2.6f, 1), (7.4f, 1), (7.6f, 2), (12.4f, 2), (12.6f, 3),
                                          (17.4f, 3), (17.6f, 0), (20f, 0), (-2.4f, 0), (-2.6f, 3), (1000f, 0), (1005f, 1), (1010f, 2) })
            Soll(Gait.WalkFrame(s, 10f) == bild, $"WalkFrame({s}, 10) = {Gait.WalkFrame(s, 10f)} statt {bild}");
        for (float s = -50f; s < 50f; s += 0.37f)
        {
            int b = Gait.WalkFrame(s, 10f);
            if (b < 0 || b > 3) { Soll(false, $"WalkFrame({s:0.00}, 10) = {b} liegt nicht zwischen 0 und 3"); break; }
        }
        // Acht Gehphasen (C4m): jedes Bild ein Achtel des Doppelschritts, walked = 0 mitten in Bild 0
        foreach (var (s, bild) in new[] { (0f, 0), (1.2f, 0), (1.3f, 1), (3.7f, 1), (3.8f, 2), (18.7f, 7), (18.8f, 0),
                                          (-1.2f, 0), (-1.3f, 7), (1001f, 0), (1003.7f, 1), (1010f, 4) })
            Soll(Gait.WalkFrame(s, 10f, 8) == bild, $"WalkFrame({s}, 10, 8) = {Gait.WalkFrame(s, 10f, 8)} statt {bild}");
        for (float s = -50f; s < 50f; s += 0.37f)
        {
            int b = Gait.WalkFrame(s, 10f, 8);
            if (b < 0 || b > 7) { Soll(false, $"WalkFrame({s:0.00}, 10, 8) = {b} liegt nicht zwischen 0 und 7"); break; }
        }
        Soll(Gait.WALK_FRAMES == 8, $"WALK_FRAMES = {Gait.WALK_FRAMES} statt 8");

        // Bob: sin²(π walked / stride)
        for (float s = -20f; s < 40f; s += 0.53f)
        {
            float soll = MathF.Pow(MathF.Sin(MathF.PI * s / 10f), 2f);
            if (MathF.Abs(Gait.Bob(s, 10f) - soll) > 0.0005f) { Soll(false, $"Bob({s:0.00}, 10) = {Gait.Bob(s, 10f):0.000} statt {soll:0.000}"); break; }
        }

        // Approach: exponentiell, nie über das Ziel
        float a = Gait.Approach(0f, 1f, Gait.ACCELERATION_TIME);
        Soll(MathF.Abs(a - (1f - MathF.Exp(-1f))) < 0.001f, $"Approach(0, 1, ACCELERATION_TIME) = {a:0.000} statt {1f - MathF.Exp(-1f):0.000}");
        Soll(Gait.Approach(0.9f, 1f, 100f) <= 1f, "Approach schießt über das Ziel hinaus");
        float ab = Gait.Approach(0.5f, 0.2f, 0.1f);
        Soll(ab < 0.5f && ab >= 0.2f, $"Approach(0.5, 0.2, 0.1) = {ab:0.000} - bremst nicht richtig");
        Soll(Gait.Approach(0.3f, 1f, 0f) == 0.3f && Gait.Approach(0.3f, 1f, -1f) == 0.3f, "Approach ändert das Tempo ohne verstrichene Zeit");

        // ArrivalSpeed
        foreach (var (rest, soll) in new[] { (20f, 1f), (10f, 1f), (5f, 0.7f), (0f, 0.4f), (-3f, 0.4f) })
            Soll(MathF.Abs(Gait.ArrivalSpeed(rest) - soll) < 0.001f, $"ArrivalSpeed({rest}) = {Gait.ArrivalSpeed(rest):0.000} statt {soll}");

        // Lean
        foreach (var (tempo, soll) in new[] { (0f, 0f), (1f, Gait.LEAN), (2f, Gait.LEAN), (-1f, 0f), (0.5f, Gait.LEAN / 2f) })
            Soll(MathF.Abs(Gait.Lean(tempo) - soll) < 0.0001f, $"Lean({tempo}) = {Gait.Lean(tempo):0.0000} statt {soll:0.0000}");

        // Ease und EaseSpeed
        foreach (var (p, e, v) in new[] { (0f, 0f, 0f), (1f, 1f, 0f), (0.5f, 0.5f, 1f), (0.25f, 0.15625f, 0.75f), (-1f, 0f, 0f), (2f, 1f, 0f) })
        {
            Soll(MathF.Abs(Gait.Ease(p) - e) < 0.0001f, $"Ease({p}) = {Gait.Ease(p):0.0000} statt {e}");
            Soll(MathF.Abs(Gait.EaseSpeed(p) - v) < 0.0001f, $"EaseSpeed({p}) = {Gait.EaseSpeed(p):0.0000} statt {v}");
        }
        float vorige = -1f;
        for (float p = 0f; p <= 1f; p += 0.01f)
        {
            float e = Gait.Ease(p);
            if (e < vorige) { Soll(false, $"Ease fällt bei {p:0.00}"); break; }
            vorige = e;
        }

        // IsSegmentWalkable auf echten Karten
        for (int karte = 1; karte <= 3; karte++)
        {
            var w = new Welt();
            var m = w.Map;
            Vector2 Mitte(int x, int y) => m.GridToWorld(new Vector2(x, y));
            bool Frei(int x, int y) => m.IsWalkable(x, y);
            // eine Reihe aus sieben freien Kacheln, auch darüber und darunter frei
            bool gerade = false, ueberWasser = false, quer = false;
            for (int y = 2; y < m.Height - 2 && !gerade; y++)
                for (int x = 1; x < m.Width - 8 && !gerade; x++)
                    if (Enumerable.Range(x, 7).All(i => Frei(i, y) && Frei(i, y - 1) && Frei(i, y + 1)))
                    {
                        gerade = true;
                        Soll(m.IsSegmentWalkable(Mitte(x, y), Mitte(x + 6, y), 6f),
                             $"Karte {karte}: die freie Reihe ({x},{y}) bis ({x + 6},{y}) gilt nicht als begehbar");
                        Soll(m.IsSegmentWalkable(Mitte(x, y), Mitte(x, y), 6f), $"Karte {karte}: ein Punkt auf freier Kachel gilt nicht als begehbar");
                    }
            // zwei freie Kacheln mit einer gesperrten dazwischen
            for (int y = 1; y < m.Height - 1 && !ueberWasser; y++)
                for (int x = 1; x < m.Width - 3 && !ueberWasser; x++)
                    if (Frei(x, y) && !Frei(x + 1, y) && Frei(x + 2, y))
                    {
                        ueberWasser = true;
                        Soll(!m.IsSegmentWalkable(Mitte(x, y), Mitte(x + 2, y), 0f),
                             $"Karte {karte}: die Strecke ({x},{y}) bis ({x + 2},{y}) über die gesperrte Kachel ({x + 1},{y}) gilt als begehbar");
                        Soll(!m.IsSegmentWalkable(Mitte(x, y), Mitte(x + 1, y), 0f),
                             $"Karte {karte}: eine Strecke, die auf der gesperrten Kachel ({x + 1},{y}) endet, gilt als begehbar");
                    }
            // eine freie Reihe direkt über einer gesperrten Kachel: mit Abstand nicht, ohne schon
            for (int y = 1; y < m.Height - 2 && !quer; y++)
                for (int x = 1; x < m.Width - 4 && !quer; x++)
                    if (Enumerable.Range(x, 3).All(i => Frei(i, y) && Frei(i, y - 1)) && !Frei(x + 1, y + 1))
                    {
                        quer = true;
                        Soll(m.IsSegmentWalkable(Mitte(x, y), Mitte(x + 2, y), 0f),
                             $"Karte {karte}: die freie Reihe ({x},{y}) bis ({x + 2},{y}) gilt ohne Abstand nicht als begehbar");
                        Soll(!m.IsSegmentWalkable(Mitte(x, y), Mitte(x + 2, y), 20f),
                             $"Karte {karte}: mit 20 Welteinheiten Abstand streift die Reihe ({x},{y}) die gesperrte Kachel ({x + 1},{y + 1}) - gilt aber als begehbar");
                    }
            Soll(gerade && ueberWasser && quer, $"Karte {karte}: keine passende Stelle gefunden (gerade {gerade}, gesperrt {ueberWasser}, Abstand {quer})");
            Soll(!m.IsSegmentWalkable(new Vector2(-5f, 40f), new Vector2(40f, 40f), 0f), "eine Strecke, die links außerhalb der Karte beginnt, gilt als begehbar");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Laufbilder, Wippen, Anfahren, Abbremsen, Vorlage und weicher Tierschritt nach Vertrag; gerade Strecken auf drei Karten");
    }
}
