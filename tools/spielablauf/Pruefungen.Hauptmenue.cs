using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Settings;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

static partial class Pruefungen
{
    // Hauptmenü (E12): die Einträge stehen mittig, wachsen mit dem Fenster und
    // überlappen nicht; die Maus wählt beim Zeigen und startet beim Loslassen über
    // einem aktiven Eintrag, eine ruhende Maus überstimmt die Tastatur nicht, und
    // der gesperrte Eintrag „Spiel laden" lässt sich weder zeigen noch klicken noch
    // mit den Pfeiltasten erreichen. Seit 2026-12-13 steht unter „Anzeige“ die Sprache
    // (Nutzer: „Im Hauptfenster sollte die Sprache auswählbar angezeigt werden. Deutsch
    // (default) und Englisch“): ein Klick schaltet um, das Menü spricht sofort die neue
    // Sprache, und die Wahl steht in den Einstellungen. Ohne Grafik: EntryRect und EvaluateMouse
    // rechnen nur, MoveSelection spielt höchstens einen Ton, den es hier nicht gibt.
    // Entstanden am 2026-10-03: das Menü wertete die Maus gar nicht aus.
    internal static void Hauptmenue(List<string> verstoesse)
    {
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var typ = typeof(MainMenuScreen);
        MethodInfo Methode(string name) => typ.GetMethod(name, F)
            ?? throw new InvalidOperationException($"Methode MainMenuScreen.{name} nicht gefunden - umbenannt?");
        var auswahl = typ.GetField("selectedIndex", F)
            ?? throw new InvalidOperationException("Feld MainMenuScreen.selectedIndex nicht gefunden");
        var menue = new MainMenuScreen();
        const string wer = "Hauptmenü";
        int vorher = verstoesse.Count;

        MouseState Maus(Point p, bool gedrueckt) => new MouseState(p.X, p.Y, 0,
            gedrueckt ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released,
            ButtonState.Released, ButtonState.Released, ButtonState.Released);

        foreach (var (bw, bh) in new[] { (1280, 768), (2406, 1353), (4812, 2707) })
        {
            string fenster = $"{wer} {bw}x{bh}";
            Rectangle Platte(int i) => (Rectangle)Methode("EntryRect").Invoke(null, new object[] { i, bw, bh });
            (int, bool) Maus2(MouseState jetzt, MouseState zuvor)
                => ((int, bool))Methode("EvaluateMouse").Invoke(menue, new object[] { jetzt, zuvor, bw, bh });

            var platten = Enumerable.Range(0, 9).Select(Platte).ToList();
            for (int i = 0; i < platten.Count; i++)
            {
                var r = platten[i];
                if (Math.Abs(r.Center.X - bw / 2) > 1)
                    verstoesse.Add($"{fenster}: Eintrag {i} nicht mittig ({r})");
                if (r.Top < 0 || r.Bottom > bh)
                    verstoesse.Add($"{fenster}: Eintrag {i} ragt aus dem Fenster ({r})");
                if (r.Height < bh * 0.05f)
                    verstoesse.Add($"{fenster}: Eintrag {i} nur {r.Height} px hoch - bei {bh} px Fensterhöhe zu klein");
                if (i > 0 && r.Top < platten[i - 1].Bottom)
                    verstoesse.Add($"{fenster}: Eintrag {i} überlappt Eintrag {i - 1}");
            }

            var abseits = new Point(2, 2);
            // Einträge: 0 Neues Spiel, 1 Karte, 2 Land, 3 Anzeige, 4 Sprache, 5 Spiel laden (gesperrt),
            // 6 Online zuschauen, 7 Einstellungen, 8 Beenden
            auswahl.SetValue(menue, 0);
            if (Maus2(Maus(platten[7].Center, false), Maus(abseits, false)) != (7, false))
                verstoesse.Add($"{fenster}: Zeigen auf „Einstellungen“ wählt sie nicht aus");
            if (Maus2(Maus(platten[7].Center, false), Maus(platten[7].Center, false)) != (0, false))
                verstoesse.Add($"{fenster}: ruhende Maus überstimmt die Tastaturauswahl");
            if (Maus2(Maus(platten[8].Center, false), Maus(platten[8].Center, true)) != (8, true))
                verstoesse.Add($"{fenster}: Klick auf „Beenden“ startet ihn nicht");
            if (Maus2(Maus(platten[6].Center, false), Maus(platten[6].Center, true)) != (6, true))
                verstoesse.Add($"{fenster}: Klick auf „Online zuschauen“ öffnet es nicht");
            if (Maus2(Maus(platten[0].Center, false), Maus(platten[0].Center, true)) != (0, true))
                verstoesse.Add($"{fenster}: Klick auf „Neues Spiel“ startet es nicht");
            if (Maus2(Maus(platten[1].Center, false), Maus(platten[1].Center, true)) != (1, true))
                verstoesse.Add($"{fenster}: Klick auf „Karte“ wechselt die Größe nicht");
            if (Maus2(Maus(platten[2].Center, false), Maus(platten[2].Center, true)) != (2, true))
                verstoesse.Add($"{fenster}: Klick auf „Land“ wechselt die Landart nicht");
            if (Maus2(Maus(platten[3].Center, false), Maus(platten[3].Center, true)) != (3, true))
                verstoesse.Add($"{fenster}: Klick auf „Anzeige“ schaltet nicht um");
            if (Maus2(Maus(platten[4].Center, false), Maus(platten[4].Center, true)) != (4, true))
                verstoesse.Add($"{fenster}: Klick auf „Sprache“ schaltet nicht um");
            if (Maus2(Maus(platten[5].Center, false), Maus(platten[5].Center, true)) != (0, false))
                verstoesse.Add($"{fenster}: der gesperrte Eintrag „Spiel laden“ reagiert auf die Maus");
            if (Maus2(Maus(abseits, false), Maus(abseits, true)) != (0, false))
                verstoesse.Add($"{fenster}: Klick neben das Menü startet etwas");
        }

        auswahl.SetValue(menue, 1);
        Methode("MoveSelection").Invoke(menue, new object[] { 1 });
        if ((int)auswahl.GetValue(menue) != 2)
            verstoesse.Add($"{wer}: Pfeil nach unten von „Karte“ landet auf {auswahl.GetValue(menue)}, erwartet 2 („Land“)");
        Methode("MoveSelection").Invoke(menue, new object[] { 1 });
        if ((int)auswahl.GetValue(menue) != 3)
            verstoesse.Add($"{wer}: Pfeil nach unten von „Land“ landet auf {auswahl.GetValue(menue)}, erwartet 3 („Anzeige“)");
        Methode("MoveSelection").Invoke(menue, new object[] { 1 });
        if ((int)auswahl.GetValue(menue) != 4)
            verstoesse.Add($"{wer}: Pfeil nach unten von „Anzeige“ landet auf {auswahl.GetValue(menue)}, erwartet 4 („Sprache“)");
        Methode("MoveSelection").Invoke(menue, new object[] { 1 });
        if ((int)auswahl.GetValue(menue) != 6)
            verstoesse.Add($"{wer}: Pfeil nach unten von „Sprache“ landet auf {auswahl.GetValue(menue)}, erwartet 6 (über das gesperrte „Spiel laden“ hinweg)");
        Methode("MoveSelection").Invoke(menue, new object[] { -1 });
        if ((int)auswahl.GetValue(menue) != 4)
            verstoesse.Add($"{wer}: Pfeil nach oben von „Online zuschauen“ landet auf {auswahl.GetValue(menue)}, erwartet 4 („Sprache“)");

        // Der Karteneintrag nennt die Größe und wechselt Standard, Kontinent, World im Kreis
        var groesse = typ.GetField("mapSize", F)
            ?? throw new InvalidOperationException("Feld MainMenuScreen.mapSize nicht gefunden");
        var folge = new List<MapSize>();
        var jetzt = MapSize.Standard;
        for (int i = 0; i < 4; i++)
        {
            groesse.SetValue(menue, jetzt);
            var text = (string)Methode("EntryText").Invoke(menue, new object[] { 1 });
            if (text != $"Karte: {MapSizes.Name(jetzt)}")
                verstoesse.Add($"{wer}: der Karteneintrag heißt „{text}“ statt „Karte: {MapSizes.Name(jetzt)}“");
            folge.Add(jetzt);
            jetzt = (MapSize)Methode("NextMapSize").Invoke(null, new object[] { jetzt })!;
        }
        if (!folge.SequenceEqual(new[] { MapSize.Standard, MapSize.Continent, MapSize.World, MapSize.Standard }))
            verstoesse.Add($"{wer}: die Kartengröße wechselt {string.Join(" -> ", folge)} statt Standard -> Kontinent -> World -> Standard");
        if ((string)Methode("EntryText").Invoke(menue, new object[] { 0 }) != "Neues Spiel")
            verstoesse.Add($"{wer}: der erste Eintrag heißt nicht mehr „Neues Spiel“");

        // Die KI-Stufe steht seit 2026-12-13 nicht mehr im Hauptmenü, sondern in „Einstellungen“
        if (typ.GetField("aiLevel", F) != null || Enumerable.Range(0, 9).Any(i => ((string)Methode("EntryText").Invoke(menue, new object[] { i })).StartsWith("KI")))
            verstoesse.Add($"{wer}: die KI-Stufe steht noch im Hauptmenü");

        // Der Anzeigeeintrag nennt die Darstellung, wie das Spiel gerade läuft
        var anzeige = typ.GetField("fullScreen", F)
            ?? throw new InvalidOperationException("Feld MainMenuScreen.fullScreen nicht gefunden");
        foreach (var (vollbild, text) in new[] { (false, "Anzeige: Fenster"), (true, "Anzeige: Vollbild") })
        {
            anzeige.SetValue(menue, vollbild);
            string ist = (string)Methode("EntryText").Invoke(menue, new object[] { 3 });
            if (ist != text)
                verstoesse.Add($"{wer}: der Anzeigeeintrag heißt „{ist}“ statt „{text}“");
        }
        anzeige.SetValue(menue, false);

        // Der Landeintrag unter der Karte nennt die Landart und wechselt Europa, Ägypten, Wiking im Kreis
        var landart = typ.GetField("land", F)
            ?? throw new InvalidOperationException("Feld MainMenuScreen.land nicht gefunden");
        var laender = new List<string>();
        var l = MapStyle.Europa;
        for (int i = 0; i < 4; i++)
        {
            landart.SetValue(menue, l);
            laender.Add((string)Methode("EntryText").Invoke(menue, new object[] { 2 }));
            l = (MapStyle)Methode("NextLand").Invoke(null, new object[] { l })!;
        }
        if (!laender.SequenceEqual(new[] { "Land: Europa", "Land: Ägypten", "Land: Wiking", "Land: Europa" }))
            verstoesse.Add($"{wer}: der Landeintrag zeigt {string.Join(" -> ", laender)} statt Land: Europa -> Land: Ägypten -> Land: Wiking -> Land: Europa");
        landart.SetValue(menue, MapStyle.Europa);

        // Spiel laden (SV3, Plätze seit SV5): ohne Spielstand gesperrt - die Auswahl verlässt den
        // Eintrag -, mit Spielstand frei, mit der Maus startbar und mit den Pfeiltasten erreichbar.
        // Der Platz-Ordner kommt über AOE_SPEICHER_ORDNER aus %TEMP% - der echte Ordner neben den
        // Einstellungen bleibt unangetastet.
        string ordner = Path.Combine(Path.GetTempPath(), $"aoe-menue-{Guid.NewGuid():N}");
        Directory.CreateDirectory(ordner);
        Environment.SetEnvironmentVariable("AOE_SPEICHER_ORDNER", ordner);
        string pfad = Path.Combine(ordner, SaveGameStore.FILE_NAME);
        Rectangle Laden() => (Rectangle)Methode("EntryRect").Invoke(null, new object[] { 5, 1920, 1080 });
        (int, bool) Klick(Rectangle r) => ((int, bool))Methode("EvaluateMouse").Invoke(menue,
            new object[] { Maus(r.Center, false), Maus(r.Center, true), 1920, 1080 });
        try
        {
            auswahl.SetValue(menue, 5);
            Methode("RefreshLoadEntry").Invoke(menue, null);
            if ((int)auswahl.GetValue(menue) != 0)
                verstoesse.Add($"{wer}: ohne Spielstand bleibt die Auswahl auf dem gesperrten „Spiel laden“");
            if (Klick(Laden()) != (0, false))
                verstoesse.Add($"{wer}: ohne Spielstand lässt sich „Spiel laden“ anklicken");

            // Ein echter (kleiner) Spielstand, damit die Kopf-Lesung der Platzliste etwas vorfindet.
            new SaveGameStore(pfad).Save(new SaveGame
            {
                Version = SaveGame.CURRENT_VERSION,
                SavedAt = DateTime.Now,
                Players = { new PlayerSave { Id = 0, Name = "Spieler", Civilization = "Briten" } },
            });
            Methode("RefreshLoadEntry").Invoke(menue, null);
            if (Klick(Laden()) != (5, true))
                verstoesse.Add($"{wer}: mit Spielstand startet ein Klick „Spiel laden“ nicht");
            auswahl.SetValue(menue, 4);
            Methode("MoveSelection").Invoke(menue, new object[] { 1 });
            if ((int)auswahl.GetValue(menue) != 5)
                verstoesse.Add($"{wer}: mit Spielstand führt Pfeil nach unten von „Sprache“ auf {auswahl.GetValue(menue)} statt auf „Spiel laden“");

            File.Delete(pfad);
            Methode("RefreshLoadEntry").Invoke(menue, null);
            if ((int)auswahl.GetValue(menue) != 0 || Klick(Laden()) != (0, false))
                verstoesse.Add($"{wer}: nach dem Löschen des Spielstands ist „Spiel laden“ nicht wieder gesperrt");
        }
        finally
        {
            Environment.SetEnvironmentVariable("AOE_SPEICHER_ORDNER", null);
            if (Directory.Exists(ordner))
                Directory.Delete(ordner, recursive: true);
        }

        // Sprache: Deutsch ist der Anfang; ein Klick auf „Sprache“ schaltet auf Englisch, das Menü
        // spricht sofort Englisch, und die Wahl steht in den gespeicherten Einstellungen; ein
        // zweiter Klick schaltet zurück. Die Einstellungen liegen hier im Speicher, nicht auf der Platte.
        Sprachwahl(verstoesse, menue, Methode, auswahl);

        // Einstellungen (Nutzer 2026-12-13): Lautstärke - seit 2026-12-16 „FX Lautstärke“ -, daneben „Musik im Spiel“, die KI-Stufe;
        // Kampf-Abstand, Verbands-Abstand, Kamera-Tempo und die Anzeige stehen nicht mehr dort
        var seitenTyp = typ.Assembly.GetType("AgeOfEvolutions.Screens.SettingsScreen")
            ?? throw new InvalidOperationException("Klasse SettingsScreen nicht gefunden - umbenannt?");
        var seite = Activator.CreateInstance(seitenTyp, nonPublic: true)!;
        var optionen = ((System.Collections.IEnumerable)(seitenTyp.GetField("gameOptions", F)
            ?? throw new InvalidOperationException("Feld SettingsScreen.gameOptions nicht gefunden")).GetValue(seite)!).Cast<object>().ToList();
        string Feld(object o, string name) => o.GetType().GetField(name)!.GetValue(o)!.ToString()!;
        var namen = optionen.Select(o => Feld(o, "Label")).ToList();
        var erwartet = new[] { "FX Lautstärke", "Musik im Spiel", "KI", "Startkapital", "Bevölkerungsgrenze",
                               "Einheiten-Tempo", "Sammeln", "Produktion", "Jahreszeiten" };
        if (!namen.SequenceEqual(erwartet))
            verstoesse.Add($"Einstellungen: Optionen {string.Join(", ", namen)} statt {string.Join(", ", erwartet)}");
        var ki = optionen.FirstOrDefault(o => Feld(o, "Label") == "KI");
        if (ki != null)
        {
            var format = (Func<int, string>)ki.GetType().GetField("Format")!.GetValue(ki)!;
            var stufen = ((int[])ki.GetType().GetField("Steps")!.GetValue(ki)!).Select(format).ToList();
            if (!stufen.SequenceEqual(new[] { "Defense", "Normal", "This is Sparta" }))
                verstoesse.Add($"Einstellungen: die KI-Stufen heißen {string.Join(", ", stufen)}");
        }
        if (new AgeOfEvolutionsSettings().MusicVolume != 50)
            verstoesse.Add($"Einstellungen: „Musik im Spiel“ steht nicht auf 50 %, sondern {new AgeOfEvolutionsSettings().MusicVolume}");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: mittig, wächst mit dem Fenster, Zeigen wählt, Klick startet, „Spiel laden“ nur mit Spielstand, Karte wechselt die Größe, Land die Landart, Anzeige zeigt Vollbild/Fenster, Sprache schaltet Deutsch/Englisch und merkt es; Einstellungen mit Musik im Spiel (50 %) und KI");
    }
}
