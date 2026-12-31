using System.Diagnostics;
using System.Text;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Server;

/// <summary>
/// Die Lobby dieses Servers. Leute und Räume ändern sich nur unter <c>_lock</c>; ein laufendes Spiel rechnet in seinem eigenen
/// Faden (<see cref="RunningGame"/>) und erfährt Änderungen über dessen Eingang.
/// </summary>
public sealed class Lobby(ServerOptions options, AdminAccess admin, ILogger<Lobby> log) : BackgroundService, ILobby
{
    private const int MAX_CONNECTIONS = 200;
    private static readonly TimeSpan HelloTimeout = TimeSpan.FromSeconds(10);

    // Befehle über dem Limit fallen weg; wer auch alle Nachrichten zusammen weit überzieht, fliegt
    private const int COMMANDS_PER_SECOND = 50, MESSAGES_PER_SECOND = 200;

    public static readonly string Version = typeof(Lobby).Assembly.GetName().Version?.ToString(3) ?? "?";

    private readonly Lock _lock = new();
    private readonly List<Session> _sessions = new();
    private readonly List<Room> _rooms = new();
    private readonly long _started = Stopwatch.GetTimestamp();
    private int _nextRoom = 1;
    private int _connections;

    public async Task ServeAsync(IConnection connection, CancellationToken cancel, string? account = null)
    {
        Session? session = null;
        try
        {
            if (Interlocked.Increment(ref _connections) > MAX_CONNECTIONS)
                throw new ProtocolException("Der Server ist voll");
            session = await Greet(connection, account, cancel);
            if (session == null)
                return;
            var messages = new RateLimit(MESSAGES_PER_SECOND, 2 * MESSAGES_PER_SECOND);
            var commands = new RateLimit(COMMANDS_PER_SECOND, COMMANDS_PER_SECOND);
            while (await connection.ReceiveAsync(cancel) is { } message)
            {
                if (!messages.Allow())
                    throw new ProtocolException("zu viele Nachrichten");
                Handle(session, message, commands);
            }
        }
        catch (ProtocolException ex)
        {
            log.LogInformation("Verbindung von {Name} getrennt: {Reason}", session?.Name ?? "?", ex.Message);
            connection.Send(Json.Write(MessageType.Refused, new Refused(ex.Message)));
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Fehler bei der Verbindung von {Name}", session?.Name ?? "?");
        }
        finally
        {
            Interlocked.Decrement(ref _connections);
            if (session != null)
                Disconnected(session, connection);
            await connection.CloseAsync();
        }
    }

