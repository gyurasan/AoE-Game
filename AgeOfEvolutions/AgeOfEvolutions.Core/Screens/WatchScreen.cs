using System;
using System.Linq;
using AgeOfEvolutions.Core;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Inputs;
using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Net;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace AgeOfEvolutions.Screens;

/// <summary>
/// „Online zuschauen“ im Hauptmenü: Serveradresse und Admin-Passwort eingeben, dann ein laufendes Spiel wählen. Die Adresse bleibt
/// in den Einstellungen, das Passwort nur im Speicher, bis das Spiel beendet wird.
/// </summary>
internal sealed class WatchScreen : MenuScreen
{
    private static string _lastPassword = "";

    private readonly TextEntry _server = new(200), _password;
    private readonly MenuEntry _serverEntry = new(""), _passwordEntry = new(""), _login = new(""), _back = new("");
    private readonly MenuEntry _status = new("", enabled: false);
    private readonly bool _loginAtOnce;
    private SpectatorClient _client;
    private RoomSummary[] _shown;   // die Spiele, wie sie gerade im Menü stehen; null: die Anmeldung
    private string _problem;
    private bool _clicked;

    /// <param name="server">Vorgabe statt der gemerkten Adresse.</param>
    /// <param name="password">Meldet sich damit gleich an (Startschalter --zuschauen).</param>
    public WatchScreen(string server = null, string password = null)
        : base(Lang.T("Online zuschauen"))
    {
        _loginAtOnce = password != null;
        _password = new TextEntry(100, secret: true, password ?? _lastPassword);
        _server.Paste(server);
        _login.Selected += (_, _) => Login();
        _back.Selected += OnCancel;
        _passwordEntry.Selected += (_, _) => Login();
        _serverEntry.Selected += (_, _) => SelectEntry(1);
        ShowLogin();
    }

    private SettingsManager<AgeOfEvolutionsSettings> Settings
        => ScreenManager?.Game.Services.GetService<SettingsManager<AgeOfEvolutionsSettings>>();

    /// <summary>Das Eingabefeld, auf dem die Auswahl steht, sonst null.</summary>
    private TextEntry Focus => _shown != null || _client != null ? null : SelectedEntry switch { 0 => _server, 1 => _password, _ => null };

    public override void LoadContent()
    {
        base.LoadContent();
        if (_server.Text.Length == 0)
            _server.Paste(Settings?.Settings.WatchServer);
        ScreenManager.Game.Window.TextInput += OnTextInput;
        if (_loginAtOnce)
            Login();
        else
            SelectEntry(_server.Text.Length == 0 ? 0 : 1);
    }

    public override void UnloadContent()
    {
        ScreenManager.Game.Window.TextInput -= OnTextInput;
        _client?.Dispose();
        base.UnloadContent();
    }

