using AoE.Core.Ai;
using AoE.Core.Entities;
using AgeOfEvolutions.Core.AI;
using Xunit;

namespace AoE.Tests.AI;

/// <summary>
/// Wiking-Partie 2026-12-25: Die KI stand mit 33 Soldaten 20 Minuten auf ihrer Insel, die Welle hing in der
/// Überfahrt fest. Und Nachschub löste im selben Takt einen Rückzug aus („nur noch 7 von 31“).
/// </summary>
public class UeberfahrtTests
{
    private static void Setze(FakeWorld w, int id, int x, int y, UnitStateKind state = UnitStateKind.Idle)
    {
        int k = w.AllUnits.FindIndex(u => u.Id == id);
        var u = w.AllUnits[k];
        w.AllUnits[k] = new UnitSnapshot { Id = u.Id, Owner = u.Owner, Kind = u.Kind, State = state, X = x, Y = y, Health = u.Health, MaxHealth = u.MaxHealth };
    }

    /// <summary>Takte zu je 0,5 s; die Befehle führt niemand aus (die Einheiten warten auf das Schiff).</summary>
    private static void Takte(ArmyCommander army, FakeWorld w, AiContext ctx, double seconds)
    {
        for (double t = 0; t < seconds; t += 0.5)
        {
            ctx.Time += 0.5;
            army.Tick(w, w, ctx);
        }
    }

    /// <summary>Ab Spalte 30 liegt die Insel des Gegners; die Welle wartet auf die Überfahrt.</summary>
    private static (ArmyCommander Army, FakeWorld W, AiContext Ctx, List<string> Log) Ueberfahrt()
    {
        var w = new FakeWorld { SplitLandAt = 30 };
        w.AddBuilding(BuildingType.TownCenter, 4, 4, complete: true);
        w.AddEnemy(new EnemyInfo(50, 50, IsBuilding: true, Health: 500));
        for (int i = 0; i < 12; i++) w.AddSoldier(8 + i % 4, 8 + i / 4, UnitKind.Militia);
        var army = new ArmyCommander(AiProfile.Sparta);
        var log = new List<string>();
        var ctx = new AiContext(1) { Log = log.Add };
        for (int i = 0; i < 200 && army.Phase != ArmyPhase.Cross; i++) Takte(army, w, ctx, 0.5);
        Assert.Equal(ArmyPhase.Cross, army.Phase);
        return (army, w, ctx, log);
    }

    [Fact]
    public void Wer_beim_Anlegen_noch_an_Bord_ist_ist_kein_Brueckenkopf()
    {
        var (army, w, ctx, _) = Ueberfahrt();
        // das Schiff liegt an der Küste drüben: die Kachel zählt zur Insel, ist aber Wasser
        w.BlockWalk(31, 20);
        int erster = army.Wave.Min();
        Setze(w, erster, 31, 20);
        w.Log.Clear();
        Takte(army, w, ctx, 10);
        Assert.DoesNotContain(w.Log, l => l.EndsWith(",31,20)"));

        // erst an Land ist er der Brückenkopf, und die anderen fahren zu ihm
        Setze(w, erster, 33, 20);
        Takte(army, w, ctx, 10);
        Assert.Contains(w.Log, l => l.EndsWith(",33,20)"));
    }

    [Fact]
    public void Faellt_der_Brueckenkopf_und_kommt_niemand_nach_endet_die_Welle()
    {
        var (army, w, ctx, log) = Ueberfahrt();
        int erster = army.Wave.Min();
        Setze(w, erster, 33, 20);
        Takte(army, w, ctx, 2);
        Setze(w, erster, 33, 20, UnitStateKind.Dead);
        Takte(army, w, ctx, ArmyCommander.CrossGiveUpSeconds + 5);
        Assert.Contains(log, l => l.Contains("keine Überfahrt"));
    }

    [Fact]
    public void Nachschub_loest_keinen_Rueckzug_aus()
    {
        var w = new FakeWorld();
        w.AddBuilding(BuildingType.TownCenter, 4, 4, complete: true);
        w.AddEnemy(new EnemyInfo(50, 50, IsBuilding: true, Health: 500));
        for (int i = 0; i < 6; i++) w.AddSoldier(8 + i % 3, 8 + i / 3, UnitKind.Militia);
        var army = new ArmyCommander(AiProfile.Sparta);
        var log = new List<string>();
        var ctx = new AiContext(1) { Log = log.Add };
        for (int i = 0; i < 200 && army.Phase != ArmyPhase.March; i++) Takte(army, w, ctx, 0.5);
        Assert.Equal(ArmyPhase.March, army.Phase);
        Assert.Equal(5, army.Wave.Count);

        // 14 Neue: 5 + 14 = 19 leben alle - vorher galten nur die 5 alten als lebend, und 5 < 35 % von 19
        for (int i = 0; i < 14; i++) w.AddSoldier(8 + i % 4, 11 + i / 4, UnitKind.Militia);
        Takte(army, w, ctx, 2);
        Assert.Contains(log, l => l.StartsWith("NACHSCHUB"));
        Assert.DoesNotContain(log, l => l.StartsWith("RÜCKZUG"));
        Assert.Equal(19, army.Wave.Count);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(8, 2)]
    [InlineData(14, 3)]
    [InlineData(30, 4)]
    [InlineData(33, 5)]
    [InlineData(200, 5)]
    public void Transporter_nach_Armeegroesse(int soldaten, int schiffe)
        => Assert.Equal(schiffe, AiFerry.TransportsFor(soldaten));
}
