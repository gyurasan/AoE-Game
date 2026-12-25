using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // C8b: ein Linksklick auf den eigenen Bauarbeiter wählt ihn aus und lässt ihn
    // weiterbauen; ein Linksklick auf freie Fläche bleibt ein Laufbefehl.
    internal static void Linksklick(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        var dorf = w.Dorfbewohner().ToList();
        var v = dorf[0];
        w.Waehle(new List<Unit> { v });
        var platz = w.Bauplatz(BuildingType.House, v, 3);
        w.Call("PlaceBuilding", BuildingType.House, platz);
        var haus = w.Map.Buildings.Last();
        w.LaufeBis(() => v.State == UnitState.Building, 20f);
        w.LaufeBis(() => false, 2f);

        // Zuerst einen anderen wählen, dann links auf die Figur des Bauarbeiters klicken
        w.Waehle(new List<Unit> { dorf[1] });
        float stand = haus.Construction.Progress;
        w.Linksklick(v.Position - new Vector2(0, 12));
        w.LaufeBis(() => false, 3f);
        string wer = $"Karte {karte}, Linksklick";
        var auswahl = w.Auswahl();
        if (v.BuildSite != haus || v.State != UnitState.Building || haus.Construction.Progress <= stand)
            verstoesse.Add($"{wer}: Klick auf den Bauarbeiter hat ihn vom Bau abgezogen ({v.State})");
        else if (auswahl.Count != 1 || auswahl[0] != v)
            verstoesse.Add($"{wer}: Klick auf den Bauarbeiter wählt ihn nicht aus");
        else
            Console.WriteLine($"  ok  {wer}: auf die Figur wählt aus, er baut weiter");

        // Ein Klick ins Freie ist weiter ein Befehl
        var frei = w.FreieKachel(v, 4);
        w.Linksklick(w.Map.GridToWorld(frei));
        w.LaufeBis(() => false, 0.2f);
        if (v.BuildSite != null || v.State != UnitState.Moving)
            verstoesse.Add($"{wer}: Klick auf freie Fläche ist kein Laufbefehl mehr ({v.State}, Baustelle {(v.BuildSite != null ? "noch gesetzt" : "leer")})");
        else
            Console.WriteLine($"  ok  {wer}: ins Freie bleibt ein Laufbefehl");
    }

    // Mehrere selektierte Einheiten bekommen einen Laufbefehl auf denselben
    // Punkt — dann verteilen sie sich im Umkreis, statt auf einen Pixel zu
    // haufen (Nutzer 2026-10-11: „sie verteilen sich nicht ein wenig um den
    // angegebenen Punkt herum … man sieht nur den vordersten"). Ein einzelner
    // läuft weiterhin exakt auf den Punkt.
    internal static void Verteilen(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, verteilen";
        int vorher = verstoesse.Count;
        var v = w.Dorfbewohner().Take(3).ToList();
        if (v.Count < 3)
        {
            verstoesse.Add($"{wer}: Testaufbau - nur {v.Count} Dorfbewohner");
            return;
        }
        // Start: die erste Dorfbewohner-Kachel ist frei und bekannt; die anderen
        // drei in den beiden Nachbarkacheln rechts (falls frei), sonst auf der
        // Startkachel. (Analog: NichtDurchGebaeude.)
        var startKachel = w.Map.WorldToGrid(v[0].Position);
        // Drei Startkacheln: 0 = Start, 1 = rechts, 2 = oben (falls frei).
        var p1 = startKachel + new Vector2(1, 0);
        var p2 = startKachel + new Vector2(0, 1);
        // Falls die Neben-Kacheln nicht frei sind, alle drei auf dem Start.
        bool p1frei = w.Map.IsWalkable((int)p1.X, (int)p1.Y) && w.Map.GetTile((int)p1.X, (int)p1.Y)?.Building == null;
        bool p2frei = w.Map.IsWalkable((int)p2.X, (int)p2.Y) && w.Map.GetTile((int)p2.X, (int)p2.Y)?.Building == null;
        v[0].Position = w.Map.GridToWorld(startKachel);
        (v[1].Position, v[2].Position) = (
            p1frei ? w.Map.GridToWorld(p1) : w.Map.GridToWorld(startKachel),
            p2frei ? w.Map.GridToWorld(p2) : w.Map.GridToWorld(startKachel));

        // Ziel: eine freie Kachel ~5 Kacheln vom Start, erreichbar für alle drei.
        Vector2? ziel = null;
        var kandidaten = Enumerable.Range(0, 40).SelectMany(x => Enumerable.Range(0, 40).Select(y => new Vector2(x, y)))
            .Where(c => c.Y >= 1 && c.Y <= w.Map.Height - 2 && c.X >= 1 && c.X <= w.Map.Width - 2
                        && w.Map.IsWalkable((int)c.X, (int)c.Y) && w.Map.GetTile((int)c.X, (int)c.Y).ResourceType == null
                        && string.IsNullOrEmpty(w.Map.GetTile((int)c.X, (int)c.Y).Building))
            .OrderBy(c => Math.Abs(Vector2.Distance(c, startKachel) - 5f))
            .ToList();
        foreach (var c in kandidaten)
        {
            if (v.All(u => w.Map.FindPath(u.Position, w.Map.GridToWorld(c)).Count > 0))
            { ziel = c; break; }
        }
        if (ziel == null)
        {
            verstoesse.Add($"{wer}: Testaufbau - keine erreichbare Zielkachel gefunden");
            return;
        }
        var zielWelt = w.Map.GridToWorld(ziel.Value);

        w.Waehle(v);
        w.Linksklick(zielWelt);

        float dauer = w.LaufeBis(() => v.All(u => u.State == UnitState.Idle), 30f);
        if (v.Any(u => u.State != UnitState.Idle))
        {
            verstoesse.Add($"{wer}: nach {dauer:0} s sind {v.Count(u => u.State == UnitState.Idle)}/3 noch nicht angekommen ({string.Join(",", v.Select(u => u.State))})");
            return;
        }

        // Exaktheiten-Checks:
        // 1) Der erste in der Liste (index 0) läuft auf den exakten Punkt.
        float d0 = Vector2.Distance(v[0].Position, zielWelt);
        if (d0 > 12f)
            verstoesse.Add($"{wer}: v[0] ist {d0:0} px vom angeklickten Punkt entfernt (sollte exakt dorthin laufen)");

        float minAbstand = float.MaxValue;
        for (int i = 0; i < 3; i++)
            for (int j = i + 1; j < 3; j++)
                minAbstand = Math.Min(minAbstand, Vector2.Distance(v[i].Position, v[j].Position));
        if (minAbstand < 8f)
            verstoesse.Add($"{wer}: minimale Zweier-Distanz {minAbstand:0} px — die Einheiten liegen sich im Weg, verteilen sich nicht");

        float d1 = Vector2.Distance(v[1].Position, zielWelt);
        float d2 = Vector2.Distance(v[2].Position, zielWelt);
        if (d1 < 1f)
            verstoesse.Add($"{wer}: v[1] steht exakt auf dem angeklickten Punkt ({d1:0}px) — sollte um den Punkt verteilt sein");
        if (d2 < 1f)
            verstoesse.Add($"{wer}: v[2] steht exakt auf dem angeklickten Punkt ({d2:0}px) — sollte um den Punkt verteilt sein");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: v[0] {d0:0}px, v[1] {d1:0}px, v[2] {d2:0}px; Min-Zweier {minAbstand:0}px");
    }
}
