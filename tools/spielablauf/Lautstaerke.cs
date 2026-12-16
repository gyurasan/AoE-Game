using System.Reflection;
using AgeOfEvolutions.Core.Audio;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Settings;
using Microsoft.Xna.Framework;

// Lautstärke im laufenden Spiel (Nutzer 2026-12-16: „Die Sound (nicht die Musik) lässt sich zwar im
// Menü umstellen, hat aber scheinbar keine Wirkung“, dann: „Musik im Spiel hat eine eigene Einstellung …
// umbenennen in FX Lautstärke“). Das Spiel las beide Werte nur beim Laden, und die Musik hing auch an
// der Lautstärke. Jetzt liest Update sie in jedem Bild - auch während Pause und Einstellungen über dem
// Spiel liegen (fremder Fokus, verdeckt) -, die FX Lautstärke gilt nur für Geräusche, die Musik allein
// nach „Musik im Spiel“.
// Update selbst braucht den ScreenManager (gibt es ohne Grafik nicht): geprüft wird FollowVolumeSettings,
// und im übersetzten Update, dass es vor der Abfrage IsActive aufgerufen wird.
static class Lautstaerke
{
    public static void Pruefen(List<string> verstoesse)
    {
        const string wer = "Lautstärke";
        int vorher = verstoesse.Count;
        var w = new Welt();
        // SettingsManager<T> ist internal: per Reflection anlegen, Einstellungen im Speicher
        var verwalterTyp = typeof(AgeOfEvolutionsSettings).Assembly.GetType("AgeOfEvolutions.Core.Settings.SettingsManager`1")!
            .MakeGenericType(typeof(AgeOfEvolutionsSettings));
        var verwalter = Activator.CreateInstance(verwalterTyp, new SpeicherEinstellungen())!;
        var einstellungen = (AgeOfEvolutionsSettings)verwalterTyp.GetProperty("Settings")!.GetValue(verwalter)!;
        var brett = new SoundBoard(new Random(1));
        w.Set("_sounds", brett);
        w.Set("_settingsManager", verwalter);

        // Musik ganz eingeblendet und der Bildschirm ganz da - sonst wäre die Musik im Test immer 0 und jeder
        // Vergleich mit ihr leer
        w.Set("_musicFade", 1f);
        typeof(AgeOfEvolutions.Screens.GameScreen).GetField("transitionPosition", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(w.Bildschirm, 0f);
        if (w.Bildschirm.TransitionAlpha < 0.99f || (float)w.Call("GameMusicVolume") <= 0f)
            verstoesse.Add($"{wer}: Musik im Test nicht hörbar (Blende {w.Get("_musicFade")}, Übergang {w.Bildschirm.TransitionAlpha}) - die Musikprüfung wäre leer");

        // „FX Lautstärke“: jede Stufe gilt sofort für die Geräusche - die Musik bleibt, wie „Musik im Spiel“ sie will
        var gesehen = new List<string>();
        einstellungen.MusicVolume = 50;
        foreach (int prozent in GameplayOptions.SoundVolume)
        {
            einstellungen.SoundVolume = prozent;
            w.Call("FollowVolumeSettings");
            float master = brett.MasterVolume;
            if (Math.Abs(master - prozent / 100f) > 1e-4f)
                verstoesse.Add($"{wer}: FX Lautstärke {prozent} %, Weltgeräusche aber mit {master:0.00} (erwartet {prozent / 100f:0.00})");
            float blende = (float)w.Get("_musicFade") * w.Bildschirm.TransitionAlpha;
            float musik = (float)w.Call("GameMusicVolume");
            if (Math.Abs(musik - MenuMusic.GameVolume(50, blende)) > 1e-6f)
                verstoesse.Add($"{wer}: FX Lautstärke {prozent} % ändert die Musik ({musik}, erwartet {MenuMusic.GameVolume(50, blende)}) - die hat ihre eigene Einstellung");
            gesehen.Add($"{prozent}→{master:0.00}");
        }

        // FX Lautstärke ist das Maximum (Nutzer: „das maximum der Lautstärke für Geräusche die Dorfbewohner
        // und soldaten etc machen“): EmitSound spielt SoundMix mal ZoomLoudness mal MasterVolume - beide
        // Faktoren dürfen nie über 1 liegen, ganz nah und mitten im Bild genau 1
        const BindingFlags S = BindingFlags.NonPublic | BindingFlags.Static;
        var zoomLaut = typeof(RTSGameplayScreen).GetMethod("ZoomLoudness", S)!;
        var mix = typeof(RTSGameplayScreen).GetMethod("SoundMix", S)!;
        float hoechstZoom = 0f, hoechstMix = 0f;
        foreach (float z in new[] { 0.1f, 0.5f, 1f, 2f, 4f, 8f })
            hoechstZoom = Math.Max(hoechstZoom, (float)zoomLaut.Invoke(null, new object[] { z, 0.5f, 4f })!);
        var (vMin, vMax) = (new Vector2(0, 0), new Vector2(1000, 600));
        foreach (var ort in new[] { new Vector2(500, 300), new Vector2(0, 0), new Vector2(1000, 600), new Vector2(1100, 300), new Vector2(-400, -400) })
        {
            var (v, _) = ((float, float))mix.Invoke(null, new object[] { ort, vMin, vMax, 256f })!;
            hoechstMix = Math.Max(hoechstMix, v);
        }
        if (hoechstZoom > 1f + 1e-5f || hoechstMix > 1f + 1e-5f)
            verstoesse.Add($"{wer}: Zoom {hoechstZoom:0.00}, Lage {hoechstMix:0.00} - über 1 wäre ein Geräusch lauter als die FX Lautstärke");
        if (Math.Abs(hoechstZoom - 1f) > 1e-5f || Math.Abs(hoechstMix - 1f) > 1e-5f)
            verstoesse.Add($"{wer}: ganz nah im Bild nur {hoechstZoom * hoechstMix:0.00} der FX Lautstärke, erwartet genau sie");

        // „Musik im Spiel“: sofort übernommen, die Geräusche bleiben
        einstellungen.SoundVolume = 75;
        foreach (int prozent in GameplayOptions.MusicVolume)
        {
            einstellungen.MusicVolume = prozent;
            w.Call("FollowVolumeSettings");
            if ((int)w.Get("_musicPercent") != prozent)
                verstoesse.Add($"{wer}: „Musik im Spiel“ {prozent} %, das Spiel nimmt {w.Get("_musicPercent")}");
            float blende = (float)w.Get("_musicFade") * w.Bildschirm.TransitionAlpha;
            float musik = (float)w.Call("GameMusicVolume");
            if (Math.Abs(musik - MenuMusic.GameVolume(prozent, blende)) > 1e-6f)
                verstoesse.Add($"{wer}: Musik bei „Musik im Spiel“ {prozent} %: {musik}, erwartet {MenuMusic.GameVolume(prozent, blende)}");
            if (Math.Abs(brett.MasterVolume - 0.75f) > 1e-4f)
                verstoesse.Add($"{wer}: „Musik im Spiel“ {prozent} % ändert die Geräusche auf {brett.MasterVolume:0.00}");
        }

        // Ohne Einstellungsdienst (headless) bleibt der Wert, wie er ist
        w.Set("_settingsManager", null);
        brett.MasterVolume = 0.42f;
        w.Call("FollowVolumeSettings");
        if (Math.Abs(brett.MasterVolume - 0.42f) > 1e-6f)
            verstoesse.Add($"{wer}: ohne Einstellungsdienst änderte Update die Lautstärke auf {brett.MasterVolume}");

        // Update ruft FollowVolumeSettings in jedem Bild - vor „if (!IsActive) return“, sonst wirkte eine
        // Änderung erst nach dem Schließen von Pause und Einstellungen
        var aufrufe = Aufrufe(typeof(RTSGameplayScreen).GetMethod("Update", new[] { typeof(GameTime), typeof(bool), typeof(bool) })!);
        int folgen = aufrufe.IndexOf("FollowVolumeSettings"), aktiv = aufrufe.IndexOf("get_IsActive");
        if (folgen < 0)
            verstoesse.Add($"{wer}: Update ruft FollowVolumeSettings nicht auf");
        else if (aktiv >= 0 && folgen > aktiv)
            verstoesse.Add($"{wer}: Update ruft FollowVolumeSettings erst nach IsActive - unter Pause → Einstellungen wirkt nichts");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: FX sofort übernommen ({string.Join(", ", gesehen)}), FX ist das Maximum, Musik nur nach „Musik im Spiel“, Update vor IsActive");
    }

    /// <summary>Namen der Methoden, die <paramref name="m"/> der Reihe nach aufruft (call/callvirt im IL).</summary>
    static List<string> Aufrufe(MethodInfo m)
    {
        var il = m.GetMethodBody()!.GetILAsByteArray()!;
        var namen = new List<string>();
        for (int i = 0; i + 4 < il.Length; i++)
            if (il[i] == 0x28 || il[i] == 0x6F)   // call, callvirt
            {
                int token = BitConverter.ToInt32(il, i + 1);
                try
                {
                    if (m.Module.ResolveMethod(token) is { } ziel)
                    {
                        namen.Add(ziel.Name);
                        i += 4;
                    }
                }
                catch (ArgumentException) { }   // zufällig 0x28 in einem Operanden
            }
        return namen;
    }
}
