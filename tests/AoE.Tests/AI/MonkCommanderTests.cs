using System.Collections.Generic;
using System.Linq;
using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests.AI;

/// <summary>
/// Der Computergegner und seine Mönche (F16): Kloster ab der Ritterzeit, Mönche je Stufe, Reliquien
/// holen, hinter der Armee bleiben, Klosterforschungen zuletzt.
/// </summary>
public class MonkCommanderTests
{
    // Dorf bei (10, 10), fertiges Kloster, Ritterzeit
    private static FakeWorld Welt(bool kloster = true)
    {
        var w = new FakeWorld { Age = Age.Castle, PopulationCapacity = 60, PopulationCount = 20 };
        w.TownCenter = w.AddBuilding(BuildingType.TownCenter, 8, 8, complete: true);
        if (kloster)
            w.AddBuilding(BuildingType.Monastery, 14, 8, complete: true);
        return w;
    }

    private static MonkSnapshot Moench(int id, int x, int y, bool idle = true, bool traegt = false, (int, int)? holt = null)
        => new() { Id = id, X = x, Y = y, Idle = idle, CarriesRelic = traegt, FetchesRelic = holt };

    private static List<string> Takt(FakeWorld w, MonkCommander m, AiContext ctx, double zeit)
    {
        w.Log.Clear();
        ctx.Time = zeit;
        m.Tick(w, w, ctx);
        return w.Log.ToList();
    }

    [Fact]
    public void Der_naechste_freie_Moench_holt_die_Reliquie()
    {
        var w = Welt();
        w.AllMonks.AddRange(new[] { Moench(1, 10, 12), Moench(2, 25, 10), Moench(3, 29, 11, idle: false), Moench(4, 30, 10, traegt: true) });
        w.Relics.Add((30, 10));
        var log = Takt(w, new MonkCommander(AiProfile.Standard), new AiContext(), 1);
        Assert.Contains("move(2,30,10)", log);
        Assert.Single(log, l => l.EndsWith(",30,10)"));
    }

    [Fact]
    public void Jede_Reliquie_bekommt_nur_einen_Moench_und_jeder_Moench_nur_eine()
    {
        var w = Welt();
        w.AllMonks.AddRange(new[] { Moench(1, 12, 12), Moench(2, 13, 12), Moench(3, 11, 12) });
        w.Relics.AddRange(new[] { (18, 12), (12, 40) });
        var log = Takt(w, new MonkCommander(AiProfile.Standard), new AiContext(), 1);
        Assert.Contains("move(2,18,12)", log);      // die nähere zuerst, vom nächsten
        Assert.Contains("move(1,12,40)", log);
        Assert.Equal(2, log.Count);
    }

    [Fact]
    public void Holt_sie_schon_einer_oder_gibt_es_kein_Kloster_geht_niemand()
    {
        var w = Welt();
        w.AllMonks.AddRange(new[] { Moench(1, 12, 12), Moench(2, 20, 12, idle: false, holt: (30, 12)) });
        w.Relics.Add((30, 12));
        Assert.Empty(Takt(w, new MonkCommander(AiProfile.Standard), new AiContext(), 1));

        var ohne = Welt(kloster: false);
        ohne.AllMonks.Add(Moench(1, 12, 12));
        ohne.Relics.Add((20, 12));
        ohne.AddBuilding(BuildingType.Monastery, 14, 8, complete: false);
        Assert.Empty(Takt(ohne, new MonkCommander(AiProfile.Standard), new AiContext(), 1));
    }

