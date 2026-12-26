using System.Reflection;
using AgeOfEvolutions.Core.Audio;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Settings;
using Microsoft.Xna.Framework;

static partial class Pruefungen
{
    // Die Sprachwahl im Hauptmenü (Teil der Gruppe menue). Am Ende steht die Sprache wieder auf
    // Deutsch, auch wenn etwas wirft - die übrigen Prüfungen vergleichen deutsche Texte.
    internal static void Sprachwahl(List<string> verstoesse, MainMenuScreen menue, Func<string, MethodInfo> Methode, FieldInfo auswahl)
    {
        const string wer = "Sprache";
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
        string Text(int i) => (string)Methode("EntryText").Invoke(menue, new object[] { i });
        var speicher = new SpeicherEinstellungen();
        var verwalterTyp = typeof(MainMenuScreen).Assembly.GetType("AgeOfEvolutions.Core.Settings.SettingsManager`1")!
            .MakeGenericType(typeof(AgeOfEvolutionsSettings));
        var verwalter = Activator.CreateInstance(verwalterTyp, speicher)!;
        var feld = typeof(MainMenuScreen).GetField("settingsManager", F)
            ?? throw new InvalidOperationException("Feld MainMenuScreen.settingsManager nicht gefunden");
        var alt = feld.GetValue(menue);
        try
        {
            feld.SetValue(menue, verwalter);
            if (new AgeOfEvolutionsSettings().UiLanguage != 0 || AgeOfEvolutions.Core.Localization.Lang.IsEnglish)
                verstoesse.Add($"{wer}: Deutsch ist nicht der Anfang");
            if (Text(4) != "Sprache: Deutsch" || Text(0) != "Neues Spiel")
                verstoesse.Add($"{wer}: auf Deutsch heißen die Einträge „{Text(4)}“, „{Text(0)}“");

            auswahl.SetValue(menue, 4);
            Methode("HandleMenuSelect").Invoke(menue, null);
            var englisch = new[] { Text(0), Text(1), Text(2), Text(3), Text(4), Text(6), Text(7), Text(8) };
            var erwartet = new[] { "New Game", "Map: Standard", "Land: Europe", "Display: Window", "Language: English", "Watch online", "Settings", "Quit" };
            if (!AgeOfEvolutions.Core.Localization.Lang.IsEnglish || !englisch.SequenceEqual(erwartet))
                verstoesse.Add($"{wer}: nach dem Klick heißen die Einträge {string.Join(" | ", englisch)} statt {string.Join(" | ", erwartet)}");
            if (speicher.Gespeichert?.UiLanguage != 1)
                verstoesse.Add($"{wer}: Englisch steht nicht in den gespeicherten Einstellungen ({speicher.Gespeichert?.UiLanguage})");
            // Die gespeicherte Datei trägt die Sprache - so liest das Spiel sie beim nächsten Start
            var json = System.Text.Json.JsonSerializer.Serialize(speicher.Gespeichert);
            if (System.Text.Json.JsonSerializer.Deserialize<AgeOfEvolutionsSettings>(json)?.UiLanguage != 1)
                verstoesse.Add($"{wer}: die Sprache übersteht das Speichern als JSON nicht");
            // Im Spiel: die Leiste spricht dieselbe Sprache
            if (AgeOfEvolutions.Core.Localization.Lang.F("Bev. {0}/{1}", 4, 25) != "Pop. 4/25")
                verstoesse.Add($"{wer}: die Bevölkerung heißt auf Englisch „{AgeOfEvolutions.Core.Localization.Lang.F("Bev. {0}/{1}", 4, 25)}“");
            var fehlend = AgeOfEvolutions.Core.Localization.Lang.Missing;
            if (fehlend.Count > 0)
                verstoesse.Add($"{wer}: ohne Übersetzung angezeigt: {string.Join(", ", fehlend)}");

            Methode("HandleMenuSelect").Invoke(menue, null);
            if (AgeOfEvolutions.Core.Localization.Lang.IsEnglish || Text(4) != "Sprache: Deutsch" || Text(0) != "Neues Spiel"
                || speicher.Gespeichert?.UiLanguage != 0)
                verstoesse.Add($"{wer}: der zweite Klick schaltet nicht auf Deutsch zurück ({Text(4)}, gespeichert {speicher.Gespeichert?.UiLanguage})");
        }
        finally
        {
            AgeOfEvolutions.Core.Localization.Lang.Current = AgeOfEvolutions.Core.Localization.UiLanguage.Deutsch;
            feld.SetValue(menue, alt);
        }
    }

