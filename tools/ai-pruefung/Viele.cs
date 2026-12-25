// viele: mehr als zwei KIs auf einer Karte (Nutzer 2026-12-25: „das Mehr als nur 2 Spieler auf der Karte
// sein können“).
//
//   dotnet run --project tools/ai-pruefung -- viele [minuten] [spieler N] [europa|egypten|wiking] [seed N]
//
// Je Landart eine Karte (bis 4 Spieler Standard, darüber Kontinent), alle Seiten KI „This is Sparta“ mit
// Startvorrat 100. Prüft:
//   * jede KI wirtschaftet: mehr Leute und Gebäude als am Anfang
//   * nichts wirft eine Ausnahme
//   * jede Welle zieht gegen das Gebäude ihres gewählten Gegners, nie gegen einen Ausgeschiedenen
//   * wer ausscheidet, hat nichts mehr auf der Karte, und das Spiel endet erst mit dem Letzten
// Ausgeschiedene, Angriffe und Rechenzeit stehen nur zur Ansicht da.
//
// Exit 0 = alles ok, 1 = Verstöße.
using System.Reflection;
using AoE.Core.Ai;
using AoE.Core.Entities;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;

static class Viele
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static readonly Type T = typeof(RTSGameplayScreen);

    static int Zahl(string[] args, string name, int sonst)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int n) ? n : sonst;
    }

    public static int Run(string[] args)
    {
        int minuten = args.Length > 1 && int.TryParse(args[1], out int m) ? m : 25;
        int spieler = Zahl(args, "spieler", 8), seed = Zahl(args, "seed", 100);
        var styles = new[] { MapStyle.Europa, MapStyle.Egypten, MapStyle.Wiking }
            .Where(s => !args.Any(a => Enum.TryParse<MapStyle>(a, true, out _) && !int.TryParse(a, out _))
                        || args.Any(a => string.Equals(a, s.ToString(), StringComparison.OrdinalIgnoreCase)))
            .ToList();
        var verstoesse = new List<string>();
        foreach (var style in styles)
            Partie(style, spieler, minuten, seed, verstoesse);
        Console.WriteLine();
        foreach (var v in verstoesse) Console.WriteLine("  - " + v);
        Console.WriteLine(verstoesse.Count == 0 ? "Alle Prüfungen ok." : $"NICHT ERFÜLLT ({verstoesse.Count} Verstöße)");
        return verstoesse.Count == 0 ? 0 : 1;
    }

    static void Partie(MapStyle style, int n, int minuten, int seed, List<string> verstoesse)
    {
        string wer = $"{style}, {n} Spieler";
        var fehler = new HashSet<string>();
        void Meld(string text) { if (fehler.Add(text)) verstoesse.Add($"{wer}: {text}"); }

        var groesse = n <= MapSizes.MaxPlayers(MapSize.Standard) ? MapSize.Standard : MapSize.Continent;
        var dims = MapSizes.Dimensions(groesse, 16f / 9f);
        TileMap.TestSeed = seed;
        var map = new TileMap(dims.Width, dims.Height, 32, MapSettings.ForStyle(style, groesse), style, n);
        map.PlaceRelics();
        var players = Enumerable.Range(0, n).Select(i => new Player(i, $"Player {i + 1}", i % 2 == 0 ? "Briten" : "Azteken")).ToArray();
        foreach (var u in map.Units) players[u.OwnerId].AddUnit(u);
        var screen = new RTSGameplayScreen(groesse, style) { BothSidesAi = true };
        void Set(string name, object wert) => (T.GetField(name, F) ?? throw new InvalidOperationException($"Feld {name} fehlt")).SetValue(screen, wert);
        var winner = T.GetProperty("Winner", F) ?? throw new InvalidOperationException("Winner fehlt");
        int? Sieger() => (int?)winner.GetValue(screen);
        var methoden = new Dictionary<string, MethodInfo>();
        void Call(string name, params object[] a)
        {
            if (!methoden.TryGetValue(name, out var mi))
                methoden[name] = mi = T.GetMethod(name, F) ?? throw new InvalidOperationException($"Methode {name} fehlt");
            try { mi.Invoke(screen, a); }
            catch (TargetInvocationException ex) { Meld($"{name} wirft {ex.InnerException?.GetType().Name}: {ex.InnerException?.Message} {ex.InnerException?.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}"); }
        }
        Set("tileMap", map); Set("gatherWorld", new TileMapGatherWorld(map)); Set("players", players); Set("units", map.Units);
        for (int o = 0; o < n; o++) map.UpdateFogOfWarForPlayer(o, map.Units);
        Call("UpdatePopulationLimits");
        for (int o = 0; o < n; o++) screen.ActivateAi(new EconomyAi(AiProfile.ForLevel(2)), o);

        int[] leute = players.Select(p => p.PopulationCount).ToArray(), haeuser = Enumerable.Range(0, n).Select(o => map.Buildings.Count(b => b.OwnerId == o)).ToArray();
        var maxLeute = (int[])leute.Clone(); var maxHaeuser = (int[])haeuser.Clone();
        var gegner = Enumerable.Range(0, n).Select(_ => new List<int>()).ToArray();
        var wellen = new int[n]; var phase = new ArmyPhase[n];
        const float dt = 1f / 60f;
        double zeit = 0;
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        for (long schritt = 0; zeit < minuten * 60 && Sieger() == null; schritt++, zeit += dt)
        {
            var gt = new GameTime(TimeSpan.FromSeconds(zeit), TimeSpan.FromSeconds(dt));
            Set("_gameSeconds", zeit);
            var vorher = players.Select(p => p.Defeated).ToArray();
            Call("UpdateSheepClaims");
            Call("UpdateUnits", gt);
            Call("UpdatePopulationLimits");
            Call("CheckDefeat");
            Call("UpdateTraining", dt); Call("UpdateResearch", dt); Call("UpdateAges", dt); Call("UpdateConstruction", dt);
            Call("UpdateResources", gt);
            map.RegrowCrop(dt); map.UpdateSheep(dt); map.UpdateDeer(dt, map.Units); map.UpdateRabbits(dt); map.UpdateSpoilage(dt); map.RegrowRoads(dt); Call("PresentStep", dt);
            // im Spiel im selben Takt (FOG_INTERVAL)
            if (schritt % 12 == 0)
                for (int o = 0; o < n; o++) map.UpdateFogOfWarForPlayer(o, map.Units);
            Call("DrainOrders");
            foreach (var agent in screen.Agents.Values)
                try { agent.Tick(dt); }
                catch (Exception ex) { Meld($"KI {agent.Owner} wirft {ex.GetType().Name}: {ex.Message} {ex.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}"); }

            for (int o = 0; o < n; o++)
                if (players[o].Defeated && !vorher[o])
                {
                    Console.WriteLine($"  {wer}: {players[o].Name} scheidet nach {zeit / 60:0.0} min aus, übrig {players.Count(p => !p.Defeated)}");
                    if (Sieger() == null && (map.Units.Any(u => u.OwnerId == o) || map.Buildings.Any(b => b.OwnerId == o)))
                        Meld($"{players[o].Name} ist ausgeschieden, hat aber noch etwas auf der Karte");
                }
            if (schritt % 30 != 0) continue;
            for (int o = 0; o < n; o++)
            {
                maxLeute[o] = Math.Max(maxLeute[o], players[o].PopulationCount);
                maxHaeuser[o] = Math.Max(maxHaeuser[o], map.Buildings.Count(b => b.OwnerId == o));
                if (!screen.Agents.TryGetValue(o, out var agent) || agent.Ai is not EconomyAi { Army: { } army }) continue;
                if (army.Foe is { } foe)
                {
                    if (gegner[o].LastOrDefault(-1) != foe) gegner[o].Add(foe);
                    // eine halbe Sekunde Takt der KI: erst der nächste Takt vergisst ihn
                    if (players[foe].Defeated && army.KnownBuildings.Values.Any(b => b.Owner == foe) && !players.Any(p => p.Defeated && !vorher[p.Id]))
                        ausgeschieden[(o, foe)] = ausgeschieden.GetValueOrDefault((o, foe)) + 1;
                }
                if (army.Phase == ArmyPhase.March && phase[o] == ArmyPhase.Gather)
                {
                    wellen[o]++;
                    if (army.Target is { } ziel && army.KnownBuildings.TryGetValue(ziel, out var haus) && haus.Owner != army.Foe)
                        Meld($"{players[o].Name} zieht gegen Spieler {haus.Owner} statt gegen den gewählten {army.Foe}");
                }
                phase[o] = army.Phase;
            }
        }
        foreach (var ((o, foe), mal) in ausgeschieden)
            if (mal > 3) Meld($"{players[o].Name} führt den ausgeschiedenen Spieler {foe} {mal} Takte lang als Gegner");
        ausgeschieden.Clear();

        Console.WriteLine($"=== {wer}, {groesse} {map.Width}x{map.Height}, Startwert {seed}: {zeit / 60:0} min in {uhr.Elapsed.TotalSeconds:0} s ({uhr.Elapsed.TotalMilliseconds / (zeit * 60):0.0} ms je Schritt), Sieger {(Sieger() is { } s ? players[s].Name : "noch keiner")}");
        // Wie viel Land Pfad oder Weg ist und wie viel davon Fläche (vier Kacheln im Quadrat)
        bool Weg(int x, int y) => map.GetTile(x, y) is { } t && (t.IsPath || t.RoadLevel > 0);
        int land = 0, wege = 0, flaeche = 0;
        for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                if (map.GetTile(x, y)!.Type == TileType.Water) continue;
                land++;
                if (!Weg(x, y)) continue;
                wege++;
                if (new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) }.Any(d => Weg(x + d.Item1, y) && Weg(x, y + d.Item2) && Weg(x + d.Item1, y + d.Item2))) flaeche++;
            }
        // Zusammenhängende Stücke, die an kein Gebäude führen (auch von abgerissenen und zerstörten übrig)
        int stuecke = 0, lose = 0;
        var gesehen = new HashSet<(int X, int Y)>();
        for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                if (!Weg(x, y) || !gesehen.Add((x, y))) continue;
                var stueck = new List<(int X, int Y)> { (x, y) };
                for (int i = 0; i < stueck.Count; i++)
                    foreach (var k in new[] { (stueck[i].X + 1, stueck[i].Y), (stueck[i].X - 1, stueck[i].Y), (stueck[i].X, stueck[i].Y + 1), (stueck[i].X, stueck[i].Y - 1) })
                        if (Weg(k.Item1, k.Item2) && gesehen.Add(k)) stueck.Add(k);
                stuecke++;
                if (!stueck.Any(k => map.Buildings.Any(b => k.X >= b.X - 1 && k.X <= b.X + b.Width && k.Y >= b.Y - 1 && k.Y <= b.Y + b.Height))) lose++;
            }
        Console.WriteLine($"  Wege: {100.0 * wege / land:0} % des Landes, davon {100.0 * flaeche / Math.Max(1, wege):0} % als Fläche; {stuecke} Stücke, {lose} davon ohne Gebäude");
        for (int o = 0; o < n; o++)
        {
            Console.WriteLine($"  {players[o].Name}: Leute {leute[o]}→{maxLeute[o]}, Gebäude {haeuser[o]}→{maxHaeuser[o]}, {players[o].Ages.Current}, Wellen {wellen[o]}, Gegner {string.Join(",", gegner[o].Select(g => g + 1))}{(players[o].Defeated ? ", ausgeschieden" : "")}");
            if (maxLeute[o] < leute[o] + 8 || maxHaeuser[o] < haeuser[o] + 3)
                Meld($"{players[o].Name} wirtschaftet nicht (Leute {leute[o]}→{maxLeute[o]}, Gebäude {haeuser[o]}→{maxHaeuser[o]})");
        }
        if (wellen.Sum() == 0) Meld("keine einzige Welle");
    }

    static readonly Dictionary<(int Owner, int Foe), int> ausgeschieden = new();
}
