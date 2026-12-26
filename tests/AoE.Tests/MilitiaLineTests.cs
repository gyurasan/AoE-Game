using AoE.Core.Combat;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Die Miliz-Linie (F14, Nutzer 2026-12-18: „In AoE II wird sie in der Feudalzeit zum Krieger und
/// später zum Schwertkämpfer ... das würde ich auch gerne ähnlich machen“): drei Forschungen in der
/// Kaserne, jede setzt die vorige voraus und hebt alle Milizen des Spielers.
/// </summary>
public class MilitiaLineTests
{
    static readonly Position Ort = new(5, 5);
    static readonly Tech[] Linie = { Tech.ManAtArms, Tech.Swordsman, Tech.LongSwordsman };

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

    static Militia Stufe(int stufe, int besitzer = 0)
    {
        var miliz = new Militia(besitzer, Ort);
        TechEffects.ApplyAll(Erforscht(Linie.Take(stufe).ToArray()), miliz);
        return miliz;
    }

    static int SchlaegeBisTod(UnitEntity angreifer, UnitEntity ziel)
        => (int)Math.Ceiling(ziel.CurrentHp / (double)DamageCalculator.CalculateDamage(angreifer, ziel));

    // --- Vorgänger --------------------------------------------------------------------

    [Fact]
    public void Nur_spaetere_Stufen_haben_Vorgaenger()
    {
        Assert.Equal(Tech.ManAtArms, TechRules.PrerequisiteOf(Tech.Swordsman));
        Assert.Equal(Tech.Swordsman, TechRules.PrerequisiteOf(Tech.LongSwordsman));
        foreach (var tech in Enum.GetValues<Tech>().Except(UnitLinesTests.SpaetereStufen).Where(t => t != Tech.Architecture))   // Baukunst: nach der Maurerkunst (F17)
            Assert.Null(TechRules.PrerequisiteOf(tech));
        Assert.Throws<ArgumentOutOfRangeException>(() => TechRules.PrerequisiteOf((Tech)99));
    }

    [Fact]
    public void CanStart_verlangt_Zeitalter_und_erforschten_Vorgaenger()
    {
        var stand = new TechProgress();
        Assert.False(stand.CanStart(Tech.ManAtArms, Age.Dark));
        Assert.True(stand.CanStart(Tech.ManAtArms, Age.Feudal));
        Assert.False(stand.CanStart(Tech.Swordsman, Age.Imperial));      // Krieger fehlt

        stand.Begin(Tech.ManAtArms);
        Assert.False(stand.CanStart(Tech.Swordsman, Age.Castle));        // läuft erst
        stand.Complete(Tech.ManAtArms);
        Assert.False(stand.CanStart(Tech.Swordsman, Age.Feudal));        // zu früh
        Assert.True(stand.CanStart(Tech.Swordsman, Age.Castle));
        Assert.False(stand.CanStart(Tech.LongSwordsman, Age.Imperial));  // Schwertkämpfer fehlt

        stand.Begin(Tech.Swordsman);
        stand.Complete(Tech.Swordsman);
        Assert.False(stand.CanStart(Tech.LongSwordsman, Age.Castle));
        Assert.True(stand.CanStart(Tech.LongSwordsman, Age.Imperial));
    }

    [Fact]
    public void Ohne_Vorgaenger_startet_nichts_und_kostet_nichts()
    {
        var pool = new ResourcePool();
        pool.Add(Resource.Food, 1000);
        pool.Add(Resource.Gold, 1000);
        int nahrung = pool[Resource.Food], gold = pool[Resource.Gold];
        var slot = new ResearchSlot();
        Assert.False(slot.TryStart(Tech.Swordsman, Age.Imperial, new TechProgress(), pool));
        Assert.False(slot.IsBusy);
        Assert.Equal(nahrung, pool[Resource.Food]);
        Assert.Equal(gold, pool[Resource.Gold]);
    }

    // --- Stufe und Name ---------------------------------------------------------------

    [Fact]
    public void Stufe_zaehlt_die_erforschten_der_Reihe_nach()
    {
        Assert.Equal(Linie, UnitLine.Militia.Upgrades);
        Assert.Equal(0, UnitLine.Militia.StageOf(new TechProgress()));
        for (int n = 1; n <= 3; n++)
            Assert.Equal(n, UnitLine.Militia.StageOf(Erforscht(Linie.Take(n).ToArray())));

        var laeuft = new TechProgress();
        laeuft.Begin(Tech.ManAtArms);
        Assert.Equal(0, UnitLine.Militia.StageOf(laeuft));                     // läuft nur
        Assert.Equal(0, UnitLine.Militia.StageOf(Erforscht(Tech.Forging, Tech.ScaleMailArmor)));
        Assert.Equal(1, UnitLine.Militia.StageOf(Erforscht(Tech.ManAtArms, Tech.LongSwordsman)));   // Lücke
    }

    [Fact]
    public void Name_je_Stufe_wie_die_Forschung()
    {
        Assert.Equal("Miliz", UnitLine.Militia.NameOf(0));
        Assert.Equal("Krieger", UnitLine.Militia.NameOf(1));
        Assert.Equal("Schwertkämpfer", UnitLine.Militia.NameOf(2));
        Assert.Equal("Langschwertkämpfer", UnitLine.Militia.NameOf(3));
        for (int n = 1; n <= 3; n++)
            Assert.Equal(TechRules.NameOf(Linie[n - 1]), UnitLine.Militia.NameOf(n));
        Assert.Throws<ArgumentOutOfRangeException>(() => UnitLine.Militia.NameOf(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => UnitLine.Militia.NameOf(4));
    }

    // --- Wirkung ----------------------------------------------------------------------

    [Theory]
    [InlineData(0, 40, 4)]
    [InlineData(1, 45, 6)]
    [InlineData(2, 55, 9)]
    [InlineData(3, 60, 11)]
    public void Werte_je_Stufe(int stufe, int lp, int angriff)
    {
        var miliz = Stufe(stufe);
        Assert.Equal(lp, miliz.Stats.HitPoints);
        Assert.Equal(lp, miliz.CurrentHp);
        Assert.Equal(angriff, miliz.Stats.BaseAttack);
        Assert.Equal(stufe, miliz.Stats.BaseArmor);   // je Stufe eine (Nutzer 2026-12-26)
        Assert.Equal(angriff, DamageCalculator.CalculateDamage(miliz, new SpearMan(1, Ort)));
    }

    [Fact]
    public void Ein_Verwundeter_gewinnt_nur_den_Zuwachs()
    {
        var miliz = new Militia(0, Ort);
        miliz.TakeDamage(25);
        Assert.Equal(15, miliz.CurrentHp);
        Assert.True(TechEffects.Apply(Tech.ManAtArms, miliz));
        Assert.Equal(45, miliz.Stats.HitPoints);
        Assert.Equal(20, miliz.CurrentHp);
    }

    [Fact]
    public void Wirkt_nur_auf_die_Miliz()
    {
        foreach (var tech in Linie)
            foreach (var andere in new UnitEntity[]
                     {
                         new Villager(0, Ort), new SpearMan(0, Ort), new Archer(0, Ort), new Skirmisher(0, Ort),
                         new Scout(0, Ort), new Knight(0, Ort), BuildingEntity.Create(BuildingType.Barracks, 0, Ort),
                     })
            {
                var (lp, jetzt, angriff) = (andere.Stats.HitPoints, andere.CurrentHp, andere.Stats.BaseAttack);
                Assert.False(TechEffects.Apply(tech, andere));
                Assert.Equal((lp, jetzt, angriff), (andere.Stats.HitPoints, andere.CurrentHp, andere.Stats.BaseAttack));
            }
    }

    [Fact]
    public void Jede_Stufe_schlaegt_die_vorige_und_trifft_Gebaeude_haerter()
    {
        for (int n = 1; n <= 3; n++)
        {
            Assert.True(SchlaegeBisTod(Stufe(n), Stufe(n - 1, 1)) < SchlaegeBisTod(Stufe(n - 1, 1), Stufe(n)));
            var haus = BuildingEntity.Create(BuildingType.House, 1, Ort);
            Assert.True(BuildingCombat.DamagePerHit(Stufe(n), haus) > BuildingCombat.DamagePerHit(Stufe(n - 1), haus));
        }
    }

    /// <summary>
    /// Nutzer 2026-10-18: Reiter sollen stärker sein als Soldaten zu Fuß, und der Konter gegen sie ist
    /// der Speerkämpfer. Der Grundangriff zählt gegen Reiter doppelt (DamageCalculator) - ohne Ausgleich
    /// träfe schon der Krieger Reiter härter als der Speer. Deshalb bleibt der Schlag gegen Reiter gleich.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Gegen_Reiter_bleibt_der_Speer_der_Konter(bool schmiedekunst)
    {
        var miliz = Stufe(0);
        var speer = new SpearMan(0, Ort);
        if (schmiedekunst)
        {
            TechEffects.Apply(Tech.Forging, miliz);
            TechEffects.Apply(Tech.Forging, speer);
        }
        foreach (var reiter in new UnitEntity[] { new Knight(1, Ort), new Scout(1, Ort) })
            for (int n = 1; n <= 3; n++)
            {
                var soldat = Stufe(n);
                if (schmiedekunst)
                    TechEffects.Apply(Tech.Forging, soldat);
                int schlag = DamageCalculator.CalculateDamage(soldat, reiter);
                Assert.Equal(DamageCalculator.CalculateDamage(miliz, reiter), schlag);
                Assert.True(schlag < DamageCalculator.CalculateDamage(speer, reiter));
            }
        for (int n = 1; n <= 3; n++)
            Assert.True(SchlaegeBisTod(new Knight(1, Ort), Stufe(n)) < SchlaegeBisTod(Stufe(n), new Knight(1, Ort)));
    }

    [Fact]
    public void Die_Reihenfolge_mit_der_Schmiede_ist_gleich()
    {
        var zuerstSchmiede = new Militia(0, Ort);
        TechEffects.Apply(Tech.Forging, zuerstSchmiede);
        foreach (var tech in Linie) TechEffects.Apply(tech, zuerstSchmiede);
        var zuletztSchmiede = Stufe(3);
        TechEffects.Apply(Tech.Forging, zuletztSchmiede);
        Assert.Equal(12, zuerstSchmiede.Stats.BaseAttack);
        Assert.Equal(zuletztSchmiede.Stats.BaseAttack, zuerstSchmiede.Stats.BaseAttack);
        Assert.Equal(zuletztSchmiede.Stats.GetTotalAttack(UnitClass.Cavalry), zuerstSchmiede.Stats.GetTotalAttack(UnitClass.Cavalry));
    }
}
