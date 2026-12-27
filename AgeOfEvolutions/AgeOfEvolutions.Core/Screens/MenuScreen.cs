using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core;
using AgeOfEvolutions.Core.Inputs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace AgeOfEvolutions.Screens;

/// <summary>
/// Base class for screens that contain a menu of options. The user can
/// move up and down to select an entry, or cancel to back out of the screen.
/// </summary>
/// <remarks>
/// Titel und Einträge stehen auf einer Tafel in der Bildmitte, im Stil des
/// Hauptmenüs (<see cref="MenuStyle"/>), gezeichnet in echten Fensterpixeln.
/// Vorher lief das Menü im 800×480-Raster mit der 14-pt-HUD-Schrift, die die
/// GlobalTransformation auf Fenstergröße streckte - auf großen Fenstern
/// verschwommen, und der gewählte Eintrag pulsierte dauernd.
/// </remarks>
abstract class MenuScreen : GameScreen
{
    // Entwurfsmaße für 1080 px Fensterhöhe; MenuStyle.UiScale rechnet sie um
    private const float TITLE_HEIGHT = 56f, TITLE_GAP = 28f, PANEL_PAD = 36f;
    private const float ENTRY_TEXT_HEIGHT = 34f, ENTRY_HEIGHT = 48f, ENTRY_STEP = 56f;
    private const float MIN_ENTRY_WIDTH = 520f, ENTRY_TEXT_PAD = 24f, WINDOW_MARGIN = 20f;

    private List<MenuEntry> menuEntries = new List<MenuEntry>();
    private int selectedEntry = 0;
    private string menuTitle;

    // Lage von Tafel, Titel und Einträgen im Fenster - dieselbe zum Zeichnen
    // und Klicken, in UpdateLayout aus Fenstergröße und Texten berechnet
    private readonly List<Rectangle> entryRects = new List<Rectangle>();
    private Rectangle panelRect;
    private Vector2 titleCenter;
    private float ui = 1f;

    // Ein Formular ist linksbündig und gleich breit, egal was darin steht
    private const float FORM_WIDTH = 760f, FORM_PAD = 52f, SMALL_TEXT = 27f, SMALL_LINE = 34f, FIELD_HEIGHT = 62f, LINK_HEIGHT = 42f, FORM_GAP = 16f;
    private static readonly Color FieldFill = new Color(16, 10, 5) * 0.95f, FieldBorder = new Color(120, 92, 45), Button = new Color(150, 98, 30), ButtonSelected = new Color(190, 128, 40);
    private readonly List<(string Text, float Y, float Height, Color Color)> formTexts = new List<(string, float, float, Color)>();

    /// <summary>Als Formular zeichnen: oben <see cref="Step"/>, Titel und <see cref="Intro"/>, dann die Einträge nach ihrem <see cref="MenuEntry.Look"/>.</summary>
    protected virtual bool IsForm => false;
    protected string Step { get; set; }
    protected string Intro { get; set; }

    // Der sichtbare Ausschnitt, wenn nicht alle Einträge ins Fenster passen
    private int firstShown, shownRows;
    private Rectangle scrollTrack, scrollThumb;

    /// <summary>So viele Einträge oben und unten bleiben beim Blättern stehen, z. B. „Zurück“.</summary>
    protected virtual (int Head, int Tail) Pinned => (0, 0);

    /// <summary>Zeigt eine blätternde Liste wieder von vorn, z. B. nach einer neuen Suche.</summary>
    protected void ScrollToTop() => firstShown = 0;

    /// <summary>
    /// Gets or sets the title of the menu screen.
    /// </summary>
    public string Title { get => menuTitle; set => menuTitle = value; }

