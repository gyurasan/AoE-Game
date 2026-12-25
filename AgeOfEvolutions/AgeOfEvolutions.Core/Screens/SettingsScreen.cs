using AgeOfEvolutions.Core.Localization;
using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.ScreenManagers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace AgeOfEvolutions.Screens;

/// <summary>
/// The settings screen is brought up over the top of the main menu
/// screen, and gives the user a chance to configure the game
/// in various hopefully useful ways.
/// </summary>
class SettingsScreen : MenuScreen
{
    private MenuEntry backMenuEntry;

    // Die Gameplay-Optionen; jede blätter bei einem Klick auf die nächste
    // Stufe (siehe GameplayOptions) und nimmt die gewählte in settingsManager.
    // Seit 2026-12-13 (Nutzer): die KI-Stufe steht wieder hier statt im Hauptmenü,
    // „Musik im Spiel“ neben der Lautstärke, die Anzeige (Vollbild/Fenster) im
    // Hauptmenü, und Kampf-Abstand, Verbands-Abstand und Kamera-Tempo sind keine
    // Optionen mehr (fest 0,5 Kachel, 800 px/s).
    private MenuEntry soundVolumeEntry;
    private MenuEntry musicVolumeEntry;
    private MenuEntry aiDifficultyEntry;
    private MenuEntry startingCapitalEntry;
    private MenuEntry populationCapEntry;
    private MenuEntry unitSpeedEntry;
    private MenuEntry gatherSpeedEntry;
    private MenuEntry productionSpeedEntry;
    private MenuEntry seasonsEntry;

    private SettingsManager<AgeOfEvolutionsSettings> settingsManager;

    // Hörprobe beim Umstellen der FX Lautstärke: der Klick des Hauptmenüs in der neuen Stufe
    private SoundEffect sampleSound;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsScreen"/> class.
    /// </summary>
    public SettingsScreen()
        : base(Lang.T("Einstellungen"))
    {
        // Create our menu entries.
        backMenuEntry = new MenuEntry(string.Empty);

        // Hook up menu event handlers.
        backMenuEntry.Selected += OnCancel;

        // Die Gameplay-Optionen, jede ein eigener Eintrag
        // „FX Lautstärke“ (Nutzer 2026-12-16): nur die Geräusche - Welt, Menüklick, Angriffswarnung;
        // die Musik im Spiel hat ihre eigene Einstellung, die Menümusik spielt fest
        soundVolumeEntry = AddGameOption(Lang.T("FX Lautstärke"), GameplayOptions.SoundVolume,
            () => settingsManager.Settings.SoundVolume, v => settingsManager.Settings.SoundVolume = v,
            v => v.ToString() + " %");
        // Hörprobe in der neuen Stufe (Nutzer 2026-12-16: die Lautstärke hatte „scheinbar keine Wirkung“)
        soundVolumeEntry.Selected += (sender, e) => PlaySample();
        // Musik im Spiel, in Prozent der Menümusik (Standard 50)
        musicVolumeEntry = AddGameOption(Lang.T("Musik im Spiel"), GameplayOptions.MusicVolume,
            () => settingsManager.Settings.MusicVolume, v => settingsManager.Settings.MusicVolume = v,
            v => v.ToString() + " %");
        // KI-Stufe: Defense, Normal, This is Sparta (ältere Dateien: 3 = Sparta)
        aiDifficultyEntry = AddGameOption(Lang.T("KI"), GameplayOptions.AiDifficulty,
            () => System.Math.Clamp(settingsManager.Settings.AiDifficulty, 0, GameplayOptions.AiNames.Length - 1),
            v => settingsManager.Settings.AiDifficulty = v,
            v => GameplayOptions.AiName(v));
        startingCapitalEntry = AddGameOption(Lang.T("Startkapital"), GameplayOptions.StartingCapital,
            () => settingsManager.Settings.StartingCapital, v => settingsManager.Settings.StartingCapital = v,
            v => Lang.T(GameplayOptions.CapitalNames[v]));
        populationCapEntry = AddGameOption(Lang.T("Bevölkerungsgrenze"), GameplayOptions.PopulationCap,
            () => settingsManager.Settings.PopulationCap, v => settingsManager.Settings.PopulationCap = v,
            v => v.ToString());
        unitSpeedEntry = AddGameOption(Lang.T("Einheiten-Tempo"), GameplayOptions.UnitSpeed,
            () => settingsManager.Settings.UnitSpeed, v => settingsManager.Settings.UnitSpeed = v,
            v => GameplayOptions.Percent(v));
        gatherSpeedEntry = AddGameOption(Lang.T("Sammeln"), GameplayOptions.GatherSpeed,
            () => settingsManager.Settings.GatherSpeed, v => settingsManager.Settings.GatherSpeed = v,
            v => GameplayOptions.Percent(v));
        productionSpeedEntry = AddGameOption(Lang.T("Produktion"), GameplayOptions.ProductionSpeed,
            () => settingsManager.Settings.ProductionSpeed, v => settingsManager.Settings.ProductionSpeed = v,
            v => GameplayOptions.Percent(v));
        // JZ2: Jahreszeiten aus oder 12 / 20 / 40 min je Jahr; gilt ab dem nächsten neuen Spiel
        seasonsEntry = AddGameOption(Lang.T("Jahreszeiten"), GameplayOptions.SeasonYearMinutes,
            () => settingsManager.Settings.SeasonYearMinutes, v => settingsManager.Settings.SeasonYearMinutes = v,
            v => GameplayOptions.YearLength(v));

        // Add entries to the menu.
        MenuEntries.Add(soundVolumeEntry);
        MenuEntries.Add(musicVolumeEntry);
        MenuEntries.Add(aiDifficultyEntry);
        MenuEntries.Add(startingCapitalEntry);
        MenuEntries.Add(populationCapEntry);
        MenuEntries.Add(unitSpeedEntry);
        MenuEntries.Add(gatherSpeedEntry);
        MenuEntries.Add(productionSpeedEntry);
        MenuEntries.Add(seasonsEntry);
        MenuEntries.Add(backMenuEntry);
    }

