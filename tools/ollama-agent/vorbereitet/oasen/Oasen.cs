using AgeOfEvolutions.Core.Data;
using Resource = AoE.Core.Entities.Resource;

/// <summary>
/// Gruppe oasen (Plan Ägypten-Oasen, docs/Plan-Aegypten-Oasen.md, 2026-12-20). Nutzer: „Stellen ums Wasser herum
/// etwas grösser mit gras und Palmen, In der Wüsste dann Steine und Gold. Allerdings etwas weniger als bisher“,
/// Oasen „wie die Inseln genau“ (Anzahl und Größe), die Startoase „ja“.
/// Ägypten-Karten in Standard, Kontinent und World, je 20 mit fester Saat:
/// - Oasen ohne die Startoasen: so viele wie die Wiking-Inseln ohne Startinseln (2 bis 8, World bis 10);
/// - jedes Stadtzentrum hat Wasser in 20 Kacheln (Startoase), den Startwald in 10 Kacheln und Stein und Gold in
///   14 Kacheln;
/// - jede Palme steht höchstens 6 Kacheln vom Wasser, jede Oase hat Palmen in 6 Kacheln;
/// - bis 4 Kacheln vom Wasser kein Sand (außer unter Rohstoff, Nahrung, Gebäude), kein Stein, kein Gold;
/// - Stein und Gold zusammen 55 bis 90 % der Kacheln vom 2026-12-20 (etwas weniger), Sand mindestens 40 %.
/// Abstände sind Chebyshev (größere der beiden Achsen), außer die 14 Kacheln zu Stein und Gold am Start (Manhattan,
/// wie die Gruppe start).
/// </summary>
static class Oasen
{
    // Mittel über dieselben 20 Karten je Größe am Stand vom 2026-12-20 (Saat 4000 + 100 * Größe + k, 16:9):
    // Stein- und Goldkacheln zusammen
    private static readonly Dictionary<MapSize, double> Vorher = new()
    {
        [MapSize.Standard] = 318,
        [MapSize.Continent] = 603,
        [MapSize.World] = 1178,
    };

    private const int KARTEN = 20;

    public static void Pruefen(List<string> verstoesse)
    {
        var groessen = new[] { MapSize.Standard, MapSize.Continent, MapSize.World };
        for (int g = 0; g < groessen.Length; g++)
        {
            var groesse = groessen[g];
            int hoechstens = (groesse == MapSize.World ? MapSettings.WIKING_ISLANDS_MAX_WORLD : MapSettings.WIKING_ISLANDS_MAX) - 2;
            int mindestens = MapSettings.WIKING_ISLANDS_MIN - 2;
            double steinGold = 0, oasenSumme = 0;
            int vorherVerstoesse = verstoesse.Count;
            for (int k = 0; k < KARTEN; k++)
            {
                TileMap.TestSeed = 4000 + 100 * g + k;
                var dims = MapSizes.Dimensions(groesse, 16f / 9f);
                var map = new TileMap(dims.Width, dims.Height, 32, MapSettings.ForStyle(MapStyle.Egypten, groesse), MapStyle.Egypten);
                string wer = $"Ägypten {groesse} Karte {k}";
                var fehler = new List<string>();
                Pruefe(map, wer, mindestens, hoechstens, fehler, out int sg, out int oasen);
                steinGold += sg;
                oasenSumme += oasen;
                verstoesse.AddRange(fehler.Take(4));
            }
            TileMap.TestSeed = null;
            double mittel = steinGold / KARTEN;
            Console.WriteLine($"  Ägypten {groesse}: im Mittel {oasenSumme / KARTEN:0.0} Oasen, {mittel:0} Stein- und Goldkacheln"
                              + (Vorher[groesse] > 0 ? $" ({mittel / Vorher[groesse]:P0} vom 2026-12-20: {Vorher[groesse]:0})" : "")
                              + $", {verstoesse.Count - vorherVerstoesse} Verstöße");
            if (Vorher[groesse] > 0 && (mittel < Vorher[groesse] * 0.55 || mittel > Vorher[groesse] * 0.90))
                verstoesse.Add($"Ägypten {groesse}: im Mittel {mittel:0} Stein- und Goldkacheln, am 2026-12-20 {Vorher[groesse]:0} - erwartet etwas weniger (55 bis 90 %)");
        }
    }

