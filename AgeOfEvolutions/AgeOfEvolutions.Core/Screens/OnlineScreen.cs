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
/// „Neues Spiel“ → „Online“: Server und Spielername eingeben, dann ein neues Spiel gegen KIs anlegen oder bei einem laufenden
/// zuschauen. Mit dem Admin-Passwort darf man bei jedem Spiel zusehen und es beenden. Adresse und Name bleiben in den Einstellungen,
/// das Passwort nur im Speicher, bis das Spiel beendet wird.
/// </summary>
internal sealed class OnlineScreen : MenuScreen
{
    private enum Page { Login, Lobby, NewGame }

    private static string _lastPassword = "";

    private readonly TextEntry _server = new(200), _name = new(Protocol.MAX_NAME), _password;
    private readonly MenuEntry _serverEntry = new(""), _nameEntry = new(""), _passwordEntry = new(""), _login = new("");
    private readonly MenuEntry _create = new(""), _back = new(""), _status = new("", enabled: false);
    private readonly MenuEntry _titleEntry = new(""), _style = new(""), _size = new(""), _capital = new(""), _start = new("");
    private readonly MenuEntry[] _slots = Enumerable.Range(0, Player.MAX_PLAYERS).Select(_ => new MenuEntry("")).ToArray();
    private readonly MapSize _mapSize;
    private readonly MapStyle _land;
    private readonly bool _loginAtOnce;
    private OnlineClient _client;
    private Page _page;
    private RoomSummary[] _shown = Array.Empty<RoomSummary>();   // die Spiele, wie sie gerade in der Lobby stehen
    private RoomDraft _draft;
    private string _problem;
    private bool _clicked, _starting;

    /// <param name="server">Vorgabe statt der gemerkten Adresse.</param>
    /// <param name="password">Meldet sich damit gleich an (Startschalter --zuschauen).</param>
    /// <param name="mapSize">Vorschlag für ein neues Spiel, ebenso <paramref name="land"/>: die Wahl aus dem Hauptmenü.</param>
    public OnlineScreen(string server = null, string password = null, MapSize mapSize = MapSize.Standard, MapStyle land = MapStyle.Europa)
        : base(Lang.T("Online spielen"))
    {
        (_mapSize, _land) = (mapSize, land);
        _loginAtOnce = password != null;
        _password = new TextEntry(100, secret: true, password ?? _lastPassword);
        _server.Paste(server);
        _serverEntry.Selected += (_, _) => SelectEntry(1);
        _nameEntry.Selected += (_, _) => Login();
        _passwordEntry.Selected += (_, _) => Login();
        _login.Selected += (_, _) => Login();
        _create.Selected += (_, _) => ShowNewGame();
        _titleEntry.Selected += (_, _) => SelectEntry(1);
        _style.Selected += (_, _) => _draft.NextStyle();
        _size.Selected += (_, _) => { _draft.NextSize(); FillNewGame(); };
        _capital.Selected += (_, _) => _draft.NextCapital();
        for (int i = 1; i < _slots.Length; i++)
        {
            int slot = i;
            _slots[i].Selected += (_, _) => _draft.NextSlot(slot);
        }
        _start.Selected += (_, _) => StartGame();
        _back.Selected += OnCancel;
        ShowLogin();
    }

    private SettingsManager<AgeOfEvolutionsSettings> Settings
        => ScreenManager?.Game.Services.GetService<SettingsManager<AgeOfEvolutionsSettings>>();

    /// <summary>Das Eingabefeld, auf dem die Auswahl steht, sonst null.</summary>
    private TextEntry Focus
    {
        get
        {
            var entry = SelectedEntry < MenuEntries.Count ? MenuEntries[SelectedEntry] : null;
            return entry is not { Enabled: true } ? null : entry == _serverEntry ? _server : entry == _nameEntry ? _name
                 : entry == _passwordEntry ? _password : entry == _titleEntry ? _draft.Name : null;
        }
    }