    /// <summary>
    /// Beschreibung einer Gameplay-Option: Beschriftung, Stufen und die
    /// Zugriffspfade auf settingsManager. Die Einträge werden im Konstruktor
    /// angelegt und in LoadContent beschriftet — davor ist settingsManager
    /// noch null (lazy), und der erste Text darf deshalb nicht da kommen.
    /// </summary>
    private class GameOption
    {
        public MenuEntry Entry;
        public string Label;
        public int[] Steps;
        public Func<int> Getter;
        public Action<int> Setter;
        public Func<int, string> Format;
    }

    private readonly List<GameOption> gameOptions = new();

    /// <summary>
    /// Ein Optionseintrag: bei jeder Auswahl die nächste Stufe setzen
    /// (über der höchsten Stufe zurück zur ersten) und die gewählte zeigen.
    /// Die Werte leben in settingsManager; PropertyChanged dort speichert.
    /// </summary>
    private MenuEntry AddGameOption(string label, int[] steps, Func<int> getter, Action<int> setter, Func<int, string> format)
    {
        MenuEntry entry = new MenuEntry(string.Empty);
        GameOption option = new GameOption
        {
            Entry = entry,
            Label = label,
            Steps = steps,
            Getter = getter,
            Setter = setter,
            Format = format,
        };
        entry.Selected += (sender, e) =>
        {
            if (settingsManager?.Settings is null)
                return;   // LoadContent noch nicht gelaufen: nichts zu wechseln
            int next = GameplayOptions.Next(option.Getter(), option.Steps);
            option.Setter(next);
            entry.Text = option.Label + ": " + option.Format(next);
        };
        gameOptions.Add(option);
        return entry;
    }

    /// <summary>Die aktuellen Werte aller Optionen in die Eintragstexte.</summary>
    private void SetGameOptionTexts()
    {
        if (settingsManager?.Settings is null)
            return;
        foreach (GameOption option in gameOptions)
            option.Entry.Text = option.Label + ": " + option.Format(option.Getter());
    }

    /// <summary>
    /// Loads content for the settings screen, including lazy loading services and setting initial values.
    /// </summary>
    public override void LoadContent()
    {
        base.LoadContent();

        // Lazy Load some things
        settingsManager ??= ScreenManager.Game.Services.GetService<SettingsManager<AgeOfEvolutionsSettings>>();

        settingsManager.Settings.PropertyChanged += (s, e) =>
        {
            SetMenuTexts();
            SetGameOptionTexts();

            settingsManager.Save();
        };

        SetMenuTexts();
        SetGameOptionTexts();

        try { sampleSound = ScreenManager.Game.Content.Load<SoundEffect>("Sounds/PlayerGemCollected"); }
        catch { sampleSound = null; }
    }

    /// <summary>Spielt die Hörprobe in der eingestellten FX Lautstärke (ohne Klang oder Audiogerät still).</summary>
    private void PlaySample()
    {
        if (sampleSound == null || settingsManager?.Settings is null)
            return;
        try { sampleSound.Play(AgeOfEvolutions.Core.Audio.SoundBoard.EffectVolume(settingsManager.Settings.SoundVolume), 0f, 0f); }
        catch { /* kein Audiogerät */ }
    }

    /// <summary>
    /// Fills in the latest values for the options screen menu text.
    /// </summary>
    private void SetMenuTexts()
    {
        // Deutsch statt der englischen Texte aus der Vorlage (Nutzer 2026-12-13: „Unter
        // Einstellung steht noch settings. Hier bitte alles auf Deutsch.“)
        backMenuEntry.Text = Lang.T("Zurück");

        Title = Lang.T("Einstellungen");
    }
}
