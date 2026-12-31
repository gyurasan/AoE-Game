using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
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
/// „Neues Spiel“ → „Online“: zuerst die Anmeldung am Server im Internet, eine Frage je Seite: E-Mail-Adresse, dann das Passwort oder für
/// ein neues Konto Key, Passwort und Name. Mit Google oder Microsoft übernimmt der Browser Adresse und Passwort. Wer noch angemeldet ist, steht gleich in der Lobby. „Anderer Server“ verbindet mit einem
/// Spielserver im Heimnetz, ohne Konto. In der Lobby legt man ein Spiel an, tritt einem offenen bei oder schaut bei einem laufenden zu. Hat
/// ein Spiel offene Plätze, geht es zuerst in den Warteraum: Es beginnt erst, wenn alle da und bereit sind.
/// Mit dem Admin-Passwort darf man bei jedem Spiel zusehen und es beenden. Passwörter bleiben nur im Speicher.
/// </summary>
internal sealed class OnlineScreen : MenuScreen
{
    // Alle bis DisplayName sind Formulare
    private enum Page { Login, Email, Browser, Password, Key, NewPassword, DisplayName, Lobby, NewGame, Room }

    // Ab so vielen Spielen gibt es ein Suchfeld
    private const int SEARCH_FROM = 9;

    private static string _lastPassword = "";

    private readonly TextEntry _server = new(200), _name = new(Protocol.MAX_NAME), _password, _search = new(Protocol.MAX_NAME);
    private readonly MenuEntry _searchEntry = new("");
    private readonly MenuEntry _serverEntry = new(""), _nameEntry = new(""), _passwordEntry = new(""), _login = new("");
    private readonly MenuEntry _create = new(""), _back = new(""), _status = new("", enabled: false);
    private readonly MenuEntry _titleEntry = new(""), _style = new(""), _size = new(""), _capital = new(""), _teams = new(""), _start = new("");
    private readonly MenuEntry[] _slots = Enumerable.Range(0, Player.MAX_PLAYERS).Select(_ => new MenuEntry("")).ToArray();
    private readonly MenuEntry[] _seats = Enumerable.Range(0, Player.MAX_PLAYERS).Select(_ => new MenuEntry("")).ToArray();
    private readonly MenuEntry _roomInfo = new("", enabled: false), _begin = new(""), _ready = new("");
    private readonly MapSize _mapSize;
    private readonly MapStyle _land;
    private readonly bool _loginAtOnce, _toInternet;
    private OnlineClient _client;
    private Page _page;
    private SharedRoom[] _shown = Array.Empty<SharedRoom>();   // die Spiele, wie sie gerade in der Lobby stehen
    private RoomDraft _draft;
    private string _problem, _searched = "";
    private bool _clicked, _starting, _hosting, _searchable;

