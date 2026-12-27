using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Server;

/// <summary>Die Einstellungen des Servers aus Umgebungsvariablen.</summary>
public sealed record ServerOptions
{
    public string ServerName { get; init; } = "Age of Evolutions";
    public int HttpPort { get; init; } = Protocol.DEFAULT_PORT;
    public int MaxRooms { get; init; } = 4;

    /// <summary>Leer: jeder darf herein.</summary>
    public string Password { get; init; } = "";

    /// <summary>Für die Übersicht laufender Spiele auf der Weboberfläche. Leer: kein Admin.</summary>
    public string AdminPassword { get; init; } = "";

    /// <summary>Für Verbindungen vom Eingang im Internet, 0 = keiner. Er lässt nur herein, wer <see cref="GateSecret"/> mitbringt.</summary>
    public int GatePort { get; init; }

    public string GateSecret { get; init; } = "";

    /// <summary>Der Admin-Port des Anmeldedienstes, hinter dem Tunnel. Null: Die Admin-Seite zeigt keine Keys und Konten.</summary>
    public Uri? AccountsUrl { get; init; }

    /// <summary>Nur für Tests: Ein Spieler darf seinen Platz der KI überlassen und weiter zusehen.</summary>
    public bool AllowAutopilot { get; init; }

    /// <summary>So lange läuft ein Spiel weiter, dem niemand mehr zusieht.</summary>
    public TimeSpan AbandonedAfter { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>So lange bleibt ein beendetes Spiel noch stehen.</summary>
    public TimeSpan EndedRoomStays { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>So lange wartet ein neues Spiel, bis alle Rechner geladen haben. Danach vertritt eine KI, wer noch fehlt.</summary>
    public TimeSpan LoadLimit { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>So lange steht das Volk still, wenn jemand die Verbindung verliert. Danach vertritt ihn eine KI, bis er zurück ist.</summary>
    public TimeSpan DeputyAfter { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>So lange zählt es vor dem Anfang herunter, wenn mehrere Menschen mitspielen.</summary>
    public TimeSpan Countdown { get; init; } = TimeSpan.FromSeconds(3);

    public static ServerOptions FromEnvironment(Func<string, string?> get)
    {
        var defaults = new ServerOptions();
        int gatePort = Number(get, "GATE_PORT", 0, 0, 65535);
        string gateSecret = Secret(get, "GATE_SECRET");
        if (gatePort > 0 && gateSecret.Length < 32)
            throw new InvalidOperationException("Mit GATE_PORT muss GATE_SECRET mindestens 32 Zeichen haben");
        return new ServerOptions
        {
            ServerName = get("SERVER_NAME") is { Length: > 0 } name ? name : defaults.ServerName,
            HttpPort = Number(get, "HTTP_PORT", defaults.HttpPort, 1, 65535),
            MaxRooms = Number(get, "MAX_ROOMS", defaults.MaxRooms, 1, 100),
            Password = Secret(get, "SERVER_PASSWORD"),
            AdminPassword = Secret(get, "ADMIN_PASSWORD"),
            GatePort = gatePort,
            GateSecret = gateSecret,
            AccountsUrl = Uri.TryCreate(get("ACCOUNTS_URL"), UriKind.Absolute, out var url) && url.Scheme is "http" or "https" ? url : null,
            AllowAutopilot = get("ALLOW_AUTOPILOT") == "1",
        };
    }

    /// <summary>Ein Passwort, direkt oder als Docker-Secret: <paramref name="name"/>_FILE nennt dann die Datei.</summary>
    private static string Secret(Func<string, string?> get, string name)
        => get(name + "_FILE") is { Length: > 0 } file ? File.ReadAllText(file).Trim() : get(name) ?? "";

    private static int Number(Func<string, string?> get, string name, int fallback, int min, int max)
    {
        if (get(name) is not { Length: > 0 } text)
            return fallback;
        return int.TryParse(text, out int value) && value >= min && value <= max
            ? value
            : throw new InvalidOperationException($"{name} muss eine Zahl von {min} bis {max} sein, nicht „{text}“");
    }
}
