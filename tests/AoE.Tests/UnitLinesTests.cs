using AoE.Core.Combat;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Die übrigen Aufstiegslinien (F14, Nutzer 2026-12-18: „alles in Punkt 1“): Speerkämpfer → Pikenier →
/// Hellebardier, Späher → Leichte Kavallerie, Ritter → Kavalier → Paladin und als dritte Stufe der
/// Bogenschützen der Schwere Armbrustschütze. Zuwachs nach AoE II, aber im Maß der Werte vom 2026-10-18:
/// gleich weit entwickelte Reiter schlagen Fußvolk im Zweikampf, der Speer bleibt ihr Konter.
/// </summary>
public class UnitLinesTests
{
    static readonly Position Ort = new(5, 5);

    /// <summary>Alle Forschungen mit Vorgänger: die zweite und dritte Stufe einer Linie.</summary>
    public static readonly Tech[] SpaetereStufen =
        { Tech.Swordsman, Tech.LongSwordsman, Tech.HeavyCrossbowman, Tech.Halberdier, Tech.Paladin };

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

    static SpearMan Speer(int besitzer = 0) => new(besitzer, Ort);
    static SpearMan Pikenier(int besitzer = 0) => Mit(Speer(besitzer), Tech.Pikeman);
    static SpearMan Hellebardier(int besitzer = 0) => Mit(Speer(besitzer), Tech.Pikeman, Tech.Halberdier);
    static Scout Leichte(int besitzer = 0) => Mit(new Scout(besitzer, Ort), Tech.LightCavalry);
    static Knight Ritter(int besitzer = 0) => new(besitzer, Ort);
    static Knight Kavalier(int besitzer = 0) => Mit(Ritter(besitzer), Tech.Cavalier);
    static Knight Paladin(int besitzer = 0) => Mit(Ritter(besitzer), Tech.Cavalier, Tech.Paladin);
    static Archer Schwerer(int besitzer = 0) => Mit(new Archer(besitzer, Ort), Tech.Crossbowman, Tech.HeavyCrossbowman);

    static int Schlag(UnitEntity von, UnitEntity auf) => DamageCalculator.CalculateDamage(von, auf);
    static int SchlaegeBisTod(UnitEntity von, UnitEntity auf) => (int)Math.Ceiling(auf.CurrentHp / (double)Schlag(von, auf));
    static void Gewinnt(UnitEntity sieger, UnitEntity verlierer)
    {
        int braucht = SchlaegeBisTod(sieger, verlierer), haelt = SchlaegeBisTod(verlierer, sieger);
        Assert.True(braucht < haelt, $"{sieger.Type} braucht {braucht} Schläge, hält {haelt} aus");
    }

    // --- Linien -----------------------------------------------------------------------

    [Fact]
    public void Linien_mit_Grundname_und_Forschungen()
    {
        (UnitLine Linie, string Name, Tech[] Stufen, string[] Namen)[] soll =
        {
            (UnitLine.Spearman, "Speerkämpfer", new[] { Tech.Pikeman, Tech.Halberdier }, new[] { "Pikenier", "Hellebardier" }),
            (UnitLine.Scout, "Späher", new[] { Tech.LightCavalry }, new[] { "Leichte Kavallerie" }),
            (UnitLine.Knight, "Ritter", new[] { Tech.Cavalier, Tech.Paladin }, new[] { "Kavalier", "Paladin" }),
            (UnitLine.Archer, "Bogenschütze", new[] { Tech.Crossbowman, Tech.HeavyCrossbowman }, new[] { "Armbrustschütze", "Schwerer Armbrustschütze" }),
        };
        foreach (var (linie, name, stufen, namen) in soll)
        {
            Assert.Equal(name, linie.BaseName);
            Assert.Equal(stufen, linie.Upgrades);
            Assert.Equal(name, linie.NameOf(0));
            for (int i = 0; i < namen.Length; i++)
            {
                Assert.Equal(namen[i], linie.NameOf(i + 1));
                Assert.Equal(i + 1, linie.StageOf(Erforscht(stufen.Take(i + 1).ToArray())));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => linie.NameOf(namen.Length + 1));
        }
        // jede Linie zählt nur ihre eigenen Forschungen
        var alle = new[] { UnitLine.Militia, UnitLine.Archer, UnitLine.Skirmisher, UnitLine.Spearman, UnitLine.Scout, UnitLine.Knight };
        foreach (var linie in alle)
            foreach (var andere in alle.Where(a => a != linie))
                Assert.Equal(0, linie.StageOf(Erforscht(andere.Upgrades.ToArray())));
    }

