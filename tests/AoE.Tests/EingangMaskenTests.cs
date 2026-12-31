using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Gate;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Screens;
using AgeOfEvolutions.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.Xna.Framework;
using Xunit;

namespace AoE.Tests;

/// <summary>Die Masken im Spiel am Eingang: Konto erstellen, gemeinsame Lobby, Warteraum auf einem Spielserver dahinter und zurück.</summary>
public sealed class EingangMaskenTests : IAsyncLifetime
{
    private const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    private const string PASSWORT = "ein langes Passwort", GEHEIMNIS = "0123456789abcdef0123456789abcdef";
    private readonly string _ordner = Directory.CreateTempSubdirectory("aoe-masken").FullName;
    private readonly int _aussen = ZuschauerTests.FreierPort(), _innen = ZuschauerTests.FreierPort(), _daheim = ZuschauerTests.FreierPort(), _tunnel = ZuschauerTests.FreierPort();
    private readonly TcpListener _tuer = new(IPAddress.Loopback, 0);
    private Accounts _konten = null!;
    private WebApplication _eingang = null!, _server = null!;

    private int Tuer => ((IPEndPoint)_tuer.LocalEndpoint).Port;

    public async Task InitializeAsync()
    {
        _server = ServerApp.Build(new ServerOptions { HttpPort = _daheim, GatePort = _tunnel, GateSecret = GEHEIMNIS }, Array.Empty<string>());
        await _server.StartAsync();
        _konten = new Accounts(Path.Combine(_ordner, "konten.json"), rounds: 10);
        _eingang = GateApp.Build(new GateOptions { PublicPort = _aussen, InternalPort = _innen, AdminPort = ZuschauerTests.FreierPort(), Secret = GEHEIMNIS, Servers = GameServers.Parse($"s1=http://127.0.0.1:{_tunnel}") }, _konten);
        await _eingang.StartAsync();
        _tuer.Start();
        _ = Task.Run(async () =>
        {
            try
            {
                while (true)
                    _ = Durchreichen(await _tuer.AcceptTcpClientAsync());
            }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
            {
                // Test zu Ende
            }
        });
    }

    public async Task DisposeAsync()
    {
        _tuer.Stop();
        await _eingang.DisposeAsync();
        await _server.StopAsync();
        await _server.DisposeAsync();
        Directory.Delete(_ordner, recursive: true);
    }