    // Über den Eingang im Internet: Er führt Konten und Lobby, eine Verbindung zu einem Spielserver gibt es erst fürs Spiel
    private static readonly TimeSpan LobbyEvery = TimeSpan.FromSeconds(2);
    private readonly TextEntry _email = new(AccountRules.MAX_EMAIL), _secret = new(Protocol.MAX_PASSWORD, secret: true), _repeat = new(Protocol.MAX_PASSWORD, secret: true), _key = new(40);
    private readonly MenuEntry _emailEntry = new(""), _secretEntry = new(""), _repeatEntry = new(""), _keyEntry = new(""), _next = new(""), _reveal = new(""), _other = new(""), _signOut = new("");
    private readonly MenuEntry _google = new(""), _microsoft = new(""), _again = new("");
    private Action<string> _open = address => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });
    private Task<SignInWays> _waysAsked;
    private SignInWays _ways;
    private Task<(AccountResult? Result, ExternalAnswer Answer)> _external;
    private CancellationTokenSource _browser;
    private string _browserAddress, _provider, _pending;   // _pending: Google oder Microsoft haben die Person erkannt, das Konto fehlt noch
    private bool _invited;
    private GateClient _probe, _gate;
    private Task<bool> _probing;
    private Task<(AccountResult? Result, AccountCheck Check)> _checking;
    private Task<(AccountResult? Result, SignedIn Account)> _signing;
    private Task<(SharedLobby Lobby, bool SignedOut)> _asking;
    private DateTime _askedAt;
    private SharedLobby _shared;
    private static string _lastServer = ServerAddress.DEFAULT;   // eine andere Adresse gilt bis zum Beenden des Spiels
    private string _ticket, _account, _at;
    private Action<OnlineClient> _then;   // was zu tun ist, sobald der Spielserver geantwortet hat
    private bool _sent, _unreachable;

    /// <param name="server">Ein bestimmter Server, statt gleich zu dem im Internet zu gehen.</param>
    /// <param name="password">Meldet sich damit gleich an (Startschalter --zuschauen).</param>
    /// <param name="mapSize">Vorschlag für ein neues Spiel, ebenso <paramref name="land"/>: die Wahl aus dem Hauptmenü.</param>
    public OnlineScreen(string server = null, string password = null, MapSize mapSize = MapSize.Standard, MapStyle land = MapStyle.Europa)
        : base(Lang.T("Online spielen"))
    {
        (_mapSize, _land) = (mapSize, land);
        _loginAtOnce = password != null;
        _toInternet = server == null && password == null;
        _password = new TextEntry(100, secret: true, password ?? _lastPassword);
        _server.Paste(server ?? _lastServer);
        _serverEntry.Selected += (_, _) => SelectEntry(1);
        _nameEntry.Selected += (_, _) =>
        {
            if (_page == Page.DisplayName)
                Next();
            else
                Login();
        };
        foreach (var entry in new[] { _emailEntry, _secretEntry, _repeatEntry, _keyEntry, _next })
            entry.Selected += (_, _) => Next();
        _reveal.Selected += (_, _) => { _secret.IsSecret = _repeat.IsSecret = !_secret.IsSecret; SelectEntry(0); };
        _other.Selected += (_, _) => ShowOther();
        _google.Selected += (_, _) => ShowBrowser(SignInWays.GOOGLE);
        _microsoft.Selected += (_, _) => ShowBrowser(SignInWays.MICROSOFT);
        _again.Selected += (_, _) => OpenBrowser(_browserAddress);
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
        _teams.Selected += (_, _) => ChangeTeams();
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
                 : entry == _emailEntry ? _email : entry == _secretEntry ? _secret : entry == _repeatEntry ? _repeat : entry == _keyEntry ? _key : null;
        }
    }

    public override void LoadContent()
    {
        base.LoadContent();
        _name.Paste(Settings?.Settings.PlayerName is { Length: > 0 } name ? name : Environment.UserName);
        _email.Paste(Settings?.Settings.GateEmail);
        ScreenManager.Game.Window.TextInput += OnTextInput;
        if (_loginAtOnce)
            Login();
        else if (_toInternet && _server.Text == ServerAddress.DEFAULT)
            ToInternet();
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
        if (!IsActive || Focus is not { } field)
            return;
        string before = field.Text;
        field.Type(e.Character);
        // Die Meldung galt der alten Eingabe
        if (IsForm && field.Text != before)
            _problem = null;
    }

    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        if (Focus is { } field)
        {
            var (keys, before) = (inputState.CurrentKeyboardStates[0], inputState.LastKeyboardStates[0]);
            bool command = keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl)
                           || keys.IsKeyDown(Keys.LeftWindows) || keys.IsKeyDown(Keys.RightWindows);   // ⌘ auf dem Mac
            if (command && keys.IsKeyDown(Keys.V) && before.IsKeyUp(Keys.V))
            {
                field.Paste(Clipboard.Read());
                _problem = IsForm ? null : _problem;
            }
            else if (keys.IsKeyDown(Keys.Delete) && before.IsKeyUp(Keys.Delete))
                field.Clear();
            // Die Leertaste gehört hier zum Text, statt den Eintrag zu wählen
            if (keys.IsKeyDown(Keys.Space))
                return;
        }
        if (IsForm && inputState.IsNewKeyPress(Keys.Tab, ControllingPlayer, out _))
        {
            int count = MenuEntries.Count, next = Enumerable.Range(SelectedEntry + 1, count).Select(i => i % count).FirstOrDefault(i => MenuEntries[i].Look == EntryLook.Field, -1);
            if (next >= 0)
                SelectEntry(next);
            return;
        }
        // Umschalten geht mit Klick und Enter, das Team eines Platzes mit Rechtsklick oder den Pfeilen links und rechts
        if ((inputState.IsNewKeyPress(Keys.Left, ControllingPlayer, out _) || inputState.IsNewKeyPress(Keys.Right, ControllingPlayer, out _)
             || inputState.CurrentMouseState.RightButton == ButtonState.Released && inputState.LastMouseState.RightButton == ButtonState.Pressed)
            && SelectedEntry < MenuEntries.Count)
            ChangeTeam(MenuEntries[SelectedEntry]);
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
        if (_signing != null)
            return;   // gleich steht fest, ob man angemeldet ist
        if (IsForm)
            _problem = null;
        if (_page == Page.NewGame && !_starting)
            ShowLobby();
        else if (_page == Page.Room && _client != null)
            _client.Leave();   // die Lobby zeigt Follow, sobald der Server geantwortet hat
        else if (_page is Page.Browser or Page.Password or Page.Key || _page == Page.DisplayName && _invited)
            ShowEmail();
        else if (_page == Page.DisplayName && _pending != null)
            ShowKey();
        else if (_page == Page.NewPassword)
            ShowKey();
        else if (_page == Page.DisplayName)
            ShowNewPassword();
        else if (_page == Page.Email && _server.Text != ServerAddress.DEFAULT)
        {
            LeaveGate();
            ShowLogin();
        }
        else if (_page == Page.Login && _toInternet)
        {
            _client?.Dispose();
            _client = null;
            ToInternet();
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

    protected override (int Head, int Tail) Pinned => _page == Page.Lobby ? (_searchable ? 2 : 1, _gate != null ? 4 : 2) : base.Pinned;

    protected override bool IsForm => _page <= Page.DisplayName;

    private bool IsHost => _client?.Me is { IsHost: true };

    /// <summary>Der Gastgeber schaltet einen Platz um, auf dem noch niemand sitzt.</summary>
    private void ChangeSeat(int seat)
    {
        if (!IsHost || _client.Room is not { } room || room.Members.Any(m => m.Slot == seat))
            return;
        _client.Update(room.Settings with { Slots = Teams.Switch(room.Settings.Slots, seat) });
    }

    /// <summary>„Menschen gegen KI“ oder „jeder gegen jeden“, beim Anlegen und als Gastgeber im Warteraum.</summary>
    private void ChangeTeams()
    {
        if (_page == Page.NewGame)
            _draft.NextTeams();
        else if (IsHost && _client.Room is { } room)
            _client.Update(room.Settings with { Slots = Teams.Next(room.Settings.Slots) });
    }

    /// <summary>Gibt dem Platz dieses Eintrags das nächste Team.</summary>
    private void ChangeTeam(MenuEntry entry)
    {
        if (_page == Page.NewGame && Array.IndexOf(_slots, entry) is > 0 and var slot)
            _draft.NextTeam(slot);
        else if (_page == Page.Room && IsHost && _client.Room is { } room && Array.IndexOf(_seats, entry) is >= 0 and var seat)
            _client.Update(room.Settings with { Slots = Teams.NextOf(room.Settings.Slots, seat) });
    }

    private static string TeamsText(Slot[] slots) => Lang.F("Teams: {0}", Teams.ModeOf(slots) switch
    {
        TeamMode.HumansAgainstAi => Lang.T("Menschen gegen KI"),
        TeamMode.EveryoneAlone => Lang.T("jeder gegen jeden"),
        _ => Lang.T("eigene Verteilung"),
    });

    private static string TeamText(Slot slot) => slot.Kind == SlotKind.Closed || slot.Team == 0 ? "" : " - " + Lang.F("Team {0}", slot.Team);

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
        if (!_loginAtOnce)
            _lastServer = _server.Text;
        if (!_loginAtOnce && Settings is { } settings && settings.Settings.PlayerName != name)
        {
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

    private void ToInternet()
    {
        LeaveGate();
        _server.Clear();
        _server.Paste(_lastServer = ServerAddress.DEFAULT);
        ServerAddress.TryParse(_server.Text, out var address);
        _gate = new GateClient(address);
        EnterGate();
    }

    /// <summary>Weg vom Server im Internet, z. B. zu einem im Heimnetz.</summary>
    private void ShowOther()
    {
        if (_client != null || _signing != null)
            return;
        LeaveGate();
        _problem = null;
        _server.Clear();
        ShowLogin();
        SelectEntry(0);
    }

    /// <summary>Mit gemerktem Schein gleich in die Lobby oder zurück in ein Spiel, das noch läuft; sonst zur Anmeldung.</summary>
    private void EnterGate()
    {
        var saved = Settings?.Settings;
        _ticket = saved != null && saved.GateServer == _server.Text && saved.GateTicket is { Length: > 0 } ticket ? ticket : null;
        _account = saved is { GateName.Length: > 0 } ? saved.GateName : _name.Text.Trim();
        _waysAsked = _gate.WaysAsync();
        if (_ticket == null)
        {
            ShowEmail();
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
        if (_waysAsked is { IsCompleted: true } && _checking == null)   // ShowEmail verwirft eine laufende Anfrage
        {
            _ways = _waysAsked.Result;
            _waysAsked = null;
            if (_page == Page.Email)
                ShowEmail();
        }
        if (_external is { IsCompleted: true })
        {
            var (result, answer) = _external.Result;
            _external = null;
            FollowBrowser(result, answer);
        }
        if (_checking is { IsCompleted: true })
        {
            var (result, check) = _checking.Result;
            _checking = null;
            if (result != AccountResult.Ok)
                _problem = ReasonOf(result);
            else if (check is { Known: true, HasPassword: false })
                _problem = Lang.T("Dieses Konto hat kein Passwort. Melde dich mit Google oder Microsoft an.");
            else if (check.Known)
                ShowPassword();
            else if (_page == Page.Key && _pending != null)
                ShowDisplayName();
            else if (_page == Page.Key)
                ShowNewPassword();
            else
                ShowKey();
        }
        if (_signing is { IsCompleted: true })
        {
            var (result, account) = _signing.Result;
            _signing = null;
            if (result == AccountResult.Ok)
                Welcome(account);
            else
            {
                // Dorthin zurück, wo es zu ändern ist
                if (result == AccountResult.BadKey)
                    ShowKey();
                else if (result == AccountResult.EmailTaken)
                    ShowPassword();
                else if (result == AccountResult.Expired)
                    ShowEmail();
                _problem = ReasonOf(result);
            }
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
                ShowEmail();
                _problem = Lang.T("Bitte neu anmelden");
            }
            else if (_page == Page.Lobby && !Listed().SequenceEqual(_shown))
                ShowLobby();
        }
        if (_ticket != null && _client == null && _asking == null && DateTime.UtcNow - _askedAt >= LobbyEvery)
            _asking = _gate.LobbyAsync(_ticket);
    }

    private void Welcome(SignedIn account)
    {
        (_ticket, _account) = (account.Ticket, account.Name);
        if (Settings is { } settings)
            (settings.Settings.GateEmail, settings.Settings.GateName) = (_email.Text.Trim(), account.Name);
        _secret.Clear();
        _repeat.Clear();
        _key.Clear();
        _pending = null;
        SaveTicket();
        ShowLobby();
    }

    /// <summary>Zurück aus dem Browser: angemeldet, oder es fehlt noch etwas zum Konto.</summary>
    private void FollowBrowser(AccountResult? result, ExternalAnswer answer)
    {
        if (result == AccountResult.Ok)
        {
            _email.Clear();
            _email.Paste(answer.Email);
        }
        if (result != AccountResult.Ok)
        {
            ShowEmail();
            _problem = ReasonOf(result);
        }
        else if (answer.Account is { } account)
            Welcome(account);
        else if (answer.Known && !answer.HasPassword)
        {
            ShowEmail();
            _problem = Lang.F("Zu {0} gibt es schon ein Konto. Melde dich so an wie beim letzten Mal.", answer.Email);
        }
        else
        {
            (_pending, _invited) = (answer.Pending, answer.Invited);
            if (answer.Known)
                ShowPassword();
            else if (_invited)
                ShowDisplayName();
            else
                ShowKey();
        }
    }

    private void OpenBrowser(string address)
    {
        _browserAddress = address;
        try
        {
            _open(address);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _problem = Lang.T("Der Browser lässt sich nicht öffnen");
        }
    }

    private static async Task<(AccountResult? Result, ExternalAnswer Answer)> ThroughBrowser(GateClient gate, string provider, string clientId, Action<string> open, CancellationToken cancel)
        => await BrowserSignIn.RunAsync(provider, clientId, open, cancel) is { } login ? await gate.SignInExternalAsync(login) : (AccountResult.External, null);

    /// <summary>Weiter auf den Seiten der Anmeldung: prüft die Eingabe und fragt den Eingang, wenn er etwas wissen muss.</summary>
    private void Next()
    {
        if (_checking != null || _signing != null)
            return;
        _problem = null;
        string email = _email.Text.Trim();
        switch (_page)
        {
            case Page.Email when !AccountRules.IsEmail(email):
                _problem = ReasonOf(AccountResult.BadEmail);
                break;
            case Page.Email:
                _checking = _gate.CheckAsync(email);
                break;
            case Page.Password when _secret.Text.Length == 0:
                _problem = Lang.T("Das Passwort fehlt");
                break;
            case Page.Password:
                _signing = _gate.SignInAsync(email, _secret.Text, pending: _pending);
                break;
            case Page.Key when KeyShape(_key.Text).Length == 0:
                _problem = Lang.T("Der Key fehlt");
                break;
            case Page.Key:
                _checking = _gate.CheckAsync(email, _key.Text);
                break;
            case Page.NewPassword when _secret.Text.Length < Protocol.MIN_PASSWORD:
                _problem = ReasonOf(AccountResult.BadPassword);
                SelectEntry(0);
                break;
            case Page.NewPassword when _repeat.Text.Length == 0:
                SelectEntry(1);
                break;
            case Page.NewPassword when _repeat.Text != _secret.Text:
                _problem = Lang.T("Die beiden Passwörter sind verschieden");
                _repeat.Clear();
                SelectEntry(1);
                break;
            case Page.NewPassword:
                ShowDisplayName();
                break;
            case Page.DisplayName:
                _signing = _gate.SignInAsync(email, _pending == null ? _secret.Text : null, _key.Text, _name.Text.Trim(), _pending);
                break;
        }
    }

    /// <summary>Ein Key in Vierergruppen, egal wie er getippt wurde.</summary>
    private static string KeyShape(string typed)
        => string.Join('-', typed.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).Chunk(4).Select(c => new string(c)));

    private string ReasonOf(AccountResult? result) => result switch
    {
        AccountResult.BadKey => Lang.T("Dieser Key gilt nicht oder nicht mehr"),
        AccountResult.BadName => Lang.F("Der Name braucht {0} bis {1} Buchstaben oder Ziffern, ohne Leerzeichen", Protocol.MIN_NAME, Protocol.MAX_NAME),
        AccountResult.NameTaken => Lang.T("Diesen Namen gibt es schon"),
        AccountResult.BadPassword => Lang.F("Das Passwort braucht mindestens {0} Zeichen", Protocol.MIN_PASSWORD),
        AccountResult.WrongLogin => Lang.T("Das Passwort stimmt nicht"),
        AccountResult.BadEmail => Lang.T("Das ist keine vollständige E-Mail-Adresse"),
        AccountResult.EmailTaken => Lang.T("Zu dieser Adresse gibt es inzwischen ein Konto"),
        AccountResult.External => Lang.T("Die Anmeldung im Browser hat nicht geklappt"),
        AccountResult.Expired => Lang.T("Das hat zu lange gedauert, bitte neu anmelden"),
        AccountResult.Locked => Lang.T("Dieses Konto ist gesperrt"),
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
        ShowEmail();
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
        CloseBrowser();
        _waysAsked = null;
        _ways = null;
        _probe?.Dispose();
        _gate?.Dispose();
        _probe = _gate = null;
        _probing = null;
        _checking = null;
        _signing = null;
        _asking = null;
        _shared = null;
        _askedAt = default;
        _unreachable = false;
    }

    private string GateStatus() => _page switch
    {
        _ when _checking != null || _signing != null => Lang.T("Einen Moment …"),
        Page.Email => "",
        Page.Browser => Lang.T("Warte auf die Anmeldung im Browser …"),
        Page.Password => Lang.T("Passwort vergessen? Wer dich eingeladen hat, kann es neu setzen."),
        Page.Key => Lang.T("Er hat 16 Zeichen und gilt für genau ein Konto."),
        Page.NewPassword => _secret.Text.Length == 0 ? Lang.F("Mindestens {0} Zeichen", Protocol.MIN_PASSWORD)
            : _secret.Text.Length < Protocol.MIN_PASSWORD ? Lang.F("Noch {0} Zeichen", Protocol.MIN_PASSWORD - _secret.Text.Length) : _repeat.Text == _secret.Text ? Lang.T("Beide Eingaben stimmen überein") : Lang.T("Lang genug. Gib es zur Sicherheit noch einmal ein."),
        Page.DisplayName => Lang.F("{0} bis {1} Buchstaben oder Ziffern, ohne Leerzeichen", Protocol.MIN_NAME, Protocol.MAX_NAME),
        Page.NewGame => Lang.F("Du spielst auf Platz 1 als {0}. Rechtsklick auf einen Platz: anderes Team", _account),
        _ => _unreachable ? Lang.T("Der Server antwortet nicht, neuer Versuch …") : _shared == null ? Lang.T("Verbinde …") : Lang.F("Angemeldet als {0}", _account),
    };

    // ---- Seiten ----

    private void Show(Page page, int selected, params MenuEntry[] entries)
    {
        _page = page;
        Title = Lang.T("Online spielen");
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

    /// <summary>Eine Seite der Anmeldung: Felder, darunter der Hinweis, der Hauptknopf und die Nebenwege.</summary>
    private void ShowForm(Page page, string step, string title, string intro, MenuEntry[] fields, MenuEntry go, params MenuEntry[] links)
    {
        _page = page;
        (Step, Title, Intro) = (step, title, intro);
        MenuEntries.Clear();
        foreach (var field in fields)
            Add(field, field == _google || field == _microsoft ? EntryLook.Button : EntryLook.Field);
        Add(_status, EntryLook.Note);
        Add(go, EntryLook.Primary);
        foreach (var link in links.Append(_back))
            Add(link, EntryLook.Link);
        _status.Enabled = false;
        SelectEntry(Math.Max(0, MenuEntries.IndexOf(MenuEntries.FirstOrDefault(entry => entry.Look == EntryLook.Field) ?? go)));

        void Add(MenuEntry entry, EntryLook look)
        {
            (entry.Look, entry.Enabled) = (look, true);
            MenuEntries.Add(entry);
        }
    }

    private void ShowLogin()
    {
        _serverEntry.Caption = Lang.T("Adresse");
        _nameEntry.Caption = Lang.T("Spielername");
        _passwordEntry.Caption = Lang.T("Admin-Passwort (freiwillig)");
        ShowForm(Page.Login, null, Lang.T("Anderer Server"), Lang.T("Für einen Spielserver im Heimnetz, zum Beispiel aoegame.lan. Dort brauchst du kein Konto."),
            new[] { _serverEntry, _nameEntry, _passwordEntry }, _login);
        SelectEntry(1);
    }

    private void ShowEmail()
    {
        _checking = null;
        _secret.Clear();
        _repeat.Clear();
        CloseBrowser();
        var ways = new[] { _ways?.Google != null ? _google : null, _ways?.Microsoft != null ? _microsoft : null }.Where(way => way != null).ToArray();
        _emailEntry.Caption = ways.Length > 0 ? Lang.T("Oder mit E-Mail-Adresse und Passwort") : Lang.T("E-Mail-Adresse");
        ShowForm(Page.Email, null, Lang.T("Online spielen"), Lang.T("Melde dich an. Hast du noch kein Konto, legen wir gleich eines an."),
            ways.Append(_emailEntry).ToArray(), _next, _other);
    }

    private void ShowBrowser(string provider)
    {
        _problem = null;
        CloseBrowser();
        _provider = provider;
        ShowForm(Page.Browser, null, Lang.T("Weiter im Browser"), Lang.F("Wähl dort dein Konto bei {0} aus. Danach geht es hier von selbst weiter.", ProviderName), Array.Empty<MenuEntry>(), _again);
        _browser = new CancellationTokenSource();
        _external = ThroughBrowser(_gate, provider, provider == SignInWays.GOOGLE ? _ways.Google : _ways.Microsoft, OpenBrowser, _browser.Token);
    }

    private string ProviderName => _provider == SignInWays.GOOGLE ? "Google" : "Microsoft";

    private void CloseBrowser()
    {
        _browser?.Cancel();
        _browser = null;
        _external = null;
        (_pending, _invited) = (null, false);
    }

    private void ShowPassword()
    {
        _secret.Clear();
        _secret.IsSecret = true;
        _secretEntry.Caption = Lang.T("Passwort");
        ShowForm(Page.Password, null, _pending != null ? Lang.T("Konto verknüpfen") : Lang.T("Willkommen zurück"),
            _pending != null ? Lang.F("Zu {0} gibt es schon ein Konto. Gib einmal dein Passwort ein, danach genügt die Anmeldung mit {1}.", _email.Text.Trim(), ProviderName)
                : Lang.F("Du meldest dich an als {0}.", _email.Text.Trim()), new[] { _secretEntry }, _next, _reveal);
    }

    private void ShowKey()
    {
        _checking = null;
        _keyEntry.Caption = Lang.T("Key aus deiner Einladung");
        ShowForm(Page.Key, Lang.F("Neues Konto, Schritt {0} von {1}", 1, _pending != null ? 2 : 3), Lang.T("Einladung einlösen"), Lang.F("Für {0} gibt es noch kein Konto. Mit einem Key legst du eines an.", _email.Text.Trim()),
            new[] { _keyEntry }, _next);
    }

    private void ShowNewPassword()
    {
        _secret.IsSecret = _repeat.IsSecret = true;
        _secretEntry.Caption = Lang.T("Neues Passwort");
        _repeatEntry.Caption = Lang.T("Passwort wiederholen");
        ShowForm(Page.NewPassword, Lang.F("Neues Konto, Schritt {0} von {1}", 2, 3), Lang.T("Passwort festlegen"), Lang.T("Denk dir eines aus. Du brauchst es, wenn du dich auf einem anderen Gerät anmeldest."),
            new[] { _secretEntry, _repeatEntry }, _next, _reveal);
    }

    private void ShowDisplayName()
    {
        _nameEntry.Caption = Lang.T("Anzeigename");
        ShowForm(Page.DisplayName, _invited ? Lang.T("Neues Konto") : _pending != null ? Lang.F("Neues Konto, Schritt {0} von {1}", 2, 2) : Lang.F("Neues Konto, Schritt {0} von {1}", 3, 3), Lang.T("Dein Name im Spiel"), Lang.T("So sehen dich die anderen Spieler. Deine E-Mail-Adresse sehen sie nicht."),
            new[] { _nameEntry }, _next);
    }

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
        }).Prepend(_searchEntry).Skip(_searchable ? 0 : 1).Prepend(_create).Concat(_gate != null ? new[] { _other, _signOut } : Array.Empty<MenuEntry>()).ToArray());
    }

    private void ShowNewGame()
    {
        _problem = null;
        _draft ??= new RoomDraft(Lang.F("Spiel von {0}", _client?.Name ?? _account), _land, _mapSize, Settings?.Settings ?? new AgeOfEvolutionsSettings());
        _page = Page.NewGame;
        FillNewGame(0);
    }

    private void FillNewGame(int? selected = null)
        => Show(Page.NewGame, selected ?? SelectedEntry, new[] { _titleEntry, _style, _size, _capital, _teams }.Concat(_slots.Skip(1).Take(_draft.Seats - 1)).Append(_start).ToArray());

    /// <summary>Der Warteraum: alle Plätze, wer da und bereit ist. Der Gastgeber startet, die anderen melden sich bereit.</summary>
    private void ShowRoom()
    {
        _problem = null;
        _hosting = IsHost;
        int seats = Math.Min(MapSizes.MaxPlayers((MapSize)_client.Room.Settings.MapSize), Player.MAX_PLAYERS);
        var head = _hosting ? new[] { _roomInfo, _teams } : new[] { _roomInfo };
        Show(Page.Room, seats + head.Length, head.Concat(_seats.Take(seats)).Append(_hosting ? _begin : _ready).ToArray());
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
            _seats[i].Enabled = _hosting;
            _seats[i].Text = Lang.F("Platz {0}: {1}", i + 1, member == null ? SlotText(settings.Slots[i])
                : $"{member.Name} - " + (member.IsHost ? Lang.T("Gastgeber") : member.IsReady ? Lang.T("bereit") : Lang.T("noch nicht bereit"))) + TeamText(settings.Slots[i]);
        }
        _teams.Text = TeamsText(settings.Slots);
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
        _serverEntry.Text = Field(_server);
        _nameEntry.Text = Field(_name);
        _emailEntry.Text = Field(_email);
        _secretEntry.Text = Field(_secret);
        _repeatEntry.Text = Field(_repeat);
        _keyEntry.Text = KeyShape(_key.Text) + (Focus == _key && blink ? "|" : "");
        _next.Text = _page switch { Page.Password => Lang.T("Anmelden"), Page.DisplayName => Lang.T("Konto erstellen"), _ => Lang.T("Weiter") };
        _reveal.Text = _secret.IsSecret ? Lang.T("Passwort anzeigen") : Lang.T("Passwort verbergen");
        _google.Text = Lang.F("Mit {0} anmelden", "Google");
        _microsoft.Text = Lang.F("Mit {0} anmelden", "Microsoft");
        _again.Text = Lang.T("Browser noch einmal öffnen");
        _other.Text = Lang.T("Anderer Server");
        _signOut.Text = Lang.T("Abmelden");
        _passwordEntry.Text = Field(_password);
        _login.Text = Lang.T("Verbinden");
        _create.Text = Lang.T("Neues Spiel anlegen");
        if (_page == Page.Lobby)
            _searchEntry.Text = Lang.F("Suchen ({0} Spiele): {1}", _shown.Length, Field(_search));
        _start.Text = _draft is { HasOpenSeats: true } ? Lang.T("Warteraum öffnen") : Lang.T("Spiel starten");
        if (_page == Page.Room)
            ShowRoomTexts();
        _back.Text = _page == Page.Browser ? Lang.T("Abbrechen") : _page is Page.Password or Page.Key ? Lang.T("Andere E-Mail-Adresse") : Lang.T("Zurück");
        if (_draft != null)
        {
            _titleEntry.Text = Lang.F("Name des Spiels: {0}", Field(_draft.Name));
            _style.Text = Lang.F("Land: {0}", Lang.T(MapStyles.Name(_draft.Style)));
            _size.Text = Lang.F("Karte: {0}", Lang.T(MapSizes.Name(_draft.Size)));
            _capital.Text = Lang.F("Startkapital: {0}", Lang.T(GameplayOptions.CapitalNames[_draft.Capital]));
            for (int i = 1; i < _slots.Length; i++)
                _slots[i].Text = Lang.F("Platz {0}: {1}", i + 1, SlotText(_draft.SlotAt(i))) + TeamText(_draft.SlotAt(i));
            if (_page == Page.NewGame)
                _teams.Text = TeamsText(_draft.Slots);
        }
        // Eine Absage muss auffallen, sonst sieht es aus, als wäre nichts geschehen
        string refusal = _problem ?? (_client?.State is OnlineState.Lobby or OnlineState.Room ? _client.Message : null);
        _status.Tint = refusal != null ? Color.Tomato : _page == Page.NewPassword && _secret.Text.Length >= Protocol.MIN_PASSWORD && _repeat.Text == _secret.Text ? Color.LightGreen : IsForm ? null : _client == null && _gate == null ? null : MenuStyle.Gold;
        _status.Text = refusal ?? (_gate != null && _client == null ? GateStatus() : null) ?? _client?.State switch
        {
            OnlineState.Connecting => Lang.T("Verbinde …"),
            OnlineState.Room when _page == Page.Room => _hosting ? Lang.T("Starten geht, wenn alle bereit sind und kein Platz mehr offen ist. Rechtsklick auf einen Platz: anderes Team")
                                                                 : Lang.T("Das Spiel beginnt für alle zugleich, wenn alle bereit sind"),
            OnlineState.Room or OnlineState.Joining => Lang.T("Das Spiel wird geöffnet …"),
            OnlineState.Lobby => _page == Page.NewGame ? Lang.F("Du spielst auf Platz 1 als {0}. Rechtsklick auf einen Platz: anderes Team", _client.Name) : Lang.F("Verbunden mit „{0}“ als {1}", _client.Server, _client.Name),
            _ => Lang.T("Adresse und Namen eintippen, Enter verbindet"),
        };
    }
}
