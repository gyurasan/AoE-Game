using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Server;
using Microsoft.AspNetCore.Builder;
using Xunit;
using Resource = AoE.Core.Entities.Resource;

namespace AoE.Tests;

/// <summary>Ein echter Server mit mehreren Clients und Teams (docs/Plan-Koop.md).</summary>
public abstract class KoopNetz : IAsyncLifetime
{
    protected const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    private readonly int _port = ZuschauerTests.FreierPort();
    protected WebApplication _app = null!;

    public Task InitializeAsync()
    {
        _app = ServerApp.Build(new ServerOptions { HttpPort = _port }, Array.Empty<string>());
        return _app.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
    }

    protected static async Task Bis(Func<bool> soweit, params OnlineClient[] alle)
    {
        for (var ende = DateTime.UtcNow.AddSeconds(25); !soweit(); await Task.Delay(15))
        {
            Assert.True(DateTime.UtcNow < ende, string.Join("; ", alle.Select(c => $"{c.Name}: {c.State}, {c.Message}")));
            foreach (var c in alle)
            {
                c.Advance(0.016f);
                if (c.State == OnlineState.Playing) c.ReportLoaded();
            }
        }
    }

    private async Task<OnlineClient> Verbinde(string name)
    {
        var c = new OnlineClient(new Uri($"ws://127.0.0.1:{_port}/ws"), name);
        await Bis(() => c.State == OnlineState.Lobby, c);
        return c;
    }

    private Room Raum()
    {
        var lobby = _app.Services.GetService(typeof(Lobby))!;
        return ((System.Collections.IEnumerable)typeof(Lobby).GetField("_rooms", F)!.GetValue(lobby)!).Cast<Room>().Single();
    }

    protected GameSimulation Simulation() => (GameSimulation)typeof(RunningGame).GetField("_sim", F)!.GetValue(Raum().Game)!;

    /// <summary>Die Plätze der Reihe nach; negativ: KI in diesem Team, sonst ein Mensch.</summary>
    protected static RoomSettings Raum(params int[] teams)
    {
        var s = new RoomDraft("Zusammen", MapStyle.Europa, MapSize.Standard, new AgeOfEvolutionsSettings()).ToSettings();
        return s with { Slots = s.Slots.Select((_, i) => i >= teams.Length ? new Slot(SlotKind.Closed)
            : new Slot(teams[i] < 0 ? SlotKind.Ai : SlotKind.Open, 0, Math.Abs(teams[i]))).ToArray() };
    }

    protected async Task<OnlineClient[]> Warteraum(RoomSettings raum, params string[] namen)
    {
        var alle = new List<OnlineClient>();
        foreach (string n in namen) alle.Add(await Verbinde(n));
        var c = alle.ToArray();
        c[0].Create(raum);
        await Bis(() => c.All(x => x.State == OnlineState.Room || x.Rooms.Count == 1) && c[0].State == OnlineState.Room, c);
        for (int i = 1; i < c.Length; i++)
        {
            c[i].Join(c[i].Rooms[0].Id);
            int k = i;
            await Bis(() => c[k].State == OnlineState.Room, c);
            c[i].SetReady(true);
        }
        await Bis(() => c[0].Room.Members.Count(m => m.IsReady) >= c.Length - 1, c);
        return c;
    }

    protected async Task<OnlineClient[]> Spiel(RoomSettings raum, params string[] namen)
    {
        var c = await Warteraum(raum, namen);
        c[0].Start();
        await Bis(() => c.All(x => x.State == OnlineState.Playing && x.HasBegun), c);
        return c;
    }

    /// <summary>Im Takt des Servers, damit sich nichts in die Quere kommt.</summary>
    protected void Gib_auf(GameSimulation sim, int wer)
        => ((System.Collections.Concurrent.ConcurrentQueue<Action>)typeof(RunningGame).GetField("_inbox", F)!.GetValue(Raum().Game)!).Enqueue(() => sim.Surrender(wer));
}

