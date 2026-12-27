using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Server;

/// <summary>Bringt Leute und Spiele zusammen. Eigene Schnittstelle, damit sie später als eigener Dienst mehrere Container
/// bedienen kann.</summary>
public interface ILobby
{
    /// <summary>Bedient eine neue Verbindung, bis sie endet. Wirft nicht: Ein fehlerhafter Client trennt nur sich selbst.</summary>
    /// <param name="account">Das geprüfte Konto vom Eingang im Internet; es bestimmt dann den Namen.</param>
    Task ServeAsync(IConnection connection, CancellationToken cancel, string? account = null);

    /// <summary>Trennt alle Verbindungen eines gesperrten oder gelöschten Kontos und sagt, wie viele es waren.</summary>
    int Kick(string account);

    ServerStatus Status();

    /// <summary>Spiele und Auslastung für die gemeinsame Lobby am Eingang im Internet.</summary>
    ServerView View();

    /// <summary>Alles über ein laufendes Spiel, ohne Nebel; null, wenn es das Spiel nicht (mehr) gibt. Nur für den Admin.</summary>
    Task<GameOverview?> OverviewAsync(int room);

    /// <summary>Der Boden eines laufenden Spiels; ändert sich selten. Nur für den Admin.</summary>
    Task<TerrainOverview?> TerrainAsync(int room);

    /// <summary>Verlauf und Chronik seit dem Start. Nur für den Admin.</summary>
    Task<HistoryView?> HistoryAsync(int room);

    /// <summary>Beendet ein Spiel ohne Sieger, einen noch offenen Raum schließt es. false: Es läuft nicht (mehr). Nur für den Admin.</summary>
    bool EndGame(int room);
}

public sealed record PlayerStatus(int Owner, string Name, string Colour, int? AiLevel, bool Connected, int PingMs, string? Age, int? Population, bool Defeated);
public sealed record RoomStatus(int Id, string Name, RoomState State, string Map, string Size, double? GameSeconds, double? TickMsAverage,
                                double? TickMsP95, double? TickMsMax, int Spectators, PlayerStatus[] Players);
public sealed record ServerStatus(string Server, string Version, int Protocol, double UptimeSeconds, int Connections, int MaxRooms, RoomStatus[] Rooms);
