using System.Buffers.Text;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Gate;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Screens;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Xna.Framework;
using Xunit;

namespace AoE.Tests;

/// <summary>Anmelden mit Google und Microsoft: Statt ihrer antwortet hier ein eigener kleiner Dienst, und statt des Browsers ein Aufruf.</summary>
public sealed class GoogleMicrosoftTests : IAsyncLifetime
{
    private const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    private const string PASSWORT = "ein langes Passwort", ID = "spiel-123", MS = "https://login.microsoftonline.com/9188040d-6c67-4c5b-b112-36a304b66dad/v2.0";
    private readonly string _ordner = Directory.CreateTempSubdirectory("aoe-extern").FullName;
    private readonly int _aussen = ZuschauerTests.FreierPort(), _anbieter = ZuschauerTests.FreierPort();
    private readonly HttpClient _http = new();
    private Accounts _konten = null!;
    private WebApplication _eingang = null!, _dienst = null!;

    // Was der Anbieter über die Person sagt, die sich gerade anmeldet
    private string _wer = "", _mail = "", _aussteller = "", _fuer = ID, _challenge = "";
    private bool _geprueft = true, _abgelehnt;
    private int _gilt = 3600;

    public async Task InitializeAsync()
    {
        var bau = WebApplication.CreateSlimBuilder();
        bau.WebHost.UseUrls($"http://127.0.0.1:{_anbieter}");
        _dienst = bau.Build();
        _dienst.MapPost("/token", async (HttpContext http) =>
        {
            var form = await http.Request.ReadFormAsync();
            string gegenprobe = Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(form["code_verifier"].ToString())));
            if (form["code"] != "der-code" || form["client_id"] != ID || gegenprobe != _challenge || !form["redirect_uri"].ToString().StartsWith("http://"))
                return Results.Json(new { error = "invalid_grant" }, statusCode: 400);
            string inhalt = System.Text.Json.JsonSerializer.Serialize(new { iss = _aussteller, aud = _fuer, sub = _wer, email = _mail, email_verified = _geprueft, exp = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + _gilt });
            return Results.Json(new { id_token = "kopf." + Base64Url.EncodeToString(Encoding.UTF8.GetBytes(inhalt)) + ".unterschrift" });
        });
        await _dienst.StartAsync();
        _konten = new Accounts(Path.Combine(_ordner, "konten.json"), rounds: 10);
        var tausch = new Uri($"http://127.0.0.1:{_anbieter}/token");
        _eingang = GateApp.Build(new GateOptions
        {
            PublicPort = _aussen, InternalPort = ZuschauerTests.FreierPort(), AdminPort = ZuschauerTests.FreierPort(), Secret = "0123456789abcdef0123456789abcdef",
            GoogleId = ID, GoogleExchange = tausch, MicrosoftId = ID, MicrosoftExchange = tausch,
        }, _konten);
        await _eingang.StartAsync();
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _eingang.DisposeAsync();
        await _dienst.DisposeAsync();
        Directory.Delete(_ordner, recursive: true);
    }

    private void Person(string anbieter, string wer, string mail)
        => (_aussteller, _wer, _mail) = (anbieter == SignInWays.GOOGLE ? "https://accounts.google.com" : MS, wer, mail);

    /// <summary>Der Browser: meldet sofort an und kehrt zum Spiel zurück.</summary>
    private void Browser(string adresse)
    {
        var frage = HttpUtility.ParseQueryString(new Uri(adresse).Query);
        _challenge = frage["code_challenge"]!;
        string zurueck = $"{frage["redirect_uri"]}/?state={frage["state"]}&" + (_abgelehnt ? "error=access_denied" : "code=der-code");
        _ = Task.Run(async () =>
        {
            // Was nicht zu dieser Anmeldung gehört, zählt nicht
            Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"{frage["redirect_uri"]}/favicon.ico")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"{frage["redirect_uri"]}/?state=falsch&code=der-code")).StatusCode);
            await _http.GetAsync(zurueck);
        });
    }

    private GateClient Zu() => new(new Uri($"ws://127.0.0.1:{_aussen}/ws"));

    private async Task<(AccountResult? Result, ExternalAnswer Answer)> Anmelden(GateClient g, string anbieter, string wer, string mail)
    {
        Person(anbieter, wer, mail);
        var login = await BrowserSignIn.RunAsync(anbieter, ID, Browser, CancellationToken.None);
        return login == null ? (null, null!) : await g.SignInExternalAsync(login);
    }

    [Fact]
    public async Task Mit_Google_genuegt_die_Einladung_auf_die_Adresse()
    {
        using var g = Zu();
        Assert.Equal(new SignInWays(ID, ID), await g.WaysAsync());
        _konten.CreateInvite("Anna@test.ch");
        var (ergebnis, antwort) = await Anmelden(g, SignInWays.GOOGLE, "1", "anna@test.ch");
        Assert.Equal((AccountResult.Ok, true, false, null), (ergebnis, antwort.Invited, antwort.Known, antwort.Account));
        Assert.Equal(AccountResult.BadName, (await g.SignInAsync(null, null, null, "a b", antwort.Pending)).Result);
        Assert.Equal((AccountResult.Ok, "Anna"), (await g.SignInAsync("fremd@test.ch", null, null, "Anna", antwort.Pending)) is var (r, konto) ? (r, konto.Name) : default);
        Assert.Equal("anna@test.ch", _konten.All.Single().Email);   // die Adresse kommt vom Anbieter, nicht vom Spiel
        Assert.Equal(AccountResult.Expired, (await g.SignInAsync(null, null, null, "Anna2", antwort.Pending)).Result);   // gilt nur einmal

        // Beim nächsten Mal genügt der Klick, auch wenn sich die Adresse geändert hat
        (ergebnis, antwort) = await Anmelden(g, SignInWays.GOOGLE, "1", "anna.neu@test.ch");
        Assert.Equal((AccountResult.Ok, "Anna"), (ergebnis, antwort.Account!.Name));
        Assert.False((await g.LobbyAsync(antwort.Account.Ticket)).SignedOut);
        Assert.False((await g.CheckAsync("anna@test.ch")).Check.HasPassword);
        Assert.Equal(AccountResult.WrongLogin, (await g.SignInAsync("anna@test.ch", "")).Result);

        _konten.SetLocked("Anna", true);
        Assert.Equal(AccountResult.Locked, (await Anmelden(g, SignInWays.GOOGLE, "1", "anna@test.ch")).Result);
    }

    [Fact]
    public async Task Ohne_gepruefte_Adresse_braucht_es_den_Key()
    {
        using var g = Zu();
        string key = _konten.CreateInvite("ben@test.ch");
        var (_, microsoft) = await Anmelden(g, SignInWays.MICROSOFT, "7", "ben@test.ch");
        _geprueft = false;
        var (_, google) = await Anmelden(g, SignInWays.GOOGLE, "7", "ben@test.ch");
        foreach (var antwort in new[] { microsoft, google })
        {
            Assert.False(antwort.Invited);
            Assert.Equal(AccountResult.BadKey, (await g.SignInAsync(null, null, null, "Ben", antwort.Pending)).Result);
        }
        Assert.Equal(AccountResult.Ok, (await g.SignInAsync(null, null, key, "Ben", microsoft.Pending)).Result);
        Assert.Equal("Ben", (await Anmelden(g, SignInWays.MICROSOFT, "7", "ben@test.ch")).Answer.Account!.Name);
        // Dieselbe Nummer beim anderen Anbieter ist jemand anderes
        Assert.Null((await Anmelden(g, SignInWays.GOOGLE, "7", "ben@test.ch")).Answer.Account);
    }

    [Fact]
    public async Task Ein_vorhandenes_Konto_wird_mit_dem_Passwort_verknuepft()
    {
        using var g = Zu();
        await _konten.RegisterAsync(_konten.CreateInvite("Joe"), "joe@test.ch", PASSWORT, "Joe");
        var (_, antwort) = await Anmelden(g, SignInWays.GOOGLE, "5", "joe@test.ch");
        Assert.Equal((true, true, null), (antwort.Known, antwort.HasPassword, antwort.Account));
        Assert.Equal(AccountResult.WrongLogin, (await g.SignInAsync(null, "falsches Passwort", pending: antwort.Pending)).Result);
        Assert.Null((await Anmelden(g, SignInWays.GOOGLE, "5", "joe@test.ch")).Answer.Account);
        Assert.Equal(AccountResult.Ok, (await g.SignInAsync(null, PASSWORT, pending: antwort.Pending)).Result);
        Assert.Equal("Joe", (await Anmelden(g, SignInWays.GOOGLE, "5", "joe@test.ch")).Answer.Account!.Name);
        Assert.Equal(AccountResult.Ok, (await g.SignInAsync("joe@test.ch", PASSWORT)).Result);   // beides geht weiter
    }

    [Fact]
    public async Task Falsche_Ausweise_gelten_nicht()
    {
        using var g = Zu();
        _fuer = "ein anderes Programm";
        Assert.Equal(AccountResult.External, (await Anmelden(g, SignInWays.GOOGLE, "1", "a@test.ch")).Result);
        (_fuer, _gilt) = (ID, -10);
        Assert.Equal(AccountResult.External, (await Anmelden(g, SignInWays.GOOGLE, "1", "a@test.ch")).Result);
        _gilt = 3600;
        Person(SignInWays.MICROSOFT, "1", "a@test.ch");
        var login = await BrowserSignIn.RunAsync(SignInWays.GOOGLE, ID, Browser, CancellationToken.None);
        Assert.Equal(AccountResult.External, (await g.SignInExternalAsync(login)).Result);   // Ausweis von Microsoft, angeblich von Google
        Person(SignInWays.GOOGLE, "1", "a@test.ch");
        Assert.Equal(AccountResult.External, (await g.SignInExternalAsync(login with { Verifier = "geraten" })).Result);
        Assert.Equal(AccountResult.External, (await g.SignInExternalAsync(login with { Provider = "unbekannt" })).Result);
        Assert.Equal(AccountResult.Ok, (await g.SignInExternalAsync(login)).Result);
        _abgelehnt = true;
        Assert.Null(await BrowserSignIn.RunAsync(SignInWays.GOOGLE, ID, Browser, CancellationToken.None));
    }

    [Fact]
    public async Task Abbrechen_schliesst_die_Tuer()
    {
        using var stop = new CancellationTokenSource();
        string adresse = "";
        var laeuft = BrowserSignIn.RunAsync(SignInWays.MICROSOFT, ID, a => adresse = a, stop.Token);
        Assert.StartsWith("https://login.microsoftonline.com/consumers/", adresse);
        stop.Cancel();
        Assert.Null(await laeuft);
        string zurueck = HttpUtility.ParseQueryString(new Uri(adresse).Query)["redirect_uri"]!;
        await Assert.ThrowsAsync<HttpRequestException>(() => _http.GetAsync(zurueck));
    }

    [Fact]
    public async Task Im_Spiel_fuehrt_der_Knopf_durch_den_Browser_in_die_Lobby()
    {
        var m = new OnlineScreen($"127.0.0.1:{_aussen}", "");
        typeof(OnlineScreen).GetField("_open", F)!.SetValue(m, (Action<string>)Browser);
        ((TextEntry)Feld("_name")!).Paste("Test");
        Ruf("Login");
        await Folge(() => Seite() == "Email" && Texte().Contains("Mit Google anmelden"));

        // Abgelehnt: zurück zur ersten Seite, mit Grund
        _abgelehnt = true;
        Waehle("Mit Google anmelden");
        Assert.Equal("Browser", Seite());
        await Folge(() => Seite() == "Email");
        Assert.Equal("Die Anmeldung im Browser hat nicht geklappt", Feld("_problem"));

        _abgelehnt = false;
        Person(SignInWays.MICROSOFT, "9", "cleo@test.ch");
        Waehle("Mit Microsoft anmelden");
        await Folge(() => Seite() == "Key");
        ((TextEntry)Feld("_key")!).Paste(_konten.CreateInvite("Cleo"));
        Ruf("Next");
        await Folge(() => Seite() == "DisplayName");
        ((TextEntry)Feld("_name")!).Clear();
        ((TextEntry)Feld("_name")!).Paste("Cleo");
        Ruf("Next");
        await Folge(() => Seite() == "Lobby");
        Assert.Equal(("Cleo", "cleo@test.ch"), (_konten.All.Single().Name, _konten.All.Single().Email));

        Ruf("SignOut");
        await Folge(() => Seite() == "Email");
        Ruf("Next");
        await Folge(() => Feld("_problem") != null);
        Assert.Equal("Dieses Konto hat kein Passwort. Melde dich mit Google oder Microsoft an.", Feld("_problem"));
        Waehle("Mit Microsoft anmelden");
        await Folge(() => Seite() == "Lobby");
        Ruf("LeaveGate");

        object? Feld(string name) => typeof(OnlineScreen).GetField(name, F)!.GetValue(m);
        void Ruf(string name, params object[] werte) => typeof(OnlineScreen).GetMethod(name, F, werte.Select(w => w.GetType()).ToArray())!.Invoke(m, werte);
        string Seite() => Feld("_page")!.ToString()!;
        IList<MenuEntry> Eintraege() => (IList<MenuEntry>)typeof(MenuScreen).GetProperty("MenuEntries", F)!.GetValue(m)!;
        List<string> Texte() => Eintraege().Select(e => e.Text).ToList();
        void Waehle(string text)
        {
            Ruf("ShowTexts", false);
            Eintraege().Single(e => e.Enabled && e.Text == text).OnSelectEntry(PlayerIndex.One);
        }
        async Task Folge(Func<bool> soweit)
        {
            for (int i = 0; i < 1000 && !soweit(); i++, await Task.Delay(10))
            {
                Ruf("Follow");
                Ruf("ShowTexts", false);
            }
            Assert.True(soweit(), $"{Seite()} {Feld("_problem")}: {string.Join(" | ", Texte())}");
        }
    }
}
