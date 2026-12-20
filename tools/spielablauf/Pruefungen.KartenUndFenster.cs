using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;

static partial class Pruefungen
{
    // Zoomgrenzen relativ zur Fensterhöhe: ganz hineingezoomt zeigt jedes Fenster ab
    // 1080 px Höhe gleich viele Kacheln übereinander, ganz herausgezoomt die ganze
    // Karte; kleinere Fenster behalten MAX_ZOOM 2. Der Weltpunkt unter dem
    // Mauszeiger bleibt beim Zoomen stehen.
    // Entstanden am 2026-10-03: in der DX-Fassung (2707 px hoch) kam man nur halb so
    // nah heran wie in DesktopGL (1353 px).
    internal static void Zoom(List<string> verstoesse)
    {
        var w = new Welt();
        int vorher = verstoesse.Count;
        float ts = w.Map.TileSize;
        var nah = new Dictionary<int, float>();   // Fensterhöhe -> Kacheln übereinander, ganz nah
        foreach (var (bw, bh) in new[] { (1280, 768), (2406, 1353), (4812, 2707) })
        {
            string wer = $"Zoom {bw}x{bh}";
            w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
            w.Set("cameraZoom", 1f);
            w.Set("cameraPosition", new Vector2(-600, -600));
            var zeiger = new Vector2(bw * 0.3f, bh * 0.4f);
            var vorZoom = (Vector2)w.Call("ScreenToWorld", zeiger);
            for (int i = 0; i < 60; i++)
                w.Call("ZoomAt", zeiger, 1.12f);
            float zoomNah = (float)w.Get("cameraZoom");
            var nachZoom = (Vector2)w.Call("ScreenToWorld", zeiger);
            if (Vector2.Distance(vorZoom, nachZoom) > 0.5f)
                verstoesse.Add($"{wer}: Weltpunkt unter dem Zeiger wanderte von {vorZoom} nach {nachZoom}");
            nah[bh] = bh / (ts * zoomNah);

            for (int i = 0; i < 120; i++)
                w.Call("ZoomAt", zeiger, 1f / 1.12f);
            float zoomFern = (float)w.Get("cameraZoom");
            float fern = bh / (ts * zoomFern);
            if (bh >= 1080 && fern < w.Map.Height)
                verstoesse.Add($"{wer}: ganz herausgezoomt nur {fern:0} von {w.Map.Height} Kacheln übereinander");
            Console.WriteLine($"      {wer}: Zoom {zoomFern:0.00} bis {zoomNah:0.00}, ganz nah {nah[bh]:0.0} Kacheln übereinander");
        }
        float klein = 768 / (ts * 4f);
        if (Math.Abs(nah[768] - klein) > 0.1f)
            verstoesse.Add($"Zoom 1280x768: ganz nah {nah[768]:0.0} Kacheln übereinander, erwartet {klein:0.0} (MAX_ZOOM 4)");
        if (Math.Abs(nah[2707] - nah[1353]) > 0.5f)
            verstoesse.Add($"Zoom: ganz nah {nah[2707]:0.0} Kacheln übereinander bei 2707 px Höhe, {nah[1353]:0.0} bei 1353 px - "
                           + "die hohe Auflösung kommt nicht gleich nah heran");
        if (verstoesse.Count == vorher)
            Console.WriteLine("  ok  Zoom: Grenzen wachsen mit der Fensterhöhe, Zeigerpunkt bleibt stehen");
    }