    [Fact]
    public void Vorgaenger_und_Zeitalter()
    {
        foreach (var (tech, vorher, ab) in new (Tech, Tech?, Age)[]
                 {
                     (Tech.Pikeman, null, Age.Castle), (Tech.Halberdier, Tech.Pikeman, Age.Imperial),
                     (Tech.LightCavalry, null, Age.Castle),
                     (Tech.Cavalier, null, Age.Imperial), (Tech.Paladin, Tech.Cavalier, Age.Imperial),
                     (Tech.HeavyCrossbowman, Tech.Crossbowman, Age.Imperial),
                 })
        {
            Assert.Equal(vorher, TechRules.PrerequisiteOf(tech));
            Assert.Equal(vorher == null, new TechProgress().CanStart(tech, Age.Imperial));
            var stand = vorher is { } v ? Erforscht(v) : new TechProgress();
            Assert.True(stand.CanStart(tech, ab));
            Assert.False(stand.CanStart(tech, ab - 1));
        }
    }

    // --- Werte ------------------------------------------------------------------------

    static (int Lp, int Jetzt, int Angriff, int Ruestung, int Reichweite, int Sicht) Werte(UnitEntity u)
        => (u.Stats.HitPoints, u.CurrentHp, u.Stats.BaseAttack, u.Stats.BaseArmor, u.Stats.Range, u.Stats.VisionRange);

    [Fact]
    public void Werte_je_Stufe()
    {
        Assert.Equal((45, 45, 3, 0, 0, 4), Werte(Speer()));
        Assert.Equal((55, 55, 4, 1, 0, 4), Werte(Pikenier()));
        Assert.Equal((60, 60, 6, 2, 0, 4), Werte(Hellebardier()));
        Assert.Equal((45, 45, 3, 0, 0, 7), Werte(new Scout(0, Ort)));
        Assert.Equal((60, 60, 7, 1, 0, 7), Werte(Leichte()));
        Assert.Equal((120, 120, 12, 0, 0, 5), Werte(Ritter()));
        Assert.Equal((140, 140, 14, 1, 0, 5), Werte(Kavalier()));
        Assert.Equal((180, 180, 16, 2, 0, 6), Werte(Paladin()));
        // der Schwere Armbrustschütze: noch einmal +10 LP wie beim Armbrustschützen, Reichweite und Sicht bleiben
        Assert.Equal((50, 50, 6, 2, 5, 6), Werte(Schwerer()));
        // der Paladin hält als einziger Reiter Pfeile besser ab
        Assert.Equal(1, Kavalier().Stats.GetTotalArmor(UnitClass.Infantry, true));
        Assert.Equal(3, Paladin().Stats.GetTotalArmor(UnitClass.Infantry, true));
        Assert.Equal(2, Paladin().Stats.GetTotalArmor(UnitClass.Infantry, false));
    }

