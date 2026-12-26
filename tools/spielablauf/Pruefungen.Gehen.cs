using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Simulation;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Gehen (C7v, H2): ein Dorfbewohner, der zwölf Kacheln weit geschickt wird, fährt an
    // statt mit vollem Tempo loszuspringen, tritt nie auf eine Kachel, die er nicht
    // betreten darf, kommt an und geht dabei nicht weiter als der Weg der Wegsuche -
    // über freies Land gerade statt im Zickzack der Kachelmitten. Die Laufbilder folgen
    // der Strecke: acht Gehphasen je Doppelschritt (C4m), jede ein Viertel einer Schrittlänge.
    internal static void Gehen(List<string> verstoesse)
    {
        const string wer = "Gehen";
        int vorher = verstoesse.Count;

        // Laufbilder nach Strecke
        var w = new Welt();
        int Phase(float gelaufen) => (int)w.Call("VillagerWalkPhase", gelaufen);
        float schritt = Gait.VILLAGER_STRIDE;
        var folge = new List<int>();
        for (float s = 0f; s < 4f * schritt; s += schritt / 40f)
        {
            int p = Phase(s);
            if (folge.Count == 0 || folge[^1] != p) folge.Add(p);
        }
        var sollFolge = Enumerable.Range(0, 8).Concat(Enumerable.Range(0, 8)).Append(0).ToList();
        if (!folge.SequenceEqual(sollFolge))
            verstoesse.Add($"{wer}: Laufbilder über zwei Doppelschritte {string.Join(",", folge)} statt {string.Join(",", sollFolge)}");
        // Die Füße rutschen nicht: die Schrittlänge ist die der Gehphasen aus tools/bilder/gang.py
        if (MathF.Abs(schritt - 5.06f) > 0.01f)
            verstoesse.Add($"{wer}: Schrittlänge {schritt} Welteinheiten statt 5,06 wie in den Gehphasen");

        // Ein Gang über zwölf Kacheln
        var v = w.Dorfbewohner().First();
        var ziel = w.FreieKachel(v, 12);
        var start = v.Position;
        var weg = w.Map.FindPath(start, w.Map.GridToWorld(ziel));
        float wegLaenge = 0f;
        var vorigerPunkt = start;
        foreach (var punkt in weg)
        {
            wegLaenge += Vector2.Distance(vorigerPunkt, punkt);
            vorigerPunkt = punkt;
        }
        w.Waehle(new List<Unit> { v });
        w.Linksklick(w.Map.GridToWorld(ziel));
        float voll = v.MovementSpeed * 40f * Welt.Dt;   // volle Strecke je Schritt
        float erstes = -1f, gelaufen = 0f;
        var zuletzt = v.Position;
        string fehltritt = null;
        float dauer = w.LaufeBis(() =>
        {
            float d = Vector2.Distance(zuletzt, v.Position);
            if (erstes < 0f && d > 0f) erstes = d;
            gelaufen += d;
            zuletzt = v.Position;
            var c = w.Map.WorldToGrid(v.Position);
            if (fehltritt == null && !w.Map.IsWalkable((int)c.X, (int)c.Y))
                fehltritt = $"({(int)c.X},{(int)c.Y}) {w.Map.GetTile((int)c.X, (int)c.Y)?.Type}";
            return v.State == UnitState.Idle;
        }, 60);
        if (v.State != UnitState.Idle)
            verstoesse.Add($"{wer}: nach {dauer:0} s noch nicht angekommen");
        if (fehltritt != null)
            verstoesse.Add($"{wer}: tritt unterwegs auf die Kachel {fehltritt}");
        if (erstes < 0f || erstes > 0.4f * voll)
            verstoesse.Add($"{wer}: im ersten Bild {erstes:0.00} Welteinheiten, volles Tempo wären {voll:0.00} - er fährt nicht an");
        if (weg.Count > 0 && gelaufen > wegLaenge + 2f)
            verstoesse.Add($"{wer}: {gelaufen:0} Welteinheiten gegangen, der Weg der Wegsuche ist nur {wegLaenge:0} lang");
        if (Vector2.Distance(v.Position, w.Map.GridToWorld(ziel)) > 16f)
            verstoesse.Add($"{wer}: steht {Vector2.Distance(v.Position, w.Map.GridToWorld(ziel)):0} Welteinheiten neben dem Ziel");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Laufbilder nach Strecke, fährt an, {gelaufen:0} statt {wegLaenge:0} Welteinheiten, nur begehbare Kacheln, {dauer:0.0} s");
    }

    // Gangbild (C7w): solange ein Tier unterwegs ist, wechseln die Laufbilder in der
    // Folge Schritt, Stand, Gegenschritt, Stand - WALK_CYCLES_PER_STEP Durchgänge je
    // Kachelschritt -, ein stehendes Tier zeigt sein Standbild.
    internal static void Gangbild(List<string> verstoesse)
    {
        const string wer = "Gangbild";
        int vorher = verstoesse.Count;
        var w = new Welt();
        int Phase(float glide) => (int)w.Call("WalkPhase", glide);
        if (Phase(0f) != -1)
            verstoesse.Add($"{wer}: ein stehendes Tier zeigt das Laufbild {Phase(0f)} statt seines Standbilds");
        var folge = new List<int>();
        for (float g = TileMap.WILD_STEP_SECONDS; g > 0f; g -= 1f / 60f)
        {
            int p = Phase(g);
            if (folge.Count == 0 || folge[^1] != p) folge.Add(p);
        }
        int zyklen = (int)SpielTyp.Beide.GetField("WALK_CYCLES_PER_STEP", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        var soll = Enumerable.Range(0, 4 * zyklen).Select(i => i % 4).ToList();
        if (zyklen < 1 || !folge.SequenceEqual(soll))
            verstoesse.Add($"{wer}: Laufbilder im Schritt {string.Join(",", folge)} statt {string.Join(",", soll)}");
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {zyklen} Durchgänge Schritt, Stand, Gegenschritt, Stand je Kachelschritt, im Stand das Standbild");
    }

    // Ein Dorfbewohner läuft zu einem Ziel, das hinter einem 4×4-Gebäude liegt.
    // Der Weg darf keine der Kacheln des Gebäudes kreuzen.
    internal static void NichtDurchGebaeude(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, nicht durch Gebäude";
        var tc = w.Map.Buildings.FirstOrDefault(b => b.Core.BuildingType == BuildingType.TownCenter && b.OwnerId == 0);
        if (tc == null)
        {
            verstoesse.Add($"{wer}: kein Stadtzentrum gefunden");
            return;
        }
        var v = w.Dorfbewohner().First();
        // Start: eine freie Kachel in der Nähe, die nicht das TC selbst ist
        int sx = tc.X + tc.Width + 2, sy = tc.Y + 2;
        if (!w.Map.IsWalkable(sx, sy) || w.Map.GetTile(sx, sy)?.Building != null)
        {
            // Fallback: eine freie Kachel im 8er-Umkreis
            bool frei = false;
            for (int r = 1; r <= 8 && !frei; r++)
                for (int dx = -r; dx <= r && !frei; dx++)
                    for (int dy = -r; dy <= r && !frei; dy++)
                    {
                        int fx = tc.X + tc.Width + dx + 1, fy = tc.Y + dy + 1;
                        if (w.Map.IsWalkable(fx, fy) && w.Map.GetTile(fx, fy)?.Building == null)
                        {
                            sx = fx; sy = fy; frei = true;
                        }
                    }
            if (!frei)
            {
                verstoesse.Add($"{wer}: keine freie Startkachel neben dem Stadtzentrum");
                return;
            }
        }
        // GridToWorld(X, Y) liegt in der Mitte der Kachel (X, Y) — keine +0.5 daz,
        // das wäre eine ganze Kachel weiter.
        v.Position = w.Map.GridToWorld(new Vector2(sx, sy));
        // Ziel: 2 Kacheln hinter dem TC (von Start aus gesehen)
        int tx = tc.X - 2, ty = tc.Y + 2;
        if (w.Map.GetTile(tx, ty) == null)
        {
            verstoesse.Add($"{wer}: Zielkachel außer Karte");
            return;
        }
        // Pfad berechnen
        var weg = w.Map.FindPath(v.Position, w.Map.GridToWorld(new Vector2(tx, ty)));
        if (weg.Count == 0)
        {
            verstoesse.Add($"{wer}: kein Pfad (unreichbar) - das ist erlaubt, aber nicht der Fall hier");
            return;
        }
        // Jede Kachel auf dem Pfad muss auf freier Kachel liegen oder zumindest
        // auf Wiese/Wald/Mine sein — nie das TC (oder jedes andere 4×4-Gebäude)
        var gebaeudeKacheln = new HashSet<(int, int)>();
        var tcKacheln = new HashSet<(int, int)>();
        for (int by = 0; by < w.Map.Height; by++)
            for (int bx = 0; bx < w.Map.Width; bx++)
            {
                if (w.Map.GetTile(bx, by)?.Building != null)
                    tcKacheln.Add((bx, by));
            }
        foreach (var punkt in weg)
        {
            var g = w.Map.WorldToGrid(punkt);
            if (tcKacheln.Contains(((int)g.X, (int)g.Y)))
            {
                verstoesse.Add($"{wer}: Pfad kreuzt eine Kachel des Stadtzentrums ({(int)g.X},{(int)g.Y})");
                return;
            }
        }
        Console.WriteLine($"  ok  {wer}: {weg.Count} Wegpunkte, keiner kreuzt das TC");
    }
}
