using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

static partial class Pruefungen
{
    // Minimap rechts in der unteren Leiste, in derselben Ansicht wie die Spielkarte
    // (Draufsicht, Norden oben), mit ganzen Pixeln je Kachel und so groß, wie die
    // Leiste es zulässt; ein Klick in die Minimap stellt die Kamera mittig über den
    // angeklickten Punkt.
    // Entstanden am 2026-10-03: die Minimap saß links, ragte unten aus dem Fenster
    // und war von weißen Rechtecken verdeckt. Danach war sie kurz eine 2:1-Raute wie
    // in AoE II - der Nutzer will sie aber in der Form der Spielkarte (C6d).
    internal static void Minimap(List<string> verstoesse)
    {
        const int leiste = 200;       // HUD_BOTTOM_HEIGHT
        const float zoom = 4f;        // Ausschnitt kleiner als die Karte, sonst zentriert ClampCamera
        var w = new Welt();
        int vorher = verstoesse.Count;
        int mapW = w.Map.Width, mapH = w.Map.Height;
        foreach (var (bw, bh) in new[] { (1280, 768), (2406, 1353), (4812, 2707) })
        {
            string wer = $"Minimap {bw}x{bh}";
            w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
            var r = (Rectangle)w.Call("MinimapRect");
            if (r.Left < bw / 2 || r.Right > bw || bw - r.Right > 40)
                verstoesse.Add($"{wer}: Feld {r} sitzt nicht rechts in der Leiste");
            // Unten bündig in der Leiste, nach oben über sie hinaus (C11: 80 % größer als die
            // frühere 192-px-Minimap, die in die Leiste passen musste); das Feld dahinter
            // zählt für Klicks zur Leiste, links daneben gilt ein Klick weiter der Karte
            if (r.Bottom > bh || r.Bottom < bh - 12 || r.Top < 40)
                verstoesse.Add($"{wer}: Feld {r} sitzt nicht unten bündig in der Leiste (ab y = {bh - leiste})");
            if (r.Width != r.Height || r.Width < 192 * 1.7f)
                verstoesse.Add($"{wer}: Minimap {r.Width}x{r.Height} px - erwartet quadratisch und gut 80 % größer als die frühere (192 px)");
            var feld = (Rectangle)w.Call("MinimapPanel");
            if (!feld.Contains(r) || feld.Right != bw || feld.Bottom < bh)
                verstoesse.Add($"{wer}: das Feld {feld} hinter der Minimap {r} reicht nicht bis zum Fensterrand");
            if (!(bool)w.Call("IsOverHud", new Point(r.Center.X, r.Top + 2)))
                verstoesse.Add($"{wer}: ein Klick auf den oberen Teil der Minimap gilt der Karte statt der Leiste");
            if ((bool)w.Call("IsOverHud", new Point(feld.Left - 20, r.Top + 2)))
                verstoesse.Add($"{wer}: links neben der Minimap gilt ein Klick nicht mehr der Karte");

            // Draufsicht wie die Spielkarte: Kartenecken auf den Feldecken, Norden oben
            foreach (var (ecke, soll) in new[]
                     {
                         (new Vector2(0, 0), new Vector2(r.Left, r.Top)),
                         (new Vector2(mapW, 0), new Vector2(r.Right, r.Top)),
                         (new Vector2(mapW, mapH), new Vector2(r.Right, r.Bottom)),
                         (new Vector2(0, mapH), new Vector2(r.Left, r.Bottom)),
                     })
            {
                var ist = (Vector2)w.Call("MinimapPoint", ecke.X, ecke.Y, r);
                if (Vector2.Distance(ist, soll) > 1f)
                    verstoesse.Add($"{wer}: Kartenecke {ecke} liegt bei {ist}, in Draufsicht gehört sie nach {soll}");
            }

            // Klick in die Minimap: die angeklickte Kachel steht danach in der Bildmitte
            w.Set("cameraZoom", zoom);
            w.Set("_minimapRect", r);
            foreach (var ziel in new[] { new Vector2(32, 32), new Vector2(24, 40), new Vector2(40, 24) })
            {
                var klick = (Vector2)w.Call("MinimapPoint", ziel.X, ziel.Y, r);
                w.Call("CenterCameraOnMinimapPoint", new Point((int)MathF.Round(klick.X), (int)MathF.Round(klick.Y)));
                var kamera = (Vector2)w.Get("cameraPosition");
                var mitte = (new Vector2(bw, bh) / (2f * zoom) - kamera) / w.Map.TileSize;
                if (Vector2.Distance(mitte, ziel) > 1f)
                    verstoesse.Add($"{wer}: Klick auf Kachel {ziel} zentriert Kachel {mitte}");
            }
            w.Set("cameraZoom", 1f);
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine("  ok  Minimap: rechts in der Leiste, Draufsicht wie die Spielkarte, Klick zentriert");
    }

    // Befehlstasten und Minimap in der unteren Leiste, bedient mit nachgestellten
    // Mausklicks durch HandleRtsInput: ohne ausgewählten Dorfbewohner nur Q, A und „.",
    // mit Dorfbewohner auch die Bautasten; Q bildet aus, H schaltet den Setzmodus
    // ein, ein Klick in die Minimap rückt die Kamera.
    // Entstanden am 2026-10-03: kein Klick in die Leiste kam an - das Loslassen
    // wurde nur ausgewertet, wenn auf der Karte ein Ziehen begonnen hatte.
    internal static void Leiste(int karte, List<string> verstoesse)
    {
        const int bw = 2406, bh = 1353;
        string wer = $"Karte {karte}, Leiste";
        var w = new Welt();
        int vorher = verstoesse.Count;
        w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
        w.P1.Resources.Add(Resource.Food, 100);

        w.Waehle(new List<Unit>());
        w.Call("LayoutButtons");
        var ohne = w.Tasten().Select(t => t.Label).ToList();
        if (!ohne.SequenceEqual(new[] { "." }))
            verstoesse.Add($"{wer}: ohne Auswahl Tasten [{string.Join(" ", ohne)}], erwartet nur .");

        // Q, W und A gehören dem ausgewählten Stadtzentrum (B1; W ist der Webstuhl, P2)
        w.Call("SelectBuilding", w.Map.Buildings.First(b => b.OwnerId == 0 && b.Type == "Stadtzentrum"));
        w.Call("LayoutButtons");
        var mitTc = w.Tasten().Select(t => t.Label).ToList();
        if (!mitTc.SequenceEqual(new[] { "Q", "W", "A", "." }))
            verstoesse.Add($"{wer}: mit Stadtzentrum Tasten [{string.Join(" ", mitTc)}], erwartet Q, W, A und .");
        int nahrung = w.P1.Resources[Resource.Food];
        w.Klick(w.Tasten().First(t => t.Label == "Q").Rect.Center);
        if (w.P1.Resources[Resource.Food] != nahrung - 25)
            verstoesse.Add($"{wer}: Klick auf Q - Nahrung {nahrung} -> {w.P1.Resources[Resource.Food]}, erwartet 25 weniger");

        w.Waehle(new List<Unit> { w.Dorfbewohner().First() });
        w.Call("LayoutButtons");
        var mit = w.Tasten().Select(t => t.Label).ToList();
        foreach (var soll in new[] { "H", "M", "F", "B", "G", "." })
            if (!mit.Contains(soll))
                verstoesse.Add($"{wer}: mit Dorfbewohner fehlt die Taste {soll} (da: {string.Join(" ", mit)})");
        if (mit.Contains("Q") || mit.Contains("A"))
            verstoesse.Add($"{wer}: mit Dorfbewohner auch Q oder A (da: {string.Join(" ", mit)}) - die gehören dem Stadtzentrum");
        if (mit.Contains("H"))
        {
            w.Klick(w.Tasten().First(t => t.Label == "H").Rect.Center);
            if (!Equals(w.Get("placing"), BuildingType.House))
                verstoesse.Add($"{wer}: Klick auf H - Setzmodus {w.Get("placing") ?? "aus"}, erwartet House");
            w.Set("placing", null);
        }

        // Minimap: Klick in die Mitte stellt die Kartenmitte in die Bildmitte. Senkrecht
        // prüfbar - waagrecht ist die Karte bei Zoom 1 schmaler als das Fenster und zentriert.
        var r = (Rectangle)w.Call("MinimapRect");
        w.Set("_minimapRect", r);            // setzt sonst DrawMinimap
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        w.Klick(r.Center);
        var kamera = (Vector2)w.Get("cameraPosition");
        float mitteY = (bh / 2f - kamera.Y) / w.Map.TileSize;
        if (Math.Abs(mitteY - w.Map.Height / 2f) > 1f)
            verstoesse.Add($"{wer}: Klick in die Minimap-Mitte - Bildmitte auf Kachelreihe {mitteY:0.0}, erwartet {w.Map.Height / 2f}");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: ohne Auswahl nur ., mit Stadtzentrum Q A ., mit Dorfbewohner die Bautasten; Q, H und Minimap per Klick");
    }

    // Auswahl-Filter (Nutzer 2026-10-18: „Wähle ich verschiedene Leute aus, z. B. Soldaten,
    // Dorfbewohner und Bogenschützen, kann ich keine Gruppe selectieren“): mischt die Auswahl
    // zwei oder mehr Einheitenarten, liegt unter den Befehlstasten in der Leiste eine eigene
    // Reihe mit einer Taste je Art. Ein Klick oder die Zifferntaste oben links auf der Taste
    // macht nur diese Art aktiv (gelb), der nächste Befehl gilt ihr; danach ist wieder die ganze
    // Auswahl aktiv (Nutzer 2026-12-23). Ist die Auswahl genau eine Art, gibt es die Reihe nicht.
    internal static void TypAuswahl(int karte, List<string> verstoesse)
    {
        const int bw = 2406, bh = 1353;
        string wer = $"Karte {karte}, Auswahl-Filter";
        var w = new Welt();
        int vorher = verstoesse.Count;
        w.Set("screenBounds", new Rectangle(0, 0, bw, bh));

        // Gemischte Auswahl: zwei Dorfbewohner, eine Miliz, ein Bogenschütze —
        // plus ein zweiter, nicht ausgewählter Bogenschütze als Kontrolle
        var dorf = w.Dorfbewohner().Take(2).ToList();
        var miliz = NeueEinheit(w, UnitType.Militia, 0, w.FreieKachel(dorf[0], 5));
        var bogen = NeueEinheit(w, UnitType.Archer, 0, w.FreieKachel(dorf[0], 7));
        var bogenZweit = NeueEinheit(w, UnitType.Archer, 0, w.FreieKachel(dorf[0], 9));

        w.Waehle(new List<Unit> { dorf[0], dorf[1], miliz, bogen });
        w.Call("LayoutButtons");
        var filterTasten = w.TastenDetails()
            .Where(t => t.Name is "Dorfbewohner" or "Miliz" or "Bogenschütze")
            .OrderBy(t => t.Rect.X).ToList();
        if (!filterTasten.Select(t => t.Hotkey).SequenceEqual(new[] { "1", "2", "3" }))
            verstoesse.Add($"{wer}: Filter-Tasten zeigen Kürzel [{string.Join(" ", filterTasten.Select(t => t.Hotkey ?? "-"))}], erwartet [1 2 3]");
        foreach (var name in new[] { "Dorfbewohner", "Miliz", "Bogenschütze" })
        {
            var taste = w.TastenDetails().FirstOrDefault(t => t.Name == name);
            if (taste.Name == null)
                verstoesse.Add($"{wer}: mit gemischter Auswahl keine Taste {name} (da: {string.Join(" ", w.TastenDetails().Select(t => t.Name))})");
        }

        // Ein Tastendruck wählt denselben Bogen aus wie der Klick auf die Filter-Taste.
        // Ein Held gedrückt, einer losgelassen: HandleRtsInput sieht denselben
        // Wechsel, den das echte Spiel beim Tastendruck bekommt.
        void Taste(Keys k) => Druecke(k);
        void Druecke(params Keys[] k)
        {
            var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
            var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                      ButtonState.Released, ButtonState.Released, ButtonState.Released);
            w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
            w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
        }
        w.Waehle(new List<Unit> { dorf[0], dorf[1], miliz, bogen });
        w.Call("LayoutButtons");
        Taste(Keys.D3);
        if (w.Auswahl().Count != 1 || !ReferenceEquals(w.Auswahl()[0], bogen))
            verstoesse.Add($"{wer}: Taste 3 wählt nicht genau den Bogenschützen (Auswahl {w.Auswahl().Count} Einheiten)");
        w.Waehle(new List<Unit> { dorf[0], dorf[1], miliz, bogen });
        w.Call("LayoutButtons");

        // Nutzer 2026-12-23: der Klick auf eine Gruppe macht nur sie aktiv (gelb), alle bleiben ausgewählt
        bool Gelb(Unit u) => (bool)w.Call("InActiveGroup", u);
        w.Klick(w.TastenDetails().First(t => t.Name == "Bogenschütze").Rect.Center);
        w.Call("LayoutButtons");
        if (w.Auswahl().Count != 1 || !ReferenceEquals(w.Auswahl()[0], bogen))
            verstoesse.Add($"{wer}: Klick auf Bogenschütze - aktiv sind {w.Auswahl().Count} Einheiten, erwartet genau der gewählte Bogen");
        if (!bogen.IsSelected || !miliz.IsSelected || !dorf[0].IsSelected || !dorf[1].IsSelected || bogenZweit.IsSelected)
            verstoesse.Add($"{wer}: mit gewählter Gruppe ist nicht mehr die ganze Auswahl markiert");
        if (!Gelb(bogen) || Gelb(miliz) || Gelb(dorf[0]))
            verstoesse.Add($"{wer}: gelb ist nicht genau die gewählte Gruppe");
        if (w.TastenDetails().Count(t => t.Name is "Bogenschütze" or "Miliz" or "Dorfbewohner") != 3)
            verstoesse.Add($"{wer}: mit gewählter Gruppe fehlen Gruppen-Tasten");

        // Andere Gruppe: Wechsel; dieselbe noch einmal: alle
        Taste(Keys.D2);
        if (w.Auswahl().Count != 1 || !ReferenceEquals(w.Auswahl()[0], miliz) || Gelb(bogen))
            verstoesse.Add($"{wer}: Taste 2 wechselt nicht zur Miliz");
        Taste(Keys.D2);
        if (w.Auswahl().Count != 4 || Gelb(miliz))
            verstoesse.Add($"{wer}: dieselbe Gruppe noch einmal - {w.Auswahl().Count} Einheiten aktiv, erwartet alle 4");

        // Der nächste Klick verschiebt nur die Gruppe, danach sind wieder alle grün
        Taste(Keys.D3);
        var ziel = w.FreieKachel(bogen, 4);
        var zielWelt = new Vector2((ziel.X + 0.5f) * w.Map.TileSize, (ziel.Y + 0.5f) * w.Map.TileSize);
        w.Call("LeftClick", (Vector2)w.Call("WorldToScreen", zielWelt));
        if (bogen.State != AoE.Core.Entities.UnitState.Moving || miliz.State == AoE.Core.Entities.UnitState.Moving || dorf[0].State == AoE.Core.Entities.UnitState.Moving)
            verstoesse.Add($"{wer}: Klick mit Gruppe Bogenschütze - Bogen {bogen.State}, Miliz {miliz.State}, Dorf {dorf[0].State}, erwartet läuft nur der Bogen");
        if (w.Auswahl().Count != 4 || Gelb(bogen) || !miliz.IsSelected || !dorf[1].IsSelected)
            verstoesse.Add($"{wer}: nach dem Befehl nicht wieder die ganze Auswahl ({w.Auswahl().Count} Einheiten)");

        // Fällt die letzte Einheit der Gruppe, sind die übrigen wieder aktiv
        Taste(Keys.D3);
        w.Call("Deselect", bogen);
        if (w.Auswahl().Count != 3 || bogen.IsSelected || w.Auswahl().Contains(bogen))
            verstoesse.Add($"{wer}: Gruppe leer - {w.Auswahl().Count} Einheiten aktiv, erwartet die übrigen 3");

        TypAuswahlErweitern(w, wer, verstoesse, dorf, miliz, bogen, bogenZweit, Taste, k => Druecke(Keys.LeftShift, k));

        // Eine Auswahl einer einzigen Art - auch mehrere davon - zeigt keine Reihe
        w.Waehle(new List<Unit> { dorf[0], dorf[1] });
        w.Call("LayoutButtons");
        if (w.TastenDetails().Any(t => t.Name == "Dorfbewohner"))
            verstoesse.Add($"{wer}: bei zwei Dorfbewohnern eine Filter-Taste - eine einzige Art zeigt keine Reihe");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Kürzel 1-3 sichtbar, Gruppe gelb, Befehl nur für sie, danach wieder alle; Umschalt nimmt Gruppen heraus und Einheiten dazu; eine Art zeigt keine Reihe");
    }
}
