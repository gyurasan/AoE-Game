using System;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Inputs;
using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Core.Update;
using AgeOfEvolutions.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Input;

namespace AgeOfEvolutions.Core.Screens;

/// <summary>
/// Hauptmenü: Titel und Einträge auf einer Tafel in der Bildmitte, bedienbar
/// mit der Maus (Zeigen wählt, Klick startet) und mit der Tastatur
/// (Pfeiltasten, Enter). Alle Maße sind für 1080 px Fensterhöhe entworfen und
/// wachsen mit dem Fenster - vorher standen sie in festen Pixeln und
/// schrumpften bei hoher Auflösung zu einem Fleck oben in der Mitte, und die
/// Maus wurde gar nicht ausgewertet.
/// </summary>
public class MainMenuScreen : GameScreen
{
    // Entwurfshöhe der Maße unten; UiScale rechnet sie auf das Fenster um
    private const float DESIGN_HEIGHT = 1080f;
    private const int PANEL_WIDTH = 560, PANEL_TOP = 170;
    // Zehn Einträge (mit „Sprache“ und „Update“) passen samt Versionszeile über den Fußtext
    private const int ENTRY_WIDTH = 440, ENTRY_HEIGHT = 56, ENTRY_STEP = 67, ENTRY_TOP = 296;

    Texture2D menuButton;
    SoundEffect soundButton;

    // „Spiel laden" ist grau und nicht wählbar, solange es keine Spielstände gibt;
    // LoadContent schaltet den Eintrag frei, wenn welche da sind.
    // „Update" erscheint nur, wenn ein neueres Release vorliegt (RefreshUpdateEntry)
    readonly (string Text, bool Enabled)[] menuOptions =
    {
        (Lang.N("Neues Spiel"), true),
        (Lang.N("Karte"), true),
        (Lang.N("Land"), true),
        (Lang.N("Anzeige"), true),
        (Lang.N("Sprache"), true),
        (Lang.N("Spiel laden"), false),
        (Lang.N("Online zuschauen"), true),
        (Lang.N("Einstellungen"), true),
        (Lang.N("Beenden"), true),
        ("Update", false),
    };
    int selectedIndex = 0;

    // Der Karteneintrag wechselt bei jeder Wahl die Größe (Standard, Kontinent, World);
    // die Wahl bleibt in den Einstellungen gespeichert
    private const int MAP_ENTRY = 1;
    MapSize mapSize = MapSize.Standard;
    SettingsManager<AgeOfEvolutionsSettings> settingsManager;

    // Die KI-Stufe stand vom 2026-11-07 bis 2026-12-13 hier unter der Karte; seitdem
    // wieder in „Einstellungen“ (Nutzer: „Hier müsstest du KI in die Einstellungen
    // verschieben“).

    // Der Landeintrag (Nutzer 2026-11-07: „unter KI typ zur Auswahl“): jede Wahl
    // wechselt Europa, Ägypten, Wiking im Kreis und speichert sie in den
    // Einstellungen (MapStyle). „Neues Spiel“ baut die Karte in diesem Stil.
    private const int LAND_ENTRY = 2;
    MapStyle land = MapStyle.Europa;

    // Anzeige (Nutzer 2026-12-13: „Display Mode würde ich aber nicht unter Einstellungen
    // sondern direkt im Hauptmenu“): jede Wahl schaltet zwischen Vollbild und Fenster um
    // und speichert es (FullScreen). Der Text zeigt, wie das Spiel gerade läuft
    // (gdm.IsFullScreen nach dem Umschalten) - nie den gespeicherten Wert allein.
    private const int DISPLAY_ENTRY = 3;
    bool fullScreen;

    // Sprache (Nutzer 2026-12-13: „Im Hauptfenster sollte die Sprache auswählbar angezeigt
    // werden. Deutsch (default) und Englisch“): jede Wahl wechselt die Sprache der Oberfläche
    // (Lang.Current) und speichert sie (UiLanguage). Der Eintrag heißt in seiner Sprache
    // „Sprache: Deutsch“ bzw. „Language: English“.
    private const int LANGUAGE_ENTRY = 4;

    // „Spiel laden": öffnet die Liste aller Spielstände (LoadGameScreen)
    private const int LOAD_ENTRY = 5;
    // „Online zuschauen“ (Nutzer 2026-12-26): als Admin einem laufenden Spiel des Servers zusehen (WatchScreen)
    private const int WATCH_ENTRY = 6;
    private const int SETTINGS_ENTRY = 7, EXIT_ENTRY = 8;