    private static void Pruefe(TileMap map, string wer, int mindestens, int hoechstens, List<string> fehler, out int steinGold, out int oasen)
    {
        int w = map.Width, h = map.Height;
        // Abstand jeder Kachel zum nächsten Wasser (Chebyshev), Breitensuche über acht Nachbarn
        var abstand = new int[w, h];
        var warte = new Queue<(int, int)>();
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                abstand[x, y] = int.MaxValue;
                if (map.GetTile(x, y).Type == TileType.Water)
                {
                    abstand[x, y] = 0;
                    warte.Enqueue((x, y));
                }
            }
        while (warte.Count > 0)
        {
            var (x, y) = warte.Dequeue();
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || abstand[nx, ny] != int.MaxValue) continue;
                    abstand[nx, ny] = abstand[x, y] + 1;
                    warte.Enqueue((nx, ny));
                }
        }

        var zentren = map.Buildings.Where(b => b.Core.BuildingType == AoE.Core.Entities.BuildingType.TownCenter)
            .Select(b => (X: b.X + b.Width / 2, Y: b.Y + b.Height / 2)).ToList();
        if (zentren.Count != 2)
            fehler.Add($"{wer}: {zentren.Count} Stadtzentren, erwartet 2");

        // Wasserflächen (vier Richtungen); ab 4 Kacheln eine Oase, nahe an einem Stadtzentrum die Startoase
        var flaeche = new int[w, h];
        var flaechen = new List<List<(int X, int Y)>>();
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                if (map.GetTile(x, y).Type != TileType.Water || flaeche[x, y] != 0) continue;
                var teil = new List<(int, int)>();
                flaechen.Add(teil);
                flaeche[x, y] = flaechen.Count;
                warte.Enqueue((x, y));
                while (warte.Count > 0)
                {
                    var (cx, cy) = warte.Dequeue();
                    teil.Add((cx, cy));
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h || flaeche[nx, ny] != 0) continue;
                        if (map.GetTile(nx, ny).Type != TileType.Water) continue;
                        flaeche[nx, ny] = flaechen.Count;
                        warte.Enqueue((nx, ny));
                    }
                }
            }
        bool NahStart((int X, int Y) p) => zentren.Any(z => Math.Max(Math.Abs(p.X - z.X), Math.Abs(p.Y - z.Y)) <= 20);
        var echte = flaechen.Where(f => f.Count >= 4 && !f.Any(NahStart)).ToList();
        oasen = echte.Count;
        if (oasen < mindestens || oasen > hoechstens)
            fehler.Add($"{wer}: {oasen} Oasen ohne die Startoasen, erwartet {mindestens} bis {hoechstens} wie die Wiking-Inseln");
        foreach (var z in zentren)
            if (!flaechen.Any(f => f.Any(p => Math.Max(Math.Abs(p.X - z.X), Math.Abs(p.Y - z.Y)) <= 20)))
                fehler.Add($"{wer}: das Stadtzentrum bei ({z.X},{z.Y}) hat kein Wasser in 20 Kacheln (Startoase fehlt)");

        // Palmen nur an Oasen, jede Oase mit Palmen
        int palmenFern = 0;
        (int, int)? erstePalme = null;
        steinGold = 0;
        int sand = 0, sandAmUfer = 0, minenAmUfer = 0;
        (int, int)? ersterSand = null, ersteMine = null;
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                var t = map.GetTile(x, y);
                if (t.Type == TileType.Sand) sand++;
                if (t.Type == TileType.Forest && abstand[x, y] > 6) { palmenFern++; erstePalme ??= (x, y); }
                bool mine = t.Type is TileType.Mountain or TileType.GoldMine;
                if (mine) steinGold++;
                if (mine && abstand[x, y] <= 4) { minenAmUfer++; ersteMine ??= (x, y); }
                if (t.Type == TileType.Sand && abstand[x, y] <= 4 && t.ResourceType == null && t.Food == FoodSource.None
                    && string.IsNullOrEmpty(t.Building))
                {
                    sandAmUfer++;
                    ersterSand ??= (x, y);
                }
            }
        if (palmenFern > 0)
            fehler.Add($"{wer}: {palmenFern} Palmen stehen weiter als 6 Kacheln vom Wasser, etwa bei {erstePalme} (erwartet: Palmen nur an Oasen)");
        if (sandAmUfer > 0)
            fehler.Add($"{wer}: {sandAmUfer} Sandkacheln liegen in 4 Kacheln am Wasser, etwa bei {ersterSand} (erwartet: grüner Rand von 4 Kacheln)");
        if (minenAmUfer > 0)
            fehler.Add($"{wer}: {minenAmUfer} Stein- oder Goldkacheln liegen in 4 Kacheln am Wasser, etwa bei {ersteMine} (erwartet: nur in der Wüste)");
        if (sand < w * h * 0.4)
            fehler.Add($"{wer}: nur {sand} Sandkacheln ({sand / (double)(w * h):P0}), erwartet mindestens 40 %");
        foreach (var f in echte)
        {
            bool palme = f.Any(p =>
            {
                for (int dx = -6; dx <= 6; dx++)
                    for (int dy = -6; dy <= 6; dy++)
                        if (map.GetTile(p.X + dx, p.Y + dy) is { Type: TileType.Forest })
                            return true;
                return false;
            });
            if (!palme)
                fehler.Add($"{wer}: die Oase bei ({f[0].X},{f[0].Y}) ({f.Count} Wasserkacheln) hat keine Palme in 6 Kacheln");
        }

        // Startrohstoffe: Stein und Gold in 14 Kacheln (Manhattan, wie die Gruppe start), der Startwald (10 Kacheln
        // schräg vor dem Stadtzentrum) in 10 Kacheln Chebyshev
        foreach (var z in zentren)
            foreach (var (art, weit, manhattan) in new[] { (Resource.Wood, 10, false), (Resource.Stone, 14, true), (Resource.Gold, 14, true) })
            {
                int best = int.MaxValue;
                for (int x = Math.Max(0, z.X - 14); x <= Math.Min(w - 1, z.X + 14); x++)
                    for (int y = Math.Max(0, z.Y - 14); y <= Math.Min(h - 1, z.Y + 14); y++)
                        if (map.GetTile(x, y) is { } t && t.ResourceType == art && t.ResourceAmount > 0)
                            best = Math.Min(best, manhattan ? Math.Abs(x - z.X) + Math.Abs(y - z.Y) : Math.Max(Math.Abs(x - z.X), Math.Abs(y - z.Y)));
                if (best > weit)
                    fehler.Add($"{wer}: das Stadtzentrum bei ({z.X},{z.Y}) hat {art} erst in {(best == int.MaxValue ? "mehr als 14" : best.ToString())} Kacheln (erlaubt {weit})");
            }
    }
}
