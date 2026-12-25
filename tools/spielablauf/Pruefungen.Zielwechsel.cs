using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Auto-Antwort (Nutzer 2026-10-18: "Wenn die Gegner sichtbar sind und sie
    // angreifen, sollten meine Soldaten in der Nähe automatisch angreifen, nicht
    // nur die, die angegriffen werden"): ein Feind, der eine EIGENE EINHEIT angreift
    // (nicht das Stadtzentrum — das wäre K6), wird von den untätigen Soldaten in der
    // Nähe von selbst beantwortet. Nur die NÄHEN (6 Kacheln): ein Soldat 12 Kacheln
    // entfernt bleibt untätig. Der nahe Soldat steht außerhalb der eigenen Sichtweite (Miliz
    // 4 Kacheln) - sonst griffe ihn schon der Sichtkontakt (Gruppe sichtkontakt).
    internal static void AutoAntwort(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Auto-Antwort";
        int vorher = verstoesse.Count;
        var w = new Welt();
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        int T = w.Map.TileSize;

        bool Frei(int x, int y) => w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
            && string.IsNullOrEmpty(t.Building) && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y));
        Unit Neu(UnitType typ, int besitzer, Vector2 kachel)
        {
            var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
            (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
            return u;
        }
        // Eine freie Kachel, deren Mitte etwa abstand Kacheln vom Punkt liegt
        Vector2 Kachel(Vector2 punkt, float abstand) => Enumerable.Range(0, w.Map.Width)
            .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
            .Where(c => Frei((int)c.X, (int)c.Y))
            .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), punkt) / T - abstand))
            .First();

        // Weit weg von beiden Stadtzentren (Freiraum), dass K6s TC-Verteidigung
        // nicht mitmischt — nur die Auto-Antwort kann hier Soldaten befehlen.
        if (Freiraum(w, 12f) is not { } mitte)
        {
            verstoesse.Add($"{wer}: Testaufbau - kein Platz 12 Kacheln von beiden Stadtzentren ({w.Map.Width})");
            return;
        }

        var opfer = Neu(UnitType.Militia, 0, Kachel(mitte, 0));            // eigene Einheit
        var angreifer = Neu(UnitType.Militia, 1, Kachel(opfer.Position, 1));   // feindlich, gleich daneben
        var fern = Neu(UnitType.Militia, 0, Kachel(angreifer.Position, 12));  // fern: muss still bleiben

        // Der Feind greift die EIGENE EINHEIT an (kein Stadtzentrum)
        w.Call("AttackUnit", new List<Unit> { angreifer }, opfer);
        w.LaufeBis(() => angreifer.State == UnitState.Attacking, 40f);
        if (angreifer.State != UnitState.Attacking)
        {
            verstoesse.Add($"{wer}: Testaufbau - der Angreifer kommt nicht an ({angreifer.State})");
            return;
        }

        // Nahe Soldat (5 Kacheln, außer Sicht): erst jetzt aufgestellt, wo der Kampf steht -
        // so liegt er sicher zwischen Sichtweite (4) und Antwortradius (6) und greift den
        // Angreifer nur über die Auto-Antwort an
        // (mit kurzem Weg zum Kampf - nicht in einer abgeschlossenen Lichtung)
        var nebenKachel = Enumerable.Range(0, w.Map.Width)
            .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
            .Where(c => Frei((int)c.X, (int)c.Y))
            .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), angreifer.Position) / T - 5f))
            .Take(40)
            .FirstOrDefault(c => w.Map.FindPath(w.Map.GridToWorld(c), angreifer.Position).Count is > 0 and <= 10,
                            Kachel(angreifer.Position, 5));
        var neben = Neu(UnitType.Militia, 0, nebenKachel);
        float abstand = Vector2.Distance(neben.Position, angreifer.Position) / T;
        float zeit = w.LaufeBis(() => neben.UnitTarget == angreifer, 6f);
        if (neben.UnitTarget != angreifer)
            verstoesse.Add($"{wer}: {zeit:0.0} s nach dem Angriff des Feindes auf die eigene Einheit hat der nahe, untätige Soldat ({abstand:0.0} Kacheln) kein Ziel (Ziel={neben.UnitTarget?.Name}, {neben.State}; jetzt {Vector2.Distance(neben.Position, angreifer.Position) / T:0.0} Kacheln, Angreifer {angreifer.State}); erwartet: den Angreifer");

        // Ferner Soldat (12 Kacheln): bleibt ohne Ziel
        w.LaufeBis(() => neben.State == UnitState.Attacking, 10f);
        if (fern.UnitTarget != null)
            verstoesse.Add($"{wer}: der fern Untätige (12 Kacheln) greift den Feind an - nur SOLDATEN IN DER NÄHE (max. 6 Kacheln) dürfen die Auto-Antwort lösen");

        // Wirkung: der Angreifer wird getroffen (LP sinken), nicht nur befohlen
        w.LaufeBis(() => angreifer.Health < angreifer.MaxHealth, 10f);
        if (angreifer.Health >= angreifer.MaxHealth)
            verstoesse.Add($"{wer}: nach Beginn des Kampfes hat der nahe Soldat nicht getroffen (Angreifer {angreifer.Health}/{angreifer.MaxHealth} LP) - die Auto-Antwort zeigt keine Wirkung");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: naher untätiger Soldat ({abstand:0.0} Kacheln, außer Sicht) greift den angreifenden Feind im Kampf um die eigene Einheit von selbst an, trifft auch; 12 Kacheln fern bleibt er ohne Ziel");
    }

    // Zielwechsel: ein Soldat bekämpft den ersten Gegner, und wenn der stirbt,
    // fällt er automatisch auf den nächsten um, statt untätig zu stehen
    // (Nutzer 2026-10-11: „die müssen auch automatisch angegriffen werden.
    // Der Soldat darf dann nach dem ersten nicht einfach aufhören solange
    // noch Gegner da sind").
    internal static void Zielwechsel(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Zielwechsel";
        int vorher = verstoesse.Count;
        var w = new Welt();
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        var dorf = w.Dorfbewohner().ToList();
        int T = w.Map.TileSize;

        IEnumerable<Vector2> Kacheln() => Enumerable.Range(0, w.Map.Width)
            .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)));
        var start = w.Map.WorldToGrid(dorf[0].Position);
        Unit Neu(UnitType typ, int besitzer, Vector2 kachel)
        {
            var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
            (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
            return u;
        }

        // Der Angreifer (Miliz) steht nah an den Dorfbewohnern (deren Sicht
        /// trägt), A 3 Kacheln weiter, B zwei dahinter in derselben Richtung —
        // alles im 6-Kachel-Umzugsradius und im Dorfbewohner-Sichtfeld, damit
        // beides sichtbar ist.
        var milizPos = w.FreieKachel(dorf[0], 2);
        var aPos = Kacheln()
            .Where(c => c.Y >= 1 && c.Y < w.Map.Height - 1 && c.X >= 1 && c.X < w.Map.Width - 1
                        && w.Map.IsTileVisible((int)c.X, (int)c.Y, 0)
                        && w.Map.IsWalkable((int)c.X, (int)c.Y)
                        && string.IsNullOrEmpty(w.Map.GetTile((int)c.X, (int)c.Y).Building)
                        && Math.Abs(Vector2.Distance(c, milizPos) - 3f) < 1f)
            .OrderBy(c => Vector2.Distance(c, milizPos) - 3f).First();
        var dir = (aPos - milizPos); float len = dir.Length(); dir = len > 0.5f ? dir / len : new Vector2(1, 0);
        var bPos = new Vector2((int)Math.Round(aPos.X + dir.X * 2.5f), (int)Math.Round(aPos.Y + dir.Y * 2.5f));
        var miliz = Neu(UnitType.Militia, 0, milizPos);
        var a = Neu(UnitType.Villager, 1, aPos);
        var b = Neu(UnitType.Villager, 1, bPos);
        // Seit B2 fliehen getroffene Dorfbewohner; mit 1 LP fallen sie beim ersten Treffer, sonst läge B nach der Verfolgung außerhalb der 6 Kacheln von NearestLiveEnemy.
        a.Health = 1;
        b.Health = 1;
        w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
        if (!w.Map.IsTileExplored((int)aPos.X, (int)aPos.Y, 0) || !w.Map.IsTileExplored((int)bPos.X, (int)bPos.Y, 0))
        {
            verstoesse.Add($"{wer}: Testaufbau - A oder B nicht sichtbar ({(int)aPos.X},{(int)aPos.Y} / {(int)bPos.X},{(int)bPos.Y})");
            return;
        }

        // A angreifen
        w.Call("AttackUnit", new List<Unit> { miliz }, a);

        // A muss sterben
        float tA = w.LaufeBis(() => a.Health <= 0 || !w.Map.Units.Contains(a), 60f);
        if (a.Health > 0 && w.Map.Units.Contains(a))
        {
            verstoesse.Add($"{wer}: A stirbt nach {tA:0} s nicht (LP {a.Health}/{a.MaxHealth})");
            return;
        }

        // Kurzes Fenster: direkt nach dem Tod von A muss der Angreifer bereits B
        // verfolgen (UnitTarget == B) – kein Idle-Zwischenzustand.
        w.LaufeBis(() => false, 0.5f);
        if (miliz.UnitTarget != b && miliz.State == UnitState.Idle)
            verstoesse.Add($"{wer}: nach Tod von A ist der Soldat untätig statt auf B zu schalten");

        // B muss folgen
        float tB = w.LaufeBis(() => b.Health <= 0 || !w.Map.Units.Contains(b), 60f);
        if (b.Health > 0 && w.Map.Units.Contains(b))
        {
            verstoesse.Add($"{wer}: B stirbt nach {tB:0} s nicht, obwohl der Soldat weiterkämpfen sollte (LP {b.Health}/{b.MaxHealth})");
        }
        else if (verstoesse.Count == vorher)
        {
            Console.WriteLine($"  ok  {wer}: A nach {tA:0} s besiegt, Soldat weicht auf B aus, B nach {tB:0} s ebenfalls besiegt");
        }
    }
}
