using System.Net.WebSockets;
using System.Threading.Channels;

namespace AgeOfEvolutions.Net;

/// <summary>Eine Verbindung, die ganze Nachrichten zuverlässig und der Reihe nach überträgt. Spiel und Server kennen nur sie;
/// die Technik dahinter (WebSocket) lässt sich austauschen.</summary>
public interface IConnection
{
    /// <summary>Reiht eine Nachricht ein und kehrt sofort zurück. Nach dem Trennen ohne Wirkung.</summary>
    void Send(byte[] message);

    /// <summary>So viele Bytes warten noch aufs Verschicken: Daran erkennt der Server einen langsamen Client.</summary>
    int PendingBytes { get; }

    bool IsOpen { get; }

    /// <summary>Die nächste Nachricht, oder null: Die Verbindung ist zu.</summary>
    Task<byte[]?> ReceiveAsync(CancellationToken cancel);

    /// <summary>Verschickt noch, was wartet, und trennt dann.</summary>
    Task CloseAsync();
}

/// <summary><see cref="IConnection"/> über einen WebSocket mit binären Nachrichten, für beide Seiten.</summary>
public sealed class WebSocketConnection : IConnection, IAsyncDisposable
{
    /// <summary>Staut sich mehr, liest die Gegenseite nicht mehr: trennen.</summary>
    public const int MAX_PENDING = 8 * 1024 * 1024;

    /// <summary>So oft fragt jede Seite nach, ob die andere noch da ist, und so lange wartet sie auf die Antwort.</summary>
    public static readonly TimeSpan KeepAliveInterval = TimeSpan.FromSeconds(5), KeepAliveTimeout = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(3);

    private readonly WebSocket _socket;
    private readonly int _maxMessage;
    private readonly Channel<byte[]> _out = Channel.CreateUnbounded<byte[]>(new() { SingleReader = true });
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _sender;
    private readonly byte[] _buffer = new byte[16 * 1024];
    private int _pending;
    private Task _reading = Task.CompletedTask;

    public WebSocketConnection(WebSocket socket, int maxMessage)
    {
        _socket = socket;
        _maxMessage = maxMessage;
        _sender = Task.Run(SendLoop);
    }

    /// <param name="ticket">Der Anmeldeschein für den Eingang im Internet; null im Heimnetz.</param>
    public static async Task<WebSocketConnection> ConnectAsync(Uri address, CancellationToken cancel, string? ticket = null)
    {
        var socket = new ClientWebSocket();
        if (ticket != null)
            socket.Options.SetRequestHeader("Authorization", "Bearer " + ticket);
        socket.Options.KeepAliveInterval = KeepAliveInterval;
        socket.Options.KeepAliveTimeout = KeepAliveTimeout;
        try
        {
            await socket.ConnectAsync(address, cancel);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
        return new WebSocketConnection(socket, Protocol.MAX_SERVER_MESSAGE);
    }

    public int PendingBytes => Volatile.Read(ref _pending);

    public bool IsOpen => !_stop.IsCancellationRequested && _socket.State == WebSocketState.Open;

    public void Send(byte[] message)
    {
        if (!IsOpen)
            return;
        if (Interlocked.Add(ref _pending, message.Length) > MAX_PENDING)
        {
            Abort();
            return;
        }
        if (!_out.Writer.TryWrite(message))
            Interlocked.Add(ref _pending, -message.Length);
    }

    private async Task SendLoop()
    {
        try
        {
            await foreach (var message in _out.Reader.ReadAllAsync(_stop.Token))
            {
                await _socket.SendAsync(message, WebSocketMessageType.Binary, true, _stop.Token);
                Interlocked.Add(ref _pending, -message.Length);
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or IOException or ObjectDisposedException or InvalidOperationException)
        {
            Abort();
        }
    }

    public Task<byte[]?> ReceiveAsync(CancellationToken cancel)
    {
        var next = ReadAsync(cancel);
        _reading = next;
        return next;
    }

    private async Task<byte[]?> ReadAsync(CancellationToken cancel)
    {
        using var both = CancellationTokenSource.CreateLinkedTokenSource(cancel, _stop.Token);
        var message = new MemoryStream();
        try
        {
            while (true)
            {
                var part = await _socket.ReceiveAsync(new ArraySegment<byte>(_buffer), both.Token);
                if (part.MessageType == WebSocketMessageType.Close)
                    return null;
                if (part.MessageType != WebSocketMessageType.Binary)
                    throw new ProtocolException("nur binäre Nachrichten");
                if (message.Length + part.Count > _maxMessage)
                    throw new ProtocolException($"Nachricht größer als {_maxMessage} Bytes");
                message.Write(_buffer, 0, part.Count);
                if (!part.EndOfMessage)
                    continue;
                if (message.Length == 0)
                    throw new ProtocolException("leere Nachricht");
                return message.ToArray();
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or IOException or ObjectDisposedException or InvalidOperationException)
        {
            return null;
        }
    }

    private void Abort()
    {
        _out.Writer.TryComplete();
        _stop.Cancel();
        _socket.Abort();
    }

    public async Task CloseAsync()
    {
        _out.Writer.TryComplete();
        await Task.WhenAny(_sender, Task.Delay(CloseTimeout));
        try
        {
            using var limit = new CancellationTokenSource(CloseTimeout);
            if (_socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
                await _socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, limit.Token);
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or IOException or ObjectDisposedException or InvalidOperationException)
        {
            // die Gegenseite ist schon weg
        }
        // Wer hier noch liest, würde abgebrochen, und das kappt die Leitung hart: Die letzte Nachricht käme nicht mehr an. Darum erst
        // auf den Abschied der Gegenseite warten
        await Task.WhenAny(_reading, Task.Delay(CloseTimeout));
        _stop.Cancel();
    }

    public async ValueTask DisposeAsync()
    {
        await CloseAsync();
        _socket.Dispose();
    }
}
