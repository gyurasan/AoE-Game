using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;

static partial class Pruefungen
{
    // Landart (Nutzer 2026-11-07): die drei Karten ziehen je eine Landart — Karte 1
    // Ägypten (Wüste, Palmen statt Wald, kein Wasser), Karte 2 Wiking (mehr als die
    // Hälfte Wasser, Inseln ganz von Wasser umgeben - kein Landweg zwischen den
    // Startinseln, nur per Schiff; Rohstoffe und ein Hafenplatz auf jeder Startinsel),
    // Karte 3 Europa als Referenz (unverändert). Die Startplätze der Kacheln kommen
    // aus den Gebäude-Listen — das private Start-Feld des TileMaps ist nicht sichtbar.
    internal static void Landart(int karte, List<string> verstoesse)
    {
        string wer = $"Landart, Karte {karte}";
        int vorher = verstoesse.Count;
        MapStyle style = karte switch { 1 => MapStyle.Egypten, 2 => MapStyle.Wiking, _ => MapStyle.Europa };
        var w = new Welt(MapSize.Test, 1f, style);
        var map = w.Map;
        var alle = Enumerable.Range(0, map.Width * map.Height)
            .Select(i => (i % map.Width, i / map.Width)).ToList();
        int zaehe(Func<Tile, bool> trifft) => alle.Count(p => map.GetTile(p.Item1, p.Item2) is { } t && trifft(t));
        double total = alle.Count;

        Point? tc(int id)
        {
            var b = map.Buildings.FirstOrDefault(x => x.OwnerId == id && x.Core.BuildingType == BuildingType.TownCenter);
            return b == null ? null : new Point(b.X + b.Width / 2, b.Y + b.Height / 2);
        }
        var tc1 = tc(0);
        var tc2 = tc(1);
        if (tc1 == null || tc2 == null)
        {
            verstoesse.Add($"{wer}: nicht beide Stadtzentren vorhanden (Spieler 1: {tc1}, Spieler 2: {tc2})");
            return;
        }

        int sand = zaehe(t => t.Type == TileType.Sand);
        int wasser = zaehe(t => t.Type == TileType.Water);
        int wiese = zaehe(t => t.Type == TileType.Grassland);
        int wald = zaehe(t => t.Type == TileType.Forest);
        int schafe = zaehe(t => t.Food == FoodSource.Sheep);
        int fisch = zaehe(t => t.Food == FoodSource.Fish);

        // Beide Stadtzentren standen bei der Erzeugung auf Land (G15: der Bodentyp der
        // Kachel vor dem Bau — die Kachel unter dem fertigen TC ist selbst nicht mehr „bebaubar“)
        foreach (var (name, p) in new[] { ("Spieler 1", tc1), ("Spieler 2", tc2) })
        {
            var t = map.GetTile(p.Value.X, p.Value.Y);
            if (t == null || t.GroundType == TileType.Water)
                verstoesse.Add($"{wer}: das Stadtzentrum von {name} ({p}) stand bei der Erzeugung auf Wasser (Boden: {t?.GroundType})");
        }

        switch (style)
        {
            case MapStyle.Egypten:
                // Oasen (Nutzer 2026-11-07: „auf der Egypt Karte sollte in der nähe von
                // Palmen auch meist etwas Wasser sein“, „und um das wasser etwas mehr grün
                // drum herum“): Wasser in der Wüste, Palmen meist am Ufer, Wiese rund um
                // das Wasser.
                if (wasser <= 0)
                    verstoesse.Add($"{wer}: Ägypten hat kein Wasser (erwartet: Oasen in der Nähe der Palmen)");
                // Auf der kleinen Prüfkarte nehmen die doppelt so großen Oasen (Nutzer 2026-12-23) mehr Platz ein
                if (sand < total * 0.28)
                    verstoesse.Add($"{wer}: Ägypten hat nur {sand} Sandkacheln ({sand / total:P0}, erwartet mindestens 28 %)");
                if (wald == 0)
                    verstoesse.Add($"{wer}: Ägypten hat keinen Wald (Palmen)");
                if (schafe == 0)
                    verstoesse.Add($"{wer}: Ägypten hat keine Schafe (Nahrung)");
                // mehr grün um das Wasser: kein Sand direkt am Wasser — statt einer
                // Sandlippe eine zweikacheln dicke Wiese (TileMap.AddGreenBanks). Tiefe
                // Seemitte ist erlaubt, sie grenzt an Wasser, nicht an Land.
                // Palmen meist am Wasser: mindestens die Hälfte der Palmenhaine (zusammenhängende
                // Wälderkacheln) steht in 6 Kacheln am Wasser.
                int sandAmUfer = 0;
                var waldkacheln = alle.Where(p => map.GetTile(p.Item1, p.Item2) is { Type: TileType.Forest }).ToList();
                int haine = 0, haineAmWasser = 0;
                var besucht = new HashSet<(int, int)>();
                foreach (var start in waldkacheln)
                {
                    if (!besucht.Add(start)) continue;
                    var warte = new Queue<(int, int)>(new[] { start });
                    bool nahWasser = false;
                    while (warte.Count > 0 && !nahWasser)
                    {
                        var (x, y) = warte.Dequeue();
                        for (int dx = -6; dx <= 6 && !nahWasser; dx++)
                            for (int dy = -6; dy <= 6; dy++)
                                if (map.GetTile(x + dx, y + dy) is { Type: TileType.Water }) { nahWasser = true; break; }
                        if (nahWasser) continue;
                        for (int dx = -1; dx <= 1; dx++)
                            for (int dy = -1; dy <= 1; dy++)
                            {
                                if (dx == 0 && dy == 0) continue;
                                if (waldkacheln.Contains((x + dx, y + dy)) && besucht.Add((x + dx, y + dy)))
                                    warte.Enqueue((x + dx, y + dy));
                            }
                    }
                    haine++;
                    if (nahWasser) haineAmWasser++;
                }
                foreach (var (x, y) in alle)
                {
                    if (map.GetTile(x, y) is not { Type: TileType.Water }) continue;
                    for (int dx = -1; dx <= 1 && sandAmUfer == 0; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            if (map.GetTile(x + dx, y + dy) is { Type: TileType.Sand }) { sandAmUfer++; break; }
                        }
                }
                if (sandAmUfer > 0)
                    verstoesse.Add($"{wer}: Sand direkt am Wasser in Ägypten ({sandAmUfer} Wasserkacheln berühren Sand, erwartet: grünes Oasenufer)");
                if (haine > 0 && haineAmWasser < (haine + 1) / 2)
                    verstoesse.Add($"{wer}: zu wenige Palmen stehen am Wasser ({haineAmWasser} von {haine} Hainen in 6 Kacheln am Wasser, erwartet die Hälfte oder mehr)");
                break;
            case MapStyle.Wiking:
                if (wasser < total * 0.5)
                    verstoesse.Add($"{wer}: Wiking hat nur {wasser} Wasserkacheln ({wasser / total:P0}, erwartet mindestens 50 % — die Karte soll überwiegend Wasser sein)");
                if (wiese + sand < total * 0.15)
                    verstoesse.Add($"{wer}: Wiking hat nur {wiese + sand} Landkacheln (Wiese+Sand, {(wiese + sand) / total:P0}) — zu wenig Land für die Inseln");
                if (wald == 0)
                    verstoesse.Add($"{wer}: Wiking hat keinen Wald");
                if (fisch == 0)
                    verstoesse.Add($"{wer}: Wiking hat keinen Fisch an der Küste");
                // Inseln (Nutzer 2026-11-07: „Die Inseln müssen da komplett von Wasser umgeben sein und
                // man wird nur mit booten von einer zur nächsten insel kommen“): die Startinseln sind
                // verschiedene Landmassen, am Kartenrand liegt nur Wasser
                int insel1 = map.LandRegion(tc1.Value.X, tc1.Value.Y);
                int insel2 = map.LandRegion(tc2.Value.X, tc2.Value.Y);
                if (insel1 == 0 || insel2 == 0)
                    verstoesse.Add($"{wer}: ein Stadtzentrum steht auf keiner Landmasse (Insel 1: {insel1}, Insel 2: {insel2})");
                else if (insel1 == insel2)
                    verstoesse.Add($"{wer}: beide Stadtzentren stehen auf derselben Landmasse ({insel1}) - es gibt einen Landweg, die Inseln sind nicht von Wasser getrennt");
                // Inselzahl je Menügröße (Nutzer 2026-11-07: „die Anzahl inseln würde ich so zwischen
                // 4-12 halten“, „12 nur bei der grössten Karte“, „10 bei den anderen beiden“) - je
                // Größe drei frische Karten im 16:9-Format, gezählt werden alle Landmassen
                foreach (var groesse in new[] { MapSize.Standard, MapSize.Continent, MapSize.World })
                {
                    int hoechstens = groesse == MapSize.World ? 12 : 10;
                    var (bw, bh) = MapSizes.Dimensions(groesse, 16f / 9f);
                    var zahlen = new List<int>();
                    for (int n = 0; n < 3; n++)
                    {
                        var probe = new TileMap(bw, bh, 32, MapSettings.ForStyle(MapStyle.Wiking, groesse), MapStyle.Wiking);
                        var inseln = new HashSet<int>();
                        for (int x = 0; x < bw; x++)
                            for (int y = 0; y < bh; y++)
                                if (probe.LandRegion(x, y) is var r && r != 0) inseln.Add(r);
                        zahlen.Add(inseln.Count);
                    }
                    if (zahlen.Any(z => z < 4 || z > hoechstens))
                        verstoesse.Add($"{wer}: {groesse} ({bw}x{bh}) hat {string.Join(", ", zahlen)} Inseln, erwartet 4 bis {hoechstens}");
                    else
                        Console.WriteLine($"     Inseln {groesse} {bw}x{bh}: {string.Join(", ", zahlen)}");
                }
                // Tiere (Nutzer 2026-11-07: „achte darauf das auf den inseln nicht zu viele Tiere sind“):
                // je Landkachel höchstens 1,3-mal so viele wie auf Europa - je drei Standardkarten
                {
                    var (sw, sh) = MapSizes.Dimensions(MapSize.Standard, 16f / 9f);
                    (double Dichte, string Text) Tiere(MapStyle stil)
                    {
                        int tiere = 0, land = 0;
                        var arten = new Dictionary<FoodSource, int>();
                        for (int n = 0; n < 3; n++)
                        {
                            var probe = new TileMap(sw, sh, 32, MapSettings.ForStyle(stil, MapSize.Standard), stil);
                            for (int x = 0; x < sw; x++)
                                for (int y = 0; y < sh; y++)
                                {
                                    var kt = probe.GetTile(x, y);
                                    if (kt.Type != TileType.Water) land++;
                                    if (kt.Food.IsWild())   // WT: auch Krokodil und Schlange
                                    {
                                        tiere++;
                                        arten[kt.Food] = arten.GetValueOrDefault(kt.Food) + 1;
                                    }
                                }
                        }
                        double d = tiere * 1000.0 / Math.Max(1, land);
                        return (d, $"{d:0.0} je 1000 Landkacheln ({string.Join(", ", arten.OrderBy(a => a.Key.ToString()).Select(a => $"{a.Key} {a.Value / 3.0:0}"))} je Karte)");
                    }
                    var europa = Tiere(MapStyle.Europa);
                    var wiking = Tiere(MapStyle.Wiking);
                    if (wiking.Dichte > europa.Dichte * 1.3)
                        verstoesse.Add($"{wer}: zu viele Tiere auf den Inseln - Wiking {wiking.Text}, Europa {europa.Text}");
                    else
                        Console.WriteLine($"     Tiere Wiking {wiking.Text}; Europa {europa.Text}");
                }
                int randLand = alle.Count(q => (q.Item1 == 0 || q.Item2 == 0 || q.Item1 == map.Width - 1 || q.Item2 == map.Height - 1)
                                               && map.GetTile(q.Item1, q.Item2) is { Type: not TileType.Water });
                if (randLand > 0)
                    verstoesse.Add($"{wer}: {randLand} Landkacheln am Kartenrand - die Inseln sollen ganz von Wasser umgeben sein");
                // Jede Startinsel trägt Holz, Stein und Gold und hat einen Hafenplatz am Ufer
                foreach (var (name, insel, mitte) in new[] { ("Spieler 1", insel1, tc1.Value), ("Spieler 2", insel2, tc2.Value) })
                {
                    if (insel == 0) continue;
                    foreach (var (rohstoff, art) in new[] { ("Holz", TileType.Forest), ("Stein", TileType.Mountain), ("Gold", TileType.GoldMine) })
                    {
                        if (!alle.Any(q => map.GetTile(q.Item1, q.Item2) is { } kt && kt.Type == art && map.LandRegion(q.Item1, q.Item2) == insel))
                        {
                            verstoesse.Add($"{wer}: auf der Startinsel von {name} gibt es kein {rohstoff}");
                            // Textbild der Startinsel: . Wasser, g Wiese, s Sand, W Wald, M Stein, G Gold, T Stadtzentrum
                            var zeilen = new List<string>();
                            for (int y = Math.Max(0, mitte.Y - 12); y <= Math.Min(map.Height - 1, mitte.Y + 12); y++)
                                zeilen.Add(new string(Enumerable.Range(Math.Max(0, mitte.X - 12), Math.Min(map.Width - 1, mitte.X + 12) - Math.Max(0, mitte.X - 12) + 1)
                                    .Select(x => map.GetTile(x, y) is not { } kt ? ' ' : !string.IsNullOrEmpty(kt.Building) ? 'T'
                                        : kt.Type switch { TileType.Water => '.', TileType.Grassland => 'g', TileType.Sand => 's', TileType.Forest => 'W', TileType.Mountain => 'M', TileType.GoldMine => 'G', _ => '?' })
                                    .ToArray()));
                            Console.WriteLine($"     Startinsel {name} um {mitte}:\n       " + string.Join("\n       ", zeilen));
                        }
                    }
                    bool hafen = false;
                    for (int x = mitte.X - 26; x <= mitte.X + 26 && !hafen; x++)
                        for (int y = mitte.Y - 26; y <= mitte.Y + 26 && !hafen; y++)
                            if (map.CanPlaceDock(x, y, 3)
                                && Enumerable.Range(0, 3).Any(i => map.IsWalkable(x + i, y - 1) && map.LandRegion(x + i, y - 1) == insel
                                                                  || map.IsWalkable(x + i, y + 3) && map.LandRegion(x + i, y + 3) == insel
                                                                  || map.IsWalkable(x - 1, y + i) && map.LandRegion(x - 1, y + i) == insel
                                                                  || map.IsWalkable(x + 3, y + i) && map.LandRegion(x + 3, y + i) == insel))
                                hafen = true;
                    if (!hafen)
                        verstoesse.Add($"{wer}: an der Startinsel von {name} ist kein Platz für einen Hafen");
                }
                break;
            default: // Europa bleibt die Referenz: überwiegend Wiese, Wald und Schafe da
                if (wiese < total * 0.5)
                    verstoesse.Add($"{wer}: Europa hat nur {wiese} Wiesenkacheln ({wiese / total:P0}, erwartet mindestens 50 %)");
                if (wald == 0)
                    verstoesse.Add($"{wer}: die Europa-Referenz hat keinen Wald");
                if (schafe == 0)
                    verstoesse.Add($"{wer}: die Europa-Referenz hat keine Schafe");
                break;
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {MapStyles.Name(style)} — Sand {sand / total:P0}, Wasser {wasser / total:P0}, Wiese {wiese / total:P0}, Wald {wald}, Schafe {schafe}, Fisch {fisch}");
    }
}
