using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using AoE.Core.Ai;
using AoE.Core.Economy;

/// <summary>
/// Gruppe siege: wer gewinnt, wenn die Stufen auf dem Server gegeneinander spielen? Vorgabe des Nutzers (2026-12-28):
/// Normal schlägt Defense in mindestens 80 %, „This is Sparta“ schlägt Normal in mindestens 90 % der Partien. Gespielt
/// wird wie in RunningGame.Build: 20 Schritte je Sekunde, Jahreszeiten, Karte Standard, alle drei Landarten, die
/// Startplätze abwechselnd. Eine Partie ohne Sieger zählt als nicht gewonnen.
///
///   dotnet run -c Release --project tools/ai-pruefung -- siege [karten N] [seed S]     (N Karten je Landart, sonst 12)
/// </summary>
static class Siege
{
    private const int MINUTEN = 180;

    private sealed record Partie(MapStyle Land, int Stark, int Schwach, int Saat);

    public static int Run(string[] args)
    {
        int karten = Zahl(args, "karten", 12), saat = Zahl(args, "seed", 100);
        bool alles = true;
        foreach (var (stark, schwach, ziel) in new[] { (1, 0, 80), (2, 1, 90) })
        {
            var partien = (from land in Enum.GetValues<MapStyle>()
                           from k in Enumerable.Range(0, karten)
                           select new Partie(land, stark, schwach, saat + k)).ToList();
            var sieger = partien.AsParallel().Select(p => (p.Land, Sieger: Spiele(p))).ToList();
            int gewonnen = sieger.Count(s => s.Sieger == stark);
            bool gut = gewonnen * 100 >= ziel * partien.Count;
            alles &= gut;
            var jeLand = sieger.GroupBy(s => s.Land).Select(g => $"{g.Key} {g.Count(s => s.Sieger == stark)}/{g.Count()}");
            Console.WriteLine($"  {(gut ? "ok " : "NEIN")} {Name(stark)} gegen {Name(schwach)}: {100.0 * gewonnen / partien.Count:0} % gewonnen, "
                + $"verlangt {ziel} % ({string.Join(", ", jeLand)}; verloren {sieger.Count(s => s.Sieger == schwach)}, "
                + $"ohne Sieger {sieger.Count(s => s.Sieger == null)})");
        }
        return alles ? 0 : 1;
    }

    /// <summary>Spielt eine Partie zu Ende und liefert die Stufe des Siegers, null nach MINUTEN ohne Sieger.</summary>
    private static int? Spiele(Partie p)
    {
        TileMap.TestSeed = p.Saat;   // gilt nur für diesen Thread
        int[] stufen = p.Saat % 2 == 0 ? [p.Stark, p.Schwach] : [p.Schwach, p.Stark];
        var (breite, hoehe) = MapSizes.Dimensions(MapSize.Standard, 16f / 9f);
        var sim = new GameSimulation(MapSize.Standard, p.Land) { EndsWithViewer = false, RemoteOrders = true, _populationCap = 200 };
        sim.NewWorld(breite, hoehe, 2, StartingCapital.Normal, 20);
        sim.EnterWorld();
        for (int o = 0; o < 2; o++)
        {
            sim.tileMap.UpdateFogOfWarForPlayer(o, sim.units);
            sim.ActivateAi(new EconomyAi(AiProfile.ForLevel(stufen[o])), o);
            sim.Agents[o].Shift(o / 2f);
        }
        while (sim.Winner == null && sim.GameSeconds < MINUTEN * 60)
        {
            sim.Step(0.05f);
            sim.TakeEvents();
        }
        TileMap.TestSeed = null;
        return sim.Winner is { } w ? stufen[w] : null;
    }

    private static string Name(int stufe) => stufe switch { 0 => "Defense", 1 => "Normal", _ => "Sparta" };

    private static int Zahl(string[] args, string name, int sonst)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int n) && n > 0 ? n : sonst;
    }
}