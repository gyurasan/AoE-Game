using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using BuildingType = AoE.Core.Entities.BuildingType;

static partial class Pruefungen
{
    // Teil von TypAuswahl (Nutzer 2026-12-23): Umschalt und eine Gruppe (Zifferntaste oder Klick) nimmt sie aus der
    // Auswahl. Umschalt und eine Einheit auf der Karte nimmt sie zur Auswahl dazu.
    private static void TypAuswahlErweitern(Welt w, string wer, List<string> verstoesse, List<Unit> dorf, Unit miliz,
                                            Unit bogen, Unit bogenZweit, Action<Keys> taste, Action<Keys> umschaltTaste)
    {
        const int bw = 2406, bh = 1353;
        bool Gelb(Unit u) => (bool)w.Call("InActiveGroup", u);
        List<Unit> Aktiv() => w.Auswahl().ToList();

        w.Waehle(new List<Unit> { dorf[0], dorf[1], miliz, bogen });
        // Umschalt + 1: die Dorfbewohner sind heraus, die übrigen aktiv
        umschaltTaste(Keys.D1);
        if (Aktiv().Count != 2 || dorf[0].IsSelected || dorf[1].IsSelected || !miliz.IsSelected || !bogen.IsSelected || Gelb(miliz))
            verstoesse.Add($"{wer}: Umschalt + 1 - {Aktiv().Count} Einheiten aktiv, erwartet Miliz und Bogenschütze");

        // Eine andere gelbe Gruppe bleibt gelb, solange zwei Arten übrig sind
        w.Waehle(new List<Unit> { dorf[0], dorf[1], miliz, bogen });
        taste(Keys.D3);
        umschaltTaste(Keys.D2);
        if (Aktiv().Count != 1 || !Gelb(bogen) || miliz.IsSelected || !dorf[0].IsSelected)
            verstoesse.Add($"{wer}: Umschalt + 2 mit gelbem Bogenschützen - {Aktiv().Count} Einheiten aktiv, erwartet weiter nur er in Gelb");
        // Die gelbe Gruppe selbst herausnehmen, per Klick auf ihre Taste
        w.Call("LayoutButtons");
        var knopf = w.TastenDetails().FirstOrDefault(t => t.Name == "Bogenschütze");
        if (knopf.Name == null)
            verstoesse.Add($"{wer}: keine Gruppentaste Bogenschütze");
        else
            w.Call("HandleHudButtons", knopf.Rect.Center, true);
        if (Aktiv().Count != 2 || bogen.IsSelected || !Aktiv().Contains(dorf[0]) || Gelb(dorf[0]))
            verstoesse.Add($"{wer}: Umschalt + Klick auf die gelbe Gruppe - {Aktiv().Count} Einheiten aktiv, erwartet die beiden Dorfbewohner");

        // D gehört wieder allein dem Hafen, auch mit gewählter Gruppe
        w.Waehle(new List<Unit> { dorf[0], dorf[1], miliz, bogen });
        taste(Keys.D1);
        w.Set("placing", null);
        taste(Keys.D);
        if (w.Get("placing") is not BuildingType.Dock || Aktiv().Count != 2 || !miliz.IsSelected)
            verstoesse.Add($"{wer}: D mit gewählter Gruppe - Setzmodus {w.Get("placing") ?? "aus"}, erwartet den Hafen und keine geänderte Auswahl");
        w.Set("placing", null);
        w.Waehle(new List<Unit> { dorf[0], dorf[1] });
        w.Set("placing", null);
        taste(Keys.D);
        if (w.Get("placing") is not BuildingType.Dock)
            verstoesse.Add($"{wer}: D mit Dorfbewohnern ohne Gruppe öffnet den Hafenbau nicht mehr");
        w.Set("placing", null);

        // Kamera auf eine freie Stelle neben den Einheiten: der zweite Bogenschütze bekommt sie für sich allein
        var platz = w.FreieKachel(dorf[0], 12);
        bogenZweit.Position = new Vector2((platz.X + 0.5f) * w.Map.TileSize, (platz.Y + 0.5f) * w.Map.TileSize);
        var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
        void Zeige(bool umschalt, bool links, bool rahmen)
        {
            void Bild(Vector2 p, bool gedrueckt) => w.Call("HandleRtsInput", gt,
                umschalt ? new KeyboardState(Keys.LeftShift) : new KeyboardState(),
                new MouseState((int)p.X, (int)p.Y, 0, gedrueckt && links ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released,
                               gedrueckt && !links ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released, ButtonState.Released));
            var mitte = new Vector2(bw / 2f, 56 + (bh - 256) / 2f);
            w.Set("cameraPosition", mitte / (float)w.Get("cameraZoom") - bogenZweit.Position);
            Bild(mitte, false);   // ClampCamera rückt die Kamera zurecht
            var ort = (Vector2)w.Call("WorldToScreen", bogenZweit.Position - new Vector2(0, 8));
            var d = rahmen ? new Vector2(6, 6) : Vector2.Zero;
            Bild(ort - d, true);
            Bild(ort + d, true);
            Bild(ort + d, false);
        }
        foreach (var (links, rahmen, art) in new[] { (false, false, "Rechtsklick"), (false, true, "Rahmen"), (true, false, "Linksklick") })
        {
            w.Waehle(new List<Unit> { dorf[0], miliz });
            bogenZweit.IsSelected = false;
            taste(Keys.D1);   // auch mit gewählter Gruppe zählt die ganze Auswahl
            Zeige(true, links, rahmen);
            if (!Aktiv().Contains(bogenZweit) || !Aktiv().Contains(dorf[0]) || !Aktiv().Contains(miliz) || !bogenZweit.IsSelected || !dorf[0].IsSelected)
                verstoesse.Add($"{wer}: Umschalt + {art} nimmt den zweiten Bogenschützen nicht dazu ({Aktiv().Count} Einheiten)");
            int anzahl = Aktiv().Count;
            Zeige(true, links, rahmen);
            if (Aktiv().Count != anzahl || Aktiv().Distinct().Count() != anzahl)
                verstoesse.Add($"{wer}: Umschalt + {art} auf eine schon gewählte Einheit ändert die Auswahl");
            Zeige(false, links, rahmen);
            if (!Aktiv().Contains(bogenZweit) || Aktiv().Contains(miliz) || miliz.IsSelected)
                verstoesse.Add($"{wer}: {art} ohne Umschalt ersetzt die Auswahl nicht");
        }
    }
}
