using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using AoE.Core.Ai;
using AoE.Core.Economy;
using Xunit;

namespace AoE.Tests;

/// <summary>Die Spielwelt ohne Bildschirm (Netzwerkspiel, Etappe 1).</summary>
public class GameSimulationTests
{
    private const BindingFlags Alle = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                                      | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly string[] Verboten =
    {
        "Microsoft.Xna.Framework.Graphics", "Microsoft.Xna.Framework.Audio", "Microsoft.Xna.Framework.Media",
        "Microsoft.Xna.Framework.Input", "Microsoft.Xna.Framework.Content", "AgeOfEvolutions.Core.Audio",
        "AgeOfEvolutions.Core.Screens", "AgeOfEvolutions.Screens", "AgeOfEvolutions.ScreenManagers",
    };

    private static IEnumerable<Type> MitVerschachtelten(Type t)
        => t.GetNestedTypes(Alle).SelectMany(MitVerschachtelten).Prepend(t);

    private static IEnumerable<Type> Zerlegt(Type t)
        => t.HasElementType ? Zerlegt(t.GetElementType()!)
            : t.IsGenericType ? t.GetGenericArguments().SelectMany(Zerlegt).Append(t) : new[] { t };

    [Fact]
    public void Simulation_kennt_weder_Grafik_noch_Klang_noch_Eingabe()
    {
        var typen = MitVerschachtelten(typeof(GameSimulation)).Concat(MitVerschachtelten(typeof(SimEvent)));
        var funde = new List<string>();
        foreach (var typ in typen)
        {
            var benutzt = typ.GetFields(Alle).Select(f => (Ort: f.Name, Typ: f.FieldType)).ToList();
            foreach (var m in typ.GetMethods(Alle).Cast<MethodBase>().Concat(typ.GetConstructors(Alle)))
            {
                benutzt.AddRange(m.GetParameters().Select(p => (m.Name, p.ParameterType)));
                if (m is MethodInfo mi) benutzt.Add((m.Name, mi.ReturnType));
                if (m.GetMethodBody() is { } rumpf)
                    benutzt.AddRange(rumpf.LocalVariables.Select(v => (m.Name, v.LocalType)));
            }
            funde.AddRange(benutzt.Where(b => Zerlegt(b.Typ).Any(t => Verboten.Contains(t.Namespace)))
                .Select(b => $"{typ.Name}.{b.Ort}: {b.Typ}"));
        }
        Assert.True(funde.Count == 0, string.Join("\n", funde.Distinct()));
    }

    [Fact]
    public void Eine_Partie_laeuft_ohne_Bildschirm()
    {
        var sim = new GameSimulation(MapSize.Test);
        sim.NewWorld(64, 64, 3, StartingCapital.Normal, 20);
        sim.EnterWorld();
        for (int i = 0; i < 3; i++)
            sim.ActivateAi(new EconomyAi(AiProfile.Standard), i);
        int leute = sim.units.Count;

        for (int i = 0; i < 20 * 180; i++)   // drei Minuten im Takt des Servers
            sim.Step(0.05f);

        Assert.InRange(sim.GameSeconds, 179.9, 180.1);
        Assert.False(sim.GameOver);
        Assert.True(sim.units.Count > leute, "niemand wurde ausgebildet");
        Assert.All(Enumerable.Range(0, 3), i => Assert.True(sim.tileMap.Buildings.Count(b => b.OwnerId == i) > 1, $"Spieler {i} hat nichts gebaut"));
    }

    [Fact]
    public void Spielstand_laesst_sich_ohne_Bildschirm_speichern_und_laden()
    {
        var sim = new GameSimulation(MapSize.Test, MapStyle.Wiking);
        sim.NewWorld(64, 64, 2, StartingCapital.Reich, 20);
        sim.EnterWorld();
        for (int i = 0; i < 200; i++)
            sim.Step(0.05f);

        string json = SaveGameStore.Serialize(sim.CaptureWorld());
        var geladen = new GameSimulation(MapSize.Test, MapStyle.Wiking);
        geladen.RestoreWorldState(SaveGameStore.Deserialize(json));
        geladen.EnterWorld();

        Assert.Equal(json, SaveGameStore.Serialize(geladen.CaptureWorld()));
        Assert.Equal(sim.GameSeconds, geladen.GameSeconds);
        Assert.Equal(sim.players.Select(p => p.PopulationCount), geladen.players.Select(p => p.PopulationCount));
    }

