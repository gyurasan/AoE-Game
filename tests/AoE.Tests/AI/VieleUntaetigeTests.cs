using AoE.Core.Ai;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Viele Dorfbewohner werden auf einmal frei (Felder ruhen im Winter, eine Quelle versiegt, volle Bevölkerung):
/// die KI verteilt sie über mehrere Takte. Vorher wuchs der Aufwand im Quadrat - 200 Untätige hielten das Spiel
/// über zwei Sekunden an (Messung 2026-12-18).
/// </summary>
public class VieleUntaetigeTests
{
    [Fact]
    public void Hundert_Untaetige_kosten_einen_Takt_nicht_hundertmal_so_viel()
    {
        var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0), PopulationCount = 100, PopulationCapacity = 100 };
        for (int i = 0; i < 100; i++) w.AddVillager(4 + i % 10, 4 + i / 10);
        w.AddSource(Resource.Food, 6, 6);
        w.AddSource(Resource.Wood, 10, 10);
        var ai = new EconomyAi(); var ctx = new AiContext(1);

        ai.Tick(w, w, 0.5f, ctx);
        Assert.InRange(w.SourceQueries, 1, 2000);

        // wer Arbeit hat, ist nicht mehr frei; nach wenigen Takten haben alle welche
        int takte = 1;
        for (; takte < 12 && w.AllUnits.Count > 1; takte++)
        {
            w.AllUnits.RemoveAll(u => w.Log.Any(l => l.StartsWith($"gather({u.Id},")));
            ai.Tick(w, w, 0.5f, ctx);
        }
        w.AllUnits.RemoveAll(u => w.Log.Any(l => l.StartsWith($"gather({u.Id},")));
        Assert.InRange(w.AllUnits.Count, 0, 1);   // höchstens der Kundschafter
    }

    [Fact]
    public void Wenige_bekommen_wie_bisher_alle_im_selben_Takt_Arbeit()
    {
        var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0), PopulationCount = 12, PopulationCapacity = 12 };
        for (int i = 0; i < 12; i++) w.AddVillager(4 + i % 4, 4 + i / 4);
        w.AddSource(Resource.Food, 6, 6);
        w.AddSource(Resource.Wood, 10, 10);
        new EconomyAi().Tick(w, w, 0.5f, new AiContext(1));
        Assert.InRange(w.Log.Count(l => l.StartsWith("gather(")), 11, 12);
    }
}
