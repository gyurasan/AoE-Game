using AoE.Core.Combat;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>Burg und Universität (F17): Langbogenschütze, Baukunst, Tretkran, Chemie,
/// Belagerungsingenieure und Wehrpflicht.</summary>
public class BurgUniversitaetTests
{
    static readonly Position Ort = new(5, 5);

    static TechProgress Erforscht(params Tech[] techs)
    {
        var stand = new TechProgress();
        foreach (var t in techs)
        {
            stand.Begin(t);
            stand.Complete(t);
        }
        return stand;
    }

    // --- Langbogenschütze ---------------------------------------------------------------

    [Fact]
    public void Langbogenschuetze_Werte()
    {
        var l = new Longbowman(1, Ort);
        Assert.Equal("Longbowman", l.Type);
        Assert.Equal((35, 35, 6, 0), (l.Stats.HitPoints, l.CurrentHp, l.Stats.BaseAttack, l.Stats.BaseArmor));
        Assert.Equal((6, 7), (l.Stats.Range, l.Stats.VisionRange));
        Assert.Equal(new Archer(1, Ort).Stats.Speed, l.Stats.Speed);
        Assert.Equal(UnitState.Guarding, l.State);
    }

    [Fact]
    public void Langbogenschuetze_zaehlt_im_Kampf_als_Bogenschuetze()
    {
        // Plänkler (Bonus gegen Schützen) und Rammbock (Rüstung gegen Schützen) behandeln ihn wie einen Archer
        Assert.Equal(DamageCalculator.CalculateDamage(new Skirmisher(2, Ort), new Archer(1, Ort)),
                     DamageCalculator.CalculateDamage(new Skirmisher(2, Ort), new Longbowman(1, Ort)));
        var bogen = new Archer(1, Ort);
        bogen.Stats.BaseAttack = 6;
        foreach (UnitEntity ziel in new UnitEntity[] { new Militia(2, Ort), new Knight(2, Ort), new Ram(2, Ort), new Skirmisher(2, Ort) })
            Assert.Equal(DamageCalculator.CalculateDamage(bogen, ziel),
                         DamageCalculator.CalculateDamage(new Longbowman(1, Ort), ziel));
    }

    [Fact]
    public void Langbogenschuetze_bekommt_Befiederte_Pfeile_aber_nicht_die_Armbrust()
    {
        var l = new Longbowman(1, Ort);
        Assert.True(TechEffects.Apply(Tech.Fletching, l));
        Assert.Equal((7, 7), (l.Stats.BaseAttack, l.Stats.Range));
        foreach (var t in new[] { Tech.Crossbowman, Tech.HeavyCrossbowman, Tech.EliteSkirmisher })
        {
            Assert.False(TechEffects.Affects(t, l));
            Assert.False(TechEffects.Apply(t, l));
        }
        Assert.Equal((35, 7, 7), (l.Stats.HitPoints, l.Stats.BaseAttack, l.Stats.Range));
    }

    // --- Universität ----------------------------------------------------------------------

    [Fact]
    public void Baukunst_erst_nach_der_Maurerkunst()
    {
        Assert.Equal(Tech.Masonry, TechRules.PrerequisiteOf(Tech.Architecture));
        Assert.False(new TechProgress().CanStart(Tech.Architecture, Age.Imperial));
        Assert.False(Erforscht(Tech.Masonry).CanStart(Tech.Architecture, Age.Castle));
        Assert.True(Erforscht(Tech.Masonry).CanStart(Tech.Architecture, Age.Imperial));
        foreach (var t in new[] { Tech.TreadmillCrane, Tech.Chemistry, Tech.SiegeEngineers, Tech.Conscription })
            Assert.Null(TechRules.PrerequisiteOf(t));
    }

    [Fact]
    public void Baukunst_staerkt_Gebaeude_wie_die_Maurerkunst()
    {
        var haus = BuildingEntity.Create(BuildingType.House, 0, Ort);
        haus.Stats.HitPoints = 440;
        haus.CurrentHp = 300;
        int ruestung = haus.Stats.BaseArmor;
        Assert.True(TechEffects.Apply(Tech.Architecture, haus));
        Assert.Equal((484, 344, ruestung + 1), (haus.Stats.HitPoints, haus.CurrentHp, haus.Stats.BaseArmor));
        Assert.False(TechEffects.Apply(Tech.Architecture, new Militia(0, Ort)));
    }

    [Theory]
    [InlineData(BuildingType.Tower)]
    [InlineData(BuildingType.TownCenter)]
    [InlineData(BuildingType.Castle)]
    public void Chemie_gibt_schiessenden_Gebaeuden_zwei(BuildingType typ)
    {
        var g = BuildingEntity.Create(typ, 0, Ort);
        var (angriff, weite) = (g.Stats.BaseAttack, g.Stats.Range);
        Assert.True(TechEffects.Apply(Tech.Chemistry, g));
        Assert.Equal((angriff + 2, weite), (g.Stats.BaseAttack, g.Stats.Range));
    }