    [Fact]
    public void Ein_Verwundeter_gewinnt_nur_den_Zuwachs()
    {
        foreach (var (u, tech, lp) in new (UnitEntity, Tech, int)[]
                 {
                     (Speer(), Tech.Pikeman, 10), (Speer(), Tech.Halberdier, 5), (new Scout(0, Ort), Tech.LightCavalry, 15),
                     (Ritter(), Tech.Cavalier, 20), (Ritter(), Tech.Paladin, 40), (new Archer(0, Ort), Tech.HeavyCrossbowman, 10),
                 })
        {
            int voll = u.Stats.HitPoints;
            u.CurrentHp = 9;
            Assert.True(TechEffects.Apply(tech, u));
            Assert.Equal((voll + lp, 9 + lp), (u.Stats.HitPoints, u.CurrentHp));
        }
    }

    [Fact]
    public void Wirkt_nur_auf_die_eigene_Einheit()
    {
        UnitEntity[] Alle() => new UnitEntity[]
        {
            new Villager(0, Ort), new Militia(0, Ort), Speer(), new Archer(0, Ort), new Skirmisher(0, Ort), new Scout(0, Ort),
            Ritter(), new CamelRider(0, Ort), BuildingEntity.CreateTower(0, Ort), BuildingEntity.Create(BuildingType.Stable, 0, Ort),
        };
        foreach (var (tech, eigene) in new[]
                 {
                     (Tech.Pikeman, typeof(SpearMan)), (Tech.Halberdier, typeof(SpearMan)), (Tech.LightCavalry, typeof(Scout)),
                     (Tech.Cavalier, typeof(Knight)), (Tech.Paladin, typeof(Knight)), (Tech.HeavyCrossbowman, typeof(Archer)),
                 })
            foreach (var u in Alle().Where(u => u.GetType() != eigene))
            {
                var vorher = (Werte(u), u.Stats.GetTotalAttack(UnitClass.Cavalry), u.Stats.GetTotalArmor(UnitClass.Archer, true));
                Assert.False(TechEffects.Apply(tech, u));
                Assert.Equal(vorher, (Werte(u), u.Stats.GetTotalAttack(UnitClass.Cavalry), u.Stats.GetTotalArmor(UnitClass.Archer, true)));
            }
    }

    [Fact]
    public void Schmiede_und_Stufe_in_jeder_Reihenfolge()
    {
        foreach (var (neu, schmiede, stufen) in new (Func<UnitEntity>, Tech[], Tech[])[]
                 {
                     (() => Speer(), new[] { Tech.Forging, Tech.ScaleMailArmor }, new[] { Tech.Pikeman, Tech.Halberdier }),
                     (() => new Scout(0, Ort), new[] { Tech.Forging }, new[] { Tech.LightCavalry }),
                     (() => Ritter(), new[] { Tech.Forging }, new[] { Tech.Cavalier, Tech.Paladin }),
                     (() => new Archer(0, Ort), new[] { Tech.Fletching }, new[] { Tech.Crossbowman, Tech.HeavyCrossbowman }),
                 })
        {
            UnitEntity a = neu(), b = neu();
            foreach (var t in schmiede.Concat(stufen)) TechEffects.Apply(t, a);
            foreach (var t in stufen.Concat(schmiede)) TechEffects.Apply(t, b);
            Assert.Equal(Werte(a), Werte(b));
            foreach (var klasse in new[] { UnitClass.Cavalry, UnitClass.Archer, UnitClass.Infantry })
                Assert.Equal(a.Stats.GetTotalAttack(klasse), b.Stats.GetTotalAttack(klasse));
        }
    }