    /// <summary>Der Server rechnet mit 20 Schritten je Sekunde, der Einzelspieler mit jedem Bild: es muss dasselbe Spiel sein.</summary>
    [Theory]
    [InlineData(1f / 60f)]
    [InlineData(0.05f)]
    public void Bauen_Ausbilden_und_Laufen_dauern_in_jedem_Takt_gleich_lang(float dt)
    {
        var (haus, mann, weg) = Ablauf(dt);
        var (haus60, mann60, weg60) = Ablauf(1f / 60f);
        Assert.InRange(haus, haus60 - 0.3, haus60 + 0.3);
        Assert.InRange(mann, mann60 - 0.1, mann60 + 0.1);
        Assert.InRange(weg, weg60 - 0.2, weg60 + 0.2);
    }

    private static (double Haus, double Mann, double Weg) Ablauf(float dt)
    {
        var sim = new GameSimulation(MapSize.Test);
        TestSaat.Mit(4711, () => sim.NewWorld(64, 64, 2, StartingCapital.Reich, 0));
        sim.EnterWorld();
        sim.tileMap.UpdateFogOfWarForPlayer(0, sim.units);
        var tc = sim.TownCenterOf(0);
        var leute = sim.units.Where(u => u.OwnerId == 0 && u.Type == UnitType.Villager).ToList();
        // Zwei Plätze um das Stadtzentrum: einer für das Haus, einer als Ziel des Läufers
        var platz = (from r in Enumerable.Range(4, 20) from dx in Enumerable.Range(-r, 2 * r + 1) from dy in Enumerable.Range(-r, 2 * r + 1)
                     where Math.Max(Math.Abs(dx), Math.Abs(dy)) == r
                     let c = new Microsoft.Xna.Framework.Vector2(tc.X + dx, tc.Y + dy)
                     where sim.CanPlace(0, AoE.Core.Entities.BuildingType.House, c)
                     select c).ToList();
        Assert.Equal(1, sim.Apply(new Command.Train(0, tc.NetId, UnitType.Villager)));
        Assert.Equal(1, sim.Apply(new Command.Build(0, AoE.Core.Entities.BuildingType.House, (int)platz[0].X, (int)platz[0].Y, new[] { leute[0].NetId })));
        var haus = sim.tileMap.Buildings[^1];
        Assert.Equal(1, sim.Apply(new Command.Order(0, new[] { leute[1].NetId }, (int)platz[^1].X, (int)platz[^1].Y)));
        double tHaus = -1, tMann = -1, tWeg = -1;
        int zahl = sim.units.Count(u => u.OwnerId == 0);
        while (sim.GameSeconds < 120 && (tHaus < 0 || tMann < 0 || tWeg < 0))
        {
            sim.Step(dt);
            if (tHaus < 0 && haus.IsComplete) tHaus = sim.GameSeconds;
            if (tMann < 0 && sim.units.Count(u => u.OwnerId == 0) > zahl) tMann = sim.GameSeconds;
            if (tWeg < 0 && leute[1].State != AoE.Core.Entities.UnitState.Moving) tWeg = sim.GameSeconds;
        }
        Assert.True(tHaus > 0 && tMann > 0 && tWeg > 0, $"nicht fertig: Haus {tHaus}, Mann {tMann}, Weg {tWeg}");
        return (tHaus, tMann, tWeg);
    }

    [Fact]
    public void Ein_Zweikampf_dauert_in_jedem_Takt_gleich_lang()
    {
        static double Kampf(float dt)
        {
            var sim = new GameSimulation(MapSize.Test);
            TestSaat.Mit(4711, () => sim.NewWorld(64, 64, 2, StartingCapital.Reich, 0));
            sim.EnterWorld();
            sim.tileMap.RevealTo(0);
            var tc = sim.TownCenterOf(0);
            var platz = (from r in Enumerable.Range(4, 20) from dx in Enumerable.Range(-r, 2 * r + 1) from dy in Enumerable.Range(-r, 2 * r + 1)
                         let c = new Microsoft.Xna.Framework.Vector2(tc.X + dx, tc.Y + dy)
                         where sim.CanPlace(0, AoE.Core.Entities.BuildingType.House, c)
                         select c).First();
            var kaempfer = new[] { 0, 1 }.Select(o =>
            {
                var u = sim.tileMap.AddUnit(UnitType.Militia, (int)platz.X + o, (int)platz.Y, o);
                sim.players[o].AddUnit(u);
                return u;
            }).ToArray();
            Assert.Equal(1, sim.Apply(new Command.AttackUnit(0, new[] { kaempfer[0].NetId }, kaempfer[1].NetId)));
            while (sim.GameSeconds < 60 && kaempfer.All(sim.units.Contains)) sim.Step(dt);
            Assert.False(kaempfer.All(sim.units.Contains), "nach 60 s steht noch keiner als Sieger fest");
            return sim.GameSeconds;
        }
        double bild = Kampf(1f / 60f), server = Kampf(0.05f);
        Assert.InRange(server, bild * 0.9 - 0.2, bild * 1.1 + 0.2);
    }
}
