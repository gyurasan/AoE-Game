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
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Core.Online;

public enum SpectatorState
{
    Connecting,
    /// <summary>Angemeldet; <see cref="SpectatorClient.Rooms"/> nennt die Spiele.</summary>
    Lobby,
    /// <summary>Wartet auf die Karte und den ersten Schnappschuss.</summary>
    Joining,
    Watching,
    /// <summary>Das Spiel ist zu Ende (<see cref="SpectatorClient.Winner"/>).</summary>
    Over,
    /// <summary>Getrennt oder abgelehnt; <see cref="SpectatorClient.Message"/> sagt, warum.</summary>
    Closed,
}

/// <summary>
/// Der Admin sieht einem Spiel des Servers zu. Ein Hintergrundfaden nimmt Nachrichten nur entgegen; gelesen werden sie im
/// Spielfaden (<see cref="Poll"/>, <see cref="Advance"/>), so fasst nur er die <see cref="World"/> an.
/// </summary>
public sealed class SpectatorClient : IDisposable
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);

    private readonly ConcurrentQueue<byte[]> _inbox = new();
    private readonly Queue<byte[]> _game = new();   // Schnappschüsse und Ereignisse, die noch nicht dran sind
    private readonly PlaybackClock _clock = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _receiving;
    private volatile WebSocketConnection _connection;
    private volatile string _failure;   // vom Hintergrundfaden
    private GameOver _over;
    private bool _wasRefused;

    public SpectatorState State { get; private set; } = SpectatorState.Connecting;

    /// <summary>Warum es nicht weitergeht oder ein Hinweis des Servers; sonst null.</summary>
    public string Message { get; private set; }

    public string Server { get; private set; } = "";
    public IReadOnlyList<RoomSummary> Rooms { get; private set; } = Array.Empty<RoomSummary>();
    public MirrorWorld World { get; private set; }

    /// <summary>Der letzte Stand der Mitspieler, in der Reihenfolge ihrer Farben.</summary>
    public IReadOnlyList<PlayerInfo> Players { get; private set; } = Array.Empty<PlayerInfo>();

    /// <summary>Wer gewonnen hat, sobald <see cref="SpectatorState.Over"/> gilt; null: niemand.</summary>
    public int? Winner => _over?.Winner;

    /// <summary>Spielsekunden, die das Bild hinter dem Server liegt.</summary>
    public double Lag => _clock.Latest - _clock.Now;

    public SpectatorClient(Uri address, string name, string adminPassword)
        => _receiving = Task.Run(() => Receive(address, new Hello(Protocol.VERSION, name, AdminPassword: adminPassword)));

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

    public void Join(int room)
    {
        if (State != SpectatorState.Lobby)
            return;
        Message = null;
        State = SpectatorState.Joining;
        _connection.Send(Json.Write(MessageType.JoinRoom, new JoinRoom(room, Spectator: true)));
    }

    /// <summary>Verarbeitet, was angekommen ist; einmal je Bild. <see cref="Advance"/> tut es mit.</summary>
    public void Poll()
    {
        if (State == SpectatorState.Closed)
            return;
        // Vor dem Lesen gemerkt: Was der Server vor dem Trennen noch schickte, zählt zuerst
        string failure = _failure;
        try
        {
            while (_inbox.TryDequeue(out var message))
                Handle(message);
            if (State == SpectatorState.Joining && World != null)
                Play();
        }
        catch (ProtocolException ex)
        {
            Console.WriteLine($"[Netz] {ex.Message}");
            Close(Lang.T("Der Server schickt etwas Unlesbares"));
            return;
        }
        if (failure != null && !_wasRefused && State != SpectatorState.Over && _over == null)
            Close(Lang.T(failure));
    }

    /// <summary>Lässt die <see cref="World"/> um <paramref name="dt"/> Sekunden weiterlaufen.</summary>
    public void Advance(float dt)
    {
        Poll();
        if (World is not { IsFilled: true } || State == SpectatorState.Closed)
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
        if (_over != null && State == SpectatorState.Watching && _game.Count == 0 && _clock.Now >= _clock.Latest - 0.05)
            State = SpectatorState.Over;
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
                if (State == SpectatorState.Joining)
                    State = SpectatorState.Watching;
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
                Server = Json.Read<Welcome>(message).Server;
                State = SpectatorState.Lobby;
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
                if (State == SpectatorState.Joining && World == null)
                    State = SpectatorState.Lobby;   // der Server hat uns nicht hineingelassen
                break;
            case MessageType.Room when Json.Read<CurrentRoom>(message).Room == null && State is SpectatorState.Joining or SpectatorState.Watching && _over == null:
                Close(Lang.T("Das Spiel ist nicht mehr da"));
                break;
            case MessageType.GameStart when World == null:
                World = new MirrorWorld(GameStart.Decode(message));
                break;
            case MessageType.GameStart:
                throw new ProtocolException("zweiter Spielstart");
            case MessageType.Snapshot when World != null:
                _clock.Receive(SnapshotDecoder.TimeOf(message));
                _game.Enqueue(message);
                break;
            case MessageType.Events when World != null:
                _game.Enqueue(message);
                break;
            case MessageType.Players when World != null:
                var list = Json.Read<PlayerList>(message);
                Players = list.Players.OrderBy(p => p.Owner).ToList();
                World.Apply(list);
                break;
            case MessageType.GameOver:
                _over = Json.Read<GameOver>(message);
                break;
        }
    }

    private void Close(string reason)
    {
        Message = reason;
        State = SpectatorState.Closed;
        _stop.Cancel();
    }

    public void Dispose()
    {
        State = SpectatorState.Closed;
        _stop.Cancel();
    }
}