    /// <summary>Statt Traefik: /s1 fragt erst den Anmeldedienst und geht dann mit dessen Kopfzeilen zum Spielserver, alles andere zum Anmeldedienst.</summary>
    private async Task Durchreichen(TcpClient von)
    {
        using var _ = von;
        try
        {
            var a = von.GetStream();
            var kopf = new List<byte>();
            var eins = new byte[1];
            while (!(kopf.Count >= 4 && kopf[^4] == 13 && kopf[^3] == 10 && kopf[^2] == 13 && kopf[^1] == 10))
            {
                if (await a.ReadAsync(eins) == 0)
                    return;
                kopf.Add(eins[0]);
            }
            string text = Encoding.Latin1.GetString(kopf.ToArray());
            int port = _aussen;
            if (text.StartsWith("GET /s1/"))
            {
                using var http = new HttpClient();
                using var frage = new HttpRequestMessage(HttpMethod.Get, $"http://127.0.0.1:{_innen}/internal/auth");
                string? schein = text.Split("\r\n").FirstOrDefault(z => z.StartsWith("Authorization: ", StringComparison.OrdinalIgnoreCase));
                if (schein != null)
                    frage.Headers.TryAddWithoutValidation("Authorization", schein[15..]);
                using var antwort = await http.SendAsync(frage);
                if (!antwort.IsSuccessStatusCode)
                {
                    await a.WriteAsync("HTTP/1.1 401 Unauthorized\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray());
                    return;
                }
                string dazu = string.Concat(new[] { Protocol.USER_HEADER, Protocol.SECRET_HEADER }.Select(n => $"{n}: {antwort.Headers.GetValues(n).Single()}\r\n"));
                text = text.Replace("GET /s1/", "GET /")[..^2] + dazu + "\r\n";
                port = _tunnel;
            }
            using var nach = new TcpClient();
            await nach.ConnectAsync(IPAddress.Loopback, port);
            var b = nach.GetStream();
            await b.WriteAsync(Encoding.Latin1.GetBytes(text));
            await Task.WhenAny(a.CopyToAsync(b), b.CopyToAsync(a));
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            // Verbindung zu Ende
        }
    }

    [Fact]
    public async Task Konto_erstellen_Lobby_Warteraum_und_zurueck()
    {
        var (anna, ben) = (Maske("Anna"), Maske("Ben"));
        await Folge(() => Seite(anna) == "Email" && Seite(ben) == "Email");
        Feld<TextEntry>(anna, "_email").Paste("anna");
        Ruf(anna, "Next");
        Assert.Equal("Das ist keine vollständige E-Mail-Adresse", Problem(anna));
        Feld<TextEntry>(anna, "_email").Clear();
        foreach (var (m, name) in new[] { (anna, "Anna"), (ben, "Ben") })
        {
            Feld<TextEntry>(m, "_email").Paste(KontenTests.Mail(name));
            Ruf(m, "Next");
        }
        // Unbekannte Adresse: Key, Passwort, Name
        await Folge(() => Seite(anna) == "Key" && Seite(ben) == "Key");
        Feld<TextEntry>(anna, "_key").Paste("AAAABBBBCCCCDDDD");
        Ruf(anna, "Next");
        await Folge(() => Problem(anna) == "Dieser Key gilt nicht oder nicht mehr" && Texte(anna).Any(t => t.StartsWith("AAAA-BBBB-CCCC-DDDD")));
        Feld<TextEntry>(anna, "_key").Clear();
        foreach (var m in new[] { anna, ben })
        {
            Feld<TextEntry>(m, "_key").Paste(_konten.CreateInvite("Test").ToLowerInvariant());
            Ruf(m, "Next");
        }
        await Folge(() => Seite(anna) == "NewPassword" && Seite(ben) == "NewPassword");
        Feld<TextEntry>(anna, "_secret").Paste("kurz");
        Ruf(anna, "ShowTexts", false);
        Assert.Contains("Noch 6 Zeichen", Texte(anna));
        Ruf(anna, "Next");
        Assert.Equal("NewPassword", Seite(anna));
        Feld<TextEntry>(anna, "_secret").Clear();
        foreach (var (m, name) in new[] { (anna, "Anna"), (ben, "Ben") })
        {
            Feld<TextEntry>(m, "_secret").Paste(PASSWORT);
            Ruf(m, "ShowTexts", false);
            Assert.DoesNotContain(Texte(m), t => t.Contains(PASSWORT));
            Ruf(m, "Next");
            Assert.Equal("NewPassword", Seite(m));   // es fehlt noch das zweite Mal
            Feld<TextEntry>(m, "_repeat").Paste("ein langes Passwrot");
            Ruf(m, "Next");
            Assert.Equal(("NewPassword", "Die beiden Passwörter sind verschieden"), (Seite(m), Problem(m)));
            Feld<TextEntry>(m, "_repeat").Paste(PASSWORT);
            Ruf(m, "Next");
            Assert.Equal("DisplayName", Seite(m));
            Feld<TextEntry>(m, "_name").Clear();
            Feld<TextEntry>(m, "_name").Paste(name);
            Ruf(m, "Next");
        }
        await Folge(() => Seite(anna) == "Lobby" && Seite(ben) == "Lobby" && Feld<SharedLobby>(anna, "_shared") != null);
        Assert.Equal(2, _konten.All.Length);
        Assert.Contains("Abmelden", Texte(anna));

        Ruf(anna, "ShowNewGame");
        var entwurf = Feld<RoomDraft>(anna, "_draft");
        while (entwurf.SlotAt(1).Kind != SlotKind.Open) entwurf.NextSlot(1);
        Ruf(anna, "StartGame");
        await Folge(() => Seite(anna) == "Room" && Texte(ben).Any(t => t.StartsWith("Beitreten: ")));
        Waehle(ben, "Beitreten: Spiel von Anna");
        await Folge(() => Seite(ben) == "Room" && Texte(anna).Contains("Platz 2: Ben - noch nicht bereit - Team 1"));

        // Zurück: wieder die gemeinsame Lobby, der Platz ist frei
        Ruf(ben, "OnCancel", PlayerIndex.One);
        await Folge(() => Seite(ben) == "Lobby" && Feld<OnlineClient>(ben, "_client") == null && Texte(anna).Contains("Platz 2: offen für einen Mitspieler - Team 1"));

        // Gesperrt: beim nächsten Nachfragen steht Ben wieder vor der Anmeldung
        _konten.SetLocked("Ben", true);
        await Folge(() => Seite(ben) == "Email");
        Assert.Equal("Bitte neu anmelden", Problem(ben));

        // Bekannte Adresse: nur noch das Passwort
        _konten.SetLocked("Ben", false);
        Ruf(ben, "Next");
        await Folge(() => Seite(ben) == "Password");
        Feld<TextEntry>(ben, "_secret").Paste("falsches Passwort");
        Ruf(ben, "Next");
        await Folge(() => Problem(ben) == "Das Passwort stimmt nicht");
        Feld<TextEntry>(ben, "_secret").Clear();
        Feld<TextEntry>(ben, "_secret").Paste(PASSWORT);
        Ruf(ben, "Next");
        await Folge(() => Seite(ben) == "Lobby");
        Feld<OnlineClient>(anna, "_client").Dispose();
        Ruf(anna, "LeaveGate");
        Ruf(ben, "LeaveGate");

        async Task Folge(Func<bool> soweit)
        {
            for (int i = 0; i < 1000 && !soweit(); i++, await Task.Delay(10))
                foreach (var m in new[] { anna, ben })
                {
                    Ruf(m, "Follow");
                    Ruf(m, "ShowTexts", false);
                }
            Assert.True(soweit(), $"{Seite(anna)} {Problem(anna)}: {string.Join(" | ", Texte(anna))} // {Seite(ben)} {Problem(ben)}: {string.Join(" | ", Texte(ben))}");
        }
    }

    private OnlineScreen Maske(string name)
    {
        var m = new OnlineScreen($"127.0.0.1:{Tuer}", "");
        Feld<TextEntry>(m, "_name").Paste(name);
        Ruf(m, "Login");
        return m;
    }

    private static object? Ruf(OnlineScreen m, string name, params object?[] werte)
        => typeof(OnlineScreen).GetMethod(name, F, werte.Select(w => w!.GetType()).ToArray())!.Invoke(m, werte);
    private static T Feld<T>(OnlineScreen m, string name) => (T)typeof(OnlineScreen).GetField(name, F)!.GetValue(m)!;
    private static string Seite(OnlineScreen m) => typeof(OnlineScreen).GetField("_page", F)!.GetValue(m)!.ToString()!;
    private static string? Problem(OnlineScreen m) => (string?)typeof(OnlineScreen).GetField("_problem", F)!.GetValue(m);
    private static IList<MenuEntry> Eintraege(OnlineScreen m) => (IList<MenuEntry>)typeof(MenuScreen).GetProperty("MenuEntries", F)!.GetValue(m)!;
    private static List<string> Texte(OnlineScreen m) => Eintraege(m).Select(e => e.Text).ToList();
    private static void Waehle(OnlineScreen m, string anfang)
        => Eintraege(m).Single(e => e.Enabled && e.Text.StartsWith(anfang)).OnSelectEntry(PlayerIndex.One);
}
