using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
/// „Neues Spiel“ → „Online“: Server und Spielername eingeben, dann ein neues Spiel anlegen, einem offenen beitreten oder bei einem
/// laufenden zuschauen. Hat ein Spiel offene Plätze, geht es zuerst in den Warteraum: Es beginnt erst, wenn alle da und bereit sind. Mit dem Admin-Passwort darf man bei jedem Spiel zusehen und es beenden. Adresse und Name bleiben in den Einstellungen,
/// das Passwort nur im Speicher, bis das Spiel beendet wird.
/// </summary>
internal sealed class OnlineScreen : MenuScreen
{
    private enum Page { Login, Account, Lobby, NewGame, Room }

    // Ab so vielen Spielen gibt es ein Suchfeld
    private const int SEARCH_FROM = 9;

    private static string _lastPassword = "";

    private readonly TextEntry _server = new(200), _name = new(Protocol.MAX_NAME), _password, _search = new(Protocol.MAX_NAME);
    private readonly MenuEntry _searchEntry = new("");
    private readonly MenuEntry _serverEntry = new(""), _nameEntry = new(""), _passwordEntry = new(""), _login = new("");
    private readonly MenuEntry _create = new(""), _back = new(""), _status = new("", enabled: false);
    private readonly MenuEntry _titleEntry = new(""), _style = new(""), _size = new(""), _capital = new(""), _start = new("");
    private readonly MenuEntry[] _slots = Enumerable.Range(0, Player.MAX_PLAYERS).Select(_ => new MenuEntry("")).ToArray();
    private readonly MenuEntry[] _seats = Enumerable.Range(0, Player.MAX_PLAYERS).Select(_ => new MenuEntry("")).ToArray();
    private readonly MenuEntry _roomInfo = new("", enabled: false), _begin = new(""), _ready = new("");
    private readonly MapSize _mapSize;
    private readonly MapStyle _land;
    private readonly bool _loginAtOnce;
    private OnlineClient _client;
    private Page _page;
    private SharedRoom[] _shown = Array.Empty<SharedRoom>();   // die Spiele, wie sie gerade in der Lobby stehen
    private RoomDraft _draft;
    private string _problem, _searched = "";
    private bool _clicked, _starting, _hosting, _searchable;

    // Über den Eingang im Internet: Er führt Konten und Lobby, eine Verbindung zu einem Spielserver gibt es erst fürs Spiel
    private static readonly TimeSpan LobbyEvery = TimeSpan.FromSeconds(2);
    private readonly TextEntry _secret = new(Protocol.MAX_PASSWORD, secret: true), _key = new(40);
    private readonly MenuEntry _secretEntry = new(""), _keyEntry = new(""), _signIn = new(""), _signUp = new(""), _signOut = new("");
    private GateClient _probe, _gate;
    private Task<bool> _probing;
    private Task<(AccountResult? Result, SignedIn Account)> _signing;
    private Task<(SharedLobby Lobby, bool SignedOut)> _asking;
    private DateTime _askedAt;
    private SharedLobby _shared;
    private string _ticket, _account, _at;
    private Action<OnlineClient> _then;   // was zu tun ist, sobald der Spielserver geantwortet hat
    private bool _sent, _unreachable;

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
        _nameEntry.Selected += (_, _) =>
        {
            if (_page == Page.Account)
                SelectEntry(1);
            else
                Login();
        };
        _secretEntry.Selected += (_, _) => SignIn(_key.Text.Trim().Length > 0);
        _keyEntry.Selected += (_, _) => SignIn(true);
        _signIn.Selected += (_, _) => SignIn(false);
        _signUp.Selected += (_, _) => SignIn(true);
        _signOut.Selected += (_, _) => SignOut();
        _passwordEntry.Selected += (_, _) => Login();
        _login.Selected += (_, _) => Login();
        _create.Selected += (_, _) => ShowNewGame();
        _searchEntry.Selected += (_, _) => SelectEntry(2);   // Enter springt zum ersten Treffer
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
        for (int i = 0; i < _seats.Length; i++)
        {
            int seat = i;
            _seats[i].Selected += (_, _) => ChangeSeat(seat);
        }
        _begin.Selected += (_, _) => _client?.Start();
        _ready.Selected += (_, _) => _client?.SetReady(_client.Me is not { IsReady: true });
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
                 : entry == _passwordEntry ? _password : entry == _titleEntry ? _draft.Name : entry == _searchEntry ? _search
                 : entry == _secretEntry ? _secret : entry == _keyEntry ? _key : null;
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
        LeaveGate();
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