    /// <summary>
    /// Gets the list of menu entries, so derived classes can add
    /// or change the menu contents.
    /// </summary>
    protected IList<MenuEntry> MenuEntries
    {
        get { return menuEntries; }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MenuScreen"/> class.
    /// </summary>
    /// <param name="menuTitle">The title of the menu screen.</param>
    public MenuScreen(string menuTitle)
    {
        this.menuTitle = menuTitle;

        TransitionOnTime = TimeSpan.FromSeconds(0.25);
        TransitionOffTime = TimeSpan.FromSeconds(0.25);
    }

    /// <summary>
    /// Loads content for the menu screen. This method is called once per game
    /// and is the place to load all content specific to the menu screen.
    /// </summary>
    public override void LoadContent()
    {
        base.LoadContent();
    }

    /// <summary>
    /// Responds to user input, changing the selected entry and accepting
    /// or canceling the menu.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    /// <param name="inputState">Provides the current state of input devices.</param>
    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        base.HandleInput(gameTime, inputState);

        UpdateLayout();

        // Handle touch input for mobile platforms.
        if (AgeOfEvolutionsGame.IsMobile)
        {
            var touchState = inputState.CurrentTouchState;
            if (touchState.Count > 0)
            {
                foreach (var touch in touchState)
                {
                    if (touch.State == TouchLocationState.Pressed)
                    {
                        ActivateEntryAt(touch.Position.ToPoint());
                    }
                }
            }
        }
        // Handle mouse input for desktop platforms.
        else if (AgeOfEvolutionsGame.IsDesktop)
        {
            // Wie im Hauptmenü: Zeigen wählt, Loslassen über einem Eintrag
            // startet ihn; eine ruhende Maus überstimmt die Tastatur nicht.
            // Fensterpixel, nicht CurrentCursorLocation - die ist ins
            // 800×480-Raster zurückgerechnet.
            MouseState mouse = inputState.CurrentMouseState;
            int hovered = EntryAt(mouse.Position);
            if (hovered >= 0 && mouse.Position != inputState.LastMouseState.Position)
                selectedEntry = hovered;

            if (inputState.IsLeftMouseButtonClicked())
            {
                ActivateEntryAt(mouse.Position);
            }
            else if (inputState.IsMiddleMouseButtonClicked())
            {
                OnSelectEntry(selectedEntry, PlayerIndex.One);
            }
        }

        // Move to the previous menu entry.
        if (inputState.IsMenuUp(ControllingPlayer))
        {
            selectedEntry--;

            if (selectedEntry < 0)
                selectedEntry = menuEntries.Count - 1;

            while (!menuEntries[selectedEntry].Enabled)
            {
                selectedEntry--;

                if (selectedEntry < 0)
                    selectedEntry = menuEntries.Count - 1;
            }
        }

        // Move to the next menu entry.
        if (inputState.IsMenuDown(ControllingPlayer))
        {
            selectedEntry++;

            if (selectedEntry >= menuEntries.Count)
                selectedEntry = 0;

            SetNextEnabledMenu();
        }

        // Accept or cancel the menu.
        PlayerIndex playerIndex;

        // Eine Seite weiter oder zurück
        int page = inputState.IsNewKeyPress(Keys.PageDown, ControllingPlayer, out playerIndex) ? 1
                 : inputState.IsNewKeyPress(Keys.PageUp, ControllingPlayer, out playerIndex) ? -1 : 0;
        if (page != 0)
        {
            selectedEntry = Math.Clamp(selectedEntry + page * Math.Max(1, shownRows), 0, menuEntries.Count - 1);
            SetNextEnabledMenu();
        }

        if (inputState.IsMenuSelect(ControllingPlayer, out playerIndex))
        {
            OnSelectEntry(selectedEntry, playerIndex);
        }
        else if (inputState.IsMenuCancel(ControllingPlayer, out playerIndex))
        {
            OnCancel(playerIndex);
        }

        // Delete key (Entf) or Y on the pad: a deletable entry raises
        // DeleteSelected - the screen itself confirms with the player.
        if (inputState.IsMenuDelete(ControllingPlayer, out playerIndex))
        {
            menuEntries[selectedEntry].OnDeleteSelected(playerIndex);
        }
    }

