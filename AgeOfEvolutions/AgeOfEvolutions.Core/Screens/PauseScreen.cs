using System;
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
    /// <summary>Im eigenen Spiel.</summary>
    public PauseScreen() : this(false, false, null)
    {
    }

    /// <summary>In einem Spiel des Servers: Es läuft weiter, und gespeichert wird nicht.</summary>
    /// <param name="plays">Als Mitspieler - wer geht, gibt auf. Sonst als Zuschauer.</param>
    /// <param name="endForAll">Nur für den Admin beim Zuschauen: beendet das Spiel auf dem Server.</param>
    public PauseScreen(bool plays, Action endForAll) : this(true, plays, endForAll)
    {
    }

    private PauseScreen(bool online, bool plays, Action endForAll)
        : base(online ? Lang.T("Das Spiel läuft weiter") : Lang.T("Pause"))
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
        if (plays)
            quitGameMenuEntry.Selected += AskToSurrender;
        else
            quitGameMenuEntry.Selected += QuitGameMenuEntrySelected;

        // Add entries to the menu.
        MenuEntries.Add(resumeGameMenuEntry);
        if (!online)
            MenuEntries.Add(saveGameMenuEntry);
        MenuEntries.Add(settingsMenuEntry);
        if (online)
            quitGameMenuEntry.Text = plays ? Lang.T("Aufgeben und verlassen") : Lang.T("Zuschauen beenden");
        if (endForAll != null)
        {
            var end = new MenuEntry(Lang.T("Spiel für alle beenden"));
            end.Selected += (_, e) =>
            {
                var ask = new MessageBoxScreen(Lang.T("Spiel für alle beenden?") + "\n" + Lang.T("Dies lässt sich nicht rückgängig machen."));
                ask.Accepted += (_, _) => endForAll();
                ScreenManager.AddScreen(ask, e.PlayerIndex);
            };
            MenuEntries.Add(end);
        }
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

    // Anders als im eigenen Spiel mit Rückfrage: Zurück kann man nicht
    private void AskToSurrender(object sender, PlayerIndexEventArgs e)
    {
        var ask = new MessageBoxScreen(Lang.T("Aufgeben und das Spiel verlassen?") + "\n" + Lang.T("Dies lässt sich nicht rückgängig machen."));
        ask.Accepted += QuitGameMenuEntrySelected;
        ScreenManager.AddScreen(ask, e.PlayerIndex);
    }
}
