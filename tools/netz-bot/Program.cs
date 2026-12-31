// netz-bot: Test-Clients für den Spielserver. Verbinden sich übers echte Protokoll, legen ein Spiel an, spielen es und messen.
//
//   dotnet run --project tools/netz-bot -- [adresse URL] [spieler N] [minuten M] [land europa|egypten|wiking]
//                                          [karte standard|kontinent|world] [stufe 0..2] [passwort P]
//
//   dotnet run --project tools/netz-bot -- [adresse URL] demo land:karte:anzahl:stufe,...   startet KI-Spiele, jedes läuft einmal (Demo.cs)
//
//   teams     ja: die Clients spielen zusammen gegen alle KIs, sonst jeder gegen jeden
//   adresse   Vorgabe http://localhost:8090
//   eingang   die Adresse des Spielservers hinter dem Eingang, z. B. wss://name/s1/ws; adresse dient dann nur der Messung am Server
//   scheine   Datei mit einem Anmeldeschein je Zeile, für jeden Client einer
//   spieler   so viele Clients spielen mit, die KI füllt auf acht Plätze auf. 0: ein Zuschauer sieht acht KIs zu.
//             Die Clients überlassen ihren Platz der Server-KI (Server mit ALLOW_AUTOPILOT=1), damit sich die Welt entwickelt
//             wie in einem echten Spiel; sie bekommen trotzdem nur, was ihr Spieler sieht.
//
// Geprüft wird: jede Nachricht lässt sich lesen und passt auf den vorigen Stand; ein Spieler sieht nie private Daten anderer;
// ein Client, der auf halber Strecke die Verbindung verliert, kommt auf seinen Platz zurück; je Spieler im Mittel höchstens
// 30 KB/s und in keiner Sekunde mehr als 100 KB/s (ohne die Karte beim Start); der Takt des Servers im 95. Perzentil unter 25 ms.
// Zuschauer sehen alles, für sie gilt das Budget nicht.
//
// Exit 0 = alles erfüllt, 1 = etwas nicht erfüllt.
using System.Diagnostics;
using System.Text.Json;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using FormationLayout = AoE.Core.Ai.FormationLayout;

string Wert(string name, string sonst)
{
    int i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : sonst;
}
var adresse = new Uri(Wert("adresse", "http://localhost:8090"));
int spieler = int.Parse(Wert("spieler", "8")), stufe = int.Parse(Wert("stufe", "2"));
double minuten = double.Parse(Wert("minuten", "30"), System.Globalization.CultureInfo.InvariantCulture);
var land = Enum.Parse<MapStyle>(Wert("land", "europa"), true);
var karte = Demo.Karte(Wert("karte", "world"));
bool teams = Wert("teams", "nein") == "ja";
string? passwort = Wert("passwort", "") is { Length: > 0 } p ? p : null;
var ws = Wert("eingang", "") is { Length: > 0 } eingang ? new Uri(eingang)
    : new UriBuilder(adresse) { Scheme = adresse.Scheme == "https" ? "wss" : "ws", Path = Protocol.PATH }.Uri;
string[] scheine = Wert("scheine", "") is { Length: > 0 } datei ? File.ReadAllLines(datei) : [];
if (Wert("demo", "") is { Length: > 0 } liste)
{
    await Demo.Laufen(ws, passwort, liste);
    return 0;
}

var clients = Enumerable.Range(0, Math.Max(1, spieler)).Select(i => new Bot($"Bot {i + 1}", ws, passwort, spieler > 0 ? stufe : null, scheine.ElementAtOrDefault(i))).ToArray();
foreach (var c in clients)
    await c.Verbinde();

