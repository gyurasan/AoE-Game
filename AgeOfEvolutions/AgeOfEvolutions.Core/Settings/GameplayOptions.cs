using AgeOfEvolutions.Core.Localization;

namespace AgeOfEvolutions.Core.Settings;

/// <summary>
/// Die erlaubten Wertschritte der Spielmöglichkeiten in den Einstellungen.
/// Das Menü blätter bei jedem Klick auf die nächste Stufe (zurück zum Anfang,
/// wenn die höchste erreicht ist) und zeigt die gewählte Stufe an; der
/// Spielbildschirm liest die rohe Zahl aus den Einstellungen und rechnet selbst
/// die Einheit. Die Defaults in <see cref="AgeOfEvolutionsSettings"/> sind
/// exakt die bisherigen Hartwerte des Spiels.
/// </summary>
public static class GameplayOptions
{
    // --- Lautstärke (Prozent) --------------------------------------------
    public static readonly int[] SoundVolume = { 0, 25, 50, 75, 100 };

    // --- Musik im Spiel (Prozent der Menümusik) --------------------------------
    // Nutzer 2026-12-13: die Menümusik läuft auch im Spiel, solange es keine eigene gibt,
    // „per default mit 50% der Menü Lautstärke“
    public static readonly int[] MusicVolume = { 0, 25, 50, 75, 100 };

    // --- KI-Schwierigkeit (Index) -----------------------------------------
    // Drei Stufen seit 2026-11-07: Defense greift nie an, Normal in Wellen,
    // This is Sparta in Aufstellung (AoE.Core.Ai.AiProfile.ForLevel)
    public static readonly int[] AiDifficulty = { 0, 1, 2 };
    public static readonly string[] AiNames = { "Defense", "Normal", "This is Sparta" };

    /// <summary>Name einer gespeicherten KI-Stufe; ältere Einstellungen kannten noch
    /// Stufe 3 (Extrem), die heute This is Sparta ist.</summary>
    public static string AiName(int level) => Lang.T(AiNames[System.Math.Clamp(level, 0, AiNames.Length - 1)]);

    // --- Startkapital (Index) ----------------------------------------------
    public static readonly int[] StartingCapital = { 0, 1, 2 };
    public static readonly string[] CapitalNames = { Lang.N("Arm"), "Normal", Lang.N("Reich") };

    // --- Bevölkerungsgrenze (Plätze) ----------------------------------------
    public static readonly int[] PopulationCap = { 100, 200, 400 };

    // --- Tempos (Prozent) ---------------------------------------------------
    public static readonly int[] UnitSpeed = { 50, 100, 150, 200 };
    public static readonly int[] GatherSpeed = { 50, 100, 150, 200 };
    public static readonly int[] ProductionSpeed = { 100, 150, 200, 400 };

    // Kampf-Abstand, Verbands-Abstand und Kamera-Tempo sind seit 2026-12-13 keine Optionen
    // mehr (Nutzer: „Kamera pan, Verbands Abstand und Kampfabstand kannst du rausnehmen
    // (auf 0.5 lassen)“) - das Spiel nimmt fest 0,5 Kachel und 800 px/s.

    // --- Jahreszeiten (Minuten je Jahr, 0 = aus; JZ2) ---------------------------
    public static readonly int[] SeasonYearMinutes = { 0, 12, 20, 40 };

    /// <summary>Anzeige der Jahreslänge: 0 → "aus", 20 → "20 min je Jahr".</summary>
    public static string YearLength(int minutes)
        => minutes <= 0 ? Lang.T("aus") : Lang.F("{0} min je Jahr", minutes);

    /// <summary>
    /// Die nächste Stufe nach <paramref name="current"/> in der Liste
    /// <paramref name="steps"/>; über der höchsten Stufe geht es zurück zur
    /// ersten ("blätter durcheinander," wie die Kartenwahl im Hauptmenü).
    /// </summary>
    public static int Next(int current, int[] steps)
    {
        foreach (int value in steps)
            if (value > current)
                return value;
        return steps[0];
    }

    /// <summary>Prozentzahl als Mehrfach-Anzeige: 50 → "0.5×", 100 → "1×".</summary>
    public static string Percent(int percent)
        => (percent / 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "×";

    /// <summary>Hundertstel-Kachel als Anzeige: 50 → "0.5 Kachel".</summary>
    public static string TileHunderts(int hunderts)
        => (hunderts / 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + Lang.T(" Kachel");
}