    public int Kick(string account)
    {
        lock (_lock)
        {
            var kicked = _sessions.Where(s => s.IsConnected && string.Equals(s.Account, account, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var s in kicked)
            {
                s.Send(MessageType.Refused, new Refused("Dein Konto ist gesperrt oder gelöscht"));
                _ = s.Connection?.CloseAsync();
            }
            return kicked.Count;
        }
    }

    private async Task<Session?> Greet(IConnection connection, string? account, CancellationToken cancel)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(HelloTimeout);
        if (await connection.ReceiveAsync(limit.Token) is not { } first)
            return null;
        if (first[0] != (byte)MessageType.Hello)
            throw new ProtocolException("Die erste Nachricht muss die Begrüßung sein");
        var hello = Json.Read<Hello>(first);
        if (hello.Protocol != Protocol.VERSION)
            throw new ProtocolException($"Spiel und Server passen nicht zusammen (Protokoll {hello.Protocol}, der Server spricht {Protocol.VERSION})");
        bool isAdmin = hello.AdminPassword is { Length: > 0 };
        if (isAdmin && admin.Check(hello.AdminPassword) is not AdminAccess.Result.Ok and var refused)
        {
            log.LogWarning("Admin-Anmeldung aus dem Spiel abgelehnt: {Reason}", refused);
            await Task.Delay(500, cancel);
            throw new ProtocolException(refused == AdminAccess.Result.TooMany ? "Zu viele Versuche, bitte kurz warten"
                : admin.IsEnabled ? "Falsches Admin-Passwort" : "Dieser Server hat keinen Admin");
        }
        if (!isAdmin && options.Password.Length > 0 && !AdminAccess.SamePassword(options.Password, hello.Password))
        {
            await Task.Delay(500, cancel);   // bremst Durchprobieren
            throw new ProtocolException("Falsches Passwort");
        }

        lock (_lock)
        {
            var session = hello.Key is { Length: > 0 } key ? _sessions.FirstOrDefault(s => s.Key == key && s.Account == account) : null;
            if (session is { IsConnected: true } && !hello.Resume)
                session = null;   // ein zweites Spiel auf demselben Rechner wirft das erste nicht hinaus
            if (session != null)
            {
                _ = session.Connection?.CloseAsync();   // die alte hängt vielleicht noch
                session.Connection = connection;
            }
            else
            {
                string wanted = CleanName(account ?? hello.Name) is { Length: > 0 } n ? n : "Spieler", name = wanted;
                for (int i = 2; _sessions.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)); i++)
                    name = $"{wanted} {i}";
                session = new Session(name, connection) { Account = account };
                _sessions.Add(session);
            }
            session.IsAdmin = isAdmin;
            session.Send(MessageType.Welcome, new Welcome(options.ServerName, Version, session.Name, session.Key));
            session.SendPing();
            log.LogInformation("{Name} ist verbunden", session.Name);
            if (session.Room is { } room)
            {
                BroadcastRoom(room);
                room.Game?.Attach(session);
            }
            else
                session.Send(MessageType.Rooms, List());
            return session;
        }
    }

    private void Handle(Session session, byte[] message, RateLimit commands)
    {
        switch ((MessageType)message[0])
        {
            case MessageType.Pong:
                session.ReceivePong(message);
                return;
            case MessageType.Command:
                if (commands.Allow())
                    session.Room?.Game?.Command(session, message);
                return;
        }
        lock (_lock)
        {
            if (session.Connection is null)
                return;
            switch ((MessageType)message[0])
            {
                case MessageType.CreateRoom: Create(session, Json.Read<CreateRoom>(message).Settings); break;
                case MessageType.JoinRoom: Join(session, Json.Read<JoinRoom>(message)); break;
                case MessageType.LeaveRoom: Leave(session); break;
                case MessageType.UpdateRoom: Update(session, Json.Read<UpdateRoom>(message).Settings); break;
                case MessageType.Ready: SetReady(session, Json.Read<Ready>(message).IsReady); break;
                case MessageType.StartGame: Start(session); break;
                case MessageType.Loaded: session.Room?.Game?.Loaded(session); break;
                case MessageType.Chat: session.Room?.Game?.Chat(session, Json.Read<Chat>(message).Text); break;
                case MessageType.EndGame:
                    if (!session.IsAdmin)
                        Tell(session, "Das darf nur der Admin");
                    else if (session.Room is { } watched)
                        EndGame(watched.Id);
                    break;
                case MessageType.Autopilot: SetAutopilot(session, Json.Read<Autopilot>(message).Level); break;
                default: throw new ProtocolException($"Nachricht {message[0]} gibt es nicht");
            }
        }
    }

    private static void Tell(Session session, string text) => session.Send(MessageType.Notice, new Notice(text));

    private void Create(Session session, RoomSettings settings)
    {
        settings = Room.Checked(settings, $"Spiel von {session.Name}");
        if (session.Room != null)
            Tell(session, "Verlasse zuerst deinen Raum");
        else if (_rooms.Count >= options.MaxRooms)
            Tell(session, "Auf dem Server ist kein Platz für ein weiteres Spiel");
        else
        {
            var room = new Room(_nextRoom++, settings);
            _rooms.Add(room);
            log.LogInformation("{Name} legt den Raum {Room} an: {Title}", session.Name, room.Id, settings.Name);
            Enter(session, room, room.FreeSlot());
        }
    }

    private void Join(Session session, JoinRoom wish)
    {
        var room = _rooms.FirstOrDefault(r => r.Id == wish.Room);
        if (session.Room != null)
            Tell(session, "Verlasse zuerst deinen Raum");
        else if (room == null || room.State == RoomState.Ended)
            Tell(session, "Dieses Spiel gibt es nicht mehr");
        else if (wish.Spectator && room.Game is { } game && !game.MayWatch(session))
            Tell(session, "Zuschauen geht nur bei Spielen ohne Menschen, sonst verriete es ihre Stellung");
        else if (wish.Spectator)
            Enter(session, room, null);
        else if (room.State == RoomState.Running)
            Tell(session, "Das Spiel läuft schon");
        else if (wish.Slot is { } slot && (slot < 0 || slot >= room.Settings.Slots.Length || room.Settings.Slots[slot].Kind != SlotKind.Open || room.At(slot) != null))
            Tell(session, "Dieser Platz ist nicht frei");
        else if ((wish.Slot ?? room.FreeSlot()) is { } free)
            Enter(session, room, free);
        else
            Tell(session, "In diesem Raum ist kein Platz mehr frei");
    }

    private void Enter(Session session, Room room, int? slot)
    {
        session.Room = room;
        session.Slot = slot;
        session.IsReady = false;
        room.Members.Add(session);
        BroadcastRoom(room);
        BroadcastList();
        room.Game?.Attach(session);   // Zuschauer eines laufenden Spiels
    }

    private void Leave(Session session)
    {
        if (session.Room is not { } room)
            return;
        room.Game?.Detach(session, gone: true);
        room.Members.Remove(session);
        session.Room = null;
        session.Slot = null;
        session.Send(MessageType.Room, new CurrentRoom(null));
        if (room.State == RoomState.Open && room.Members.Count == 0)
            _rooms.Remove(room);
        else
            BroadcastRoom(room);
        BroadcastList();
    }

    private void Update(Session session, RoomSettings settings)
    {
        settings = Room.Checked(settings, $"Spiel von {session.Name}");
        if (session.Room is not { State: RoomState.Open } room || room.Host != session)
        {
            Tell(session, "Nur der Gastgeber stellt den Raum ein, und nur vor dem Start");
            return;
        }
        // Ein anderer Gegner auf einem freien Platz ändert für die übrigen nichts, sie bleiben bereit
        bool sameGame = settings with { Slots = room.Settings.Slots } == room.Settings
            && !settings.Slots.Where((s, i) => room.At(i) != null && s.Team != room.Settings.Slots[i].Team).Any();
        // Wo schon jemand sitzt, bleibt der Platz offen
        room.Settings = settings with { Slots = settings.Slots.Select((s, i) => room.At(i) != null ? s with { Kind = SlotKind.Open } : s).ToArray() };
        foreach (var m in room.Members)
            m.IsReady &= sameGame;
        BroadcastRoom(room);
        BroadcastList();
    }

    private void SetReady(Session session, bool ready)
    {
        if (session.Room is not { State: RoomState.Open } room)
            return;
        session.IsReady = ready;
        BroadcastRoom(room);
    }

    private void Start(Session session)
    {
        if (session.Room is not { State: RoomState.Open } room || room.Host != session)
        {
            Tell(session, "Nur der Gastgeber startet das Spiel");
            return;
        }
        if (room.Members.FirstOrDefault(m => m.Slot != null && !m.IsReady && m != session) is { } waiting)
        {
            Tell(session, $"{waiting.Name} ist noch nicht bereit");
            return;
        }
        if (room.FreeSlot() != null)
        {
            Tell(session, "Ein Platz ist noch offen: warten, schließen oder einer KI geben");
            return;
        }
        // Geschlossene Plätze fallen weg; die übrigen rücken auf, ihr Rang ist die Nummer des Spielers
        var seats = new List<Seat>();
        for (int i = 0; i < room.Settings.Slots.Length; i++)
        {
            // Ohne Team bekommt jeder eine Nummer, die sonst niemand hat
            int team = room.Settings.Slots[i].Team is > 0 and var chosen ? chosen : Protocol.MAX_TEAMS + 1 + i;
            if (room.At(i) is { } human)
                seats.Add(new Seat(seats.Count, human.Name, null, human, team));
            else if (room.Settings.Slots[i] is { Kind: SlotKind.Ai } ai)
                seats.Add(new Seat(seats.Count, $"KI {i + 1}", ai.Level, null, team));
        }
        if (seats.Count < 2)
        {
            Tell(session, "Für ein Spiel braucht es mindestens zwei Spieler oder KIs");
            return;
        }
        if (seats.All(s => s.Team == seats[0].Team))
        {
            Tell(session, "Alle sind im selben Team, es fehlt ein Gegner");
            return;
        }
        // Ohne Platz sähe man alles ohne Nebel; das geht nur, wenn keine Menschen gegeneinander spielen
        if (seats.Any(s => s.Human != null))
            foreach (var m in room.Members.Where(m => m.Slot == null && !m.IsAdmin).ToList())
            {
                Leave(m);
                Tell(m, "Bei einem Spiel mit Menschen kann niemand zuschauen");
            }
        var size = MapSizes.ForPlayers((MapSize)room.Settings.MapSize, seats.Count);
        room.Settings = room.Settings with { MapSize = (int)size };
        room.State = RoomState.Running;
        room.Game = new RunningGame(room.Id, room.Settings, seats, options, log, error => Ended(room, error));
        foreach (var m in room.Members)
            room.Game.Attach(m);
        log.LogInformation("Raum {Room} startet: {Players} Spieler, {Map} {Size}", room.Id, seats.Count, (MapStyle)room.Settings.MapStyle, size);
        BroadcastRoom(room);
        BroadcastList();
        room.Game.Start();
    }

    private void SetAutopilot(Session session, int? level)
    {
        if (!options.AllowAutopilot)
            Tell(session, "Das erlaubt dieser Server nicht");
        else if (level is < 0 or > 2)
            throw new ProtocolException($"KI-Stufe {level} gibt es nicht");
        else
            session.Room?.Game?.Autopilot(session, level);
    }

    public bool EndGame(int id)
    {
        lock (_lock)
        {
            if (_rooms.FirstOrDefault(r => r.Id == id) is not { State: not RoomState.Ended } room)
                return false;
            log.LogInformation("Der Admin beendet Raum {Room}", id);
            foreach (var m in room.Members)
                Tell(m, "Der Admin hat das Spiel beendet");
            if (room.Game is { } game)
                game.End();
            else
                Close(room);
            return true;
        }
    }

    /// <summary>Der Faden eines Spiels ist fertig (Sieg, Fehler oder verlassen).</summary>
    private void Ended(Room room, string? error)
    {
        lock (_lock)
        {
            if (error != null)
                foreach (var m in room.Members)
                    Tell(m, error);
            room.State = RoomState.Ended;
            room.EndedAt = DateTime.UtcNow;
            log.LogInformation("Raum {Room} ist beendet", room.Id);
            BroadcastRoom(room);
            BroadcastList();
        }
    }

    private void Disconnected(Session session, IConnection connection)
    {
        lock (_lock)
        {
            if (session.Connection != connection)
                return;   // schon mit einer neuen Verbindung zurück
            session.Connection = null;
            log.LogInformation("{Name} ist getrennt", session.Name);
            if (session.Room is { State: RoomState.Running } room && session.Slot != null)
            {
                room.Game?.Detach(session, gone: false);   // der Platz wartet
                BroadcastRoom(room);
                return;
            }
            Leave(session);
            _sessions.Remove(session);
        }
    }

    private RoomList List() => new(_rooms.Select(r => r.Summary()).ToArray());

    private void BroadcastList()
    {
        byte[] list = Json.Write(MessageType.Rooms, List());
        foreach (var s in _sessions)
            if (s.Room == null)
                s.Send(list);
    }

    private static void BroadcastRoom(Room room)
    {
        byte[] view = Json.Write(MessageType.Room, room.View());
        foreach (var m in room.Members)
            m.Send(view);
    }

    /// <summary>Räumt im Hintergrund auf und misst die Verzögerung.</summary>
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        try
        {
            while (await timer.WaitForNextTickAsync(stop))
                lock (_lock)
                {
                    foreach (var s in _sessions)
                        s.SendPing();
                    foreach (var room in _rooms.Where(r => r.State == RoomState.Ended && DateTime.UtcNow - r.EndedAt > options.EndedRoomStays).ToList())
                        Close(room);
                }
        }
        catch (OperationCanceledException)
        {
            // der Server fährt herunter
        }
        lock (_lock)
        {
            foreach (var room in _rooms)
                room.Game?.Stop();
            foreach (var s in _sessions)
            {
                s.Send(MessageType.Refused, new Refused("Der Server wird beendet"));
                _ = s.Connection?.CloseAsync();
            }
        }
    }

    private void Close(Room room)
    {
        _rooms.Remove(room);
        foreach (var m in room.Members)
        {
            m.Room = null;
            m.Slot = null;
            if (m.Connection == null)
                _sessions.Remove(m);
            else
                m.Send(MessageType.Room, new CurrentRoom(null));
        }
        room.Members.Clear();
        BroadcastList();
    }

    public ServerStatus Status()
    {
        lock (_lock)
            return new ServerStatus(options.ServerName, Version, Protocol.VERSION, Stopwatch.GetElapsedTime(_started).TotalSeconds,
                _sessions.Count(s => s.IsConnected), options.MaxRooms, _rooms.Select(StatusOf).ToArray());
    }

    public ServerView View()
    {
        lock (_lock)
            return new ServerView(List().Rooms, options.MaxRooms,
                Math.Round(_rooms.Sum(r => r.Game?.Info?.TickMsAverage ?? 0) * RunningGame.TICKS_PER_SECOND / 1000, 3));
    }

    private RunningGame? GameOf(int room)
    {
        lock (_lock)
            return _rooms.FirstOrDefault(r => r.Id == room)?.Game;
    }

    public async Task<GameOverview?> OverviewAsync(int room) => GameOf(room) is { } game ? await game.OverviewAsync() : null;
    public async Task<TerrainOverview?> TerrainAsync(int room) => GameOf(room) is { } game ? await game.TerrainAsync() : null;
    public async Task<HistoryView?> HistoryAsync(int room) => GameOf(room) is { } game ? await game.HistoryAsync() : null;

    private static RoomStatus StatusOf(Room room)
    {
        var info = room.Game?.Info;
        var players = info != null
            ? info.Players.Select(p => new PlayerStatus(p.Owner, p.Name, GameOverview.ColourOf(p.Owner), p.AiLevel, p.Connected, p.PingMs,
                p.Age is { } age ? AoE.Core.Economy.AgeRules.NameOf((AoE.Core.Economy.Age)age) : null, p.Population, p.Defeated)).ToArray()
            : room.Settings.Slots.Select((s, i) => (s, i)).Where(x => x.s.Kind == SlotKind.Ai || room.At(x.i) != null)
                .Select(x => room.At(x.i) is { } m
                    ? new PlayerStatus(x.i, m.Name, GameOverview.ColourOf(x.i), null, m.IsConnected, m.PingMs, null, null, false)
                    : new PlayerStatus(x.i, $"KI {x.i + 1}", GameOverview.ColourOf(x.i), x.s.Level, true, 0, null, null, false)).ToArray();
        return new RoomStatus(room.Id, room.Settings.Name, room.State, MapStyles.Name((MapStyle)room.Settings.MapStyle),
            MapSizes.Name((MapSize)room.Settings.MapSize), info?.GameSeconds, info?.TickMsAverage, info?.TickMsP95, info?.TickMsMax,
            room.Members.Count(m => m.Slot == null), players);
    }

    /// <summary>Ein Name ohne Steuerzeichen und überzählige Leerzeichen, höchstens <see cref="Protocol.MAX_NAME"/> Zeichen.</summary>
    public static string CleanName(string? name) => CleanLine(name, Protocol.MAX_NAME);

    /// <summary>Eine Zeile ohne Steuerzeichen und doppelte Leerzeichen, höchstens <paramref name="max"/> Zeichen lang.</summary>
    public static string CleanLine(string? line, int max)
    {
        var text = new StringBuilder();
        foreach (var rune in (line ?? "").EnumerateRunes())
        {
            if (text.Length + rune.Utf16SequenceLength > max)
                break;
            if (Rune.IsWhiteSpace(rune) ? text.Length > 0 && text[^1] != ' ' : Rune.IsLetterOrDigit(rune) || Rune.IsPunctuation(rune) || Rune.IsSymbol(rune))
                text.Append(Rune.IsWhiteSpace(rune) ? " " : rune.ToString());
        }
        return text.ToString().Trim();
    }
}