var plaetze = Enumerable.Range(0, 8).Select(i => new Slot(i < spieler ? SlotKind.Open : SlotKind.Ai, stufe, teams ? i < spieler ? 1 : 2 : 0)).ToArray();
clients[0].Schick(MessageType.CreateRoom, new CreateRoom(new RoomSettings("Netz-Bot", (int)karte, (int)land, 1, 200, 20, 100, 100, 100, plaetze)));
int raum = await clients[0].Raum(r => r.Members.Length == 1);
foreach (var c in clients.Skip(1))
{
    c.Schick(MessageType.JoinRoom, new JoinRoom(raum));
    c.Schick(MessageType.Ready, new Ready(true));
}
await clients[0].Raum(r => r.Members.Length == clients.Length && r.Members.Count(m => m.IsReady) == clients.Length - 1);
clients[0].Schick(MessageType.StartGame, new StartGame());
Console.WriteLine($"Raum {raum}: {spieler} Clients, {8 - spieler} KIs, {land} {karte}, {minuten} min");

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
var uhr = Stopwatch.StartNew();
double p95 = 0, laengster = 0;
int naechsterBericht = 1;
bool getrennt = false;
var fehler = new List<string>();
while (uhr.Elapsed.TotalMinutes < minuten && !clients.All(c => c.Fertig))
{
    await Task.Delay(5000);
    try
    {
        using var s = JsonDocument.Parse(await http.GetStringAsync(new Uri(adresse, "/api/status")));
        var r = s.RootElement.GetProperty("rooms").EnumerateArray().First(x => x.GetProperty("id").GetInt32() == raum);
        double wert = 0;
        // In den ersten Sekunden läuft der Server erst warm, das 95. Perzentil bestünde nur daraus
        if (r.GetProperty("gameSeconds") is { ValueKind: JsonValueKind.Number } zeit && zeit.GetDouble() >= 30)
        {
            wert = r.GetProperty("tickMsP95").GetDouble();
            p95 = Math.Max(p95, wert);
            laengster = Math.Max(laengster, r.GetProperty("tickMsMax").GetDouble());
        }
        if (uhr.Elapsed.TotalMinutes >= naechsterBericht)
        {
            Console.WriteLine($"  {naechsterBericht,3} min: Takt {r.GetProperty("tickMsAverage").GetDouble():0.0}/{wert:0.0} ms, "
                + $"KB/s {string.Join(" ", clients.Select(c => $"{c.Zuletzt() / 1024:0.0}"))}, Objekte {string.Join(" ", clients.Select(c => c.Objekte))}, "
                + $"Bevölkerung {string.Join(" ", r.GetProperty("players").EnumerateArray().Select(x => x.GetProperty("defeated").GetBoolean() ? "-" : x.GetProperty("population").ToString()))}");
            naechsterBericht++;
        }
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
    {
        fehler.Add($"Statusseite: {ex.Message}");
    }
    if (!getrennt && spieler > 1 && uhr.Elapsed.TotalMinutes >= minuten / 2)
    {
        getrennt = true;
        await clients[^1].TrenneUndKommWieder();
    }
}

Console.WriteLine();
foreach (var c in clients)
{
    var (mittel, spitze) = c.Budget();
    Console.WriteLine($"{c.Name}: {mittel / 1024:0.0} KB/s im Mittel, {spitze / 1024:0.0} KB/s Spitze, Start {c.StartBytes / 1024.0:0} KB, "
        + $"{c.Schnappschuesse / uhr.Elapsed.TotalSeconds:0.0} Schnappschüsse/s, längste Lücke {c.LaengsteLuecke:0} ms, Ping {c.Ping} ms, Ereignisse {c.Ereignisse}, {c.Aufteilung(uhr.Elapsed.TotalSeconds)}");
    fehler.AddRange(c.Fehler.Select(f => $"{c.Name}: {f}"));
    if (spieler > 0 && mittel > 30 * 1024) fehler.Add($"{c.Name}: im Mittel {mittel / 1024:0.0} KB/s, erlaubt 30");
    if (spieler > 0 && spitze > 100 * 1024) fehler.Add($"{c.Name}: Spitze {spitze / 1024:0.0} KB/s, erlaubt 100");
    if (c.Schnappschuesse == 0) fehler.Add($"{c.Name}: kein Schnappschuss");
}
Console.WriteLine($"Takt des Servers: höchstens {p95:0.0} ms im 95. Perzentil einer Minute, längster {laengster:0} ms");
if (p95 >= 25) fehler.Add($"Takt im 95. Perzentil {p95:0.0} ms, erlaubt unter 25");
if (getrennt && !clients[^1].WarZurueck) fehler.Add($"{clients[^1].Name}: kam nach der Trennung nicht auf seinen Platz zurück");
foreach (var c in clients)
    await c.Schluss();
Console.WriteLine(fehler.Count == 0 ? "\nAlles erfüllt." : $"\nNICHT ERFÜLLT ({fehler.Count}):\n" + string.Join("\n", fehler.Take(20).Select(f => "  - " + f)));
return fehler.Count == 0 ? 0 : 1;

/// <summary>Ein Test-Client: hält denselben Stand der Welt, den später das Spiel zeichnet.</summary>
sealed class Bot(string name, Uri adresse, string? passwort, int? stufe, string? schein = null)
{
    public string Name => name;
    public readonly List<string> Fehler = new();
    public int StartBytes, Schnappschuesse, Ereignisse, Ping;
    public double LaengsteLuecke;
    public bool WarZurueck, Fertig;
    public int Objekte => _welt?.Entities.Count ?? 0;

    private WebSocketConnection? _verbindung;
    private Task _lesen = Task.CompletedTask;
    private string? _schluessel;
    private SnapshotDecoder? _welt;
    private int _owner = int.MinValue;
    private int[] _privat = Array.Empty<int>();
    private RoomView? _raum;
    private readonly Stopwatch _uhr = Stopwatch.StartNew();
    private double _letzter;
    private readonly List<int> _jeSekunde = new();
    private readonly Dictionary<MessageType, long> _jeArt = new();

    public async Task Verbinde()
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        _verbindung = await WebSocketConnection.ConnectAsync(adresse, frist.Token, schein);
        Schick(MessageType.Hello, new Hello(Protocol.VERSION, name, passwort, _schluessel, Resume: _schluessel != null));
        _lesen = Task.Run(() => Lies(_verbindung));
    }

    public void Schick<T>(MessageType art, T nachricht) => _verbindung!.Send(Json.Write(art, nachricht));

    public async Task<int> Raum(Func<RoomView, bool> passt)
    {
        for (var frist = Stopwatch.StartNew(); frist.Elapsed.TotalSeconds < 30; await Task.Delay(20))
            if (_raum is { } r && passt(r))
                return r.Id;
        throw new TimeoutException($"{name}: der Raum kommt nicht zustande. {string.Join("; ", Fehler)}");
    }

    private async Task Lies(WebSocketConnection verbindung)
    {
        try
        {
            while (await verbindung.ReceiveAsync(CancellationToken.None) is { } m)
                Verarbeite(m);
        }
        catch (Exception ex)
        {
            Fehler.Add($"{ex.GetType().Name}: {ex.Message}");
        }
    }

    private void Verarbeite(byte[] m)
    {
        var art = (MessageType)m[0];
        if (art != MessageType.GameStart)
            Zaehle(m.Length + (m.Length < 126 ? 2 : 4));
        _jeArt[art] = _jeArt.GetValueOrDefault(art) + m.Length;
        switch (art)
        {
            case MessageType.Welcome:
                _schluessel = Json.Read<Welcome>(m).Key;
                break;
            case MessageType.Room:
                _raum = Json.Read<CurrentRoom>(m).Room;
                break;
            case MessageType.Refused:
                Fehler.Add("abgewiesen: " + Json.Read<Refused>(m).Reason);
                break;
            case MessageType.Notice:
                Fehler.Add("Hinweis: " + Json.Read<Notice>(m).Text);
                break;
            case MessageType.GameStart:
                var start = GameStart.Decode(m);
                if (_owner != int.MinValue)
                {
                    WarZurueck = start.Owner == _owner;
                    _letzter = 0;
                }
                StartBytes = m.Length;
                _owner = start.Owner;
                _welt = new SnapshotDecoder(start.Tiles);
                _privat = Array.Empty<int>();
                if (stufe is { } s && _owner >= 0)
                    Schick(MessageType.Autopilot, new Autopilot(s));
                Schick(MessageType.Loaded, new Loaded());
                break;
            case MessageType.Snapshot:
                double jetzt = _uhr.Elapsed.TotalMilliseconds;
                if (_letzter > 0) LaengsteLuecke = Math.Max(LaengsteLuecke, jetzt - _letzter);
                _letzter = jetzt;
                _welt!.Apply(m);
                // Ein Spieler schickt laufend Befehle; dieser ändert am Spiel nichts
                if (++Schnappschuesse % 5 == 0 && _owner >= 0)
                    _verbindung!.Send(CommandCodec.Write(new Command.SetFormation(0, FormationLayout.Angriff)));
                break;
            case MessageType.Kickoff:
                _letzter = 0;   // vor dem Anfang steht die Zeit, das ist keine Lücke
                break;
            case MessageType.PrivateState:
                _privat = IntDelta.Decode(MessageType.PrivateState, _privat, m);
                PrivateState.Read(_privat);
                break;
            case MessageType.Events:
                Ereignisse += NetEvent.Decode(m).Length;
                break;
            case MessageType.Players:
                var liste = Json.Read<PlayerList>(m).Players;
                if (_owner >= 0 && liste.Any(x => x.Resources != null || x.Population != null))
                    Fehler.Add("bekommt fremde Vorräte");
                if (_owner >= 0) Ping = liste[_owner].PingMs;
                break;
            case MessageType.Ping:
                m[0] = (byte)MessageType.Pong;
                _verbindung!.Send(m);
                break;
            case MessageType.GameOver:
                Fertig = true;
                break;
        }
    }

    private void Zaehle(int bytes)
    {
        int sekunde = (int)_uhr.Elapsed.TotalSeconds;
        lock (_jeSekunde)
        {
            while (_jeSekunde.Count <= sekunde) _jeSekunde.Add(0);
            _jeSekunde[sekunde] += bytes;
        }
    }

    /// <summary>Bytes je Sekunde: im Mittel ab dem ersten Schnappschuss und in der schlimmsten Sekunde.</summary>
    public (double Mittel, double Spitze) Budget()
    {
        lock (_jeSekunde) return _jeSekunde.Count < 3 ? (0, 0) : (_jeSekunde.Skip(1).SkipLast(1).Average(), _jeSekunde.Max());
    }

    /// <summary>Bytes je Sekunde in der letzten Minute.</summary>
    public double Zuletzt()
    {
        lock (_jeSekunde) return _jeSekunde.Count == 0 ? 0 : _jeSekunde.TakeLast(60).Average();
    }

    public string Aufteilung(double sekunden) => string.Join(", ", _jeArt.Where(a => a.Key != MessageType.GameStart).OrderByDescending(a => a.Value).Take(4)
        .Select(a => $"{a.Key} {a.Value / 1024.0 / sekunden:0.0}"));

    public async Task TrenneUndKommWieder()
    {
        await _verbindung!.CloseAsync();
        await _lesen;
        await Task.Delay(3000);
        await Verbinde();
    }

    public async Task Schluss()
    {
        if (_verbindung != null)
            await _verbindung.DisposeAsync();
    }
}
