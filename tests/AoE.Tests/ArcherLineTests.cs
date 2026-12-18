using AoE.Core.Combat;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Die Linien der Schützen (F14, Nutzer 2026-12-18: „gut das ist der weg für die Miliz. Wie sieht das
/// aus für die Bogenschützen“): im Schießstand ab der Ritterzeit werden Bogenschützen zu
/// Armbrustschützen und Plänkler zu Elite-Plänklern. Werte nach AoE II; der Plänkler bleibt der Konter.
/// </summary>
public class ArcherLineTests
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

    static T Mit<T>(T einheit, params Tech[] techs) where T : UnitEntity
    {
        TechEffects.ApplyAll(Erforscht(techs), einheit);
        return einheit;
    }

    static Archer Armbrust(int besitzer = 0) => Mit(new Archer(besitzer, Ort), Tech.Crossbowman);
    static Skirmisher Elite(int besitzer = 0) => Mit(new Skirmisher(besitzer, Ort), Tech.EliteSkirmisher);

    static int Schlag(UnitEntity von, UnitEntity auf) => DamageCalculator.CalculateDamage(von, auf);
    static int SchlaegeBisTod(UnitEntity von, UnitEntity auf) => (int)Math.Ceiling(auf.CurrentHp / (double)Schlag(von, auf));

    // --- Linien -----------------------------------------------------------------------

    [Fact]
    public void Linien_mit_Grundname_und_Forschungen()
    {
        Assert.Equal("Miliz", UnitLine.Militia.BaseName);
        Assert.Equal(new[] { Tech.ManAtArms, Tech.Swordsman, Tech.LongSwordsman }, UnitLine.Militia.Upgrades);
        Assert.Equal("Bogenschütze", UnitLine.Archer.BaseName);
        Assert.Equal(new[] { Tech.Crossbowman, Tech.HeavyCrossbowman }, UnitLine.Archer.Upgrades);
        Assert.Equal("Plänkler", UnitLine.Skirmisher.BaseName);
        Assert.Equal(new[] { Tech.EliteSkirmisher }, UnitLine.Skirmisher.Upgrades);
    }

    [Fact]
    public void Jede_Linie_zaehlt_nur_ihre_eigenen_Forschungen()
    {
        var armbrust = Erforscht(Tech.Crossbowman);
        Assert.Equal((0, 1, 0), (UnitLine.Militia.StageOf(armbrust), UnitLine.Archer.StageOf(armbrust), UnitLine.Skirmisher.StageOf(armbrust)));
        var elite = Erforscht(Tech.EliteSkirmisher);
        Assert.Equal((0, 0, 1), (UnitLine.Militia.StageOf(elite), UnitLine.Archer.StageOf(elite), UnitLine.Skirmisher.StageOf(elite)));
        var laeuft = new TechProgress();
        laeuft.Begin(Tech.Crossbowman);
        Assert.Equal(0, UnitLine.Archer.StageOf(laeuft));
    }

    [Fact]
    public void Namen_der_Stufen()
    {
        Assert.Equal("Bogenschütze", UnitLine.Archer.NameOf(0));
        Assert.Equal("Armbrustschütze", UnitLine.Archer.NameOf(1));
        Assert.Equal("Plänkler", UnitLine.Skirmisher.NameOf(0));
        Assert.Equal("Elite-Plänkler", UnitLine.Skirmisher.NameOf(1));
        foreach (var linie in new[] { UnitLine.Archer, UnitLine.Skirmisher })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => linie.NameOf(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => linie.NameOf(linie.Upgrades.Count + 1));
        }
    }

    [Fact]
    public void Ab_der_Ritterzeit_beide_unabhaengig()
    {
        var stand = new TechProgress();
        foreach (var tech in new[] { Tech.Crossbowman, Tech.EliteSkirmisher })
        {
            Assert.Null(TechRules.PrerequisiteOf(tech));
            Assert.False(stand.CanStart(tech, Age.Feudal));
            Assert.True(stand.CanStart(tech, Age.Castle));
        }
        Assert.True(Erforscht(Tech.Crossbowman).CanStart(Tech.EliteSkirmisher, Age.Castle));
        Assert.True(Erforscht(Tech.EliteSkirmisher).CanStart(Tech.Crossbowman, Age.Castle));
    }

    // --- Werte ------------------------------------------------------------------------

    static (int Lp, int Jetzt, int Angriff, int Ruestung, int Reichweite, int Sicht) Werte(UnitEntity u)
        => (u.Stats.HitPoints, u.CurrentHp, u.Stats.BaseAttack, u.Stats.BaseArmor, u.Stats.Range, u.Stats.VisionRange);

    /// <summary>Werte nach AoE II, die Lebenspunkte auf Wunsch 40 statt 35 (Nutzer 2026-12-18).</summary>
    [Fact]
    public void Werte_je_Stufe()
    {
        Assert.Equal((30, 30, 4, 0, 4, 5), Werte(new Archer(0, Ort)));
        Assert.Equal((40, 40, 5, 0, 5, 6), Werte(Armbrust()));
        Assert.Equal((30, 30, 2, 0, 4, 5), Werte(new Skirmisher(0, Ort)));
        Assert.Equal((40, 40, 3, 0, 5, 6), Werte(Elite()));
    }

    [Fact]
    public void Ein_Verwundeter_gewinnt_nur_den_Zuwachs()
    {
        var schuetze = new Archer(0, Ort);
        schuetze.TakeDamage(20);
        Assert.True(TechEffects.Apply(Tech.Crossbowman, schuetze));
        Assert.Equal((40, 20), (schuetze.Stats.HitPoints, schuetze.CurrentHp));
        var plaenkler = new Skirmisher(0, Ort);
        plaenkler.TakeDamage(20);
        Assert.True(TechEffects.Apply(Tech.EliteSkirmisher, plaenkler));
        Assert.Equal((40, 20), (plaenkler.Stats.HitPoints, plaenkler.CurrentHp));
    }

    [Fact]
    public void Wirkt_nur_auf_die_eigene_Einheit()
    {
        UnitEntity[] Alle() => new UnitEntity[]
        {
            new Villager(0, Ort), new Militia(0, Ort), new SpearMan(0, Ort), new Archer(0, Ort), new Skirmisher(0, Ort),
            new Scout(0, Ort), new Knight(0, Ort), new CamelRider(0, Ort),
            BuildingEntity.CreateTower(0, Ort), BuildingEntity.Create(BuildingType.ArcheryRange, 0, Ort),
        };
        foreach (var (tech, eigene) in new[] { (Tech.Crossbowman, typeof(Archer)), (Tech.EliteSkirmisher, typeof(Skirmisher)) })
            foreach (var u in Alle().Where(u => u.GetType() != eigene))
            {
                var vorher = Werte(u);
                Assert.False(TechEffects.Apply(tech, u));
                Assert.Equal(vorher, Werte(u));
            }
    }

    [Fact]
    public void Befiederte_Pfeile_kommen_in_jeder_Reihenfolge_dazu()
    {
        foreach (var (neu, tech) in new (Func<UnitEntity>, Tech)[]
                 { (() => new Archer(0, Ort), Tech.Crossbowman), (() => new Skirmisher(0, Ort), Tech.EliteSkirmisher) })
        {
            var a = neu();
            TechEffects.Apply(Tech.Fletching, a);
            TechEffects.Apply(tech, a);
            var b = neu();
            TechEffects.Apply(tech, b);
            TechEffects.Apply(Tech.Fletching, b);
            Assert.Equal(Werte(a), Werte(b));
            Assert.Equal(6, a.Stats.Range);
            Assert.Equal(a.Stats.GetTotalAttack(UnitClass.Archer), b.Stats.GetTotalAttack(UnitClass.Archer));
        }
    }

    // --- Konter -----------------------------------------------------------------------

    /// <summary>
    /// Nutzer 2026-10-18: der Plänkler ist der Konter gegen Bogenschützen. Das gilt auch, wenn nur die
    /// Schützen aufgestiegen sind, mit und ohne Befiederte Pfeile.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Plaenkler_bleibt_der_Konter_gegen_Schuetzen(bool pfeile)
    {
        Tech[] P(params Tech[] t) => pfeile ? t.Append(Tech.Fletching).ToArray() : t;
        foreach (var schuetzenTechs in new[] { P(), P(Tech.Crossbowman) })
            foreach (var plaenklerTechs in new[] { P(), P(Tech.EliteSkirmisher) })
            {
                int trifft = SchlaegeBisTod(Mit(new Skirmisher(0, Ort), plaenklerTechs), Mit(new Archer(1, Ort), schuetzenTechs));
                int faellt = SchlaegeBisTod(Mit(new Archer(1, Ort), schuetzenTechs), Mit(new Skirmisher(0, Ort), plaenklerTechs));
                Assert.True(trifft * 2 <= faellt, $"Plänkler {trifft} Treffer, Schütze {faellt}");
            }
        // der Elite-Plänkler trifft Schützen härter und hält mehr Pfeile aus als der Plänkler
        Assert.Equal(7, Schlag(new Skirmisher(0, Ort), Armbrust(1)));
        Assert.Equal(10, Schlag(Elite(), Armbrust(1)));
        Assert.Equal(2, Schlag(Armbrust(1), new Skirmisher(0, Ort)));
        Assert.Equal(1, Schlag(Armbrust(1), Elite()));
    }

    [Fact]
    public void Die_Aufgestiegenen_schlagen_die_alten()
    {
        Assert.True(SchlaegeBisTod(Armbrust(), new Archer(1, Ort)) < SchlaegeBisTod(new Archer(1, Ort), Armbrust()));
        Assert.True(SchlaegeBisTod(Elite(), new Militia(1, Ort)) < SchlaegeBisTod(new Skirmisher(0, Ort), new Militia(1, Ort)));
    }

    /// <summary>Nutzer 2026-10-18: Reiter sind stärker als Soldaten zu Fuß, ihr Konter ist der Speer.</summary>
    [Fact]
    public void Gegen_Ritter_bleiben_sie_unterlegen()
    {
        var ritter = new Knight(1, Ort);
        foreach (UnitEntity schuetze in new UnitEntity[] { Mit(new Archer(0, Ort), Tech.Crossbowman, Tech.Fletching), Mit(new Skirmisher(0, Ort), Tech.EliteSkirmisher, Tech.Fletching) })
        {
            Assert.True(SchlaegeBisTod(ritter, schuetze) < SchlaegeBisTod(schuetze, ritter));
            Assert.True(Schlag(schuetze, ritter) < Schlag(new SpearMan(0, Ort), ritter));
        }
    }
}