    /// <summary>Der wählbare Eintrag unter dem Fensterpunkt, oder -1.</summary>
    private int EntryAt(Point point)
    {
        for (int i = 0; i < entryRects.Count; i++)
        {
            if (menuEntries[i].Enabled && entryRects[i].Contains(point))
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Startet den Eintrag unter einem Klick oder einer Berührung, falls dort einer ist.
    /// </summary>
    /// <param name="point">Der Klickpunkt in Fensterpixeln.</param>
    private void ActivateEntryAt(Point point)
    {
        int hit = EntryAt(point);
        if (hit < 0)
            return;

        selectedEntry = hit;
        OnSelectEntry(selectedEntry, ControllingPlayer ?? PlayerIndex.One);
    }

    /// <summary>
    /// Sets the next enabled menu entry as the selected entry.
    /// </summary>
    private void SetNextEnabledMenu()
    {
        while (!menuEntries[selectedEntry].Enabled)
        {
            selectedEntry++;

            if (selectedEntry >= menuEntries.Count)
                selectedEntry = 0;
        }
    }

    /// <summary>
    /// Clamps the current selection to the entry list after the list has
    /// changed (e.g. a save slot was deleted), so navigation and activation
    /// stay in range.
    /// </summary>
    protected void ClampSelectedEntry()
    {
        if (selectedEntry < 0)
            selectedEntry = 0;
        else if (selectedEntry >= menuEntries.Count)
            selectedEntry = Math.Max(0, menuEntries.Count - 1);
    }

    protected int SelectedEntry => selectedEntry;

    /// <summary>Stellt die Auswahl auf einen Eintrag, z. B. auf die Wahl vom letzten Mal.</summary>
    protected void SelectEntry(int index)
    {
        selectedEntry = index;
        ClampSelectedEntry();
    }

    /// <summary>
    /// Handler for when the user has chosen a menu entry.
    /// </summary>
    /// <param name="entryIndex">The index of the selected menu entry.</param>
    /// <param name="playerIndex">The index of the player who triggered the selection.</param>
    protected virtual void OnSelectEntry(int entryIndex, PlayerIndex playerIndex)
    {
        menuEntries[entryIndex].OnSelectEntry(playerIndex);
    }

    /// <summary>
    /// Handler for when the user has canceled the menu.
    /// </summary>
    /// <param name="playerIndex">The index of the player who triggered the cancellation.</param>
    protected virtual void OnCancel(PlayerIndex playerIndex)
    {
        ExitScreen();
    }

    /// <summary>
    /// Helper overload makes it easy to use OnCancel as a MenuEntry event handler.
    /// </summary>
    /// <param name="sender">The object that triggered the event.</param>
    /// <param name="e">Event arguments containing the player index.</param>
    protected void OnCancel(object sender, PlayerIndexEventArgs e)
    {
        OnCancel(e.PlayerIndex);
    }

    /// <summary>
    /// Ordnet Tafel, Titel und Einträge im Fenster an: alle Einträge gleich
    /// breit (so breit wie der längste Text, mindestens MIN_ENTRY_WIDTH),
    /// untereinander, die ganze Tafel mittig im Fenster.
    /// </summary>
    private void UpdateLayout()
    {
        var parameters = ScreenManager.GraphicsDevice.PresentationParameters;
        int width = parameters.BackBufferWidth;
        int height = parameters.BackBufferHeight;
        ui = MenuStyle.UiScale(height);
        if (IsForm)
        {
            UpdateForm(width, height);
            return;
        }

        float entryWidth = MIN_ENTRY_WIDTH * ui;
        foreach (MenuEntry entry in menuEntries)
            entryWidth = Math.Max(entryWidth,
                MenuStyle.TextWidth(ScreenManager, entry.Text, ENTRY_TEXT_HEIGHT * ui) + 2 * ENTRY_TEXT_PAD * ui);
        if (!string.IsNullOrEmpty(menuTitle))
            entryWidth = Math.Max(entryWidth, MenuStyle.TextWidth(ScreenManager, menuTitle, TITLE_HEIGHT * ui));

        // Passt nicht alles ins Fenster, bleibt der Rand der Liste stehen und die Mitte blättert
        int fits = Math.Max(1, (int)((height / ui - 2 * PANEL_PAD - 2 * WINDOW_MARGIN - TITLE_HEIGHT - TITLE_GAP - ENTRY_HEIGHT) / ENTRY_STEP) + 1);
        var (head, tail) = menuEntries.Count > fits ? Pinned : (0, 0);
        int middle = menuEntries.Count - head - tail;
        shownRows = Math.Min(middle, Math.Max(1, fits - head - tail));
        firstShown = MenuWindow.First(middle, shownRows, selectedEntry - head, firstShown);
        int rows = head + shownRows + tail;

        float contentHeight = TITLE_HEIGHT + TITLE_GAP
                            + Math.Max(0, rows - 1) * ENTRY_STEP + ENTRY_HEIGHT;
        int panelWidth = (int)(entryWidth + 2 * PANEL_PAD * ui);
        int panelHeight = (int)((contentHeight + 2 * PANEL_PAD) * ui);
        panelRect = new Rectangle((width - panelWidth) / 2, (height - panelHeight) / 2, panelWidth, panelHeight);

        titleCenter = new Vector2(width / 2f, panelRect.Y + (PANEL_PAD + TITLE_HEIGHT / 2f) * ui);

        float entriesTop = panelRect.Y + (PANEL_PAD + TITLE_HEIGHT + TITLE_GAP) * ui;
        int entryLeft = (int)((width - entryWidth) / 2);
        entryRects.Clear();
        for (int i = 0; i < menuEntries.Count; i++)
        {
            // Ausgeblendete Einträge haben keine Fläche: weder zu sehen noch anzuklicken
            int row = i < head ? i : i >= head + middle ? i - middle + shownRows : i - firstShown;
            bool hidden = i >= head && i < head + middle && (row < head || row >= head + shownRows);
            entryRects.Add(hidden ? Rectangle.Empty
                : new Rectangle(entryLeft, (int)(entriesTop + row * ENTRY_STEP * ui), (int)entryWidth, (int)(ENTRY_HEIGHT * ui)));
        }

        scrollTrack = scrollThumb = Rectangle.Empty;
        if (shownRows < middle)
        {
            int trackTop = (int)(entriesTop + head * ENTRY_STEP * ui), trackHeight = (int)(((shownRows - 1) * ENTRY_STEP + ENTRY_HEIGHT) * ui);
            int thumbHeight = Math.Max((int)(24 * ui), trackHeight * shownRows / middle);
            scrollTrack = new Rectangle(entryLeft + (int)(entryWidth + 12 * ui), trackTop, Math.Max(4, (int)(10 * ui)), trackHeight);
            scrollThumb = scrollTrack with { Y = trackTop + (trackHeight - thumbHeight) * firstShown / (middle - shownRows), Height = thumbHeight };
        }
    }

    private void UpdateForm(int width, int height)
    {
        scrollTrack = scrollThumb = Rectangle.Empty;
        formTexts.Clear();
        entryRects.Clear();
        float inner = Math.Min(FORM_WIDTH * ui, width - 2 * (FORM_PAD + WINDOW_MARGIN) * ui), y = 0;
        float small(string text) => MenuStyle.TextWidth(ScreenManager, text, SMALL_TEXT * ui);
        void write(string text, float textHeight, float lineHeight, Color color)
        {
            formTexts.Add((text, y + lineHeight * ui / 2f, textHeight * ui, color));
            y += lineHeight * ui;
        }

        if (!string.IsNullOrEmpty(Step))
            write(Step, SMALL_TEXT, SMALL_LINE, MenuStyle.PanelBorder);
        write(Title ?? "", TITLE_HEIGHT, TITLE_HEIGHT + 10f, MenuStyle.Gold);
        foreach (string line in MenuStyle.Wrap(Intro, inner, small))
            write(line, SMALL_TEXT, SMALL_LINE, MenuStyle.Text);
        y += FORM_GAP * ui;

        foreach (MenuEntry entry in menuEntries)
        {
            if (entry.Look == EntryLook.Field && !string.IsNullOrEmpty(entry.Caption))
                write(entry.Caption, SMALL_TEXT, SMALL_LINE + 6f, MenuStyle.Text);
            // Der Hinweis behält Platz für zwei Zeilen, damit beim Tippen nichts springt
            float entryHeight = (entry.Look switch { EntryLook.Note => 2 * SMALL_LINE, EntryLook.Link => LINK_HEIGHT, _ => FIELD_HEIGHT }) * ui;
            entryRects.Add(new Rectangle(0, (int)y, (int)(entry.Look == EntryLook.Link ? Math.Min(inner, small(entry.Text)) : inner), (int)entryHeight));
            y += entryHeight + (entry.Look == EntryLook.Link ? 0 : FORM_GAP * ui);
        }

        int pad = (int)(FORM_PAD * ui);
        panelRect = new Rectangle((int)(width - inner) / 2 - pad, (int)(height - y) / 2 - pad, (int)inner + 2 * pad, (int)y + 2 * pad);
        for (int i = 0; i < entryRects.Count; i++)
        {
            Rectangle rect = entryRects[i];
            rect.Offset(panelRect.X + pad, panelRect.Y + pad);
            entryRects[i] = rect;
        }
    }

    private void DrawForm(float alpha)
    {
        int left = panelRect.X + (int)(FORM_PAD * ui), top = panelRect.Y + (int)(FORM_PAD * ui), shadow = Math.Max(1, (int)(2 * ui)), line = Math.Max(2, (int)(2 * ui));
        MenuStyle.DrawPanel(ScreenManager, panelRect, MenuStyle.PanelFill, MenuStyle.PanelBorder, Math.Max(2, (int)(3 * ui)), alpha);
        foreach (var (text, y, textHeight, color) in formTexts)
            MenuStyle.DrawTextLeft(ScreenManager, text, new Vector2(left, top + y), textHeight, color, alpha, shadow);

        for (int i = 0; i < menuEntries.Count; i++)
        {
            MenuEntry entry = menuEntries[i];
            Rectangle rect = entryRects[i];
            bool isSelected = IsActive && i == selectedEntry;
            switch (entry.Look)
            {
                case EntryLook.Field:
                    MenuStyle.DrawPanel(ScreenManager, rect, FieldFill, isSelected ? MenuStyle.Gold : FieldBorder, line, alpha);
                    float textPad = 18f * ui;
                    string shown = MenuStyle.Tail(entry.Text, rect.Width - 2 * textPad, text => MenuStyle.TextWidth(ScreenManager, text, ENTRY_TEXT_HEIGHT * ui));
                    MenuStyle.DrawTextLeft(ScreenManager, shown, new Vector2(rect.X + textPad, rect.Center.Y), ENTRY_TEXT_HEIGHT * ui, entry.Enabled ? Color.White : MenuStyle.TextDisabled, alpha, shadow);
                    break;
                case EntryLook.Button:
                    MenuStyle.DrawPanel(ScreenManager, rect, isSelected ? MenuStyle.PlateSelected : MenuStyle.Plate, isSelected ? MenuStyle.Gold : FieldBorder, line, alpha);
                    MenuStyle.DrawText(ScreenManager, entry.Text, rect.Center.ToVector2(), ENTRY_TEXT_HEIGHT * ui, Color.White, alpha, shadow);
                    break;
                case EntryLook.Primary:
                    MenuStyle.DrawPanel(ScreenManager, rect, isSelected ? ButtonSelected : Button, MenuStyle.Gold, isSelected ? line : 0, alpha);
                    MenuStyle.DrawText(ScreenManager, entry.Text, rect.Center.ToVector2(), ENTRY_TEXT_HEIGHT * ui, entry.Enabled ? Color.White : MenuStyle.Text, alpha, shadow);
                    break;
                case EntryLook.Link:
                    MenuStyle.DrawTextLeft(ScreenManager, entry.Text, new Vector2(rect.X, rect.Center.Y), SMALL_TEXT * ui, isSelected ? MenuStyle.Gold : MenuStyle.Text, alpha, shadow);
                    if (isSelected)
                        MenuStyle.DrawPanel(ScreenManager, new Rectangle(rect.X, rect.Center.Y + (int)(SMALL_TEXT * ui / 2f), rect.Width, line), MenuStyle.Gold, MenuStyle.Gold, 0, alpha);
                    break;
                case EntryLook.Note:
                    float at = rect.Y + SMALL_LINE * ui / 2f;
                    foreach (string part in MenuStyle.Wrap(entry.Text, rect.Width, text => MenuStyle.TextWidth(ScreenManager, text, SMALL_TEXT * ui)))
                    {
                        MenuStyle.DrawTextLeft(ScreenManager, part, new Vector2(rect.X, at), SMALL_TEXT * ui, entry.Tint ?? new Color(170, 155, 130), alpha, shadow);
                        at += SMALL_LINE * ui;
                    }
                    break;
            }
        }
    }

    /// <summary>
    /// Updates the menu screen.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    /// <param name="otherScreenHasFocus">Whether another screen currently has focus.</param>
    /// <param name="coveredByOtherScreen">Whether this screen is covered by another screen.</param>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);

        SetNextEnabledMenu();
    }

    /// <summary>
    /// Draws the menu screen.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    public override void Draw(GameTime gameTime)
    {
        // Texte können sich seit dem letzten Bild geändert haben (Einstellungen)
        UpdateLayout();

        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;
        int shadow = Math.Max(1, (int)(2 * ui));

        // Ohne GlobalTransformation: Fensterpixel, die Schrift wird nicht gestreckt
        spriteBatch.Begin();
        if (IsForm)
        {
            DrawForm(alpha);
            spriteBatch.End();
            return;
        }

        MenuStyle.DrawPanel(ScreenManager, panelRect, MenuStyle.PanelFill, MenuStyle.PanelBorder,
                            Math.Max(2, (int)(3 * ui)), alpha);

        if (!string.IsNullOrEmpty(menuTitle))
            MenuStyle.DrawText(ScreenManager, menuTitle, titleCenter, TITLE_HEIGHT * ui, MenuStyle.Gold, alpha,
                               Math.Max(2, (int)(3 * ui)));

        for (int i = 0; i < menuEntries.Count; i++)
        {
            MenuEntry entry = menuEntries[i];
            Rectangle plate = entryRects[i];
            if (plate.IsEmpty)
                continue;
            bool isSelected = IsActive && i == selectedEntry;

            MenuStyle.DrawPanel(ScreenManager, plate,
                                isSelected ? MenuStyle.PlateSelected : MenuStyle.Plate,
                                MenuStyle.Gold, isSelected ? Math.Max(2, (int)(2 * ui)) : 0, alpha);

            Color color = entry.Tint is { } tint ? tint
                        : !entry.Enabled ? MenuStyle.TextDisabled
                        : isSelected ? MenuStyle.Gold
                                     : MenuStyle.Text;
            MenuStyle.DrawText(ScreenManager, entry.Text, plate.Center.ToVector2(), ENTRY_TEXT_HEIGHT * ui,
                               color, alpha, shadow);
        }

        if (!scrollTrack.IsEmpty)
        {
            MenuStyle.DrawPanel(ScreenManager, scrollTrack, MenuStyle.Plate, MenuStyle.Gold, 0, alpha);
            MenuStyle.DrawPanel(ScreenManager, scrollThumb, MenuStyle.Gold, MenuStyle.Gold, 0, alpha);
        }

        spriteBatch.End();
    }
}
