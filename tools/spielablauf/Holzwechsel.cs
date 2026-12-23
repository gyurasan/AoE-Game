using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using GatherJob = AoE.Core.Economy.GatherJob;
using CorePosition = AoE.Core.Entities.Position;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

/// <summary>
/// Gruppe holzwechsel (Nutzer 2026-12-22: „die holzfäller haben einfach aufgehört holz zu Sammelen. Immer
/// wieder auch an verschiedenen Stellen"): eine Waldkachel wird leer, die nächste liegt daneben - in jeder der
/// acht Richtungen, der Dorfbewohner kommt von jeder der acht Seiten. Er muss dort weiterschlagen. Früher
/// brach der Auftrag ab, wenn er schon in der Kachel des neuen Arbeitspunkts stand: der leere Weg galt als
/// „unerreichbar".
/// </summary>
static class Holzwechsel
{
    static readonly (int X, int Y)[] Acht = { (-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1) };

    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Holzwechsel";
        var w = new Welt();
        var m = w.Map;
        var v = w.Dorfbewohner().First();
        foreach (var u in m.Units.Where(u => u != v).ToList())
            m.Units.Remove(u);

        // Eine Lichtung von 11 x 11 Kacheln ohne Gebäude und Wasser, möglichst nah am Dorfbewohner
        const int r = 5;
        var start = m.WorldToGrid(v.Position);
        var mitte = Enumerable.Range(r + 1, m.Width - 2 * r - 2)
            .SelectMany(x => Enumerable.Range(r + 1, m.Height - 2 * r - 2).Select(y => (X: x, Y: y)))
            .Where(c => Feld(c.X, c.Y, r).All(k => m.IsWalkable(k.X, k.Y)))
            .OrderBy(c => Vector2.Distance(new Vector2(c.X, c.Y), start)).Cast<(int X, int Y)?>().FirstOrDefault();
        if (mitte is not { } a)
        {
            Console.WriteLine($"  ok  {wer}: übersprungen, keine freie Lichtung auf dieser Karte");
            return;
        }

        int gut = 0;
        var schlecht = new List<string>();
        foreach (var b in Acht)
        foreach (var seite in Acht)
        {
            foreach (var (x, y) in Feld(a.X, a.Y, r))
            {
                var t = m.GetTile(x, y);
                t.Type = TileType.Grassland;
                t.ResourceType = null;
                t.ResourceAmount = 0;
                t.Food = FoodSource.None;
                t.Animal = null;
            }
            Wald(m, a.X, a.Y, 2);
            Wald(m, a.X + b.X, a.Y + b.Y, 100);
            m.InvalidateNavigation();

            v.Path.Clear();
            v.Position = m.GridToWorld(new Vector2(a.X + 3 * seite.X, a.Y + 3 * seite.Y));
            v.Job = new GatherJob(0, Resource.Wood, new CorePosition(a.X, a.Y));
            w.Call("FollowJob", v);
            bool AmZiel() => v.Job is { } j && v.State == UnitState.Gathering
                             && j.Source.X == a.X + b.X && j.Source.Y == a.Y + b.Y;
            w.LaufeBis(() => AmZiel() || v.Job == null, 30f);
            if (AmZiel())
                gut++;
            else
                schlecht.Add($"nächste ({b.X},{b.Y}), kam von ({seite.X},{seite.Y}): {(v.Job == null ? "untätig" : $"{v.State}")}");
        }
        if (schlecht.Count > 0)
            verstoesse.Add($"{wer}: in {schlecht.Count} von {gut + schlecht.Count} Fällen schlägt der Holzfäller an der nächsten "
                + $"Waldkachel nicht weiter - {string.Join("; ", schlecht.Take(4))}");
        else
            Console.WriteLine($"  ok  {wer}: in allen {gut} Fällen geht es an der nächsten Waldkachel weiter");
    }

    static IEnumerable<(int X, int Y)> Feld(int mx, int my, int r)
        => Enumerable.Range(mx - r, 2 * r + 1).SelectMany(x => Enumerable.Range(my - r, 2 * r + 1).Select(y => (x, y)));

    static void Wald(TileMap m, int x, int y, int menge)
    {
        var t = m.GetTile(x, y);
        t.Type = TileType.Forest;
        t.ResourceType = Resource.Wood;
        t.ResourceStart = menge;
        t.ResourceAmount = menge;
    }
}
