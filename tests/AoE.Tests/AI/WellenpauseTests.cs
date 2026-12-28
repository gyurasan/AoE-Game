using System.Linq;
using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Nutzer 2026-12-28: „der KI normal mode ist etwas zu stark“. Wurde die Welle im feindlichen Dorf angegriffen, galt das als
/// Angriff auf die eigene Siedlung, und jeder frische Soldat lief einzeln hinterher: Der Druck riss nie ab.
/// </summary>
public class WellenpauseTests
{
    /// <summary>Stadtzentrum bei (20,20), Heimsoldaten davor, ein Angreifer bei (70,70).</summary>
    private static FakeWorld Welt(int daheim)
    {
        var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0), PopulationCapacity = 50 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        for (int i = 0; i < daheim; i++) w.AddSoldier(22, 26);
        w.AddEnemy(new EnemyInfo(70, 70, IsBuilding: false, Health: 40, IsAttackingUs: true, Kind: UnitKind.Militia));
        return w;
    }

    private static int Angriffe(FakeWorld w) => w.Log.Count(l => l.StartsWith("attack("));

    private static void Takt(EconomyAi ki, FakeWorld w, int zeit) => ki.Tick(w, w, 0.5f, new AiContext(1) { Time = zeit });

    [Fact]
    public void Kaempft_nur_die_Welle_in_der_Fremde_laeuft_niemand_einzeln_hinterher()
    {
        var w = Welt(daheim: 3);
        w.AddSoldier(69, 70, hasAttack: true);
        Takt(new EconomyAi(AiProfile.Standard), w, 1000);
        Assert.Equal(0, Angriffe(w));
    }

    [Fact]
    public void Ein_abgelegenes_Haus_und_ein_Dorfbewohner_werden_verteidigt()
    {
        var haus = Welt(daheim: 3);
        haus.AddSoldier(69, 70, hasAttack: true);
        haus.AddBuilding(BuildingType.House, 72, 70, complete: true);
        Takt(new EconomyAi(AiProfile.Standard), haus, 1000);
        Assert.Equal(3, Angriffe(haus));

        var bauer = Welt(daheim: 3);
        bauer.AddSoldier(69, 70, hasAttack: true);
        bauer.AddVillager(66, 70, UnitStateKind.Gathering, (66, 71, Resource.Wood));
        Takt(new EconomyAi(AiProfile.Standard), bauer, 1000);
        Assert.Equal(3, Angriffe(bauer));
    }

    [Fact]
    public void Zwischen_zwei_Wellen_liegen_zwei_Minuten()
    {
        Assert.Equal(120, AiProfile.Standard.RaidCooldownSeconds);
        var ki = new EconomyAi(AiProfile.Standard);
        int Welle(int zeit)
        {
            var w = Welt(daheim: 6);
            w.AddSoldier(69, 70, hasAttack: true);
            Takt(ki, w, zeit);
            return Angriffe(w);
        }
        Assert.Equal(5, Welle(1000));   // fünf ziehen los, einer bleibt als Heimwache
        Assert.Equal(0, Welle(1060));
        Assert.Equal(5, Welle(1121));
    }

    [Fact]
    public void Auf_eine_andere_Insel_folgt_die_naechste_Ladung_gleich()
    {
        var ki = new EconomyAi(AiProfile.Standard);
        int Welle(int zeit)
        {
            var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0), PopulationCapacity = 50, SplitLandAt = 50 };
            w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
            for (int i = 0; i < 6; i++) w.AddSoldier(22, 26);
            w.AddEnemy(new EnemyInfo(70, 70, IsBuilding: true, Health: 500));
            Takt(ki, w, zeit);
            return Angriffe(w);
        }
        Assert.Equal(5, Welle(1000));
        Assert.Equal(0, Welle(1005));
        Assert.Equal(5, Welle(1009));
    }
}
