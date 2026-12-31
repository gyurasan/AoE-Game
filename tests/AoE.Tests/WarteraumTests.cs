using System.Diagnostics;
using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Screens;
using AgeOfEvolutions.Server;
using AoE.Core.Economy;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AoE.Tests;

/// <summary>Nutzer 2026-12-27: Mehrere Menschen fangen gemeinsam an. Warteraum, dann läuft die Zeit für alle zugleich los.</summary>
public class WarteraumTests : IAsyncLifetime
{
    private const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    private readonly int _port = ZuschauerTests.FreierPort();
    private WebApplication _app = null!;

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
    }

    private Task Server(double ladezeit = 30, double vertretung = 60)
    {
        _app = ServerApp.Build(new ServerOptions { HttpPort = _port, LoadLimit = TimeSpan.FromSeconds(ladezeit), DeputyAfter = TimeSpan.FromSeconds(vertretung) }, Array.Empty<string>());
        return _app.StartAsync();
    }

    /// <summary>Lässt alle weiterlaufen, bis es so weit ist. Anders als ZuschauerTests.Bis meldet es nicht von selbst „geladen“.</summary>
    private static async Task Bis(Func<bool> soweit, params OnlineClient[] alle)
    {
        for (var ende = DateTime.UtcNow.AddSeconds(20); !soweit(); await Task.Delay(15))
        {
            Assert.True(DateTime.UtcNow < ende, string.Join("; ", alle.Select(c => $"{c.Name}: {c.State}, {c.Message}")));
            foreach (var c in alle) c.Advance(0.016f);
        }
    }

    private async Task<OnlineClient> Verbinde(string name)
    {
        var c = new OnlineClient(new Uri($"ws://127.0.0.1:{_port}/ws"), name);
        await Bis(() => c.State == OnlineState.Lobby, c);
        return c;
    }

    private static RoomSettings Raum(int offen)
    {
        var s = new RoomDraft("Zu zweit", MapStyle.Europa, MapSize.Standard, new AgeOfEvolutionsSettings()).ToSettings();
        return s with { Slots = s.Slots.Select((_, i) => new Slot(i < offen ? SlotKind.Open : SlotKind.Closed)).ToArray() };
    }

    /// <summary>A legt an, B tritt bei und ist bereit, A startet; beide sehen die stehende Welt.</summary>
    private async Task<(OnlineClient A, OnlineClient B)> Gestartet()
    {
        var (a, b) = (await Verbinde("A"), await Verbinde("B"));
        a.Create(Raum(2));
        await Bis(() => a.State == OnlineState.Room && b.Rooms.Count == 1, a, b);
        b.Join(b.Rooms[0].Id);
        await Bis(() => b.State == OnlineState.Room, a, b);
        b.SetReady(true);
        await Bis(() => a.Room.Members.Any(m => m.Name == "B" && m.IsReady), a, b);
        a.Start();
        await Bis(() => a.State == OnlineState.Playing && b.State == OnlineState.Playing, a, b);
        return (a, b);
    }

    private GameSimulation Simulation()
    {
        var lobby = _app.Services.GetService(typeof(Lobby))!;
        var raum = ((System.Collections.IEnumerable)typeof(Lobby).GetField("_rooms", F)!.GetValue(lobby)!).Cast<Room>().Single();
        return (GameSimulation)typeof(RunningGame).GetField("_sim", F)!.GetValue(raum.Game)!;
    }

    [Fact]
    public async Task Ohne_alle_beginnt_nichts()
    {
        await Server();
        using var a = await Verbinde("A");
        using var b = await Verbinde("B");
        a.Create(Raum(3));
        await Bis(() => a.State == OnlineState.Room && b.Rooms.Count == 1, a, b);
        a.Start();
        await Bis(() => a.Message != null, a, b);
        Assert.StartsWith("Ein Platz ist noch offen", a.Message);

        b.Join(b.Rooms[0].Id);
        await Bis(() => a.Room.Members.Length == 2 && b.State == OnlineState.Room, a, b);
        b.SetReady(true);
        await Bis(() => a.Room.Members.Any(m => m.IsReady), a, b);
        // Den dritten Platz bekommt eine KI; B bleibt dabei bereit
        a.Update(a.Room.Settings with { Slots = a.Room.Settings.Slots.Select((s, i) => i == 2 ? RoomDraft.After(s) : s).ToArray() });
        await Bis(() => a.Room.Settings.Slots[2].Kind == SlotKind.Ai, a, b);
        Assert.Contains(a.Room.Members, m => m.Name == "B" && m.IsReady);
        b.SetReady(false);
        await Bis(() => a.Room.Members.All(m => !m.IsReady), a, b);
        a.Start();
        await Bis(() => a.Message != null, a, b);
        Assert.Equal("B ist noch nicht bereit", a.Message);
        Assert.Equal(OnlineState.Room, a.State);
    }

    [Fact]
    public async Task Die_Zeit_laeuft_erst_wenn_alle_geladen_haben_und_dann_fuer_alle()
    {
        await Server();
        var (a, b) = await Gestartet();
        using var _ = a;
        using var __ = b;
        a.ReportLoaded();
        await Bis(() => a.Kickoff is { Missing: ["B"] }, a, b);
        var uhr = Stopwatch.StartNew();
        await Bis(() => uhr.Elapsed.TotalSeconds > 1.5, a, b);
        Assert.False(a.HasBegun || b.HasBegun);
        Assert.Equal(0, Simulation().GameSeconds);

        b.ReportLoaded();
        uhr.Restart();
        var gezaehlt = new HashSet<int>();
        double beginnA = 0, beginnB = 0;
        await Bis(() =>
        {
            foreach (var c in new[] { a, b })
                if (c is { HasBegun: false, Kickoff.Missing.Length: 0 }) gezaehlt.Add(c.Kickoff.Countdown);
            if (a.HasBegun && beginnA == 0) beginnA = uhr.Elapsed.TotalSeconds;
            if (b.HasBegun && beginnB == 0) beginnB = uhr.Elapsed.TotalSeconds;
            return beginnA > 0 && beginnB > 0;
        }, a, b);
        Assert.Equal(new[] { 1, 2, 3 }, gezaehlt.Order());
        Assert.InRange(beginnA, 2.9, 6);
        Assert.InRange(Math.Abs(beginnA - beginnB), 0, 0.5);
    }

    [Fact]
    public async Task Wer_zu_lange_laedt_wird_von_einer_KI_vertreten_bis_er_da_ist()
    {
        await Server(ladezeit: 1);
        var (a, b) = await Gestartet();
        using var _ = a;
        using var __ = b;
        a.ReportLoaded();
        await Bis(() => a.HasBegun, a, b);
        var sim = Simulation();
        Assert.Equal(new[] { 1 }, sim.Agents.Keys);
        b.ReportLoaded();
        await Bis(() => sim.Agents.Count == 0, a, b);
        Assert.False(sim.players[1].Defeated);
    }

    [Fact]
    public async Task Wer_beim_Laden_geht_haelt_die_anderen_nicht_auf()
    {
        await Server();
        var (a, b) = await Gestartet();
        using var _ = a;
        a.ReportLoaded();
        await Bis(() => a.Kickoff is { Missing: ["B"] }, a, b);
        b.Dispose();   // verlässt das Spiel und gibt damit auf
        await Bis(() => a.State == OnlineState.Over, a);
        Assert.Equal(0, a.Winner);
    }

    private async Task<(OnlineClient A, OnlineClient B)> Mitten_im_Spiel()
    {
        var (a, b) = await Gestartet();
        a.ReportLoaded();
        b.ReportLoaded();
        await Bis(() => a.HasBegun && b.HasBegun && a.Players.Count == 2, a, b);
        return (a, b);
    }

    private static object Feld(OnlineClient c, string name) => typeof(OnlineClient).GetField(name, F)!.GetValue(c)!;

    [Fact]
    public async Task Wer_die_Verbindung_verliert_wird_vertreten_und_kommt_von_selbst_zurueck()
    {
        await Server(vertretung: 0.5);
        var (a, b) = await Mitten_im_Spiel();
        using var _ = a;
        using var __ = b;
        var vorher = b.World;
        await ((WebSocketConnection)Feld(b, "_connection")).CloseAsync();
        await Bis(() => b.IsReconnecting && !a.Players[1].Connected, a, b);
        Assert.Equal(OnlineState.Playing, b.State);
        await Bis(() => a.Players[1].Deputy, a);
        var sim = Simulation();
        Assert.Equal(new[] { 1 }, sim.Agents.Keys);

        // Nach zwei Sekunden verbindet er neu: eine neue Welt, und sein Volk gehört wieder ihm, sobald er sie sieht
        await Bis(() => b.World != vorher && b.State == OnlineState.Playing, a, b);
        Assert.False(b.IsReconnecting);
        Assert.NotEmpty(b.World.Sim.units);
        b.ReportLoaded();
        await Bis(() => a.Players[1] is { Connected: true, Deputy: false }, a, b);
        Assert.Empty(sim.Agents);
        Assert.False(sim.players[1].Defeated);
    }

    [Fact]
    public async Task Gegner_zeigen_ihr_Zeitalter_und_ihre_Soldatenstufen_sonst_nichts()
    {
        await Server();
        var (a, b) = await Mitten_im_Spiel();
        using var _ = a;
        using var __ = b;
        var server = Simulation();
        Im_Spielfaden(() =>
        {
            server.players[1].Ages.Restore(new AgeProgressState(Age.Castle, null, 0));
            server.players[1].Techs.Restore(new TechProgressState(new List<Tech> { Tech.Loom, Tech.ManAtArms, Tech.Swordsman }, new List<Tech>(), 1));
        });
        await Bis(() => a.World.Sim.players[1].Ages.Current == Age.Castle && b.World.Sim.players[0].Ages.Current == Age.Castle, a, b);
        await Bis(() => a.Players[1].Techs is { Length: 2 }, a, b);

        var beiA = a.World.Sim.players[1];
        Assert.Equal(2, UnitLine.Militia.StageOf(beiA.Techs));
        Assert.False(beiA.Techs.IsResearched(Tech.Loom));   // sieht man niemandem an
        Assert.Null(a.Players[1].Resources);
        Assert.Null(a.Players[1].Population);
        // Das eigene Volk kommt aus dem privaten Stand, vollständig
        Assert.Null(b.Players[1].Techs);
        await Bis(() => b.World.Sim.players[0].Techs.IsResearched(Tech.Loom), a, b);
        Assert.True(b.World.Sim.players[0].Techs.IsResearched(Tech.Swordsman));
        Assert.Equal(Age.Dark, b.World.Sim.players[1].Ages.Current);
    }

    private void Im_Spielfaden(Action tu)
    {
        var lobby = _app.Services.GetService(typeof(Lobby))!;
        var raum = ((System.Collections.IEnumerable)typeof(Lobby).GetField("_rooms", F)!.GetValue(lobby)!).Cast<Room>().Single();
        ((System.Collections.Concurrent.ConcurrentQueue<Action>)typeof(RunningGame).GetField("_inbox", F)!.GetValue(raum.Game)!).Enqueue(tu);
    }

    [Fact]
    public async Task Nach_einem_Absturz_fuehrt_der_Schluessel_zurueck_ins_Spiel()
    {
        await Server();
        var (a, b) = await Mitten_im_Spiel();
        using var _ = a;
        var ziel = new Uri($"ws://127.0.0.1:{_port}/ws");
        // Solange er verbunden ist, wirft ein zweites Spiel mit demselben Schlüssel ihn nicht hinaus
        using (var zweites = new OnlineClient(ziel, "B", returnKey: b.Key))
        {
            await Bis(() => zweites.State == OnlineState.Lobby, a, b, zweites);
            Assert.Equal("B 2", zweites.Name);
            Assert.False(b.IsReconnecting);
        }
        ((CancellationTokenSource)Feld(b, "_stop")).Cancel();   // weg, ohne sich zu verabschieden
        await Bis(() => !a.Players[1].Connected, a);
        using var neu = new OnlineClient(ziel, "B", returnKey: b.Key);
        await Bis(() => neu.State == OnlineState.Playing, a, neu);
        Assert.Equal("B", neu.Name);
        Assert.True(neu.World.IsPlayer);
        await Bis(() => a.Players[1].Connected, a, neu);
    }

    [Fact]
    public async Task Der_Warteraum_im_Menue()
    {
        await Server();
        var (gastgeber, gast) = (Maske("Anna"), Maske("Ben"));
        await Folge(() => Seite(gastgeber) == "Lobby" && Seite(gast) == "Lobby");

        Ruf(gastgeber, "ShowNewGame");
        var entwurf = Feld<RoomDraft>(gastgeber, "_draft");
        while (entwurf.SlotAt(1).Kind != SlotKind.Open) entwurf.NextSlot(1);
        Ruf(gastgeber, "ShowTexts", false);
        Assert.Contains("Warteraum öffnen", Texte(gastgeber));
        Ruf(gastgeber, "StartGame");
        await Folge(() => Seite(gastgeber) == "Room" && Texte(gast).Any(t => t.StartsWith("Beitreten: ")));
        Assert.Contains("Beitreten: Spiel von Anna - Europa, Standard - 1 von 2 Plätzen besetzt", Texte(gast));

        Waehle(gast, "Beitreten: ");
        await Folge(() => Seite(gast) == "Room" && Texte(gastgeber).Contains("Platz 2: Ben - noch nicht bereit - Team 1"));
        Assert.Contains("Platz 1: Anna - Gastgeber - Team 1", Texte(gast));
        Assert.DoesNotContain("Spiel starten", Texte(gast));
        Waehle(gast, "Ich bin bereit");
        await Folge(() => Texte(gastgeber).Contains("Platz 2: Ben - bereit - Team 1"));

        // Zurück: Ben steht wieder in der Lobby, sein Platz ist frei
        Ruf(gast, "OnCancel", Microsoft.Xna.Framework.PlayerIndex.One);
        await Folge(() => Seite(gast) == "Lobby" && Texte(gastgeber).Contains("Platz 2: offen für einen Mitspieler - Team 1"));
        Waehle(gastgeber, "Platz 2");
        await Folge(() => Texte(gastgeber).Any(t => t.StartsWith("Platz 2: KI")));
        Feld<OnlineClient>(gastgeber, "_client").Dispose();
        Feld<OnlineClient>(gast, "_client").Dispose();

        OnlineScreen Maske(string name)
        {
            // Ausdrücklich ohne Passwort: Sonst übernimmt die Maske das zuletzt getippte (statisch gemerkt),
            // und tippte ZuschauerTests vorher das Admin-Passwort, lehnte dieser Server ab, er hat keinen Admin
            var m = new OnlineScreen($"127.0.0.1:{_port}", "");
            Feld<TextEntry>(m, "_name").Paste(name);
            Ruf(m, "Login");
            return m;
        }
        async Task Folge(Func<bool> soweit)
        {
            for (int i = 0; i < 800 && !soweit(); i++, await Task.Delay(10))
                foreach (var m in new[] { gastgeber, gast })
                {
                    Ruf(m, "Follow");
                    Ruf(m, "ShowTexts", false);
                }
            Assert.True(soweit(), string.Join(" | ", Texte(gastgeber)) + " // " + string.Join(" | ", Texte(gast)));
        }
    }

    private static object? Ruf(OnlineScreen m, string name, params object?[] werte)
        => typeof(OnlineScreen).GetMethod(name, F, werte.Select(w => w!.GetType()).ToArray())!.Invoke(m, werte);
    private static T Feld<T>(OnlineScreen m, string name) => (T)typeof(OnlineScreen).GetField(name, F)!.GetValue(m)!;
    private static string Seite(OnlineScreen m) => typeof(OnlineScreen).GetField("_page", F)!.GetValue(m)!.ToString()!;
    private static IList<MenuEntry> Eintraege(OnlineScreen m) => (IList<MenuEntry>)typeof(MenuScreen).GetProperty("MenuEntries", F)!.GetValue(m)!;
    private static List<string> Texte(OnlineScreen m) => Eintraege(m).Select(e => e.Text).ToList();
    private static void Waehle(OnlineScreen m, string anfang)
        => Eintraege(m).Single(e => e.Enabled && e.Text.StartsWith(anfang)).OnSelectEntry(Microsoft.Xna.Framework.PlayerIndex.One);
}
