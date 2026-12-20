using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;

static partial class Pruefungen
{
    /// <summary>Eine Spielwelt: echte Karte, zwei Spieler, der Bildschirm ohne Grafik.</summary>
    // Zielen (K5, Nutzer 2026-10-11: "Wenn ich einen Gegner angreifen möchte ..., kann ich ihn nur
    // schwer auswählen. Es scheint so, dass ich ihn am Fuß auswählen muss"): mit ausgewählten
    // Einheiten greift ein Linksklick irgendwo auf die Figur eines sichtbaren Gegners ihn an - bis
    // dahin nur auf der Kachel unter seinen Füßen. Über dem Kopf und im Nebel nicht. Den Späher zu
    // Pferd, größer gezeichnet, wählt ein Klick auf den Kopf aus.
    internal static void Zielen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Zielen";
        int vorher = verstoesse.Count;
        var w = new Welt();
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        var dorf = w.Dorfbewohner().ToList();
        int T = w.Map.TileSize;
        var start = w.Map.WorldToGrid(dorf[0].Position);

        bool Frei(int x, int y) => w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
            && string.IsNullOrEmpty(t.Building) && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y));
        IEnumerable<Vector2> Kacheln() => Enumerable.Range(0, w.Map.Width)
            .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)));
        Unit Neu(UnitType typ, int besitzer, Vector2 kachel)
        {
            var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
            (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
            return u;
        }
        // Eine sichtbare freie Kachel etwa abstand Kacheln vom ersten Dorfbewohner, deren Nachbarn
        // darüber, rechts und darunter ebenfalls frei sind - dort landen die Klicks neben den Füßen
        Vector2 Platz(float abstand) => Kacheln()
            .Where(c => c.Y >= 2 && Frei((int)c.X, (int)c.Y) && Frei((int)c.X, (int)c.Y - 1) && Frei((int)c.X, (int)c.Y - 2)
                        && Frei((int)c.X + 1, (int)c.Y) && Frei((int)c.X, (int)c.Y + 1) && Frei((int)c.X + 1, (int)c.Y + 1)
                        && w.Map.IsTileVisible((int)c.X, (int)c.Y, 0))
            .OrderBy(c => Math.Abs(Vector2.Distance(c, start) - abstand))
            .First();

        var miliz = new List<Unit> { Neu(UnitType.Militia, 0, w.FreieKachel(dorf[0], 2)),
                                     Neu(UnitType.Militia, 0, w.FreieKachel(dorf[0], 2)) };
        var sel = dorf.Concat(miliz).ToList();
        var feind = Neu(UnitType.Militia, 1, Platz(5));
        var kachel = w.Map.WorldToGrid(feind.Position);
        int cx = (int)kachel.X, cy = (int)kachel.Y;
        // Laufbefehle gehen auf eine freie Kachel, weit genug vom Gegner
        var weg = Kacheln().Where(c => Frei((int)c.X, (int)c.Y) && Vector2.Distance(c, kachel) >= 3)
            .OrderBy(c => Math.Abs(Vector2.Distance(c, start) - 2)).First();
        w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
        if (!w.Map.IsTileVisible(cx, cy, 0))
        {
            verstoesse.Add($"{wer}: Testaufbau - der Gegner auf {cx},{cy} ist nicht sichtbar");
            return;
        }

        string Ziele() => string.Join(", ", sel.Select(u => u.UnitTarget == feind ? "Gegner" : u.UnitTarget == null ? "nichts" : "anderes"));
        // Ein Linksklick mit der ganzen Auswahl; unter dem Punkt darf keine eigene Figur stehen
        void Klick(Vector2 punkt, string was)
        {
            if (w.Call("OwnUnitAt", punkt) != null)
                verstoesse.Add($"{wer}: Testaufbau - {was}: dort steht eine eigene Figur");
            w.Waehle(sel);
            w.Linksklick(punkt);
        }
        // Ein Laufbefehl hebt jeden Angriff auf
        bool Zuruecksetzen()
        {
            w.Waehle(sel);
            w.Linksklick(w.Map.GridToWorld(weg));
            if (sel.All(u => u.UnitTarget == null))
                return true;
            verstoesse.Add($"{wer}: Testaufbau - ein Laufbefehl hebt den Angriff nicht auf ({Ziele()})");
            return false;
        }

        // 1. Auf die Brust: der Punkt liegt schon auf der Kachel über den Füßen
        feind.Position = new Vector2(cx * T + 16, cy * T + 5);
        Klick(feind.Position + new Vector2(0, -15), "Brust");
        if (sel.Any(u => u.UnitTarget != feind))
            verstoesse.Add($"{wer}: Klick auf die Brust des Gegners (Kachel über seinen Füßen) - Ziele: {Ziele()}; erwartet alle den Gegner");

        // 2. An die Seite: der Punkt liegt auf der Kachel rechts neben den Füßen
        if (!Zuruecksetzen()) return;
        feind.Position = new Vector2(cx * T + 29, cy * T + 20);
        Klick(feind.Position + new Vector2(9, -12), "Seite");
        if (sel.Any(u => u.UnitTarget != feind))
            verstoesse.Add($"{wer}: Klick auf die Seite des Gegners (Kachel rechts neben den Füßen) - Ziele: {Ziele()}; erwartet alle den Gegner");

        // 3. Über dem Kopf (40 Pixel über den Füßen): ein Laufbefehl, kein Angriff
        if (!Zuruecksetzen()) return;
        feind.Position = new Vector2(cx * T + 16, cy * T + 20);
        Klick(feind.Position + new Vector2(0, -40), "über dem Kopf");
        if (sel.Any(u => u.UnitTarget != null))
            verstoesse.Add($"{wer}: Klick 40 px über den Füßen des Gegners greift an ({Ziele()}) - erwartet ein Laufbefehl");

        // 4. Im Nebel: einen Gegner, den Spieler 0 gerade nicht sieht, trifft der Klick nicht
        var nebel = Kacheln().Where(c => w.Map.IsWalkable((int)c.X, (int)c.Y)
                                         && !w.Map.IsTileVisible((int)c.X, (int)c.Y, 0)
                                         && !w.Map.IsTileExplored((int)c.X, (int)c.Y, 0))
            .Select(c => (Vector2?)c).FirstOrDefault();
        if (nebel is not { } n)
            verstoesse.Add($"{wer}: Testaufbau - keine begehbare Kachel im Nebel");
        else
        {
            feind.Position = new Vector2(n.X * T + 16, n.Y * T + 20);
            Klick(feind.Position + new Vector2(0, -12), "Nebel");
            if (sel.Any(u => u.UnitTarget != null))
                verstoesse.Add($"{wer}: Klick auf einen Gegner im Nebel ({n.X},{n.Y}) greift ihn an ({Ziele()})");
        }

        // 5. Den Späher zu Pferd, 1,35-mal so groß gezeichnet, wählt ein Klick auf den Kopf aus
        var spaeher = Neu(UnitType.Scout, 0, Platz(7));
        var sk = w.Map.WorldToGrid(spaeher.Position);
        spaeher.Position = new Vector2(sk.X * T + 16, sk.Y * T + 28);
        w.Waehle(sel);
        w.Linksklick(spaeher.Position + new Vector2(0, -29));
        var auswahl = w.Auswahl();
        if (auswahl.Count != 1 || auswahl[0] != spaeher)
            verstoesse.Add($"{wer}: Klick auf den Kopf des Spähers (29 px über den Füßen) wählt ihn nicht aus - ausgewählt sind {auswahl.Count} Einheiten");

        // 6. Ein eigener Kämpfer steht vor dem Gegner (K5b, Nutzer 2026-10-11: "Wenn einer meiner
        // Leute selektiert ist und ich klicke auf den Gegner, muss dieser angegriffen werden"): mit
        // Auswahl greift der Klick den Gegner an, statt den Kämpfer davor auszuwählen
        feind.Position = new Vector2(cx * T + 16, cy * T + 20);
        var kaempfer = Neu(UnitType.Militia, 0, kachel);
        kaempfer.Position = feind.Position + new Vector2(0, 6);
        var ueberlappt = feind.Position + new Vector2(0, -12);
        var helfer = dorf[0];
        if (w.Call("OwnUnitAt", ueberlappt) != kaempfer)
            verstoesse.Add($"{wer}: Testaufbau - der eigene Kämpfer steht nicht vor dem Gegner");
        else
        {
            w.Waehle(new List<Unit> { helfer });
            w.Linksklick(ueberlappt);
            if (helfer.UnitTarget != feind || w.Auswahl().Count != 1 || w.Auswahl()[0] != helfer)
                verstoesse.Add($"{wer}: ein eigener Kämpfer steht vor dem Gegner - der Klick mit einem ausgewählten Dorfbewohner {(w.Auswahl().Contains(kaempfer) ? "wählt den Kämpfer aus" : "greift nicht an")}; erwartet: der Dorfbewohner greift den Gegner an");
            // Ohne Auswahl wählt derselbe Klick den eigenen Kämpfer aus
            w.Waehle(new List<Unit>());
            w.Linksklick(ueberlappt);
            if (w.Auswahl().Count != 1 || w.Auswahl()[0] != kaempfer)
                verstoesse.Add($"{wer}: ohne Auswahl wählt ein Klick auf den eigenen Kämpfer vor dem Gegner ihn nicht aus");
        }
        kaempfer.Position = w.Map.GridToWorld(weg);

        // 7. Kampf: der an der Brust angeklickte Gegner fällt
        feind.Position = new Vector2(cx * T + 16, cy * T + 5);
        Klick(feind.Position + new Vector2(0, -15), "Brust im Kampf");
        float dauer = w.LaufeBis(() => !w.Map.Units.Contains(feind), 60f);
        if (w.Map.Units.Contains(feind))
            verstoesse.Add($"{wer}: der angeklickte Gegner steht nach {dauer:0} s noch ({feind.Health}/{feind.MaxHealth} LP)");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Brust und Seite treffen, über dem Kopf und im Nebel nicht, auch hinter einem eigenen Kämpfer; Späher am Kopf auswählbar; Gegner nach {dauer:0.0} s besiegt");
    }
}