    // Update (Nutzer 2026-10-18, Aussehen 2026-10-20: „nicht wie die anderen
    // menüs“): ein gewöhnlicher Menüeintrag unter „Beenden“, nur sichtbar, wenn
    // GitHubs neueste Version neuer ist; darunter eine kleine Zeile mit der
    // Version dieser Installation (UpdateService.VersionLine)
    private const int UPDATE_ENTRY = 9;
    readonly UpdateService updater = new UpdateService();
    bool updateEntryVisible;
    // Nach dem Update (Phase Done) beendet sich diese Version genau einmal
    bool exitRequested;

    // Beim Spielstart blendet die Tafel langsam auf, bei der Rückkehr aus
    // „Einstellungen“ oder „Spiel laden“ und beim Wechsel dorthin so schnell
    // wie diese Menüs (MenuScreen) - die Tafeln überblenden sich gleichmäßig
    private static readonly TimeSpan RETURN_TRANSITION = TimeSpan.FromSeconds(0.25);

    public MainMenuScreen()
    {
        TransitionOnTime = TimeSpan.FromSeconds(1.5);
        TransitionOffTime = RETURN_TRANSITION;
    }

    public override void LoadContent()
    {
        base.LoadContent();

        var content = ScreenManager.Game.Content;

        // Das Menübild zeichnet der BackgroundScreen darunter - es bleibt stehen,
        // während „Einstellungen“ und „Spiel laden“ über ihm wechseln.
        // Loaded defensively: a missing sound must not take the game down on startup.
        soundButton = TryLoad<SoundEffect>(content, "Sounds/PlayerGemCollected");

        // Die zuletzt gewählte Kartengröße
        settingsManager = ScreenManager.Game.Services.GetService<SettingsManager<AgeOfEvolutionsSettings>>();
        if (settingsManager != null)
        {
            int roh = Math.Clamp(settingsManager.Settings.MapSize, 0, 2);
            // Einmalmigration (2026-10-23, Kartengrößen): in alten Dateien heißt 1
            // „Groß“ und 2 „Maximal“ — das sind exakt die Karten, die heute Standard
            // und Kontinent heißen, also rutschen beide um eine Stufe ab. Die frühere
            // Standard (64×64) gibt es nicht mehr; ihre Datei wird neue Standard.
            // (Ohne Schreibzugriff: die Version wird beim nächsten Größenwechsel
            // mitgespeichert — hier soll keine Einstellungsdatei berührt werden.)
            if (settingsManager.Settings.MapSizeVersion < 1)
            {
                roh = roh switch { 1 => 0, 2 => 1, _ => roh };
                settingsManager.Settings.MapSizeVersion = 1;
            }
            mapSize = (MapSize)roh;
            // Die zuletzt gewählte Landart; Dateien ohne das Feld lesen als Europa ein
            land = (MapStyle)Math.Clamp(settingsManager.Settings.MapStyle, 0, 2);
        }

        // Die Anzeige, wie das Spiel gerade läuft
        fullScreen = ScreenManager.Game.Services.GetService<GraphicsDeviceManager>()?.IsFullScreen ?? false;

        // „Spiel laden" nur, wenn es einen Spielstand gibt
        RefreshLoadEntry();

        // Update-Prüfung im Hintergrund: blockiert den Menüstart nicht,
        // ohne Netz bleibt die Zeile bei "nicht möglich" — CheckLatest()
        // ist selbst exception-safe (UpdateService-VERTRAG). Daneben räumt
        // CleanupAfterUpdate die Sicherungen eines vorigen Updates weg.
        System.Threading.Tasks.Task.Run(() => updater.CheckLatest());
        System.Threading.Tasks.Task.Run(() => UpdateService.CleanupAfterUpdate(UpdateService.InstallDir));

        // 1x1 white texture, tinted per draw call for panels, plates and bars.
        menuButton = new Texture2D(ScreenManager.GraphicsDevice, 1, 1);
        menuButton.SetData(new[] { Color.White });
    }

    private static T TryLoad<T>(Microsoft.Xna.Framework.Content.ContentManager content, string asset)
        where T : class
    {
        try
        {
            return content.Load<T>(asset);
        }
        catch
        {
            return null;
        }
    }