    private void OnTextInput(object sender, TextInputEventArgs e)
    {
        if (IsActive)
            Focus?.Type(e.Character);
    }

    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        if (Focus is { } field)
        {
            var (keys, before) = (inputState.CurrentKeyboardStates[0], inputState.LastKeyboardStates[0]);
            bool command = keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl)
                           || keys.IsKeyDown(Keys.LeftWindows) || keys.IsKeyDown(Keys.RightWindows);   // ⌘ auf dem Mac
            if (command && keys.IsKeyDown(Keys.V) && before.IsKeyUp(Keys.V))
                field.Paste(Clipboard.Read());
            else if (keys.IsKeyDown(Keys.Delete) && before.IsKeyUp(Keys.Delete))
                field.Clear();
            // Die Leertaste gehört hier zum Text, statt den Eintrag zu wählen
            if (keys.IsKeyDown(Keys.Space))
                return;
        }
        int typingIn = Focus != null ? SelectedEntry : -1;
        _clicked = inputState.IsLeftMouseButtonClicked();
        bool moves = inputState.IsMenuUp(ControllingPlayer) || inputState.IsMenuDown(ControllingPlayer);
        base.HandleInput(gameTime, inputState);
        // Eine Mausbewegung wechselt beim Tippen nicht das Feld: Sonst landete das Passwort lesbar in der Adresse
        if (typingIn >= 0 && _client == null && !_clicked && !moves && !inputState.IsMenuSelect(ControllingPlayer, out _))
            SelectEntry(typingIn);
    }

    /// <summary>Ein Klick in ein Eingabefeld setzt nur die Schreibmarke dorthin; Enter geht weiter.</summary>
    protected override void OnSelectEntry(int entryIndex, PlayerIndex playerIndex)
    {
        if (!_clicked || Focus == null)
            base.OnSelectEntry(entryIndex, playerIndex);
    }

    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        if (_client != null)
            Follow();
        ShowTexts((int)(gameTime.TotalGameTime.TotalSeconds * 2) % 2 == 0);
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
    }

    private void Follow()
    {
        _client.Poll();
        switch (_client.State)
        {
            case SpectatorState.Closed:
                _problem = _client.Message;
                _client.Dispose();
                _client = null;
                ShowLogin();
                break;
            case SpectatorState.Lobby:
                var running = _client.Rooms.Where(r => r.State == RoomState.Running).ToArray();
                if (_shown == null || !running.SequenceEqual(_shown))
                    ShowGames(running);
                break;
            case SpectatorState.Watching or SpectatorState.Over:
                var client = _client;
                _client = null;   // gehört jetzt dem Spielbildschirm
                LoadingScreen.Load(ScreenManager, true, ControllingPlayer, new RTSGameplayScreen(client));
                break;
        }
    }

    private void Login()
    {
        _problem = null;
        if (!ServerAddress.TryParse(_server.Text, out var address))
        {
            _problem = Lang.T("Diese Adresse ist nicht lesbar");
            return;
        }
        if (_password.Text.Length == 0)
        {
            _problem = Lang.T("Das Admin-Passwort fehlt");
            return;
        }
        _lastPassword = _password.Text;
        if (!_loginAtOnce && Settings is { } settings && settings.Settings.WatchServer != _server.Text)
        {
            settings.Settings.WatchServer = _server.Text;
            settings.Save();
        }
        _client = new SpectatorClient(address, "Admin", _password.Text);
        foreach (var entry in new[] { _serverEntry, _passwordEntry, _login })
            entry.Enabled = false;
    }

    private void ShowLogin()
    {
        _shown = null;
        MenuEntries.Clear();
        foreach (var entry in new[] { _serverEntry, _passwordEntry, _login, _back })
        {
            entry.Enabled = true;
            MenuEntries.Add(entry);
        }
        MenuEntries.Add(_status);
        SelectEntry(1);
    }

    private void ShowGames(RoomSummary[] running)
    {
        _shown = running;
        MenuEntries.Clear();
        foreach (var room in running)
        {
            var entry = new MenuEntry($"{room.Name} - {Lang.T(MapStyles.Name((MapStyle)room.MapStyle))}, "
                                      + $"{Lang.T(MapSizes.Name((MapSize)room.MapSize))} - " + Lang.F("{0} Spieler", room.Taken));
            entry.Selected += (_, _) => _client?.Join(room.Id);
            MenuEntries.Add(entry);
        }
        MenuEntries.Add(_back);
        MenuEntries.Add(_status);
        SelectEntry(0);
    }

    private void ShowTexts(bool blink)
    {
        string Field(TextEntry field, int index) => field.Shown + (Focus != null && SelectedEntry == index && blink ? "|" : "");
        _serverEntry.Text = Lang.F("Server: {0}", Field(_server, 0));
        _passwordEntry.Text = Lang.F("Admin-Passwort: {0}", Field(_password, 1));
        _login.Text = Lang.T("Anmelden");
        _back.Text = Lang.T("Zurück");
        // Eine Absage muss auffallen, sonst sieht es aus, als fehlte die Spielauswahl
        _status.Tint = _client == null ? _problem != null ? Color.Tomato : null : MenuStyle.Gold;
        _status.Text = _client?.State switch
        {
            SpectatorState.Connecting => Lang.T("Verbinde …"),
            SpectatorState.Joining => Lang.T("Das Spiel wird geöffnet …"),
            SpectatorState.Lobby => _client.Message ?? (_shown is { Length: 0 } ? Lang.F("Auf „{0}“ läuft gerade kein Spiel", _client.Server)
                                                                               : Lang.F("Welches Spiel auf „{0}“ möchtest du sehen?", _client.Server)),
            _ => _problem ?? Lang.T("Adresse und Passwort eintippen oder einfügen, Enter zeigt die laufenden Spiele"),
        };
    }
}