/// <summary>Zwei Menschen im selben Team über einen echten Server.</summary>
public class KoopNetzTests : KoopNetz
{
    [Fact]
    public async Task Partner_sehen_dasselbe_schicken_Rohstoffe_und_schreiben_sich()
    {
        var c = await Spiel(Raum(1, 1, 2, -2), "Anna", "Ben", "Cleo");
        var (anna, ben, cleo) = (c[0], c[1], c[2]);
        // Jeder ist bei sich Spieler 0
        Assert.True(anna.World.Sim.Allied(0, 1));
        Assert.False(anna.World.Sim.Allied(0, 2));
        Assert.True(ben.World.Sim.Allied(0, 1));
        Assert.False(ben.World.Sim.Allied(0, 2));
        Assert.True(cleo.World.Sim.Allied(0, 3));
        Assert.False(cleo.World.Sim.Allied(0, 1));
        await Bis(() => anna.World.Sim.TownCenterOf(1) != null && ben.World.Sim.TownCenterOf(1) != null, c);
        var tc = anna.World.Sim.TownCenterOf(1);
        Assert.True(anna.World.Sim.tileMap.IsTileVisible(tc.X, tc.Y, 0));
        Assert.Null(cleo.World.Sim.TownCenterOf(1));

        // Ben ist auf dem Server Spieler 1, in seiner Welt aber Spieler 0
        var sim = Simulation();
        int vorher = sim.players[0].Resources[Resource.Stone];
        ben.Send(new Command.SendResources(0, 1, Resource.Stone, 50));
        await Bis(() => sim.players[0].Resources[Resource.Stone] == vorher + 50, c);

        ben.Say("  Hilf mir\nbei der 🏰 ");
        await Bis(() => anna.Talk.Count == 1 && ben.Talk.Count == 1, c);
        Assert.Equal((1, "Ben", "Hilf mir bei der 🏰"), (anna.Talk[0].Owner, anna.Talk[0].Name, anna.Talk[0].Text));
        Assert.Equal(0, ben.Talk[0].Owner);
        ben.Say(new string('x', 5000));
        await Bis(() => anna.Talk.Count == 2, c);
        Assert.Equal(Protocol.MAX_CHAT, anna.Talk[1].Text.Length);
        for (int i = 0; i < 20; i++) ben.Say("Nachricht " + i);
        await Bis(() => ben.Talk.Any(t => t.Name == ""), c);
        Assert.True(anna.Talk.Count <= 6);
        Assert.Empty(cleo.Talk);
        foreach (var x in c) x.Dispose();
    }

    [Fact]
    public async Task Das_Spiel_geht_weiter_solange_ein_KI_Partner_lebt_und_alle_gewinnen_zusammen()
    {
        var c = await Spiel(Raum(1, -1, -2), "Anna");
        var (anna, sim) = (c[0], Simulation());
        Gib_auf(sim, 0);
        await Bis(() => anna.World.Sim.players[0].Defeated, c);
        Assert.Null(anna.Winner);
        var gegner = sim.TownCenterOf(2);
        Assert.False(anna.World.Sim.tileMap.IsTileVisible(gegner.X, gegner.Y, 0));   // sonst verriete man dem Team die Karte
        Gib_auf(sim, 2);
        await Bis(() => anna.Winner != null, c);
        Assert.True(anna.World.Sim.Allied(anna.Winner!.Value, 0));
        anna.Dispose();
    }

    [Fact]
    public async Task Verlaesst_der_letzte_Mensch_das_Spiel_spielt_sein_KI_Partner_nicht_allein_weiter()
    {
        var c = await Spiel(Raum(1, -1, -2), "Anna");
        c[0].Dispose();   // Aufgeben und verlassen
        var lobby = (Lobby)_app.Services.GetService(typeof(Lobby))!;
        for (var ende = DateTime.UtcNow.AddSeconds(15); lobby.Status().Rooms.Any(r => r.State == RoomState.Running); await Task.Delay(25))
            Assert.True(DateTime.UtcNow < ende, "das Spiel läuft ohne Menschen weiter");
    }

    [Fact]
    public async Task Ohne_Gegner_startet_nichts_und_Unsinn_wird_abgelehnt()
    {
        var c = await Warteraum(Raum(1, 1), "Anna", "Ben");
        c[0].Start();
        await Bis(() => c[0].Message != null, c);
        Assert.Equal("Alle sind im selben Team, es fehlt ein Gegner", c[0].Message);
        // Ein anderes Team für Ben: Er muss neu zustimmen
        c[0].Update(c[0].Room.Settings with { Slots = c[0].Room.Settings.Slots.Select((s, i) => i == 1 ? s with { Team = 2 } : s).ToArray() });
        await Bis(() => c[0].Room.Settings.Slots[1].Team == 2 && c[0].Room.Members.All(m => !m.IsReady), c);
        Assert.ThrowsAny<Exception>(() => Room.Checked(Raum(1, 9), "x"));
        foreach (var x in c) x.Dispose();
    }
}
