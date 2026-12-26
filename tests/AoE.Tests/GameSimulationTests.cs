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
}
