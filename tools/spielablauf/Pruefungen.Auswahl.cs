using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Age = AoE.Core.Economy.Age;
using AgeProgress = AoE.Core.Economy.AgeProgress;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

static partial class Pruefungen
{
    // Gebäude auswählen (B1): ein Rechtsklick auf ein Gebäude wählt es aus und hebt die
    // Einheitenauswahl auf; ein Linksklick ebenso, solange nichts ausgewählt ist - mit
    // Dorfbewohnern bleibt er ein Befehl. Q (Dorfbewohner) und A (Zeitalter) gibt es nur
    // mit ausgewähltem eigenen Stadtzentrum, ein zweites Stadtzentrum bildet selbst aus.
    // Fremde Gebäude nur, wenn erkundet; sie zeigen ihren Status, aber keine Tasten.
    internal static void Auswahl(int karte, List<string> verstoesse)
    {
        const int bw = 2406, bh = 1353;
        string wer = $"Karte {karte}, Gebäudeauswahl";
        int vorher = verstoesse.Count;
        var w = new Welt();
        w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
        const float zoom = 2f;   // bei Zoom 1 läge ein Stadtzentrum in der Kartenecke unter der Minimap
        w.Set("cameraZoom", zoom);
        w.Set("cameraPosition", Vector2.Zero);
        w.P1.Resources.Add(Resource.Food, 2000);
        var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
            ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
        var tc = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Type == "Stadtzentrum");
        var fremd = w.Map.Buildings.First(b => b.OwnerId != 0 && b.Type == "Stadtzentrum");
        var dorf = w.Dorfbewohner().ToList();
        int T = w.Map.TileSize;
        Vector2 Mitte(Building b) => new Vector2((b.X + b.Width / 2f) * T, (b.Y + b.Height / 2f) * T);
        object Gewaehlt() => w.Get("selectedBuilding");
        List<string> Tasten() { w.Call("LayoutButtons"); return w.Tasten().Select(t => t.Label).ToList(); }
        string Status(Building b) => (string)w.Call("BuildingStatus", b);
        var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
        void Maus(Vector2 p, ButtonState links, ButtonState rechts)
            => w.Call("HandleRtsInput", gt, new KeyboardState(),
                      new MouseState((int)p.X, (int)p.Y, 0, links, ButtonState.Released, rechts, ButtonState.Released, ButtonState.Released));
        // Kamera so, dass der Weltpunkt mittig im freien Kartenbereich steht (zwischen
        // oberer und unterer Leiste); die Maus dabei mittig, damit kein Kantenscrollen
        // auslöst. Zurück kommt der Bildschirmpunkt des Weltpunkts nach ClampCamera
        Vector2 ZeigeAuf(Vector2 welt)
        {
            int mitte = 56 + (bh - 56 - 200) / 2;   // Mitte des freien Kartenbereichs (HUD_TOP 56, Leiste 200)
            w.Set("cameraPosition", new Vector2(bw / 2f, mitte) / zoom - welt);
            Maus(new Vector2(bw / 2f, mitte), ButtonState.Released, ButtonState.Released);
            return (welt + (Vector2)w.Get("cameraPosition")) * zoom;
        }
        // Ein Punkt des Gebäudes, der nach dem Ausrichten nicht unter Leiste oder Minimap
        // liegt - ein Stadtzentrum in der Kartenecke kann die Kamera nicht mittig zeigen
        Vector2 Sichtbar(Building b)
        {
            foreach (float fy in new[] { 0.5f, 0.3f, 0.1f })
                foreach (float fx in new[] { 0.5f, 0.3f, 0.1f })
                {
                    var welt = new Vector2((b.X + fx * b.Width) * T, (b.Y + fy * b.Height) * T);
                    var bild = ZeigeAuf(welt);
                    if (!(bool)w.Call("IsOverHud", new Point((int)bild.X, (int)bild.Y)))
                        return welt;
                }
            verstoesse.Add($"{wer}: Testaufbau - kein Punkt von {b.Type} bei {b.X},{b.Y} liegt frei im Bild");
            return Mitte(b);
        }
        void Rechtsklick(Vector2 welt)
        {
            var p = ZeigeAuf(welt);
            Maus(p, ButtonState.Released, ButtonState.Pressed);
            Maus(p, ButtonState.Released, ButtonState.Released);
        }
        void Linksklick(Vector2 welt)
        {
            var p = ZeigeAuf(welt);
            Maus(p, ButtonState.Pressed, ButtonState.Released);
            Maus(p, ButtonState.Released, ButtonState.Released);
        }
        void Taste(Keys k)
        {
            var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                      ButtonState.Released, ButtonState.Released, ButtonState.Released);
            w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
            w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
        }

        // Unerkundet: das fremde Stadtzentrum lässt sich nicht auswählen
        if (w.Map.IsTileExplored(fremd.X, fremd.Y, 0))
            Console.WriteLine($"  --  {wer}: fremdes Stadtzentrum schon erkundet, Fall unerkundet übersprungen");
        else
        {
            Rechtsklick(Mitte(fremd));
            if (Gewaehlt() != null)
                verstoesse.Add($"{wer}: unerkundetes fremdes Stadtzentrum ausgewählt");
        }

        // Rechtsklick aufs Stadtzentrum, während Dorfbewohner ausgewählt sind
        Rechtsklick(dorf[0].Position - new Vector2(0, 10));
        if (!w.Auswahl().Contains(dorf[0]))
            verstoesse.Add($"{wer}: Rechtsklick auf einen Dorfbewohner wählt ihn nicht aus");
        Rechtsklick(Mitte(tc));
        if (Gewaehlt() != tc)
            verstoesse.Add($"{wer}: Rechtsklick aufs Stadtzentrum wählt es nicht aus");
        if (w.Auswahl().Count > 0 || dorf.Any(u => u.IsSelected))
            verstoesse.Add($"{wer}: mit dem Stadtzentrum bleiben Einheiten ausgewählt");
        // Auch oben im Bild, über der Grundfläche: dort sieht man das Gebäude
        w.Call("SelectBuilding", new object[] { null });
        Rechtsklick(new Vector2((tc.X + tc.Width / 2f) * T, (tc.Y + tc.Height) * T - 2));
        if (Gewaehlt() != tc)
            verstoesse.Add($"{wer}: Rechtsklick knapp über der Unterkante trifft das Stadtzentrum nicht");
        var mitTc = Tasten();
        // W ist seit P2 der Webstuhl
        if (!mitTc.SequenceEqual(new[] { "Q", "W", "A", "." }))
            verstoesse.Add($"{wer}: mit Stadtzentrum Tasten [{string.Join(" ", mitTc)}], erwartet Q W A .");
        string s = Status(tc);
        if (!s.StartsWith("Stadtzentrum") || !s.Contains($"{tc.Health}/{tc.MaxHealth} LP"))
            verstoesse.Add($"{wer}: Status '{s}' nennt nicht Name und Lebenspunkte");

        // Q bildet aus, der Status zeigt es
        Taste(Keys.Q);
        Taste(Keys.Q);
        if (tc.Training.Count != 2)
            verstoesse.Add($"{wer}: zweimal Q - {tc.Training.Count} in der Ausbildung, erwartet 2");
        w.LaufeBis(() => false, 5f);
        s = Status(tc);
        if (!s.Contains("bildet aus: Dorfbewohner") || !s.Contains("%") || !s.Contains("+1 in der Warteschlange"))
            verstoesse.Add($"{wer}: Status während der Ausbildung '{s}'");
        if (s.Any(c => c < 32 || c > 254))
            verstoesse.Add($"{wer}: Status enthält Zeichen außerhalb 32 bis 254 ('{s}')");

        // Ein Dorfbewohner ausgewählt: kein Q, kein A, Q bildet nicht aus
        Rechtsklick(dorf[0].Position - new Vector2(0, 10));
        if (Gewaehlt() != null)
            verstoesse.Add($"{wer}: Rechtsklick auf einen Dorfbewohner lässt das Gebäude ausgewählt");
        var mitDorf = Tasten();
        if (mitDorf.Contains("Q") || mitDorf.Contains("A") || !mitDorf.Contains("H"))
            verstoesse.Add($"{wer}: mit Dorfbewohner Tasten [{string.Join(" ", mitDorf)}], erwartet Bautasten ohne Q und A");
        int inAusbildung = tc.Training.Count;
        Taste(Keys.Q);
        if (tc.Training.Count != inAusbildung)
            verstoesse.Add($"{wer}: Q ohne ausgewähltes Stadtzentrum bildet aus");

        // Linksklick mit Dorfbewohnern aufs Stadtzentrum ist ein Befehl, keine Auswahl
        Linksklick(Mitte(tc));
        if (Gewaehlt() != null)
            verstoesse.Add($"{wer}: Linksklick mit Dorfbewohnern wählt das Stadtzentrum aus");

        // Rechtsklick ins Leere: nichts ausgewählt, nur die Taste "."
        var leer = w.Map.GridToWorld(w.FreieKachel(dorf[0], 8));
        Rechtsklick(leer);
        var ohne = Tasten();
        if (Gewaehlt() != null || w.Auswahl().Count > 0 || !ohne.SequenceEqual(new[] { "." }))
            verstoesse.Add($"{wer}: nach Rechtsklick ins Leere Gebäude {Gewaehlt() ?? "keins"}, Tasten [{string.Join(" ", ohne)}]");

        // Ohne Auswahl wählt auch ein Linksklick das Gebäude
        Linksklick(Mitte(tc));
        if (Gewaehlt() != tc)
            verstoesse.Add($"{wer}: Linksklick ohne Auswahl wählt das Stadtzentrum nicht aus");

        // A startet den Aufstieg, der Status zeigt ihn
        Taste(Keys.A);
        if (ages.Target != Age.Feudal)
            verstoesse.Add($"{wer}: A mit Stadtzentrum startet keinen Aufstieg");
        else if (!Status(tc).Contains("Aufstieg in die Feudalzeit"))
            verstoesse.Add($"{wer}: Status während des Aufstiegs '{Status(tc)}'");

        TileMap.TestNoFog = true;
        try
        {
            // Fremd und erkundet: auswählbar, Status mit (Gegner), keine Tasten, Q wirkungslos
            Rechtsklick(Sichtbar(fremd));
            if (Gewaehlt() != fremd)
                verstoesse.Add($"{wer}: erkundetes fremdes Stadtzentrum nicht auswählbar");
            else
            {
                if (!Status(fremd).Contains("(Gegner)"))
                    verstoesse.Add($"{wer}: Status fremd '{Status(fremd)}' ohne (Gegner)");
                var tf = Tasten();
                if (!tf.SequenceEqual(new[] { "." }))
                    verstoesse.Add($"{wer}: mit fremdem Gebäude Tasten [{string.Join(" ", tf)}], erwartet nur .");
                int nahrung = w.P1.Resources[Resource.Food];
                Taste(Keys.Q);
                if (fremd.Training.Count != 0 || w.P1.Resources[Resource.Food] != nahrung)
                    verstoesse.Add($"{wer}: Q bei fremdem Stadtzentrum bildet aus");
            }

            // Ein zweites Stadtzentrum bildet selbst aus
            var platz = w.Bauplatz(BuildingType.TownCenter, dorf[0], 10);
            var zweites = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Stadtzentrum", 0, 4);
            Rechtsklick(Sichtbar(zweites));
            int ersteVorher = tc.Training.Count;
            Taste(Keys.Q);
            if (Gewaehlt() != zweites || zweites.Training.Count != 1 || tc.Training.Count != ersteVorher)
                verstoesse.Add($"{wer}: zweites Stadtzentrum - ausgewählt {Gewaehlt() == zweites}, Ausbildung dort {zweites.Training.Count}, im ersten {tc.Training.Count} (vorher {ersteVorher})");

            // Eine Baustelle zeigt ihren Fortschritt
            w.Waehle(new List<Unit> { dorf[1] });
            w.Set("selectedBuilding", null);
            var hausPlatz = w.Bauplatz(BuildingType.House, dorf[1], 4);
            w.Call("PlaceBuilding", BuildingType.House, hausPlatz);
            var haus = w.Map.Buildings.Last();
            w.LaufeBis(() => haus.Construction?.Progress > 0.1f, 30f);
            Rechtsklick(Sichtbar(haus));
            if (Gewaehlt() != haus || !Status(haus).Contains("Bau ") || !Status(haus).Contains("%"))
                verstoesse.Add($"{wer}: Baustelle - ausgewählt {Gewaehlt() == haus}, Status '{Status(haus)}'");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Rechts- und Linksklick, Q/A nur am eigenen Stadtzentrum, zweites bildet aus, fremd nur erkundet, Status mit Ausbildung, Aufstieg und Bau");
    }
}