    [Fact]
    public void Chemie_gibt_Schuetzen_eins_und_sonst_niemandem()
    {
        foreach (UnitEntity e in new UnitEntity[] { new Archer(0, Ort), new Skirmisher(0, Ort), new Longbowman(0, Ort) })
        {
            var (angriff, weite) = (e.Stats.BaseAttack, e.Stats.Range);
            Assert.True(TechEffects.Apply(Tech.Chemistry, e));
            Assert.Equal((angriff + 1, weite), (e.Stats.BaseAttack, e.Stats.Range));
        }
        foreach (UnitEntity e in new UnitEntity[]
                 {
                     new Villager(0, Ort), new Militia(0, Ort), new Knight(0, Ort), new Mangonel(0, Ort), new Monk(0, Ort),
                     BuildingEntity.Create(BuildingType.House, 0, Ort), BuildingEntity.Create(BuildingType.PalisadeWall, 0, Ort),
                 })
        {
            int angriff = e.Stats.BaseAttack;
            Assert.False(TechEffects.Apply(Tech.Chemistry, e));
            Assert.Equal(angriff, e.Stats.BaseAttack);
        }
    }

    [Fact]
    public void Belagerungsingenieure_weiter_und_haerter_gegen_Gebaeude()
    {
        // (Gerät, mehr Reichweite, Angriff gegen Gebäude vorher und nachher)
        foreach (var (e, weiter, vorher, nachher) in new (UnitEntity, int, int, int)[]
                 {
                     (new Ram(0, Ort), 0, 127, 152), (new Mangonel(0, Ort), 1, 40, 48), (new Trebuchet(0, Ort), 1, 600, 720),
                 })
        {
            var (weite, angriff, gegenInfanterie) = (e.Stats.Range, e.Stats.BaseAttack, e.Stats.GetTotalAttack(UnitClass.Infantry));
            Assert.Equal(vorher, e.Stats.GetTotalAttack(UnitClass.Building));
            Assert.True(TechEffects.Apply(Tech.SiegeEngineers, e));
            Assert.Equal(nachher, e.Stats.GetTotalAttack(UnitClass.Building));
            Assert.Equal((weite + weiter, angriff, gegenInfanterie),
                         (e.Stats.Range, e.Stats.BaseAttack, e.Stats.GetTotalAttack(UnitClass.Infantry)));
        }
        Assert.False(TechEffects.Apply(Tech.SiegeEngineers, new Archer(0, Ort)));
        Assert.False(TechEffects.Apply(Tech.SiegeEngineers, BuildingEntity.Create(BuildingType.Castle, 0, Ort)));
    }

    [Fact]
    public void Tretkran_baut_ein_Fuenftel_schneller()
    {
        Assert.Equal(1f, TechEffects.BuildFactor(new TechProgress()));
        Assert.Equal(1.2f, TechEffects.BuildFactor(Erforscht(Tech.TreadmillCrane)));
        var laeuft = new TechProgress();
        laeuft.Begin(Tech.TreadmillCrane);
        Assert.Equal(1f, TechEffects.BuildFactor(laeuft));
    }

    // --- Burg -----------------------------------------------------------------------------

    [Fact]
    public void Wehrpflicht_beschleunigt_nur_die_Ausbildung_von_Soldaten()
    {
        var da = Erforscht(Tech.Conscription);
        var schnell = new[] { BuildingType.Barracks, BuildingType.ArcheryRange, BuildingType.Stable, BuildingType.Castle };
        foreach (var typ in Enum.GetValues<BuildingType>())
        {
            Assert.Equal(1f, TechEffects.TrainingFactor(new TechProgress(), typ));
            Assert.Equal(schnell.Contains(typ) ? 1.33f : 1f, TechEffects.TrainingFactor(da, typ));
        }
        var laeuft = new TechProgress();
        laeuft.Begin(Tech.Conscription);
        Assert.Equal(1f, TechEffects.TrainingFactor(laeuft, BuildingType.Barracks));
    }

    [Fact]
    public void Tretkran_und_Wehrpflicht_aendern_keine_Werte()
    {
        foreach (var t in new[] { Tech.TreadmillCrane, Tech.Conscription })
            foreach (UnitEntity e in new UnitEntity[] { new Villager(0, Ort), new Militia(0, Ort), BuildingEntity.Create(BuildingType.Barracks, 0, Ort) })
            {
                Assert.False(TechEffects.Affects(t, e));
                Assert.False(TechEffects.Apply(t, e));
            }
    }
}
