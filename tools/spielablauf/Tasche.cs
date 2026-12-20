using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe tasche (Bugliste 2026-12-20, Punkt 1): Gebäude schließen am Stadtzentrum vier Kacheln ein, so
/// wie in der Partie (Schießstand, Bergbaulager, zwei Häuser, Kaserne). Ein neuer Dorfbewohner erscheint
/// trotzdem draußen, nicht in der Tasche - SpawnCell nimmt nur Kacheln, von denen ein Weg hinausführt.
/// </summary>
static class Tasche
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Tasche";
        var w = new Welt();
        var tc = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
        int tx = tc.X, ty = tc.Y;
        var tasche = new[] { (tx, ty - 2), (tx, ty - 1), (tx + 1, ty - 1), (tx + 2, ty - 1) };
        // (x, y, Größe) wie in der Partie, relativ zum Stadtzentrum (101,52)
        var bauten = new[] { (tx - 3, ty - 2, 3), (tx - 1, ty - 4, 2), (tx + 1, ty - 3, 2), (tx + 3, ty - 2, 2),
                             (tx + 4, ty, 3) };
        var frei = tasche.Concat(bauten.SelectMany(b => Kacheln(b.Item1, b.Item2, b.Item3))).ToList();
        var besetzt = frei.Where(c => !w.Map.IsWalkable(c.Item1, c.Item2)).ToList();
        if (besetzt.Count > 0)
        {
            Console.WriteLine($"  ok  {wer}: übersprungen, Kachel {besetzt[0]} am Stadtzentrum ist nicht frei");
            return;
        }
        foreach (var (x, y, s) in bauten)
            w.Map.AddBuilding(x, y, "Haus", 0, s);
        foreach (var (x, y, s) in bauten)
            if (Kacheln(x, y, s).Any(c => w.Map.IsWalkable(c.Item1, c.Item2)))
            {
                verstoesse.Add($"{wer}: Aufbau falsch - das Gebäude bei ({x},{y}) sperrt seine Grundfläche nicht");
                return;
            }
        foreach (var (x, y) in tasche)
            if (!w.Map.IsWalkable(x, y))
            {
                verstoesse.Add($"{wer}: Aufbau falsch - Taschenkachel ({x},{y}) ist nach dem Bauen nicht begehbar");
                return;
            }
        // Die eigenen Einheiten aus dem Umkreis nehmen, damit nichts die Kacheln belegt
        foreach (var u in w.Map.Units.Where(u => u.OwnerId == 0))
            u.Position = new Vector2((tx + 1.5f) * w.Map.TileSize, (ty + 30.5f) * w.Map.TileSize);

        var zelle = (Vector2?)w.Call("SpawnCell", tc);
        if (zelle is not { } z)
            verstoesse.Add($"{wer}: SpawnCell findet keine Kachel, obwohl draußen Platz ist");
        else if (tasche.Contains(((int)z.X, (int)z.Y)))
            verstoesse.Add($"{wer}: SpawnCell setzt die neue Einheit auf ({z.X},{z.Y}) - mitten in die zugebaute Tasche");

        int vorher = w.Map.Units.Count;
        bool gesetzt = (bool)w.Call("Spawn", tc, UnitType.Villager, w.P1);
        var neu = w.Map.Units.Skip(vorher).FirstOrDefault();
        if (!gesetzt || neu is null)
            verstoesse.Add($"{wer}: der fertige Dorfbewohner erscheint nicht (Spawn {gesetzt})");
        else
        {
            var g = w.Map.WorldToGrid(neu.Position);
            if (tasche.Contains(((int)g.X, (int)g.Y)))
                verstoesse.Add($"{wer}: der neue Dorfbewohner steht auf ({g.X},{g.Y}) in der Tasche");
            else if (zelle is { } z2)
                Console.WriteLine($"  ok  {wer}: Tasche bei ({tx},{ty - 2}) bis ({tx + 2},{ty - 1}) zu, neuer Dorfbewohner auf ({g.X},{g.Y}), SpawnCell ({z2.X},{z2.Y})");
        }
    }

    static IEnumerable<(int, int)> Kacheln(int x, int y, int s)
    {
        for (int dx = 0; dx < s; dx++)
            for (int dy = 0; dy < s; dy++)
                yield return (x + dx, y + dy);
    }
}
