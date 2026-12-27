using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Net;

/// <summary>
/// Hält auf einem Server dauerhaft KI-Spiele am Laufen, denen der Admin zusehen kann: je Spiel ein stiller Zuschauer.
/// Gewinnt eine KI, beginnt das Spiel neu; beendet es der Admin, bleibt es aus, bis dieses Programm neu startet.
/// Ist der Server weg, versucht es der Zuschauer weiter.
/// </summary>
static class Demo
{
    private static readonly TimeSpan NachSpiel = TimeSpan.FromSeconds(75), NachFehler = TimeSpan.FromSeconds(10);   // beendete Räume stehen noch eine Minute

    /// <param name="Stufen">Die Stufe jeder KI, so viele wie KIs.</param>
    /// <param name="Minuten">Höchstdauer in Minuten; 0: bis zum Sieg.</param>
    private sealed record Spiel(string Name, MapStyle Land, MapSize Karte, int[] Stufen, int Minuten);

    /// <param name="liste">Spiele mit Komma getrennt, je „land:karte:anzahl:stufe“, z. B. „europa:world:8:2“. Verschiedene Stufen
    /// mit Plus, je KI eine: „europa:standard:2:2+1“. Dahinter wahlweise die Höchstdauer in Minuten: „europa:standard:2:1+0:180“.</param>
    public static async Task Laufen(Uri server, string? passwort, string liste)
    {
        var spiele = liste.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(Lies).ToArray();
        Console.WriteLine($"{spiele.Length} Spiele auf {server}");
        await Task.WhenAll(spiele.Select((s, i) => Halte(server, passwort, s, TimeSpan.FromSeconds(3 * i))));
        Console.WriteLine("Der Admin hat alle Spiele beendet");
        await Task.Delay(Timeout.Infinite);   // sonst startete der Swarm sie gleich wieder
    }

    private static Spiel Lies(string text, int nummer)
    {
        string[] t = text.Split(':');
        int minuten = 0;
        if (t.Length is not (4 or 5) || !Enum.TryParse<MapStyle>(t[0], true, out var land) || !int.TryParse(t[2], out int kis) || kis is < 2 or > 8
            || (t.Length == 5 && (!int.TryParse(t[4], out minuten) || minuten < 1)))
            throw Falsch(text);
        var stufen = t[3].Split('+').Select(s => int.TryParse(s, out int stufe) && stufe is >= 0 and <= 2 ? stufe : throw Falsch(text)).ToArray();
        if (stufen.Length == 1)
            stufen = Enumerable.Repeat(stufen[0], kis).ToArray();
        if (stufen.Length != kis)
            throw Falsch(text);
        return new Spiel($"KI-Spiel {nummer + 1}", land, Karte(t[1]), stufen, minuten);
    }

    private static ArgumentException Falsch(string text)
        => new($"„{text}“ ist kein Spiel: land:karte:anzahl(2-8):stufe(0-2, je KI eine mit + oder eine für alle)[:minuten]");

    public static MapSize Karte(string name) => name switch { "standard" => MapSize.Standard, "kontinent" => MapSize.Continent, _ => MapSize.World };

    private static async Task Halte(Uri server, string? passwort, Spiel spiel, TimeSpan versatz)
    {
        await Task.Delay(versatz);
        while (true)
        {
            var pause = NachFehler;
            try
            {
                if (await Spiele(server, passwort, spiel) is not { } ende)
                    Console.WriteLine($"{spiel.Name}: Verbindung zu Ende, neuer Versuch");
                else if (ende.Winner == null)
                {
                    Console.WriteLine($"{spiel.Name}: vom Admin beendet");
                    return;
                }
                else
                {
                    Console.WriteLine($"{spiel.Name}: {ende.WinnerName} hat gewonnen, es beginnt neu");
                    pause = NachSpiel;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{spiel.Name}: {ex.Message}");
            }
            await Task.Delay(pause);
        }
    }

    /// <summary>Ein Spiel vom Anlegen bis zum Ende; null, wenn die Verbindung vorher abreißt.</summary>
    private static async Task<GameOver?> Spiele(Uri server, string? passwort, Spiel spiel)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var c = await WebSocketConnection.ConnectAsync(server, frist.Token);
        c.Send(Json.Write(MessageType.Hello, new Hello(Protocol.VERSION, spiel.Name, passwort)));
        var plaetze = Enumerable.Range(0, 8).Select(i => i < spiel.Stufen.Length ? new Slot(SlotKind.Ai, spiel.Stufen[i]) : new Slot(SlotKind.Closed)).ToArray();
        c.Send(Json.Write(MessageType.CreateRoom, new CreateRoom(new RoomSettings(spiel.Name, (int)spiel.Karte, (int)spiel.Land, 1, 200, 20, 100, 100, 100, plaetze))));
        bool gestartet = false;
        using var dauer = new CancellationTokenSource();
        if (spiel.Minuten > 0)
            dauer.CancelAfter(TimeSpan.FromMinutes(spiel.Minuten));
        while (await c.ReceiveAsync(dauer.Token) is { } m)
            switch ((MessageType)m[0])
            {
                case MessageType.Ping:
                    m[0] = (byte)MessageType.Pong;
                    c.Send(m);
                    break;
                case MessageType.Room when !gestartet && Json.Read<CurrentRoom>(m).Room is { } raum:
                    gestartet = true;
                    c.Send(Json.Write(MessageType.StartGame, new StartGame()));
                    Console.WriteLine($"{spiel.Name}: Raum {raum.Id}, {spiel.Land} {spiel.Karte}, Stufen {string.Join(" gegen ", spiel.Stufen.Select(s => ((string[])["Defense", "Normal", "Sparta"])[s]))}");
                    break;
                case MessageType.Notice when !gestartet:
                    throw new InvalidOperationException(Json.Read<Notice>(m).Text);
                case MessageType.Refused:
                    throw new InvalidOperationException(Json.Read<Refused>(m).Reason);
                case MessageType.GameOver:
                    return Json.Read<GameOver>(m);
            }
        if (dauer.IsCancellationRequested)
            throw new TimeoutException($"nach {spiel.Minuten} min ohne Sieger beendet, es beginnt neu");
        return null;
    }
}