    [Fact]
    public void Nach_einem_vergeblichen_Versuch_wartet_die_Reliquie_eine_Minute()
    {
        var w = Welt();
        w.AllMonks.Add(Moench(1, 12, 12));
        w.Relics.Add((20, 12));
        var m = new MonkCommander(AiProfile.Standard);
        var ctx = new AiContext();
        Assert.Single(Takt(w, m, ctx, 1));
        Assert.Empty(Takt(w, m, ctx, 2));       // im Takt
        Assert.Empty(Takt(w, m, ctx, 10));      // steht noch da: kein Weg
        Assert.Single(Takt(w, m, ctx, 62));
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(9, false)]
    public void Neben_Feinden_holt_niemand_eine_Reliquie(int abstand, bool gefahr)
    {
        foreach (var feind in new[]
        {
            new EnemyInfo(30 + abstand, 12, IsBuilding: false, Health: 40, Kind: UnitKind.Militia),
            new EnemyInfo(30, 12 + abstand, IsBuilding: false, Health: 30, Kind: UnitKind.Monk),
            new EnemyInfo(30 - abstand, 12, IsBuilding: true, Health: 900, IsArmed: true),
        })
        {
            var w = Welt();
            w.AllMonks.Add(Moench(1, 12, 12));
            w.Relics.Add((30, 12));
            w.AddEnemy(feind);
            Assert.Equal(gefahr ? 0 : 1, Takt(w, new MonkCommander(AiProfile.Standard), new AiContext(), 1).Count);
        }
    }

    [Fact]
    public void Dorfbewohner_und_unbewaffnete_Gebaeude_schrecken_nicht_ab()
    {
        var w = Welt();
        w.AllMonks.Add(Moench(1, 12, 12));
        w.Relics.Add((30, 12));
        w.AddEnemy(new EnemyInfo(31, 12, IsBuilding: false, Health: 25, Kind: UnitKind.Villager));
        w.AddEnemy(new EnemyInfo(30, 14, IsBuilding: true, Health: 500));
        Assert.Equal(new[] { "move(1,30,12)" }, Takt(w, new MonkCommander(AiProfile.Standard), new AiContext(), 1));
    }

    [Fact]
    public void Auf_einer_anderen_Insel_bleibt_sie_liegen()
    {
        var w = Welt();
        w.AllMonks.Add(Moench(1, 12, 12));
        w.Relics.Add((40, 12));
        w.SplitLandAt = 30;
        Assert.Empty(Takt(w, new MonkCommander(AiProfile.Standard), new AiContext(), 1));
    }

    [Fact]
    public void Ist_die_Armee_unterwegs_bleiben_die_Moenche_hinter_ihr()
    {
        var w = Welt();
        w.AllMonks.AddRange(new[] { Moench(1, 12, 12), Moench(2, 36, 10) });
        foreach (int x in new[] { 39, 40, 41 })
            w.AddSoldier(x, 10);
        var log = Takt(w, new MonkCommander(AiProfile.Standard), new AiContext(), 1);
        // Mitte der Armee (40, 10), Dorf bei x 10: vier Kacheln dahinter; Mönch 2 steht schon dort
        Assert.Equal(new[] { "move(1,36,10)" }, log);
    }

    [Fact]
    public void Ohne_Armee_unterwegs_kommen_sie_heim_und_bleiben_dort()
    {
        var w = Welt();
        w.AllMonks.AddRange(new[] { Moench(1, 12, 12), Moench(2, 36, 10) });
        w.AddSoldier(40, 10);
        w.AddSoldier(41, 10);      // zwei sind noch keine Armee
        w.AddSoldier(14, 12);
        var log = Takt(w, new MonkCommander(AiProfile.Standard), new AiContext(), 1);
        Assert.Single(log);
        Assert.StartsWith("move(2,", log[0]);
    }

    // --- Bau, Ausbildung, Forschung ---

    private static FakeWorld Ritterdorf(AiProfile p)
    {
        var w = Welt(kloster: false);
        w.Resources = new(2000, 2000, 2000, 2000);
        foreach (var t in new[] { BuildingType.Barracks, BuildingType.ArcheryRange, BuildingType.Stable, BuildingType.SiegeWorkshop,
                                  BuildingType.Market, BuildingType.Blacksmith, BuildingType.University, BuildingType.Tower, BuildingType.Tower })
            w.AddBuilding(t, 20, 20, complete: true);
        for (int i = 0; i < 6; i++)
            w.AddVillager(10, 12);
        for (int i = 0; i < p.AgeUpArmy; i++)
            w.AddSoldier(12, 12);
        return w;
    }

    public static IEnumerable<object[]> Stufen() => new[]
    {
        new object[] { AiProfile.Defense }, new object[] { AiProfile.Standard }, new object[] { AiProfile.Sparta },
    };

