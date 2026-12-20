using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Ein Dörfler läuft zu einer Kachel, die hinter einem See liegt — der Pfad
    // darf keine Wasserkachel kreuzen.
    internal static void NichtDurchWasser(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, nicht durch Wasser";
        var v = w.Dorfbewohner().First();
        // Ein See finden, der an zwei gegenüberliegenden Seiten Land hat —
        // dann gibt es garantiert einen Umlaufweg, und der muss um den See
        // rum (und keinesfalls hinein).
        int wx = -1, wy = -1;
        for (int x = 2; x < w.Map.Width - 2 && wx < 0; x++)
            for (int y = 2; y < w.Map.Height - 2 && wx < 0; y++)
            {
                var t = w.Map.GetTile(x, y);
                if (t?.Type != TileType.Water) continue;
                bool n = w.Map.IsWalkable(x, y - 1) && w.Map.GetTile(x, y - 1)?.Building == null;
                bool s = w.Map.IsWalkable(x, y + 1) && w.Map.GetTile(x, y + 1)?.Building == null;
                if (n && s) { wx = x; wy = y; }
            }
        if (wx < 0)
        {
            verstoesse.Add($"{wer}: kein See mit Land auf zwei Seiten gefunden");
            return;
        }
        // Start: eine freie Kachel direkt nördlich des Sees.
        int sx = wx, sy = wy - 1;
        if (!w.Map.IsWalkable(sx, sy))
        {
            bool frei = false;
            for (int r = 1; r <= 6 && !frei; r++)
                for (int dx = -r; dx <= r && !frei; dx++)
                {
                    int fx = wx + dx, fy = wy - r;
                    if (fx >= 0 && fy >= 0 && fx < w.Map.Width && fy < w.Map.Height
                        && w.Map.IsWalkable(fx, fy) && w.Map.GetTile(fx, fy)?.Building == null)
                    {
                        sx = fx; sy = fy; frei = true;
                    }
                }
            if (!frei)
            {
                verstoesse.Add($"{wer}: keine freie Kachel nördlich des Sees");
                return;
            }
        }
        // GridToWorld(X, Y) liegt in der Mitte der Kachel (X, Y) — keine +0.5,
        // das wäre eine ganze Kachel weiter und die Prüfgeometrie würde verrutschen.
        v.Position = w.Map.GridToWorld(new Vector2(sx, sy));
        // Ziel: direkt südlich des Sees, ebenfalls frei.
        int tx = wx, ty = wy + 1;
        if (!w.Map.IsWalkable(tx, ty))
        {
            bool frei = false;
            for (int r = 1; r <= 6 && !frei; r++)
                for (int dx = -r; dx <= r && !frei; dx++)
                {
                    int fx = wx + dx, fy = wy + r;
                    if (fx >= 0 && fy >= 0 && fx < w.Map.Width && fy < w.Map.Height
                        && w.Map.IsWalkable(fx, fy) && w.Map.GetTile(fx, fy)?.Building == null)
                    {
                        tx = fx; ty = fy; frei = true;
                    }
                }
            if (!frei)
            {
                verstoesse.Add($"{wer}: keine freie Kachel südlich des Sees");
                return;
            }
        }
        var weg = w.Map.FindPath(v.Position, w.Map.GridToWorld(new Vector2(tx, ty)));
        var wasser = new HashSet<(int, int)>();
        for (int y = 0; y < w.Map.Height; y++)
            for (int x = 0; x < w.Map.Width; x++)
                if (w.Map.GetTile(x, y)?.Type == TileType.Water)
                    wasser.Add((x, y));

        // 1) Direktes Ziel im Wasser: A* darf keinen Weg hinfinden — Wasser ist
        //    für die Wegsuche gesperrt.
        var zumWasser = w.Map.FindPath(v.Position, w.Map.GridToWorld(new Vector2(wx, wy)));
        if (zumWasser.Count != 0)
        {
            verstoesse.Add($"{wer}: A* findet {zumWasser.Count} Wegpunkte direkt in den See ({wx},{wy}) — Wasser müsste gesperrt sein");
            return;
        }

        // 2) Umlaufweg von Nord- zu Südufer: darf es geben, aber nur über Land.
        //    Gibt es ihn nicht, ist das erlaubt — der See trennt zwei Land-
        //    massen (Karten 1/2 haben breite Seen).
        if (weg.Count > 0)
        {
            for (int i = 0; i < weg.Count; i++)
            {
                var g = w.Map.WorldToGrid(weg[i]);
                if (wasser.Contains(((int)g.X, (int)g.Y)))
                {
                    verstoesse.Add($"{wer}: Umlaufweg kreuzt Wasserkachel ({(int)g.X},{(int)g.Y}) an Wegpunkt {i}");
                    return;
                }
            }
            Console.WriteLine($"  ok  {wer}: Umlaufweg {weg.Count} Punkte, keiner im Wasser; kein Weg direkt ins Wasser");
        }
        else
        {
            Console.WriteLine($"  ok  {wer}: See trennt beide Ufer voneinander — kein Weg, auch keiner durch Wasser");
        }
    }

    // Trampelpfade (G5): wer eine Kachel betritt, tritt sie aus (TileMap.Trample). Ein
    // Dorfbewohner läuft zwölfmal zwischen zwei Kacheln hin und her; der Ablauf zählt
    // selbst, wie oft er welche Kachel betritt. Jede Kachel ist danach so ausgetreten,
    // wie es ihren Schritten entspricht, abzüglich dessen, was in der Zeit nachwuchs -
    // und keine, die er nicht betreten hat. Ohne Verkehr vergehen Tritte, aus denen
    // noch kein Pfad wurde, gleichmäßig, in WEAR_REGROW_SECONDS ganz; ein Pfad bleibt (G15).
    internal static void Pfad(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, Trampelpfad";
        int vorher = verstoesse.Count;
        var v = w.Dorfbewohner().First();
        var start = w.Map.WorldToGrid(v.Position);
        var ziel = w.FreieKachel(v, 10);
        w.Waehle(new List<Unit> { v });
        var schritte = new Dictionary<(int, int), int>();
        var zuletzt = ((int)start.X, (int)start.Y);
        float dauer = 0f;
        for (int lauf = 0; lauf < 12; lauf++)
        {
            w.Linksklick(w.Map.GridToWorld(lauf % 2 == 0 ? ziel : start));
            dauer += w.LaufeBis(() =>
            {
                var c = w.Map.WorldToGrid(v.Position);
                var kachel = ((int)c.X, (int)c.Y);
                if (kachel != zuletzt)
                {
                    schritte[kachel] = schritte.GetValueOrDefault(kachel) + 1;
                    zuletzt = kachel;
                }
                return v.State == UnitState.Idle;
            }, 60);
        }

        var abgenutzt = new List<Tile>();
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
                if (w.Map.GetTile(x, y).Wear > 0f)
                    abgenutzt.Add(w.Map.GetTile(x, y));
        float nachgewachsen = dauer / TileMap.WEAR_REGROW_SECONDS;
        foreach (var (kachel, n) in schritte)
        {
            var t = w.Map.GetTile(kachel.Item1, kachel.Item2);
            float soll = MathF.Min(1f, n * TileMap.WEAR_PER_STEP);
            if (t.Wear > soll + 0.001f || t.Wear < soll - nachgewachsen - 0.001f)
            {
                verstoesse.Add($"{wer}: ({t.X},{t.Y}) {n}-mal betreten, Abnutzung {t.Wear:0.000} statt {soll - nachgewachsen:0.000} bis {soll:0.000}");
                break;
            }
        }
        foreach (var t in abgenutzt.Where(t => !schritte.ContainsKey((t.X, t.Y))).Take(3))
            verstoesse.Add($"{wer}: Kachel ({t.X},{t.Y}) ist ausgetreten ({t.Wear:0.00}), obwohl niemand sie betreten hat");
        int oft = schritte.Count(s => s.Value >= 10);
        if (oft == 0)
            verstoesse.Add($"{wer}: keine Kachel zehnmal betreten - der Dorfbewohner lief nicht hin und her");
        int pfad = abgenutzt.Count(t => t.Wear >= 0.4f);

        var stand = abgenutzt.ToDictionary(t => t, t => t.Wear);
        var pfade = abgenutzt.Where(t => t.IsPath).ToList();
        w.Map.RegrowGrass(TileMap.WEAR_REGROW_SECONDS / 2f);
        foreach (var (t, wear) in stand)
        {
            float erwartet = pfade.Contains(t) ? wear : MathF.Max(0f, wear - 0.5f);
            if (MathF.Abs(t.Wear - erwartet) > 0.001f)
            {
                verstoesse.Add($"{wer}: nach halber Nachwachszeit {t.Wear:0.000} statt {erwartet:0.000} auf ({t.X},{t.Y})"
                               + (pfade.Contains(t) ? " - ein Pfad bleibt (G15)" : ""));
                break;
            }
        }
        w.Map.RegrowGrass(TileMap.WEAR_REGROW_SECONDS);
        if (abgenutzt.Any(t => !pfade.Contains(t) && t.Wear > 0f))
            verstoesse.Add($"{wer}: nach voller Nachwachszeit noch Tritte ohne Pfad übrig");
        if (pfade.Count == 0)
            verstoesse.Add($"{wer}: kein Pfad entstanden, obwohl {oft} Kacheln zehnmal betreten wurden");
        else if (pfade.Any(t => t.Wear != stand[t] || !t.IsPath))
            verstoesse.Add($"{wer}: ein Pfad wuchs wieder zu");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {abgenutzt.Count} Kacheln ausgetreten, {pfad} davon als Pfad, nur auf dem Weg; "
                              + $"Tritte ohne Pfad wachsen zu, {pfade.Count} Pfadkacheln bleiben");
    }
}
