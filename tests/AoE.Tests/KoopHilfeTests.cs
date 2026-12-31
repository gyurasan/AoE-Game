using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using Xunit;
using Resource = AoE.Core.Entities.Resource;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AoE.Tests;

/// <summary>Womit sich Verbündete helfen (docs/Plan-Koop.md): heilen, reparieren, Rohstoffe schicken.</summary>
public class KoopHilfeTests : KoopWelt
{
    private int Vorrat(int spieler, Resource was) => Sim.players[spieler].Resources[was];

    private void Befehl(Command c)
    {
        Sim.Enqueue(c);
        Sim.Step(0.05f);
    }

    [Fact]
    public void Moenche_heilen_Verbuendete_aber_keine_Gegner()
    {
        var moench = Neue(UnitType.Monk, 0, 0);
        var partner = Neue(UnitType.Militia, 1, 1);
        var gegner = Neue(UnitType.Militia, 2, 40);
        partner.Health = gegner.Health = 10;
        Assert.True(Sim.CanHeal(moench, partner));
        Assert.False(Sim.CanHeal(moench, gegner));
        Befehl(new Command.Heal(0, new[] { moench.NetId }, partner.NetId));
        Assert.Same(partner, moench.HealTarget);
        for (int i = 0; i < 200; i++) Sim.Step(0.05f);
        Assert.True(partner.Health > 10);
        Assert.Equal(10, gegner.Health);
    }

    [Fact]
    public void Wer_beim_Verbuendeten_repariert_bezahlt_und_bleibt_danach_stehen()
    {
        var zentrum = Sim.TownCenterOf(1);
        zentrum.Health = zentrum.MaxHealth - 20;
        var arbeiter = Neue(UnitType.Villager, 0, 0);
        int meins = Vorrat(0, Resource.Wood) + Vorrat(0, Resource.Stone), seins = Vorrat(1, Resource.Wood) + Vorrat(1, Resource.Stone);
        Assert.True(Sim.RepairBuildingFor(0, zentrum, new List<Unit> { arbeiter }));
        Assert.True(Vorrat(0, Resource.Wood) + Vorrat(0, Resource.Stone) < meins);
        Assert.Equal(seins, Vorrat(1, Resource.Wood) + Vorrat(1, Resource.Stone));
        Assert.Same(zentrum, arbeiter.BuildSite);
        Sim.ReleaseRepairers(zentrum);
        Assert.Null(arbeiter.BuildSite);

        var fremd = Sim.TownCenterOf(2);
        fremd.Health = fremd.MaxHealth - 20;
        Assert.False(Sim.RepairBuildingFor(0, fremd, new List<Unit> { arbeiter }));
    }

    [Fact]
    public void Rohstoffe_kommen_beim_Verbuendeten_an()
    {
        int meins = Vorrat(0, Resource.Gold), seins = Vorrat(1, Resource.Gold);
        Befehl(new Command.SendResources(0, 1, Resource.Gold, 100));
        Assert.Equal((meins - 100, seins + 100), (Vorrat(0, Resource.Gold), Vorrat(1, Resource.Gold)));
    }

    [Theory]
    [InlineData(2, 100)]            // Gegner
    [InlineData(0, 100)]            // sich selbst
    [InlineData(99, 100)]
    [InlineData(-1, 100)]
    [InlineData(1, 0)]
    [InlineData(1, -100)]           // sonst stähle man
    [InlineData(1, int.MaxValue)]   // mehr als man hat
    public void Unsinniges_Schicken_aendert_nichts(int an, int menge)
    {
        int[] vorher = Enumerable.Range(0, 4).Select(i => Vorrat(i, Resource.Food)).ToArray();
        Assert.False(Sim.SendResources(0, an, Resource.Food, menge));
        Assert.Equal(vorher, Enumerable.Range(0, 4).Select(i => Vorrat(i, Resource.Food)));
        Assert.False(Sim.SendResources(0, 1, (Resource)77, 1));
    }

    [Fact]
    public void Wer_ausgeschieden_ist_bekommt_nichts_mehr()
    {
        Sim.Surrender(1);
        Assert.False(Sim.SendResources(0, 1, Resource.Food, 50));
    }
}
