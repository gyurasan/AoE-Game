using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Core.Settings;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using Xunit;
using UnitState = AoE.Core.Entities.UnitState;

namespace AoE.Tests;

/// <summary>
/// Nutzer 2026-12-26: „der Dorbewohner bewegt sich sehr schnell aber nicht von der Stelle“. Der Server rechnet 20 Schritte je Sekunde;
/// mit schnellem Tempo war ein Schritt länger als der Abstand, ab dem ein Wegpunkt als erreicht gilt, und die Figur sprang ewig darüber.
/// </summary>
public class LaufschrittTests
{
    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    [InlineData(3f)]
    public void Auch_mit_grossen_Schritten_kommt_jeder_an(float tempo)
    {
        var sim = new GameSimulation(MapSize.Standard, MapStyle.Europa) { EndsWithViewer = false, _unitSpeed = tempo };
        TestSaat.Mit(3, () => sim.NewWorld(120, 68, 2, StartingCapital.Normal, 0));
        sim.EnterWorld();
        var map = sim.tileMap;
        map.RevealTo(0);   // durch Unbekanntes plant ein Laufbefehl absichtlich hindurch
        var laeufer = sim.units.First(u => u.OwnerId == 0);
        var tc = sim.TownCenterOf(0);
        var zufall = new Random(7);
        int gelaufen = 0;
        for (int i = 0; i < 400; i++)
        {
            int x = tc.X + zufall.Next(-9, 13), y = tc.Y + zufall.Next(-9, 13);
            if (!map.IsWalkable(x, y)) continue;
            var ziel = map.GridToWorld(new Vector2(x, y)) + new Vector2(zufall.Next(-14, 15), zufall.Next(-14, 15));
            var weg = map.FindPath(laeufer.Position, ziel);
            if (weg.Count == 0) continue;
            float laenge = Vector2.Distance(laeufer.Position, weg[0]) + weg.Zip(weg.Skip(1), Vector2.Distance).Sum();
            (laeufer.Job, laeufer.TargetPosition, laeufer.Path, laeufer.State) = (null, ziel, weg, UnitState.Moving);
            float hoechstens = laenge / (laeufer.MovementSpeed * 40 * tempo) * 1.5f + 2f;   // Sekunden
            var start = laeufer.Position;
            int schritte = 0;
            while (!sim.StepAlongPath(laeufer, 0.05f))
                Assert.True(++schritte * 0.05f < hoechstens, $"Tempo {tempo}, Lauf {i}: von {start} nach {ziel} hängt bei {laeufer.Position}, nächster Punkt {laeufer.Path.FirstOrDefault()}");
            Assert.True(Vector2.Distance(laeufer.Position, ziel) < 24f);
            gelaufen++;
        }
        Assert.True(gelaufen > 100, $"nur {gelaufen} Läufe");
    }

    /// <summary>Der gemeldete Fall: voll beladen an der Hauswand entlang zur Tür, wo kein Wegpunkt übersprungen wird.</summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    [InlineData(2.4f)]   // 200 % auf einer Straße
    [InlineData(3f)]
    public void Mit_voller_Last_kommt_jeder_an_der_Tuer_an(float tempo)
    {
        var sim = new GameSimulation(MapSize.Standard, MapStyle.Europa) { EndsWithViewer = false, _unitSpeed = tempo };
        TestSaat.Mit(3, () => sim.NewWorld(120, 68, 2, StartingCapital.Normal, 0));
        sim.EnterWorld();
        var map = sim.tileMap;
        map.RevealTo(0);
        var traeger = sim.units.First(u => u.OwnerId == 0);
        var tc = sim.TownCenterOf(0);
        int zeile = tc.Y + tc.Height, haengt = 0, laeufe = 0;
        for (int px = 0; px < 160; px++)
        {
            var start = new Vector2((tc.X + tc.Width - 1) * map.TileSize + px, (zeile + 0.5f) * map.TileSize);
            if (!map.IsWalkable((int)start.X / map.TileSize, zeile)) continue;
            traeger.Position = start;
            traeger.Job = GatherJob.FromState(new GatherJobState(0, AoE.Core.Entities.Resource.Gold, new(tc.X + 8, zeile), new(tc.X + 1, zeile), GatherPhase.ToDropOff, 10, 0f));
            sim.FollowJob(traeger);
            int schritte = 0;
            while (traeger.State == UnitState.Returning && !sim.StepAlongPath(traeger, 0.05f) && schritte < 400)
                schritte++;
            laeufe++;
            haengt += schritte >= 400 ? 1 : 0;
        }
        Assert.True(laeufe > 60 && haengt == 0, $"Tempo {tempo}: {haengt} von {laeufe} kamen nie an");
    }
}
