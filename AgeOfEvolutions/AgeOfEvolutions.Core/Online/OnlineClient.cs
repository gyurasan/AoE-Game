using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Core.Online;

public enum OnlineState
{
    Connecting,
    /// <summary>Angemeldet; <see cref="OnlineClient.Rooms"/> nennt die Spiele.</summary>
    Lobby,
    /// <summary>In einem Raum, dessen Spiel noch nicht läuft (<see cref="OnlineClient.Room"/>).</summary>
    Room,
    /// <summary>Wartet auf die Karte und den ersten Schnappschuss.</summary>
    Joining,
    /// <summary>Das Spiel läuft, als Mitspieler oder als Zuschauer (<see cref="MirrorWorld.IsPlayer"/>).</summary>
    Playing,
    /// <summary>Das Spiel ist zu Ende (<see cref="OnlineClient.Winner"/>).</summary>
    Over,
    /// <summary>Getrennt oder abgelehnt; <see cref="OnlineClient.Message"/> sagt, warum.</summary>
    Closed,
}

/// <summary>
/// Verbindung zu einem Server: spielt dort mit oder sieht zu. Ein Hintergrundfaden nimmt Nachrichten nur entgegen; gelesen werden sie im
/// Spielfaden (<see cref="Poll"/>, <see cref="Advance"/>), so fasst nur er die <see cref="World"/> an.
/// </summary>
public sealed class OnlineClient : IDisposable
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);

    private readonly ConcurrentQueue<byte[]> _inbox = new();
    private readonly Queue<byte[]> _game = new();   // Schnappschüsse und Ereignisse, die noch nicht dran sind
    private PlaybackClock _clock = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _receiving;
    private volatile WebSocketConnection _connection;
    private volatile string _failure;   // vom Hintergrundfaden
    private GameOver _over;
    private bool _wasRefused, _reported;

    public OnlineState State { get; private set; } = OnlineState.Connecting;

    /// <summary>Warum es nicht weitergeht oder ein Hinweis des Servers; sonst null.</summary>
    public string Message { get; private set; }

    public string Server { get; private set; } = "";
    public IReadOnlyList<RoomSummary> Rooms { get; private set; } = Array.Empty<RoomSummary>();
    public MirrorWorld World { get; private set; }

    /// <summary>Der eigene Raum, solange man in einem ist.</summary>
    public RoomView Room { get; private set; }

    /// <summary>Man selbst in <see cref="Room"/>.</summary>
    public Member Me => Room?.Members.FirstOrDefault(m => m.Name == Name);

    /// <summary>Worauf der gemeinsame Anfang noch wartet; null, solange der Server nichts gesagt hat.</summary>
    public Kickoff Kickoff { get; private set; }

    /// <summary>Ob die Spielzeit läuft. Vorher nimmt der Server keine Befehle an.</summary>
    public bool HasBegun => World is { } w && (!w.IsPlayer || w.Time > 0);

    /// <summary>Der eigene Name; der Server hängt eine Nummer an, wenn er schon vergeben ist.</summary>
    public string Name { get; private set; }

    public bool IsAdmin { get; }

    /// <summary>Der letzte Stand der Mitspieler, in der Reihenfolge ihrer Farben.</summary>
    public IReadOnlyList<PlayerInfo> Players { get; private set; } = Array.Empty<PlayerInfo>();

    /// <summary>Wer gewonnen hat, in den Nummern der <see cref="World"/>, sobald <see cref="OnlineState.Over"/> gilt; null: niemand.</summary>
    public int? Winner => _over?.Winner is { } w && World != null ? World.Local(w) : null;

    /// <summary>Spielsekunden, die das Bild hinter dem Server liegt.</summary>
    public double Lag => _clock.Latest - _clock.Now;

    /// <param name="adminPassword">Leer: als Spieler ohne Admin-Rechte.</param>
    public OnlineClient(Uri address, string name, string adminPassword = null)
    {
        Name = name;
        IsAdmin = !string.IsNullOrEmpty(adminPassword);
        _receiving = Task.Run(() => Receive(address, new Hello(Protocol.VERSION, name, AdminPassword: IsAdmin ? adminPassword : null)));
    }

    // ---- Hintergrundfaden ----

    private async Task Receive(Uri address, Hello hello)
    {
        try
        {
            using (var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token))
            {
                limit.CancelAfter(ConnectTimeout);
                _connection = await WebSocketConnection.ConnectAsync(address, limit.Token);
            }
            _connection.Send(Json.Write(MessageType.Hello, hello));
            while (await _connection.ReceiveAsync(_stop.Token) is { } message)
            {
                // Gleich zurück, sonst misst der Server unsere Ladezeiten
                if (message[0] == (byte)MessageType.Ping)
                {
                    message[0] = (byte)MessageType.Pong;
                    _connection.Send(message);
                }
                else
                    _inbox.Enqueue(message);
            }
            _failure = Lang.N("Die Verbindung zum Server ist abgebrochen");
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or IOException or SocketException or HttpRequestException)
        {
            _failure = Lang.N("Der Server ist nicht erreichbar");
        }
        catch (ProtocolException)
        {
            _failure = Lang.N("Der Server schickt etwas Unlesbares");
        }
        finally
        {
            if (_connection is { } c)
                await c.DisposeAsync();
        }
    }

    // ---- Spielfaden ----

    /// <summary>Sieht einem laufenden Spiel zu.</summary>
    public void Watch(int room)
    {
        if (State != OnlineState.Lobby)
            return;
        Message = null;
        State = OnlineState.Joining;
        _connection.Send(Json.Write(MessageType.JoinRoom, new JoinRoom(room, Spectator: true)));
    }

    /// <summary>Legt ein Spiel an; man sitzt dann auf seinem ersten offenen Platz und ist Gastgeber.</summary>
    public void Create(RoomSettings settings)
    {
        if (State != OnlineState.Lobby)
            return;
        Message = null;
        _connection.Send(Json.Write(MessageType.CreateRoom, new CreateRoom(settings)));
    }

    /// <summary>Setzt sich in einen offenen Raum, auf den ersten freien Platz.</summary>
    public void Join(int room)
    {
        if (State != OnlineState.Lobby)
            return;
        Message = null;
        _connection.Send(Json.Write(MessageType.JoinRoom, new JoinRoom(room)));
    }

    /// <summary>Zurück in die Lobby, solange das Spiel nicht läuft.</summary>
    public void Leave()
    {
        if (State == OnlineState.Room)
            _connection.Send(Json.Write(MessageType.LeaveRoom, new LeaveRoom()));
    }

    /// <summary>Meldet sich im Raum bereit oder nimmt es zurück.</summary>
    public void SetReady(bool ready)
    {
        if (State == OnlineState.Room)
            _connection.Send(Json.Write(MessageType.Ready, new Ready(ready)));
    }

    /// <summary>Ändert als Gastgeber den Raum.</summary>
    public void Update(RoomSettings settings)
    {
        if (State == OnlineState.Room)
            _connection.Send(Json.Write(MessageType.UpdateRoom, new UpdateRoom(settings)));
    }

    /// <summary>Sagt dem Server einmal, dass die Karte zu sehen ist: Er fängt erst an, wenn alle so weit sind.</summary>
    public void ReportLoaded()
    {
        if (_reported || State == OnlineState.Closed || World is not { IsPlayer: true })
            return;
        _reported = true;
        _connection.Send(Json.Write(MessageType.Loaded, new Loaded()));
    }

    /// <summary>Startet als Gastgeber das Spiel des eigenen Raums.</summary>
    public void Start()
    {
        if (State == OnlineState.Room)
            _connection.Send(Json.Write(MessageType.StartGame, new StartGame()));
    }

    /// <summary>Schickt einen Befehl des eigenen Volks; was er bewirkt, zeigt einer der nächsten Schnappschüsse.</summary>
    public void Send(Command command)
    {
        if (State == OnlineState.Playing && World.IsPlayer && HasBegun)
            _connection.Send(CommandCodec.Write(command));
    }

    /// <summary>Beendet das gezeigte Spiel für alle. Danach kommt vom Server <see cref="OnlineState.Over"/> ohne Sieger.</summary>
    public void EndGame()
    {
        if (State == OnlineState.Playing)
            _connection.Send(Json.Write(MessageType.EndGame, new EndGame()));
    }

    /// <summary>Verarbeitet, was angekommen ist; einmal je Bild. <see cref="Advance"/> tut es mit.</summary>
    public void Poll()
    {
        if (State == OnlineState.Closed)
            return;
        // Vor dem Lesen gemerkt: Was der Server vor dem Trennen noch schickte, zählt zuerst
        string failure = _failure;
        try
        {
            while (_inbox.TryDequeue(out var message))
                Handle(message);
            if (State == OnlineState.Joining && World != null)
                Play();
        }
        catch (ProtocolException ex)
        {
            Console.WriteLine($"[Netz] {ex.Message}");
            Close(Lang.T("Der Server schickt etwas Unlesbares"));
            return;
        }
        if (failure != null && !_wasRefused && State != OnlineState.Over && _over == null)
            Close(Lang.T(failure));
    }

    /// <summary>Lässt die <see cref="World"/> um <paramref name="dt"/> Sekunden weiterlaufen.</summary>
    public void Advance(float dt)
    {
        Poll();
        if (World is not { IsFilled: true } || State == OnlineState.Closed)
            return;
        _clock.Advance(dt);
        try
        {
            Play();
        }
        catch (ProtocolException ex)
        {
            Console.WriteLine($"[Netz] {ex.Message}");
            Close(Lang.T("Der Server schickt etwas Unlesbares"));
            return;
        }
        World.Move(_clock.Now, dt);
        // Erst zeigen, was vor dem Ende noch geschah
        if (_over != null && State == OnlineState.Playing && _game.Count == 0 && _clock.Now >= _clock.Latest - 0.05)
            State = OnlineState.Over;
    }

    /// <summary>Wendet an, was zur gezeigten Spielzeit schon galt: den Schnappschuss, auf den die Bewegung gerade zuläuft.</summary>
    private void Play()
    {
        while (_game.TryPeek(out var message))
        {
            if (message[0] == (byte)MessageType.Snapshot)
            {
                if (World.IsFilled && _clock.Now < World.Time)
                    return;
                World.Apply(message);
                if (State == OnlineState.Joining)
                    State = OnlineState.Playing;
            }
            else
                World.Apply(NetEvent.Decode(message));
            _game.Dequeue();
        }
    }

    private void Handle(byte[] message)
    {
        switch ((MessageType)message[0])
        {
            case MessageType.Welcome:
                var welcome = Json.Read<Welcome>(message);
                (Server, Name) = (welcome.Server, welcome.Name);
                State = OnlineState.Lobby;
                break;
            case MessageType.Rooms:
                Rooms = Json.Read<RoomList>(message).Rooms;
                break;
            case MessageType.Refused:
                _wasRefused = true;
                Close(Lang.T(Json.Read<Refused>(message).Reason));
                break;
            case MessageType.Notice:
                Message = Lang.T(Json.Read<Notice>(message).Text);
                if (State == OnlineState.Joining && World == null)
                    State = OnlineState.Lobby;   // der Server hat uns nicht hineingelassen
                break;
            case MessageType.Room:
                Room = Json.Read<CurrentRoom>(message).Room;
                if (Room == null)
                {
                    if (State is OnlineState.Joining or OnlineState.Playing && _over == null)
                        Close(Lang.T("Das Spiel ist nicht mehr da"));
                    else if (State == OnlineState.Room)
                        State = OnlineState.Lobby;
                }
                else if (World == null)
                {
                    State = Room.State == RoomState.Open ? OnlineState.Room : OnlineState.Joining;
                    Message = null;   // der Hinweis galt dem vorigen Stand des Raums
                }
                break;
            case MessageType.GameStart when World == null:
                World = new MirrorWorld(GameStart.Decode(message));
                if (World.IsPlayer)
                    _clock = PlaybackClock.ForPlayer();   // Befehle sollen schnell zu sehen sein
                break;
            case MessageType.GameStart:
                throw new ProtocolException("zweiter Spielstart");
            case MessageType.Snapshot when World != null:
                _clock.Receive(SnapshotDecoder.TimeOf(message));
                _game.Enqueue(message);
                break;
            // Vorräte und Warteschlangen bewegen sich nicht, sie müssen auf kein Bild warten
            case MessageType.PrivateState when World != null:
                World.ApplyPrivate(message);
                break;
            case MessageType.Events when World != null:
                _game.Enqueue(message);
                break;
            case MessageType.Players when World != null:
                var list = Json.Read<PlayerList>(message);
                Players = list.Players.OrderBy(p => p.Owner).ToList();
                World.Apply(list);
                break;
            case MessageType.Kickoff:
                Kickoff = Json.Read<Kickoff>(message);
                break;
            case MessageType.GameOver:
                _over = Json.Read<GameOver>(message);
                break;
        }
    }

    private void Close(string reason)
    {
        Message = reason;
        State = OnlineState.Closed;
        _stop.Cancel();
    }

    /// <summary>Verlässt den Server. Wer noch mitspielt, gibt damit auf - ohne Abschied wartete der Server auf ihn.</summary>
    public void Dispose()
    {
        bool connected = State is not (OnlineState.Closed or OnlineState.Connecting);
        State = OnlineState.Closed;
        if (!connected || _connection is not { } c)
        {
            _stop.Cancel();
            return;
        }
        if (Room != null)
            c.Send(Json.Write(MessageType.LeaveRoom, new LeaveRoom()));
        // Erst verschicken, dann trennen: Ein abgebrochenes Lesen risse die Verbindung sofort ab
        _ = c.CloseAsync().ContinueWith(_ => _stop.Cancel(), TaskScheduler.Default);
    }
}