    // Klangbrett (Nutzer 2026-10-11: "die sound effekte sind scheinbar generiert aber noch nicht
    // eingebaut"): die Drossel des SoundBoard lässt jedes Geräusch höchstens alle MIN_GAP Sekunden
    // zu, jedes für sich, und ein abgelehnter Versuch verschiebt sie nicht. Ohne geladene Datei
    // bleibt Play stumm und belegt die Drossel nicht. Ob die Dateien wirklich laden, zeigt der
    // Start des Spiels (checks/s_klang.py) - ohne Spielfenster gibt es kein Audiogerät.
    internal static void Klangbrett(List<string> verstoesse)
    {
        const string wer = "Klangbrett";
        int vorher = verstoesse.Count;
        var brett = new SoundBoard(new Random(1));

        if (brett.Count("axt") != 0 || brett.Count("gibt es nicht") != 0)
            verstoesse.Add($"{wer}: ohne Laden meldet Count schon Varianten (axt {brett.Count("axt")})");
        if (brett.Play("axt", 1f, 0f, 0.0))
            verstoesse.Add($"{wer}: Play ohne geladene Datei meldet abgespielt");
        if (!brett.Allow("axt", 0.0))
            verstoesse.Add($"{wer}: nach einem stummen Play ist axt gedrosselt - Play darf die Drossel erst nach der Datei befragen");
        if (brett.Allow("axt", 0.03))
            verstoesse.Add($"{wer}: axt 0,03 s nach dem letzten erlaubt - MIN_GAP ist {SoundBoard.MIN_GAP} s");
        if (!brett.Allow("hammer", 0.03))
            verstoesse.Add($"{wer}: hammer 0,03 s nach axt gedrosselt - jedes Geräusch hat seine eigene Drossel");
        // 0,03 wurde abgelehnt: die Drossel zählt weiter ab 0,0, also ist 0,08 erlaubt
        if (!brett.Allow("axt", 0.08))
            verstoesse.Add($"{wer}: axt 0,08 s nach dem letzten erlaubten abgelehnt - verschiebt ein abgelehnter Versuch die Drossel?");
        if (brett.Allow("axt", 0.10))
            verstoesse.Add($"{wer}: axt 0,02 s nach dem letzten erlaubt");

        // Jedes Bild ein Versuch: durch kommt, was MIN_GAP nach dem letzten Durchgelassenen liegt
        var neu = new SoundBoard(new Random(2));
        int durch = 0, soll = 0;
        double letzte = double.NegativeInfinity;
        for (int i = 0; i < 60; i++)
        {
            if (neu.Allow("tod", i / 60.0))
                durch++;
            if (i / 60.0 - letzte >= SoundBoard.MIN_GAP)
            {
                soll++;
                letzte = i / 60.0;
            }
        }
        if (durch != soll)
            verstoesse.Add($"{wer}: bei 60 Versuchen in einer Sekunde kommen {durch} durch, erwartet {soll} (Abstand {SoundBoard.MIN_GAP} s)");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: ohne Datei stumm, Drossel {SoundBoard.MIN_GAP} s je Geräusch ({soll} je Sekunde), abgelehnte Versuche verschieben sie nicht");
    }

