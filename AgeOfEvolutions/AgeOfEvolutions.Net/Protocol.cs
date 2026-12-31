namespace AgeOfEvolutions.Net;

/// <summary>Feste Werte des Protokolls. Eine Nachricht ist ein Byte <see cref="MessageType"/> und ihr Inhalt:
/// Lobby-Nachrichten als JSON (selten, gut lesbar), alles im laufenden Spiel binär.</summary>
public static class Protocol
{
    /// <summary>Fassung des Protokolls, unabhängig von der Spielversion. Bei jeder Änderung der Bytes erhöhen:
    /// Der Server lehnt andere Fassungen beim Verbinden ab.</summary>
    public const int VERSION = 4;

    public const int DEFAULT_PORT = 8090;
    public const string PATH = "/ws";

    /// <summary>Größer darf eine Nachricht eines Clients nicht sein (ein Befehl für 1000 Einheiten passt).</summary>
    public const int MAX_CLIENT_MESSAGE = 16 * 1024;

    /// <summary>Größer darf eine Nachricht des Servers nicht sein (die Karte beim Spielstart ist die größte).</summary>
    public const int MAX_SERVER_MESSAGE = 4 * 1024 * 1024;

    public const int MAX_NAME = 24;

    /// <summary>So viele Teams gibt es höchstens, und so lang ist eine Textnachricht.</summary>
    public const int MAX_TEAMS = 4, MAX_CHAT = 120;

    /// <summary>Für Konten am Eingang im Internet.</summary>
    public const int MIN_NAME = 3, MIN_PASSWORD = 10, MAX_PASSWORD = 128;

    /// <summary>Damit weist sich eine Verbindung vom Eingang im Internet beim Spielserver aus. Der Name des Kontos ist prozentkodiert.</summary>
    public const string USER_HEADER = "X-Aoe-User", SECRET_HEADER = "X-Aoe-Secret";
}

/// <summary>Die Art einer Nachricht. Die Zahlen gehören zum Protokoll.</summary>
public enum MessageType : byte
{
    // Client → Server, JSON
    Hello = 1, CreateRoom = 2, JoinRoom = 3, LeaveRoom = 4, UpdateRoom = 5, Ready = 6, StartGame = 7, Autopilot = 8, EndGame = 9, Loaded = 10, Chat = 11,
    // Client → Server, binär
    Command = 20, Pong = 21,

    // Server → Client, JSON
    Welcome = 64, Refused = 65, Rooms = 66, Room = 67, Notice = 68, Players = 69, GameOver = 70, Kickoff = 71, ChatLine = 72,
    // Server → Client, binär
    GameStart = 90, Snapshot = 91, PrivateState = 92, Events = 93, Ping = 94,
}

/// <summary>Eine Nachricht hält sich nicht an das Protokoll. Wer sie geschickt hat, wird getrennt.</summary>
public sealed class ProtocolException(string message) : Exception(message);