    [Theory]
    [MemberData(nameof(Stufen))]
    public void Jede_Stufe_baut_ab_der_Ritterzeit_genau_ein_Kloster(AiProfile p)
    {
        var w = Ritterdorf(p);
        var ki = new EconomyAi(p);
        var ctx = new AiContext();
        ki.Tick(w, w, 0.5f, ctx);
        ki.Tick(w, w, 0.5f, ctx);
        Assert.Single(w.Log, l => l.StartsWith("build(Monastery"));

        var feudal = Ritterdorf(p);
        feudal.Age = Age.Feudal;
        new EconomyAi(p).Tick(feudal, feudal, 0.5f, new AiContext());
        Assert.DoesNotContain(feudal.Log, l => l.StartsWith("build(Monastery"));
    }

    [Theory]
    [MemberData(nameof(Stufen))]
    public void Moenche_bis_zum_Soll_der_Stufe_und_die_Armee_geht_vor(AiProfile p)
    {
        Assert.InRange(p.MonkTarget, 1, 5);
        FakeWorld Mit(int moenche, int eingereiht, int gold = 2000)
        {
            var w = Ritterdorf(p);
            w.AddBuilding(BuildingType.Monastery, 14, 8, complete: true);
            w.Resources = new(2000, 2000, gold, 2000);
            for (int i = 0; i < moenche; i++)
                w.AllMonks.Add(Moench(900 + i, 12, 12));
            w.Queued[UnitKind.Monk] = eingereiht;
            return w;
        }
        bool Bildet(FakeWorld w)
        {
            new EconomyAi(p).Tick(w, w, 0.5f, new AiContext());
            return w.Log.Contains("soldier(Monastery,Monk)");
        }
        Assert.True(Bildet(Mit(0, 0)));
        Assert.True(Bildet(Mit(p.MonkTarget - 1, 0)));
        Assert.False(Bildet(Mit(p.MonkTarget, 0)));
        Assert.False(Bildet(Mit(p.MonkTarget - 1, 1)));
        Assert.False(Bildet(Mit(0, 0, EconomyAi.MonkGold - 1)));
        var schwach = Mit(0, 0);
        schwach.AllUnits.RemoveAll(u => u.Kind == UnitKind.Militia);
        Assert.False(Bildet(schwach));
    }

    [Fact]
    public void Das_Kloster_forscht_erst_mit_zwei_Moenchen_und_nach_der_Armee()
    {
        var w = Welt();
        w.Resources = new(5000, 5000, 5000, 5000);
        w.Researchable.UnionWith(new[] { Tech.Faith, Tech.HerbalMedicine, Tech.Sanctity, Tech.Forging });
        w.Improves[Tech.Forging] = 6;
        w.Improves[Tech.Sanctity] = 9;
        w.AllMonks.Add(Moench(1, 12, 12));
        Assert.Equal(Tech.Forging, ResearchChoice.Next(w));
        w.Researchable.Remove(Tech.Forging);
        Assert.Null(ResearchChoice.Next(w));
        w.AllMonks.Add(Moench(2, 12, 12));
        Assert.Equal(Tech.HerbalMedicine, ResearchChoice.Next(w));
        w.Researchable.Remove(Tech.HerbalMedicine);
        Assert.Equal(Tech.Sanctity, ResearchChoice.Next(w));
        w.Researchable.Remove(Tech.Sanctity);
        Assert.Equal(Tech.Faith, ResearchChoice.Next(w));
        w.Resources = new(300, 300, 300, 300);
        Assert.Null(ResearchChoice.Next(w));
    }

    [Fact]
    public void Gesehene_Moenche_sind_keine_Soldaten_im_Lagebild()
    {
        var bild = EnemyPicture.Of(new[]
        {
            new EnemyInfo(1, 1, false, 30, Kind: UnitKind.Monk),
            new EnemyInfo(2, 1, false, 45, Kind: UnitKind.Cavalry),
        });
        Assert.Equal((1, 1, 0), (bild.Soldiers, bild.Cavalry, bild.Archers));
        Assert.Equal(FormationRole.Ranged, Formation.RoleOf(UnitKind.Monk));
    }
}
