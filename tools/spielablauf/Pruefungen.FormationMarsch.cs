using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // B3 (Nutzer 2026-11-08: „Wählt man zum Beispiel Bogenschützen aus und es ist mehr als
    // einer ausgewählt müssten sie immer sich in Formation bewegen und sich hinstellen. Der
    // Zielpunkt ist nur der Zentrum der Aufstellung. Das Gleich gilt für alle Arten von
    // Soldaten.“): zwei oder mehr Soldaten stellen sich bei einem Laufbefehl um den
    // angeklickten Punkt auf (Nahkämpfer vorn, Schützen dahinter, Reiter an den Flanken,
    // eine Kachel frei zwischen den Nachbarn, MITTE der Aufstellung auf dem Punkt) und
    // marschieren im Gleichschritt. Ein einzelner Soldat läuft exakt auf den Punkt,
    // eine gemischte Auswahl stellt nur die Soldaten auf.
    internal static void FormationMarsch(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Formation";
        int vorher = verstoesse.Count;
        Welt w = null;
        int T = 0;

        var frei = (int x, int y) => w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
            && string.IsNullOrEmpty(t.Building) && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y))
            // keine fremden Einheiten in der Nähe: sonst greifen sie die Aufstellung an
            // und ein Laufbefehl wird zum Angriffsbefehl (Karte 2, 2026-11-08)
            && w.Map.Units.All(u => u.OwnerId == 0 || Vector2.Distance(w.Map.GridToWorld(new Vector2(x, y)), u.Position) >= 12f * T);
        var freie = () => Enumerable.Range(0, w.Map.Width)
            .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
            .Where(c => frei((int)c.X, (int)c.Y));
        var neu = (UnitType typ, Vector2 kachel) =>
        {
            var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, 0);
            u.TargetPosition = u.Position;
            u.State = UnitState.Idle;
            w.P1.AddUnit(u);
            return u;
        };

        // Raum für die Aufstellung um einen Punkt (5 Einheiten, Schrittweite 2, PickTile-
        // Suchradius 3): 7×7 Kacheln begehbar und ohne Gebäude — eine Engstelle, Wasser oder
        // ein Haus verschöbe Plätze auf Ausweichkacheln (PickTile-Vertrag), und „vorn/hinten“
        // zu messen würde Kartenlotterie.
        bool raumFrei(Vector2 c)
        {
            for (int dx = -3; dx <= 3; dx++)
                for (int dy = -3; dy <= 3; dy++)
                {
                    int x = (int)c.X + dx, y = (int)c.Y + dy;
                    if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height || !w.Map.IsWalkable(x, y))
                        return false;
                }
            return true;
        }
        // Rohstoffe und Wild in diesem Raum abräumen, statt eine von Natur aus leere Fläche zu
        // suchen: die gibt es auf den wenigsten Karten (2026-11-15 liefen so 6 von 9 Karten gar
        // nicht, ein Lauf prüfte nichts und war grün). Wild muss weg, weil ein Klick neben ein
        // Reh ein Jagdbefehl ist (PredatorAt sieht die Nachbarkacheln) statt ein Laufbefehl.
        void raeume(Vector2 c)
        {
            for (int dx = -3; dx <= 3; dx++)
                for (int dy = -3; dy <= 3; dy++)
                    if (w.Map.GetTile((int)c.X + dx, (int)c.Y + dy) is { } t
                        && (t.ResourceType != null || t.Food != FoodSource.None))
                    {
                        w.Map.ClearResourceAndRemoveSheep(t);
                        t.Food = FoodSource.None;
                    }
            w.Map.RebuildWildAnimals();
        }

        // Die Karten sind zufällig: passt eine nicht (kein offener Platz fern der Startdörfer,
        // kein erreichbarer Punkt mit Raum), wird neu gewürfelt wie in Sichtkontakt — ein Lauf,
        // der nichts prüft, darf nicht grün sein.
        Vector2 start = default;
        Vector2? ziel = null;
        List<Vector2> staellchen = null;
        for (int versuch = 0; versuch < 10 && ziel == null; versuch++)
        {
            w = new Welt();
            w.Set("cameraZoom", 1f);
            w.Set("cameraPosition", Vector2.Zero);
            T = w.Map.TileSize;
            if (Freiraum(w, 12f) is not { } platz)
                continue;
            var anfang = freie()
                .Where(c => Vector2.Distance(w.Map.GridToWorld(c), platz) >= 2f * T && Vector2.Distance(w.Map.GridToWorld(c), platz) <= 5f * T)
                .OrderBy(c => Vector2.Distance(w.Map.GridToWorld(c), platz))
                .ToList();
            if (anfang.Count < 6)
                continue;
            var punkt = freie()
                .Where(c => Vector2.Distance(w.Map.GridToWorld(c), platz) >= 5f * T && Vector2.Distance(w.Map.GridToWorld(c), platz) <= 12f * T
                            && raumFrei(c))
                .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), platz) / T - 8))
                .Select(c => (Vector2?)c)
                .FirstOrDefault(c => c != null && w.Map.FindPath(platz, w.Map.GridToWorld(c.Value)).Count > 0);
            if (punkt == null)
                continue;
            start = platz;
            staellchen = anfang;
            ziel = punkt;
        }
        if (ziel == null)
        {
            verstoesse.Add($"{wer}: auf 10 Zufallskarten kein Platz für die Aufstellung (offener Platz, sechs Startkacheln, erreichbarer Punkt mit 7×7 Kacheln Raum) — nichts geprüft");
            return;
        }
        raeume(ziel.Value);
        var zielWelt = w.Map.GridToWorld(ziel.Value);

        // 1) Zwei Nahkämpfer + ein Bogenschütze: Aufstellung um den Punkt, Schütze hinten,
        //    eine Kachel frei zwischen den Nachbarn, im Gleichschritt
        var m1 = neu(UnitType.Militia, staellchen[0]);
        var m2 = neu(UnitType.SpearMan, staellchen[1]);
        var a1 = neu(UnitType.Archer, staellchen[2]);
        w.Waehle(new List<Unit> { m1, m2, a1 });
        w.Linksklick(zielWelt);

        var tz = new (Unit s, Vector2 z)[]
        {
            (m1, w.Map.WorldToGrid(m1.TargetPosition)),
            (m2, w.Map.WorldToGrid(m2.TargetPosition)),
            (a1, w.Map.WorldToGrid(a1.TargetPosition)),
        };
        if (tz.Select(t => (t.z.X, t.z.Y)).Distinct().Count() != 3)
            verstoesse.Add($"{wer}: die drei Soldaten zielen auf dieselbe Kachel - keine Aufstellung ({string.Join(" / ", tz.Select(t => t.z))})");
        float mx = tz.Average(t => t.z.X), my = tz.Average(t => t.z.Y);
        if (Math.Abs(mx - ziel.Value.X) > 1.5f || Math.Abs(my - ziel.Value.Y) > 1.5f)
            verstoesse.Add($"{wer}: die Mitte der Aufstellung ({mx:0.#}, {my:0.#}) liegt nicht auf dem angeklickten Punkt ({ziel.Value})");
        // Blickrichtung: vom Startschwerpunkt zum Punkt (wie im Code). Vorn = +Blick:
        // die Nahkämpfer führen, der Bogenschütze schließt hinten ab.
        var f = Vector2.Normalize(zielWelt - (m1.Position + m2.Position + a1.Position) / 3f);
        float dotA = Vector2.Dot(tz[2].z - ziel.Value, f);
        float dotM1 = Vector2.Dot(tz[0].z - ziel.Value, f);
        float dotM2 = Vector2.Dot(tz[1].z - ziel.Value, f);
        if (dotA >= 0f)
            verstoesse.Add($"{wer}: der Bogenschütze ({tz[2].z}) schließt nicht hinten ab (Blick {f}, vorne {dotM1:0.##}/{dotM2:0.##})");
        if (dotM1 <= 0f || dotM2 <= 0f)
            verstoesse.Add($"{wer}: die Nahkämpfer ({tz[0].z} / {tz[1].z}) führen nicht vorn (Blick {f})");
        if (Math.Max(Math.Abs(tz[0].z.X - tz[1].z.X), Math.Abs(tz[0].z.Y - tz[1].z.Y)) < 2)
            verstoesse.Add($"{wer}: die beiden Nahkämpfer stehen nebeneinander ({tz[0].z} / {tz[1].z}) - eine Kachel soll frei sein");
        foreach (var (s, z) in tz)
        {
            if (s.State != UnitState.Moving && s.State != UnitState.Idle)
                verstoesse.Add($"{wer}: {s.Name} im unerwarteten Zustand {s.State}");
            if (s.Path.Count == 0)
                verstoesse.Add($"{wer}: {s.Name} hat keinen Weg zur Aufstellung");
        }
        var faktoren = (System.Collections.IDictionary)w.Get("_marchFactor");
        foreach (var (s, _) in tz.Where(t => t.s.Path.Count > 0))
        {
            if (!faktoren.Contains(s))
                verstoesse.Add($"{wer}: kein Marsch-Faktor (Gleichschritt) für {s.Name}");
            else
            {
                float mar = (float)faktoren[s];
                if (mar < 0.25f - 0.001f || mar > 1f + 0.001f)
                    verstoesse.Add($"{wer}: der Marsch-Faktor {mar:0.00} für {s.Name} liegt nicht in 0.25–1");
            }
        }
        w.LaufeBis(() => tz.All(t => t.s.State == UnitState.Idle || Vector2.Distance(t.s.Position, t.s.TargetPosition) < T / 2f), 60f);
        foreach (var (s, z) in tz)
            if (s.State == UnitState.Moving && Vector2.Distance(s.Position, s.TargetPosition) > T / 2f)
                verstoesse.Add($"{wer}: {s.Name} kommt in 60 s nicht am Aufstellungsplatz an");

        // Die Aufstellungsgruppe rückt aus: ihre Figuren decken den Zielpunkt, und
        // ein Klick darauf würde die Auswahl (Unit-Auswahl) treffen statt ein Befehl
        // zu sein; außerdem greifen sie in der Nähe wandernde Gegner an
        foreach (var alt in new[] { m1, m2, a1 })
            w.Call("DestroyUnit", alt);

        // 2) Ein einzelner Soldat läuft auf den Punkt (das bleibt, wie der Nutzer es will)
        var solo = neu(UnitType.Militia, staellchen[3]);
        w.Waehle(new List<Unit> { solo });
        w.Linksklick(zielWelt);
        if (Vector2.Distance(solo.TargetPosition, zielWelt) > 1.5f * T)
        {
            Console.WriteLine($"      {wer}: [DIAG] solo: Zustand {solo.State}, Ziel {w.Map.WorldToGrid(solo.TargetPosition)}, Start {w.Map.WorldToGrid(solo.Position)}; Auswahl {string.Join(",", w.Auswahl().Select(u => u.Name))}; m1 {w.Map.WorldToGrid(m1.Position)}/{m1.State}, m2 {w.Map.WorldToGrid(m2.Position)}/{m2.State}, a1 {w.Map.WorldToGrid(a1.Position)}/{a1.State}; Ziel-Punkt {ziel.Value}");
            verstoesse.Add($"{wer}: ein einzelner Soldat zielt nicht auf den Punkt ({w.Map.WorldToGrid(solo.TargetPosition)} statt {ziel.Value})");
        }
        else
            Console.WriteLine($"  ok  {wer}: zwei Nahkämpfer + Bogenschütze stellen sich um den Punkt auf (Mitte auf dem Punkt, Schütze hinten, Abstand, Gleichschritt), ein einzelner zielt drauf");
        w.Call("DestroyUnit", solo);   // sonst deckt seine Figur den Punkt für den nächsten Klick

        // 3) Gemischte Auswahl: die Soldaten stellen sich auf, der Dorfbewohner läuft auf den Punkt
        var bau = neu(UnitType.Villager, staellchen[4]);
        var sm = neu(UnitType.Militia, staellchen[5]);
        var sa = neu(UnitType.Archer, staellchen[0]);
        w.Waehle(new List<Unit> { bau, sm, sa });
        w.Linksklick(zielWelt);
        var tsm = w.Map.WorldToGrid(sm.TargetPosition);
        var tsa = w.Map.WorldToGrid(sa.TargetPosition);
        if ((tsm.X, tsm.Y) == (tsa.X, tsa.Y))
            verstoesse.Add($"{wer}: in der gemischten Auswahl zielen die beiden Soldaten auf dieselbe Kachel ({tsm})");
        if (Vector2.Distance(bau.TargetPosition, zielWelt) > 1.5f * T)
            verstoesse.Add($"{wer}: der Dorfbewohner in der gemischten Auswahl zielt nicht auf den Punkt ({w.Map.WorldToGrid(bau.TargetPosition)})");
        else
            Console.WriteLine($"  ok  {wer}: in der gemischten Auswahl stellen sich die Soldaten auf, der Dorfbewohner läuft auf den Punkt");

        // 4) Formation wählbar (Nutzer 2026-11-15: „…soll man verschiedene Formationen
        //    auswählen können, für Verteidigung und für Angriff“): zwei oder mehr
        //    Soldaten in der Auswahl zeigen in der Leiste „Angriff“ und „Verteidigung“;
        //    der Klick wählt die Aufstellung des nächsten Marsches — Angriff: Nahkämpfer
        //    vorn, Schützen hinten (wie bisher); Verteidigung: Schusslinie vorn, Schild
        //    hinten. Ein einzelner Soldat marschiert auf den Punkt — und zeigt keine Reihe.
        w.Set("screenBounds", new Rectangle(0, 0, 2406, 1353));
        raeume(ziel.Value);   // Wild kann in den Fällen 1–3 herangewandert sein
        foreach (var alt in new[] { bau, sm, sa })
            w.Call("DestroyUnit", alt);

        var f1 = neu(UnitType.Militia, staellchen[1]);
        var f2 = neu(UnitType.SpearMan, staellchen[2]);
        var f3 = neu(UnitType.Militia, staellchen[3]);
        var g1 = neu(UnitType.Archer, staellchen[4]);
        var g2 = neu(UnitType.Archer, staellchen[5]);

        w.Waehle(new List<Unit> { f1, f2, f3, g1, g2 });
        w.Call("LayoutButtons");
        var angTaste = w.Tasten().FirstOrDefault(t => t.Label == "Angriff");
        var verTaste = w.Tasten().FirstOrDefault(t => t.Label == "Verteidigung");
        if (angTaste.Label == null || verTaste.Label == null)
            verstoesse.Add($"{wer}: mit 3 Soldaten + 2 Bogenschützen keine Formationstasten in der Leiste (da: {string.Join(" ", w.Tasten().Select(t => t.Label))})");

        // ein einzelner Soldat stellt nicht auf und zeigt keine Formationstasten
        var eins = neu(UnitType.Militia, staellchen[0]);
        w.Waehle(new List<Unit> { eins });
        w.Call("LayoutButtons");
        if (w.Tasten().Any(t => t.Label is "Angriff" or "Verteidigung"))
            verstoesse.Add($"{wer}: Formationstasten bei nur einem Soldaten in der Auswahl - nur zwei oder mehr stellen auf");

        w.Waehle(new List<Unit> { f1, f2, f3, g1, g2 });
        w.Call("LayoutButtons");
        angTaste = w.Tasten().FirstOrDefault(t => t.Label == "Angriff");
        verTaste = w.Tasten().FirstOrDefault(t => t.Label == "Verteidigung");
        if (angTaste.Label == null || verTaste.Label == null)
            verstoesse.Add($"{wer}: mit 3 Soldaten + 2 Bogenschützen keine Formationstasten in der Leiste (da: {string.Join(" ", w.Tasten().Select(t => t.Label))})");

        // Blickrichtung wie in FormArmyMove: Schwerpunkt zum Klick
        (float Nah, float Fern) Dots(Vector2 zielRef)
        {
            var centroid = (f1.Position + f2.Position + f3.Position + g1.Position + g2.Position) / 5f;
            var f = Vector2.Normalize(zielRef - centroid);
            float Dot(Unit u) => Vector2.Dot(w.Map.WorldToGrid(u.TargetPosition) - w.Map.WorldToGrid(zielRef), f);
            float nah = Math.Min(Dot(f1), Math.Min(Dot(f2), Dot(f3)));
            float fern = Math.Max(Dot(g1), Dot(g2));
            return (nah, fern);
        }

        // Angriff (Standard): Klick auf die Taste, dann marschieren — Nahkämpfer vorn,
        // Schützen hinten, die Mitte der Aufstellung auf dem Punkt
        w.Klick(angTaste.Rect.Center);
        if (!w.Get("_selectedFormation").Equals(AoE.Core.Ai.FormationLayout.Angriff))
            verstoesse.Add($"{wer}: Klick auf „Angriff“ — die gewählte Aufstellung ist {w.Get("_selectedFormation")}");
        w.Linksklick(zielWelt);
        var (dNah, dFern) = Dots(zielWelt);
        var mitte = (f1.TargetPosition + f2.TargetPosition + f3.TargetPosition + g1.TargetPosition + g2.TargetPosition) / 5f;
        if (Vector2.Distance(w.Map.WorldToGrid(mitte), ziel.Value) > 1.5f)
            verstoesse.Add($"{wer}: „Angriff“ — die Mitte der Aufstellung ({w.Map.WorldToGrid(mitte)}) liegt nicht auf dem Punkt ({ziel.Value})");
        if (dNah <= 0f || dFern >= 0f)
            verstoesse.Add($"{wer}: „Angriff“ — Nahkämpfer ({dNah:0.##}) führen nicht vor den Bogenschützen ({dFern:0.##})");
        else
            Console.WriteLine($"  ok  {wer}: „Angriff“ — Nahkämpfer vorn ({dNah:0.##}), Bogenschützen hinten ({dFern:0.##})");

        // Verteidigung: Klick auf die Taste, neuer Marsch — Schusslinie vorn, Schild hinten
        var ziel2 = freie()
            .Where(c => Vector2.Distance(w.Map.GridToWorld(c), staellchen[0]) >= 4f * T
                        && Vector2.Distance(w.Map.GridToWorld(c), staellchen[0]) <= 16f * T
                        && Vector2.Distance(c, ziel.Value) >= 4f
                        && raumFrei(c))
            .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), staellchen[0]) / T - 8))
            .Select(c => (Vector2?)c)
            .FirstOrDefault(c => c != null && w.Map.FindPath(w.Map.GridToWorld(staellchen[0]), w.Map.GridToWorld(c.Value)).Count > 0);
        // Kein zweiter Punkt mit Raum: derselbe Punkt noch einmal — die Soldaten stehen noch
        // am Start (seit dem ersten Klick lief kein Bild), die Aufstellung baut sich dort mit
        // getauschten Reihen neu. Übersprungen wird die Messung nie.
        ziel2 ??= ziel;
        raeume(ziel2.Value);
        {
            var ziel2Welt = w.Map.GridToWorld(ziel2.Value);
            w.Klick(verTaste.Rect.Center);
            if (!w.Get("_selectedFormation").Equals(AoE.Core.Ai.FormationLayout.Verteidigung))
                verstoesse.Add($"{wer}: Klick auf „Verteidigung“ — die gewählte Aufstellung ist {w.Get("_selectedFormation")}");
            w.Linksklick(ziel2Welt);
            var (dNah2, dFern2) = Dots(ziel2Welt);
            var mitte2 = (f1.TargetPosition + f2.TargetPosition + f3.TargetPosition + g1.TargetPosition + g2.TargetPosition) / 5f;
            if (Vector2.Distance(w.Map.WorldToGrid(mitte2), ziel2.Value) > 1.5f)
                verstoesse.Add($"{wer}: „Verteidigung“ — die Mitte der Aufstellung ({w.Map.WorldToGrid(mitte2)}) liegt nicht auf dem Punkt ({ziel2.Value})");
            if (dFern2 <= 0f || dNah2 >= 0f)
                verstoesse.Add($"{wer}: „Verteidigung“ — Bogenschützen ({dFern2:0.##}) führen nicht vor den Nahkämpfern ({dNah2:0.##})");
            else
                Console.WriteLine($"  ok  {wer}: „Verteidigung“ — Bogenschützen vorn ({dFern2:0.##}), Nahkämpfer hinten ({dNah2:0.##})");
            // die Wahl bleibt, bis eine andere Formation gewählt wird
            if (!w.Get("_selectedFormation").Equals(AoE.Core.Ai.FormationLayout.Verteidigung))
                verstoesse.Add($"{wer}: die gewählte Aufstellung ist nicht geblieben ({w.Get("_selectedFormation")})");
        }

        w.Klick(angTaste.Rect.Center);
        if (!w.Get("_selectedFormation").Equals(AoE.Core.Ai.FormationLayout.Angriff))
            verstoesse.Add($"{wer}: der Klick auf „Angriff“ stellt die Aufstellung nicht zurück ({w.Get("_selectedFormation")})");

        // 5) Soldat steht schon auf seinem Platz (Game-Crash 2026-11-15, Log 19:26 und 21:41 —
        //    KeyNotFoundException „The given key '0'“ in FormArmyMove). FindPathKnown liefert
        //    NUR DANN einen leeren Weg, wenn die Einheit bereits auf der besten Kachel steht
        //    (Vertrag: „Ist das Ziel die Startkachel selbst, eine leere Liste“); ein wirklich
        //    unerreichbarer Platz gibt den Weg bis zur nächstliegenden Kachel. Der frühere
        //    „Ersatzplatz“-Zweig lief also genau dann, wenn ein Soldat schon richtig stand —
        //    erst stürzte er ab (slots[0], die Ids laufen ab 1), nach der ersten Korrektur
        //    schickte er den Soldaten auf den Platz des Nachbarn (zwei auf einer Kachel).
        //    Verlangt: wer auf seinem Platz steht, bleibt dort; jeder Platz gehört genau einem.
        //    Aufbau mit festem Blick (1, 0): Nahkämpfer eine Kachel östlich des Punkts (sein
        //    Platz), Schütze drei Kacheln westlich — Schwerpunkt eine Kachel westlich des Punkts.
        w.Call("SetSelectedFormation", AoE.Core.Ai.FormationLayout.Angriff);
        int zx = (int)ziel.Value.X, zy = (int)ziel.Value.Y;
        var h1 = neu(UnitType.Militia, new Vector2(zx + 1, zy));
        var h2 = neu(UnitType.Archer, new Vector2(zx - 3, zy));
        bool walkable5(int x, int y)
            => x >= 0 && y >= 0 && x < w.Map.Width && y < w.Map.Height
               && w.Map.IsWalkable(x, y) && string.IsNullOrEmpty(w.Map.GetTile(x, y).Building);
        // die Plätze, wie FormArmyMove sie rechnet: Ids 1..N in Auswahl-Reihenfolge
        Dictionary<int, (int X, int Y)> Plaetze5()
        {
            var snaps = new List<AoE.Core.Ai.UnitSnapshot>();
            int id = 0;
            foreach (var (u, kind) in new[] { (h1, AoE.Core.Ai.UnitKind.Militia), (h2, AoE.Core.Ai.UnitKind.Archer) })
            {
                var at = w.Map.WorldToGrid(u.Position);
                snaps.Add(new AoE.Core.Ai.UnitSnapshot { Id = ++id, Owner = 0, Kind = kind, X = (int)at.X, Y = (int)at.Y, State = AoE.Core.Ai.UnitStateKind.Moving });
            }
            var anker = AoE.Core.Ai.Formation.AnchorForCenter((zx, zy), (1f, 0f), snaps);
            return AoE.Core.Ai.Formation.SlotsByPosition(anker, (1f, 0f), snaps, walkable5);
        }
        (int X, int Y) Kachel5(Vector2 welt) { var g = w.Map.WorldToGrid(welt); return ((int)g.X, (int)g.Y); }

        // a) nur der Nahkämpfer steht schon richtig
        var plaetze = Plaetze5();
        if (plaetze[1] != Kachel5(h1.Position))
            verstoesse.Add($"{wer}: Prüfaufbau Fall 5 — der Nahkämpfer steht auf {Kachel5(h1.Position)}, sein Platz ist {plaetze[1]}");
        w.Waehle(new List<Unit> { h1, h2 });
        w.Call("FormArmyMove", new List<Unit> { h1, h2 }, ziel.Value);
        var (k1, k2) = (Kachel5(h1.TargetPosition), Kachel5(h2.TargetPosition));
        if (k1 == k2)
            verstoesse.Add($"{wer}: steht ein Soldat schon auf seinem Platz, zielen beide auf dieselbe Kachel {k1} — jeder Platz gehört genau einem");
        else if (k1 != plaetze[1] || h1.State != UnitState.Idle)
            verstoesse.Add($"{wer}: der Nahkämpfer stand schon auf seinem Platz {plaetze[1]} und wird trotzdem verschickt (Ziel {k1}, {h1.State})");
        else if (k2 != plaetze[2] || h2.State != UnitState.Moving)
            verstoesse.Add($"{wer}: der Schütze läuft nicht auf seinen Platz {plaetze[2]} (Ziel {k2}, {h2.State})");
        else
            Console.WriteLine($"  ok  {wer}: ein Soldat steht schon auf seinem Platz — er bleibt, der andere läuft auf den eigenen ({k1} / {k2})");

        // b) beide stehen schon richtig (derselbe Klick noch einmal): keiner rührt sich,
        //    keiner tauscht mit dem Nachbarn
        h2.Position = w.Map.GridToWorld(new Vector2(plaetze[2].X, plaetze[2].Y));
        plaetze = Plaetze5();
        if (plaetze[1] != Kachel5(h1.Position) || plaetze[2] != Kachel5(h2.Position))
            verstoesse.Add($"{wer}: Prüfaufbau Fall 5b — Plätze {plaetze[1]} / {plaetze[2]}, die Soldaten stehen auf {Kachel5(h1.Position)} / {Kachel5(h2.Position)}");
        w.Call("FormArmyMove", new List<Unit> { h1, h2 }, ziel.Value);
        (k1, k2) = (Kachel5(h1.TargetPosition), Kachel5(h2.TargetPosition));
        if (k1 != plaetze[1] || k2 != plaetze[2] || h1.State != UnitState.Idle || h2.State != UnitState.Idle)
            verstoesse.Add($"{wer}: beide Soldaten standen schon auf ihren Plätzen {plaetze[1]} / {plaetze[2]} — sie müssen bleiben (Ziele {k1} / {k2}, {h1.State} / {h2.State})");
        else
            Console.WriteLine($"  ok  {wer}: beide stehen schon auf ihren Plätzen — keiner rührt sich, keiner tauscht");

        foreach (var alt in new[] { f1, f2, f3, g1, g2, eins, h1, h2 })
            w.Call("DestroyUnit", alt);

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: alles nach Nutzerwille (2026-11-08) + Formation wählbar (Angriff/Verteidigung, 2026-11-15)");
    }
}