    /// <summary>„Zurück“ und Esc: aus dem neuen Spiel und dem Warteraum in die Lobby, sonst zurück zur Wahl „Offline oder Online“.</summary>
    protected override void OnCancel(PlayerIndex playerIndex)
    {
        if (_page == Page.NewGame && !_starting)
            ShowLobby();
        else if (_page == Page.Room && _client != null)
            _client.Leave();   // die Lobby zeigt Follow, sobald der Server geantwortet hat
        else if (_page == Page.Account)
        {
            LeaveGate();
            _problem = null;
            ShowLogin();
        }
        else
            base.OnCancel(playerIndex);
    }

    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        if (_client != null || _gate != null || _probing != null)
            Follow();
        ShowTexts((int)(gameTime.TotalGameTime.TotalSeconds * 2) % 2 == 0);
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
    }

    private void Follow()
    {
        if (_probing is { IsCompleted: true })
        {
            bool isGate = _probing.Result;
            _probing = null;
            if (isGate)
            {
                _client?.Dispose();
                _client = null;
                _gate = _probe;
                _probe = null;
                EnterGate();
            }
            else
                LeaveGate();
        }
        if (_gate != null)
            FollowGate();
        if (_client == null)
            return;
        _client.Poll();
        if (_client.State is OnlineState.Room or OnlineState.Joining)
            _sent = false;
        switch (_client.State)
        {
            // Am Eingang scheitert die direkte Verbindung; ob dort einer steht, weiß man gleich
            case OnlineState.Closed when _probing != null:
                break;
            case OnlineState.Closed when _gate != null:
                BackToGate(_client.Message);
                break;
            case OnlineState.Lobby when _gate != null:
                if (_then is { } then)
                {
                    _then = null;
                    _sent = true;
                    then(_client);
                }
                else if (!_sent || _client.Message != null)
                    BackToGate(_client.Message);   // Raum verlassen, abgelehnt oder das alte Spiel gibt es nicht mehr
                break;
            case OnlineState.Closed:
                _problem = _client.Message;
                _client.Dispose();
                _client = null;
                _starting = false;
                ShowLogin();
                break;
            case OnlineState.Lobby:
                if (_page is Page.Login or Page.Room || _page == Page.Lobby && !Listed().SequenceEqual(_shown))
                    ShowLobby();
                else if (_starting && _client.Message != null)
                    _starting = false;   // abgelehnt: Der Grund steht unten
                break;
            // Nur gegen KIs: gleich anfangen, es ist auf niemanden zu warten
            case OnlineState.Room when _starting && !_draft.HasOpenSeats:
                _starting = false;
                _client.Start();
                break;
            case OnlineState.Room when _page != Page.Room && (_draft is not { HasOpenSeats: false } || _page == Page.Lobby || _client.Message != null):
            case OnlineState.Room when _page == Page.Room && _hosting != IsHost:
                _starting = false;
                ShowRoom();
                break;
            case OnlineState.Playing or OnlineState.Over:
                var client = _client;
                _client = null;   // gehört jetzt dem Spielbildschirm
                if (client.World.IsPlayer && Settings is { } settings)
                {
                    settings.Settings.ReturnKey = client.Key;
                    settings.Settings.ReturnServer = _gate != null ? _at : "";
                    settings.Save();
                }
                LeaveGate();
                LoadingScreen.Load(ScreenManager, true, ControllingPlayer, new RTSGameplayScreen(client));
                break;
        }
    }

    private static bool CanJoin(RoomSummary room) => room.State == RoomState.Open && room.Taken < room.Seats;

    private static bool IsShown(RoomSummary room) => CanJoin(room) || room.State == RoomState.Running;

    /// <summary>Was in der Lobby steht: zuerst Räume mit freiem Platz, dann laufende Spiele, nur die mit dem gesuchten Namen.</summary>
    private SharedRoom[] Listed() => Rooms.Where(r => IsShown(r.Room) && r.Room.Name.Contains(_search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase))
        .OrderByDescending(r => CanJoin(r.Room)).ToArray();

    /// <summary>Alle Spiele: am Eingang die von allen Spielservern, sonst die des einen.</summary>
    private IEnumerable<SharedRoom> Rooms
        => _gate != null ? _shared?.Rooms ?? Array.Empty<SharedRoom>() : _client.Rooms.Select(r => new SharedRoom("", r));

    protected override (int Head, int Tail) Pinned => _page == Page.Lobby ? (_searchable ? 2 : 1, _gate != null ? 3 : 2) : base.Pinned;

    private bool IsHost => _client?.Me is { IsHost: true };

    /// <summary>Der Gastgeber schaltet einen Platz um, auf dem noch niemand sitzt.</summary>
    private void ChangeSeat(int seat)
    {
        if (!IsHost || _client.Room is not { } room || room.Members.Any(m => m.Slot == seat))
            return;
        _client.Update(room.Settings with { Slots = room.Settings.Slots.Select((s, i) => i == seat ? RoomDraft.After(s) : s).ToArray() });
    }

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
        _client = new OnlineClient(address, name, _password.Text, Settings?.Settings.ReturnKey);
        LeaveGate();
        _probe = new GateClient(address);
        _probing = _probe.IsGateAsync();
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
        if (_gate != null)
        {
            if (_shared?.Best is not { } best)
            {
                _problem = Lang.T("Gerade ist auf keinem Server Platz für ein neues Spiel");
                return;
            }
            var settings = _draft.ToSettings();
            Enter(best, c => c.Create(settings));
            _starting = true;
            return;
        }
        _starting = true;
        _client.Create(_draft.ToSettings());
    }

    // ---- Eingang im Internet ----

    /// <summary>Mit gemerktem Schein gleich in die Lobby oder zurück in ein Spiel, das noch läuft; sonst zur Anmeldung.</summary>
    private void EnterGate()
    {
        var saved = Settings?.Settings;
        _ticket = saved != null && saved.GateServer == _server.Text && saved.GateTicket is { Length: > 0 } ticket ? ticket : null;
        _account = _name.Text.Trim();
        if (_ticket == null)
        {
            ShowAccount();
            return;
        }
        ShowLobby();
        if (saved.ReturnServer is { Length: > 0 } server && saved.ReturnKey is { Length: > 0 })
        {
            Enter(server, null, saved.ReturnKey);
            saved.ReturnServer = "";   // nur ein Versuch, sonst ginge es bei jedem Verbinden erst dorthin
            Settings.Save();
        }
    }

    private void FollowGate()
    {
        if (_signing is { IsCompleted: true })
        {
            var (result, account) = _signing.Result;
            _signing = null;
            if (result == AccountResult.Ok)
            {
                (_ticket, _account) = (account.Ticket, account.Name);
                _secret.Clear();
                _key.Clear();
                SaveTicket();
                ShowLobby();
            }
            else
                _problem = ReasonOf(result);
        }
        if (_asking is { IsCompleted: true })
        {
            var (lobby, signedOut) = _asking.Result;
            _asking = null;
            _askedAt = DateTime.UtcNow;
            _unreachable = lobby == null && !signedOut;
            if (lobby != null)
                _shared = lobby;
            if (signedOut && _ticket != null && _client == null)
            {
                _ticket = null;
                SaveTicket();
                ShowAccount();
                _problem = Lang.T("Bitte neu anmelden");
            }
            else if (_page == Page.Lobby && !Listed().SequenceEqual(_shown))
                ShowLobby();
        }
        if (_ticket != null && _client == null && _asking == null && DateTime.UtcNow - _askedAt >= LobbyEvery)
            _asking = _gate.LobbyAsync(_ticket);
    }

    private void SignIn(bool newAccount)
    {
        if (_signing != null)
            return;
        _problem = newAccount && _key.Text.Trim().Length == 0 ? Lang.T("Für ein neues Konto brauchst du einen Key") : null;
        if (_problem == null)
            _signing = _gate.SignInAsync(_name.Text.Trim(), _secret.Text, newAccount ? _key.Text.Trim() : null);
    }

    private string ReasonOf(AccountResult? result) => result switch
    {
        AccountResult.BadKey => Lang.T("Dieser Key gilt nicht oder nicht mehr"),
        AccountResult.BadName => Lang.F("Der Name braucht {0} bis {1} Buchstaben oder Ziffern, ohne Leerzeichen", Protocol.MIN_NAME, Protocol.MAX_NAME),
        AccountResult.NameTaken => Lang.T("Diesen Namen gibt es schon"),
        AccountResult.BadPassword => Lang.F("Das Passwort braucht mindestens {0} Zeichen", Protocol.MIN_PASSWORD),
        AccountResult.WrongLogin => Lang.T("Name oder Passwort ist falsch"),
        AccountResult.TooMany => Lang.T("Zu viele Versuche, bitte kurz warten"),
        _ => _gate.IsSafe ? Lang.T("Der Server ist nicht erreichbar") : Lang.T("Unverschlüsselt geht das nur im Heimnetz"),
    };

    private void SignOut()
    {
        if (_client != null || _ticket == null)
            return;
        _ = _gate.SignOutAsync(_ticket);
        _ticket = null;
        _shared = null;
        SaveTicket();
        ShowAccount();
    }

    private void SaveTicket()
    {
        if (Settings is not { } settings)
            return;
        settings.Settings.GateServer = _server.Text;
        settings.Settings.GateTicket = _ticket ?? "";
        settings.Save();
    }

    /// <summary>Verbindet mit einem Spielserver hinter dem Eingang und tut dort <paramref name="then"/>.</summary>
    private void Enter(string server, Action<OnlineClient> then, string returnKey = null)
    {
        if (_client != null)
            return;
        _problem = null;
        (_at, _then, _sent) = (server, then, false);
        _client = new OnlineClient(_gate.AddressOf(server), _account, _password.Text, returnKey, _ticket);
    }

    /// <summary>Trennt den Spielserver und zeigt wieder die gemeinsame Lobby; ein angefangenes neues Spiel bleibt stehen.</summary>
    private void BackToGate(string problem)
    {
        _client.Dispose();
        _client = null;
        _then = null;
        _starting = false;
        _askedAt = default;
        if (_page != Page.NewGame)
            ShowLobby();
        _problem = problem;
    }

    private void LeaveGate()
    {
        _probe?.Dispose();
        _gate?.Dispose();
        _probe = _gate = null;
        _probing = null;
        _signing = null;
        _asking = null;
        _shared = null;
        _askedAt = default;
        _unreachable = false;
    }

    private string GateStatus() => _page switch
    {
        Page.Account => _signing != null ? Lang.T("Verbinde …") : Lang.T("Neu hier? Key eintragen und „Konto erstellen“ wählen"),
        Page.NewGame => Lang.F("Du spielst auf Platz 1 als {0}", _account),
        _ => _unreachable ? Lang.T("Der Server antwortet nicht, neuer Versuch …") : _shared == null ? Lang.T("Verbinde …") : Lang.F("Angemeldet als {0}", _account),
    };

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

    private void ShowAccount() => Show(Page.Account, _name.Text.Trim().Length == 0 ? 0 : 1, _nameEntry, _secretEntry, _keyEntry, _signIn, _signUp);

    private void ShowLobby()
    {
        int selected = _page == Page.Lobby ? SelectedEntry : 0, head = _searchable ? 2 : 1;
        // Die Auswahl bleibt auf demselben Spiel, auch wenn darüber welche kommen oder gehen
        var chosen = _page == Page.Lobby && selected >= head && selected < head + _shown.Length ? _shown[selected - head] : null;
        bool typing = _page == Page.Lobby && Focus == _search;
        _problem = null;
        _shown = Listed();
        if (_searched != _search.Text)
        {
            _searched = _search.Text;
            ScrollToTop();
        }
        _searchable = typing || _search.Text.Length > 0 || Rooms.Count(r => IsShown(r.Room)) >= SEARCH_FROM;
        if (chosen != null && Array.FindIndex(_shown, r => r.Server == chosen.Server && r.Room.Id == chosen.Room.Id) is >= 0 and var at)
            selected = at + (_searchable ? 2 : 1);
        Show(Page.Lobby, selected, _shown.Select(listed =>
        {
            var room = listed.Room;
            string game = $"{room.Name} - {Lang.T(MapStyles.Name((MapStyle)room.MapStyle))}, {Lang.T(MapSizes.Name((MapSize)room.MapSize))} - ";
            bool joins = CanJoin(room);
            var entry = new MenuEntry(joins
                ? Lang.F("Beitreten: {0}", game + Lang.F("{0} von {1} Plätzen besetzt", room.Taken, room.Seats))
                : Lang.F("Zuschauen: {0}", game + Lang.F("{0} Spieler", room.Taken)));
            entry.Selected += (_, _) =>
            {
                if (_gate != null)
                    Enter(listed.Server, Go);
                else if (_client != null)
                    Go(_client);
            };
            return entry;

            void Go(OnlineClient client)
            {
                if (joins)
                    client.Join(room.Id);
                else
                    client.Watch(room.Id);
            }
        }).Prepend(_searchEntry).Skip(_searchable ? 0 : 1).Prepend(_create).Concat(_gate != null ? new[] { _signOut } : Array.Empty<MenuEntry>()).ToArray());
    }

    private void ShowNewGame()
    {
        _problem = null;
        _draft ??= new RoomDraft(Lang.F("Spiel von {0}", _client?.Name ?? _account), _land, _mapSize, Settings?.Settings ?? new AgeOfEvolutionsSettings());
        _page = Page.NewGame;
        FillNewGame(0);
    }

    private void FillNewGame(int? selected = null)
        => Show(Page.NewGame, selected ?? SelectedEntry, new[] { _titleEntry, _style, _size, _capital }.Concat(_slots.Skip(1).Take(_draft.Seats - 1)).Append(_start).ToArray());

    /// <summary>Der Warteraum: alle Plätze, wer da und bereit ist. Der Gastgeber startet, die anderen melden sich bereit.</summary>
    private void ShowRoom()
    {
        _problem = null;
        _hosting = IsHost;
        int seats = Math.Min(MapSizes.MaxPlayers((MapSize)_client.Room.Settings.MapSize), Player.MAX_PLAYERS);
        Show(Page.Room, seats + 1, _seats.Take(seats).Prepend(_roomInfo).Append(_hosting ? _begin : _ready).ToArray());
        ShowRoomTexts();
    }

    private void ShowRoomTexts()
    {
        if (_client?.Room is not { } room)
            return;
        var settings = room.Settings;
        _roomInfo.Enabled = false;
        _roomInfo.Text = $"{settings.Name} - {Lang.T(MapStyles.Name((MapStyle)settings.MapStyle))}, {Lang.T(MapSizes.Name((MapSize)settings.MapSize))}";
        for (int i = 0; i < _seats.Length; i++)
        {
            var member = room.Members.FirstOrDefault(m => m.Slot == i);
            _seats[i].Enabled = _hosting && member == null;
            _seats[i].Text = Lang.F("Platz {0}: {1}", i + 1, member == null ? SlotText(settings.Slots[i])
                : $"{member.Name} - " + (member.IsHost ? Lang.T("Gastgeber") : member.IsReady ? Lang.T("bereit") : Lang.T("noch nicht bereit")));
        }
        _begin.Text = Lang.T("Spiel starten");
        _ready.Text = _client.Me is { IsReady: true } ? Lang.T("Doch noch nicht bereit") : Lang.T("Ich bin bereit");
    }

    private static string SlotText(Slot slot) => slot.Kind switch
    {
        SlotKind.Ai => Lang.F("KI ({0})", GameplayOptions.AiName(slot.Level)),
        SlotKind.Open => Lang.T("offen für einen Mitspieler"),
        _ => Lang.T("leer"),
    };

    private void ShowTexts(bool blink)
    {
        string Field(TextEntry field) => field.Shown + (Focus == field && blink ? "|" : "");
        _serverEntry.Text = Lang.F("Server: {0}", Field(_server));
        _nameEntry.Text = _page == Page.Account ? Lang.F("Benutzername: {0}", Field(_name)) : Lang.F("Spielername: {0}", Field(_name));
        _secretEntry.Text = Lang.F("Passwort: {0}", Field(_secret));
        _keyEntry.Text = Lang.F("Key (nur für ein neues Konto): {0}", Field(_key));
        _signIn.Text = Lang.T("Anmelden");
        _signUp.Text = Lang.T("Konto erstellen");
        _signOut.Text = Lang.T("Abmelden");
        _passwordEntry.Text = Lang.F("Admin-Passwort (freiwillig): {0}", Field(_password));
        _login.Text = Lang.T("Verbinden");
        _create.Text = Lang.T("Neues Spiel anlegen");
        if (_page == Page.Lobby)
            _searchEntry.Text = Lang.F("Suchen ({0} Spiele): {1}", _shown.Length, Field(_search));
        _start.Text = _draft is { HasOpenSeats: true } ? Lang.T("Warteraum öffnen") : Lang.T("Spiel starten");
        if (_page == Page.Room)
            ShowRoomTexts();
        _back.Text = Lang.T("Zurück");
        if (_draft != null)
        {
            _titleEntry.Text = Lang.F("Name des Spiels: {0}", Field(_draft.Name));
            _style.Text = Lang.F("Land: {0}", Lang.T(MapStyles.Name(_draft.Style)));
            _size.Text = Lang.F("Karte: {0}", Lang.T(MapSizes.Name(_draft.Size)));
            _capital.Text = Lang.F("Startkapital: {0}", Lang.T(GameplayOptions.CapitalNames[_draft.Capital]));
            for (int i = 1; i < _slots.Length; i++)
                _slots[i].Text = Lang.F("Platz {0}: {1}", i + 1, SlotText(_draft.SlotAt(i)));
        }
        // Eine Absage muss auffallen, sonst sieht es aus, als wäre nichts geschehen
        string refusal = _problem ?? (_client?.State is OnlineState.Lobby or OnlineState.Room ? _client.Message : null);
        _status.Tint = refusal != null ? Color.Tomato : _client == null && _gate == null ? null : MenuStyle.Gold;
        _status.Text = refusal ?? (_gate != null && _client == null ? GateStatus() : null) ?? _client?.State switch
        {
            OnlineState.Connecting => Lang.T("Verbinde …"),
            OnlineState.Room when _page == Page.Room => _hosting ? Lang.T("Starten geht, wenn alle bereit sind und kein Platz mehr offen ist")
                                                                 : Lang.T("Das Spiel beginnt für alle zugleich, wenn alle bereit sind"),
            OnlineState.Room or OnlineState.Joining => Lang.T("Das Spiel wird geöffnet …"),
            OnlineState.Lobby => _page == Page.NewGame ? Lang.F("Du spielst auf Platz 1 als {0}", _client.Name) : Lang.F("Verbunden mit „{0}“ als {1}", _client.Server, _client.Name),
            _ => Lang.T("Adresse und Namen eintippen, Enter verbindet"),
        };
    }
}
