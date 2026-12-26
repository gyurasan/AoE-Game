using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Screens;

namespace AgeOfEvolutions.Screens;

/// <summary>
/// The pause menu comes up over the top of the game (Esc), giving the player
/// options to resume, save, change settings or quit. Deutsch wie das Hauptmenü.
/// „Spiel speichern" öffnet die Platzliste <see cref="SaveGameScreen"/> - es gibt
/// mehrere Plätze. „Einstellungen" öffnet dieselbe <see cref="SettingsScreen"/>
/// wie das Hauptmenü; „Zurück" kehrt hierher zurück. „Beenden" beendet das Spiel
/// sofort ins Hauptmenü, ohne Rückfrage (Nutzer 2026-12-13).
/// </summary>
class PauseScreen : MenuScreen
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PauseScreen"/> class.
    /// </summary>
    /// <param name="canSave">false beim Zuschauen: Das Spiel gehört dem Server.</param>
    public PauseScreen(bool canSave = true)
        : base(Lang.T("Pause"))
    {
        // Create our menu entries.
        MenuEntry resumeGameMenuEntry = new MenuEntry(Lang.T("Fortsetzen"));
        MenuEntry saveGameMenuEntry = new MenuEntry(Lang.T("Spiel speichern"));
        MenuEntry settingsMenuEntry = new MenuEntry(Lang.T("Einstellungen"));
        MenuEntry quitGameMenuEntry = new MenuEntry(Lang.T("Beenden"));

        // Hook up menu event handlers.
        resumeGameMenuEntry.Selected += OnCancel;
        saveGameMenuEntry.Selected += SaveGameMenuEntrySelected;
        settingsMenuEntry.Selected += SettingsMenuEntrySelected;
        quitGameMenuEntry.Selected += QuitGameMenuEntrySelected;

        // Add entries to the menu.
        MenuEntries.Add(resumeGameMenuEntry);
        if (canSave)
            MenuEntries.Add(saveGameMenuEntry);
        MenuEntries.Add(settingsMenuEntry);
        MenuEntries.Add(quitGameMenuEntry);
    }

    /// <summary>
    /// Öffnet die Platzliste zum Speichern (neuer Spielstand oder überschreiben).
    /// VERTRAG: ScreenManager.AddScreen(new SaveGameScreen(), ControllingPlayer).
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="PlayerIndexEventArgs"/> instance containing the event data.</param>
    private void SaveGameMenuEntrySelected(object sender, PlayerIndexEventArgs e)
    {
        ScreenManager.AddScreen(new SaveGameScreen(), ControllingPlayer);
    }

    /// <summary>
    /// Öffnet die Einstellungen über dem Pausenmenü - dieselbe
    /// <see cref="SettingsScreen"/> wie das Hauptmenü (Nutzer 2026-12-13:
    /// „Hier sollte auch das Einstellungs-Menü als Menüpunkt erscheinen").
    /// „Zurück" in den Einstellungen kehrt hierher zurück.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="PlayerIndexEventArgs"/> instance containing the event data.</param>
    private void SettingsMenuEntrySelected(object sender, PlayerIndexEventArgs e)
    {
        ScreenManager.AddScreen(new SettingsScreen(), ControllingPlayer);
    }

    /// <summary>
    /// Event handler for when the Quit Game menu entry is selected: das Spiel
    /// wird sofort beendet und das Hauptmenü geladen - ohne Rückfrage (Nutzer
    /// 2026-12-13: „soll nicht noch einmal fragen, ob man wirklich beenden will").
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="PlayerIndexEventArgs"/> instance containing the event data.</param>
    private void QuitGameMenuEntrySelected(object sender, PlayerIndexEventArgs e)
    {
        LoadingScreen.Load(ScreenManager, false, null, new BackgroundScreen(), new MainMenuScreen());
    }
}
