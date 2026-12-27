namespace AgeOfEvolutions.Net;

/// <summary>Was ein Spielserver dem Eingang im Internet meldet. <paramref name="Load"/>: Anteil seiner Zeit, den die laufenden Spiele
/// brauchen, 1 = ausgelastet.</summary>
public sealed record ServerView(RoomSummary[] Rooms, int MaxRooms, double Load);

/// <summary>Ein Spiel in der gemeinsamen Lobby. <paramref name="Server"/> gehört in die Adresse, z. B. <c>/s1/ws</c>.</summary>
public sealed record SharedRoom(string Server, RoomSummary Room);

/// <summary>Die Spiele aller Spielserver. <paramref name="Best"/>: Hier legt man ein neues Spiel an, null = alle sind voll.
/// <paramref name="Down"/>: Server, die gerade nicht antworten.</summary>
public sealed record SharedLobby(SharedRoom[] Rooms, string? Best, string[] Down);