    /// <summary>
    /// Nutzer 2026-12-26: „weiterentwickelte Soldaten sollten sich dann auch etwas weniger schnell besiegen lassen. Sie sind je
    /// nach entwicklung immer besser gepanzert“ - jede Stufe hält gegen dieselben Angreifer mehr Treffer aus als die vorige.
    /// </summary>
    [Fact]
    public void Jede_Stufe_ist_besser_gepanzert_und_haelt_mehr_aus()
    {
        foreach (var (neu, linie) in new (Func<UnitEntity>, UnitLine)[]
                 {
                     (() => new Militia(1, Ort), UnitLine.Militia), (() => Speer(1), UnitLine.Spearman), (() => new Archer(1, Ort), UnitLine.Archer),
                     (() => new Skirmisher(1, Ort), UnitLine.Skirmisher), (() => new Scout(1, Ort), UnitLine.Scout), (() => Ritter(1), UnitLine.Knight),
                 })
            for (int stufe = 1; stufe <= linie.Upgrades.Count; stufe++)
            {
                UnitEntity vorher = Mit(neu(), linie.Upgrades.Take(stufe - 1).ToArray()), jetzt = Mit(neu(), linie.Upgrades.Take(stufe).ToArray());
                Assert.Equal(vorher.Stats.BaseArmor + 1, jetzt.Stats.BaseArmor);
                foreach (var angreifer in new UnitEntity[] { new Militia(0, Ort), Speer(), new Archer(0, Ort), Ritter() })
                    Assert.True(SchlaegeBisTod(angreifer, jetzt) > SchlaegeBisTod(angreifer, vorher) || angreifer is Knight, $"{linie.NameOf(stufe)} gegen {angreifer.Type}");
            }
    }

    // --- Kräfteverhältnis (Nutzer 2026-10-18) -------------------------------------------

    [Fact]
    public void Gleich_weit_entwickelt_schlaegt_der_Reiter_den_Speer_im_Zweikampf()
    {
        Gewinnt(Ritter(1), Speer());
        Gewinnt(Ritter(1), Pikenier());
        Gewinnt(Kavalier(1), Hellebardier());
        Gewinnt(Paladin(1), Hellebardier());
    }

    [Fact]
    public void Der_Speer_trifft_Reiter_auf_jeder_Stufe_am_haertesten()
    {
        Assert.Equal(16, Schlag(Speer(), Ritter(1)));
        Assert.Equal(23, Schlag(Pikenier(), Ritter(1)));
        Assert.Equal(27, Schlag(Hellebardier(), Ritter(1)));
        var langschwert = Mit(new Militia(0, Ort), Tech.ManAtArms, Tech.Swordsman, Tech.LongSwordsman);
        Assert.True(Schlag(Speer(), Ritter(1)) > Schlag(langschwert, Ritter(1)));
        // die leichten Reiter verlieren gegen Speere, und drei Hellebardiere fällen einen Paladin ohne Verlust
        Gewinnt(Speer(), new Scout(1, Ort));
        Gewinnt(Pikenier(), Leichte(1));
        Assert.True(Math.Ceiling(Paladin(1).CurrentHp / (3.0 * Schlag(Hellebardier(), Paladin(1)))) < SchlaegeBisTod(Paladin(1), Hellebardier()));
    }

    [Fact]
    public void Fussvolk_mit_Schwert_schlaegt_den_Speer_und_jede_Stufe_die_vorige()
    {
        Gewinnt(Mit(new Militia(1, Ort), Tech.ManAtArms, Tech.Swordsman), Pikenier());
        Gewinnt(Mit(new Militia(1, Ort), Tech.ManAtArms, Tech.Swordsman, Tech.LongSwordsman), Hellebardier());
        Gewinnt(Pikenier(), Speer(1));
        Gewinnt(Hellebardier(), Pikenier(1));
        Gewinnt(Leichte(), new Scout(1, Ort));
        Gewinnt(Kavalier(), Ritter(1));
        Gewinnt(Paladin(), Kavalier(1));
        Gewinnt(Schwerer(), Mit(new Archer(1, Ort), Tech.Crossbowman));
    }

    [Fact]
    public void Der_Elite_Plaenkler_bleibt_der_Konter_des_Schweren_Armbrustschuetzen()
    {
        var elite = Mit(new Skirmisher(0, Ort), Tech.EliteSkirmisher);
        Assert.True(SchlaegeBisTod(elite, Schwerer(1)) * 2 <= SchlaegeBisTod(Schwerer(1), elite));
        Gewinnt(Kavalier(1), Schwerer());
    }
}