    public override void LoadContent()
    {
        base.LoadContent();
        if (_server.Text.Length == 0)
            _server.Paste(Settings?.Settings.WatchServer);
        _name.Paste(Settings?.Settings.PlayerName is { Length: > 0 } name ? name : Environment.UserName);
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
        var (typingIn, page) = (Focus != null ? SelectedEntry : -1, _page);
        _clicked = inputState.IsLeftMouseButtonClicked();
        bool moves = inputState.IsMenuUp(ControllingPlayer) || inputState.IsMenuDown(ControllingPlayer);
        base.HandleInput(gameTime, inputState);
        // Eine Mausbewegung wechselt beim Tippen nicht das Feld: Sonst landete das Passwort lesbar in der Adresse
        if (typingIn >= 0 && _page == page && !_clicked && !moves && !inputState.IsMenuSelect(ControllingPlayer, out _))
            SelectEntry(typingIn);
    }

    /// <summary>Ein Klick in ein Eingabefeld setzt nur die Schreibmarke dorthin; Enter geht weiter.</summary>
    protected override void OnSelectEntry(int entryIndex, PlayerIndex playerIndex)
    {
        if (!_clicked || Focus == null)
            base.OnSelectEntry(entryIndex, playerIndex);
    }

    /// <summary>„Zurück“ und Esc: aus dem neuen Spiel in die Lobby, sonst zurück zur Wahl „Offline oder Online“.</summary>
    protected override void OnCancel(PlayerIndex playerIndex)
    {
        if (_page == Page.NewGame && !_starting)
            ShowLobby();
        else
            base.OnCancel(playerIndex);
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
            case OnlineState.Closed:
                _problem = _client.Message;
                _client.Dispose();
                _client = null;
                _starting = false;
                ShowLogin();
                break;
            case OnlineState.Lobby:
                if (_page == Page.Login || _page == Page.Lobby && !Running().SequenceEqual(_shown))
                    ShowLobby();
                else if (_starting && _client.Message != null)
                    _starting = false;   // abgelehnt: Der Grund steht unten
                break;
            case OnlineState.Room when _starting:
                _starting = false;
                _client.Start();
                break;
            case OnlineState.Playing or OnlineState.Over:
                var client = _client;
                _client = null;   // gehört jetzt dem Spielbildschirm
                LoadingScreen.Load(ScreenManager, true, ControllingPlayer, new RTSGameplayScreen(client));
                break;
        }
    }

    private RoomSummary[] Running() => _client.Rooms.Where(r => r.State == RoomState.Running).ToArray();

    private void Login()
    {
        _problem = null;
        if (!ServerAddress.TryParse(_server.Text, out var address))
        {
            _problem = Lang.T("Diese Adresse ist nicht lesbar");
            return;
        }
        string name = _name.Text.Trim();
        if (name.Length == 0)
        {
            _problem = Lang.T("Der Spielername fehlt");
            return;
        }
        _lastPassword = _password.Text;
        if (!_loginAtOnce && Settings is { } settings && (settings.Settings.WatchServer != _server.Text || settings.Settings.PlayerName != name))
        {
            settings.Settings.WatchServer = _server.Text;
            settings.Settings.PlayerName = name;
            settings.Save();
        }
        _client = new OnlineClient(address, name, _password.Text);
        foreach (var entry in new[] { _serverEntry, _nameEntry, _passwordEntry, _login })
            entry.Enabled = false;
    }

    private void StartGame()
    {
        if (!_draft.IsValid)
        {
            _problem = Lang.T("Mindestens ein Gegner muss mitspielen");
            return;
        }
        _problem = null;
        _starting = true;
        _client.Create(_draft.ToSettings());
    }

    // ---- Seiten ----

    private void Show(Page page, int selected, params MenuEntry[] entries)
    {
        _page = page;
        MenuEntries.Clear();
        foreach (var entry in entries)
        {
            entry.Enabled = true;
            MenuEntries.Add(entry);
        }
        MenuEntries.Add(_back);
        MenuEntries.Add(_status);
        SelectEntry(selected);
    }

    private void ShowLogin() => Show(Page.Login, 1, _serverEntry, _nameEntry, _passwordEntry, _login);

    private void ShowLobby()
    {
        int selected = _page == Page.Lobby ? SelectedEntry : 0;
        _problem = null;
        _shown = Running();
        Show(Page.Lobby, selected, _shown.Select(room =>
        {
            var entry = new MenuEntry(Lang.F("Zuschauen: {0}", $"{room.Name} - {Lang.T(MapStyles.Name((MapStyle)room.MapStyle))}, "
                                      + $"{Lang.T(MapSizes.Name((MapSize)room.MapSize))} - " + Lang.F("{0} Spieler", room.Taken)));
            entry.Selected += (_, _) => _client?.Watch(room.Id);
            return entry;
        }).Prepend(_create).ToArray());
    }

    private void ShowNewGame()
    {
        _problem = null;
        _draft ??= new RoomDraft(Lang.F("Spiel von {0}", _client.Name), _land, _mapSize, Settings?.Settings ?? new AgeOfEvolutionsSettings());
        _page = Page.NewGame;
        FillNewGame(0);
    }

    private void FillNewGame(int? selected = null)
        => Show(Page.NewGame, selected ?? SelectedEntry, new[] { _titleEntry, _style, _size, _capital }.Concat(_slots.Skip(1).Take(_draft.Seats - 1)).Append(_start).ToArray());

    private void ShowTexts(bool blink)
    {
        string Field(TextEntry field) => field.Shown + (Focus == field && blink ? "|" : "");
        _serverEntry.Text = Lang.F("Server: {0}", Field(_server));
        _nameEntry.Text = Lang.F("Spielername: {0}", Field(_name));
        _passwordEntry.Text = Lang.F("Admin-Passwort (freiwillig): {0}", Field(_password));
        _login.Text = Lang.T("Verbinden");
        _create.Text = Lang.T("Neues Spiel anlegen");
        _start.Text = Lang.T("Spiel starten");
        _back.Text = Lang.T("Zurück");
        if (_draft != null)
        {
            _titleEntry.Text = Lang.F("Name des Spiels: {0}", Field(_draft.Name));
            _style.Text = Lang.F("Land: {0}", Lang.T(MapStyles.Name(_draft.Style)));
            _size.Text = Lang.F("Karte: {0}", Lang.T(MapSizes.Name(_draft.Size)));
            _capital.Text = Lang.F("Startkapital: {0}", Lang.T(GameplayOptions.CapitalNames[_draft.Capital]));
            for (int i = 1; i < _slots.Length; i++)
                _slots[i].Text = Lang.F("Platz {0}: {1}", i + 1, _draft.SlotAt(i) is { Kind: SlotKind.Ai } ai ? Lang.F("KI ({0})", GameplayOptions.AiName(ai.Level)) : Lang.T("leer"));
        }
        // Eine Absage muss auffallen, sonst sieht es aus, als wäre nichts geschehen
        string refusal = _problem ?? (_client?.State == OnlineState.Lobby ? _client.Message : null);
        _status.Tint = refusal != null ? Color.Tomato : _client == null ? null : MenuStyle.Gold;
        _status.Text = refusal ?? _client?.State switch
        {
            OnlineState.Connecting => Lang.T("Verbinde …"),
            OnlineState.Room or OnlineState.Joining => Lang.T("Das Spiel wird geöffnet …"),
            OnlineState.Lobby => _page == Page.NewGame ? Lang.F("Du spielst auf Platz 1 als {0}", _client.Name) : Lang.F("Verbunden mit „{0}“ als {1}", _client.Server, _client.Name),
            _ => Lang.T("Adresse und Namen eintippen, Enter verbindet"),
        };
    }
}
