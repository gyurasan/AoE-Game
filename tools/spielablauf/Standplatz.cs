using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using UnitState = AoE.Core.Entities.UnitState;

/// <summary>
/// Gruppe „standplatz" (2026-12-18): Ist der Standplatz neben dem Gegner versperrt (Baum, Gebäude, Wasser),
/// der Gegner selbst aber erreichbar, greift die Einheit trotzdem an - auf Befehl und wenn das erste Ziel
/// gefallen ist. Vorher ließ sie das Ziel fallen und stand untätig herum.
/// </summary>
static class Standplatz
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Standplatz";
        int faelle = 0, versperrt = 0, verworfen = 0, lebt = 0;
        var w = new Welt();
        TileMap.TestNoFog = true;
        try
        {
            var m = w.Map; float ts = m.TileSize;
            Vector2 Mitte(int x, int y) => new(x * ts + ts / 2, y * ts + ts / 2);
            var richtungen = new (int X, int Y)[] { (0, 1), (0, -1), (1, 0), (-1, 0) };
            // erst jede dritte Zeile (über die Karte verteilt), dann die übrigen
            foreach (int y in Enumerable.Range(8, m.Height - 16).OrderBy(y => y % 3))
                for (int x = 8; x < m.Width - 8 && faelle < 12; x++)
                    foreach (var r in richtungen)
                    {
                        int sx = x + r.X * 6, sy = y + r.Y * 6;
                        if (!m.IsWalkable(x, y) || m.IsWalkable(x + r.X, y + r.Y) || !m.IsWalkable(sx, sy)) continue;
                        if (m.Units.Any(u => Vector2.Distance(u.Position, Mitte(x, y)) < 14 * ts)) continue;
                        if (m.FindPath(Mitte(sx, sy), Mitte(x, y)) is not { Count: > 0 and < 25 }) continue;
                        var ziel = m.AddUnit(UnitType.Militia, x, y, 1); w.P2.AddUnit(ziel);
                        var mann = m.AddUnit(UnitType.Militia, sx, sy, 0); w.P1.AddUnit(mann);
                        ziel.Position = Mitte(x, y) + new Vector2(r.X, r.Y) * ts * 0.3f;   // zur versperrten Seite hin
                        faelle++;
                        var platz = m.WorldToGrid((Vector2)w.Call("AttackStandPoint", mann, ziel));
                        if (!m.IsWalkable((int)platz.X, (int)platz.Y)) versperrt++;
                        w.Call("AttackUnit", new List<Unit> { mann }, ziel);
                        if (mann.UnitTarget != ziel) verworfen++;
                        else
                        {
                            int lp = ziel.Health;
                            w.LaufeBis(() => ziel.Health < lp, 40f);
                            if (ziel.Health >= lp) lebt++;
                        }
                        foreach (var u in new[] { ziel, mann }) { u.State = UnitState.Dead; m.Units.Remove(u); }
                        w.P2.RemoveUnit(ziel); w.P1.RemoveUnit(mann);
                        break;
                    }
        }
        finally { TileMap.TestNoFog = false; }
        if (versperrt < 3) verstoesse.Add($"{wer}: nur {versperrt} Fälle mit versperrtem Standplatz gefunden - die Prüfung sagt nichts");
        if (verworfen > 0) verstoesse.Add($"{wer}: {verworfen} von {faelle} Soldaten verwerfen den Angriffsbefehl, obwohl ein Weg zum Gegner führt");
        if (lebt > 0) verstoesse.Add($"{wer}: {lebt} von {faelle} Soldaten treffen den Gegner in 40 s nicht");
        if (versperrt >= 3 && verworfen == 0 && lebt == 0)
            Console.WriteLine($"  ok  {wer}: {faelle} Angriffe, davon {versperrt} mit versperrtem Standplatz - alle treffen");
    }
}