    // Zoomklang (Nutzer 2026-12-06): „zoomt man in die karte sollte die Lautstärke entsprechend lauter
    // werden … Zoomt man ganz raus hört man nur noch 10% der lautstärke“, dann „5% statt 10% wären
    // besser“. ZoomLoudness gibt den Faktor:
    // ganz nah 1, ganz fern SOUND_ZOOM_FAR, dazwischen je Mausrad-Rastung (fester Zoomfaktor) gleich
    // viel - also linear im Logarithmus des Zooms. Dass EmitSound ihn anwendet, prüft
    // tools/ollama-agent/checks/zl1_zoomklang.py (ohne Audiogerät hört der Ablauf nichts).
    internal static void Zoomklang(List<string> verstoesse)
    {
        const string wer = "Zoomklang";
        int vorher = verstoesse.Count;
        // Nutzer 2026-12-06 erst 10 %, gleich danach „5% statt 10% wären besser“
        const float FERN = 0.05f, SPANNE = 1f - FERN;
        float fern = (float)Welt.Konstante("SOUND_ZOOM_FAR");
        if (Math.Abs(fern - FERN) > 1e-6f)
            verstoesse.Add($"{wer}: SOUND_ZOOM_FAR ist {fern}, gewünscht sind {FERN:P0}");
        float Laut(float zoom, float min, float max) => (float)Statisch("ZoomLoudness", zoom, min, max);
        void Erwarte(string fall, float zoom, float min, float max, float soll)
        {
            float ist = Laut(zoom, min, max);
            if (float.IsNaN(ist) || Math.Abs(ist - soll) > 1e-3f)
                verstoesse.Add($"{wer}: ZoomLoudness({zoom}, {min}, {max}) {fall}: {ist:0.0000}, erwartet {soll:0.0000}");
        }

        // Grenzen wie bis 1080 px Fensterhöhe (MIN_ZOOM 0,5, MAX_ZOOM 4): 8-fach, also drei Verdopplungen
        Erwarte("ganz nah", 4f, 0.5f, 4f, 1f);
        Erwarte("ganz fern", 0.5f, 0.5f, 4f, FERN);
        Erwarte("beim Startzoom 1 (ein Drittel des Wegs)", 1f, 0.5f, 4f, FERN + SPANNE / 3f);
        Erwarte("bei Zoom 2 (zwei Drittel)", 2f, 0.5f, 4f, FERN + SPANNE * 2f / 3f);
        Erwarte("in der logarithmischen Mitte", MathF.Sqrt(2f), 0.5f, 4f, FERN + SPANNE / 2f);
        Erwarte("über dem Maximum", 6f, 0.5f, 4f, 1f);
        Erwarte("unter dem Minimum", 0.3f, 0.5f, 4f, FERN);
        Erwarte("bei Zoom 0", 0f, 0.5f, 4f, FERN);
        // Hohe Fenster: beide Grenzen wachsen mit ZoomScale, der Verlauf bleibt derselbe
        Erwarte("ganz nah bei ZoomScale 2,5", 10f, 1.25f, 10f, 1f);
        Erwarte("ganz fern bei ZoomScale 2,5", 1.25f, 1.25f, 10f, FERN);
        Erwarte("beim Startzoom 2,5 (ZoomScale 2,5)", 2.5f, 1.25f, 10f, FERN + SPANNE / 3f);
        // Ohne Spielraum (Maximum nicht über dem Minimum) bleibt alles voll
        Erwarte("ohne Spielraum", 1f, 2f, 2f, 1f);
        Erwarte("mit vertauschten Grenzen", 1f, 3f, 2f, 1f);

        // Je Mausrad-Rastung (ZOOM_STEP) gleich viel lauter, von ganz fern bis ganz nah
        const float STEP = 1.12f;
        float zoom = 0.5f, alt = Laut(zoom, 0.5f, 4f);
        float schritt = SPANNE * MathF.Log(STEP) / MathF.Log(8f);
        int rasten = 0;
        while (zoom * STEP < 4f)
        {
            zoom *= STEP;
            float neu = Laut(zoom, 0.5f, 4f);
            if (Math.Abs(neu - alt - schritt) > 1e-3f)
            {
                verstoesse.Add($"{wer}: Rastung {rasten + 1} (Zoom {zoom:0.000}) macht {neu - alt:+0.0000;-0.0000} lauter, erwartet {schritt:+0.0000} wie jede Rastung");
                break;
            }
            alt = neu;
            rasten++;
        }

        // Im Bildschirm: bis ans Ende hinein- bzw. herausgezoomt treffen MinZoom und MaxZoom genau
        foreach (var (bw, bh) in new[] { (1280, 768), (4812, 2707) })
        {
            var w = new Welt();
            w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
            w.Set("cameraZoom", 1f);
            var zeiger = new Vector2(bw / 2f, bh / 2f);
            float min = (float)w.Prop("MinZoom"), max = (float)w.Prop("MaxZoom");
            for (int i = 0; i < 60; i++)
                w.Call("ZoomAt", zeiger, STEP);
            float nah = Laut((float)w.Get("cameraZoom"), min, max);
            for (int i = 0; i < 120; i++)
                w.Call("ZoomAt", zeiger, 1f / STEP);
            float weit = Laut((float)w.Get("cameraZoom"), min, max);
            if (Math.Abs(nah - 1f) > 1e-3f || Math.Abs(weit - FERN) > 1e-3f)
                verstoesse.Add($"{wer} {bw}x{bh}: ganz hineingezoomt {nah:0.000}, ganz herausgezoomt {weit:0.000} - erwartet 1 und {FERN}");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: ganz nah 1, ganz fern {fern}, Startzoom {FERN + SPANNE / 3f:0.00}, {rasten} Rastungen zu je {schritt:+0.000}");
    }
}