    // Kartengrößen (C11): Standard 90, Kontinent 128, World 181 Kacheln Seitenlänge
    // (Umbau 2026-10-23: frühere Groß → Standard, frühere Maximal → Kontinent, World neu);
    // die Karte übernimmt das Seitenverhältnis des Bildschirms (bei jeder Größe
    // die gleiche Fläche wie die quadratische Referenz). Die Stadtzentren stehen
    // seit SZ1 zufällig: beide im Bereich 3..Breite-7 und mindestens halbe Kartenbreite
    // (euklidisch) voneinander entfernt. Die Minimap zeigt die ganze Karte.
    internal static void Kartengroessen(List<string> verstoesse)
    {
        const string wer = "Kartengrößen";
        int vorher = verstoesse.Count;

        // Der Bildschirm, den das Spiel zur Kartenformung nutzt — hier fest,
        // damit die Prüfung reproduzierbar bleibt. Der Spielscreen leitet die
        // Karte aus screenBounds.Width/screenBounds.Height ab (Menüleisten fliegen
        // NICHT in die Rechnung ein).
        int sw = 2406, sh = 1353;
        float aspect = (float)sw / sh;
        var erwartet = new Dictionary<MapSize, int> { [MapSize.Standard] = 90, [MapSize.Continent] = 128, [MapSize.World] = 181 };
        foreach (var (groesse, seite) in erwartet)
        {
            (int mw, int mh) = MapSizes.Dimensions(groesse, aspect);
            if (MapSizes.Side(groesse) != seite)
                verstoesse.Add($"{wer}: {groesse} hat {MapSizes.Side(groesse)} Kacheln Referenzseite statt {seite}");
            var w = new Welt(groesse, aspect);
            if (w.Map.Width != mw || w.Map.Height != mh)
                verstoesse.Add($"{wer}: {groesse} ist {w.Map.Width}x{w.Map.Height} statt {mw}x{mh} (Seitenverhältnis {aspect:0.###})");
            // Die Fläche bleibt die der quadratischen Referenz (Rohstoffdichte).
            if (Math.Abs(w.Map.Width * w.Map.Height - seite * seite) > seite * seite / 100f)
                verstoesse.Add($"{wer}: {groesse}: Fläche {w.Map.Width * w.Map.Height} Kacheln weicht >1 % von {seite * seite} ab");
            // SZ1: die Startplätze sind zufällig — beide innerhalb 3..Breite-7 /
            // 3..Höhe-7 und mindestens halbe Kartenbreite voneinander entfernt.
            var zentren = w.Map.Buildings.Where(b => b.Type == "Stadtzentrum").Select(b => (b.X, b.Y)).OrderBy(p => p).ToList();
            if (zentren.Count != 2)
            {
                verstoesse.Add($"{wer}: {groesse}: Stadtzentren bei {string.Join(", ", zentren)} statt genau zwei");
            }
            else
            {
                bool imBereich((int X, int Y) z) => z.X >= 3 && z.Y >= 3 && z.X <= mw - 7 && z.Y <= mh - 7;
                if (!imBereich(zentren[0]) || !imBereich(zentren[1]))
                    verstoesse.Add($"{wer}: {groesse}: Startplätze {zentren[0]} / {zentren[1]} außerhalb des Bereichs 3..{mw - 7} × 3..{mh - 7}");
                double dist = Math.Sqrt(Math.Pow(zentren[1].X - zentren[0].X, 2) + Math.Pow(zentren[1].Y - zentren[0].Y, 2));
                if (dist < mw / 2.0)
                    verstoesse.Add($"{wer}: {groesse}: Startplätze {zentren[0]} / {zentren[1]} sind {dist:0.#} Kacheln entfernt statt ≥ {mw / 2.0:0.#} (halbe Kartenbreite)");
            }
            w.Set("screenBounds", new Rectangle(0, 0, sw, sh));
            var r = (Rectangle)w.Call("MinimapRect");
            // Die Minimap trägt das Seitenverhältnis der Karte und spannt sie.
            if (Math.Abs((float)r.Width / r.Height - mw / (float)mh) > 0.02f)
                verstoesse.Add($"{wer}: {groesse}: Minimap {r.Width}x{r.Height} statt Kartenformat {mw}:{mh}");
            var ecke = (Vector2)w.Call("MinimapPoint", (float)mw, (float)mh, r);
            if (Math.Abs(ecke.X - r.Right) > 0.5f || Math.Abs(ecke.Y - r.Bottom) > 0.5f)
                verstoesse.Add($"{wer}: {groesse}: die Kartenecke liegt in der Minimap bei {ecke} statt bei ({r.Right}, {r.Bottom})");
        }
        if (Enum.GetValues<MapSize>().Select(MapSizes.Name).Distinct().Count() != 3)
            verstoesse.Add($"{wer}: die drei Größen haben keine verschiedenen Namen");
        if (verstoesse.Count == vorher)
        {
            var dims = MapSizes.Dimensions(MapSize.Standard, aspect);
            var dimk = MapSizes.Dimensions(MapSize.Continent, aspect);
            var dimw = MapSizes.Dimensions(MapSize.World, aspect);
            Console.WriteLine($"  ok  {wer}: {dims} / {dimk} / {dimw} Kacheln im Bildformat, Startplätze ≥ halbe Kartenbreite voneinander");
        }
    }

    // Fenstergröße und Zoom (C10s): ändert sich die Fensterhöhe, ändert sich der
    // Zoom im selben Verhältnis wie ZoomScale - der sichtbare Ausschnitt bleibt gleich
    // groß. Nachgestellt wird der Start, bei dem DesktopGL das Fenster erst nach
    // LoadContent vergrößert: geladen bei 768 px Höhe (Zoom 1), dann 1353 px.
    // Entstanden am 2026-10-03: das Spiel begann mal mit Zoom 1, mal mit 1,25.
    internal static void Fenster(List<string> verstoesse)
    {
        const string wer = "Fenster";
        var w = new Welt();
        int vorher = verstoesse.Count;
        float Zoom() => (float)w.Get("cameraZoom");

        w.Set("screenBounds", new Rectangle(0, 0, 1280, 768));
        w.Set("cameraZoom", 1f);
        w.Set("_appliedZoomScale", 1f);
        w.Set("screenBounds", new Rectangle(0, 0, 2406, 1353));
        w.Call("SyncZoomToWindow");
        if (Math.Abs(Zoom() - 1353f / 1080f) > 0.01f)
            verstoesse.Add($"{wer}: nach dem Vergrößern auf 1353 px Zoom {Zoom():0.000}, erwartet {1353f / 1080f:0.000}");

        // Selbst gezoomt, dann das Fenster verdoppelt: der Zoom verdoppelt sich mit
        w.Set("cameraZoom", 2f);
        w.Set("screenBounds", new Rectangle(0, 0, 4812, 2706));
        w.Call("SyncZoomToWindow");
        if (Math.Abs(Zoom() - 4f) > 0.01f)
            verstoesse.Add($"{wer}: Zoom 2 bei 1353 px wird bei 2706 px {Zoom():0.000}, erwartet 4");

        // Ohne Größenänderung bleibt der Zoom, wie er ist
        w.Call("SyncZoomToWindow");
        if (Math.Abs(Zoom() - 4f) > 0.01f)
            verstoesse.Add($"{wer}: ohne Größenänderung wandert der Zoom auf {Zoom():0.000}");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: der Zoom folgt der Fensterhöhe, der Ausschnitt bleibt gleich groß");
    }
}
