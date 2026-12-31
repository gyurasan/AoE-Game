using System.Text.Json;

namespace AgeOfEvolutions.Net;

public enum SlotKind { Closed, Open, Ai }

/// <summary>Ein Platz im Raum. <paramref name="Level"/>: Stufe der KI (0 Defense, 1 Normal, 2 This is Sparta).
/// <paramref name="Team"/>: 1 bis <see cref="Protocol.MAX_TEAMS"/>, wer dieselbe Nummer hat, ist verbündet; 0: ohne Team, allein gegen alle.</summary>
public sealed record Slot(SlotKind Kind, int Level = 1, int Team = 0);

/// <summary>Die Einstellungen eines Raums. Karte, Land und Startkapital sind die Zahlenwerte der Aufzählungen des Spiels,
/// Tempos in Prozent.</summary>
public sealed record RoomSettings(string Name, int MapSize, int MapStyle, int Capital, int PopulationCap, int YearMinutes,
                                  int UnitSpeed, int GatherSpeed, int ProductionSpeed, Slot[] Slots);

// Client → Server
/// <summary>Die erste Nachricht. <paramref name="Key"/>: Rückkehr-Schlüssel aus einem früheren <see cref="Welcome"/>.
/// <paramref name="AdminPassword"/>: Wer es kennt, darf bei jedem Spiel zusehen und braucht das Passwort der Spieler nicht.
/// <paramref name="Resume"/>: Dasselbe laufende Spiel kommt zurück und löst seine alte Verbindung ab, auch wenn der Server sie noch für offen hält.</summary>
public sealed record Hello(int Protocol, string Name, string? Password = null, string? Key = null, string? AdminPassword = null, bool Resume = false);
public sealed record CreateRoom(RoomSettings Settings);
/// <summary><paramref name="Slot"/>: gewünschter Platz, null = der erste freie. Als Zuschauer ohne Platz.</summary>
public sealed record JoinRoom(int Room, bool Spectator = false, int? Slot = null);
public sealed record LeaveRoom;
public sealed record UpdateRoom(RoomSettings Settings);
public sealed record Ready(bool IsReady);
public sealed record StartGame;
/// <summary>Beendet das Spiel, dem der Absender zusieht, für alle. Nur der Admin.</summary>
public sealed record EndGame;
/// <summary>Die KI spielt den eigenen Platz weiter, null = wieder selbst. Nur, wenn der Server es erlaubt (Tests).</summary>
public sealed record Autopilot(int? Level);
/// <summary>Der Rechner des Absenders zeigt die Karte, das Spiel darf beginnen.</summary>
public sealed record Loaded;
/// <summary>Eine Textnachricht an das eigene Team im laufenden Spiel.</summary>
public sealed record Chat(string Text);

// Server → Client
/// <summary><paramref name="Key"/>: Damit kommt man nach einem Abbruch auf den eigenen Platz zurück.</summary>
public sealed record Welcome(string Server, string Version, string Name, string Key);
/// <summary>Die Verbindung wird getrennt, mit einem Satz für den Spieler.</summary>
public sealed record Refused(string Reason);
public enum RoomState { Open, Running, Ended }
public sealed record RoomSummary(int Id, string Name, RoomState State, int MapSize, int MapStyle, int Taken, int Seats, int Spectators);
public sealed record RoomList(RoomSummary[] Rooms);
public sealed record Member(string Name, int? Slot, bool IsReady, bool IsHost, bool Connected, int PingMs);
/// <summary>Der Raum, in dem man ist, oder null: man steht in der Lobby.</summary>
public sealed record RoomView(int Id, RoomState State, RoomSettings Settings, Member[] Members);
public sealed record CurrentRoom(RoomView? Room);
/// <summary>Ein Hinweis, z. B. warum etwas nicht ging.</summary>
public sealed record Notice(string Text);
/// <summary>Wer mitspielt. Alles ab <paramref name="Age"/> bekommen nur Zuschauer. Mitspieler erfahren von den anderen das Zeitalter und die
/// Forschungen, die man Soldaten ansieht, sonst zeigten Gebäude und Soldaten falsche Bilder; der Rest ist für sie null.
/// <paramref name="Advance"/>: Fortschritt des Aufstiegs ins nächste Zeitalter in Prozent, null = keiner läuft.
/// <paramref name="Techs"/>: die fertigen Forschungen, an ihnen hängt das Aussehen der Soldaten.
/// <paramref name="Deputy"/>: Eine KI vertritt diesen Menschen, bis er wieder da ist.</summary>
public sealed record PlayerInfo(int Owner, string Name, int? AiLevel, bool Defeated, bool Connected, int PingMs,
                                int? Age = null, int? Population = null, int[]? Resources = null, int? Advance = null, int[]? Techs = null,
                                bool Deputy = false);
public sealed record PlayerList(PlayerInfo[] Players);
/// <summary><paramref name="Winner"/>: einer aus dem Team, das gewonnen hat. <paramref name="WinnerName"/>: alle Namen dieses Teams.</summary>
public sealed record GameOver(int? Winner, string? WinnerName);
/// <summary>Jemand aus dem eigenen Team schreibt; ohne <paramref name="Name"/> ist es ein Hinweis des Servers.</summary>
public sealed record ChatLine(int Owner, string Name, string Text);
/// <summary>Vor dem gemeinsamen Anfang, solange die Spielzeit steht. <paramref name="Missing"/>: wessen Rechner noch lädt, höchstens
/// <paramref name="SecondsLeft"/> wird gewartet. Fehlt niemand mehr, zählt <paramref name="Countdown"/> herunter.</summary>
public sealed record Kickoff(string[] Missing, int SecondsLeft, int Countdown);

/// <summary>Lobby-Nachrichten als Typ-Byte und JSON.</summary>
public static class Json
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        MaxDepth = 8,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    public static byte[] Write<T>(MessageType type, T message)
    {
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(message, Options);
        var data = new byte[json.Length + 1];
        data[0] = (byte)type;
        json.CopyTo(data, 1);
        return data;
    }

    /// <summary>Der Inhalt hinter dem Typ-Byte.</summary>
    public static T Read<T>(ReadOnlySpan<byte> message)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(message[1..], Options) ?? throw new ProtocolException($"{typeof(T).Name} ist leer");
        }
        catch (JsonException ex)
        {
            throw new ProtocolException($"{typeof(T).Name} ist nicht lesbar: {ex.Message}");
        }
    }
}
