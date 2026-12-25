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

    // Arbeitswege (Nutzer 2026-12-25: „nur von Gebäude zu Gebäude“ und wo „die Dorfbewohner wirklich häufig ablaufen“):
    // Bloßes Laufen hinterlässt nichts. Bringen Dorfbewohner oft genug Holz aus derselben Ecke zum Stadtzentrum, entsteht
    // ein zusammenhängender Pfad vom Wald bis ans Stadtzentrum, und jedes Stück Pfad führt an ein Gebäude.
    internal static void Pfad(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, Arbeitsweg";
        int vorher = verstoesse.Count;
        var leute = w.Dorfbewohner().ToList();
        var v = leute[0];
        List<Tile> wege() => (from x in Enumerable.Range(0, w.Map.Width)
                              from y in Enumerable.Range(0, w.Map.Height)
                              let t = w.Map.GetTile(x, y)
                              where t.IsPath || t.RoadLevel > 0
                              select t).ToList();

        // 1) Zwölfmal hin und her laufen: kein Pfad
        var start = w.Map.WorldToGrid(v.Position);
        var ziel = w.FreieKachel(v, 10);
        w.Waehle(new List<Unit> { v });
        for (int lauf = 0; lauf < 12; lauf++)
        {
            w.Linksklick(w.Map.GridToWorld(lauf % 2 == 0 ? ziel : start));
            w.LaufeBis(() => v.State == UnitState.Idle, 60);
        }
        if (wege().Count > 0)
            verstoesse.Add($"{wer}: bloßes Laufen hinterließ {wege().Count} Pfadkacheln");

        // 2) Holz aus dem nächsten Wald, der weit genug weg ist
        var haus = w.Map.Buildings.First(b => b.OwnerId == 0);
        float weit(Tile t) => MathF.Max(MathF.Max(haus.X - t.X, t.X - (haus.X + haus.Width - 1)),
                                        MathF.Max(haus.Y - t.Y, t.Y - (haus.Y + haus.Height - 1)));
        Tile wald = null;
        for (int x = 1; x < w.Map.Width - 1; x++)
            for (int y = 1; y < w.Map.Height - 1; y++)
            {
                var t = w.Map.GetTile(x, y);
                if (t.Type != TileType.Forest || weit(t) < 7 || (wald != null && weit(t) >= weit(wald))) continue;
                if (!w.Map.CanCarryRoad(x + 1, y) && !w.Map.CanCarryRoad(x - 1, y) && !w.Map.CanCarryRoad(x, y + 1) && !w.Map.CanCarryRoad(x, y - 1)) continue;
                if (w.Map.FindPath(v.Position, w.Map.GridToWorld(w.Map.CanCarryRoad(x + 1, y) ? new Vector2(x + 1, y)
                        : w.Map.CanCarryRoad(x - 1, y) ? new Vector2(x - 1, y) : w.Map.CanCarryRoad(x, y + 1) ? new Vector2(x, y + 1) : new Vector2(x, y - 1))).Count == 0) continue;
                wald = t;
            }
        if (wald == null)
        {
            verstoesse.Add($"{wer}: kein erreichbarer Wald mindestens sieben Kacheln vom Stadtzentrum");
            return;
        }
        w.Map.RestoreExplored(0, new string('1', w.Map.Width * w.Map.Height));   // auf Unerforschtes hieße der Klick nur Laufen
        w.Waehle(leute);
        w.Linksklick(w.Map.GridToWorld(new Vector2(wald.X, wald.Y)));
        float dauer = w.LaufeBis(() => wege().Count > 0, 1500);
        var pfade = wege();
        if (pfade.Count == 0)
        {
            verstoesse.Add($"{wer}: nach {dauer:0} s Holz vom Wald ({wald.X},{wald.Y}) kein Pfad zum Stadtzentrum "
                           + $"({string.Join(", ", leute.Select(l => l.State))})");
            return;
        }

        // 3) Jedes zusammenhängende Stück berührt ein Gebäude und reicht bis in die Nähe des Waldes
        var offen = new HashSet<(int X, int Y)>(pfade.Select(t => (t.X, t.Y)));
        while (offen.Count > 0)
        {
            var stueck = new List<(int X, int Y)> { offen.First() };
            offen.Remove(stueck[0]);
            for (int i = 0; i < stueck.Count; i++)
                foreach (var n in new[] { (stueck[i].X + 1, stueck[i].Y), (stueck[i].X - 1, stueck[i].Y), (stueck[i].X, stueck[i].Y + 1), (stueck[i].X, stueck[i].Y - 1) })
                    if (offen.Remove(n)) stueck.Add(n);
            if (!stueck.Any(k => w.Map.Buildings.Any(b => k.X >= b.X - 1 && k.X <= b.X + b.Width && k.Y >= b.Y - 1 && k.Y <= b.Y + b.Height)))
                verstoesse.Add($"{wer}: {stueck.Count} Pfadkacheln bei {stueck[0]} führen an kein Gebäude");
            if (!stueck.Any(k => Math.Max(Math.Abs(k.X - wald.X), Math.Abs(k.Y - wald.Y)) <= AoE.Core.Economy.GatherJob.SEARCH_RADIUS))
                verstoesse.Add($"{wer}: der Pfad bei {stueck[0]} reicht nicht bis zum Wald ({wald.X},{wald.Y})");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Laufen hinterlässt nichts; nach {dauer:0} s Holzfällen ein Pfad von {pfade.Count} Kacheln vom Wald zum Stadtzentrum");
    }
}