    public override void UnloadContent()
    {
        menuButton?.Dispose();
        menuButton = null;
    }

    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        if (ScreenState == ScreenState.Active)
            TransitionOnTime = RETURN_TRANSITION;
        ExitAfterUpdate();
    }

    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        var keyboard = inputState.CurrentKeyboardStates[0];
        var prevKeyboard = inputState.LastKeyboardStates[0];
        var buffer = ScreenManager.GraphicsDevice.PresentationParameters;

        RefreshUpdateEntry();

        // Maus: Zeigen wählt, Loslassen über einem Eintrag startet ihn
        var (selected, activate) = EvaluateMouse(inputState.CurrentMouseState, inputState.LastMouseState,
                                                 buffer.BackBufferWidth, buffer.BackBufferHeight);
        if (selected != selectedIndex)
        {
            selectedIndex = selected;
            PlayClick();
        }
        if (activate)
        {
            HandleMenuSelect();
            return;
        }

        // Tastatur
        if (WasPressed(keyboard, prevKeyboard, Keys.Down))
            MoveSelection(1);
        else if (WasPressed(keyboard, prevKeyboard, Keys.Up))
            MoveSelection(-1);
        else if (WasPressed(keyboard, prevKeyboard, Keys.Enter) || WasPressed(keyboard, prevKeyboard, Keys.Space))
            HandleMenuSelect();
    }

    /// <summary>Der Menüklick in der „FX Lautstärke“ (vorher immer voll).</summary>
    private void PlayClick()
    {
        int percent = settingsManager?.Settings?.SoundVolume ?? 60;
        try { soundButton?.Play(Core.Audio.SoundBoard.EffectVolume(percent), 0f, 0f); }
        catch { /* kein Audiogerät */ }
    }

    private static bool WasPressed(KeyboardState current, KeyboardState previous, Keys key)
    {
        return current.IsKeyDown(key) && previous.IsKeyUp(key);
    }

    /// <summary>Auswahl um <paramref name="step"/> weiter, über gesperrte Einträge hinweg.</summary>
    private void MoveSelection(int step)
    {
        do
            selectedIndex = (selectedIndex + step + menuOptions.Length) % menuOptions.Length;
        while (!EntryEnabled(selectedIndex));
        PlayClick();
    }

    /// <summary>
    /// Auswertung der Maus für ein Bild, ohne Nebenwirkung - tools/spielablauf
    /// prüft sie direkt. Über einem aktiven Eintrag wählt eine Bewegung ihn aus,
    /// das Loslassen der linken Taste startet ihn; eine ruhende Maus überstimmt
    /// die Tastaturauswahl nicht. Rückgabe: die neue Auswahl und ob sie
    /// gestartet wird.
    /// </summary>
    private (int Selected, bool Activate) EvaluateMouse(MouseState current, MouseState last, int width, int height)
    {
        int hit = EntryAt(current.Position, width, height);
        if (hit < 0 || !EntryEnabled(hit))
            return (selectedIndex, false);
        bool moved = current.Position != last.Position;
        bool released = current.LeftButton == ButtonState.Released && last.LeftButton == ButtonState.Pressed;
        return (moved || released ? hit : selectedIndex, released);
    }

    /// <summary>Der sichtbare Eintrag unter dem Bildschirmpunkt, oder -1.</summary>
    private int EntryAt(Point p, int width, int height)
    {
        for (int i = 0; i < menuOptions.Length; i++)
        {
            if (EntryVisible(i) && EntryRect(i, width, height).Contains(p))
                return i;
        }
        return -1;
    }

    /// <summary>Wird der Eintrag gezeichnet? Alle außer „Update" ohne Angebot.</summary>
    private bool EntryVisible(int index)
        => index != UPDATE_ENTRY || updateEntryVisible;

    /// <summary>
    /// Ist der Eintrag wählbar? Sein eigener Zustand aus menuOptions; solange ein
    /// Update läuft oder die neue Version schon startet, sind dazu „Neues Spiel"
    /// und „Spiel laden" gesperrt - sonst liefe die alte Version weiter, während
    /// die neue aufgeht.
    /// </summary>
    private bool EntryEnabled(int index)
    {
        if (!menuOptions[index].Enabled || !EntryVisible(index))
            return false;
        if (index is 0 or LOAD_ENTRY or WATCH_ENTRY)
            return !updater.UpdateActive && updater.UpdatePhase != UpdateService.Phase.Done;
        return true;
    }

    private static float UiScale(int height) => height / DESIGN_HEIGHT;

    /// <summary>Text eines Eintrags; Karte, Land und Anzeige nennen die gewählte Größe, Landart und Darstellung.</summary>
    private string EntryText(int index) => index switch
    {
        MAP_ENTRY => Lang.F("Karte: {0}", Lang.T(MapSizes.Name(mapSize))),
        LAND_ENTRY => Lang.F("Land: {0}", Lang.T(MapStyles.Name(land))),
        DISPLAY_ENTRY => Lang.F("Anzeige: {0}", fullScreen ? Lang.T("Vollbild") : Lang.T("Fenster")),
        LANGUAGE_ENTRY => Lang.MenuEntry,
        UPDATE_ENTRY => menuOptions[index].Text,   // kommt schon übersetzt aus dem UpdateService
        _ => Lang.T(menuOptions[index].Text),
    };

    /// <summary>Die nächste Kartengröße im Wechsel Standard, Kontinent, World.</summary>
    private static MapSize NextMapSize(MapSize size) => (MapSize)(((int)size + 1) % 3);

    /// <summary>Die nächste Landart im Wechsel Europa, Ägypten, Wiking.</summary>
    private static MapStyle NextLand(MapStyle style) => (MapStyle)(((int)style + 1) % 3);

    /// <summary>Platte eines Eintrags im Fenster - dieselbe zum Zeichnen und Klicken.</summary>
    private static Rectangle EntryRect(int index, int width, int height)
    {
        float ui = UiScale(height);
        int w = (int)(ENTRY_WIDTH * ui), h = (int)(ENTRY_HEIGHT * ui);
        return new Rectangle((width - w) / 2, (int)((ENTRY_TOP + index * ENTRY_STEP) * ui), w, h);
    }

    /// <summary>
    /// Die kleine Versionszeile unter dem letzten sichtbaren Eintrag (Index
    /// <paramref name="lastEntry"/>): mittig, so breit wie eine Platte, ohne
    /// Überlappung mit ihr.
    /// </summary>
    private static Rectangle VersionRect(int lastEntry, int width, int height)
    {
        float ui = UiScale(height);
        int w = (int)(ENTRY_WIDTH * ui), h = (int)(32 * ui);
        int top = EntryRect(lastEntry, width, height).Bottom + (int)(12 * ui);
        return new Rectangle((width - w) / 2, top, w, h);
    }

    /// <summary>
    /// Gleicht den Eintrag „Update" mit dem UpdateService ab: Text aus
    /// updater.EntryText(), sichtbar nur mit Text (Angebot liegt vor), wählbar
    /// nur, wenn updater.CanStartUpdate. Verschwindet er, während er gewählt
    /// ist, springt die Auswahl auf „Neues Spiel".
    /// </summary>
    private void RefreshUpdateEntry()
    {
        string text = updater.EntryText();
        updateEntryVisible = text != null;
        menuOptions[UPDATE_ENTRY] = (text ?? "Update", text != null && updater.CanStartUpdate);
        if (!updateEntryVisible && selectedIndex == UPDATE_ENTRY)
            selectedIndex = 0;
    }

    /// <summary>
    /// Läuft die neue Version (Phase Done), beendet sich diese alte genau einmal:
    /// über UpdateService.ExitApp, wenn gesetzt (Tests), sonst regulär per
    /// Game.Exit(). Meldet true beim auslösenden Aufruf.
    /// </summary>
    private bool ExitAfterUpdate()
    {
        if (exitRequested || updater.UpdatePhase != UpdateService.Phase.Done)
            return false;
        exitRequested = true;
        if (UpdateService.ExitApp != null)
            UpdateService.ExitApp();
        else
            ScreenManager.Game.Exit();
        return true;
    }

    private void HandleMenuSelect()
    {
        if (!EntryEnabled(selectedIndex))
            return;
        PlayClick();

        switch (selectedIndex)
        {
            case 0: // Neues Spiel: erst die Frage, wie viele Gegner
                ScreenManager.AddScreen(new NewGameScreen(mapSize, land), ControllingPlayer);
                break;
            case MAP_ENTRY: // Kartengröße wechseln und merken
                mapSize = NextMapSize(mapSize);
                if (settingsManager != null)
                {
                    settingsManager.Settings.MapSize = (int)mapSize;
                    settingsManager.Save();
                }
                break;
            case LAND_ENTRY: // Landart wechseln und merken
                land = NextLand(land);
                if (settingsManager != null)
                {
                    settingsManager.Settings.MapStyle = (int)land;
                    settingsManager.Save();
                }
                break;
            case DISPLAY_ENTRY: // Vollbild und Fenster umschalten und merken
                ToggleDisplay();
                break;
            case LANGUAGE_ENTRY: // Deutsch und Englisch umschalten und merken
                Lang.Current = Lang.IsEnglish ? UiLanguage.Deutsch : UiLanguage.English;
                if (settingsManager != null)
                {
                    settingsManager.Settings.UiLanguage = (int)Lang.Current;
                    settingsManager.Save();
                }
                break;
            case LOAD_ENTRY: // Spiel laden: die Liste aller Spielstände
                ScreenManager.AddScreen(new LoadGameScreen(), ControllingPlayer);
                break;
            case WATCH_ENTRY:
                ScreenManager.AddScreen(new WatchScreen(), ControllingPlayer);
                break;
            case SETTINGS_ENTRY: // Settings
                ScreenManager.AddScreen(new SettingsScreen(), ControllingPlayer);
                break;
            case EXIT_ENTRY: // Exit
                ScreenManager.Game.Exit();
                break;
            case UPDATE_ENTRY: // Update laden, installieren, neu starten
                updater.BeginUpdate();
                break;
        }
    }

    /// <summary>
    /// Vollbild und Fenster umschalten: über das Spiel, nicht direkt am GraphicsDeviceManager -
    /// das Spiel stellt beim Verlassen des Vollbilds die Fenstergröße wieder her. Danach zeigt
    /// der Eintrag den echten Zustand und die Einstellungen merken ihn für den nächsten Start.
    /// </summary>
    private void ToggleDisplay()
    {
        if (ScreenManager?.Game is not AgeOfEvolutionsGame game)
            return;
        game.ToggleFullScreen();
        fullScreen = game.Services.GetService<GraphicsDeviceManager>()?.IsFullScreen ?? !fullScreen;
        if (settingsManager != null)
        {
            settingsManager.Settings.FullScreen = fullScreen;
            settingsManager.Save();
        }
    }

    /// <summary>
    /// Schaltet „Spiel laden" frei, wenn es Spielstände gibt, sonst sperrt es den Eintrag.
    /// LoadContent ruft sie auf; tools/spielablauf (Gruppe menue) prüft sie ohne Grafik.
    /// VERTRAG: menuOptions[LOAD_ENTRY] = ("Spiel laden", SaveGameStore.ListSaves().Count > 0);
    /// steht die Auswahl (selectedIndex) auf dem nun gesperrten Eintrag, springt sie auf
    /// 0 („Neues Spiel").
    /// </summary>
    private void RefreshLoadEntry()
    {
        menuOptions[LOAD_ENTRY] = (Lang.N("Spiel laden"), SaveGameStore.ListSaves().Count > 0);
        if (selectedIndex == LOAD_ENTRY && !menuOptions[LOAD_ENTRY].Enabled)
            selectedIndex = 0;
    }

    public override void Draw(GameTime gameTime)
    {
        var spriteBatch = ScreenManager.SpriteBatch;
        var width = ScreenManager.GraphicsDevice.PresentationParameters.BackBufferWidth;
        var height = ScreenManager.GraphicsDevice.PresentationParameters.BackBufferHeight;
        float ui = UiScale(height);
        int shadow = Math.Max(1, (int)(2 * ui));
        // Bild und Abdunklung liegen im BackgroundScreen darunter; beim Wechsel
        // blendet nur die Tafel - eine Schwarzblende ließ das Bild aufblitzen
        float alpha = TransitionAlpha;

        RefreshUpdateEntry();

        spriteBatch.Begin();

        // Tafel hinter Titel und Einträgen; reicht bis unter die Versionszeile
        int lastEntry = updateEntryVisible ? UPDATE_ENTRY : UPDATE_ENTRY - 1;
        var versionRect = VersionRect(lastEntry, width, height);
        int panelWidth = (int)(PANEL_WIDTH * ui);
        int panelTop = (int)(PANEL_TOP * ui);
        int panelBottom = versionRect.Bottom + (int)(20 * ui);
        var panel = new Rectangle((width - panelWidth) / 2, panelTop, panelWidth, panelBottom - panelTop);
        spriteBatch.Draw(menuButton, panel, new Color(30, 20, 10) * 0.88f * alpha);
        DrawBorder(spriteBatch, panel, Math.Max(2, (int)(3 * ui)), new Color(180, 140, 60) * alpha);

        DrawCentered(spriteBatch, "Age of Evolutions", new Vector2(width / 2f, panelTop + 78 * ui),
                     72 * ui, new Color(255, 215, 0), alpha, Math.Max(2, (int)(3 * ui)));

        for (int i = 0; i < menuOptions.Length; i++)
        {
            if (!EntryVisible(i))
                continue;
            var text = EntryText(i);
            bool enabled = EntryEnabled(i);
            var plate = EntryRect(i, width, height);
            bool selected = i == selectedIndex;

            spriteBatch.Draw(menuButton, plate, (selected
                ? new Color(100, 60, 30) * 0.95f
                : new Color(55, 38, 20) * 0.9f) * alpha);
            if (selected)
                DrawBorder(spriteBatch, plate, Math.Max(2, (int)(2 * ui)), new Color(255, 215, 0) * alpha);

            // Ein laufendes Update ist nicht wählbar, bleibt aber hell lesbar:
            // sein Text ist die Fortschrittsanzeige
            bool updateRunning = i == UPDATE_ENTRY && !enabled;
            var color = !enabled && !updateRunning ? new Color(120, 110, 95)
                      : selected ? new Color(255, 215, 0)
                                 : Color.LightGray;
            // Lange Texte (z. B. „Karte: Kontinent“) werden kleiner, statt über die Platte zu ragen
            float textHeight = 40 * ui;
            float room = plate.Width - 32 * ui;
            float textWidth = MenuStyle.TextWidth(ScreenManager, text, textHeight);
            if (textWidth > room)
                textHeight *= room / textWidth;
            DrawCentered(spriteBatch, text, plate.Center.ToVector2(), textHeight, color, alpha, shadow);

            // Download: dünner Balken am unteren Rand der Platte
            if (i == UPDATE_ENTRY && updater.UpdatePhase == UpdateService.Phase.Downloading
                && updater.ProgressTotal > 0)
            {
                double f = Math.Min(1.0, (double)updater.ProgressDone / updater.ProgressTotal);
                int inset = Math.Max(2, (int)(4 * ui));
                var bar = new Rectangle(plate.X + inset, plate.Bottom - inset - Math.Max(2, (int)(4 * ui)),
                                        (int)((plate.Width - 2 * inset) * f), Math.Max(2, (int)(4 * ui)));
                spriteBatch.Draw(menuButton, bar, new Color(255, 215, 0) * 0.85f * alpha);
            }
        }

        // Versionszeile: klein, gedämpft; lange Meldungen (Fehlergrund) werden
        // kleiner gezeichnet, statt über die Tafel zu ragen
        string line = updater.VersionLine();
        float lineHeight = 24 * ui;
        float lineWidth = MenuStyle.TextWidth(ScreenManager, line, lineHeight);
        if (lineWidth > versionRect.Width)
            lineHeight *= versionRect.Width / lineWidth;
        DrawCentered(spriteBatch, line, versionRect.Center.ToVector2(), lineHeight,
                     new Color(196, 184, 160), alpha, shadow);

        DrawCentered(spriteBatch, Lang.T("Maus oder Pfeiltasten: wählen   Klick oder Enter: starten"),
                     new Vector2(width / 2f, height - 36 * ui), 24 * ui, new Color(220, 210, 190), alpha, shadow);

        spriteBatch.End();
    }

    /// <summary>
    /// Text mit Schatten, mittig auf <paramref name="center"/> und
    /// <paramref name="pixelHeight"/> Pixel hoch. Die Schrift wählt
    /// ScreenManager.MenuFontFor passend zur Höhe (40 oder 80 pt), damit
    /// sie auf großen Fenstern nicht gestreckt und unscharf wird.
    /// </summary>
    private void DrawCentered(SpriteBatch spriteBatch, string text, Vector2 center, float pixelHeight,
                              Color color, float alpha, int shadow)
    {
        MenuStyle.DrawText(ScreenManager, text, center, pixelHeight, color, alpha, shadow);
    }

    private void DrawBorder(SpriteBatch spriteBatch, Rectangle rect, int thickness, Color color)
    {
        spriteBatch.Draw(menuButton, new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
        spriteBatch.Draw(menuButton, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
        spriteBatch.Draw(menuButton, new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
        spriteBatch.Draw(menuButton, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), color);
    }
}
