using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Der Computergegner forscht (Nutzer 2026-12-18: „alles in Punkt 1“): ab der Feudalzeit erst die
/// Wirtschaft (Gold ist sein Engpass), dann die Forschung, die den meisten eigenen Soldaten hilft -
/// nie auf Kosten der nächsten Ausbildung und, ab der Ritterzeit-Forschung, nie auf Kosten des
/// nächsten Aufstiegs. Dafür baut er Schmiede und Universität.
/// </summary>
public class ForschungKiTests
{
    private static readonly ResourceVector Reich = new(9000, 9000, 9000, 9000);

    private static FakeWorld Welt(Age zeit, ResourceVector vorrat, params Tech[] moeglich)
    {
        var w = new FakeWorld { Age = zeit, Resources = vorrat };
        foreach (var t in moeglich)
            w.Researchable.Add(t);
        return w;
    }

    private static FakeWorld Soldaten(FakeWorld w, params (Tech Tech, int Zahl)[] hilft)
    {
        foreach (var (t, n) in hilft)
            w.Improves[t] = n;
        return w;
    }

    // ------------------- ResearchChoice: die Wahl -------------------

    [Fact]
    public void In_der_Dunklen_Zeit_forscht_er_nicht()
    {
        var w = Welt(Age.Dark, Reich, Tech.Loom);
        Assert.Null(ResearchChoice.Next(w));
        w.Age = Age.Feudal;
        Assert.Equal(Tech.Loom, ResearchChoice.Next(w));
    }

    [Fact]
    public void Geht_nichts_forscht_er_nichts()
        => Assert.Null(ResearchChoice.Next(Soldaten(Welt(Age.Imperial, Reich), (Tech.Forging, 20))));

    [Fact]
    public void Erst_die_Wirtschaft_Gold_Nahrung_Holz_Webstuhl_Mauern()
    {
        var w = Soldaten(Welt(Age.Imperial, Reich, Tech.Forging, Tech.Masonry, Tech.Loom, Tech.DoubleBitAxe,
                              Tech.HorseCollar, Tech.GoldMining), (Tech.Forging, 30));
        foreach (var soll in new[] { Tech.GoldMining, Tech.HorseCollar, Tech.DoubleBitAxe, Tech.Loom, Tech.Masonry, Tech.Forging })
        {
            Assert.Equal(soll, ResearchChoice.Next(w));
            w.Researchable.Remove(soll);
        }
        Assert.Null(ResearchChoice.Next(w));
    }

    [Fact]
    public void Was_zu_teuer_ist_haelt_das_Naechste_nicht_auf()
    {
        // Holz fehlt für Goldbergbau, Kummet und Axt - Webstuhl (50 Gold) geht
        var w = Welt(Age.Feudal, new ResourceVector(500, 80, 500, 0), Tech.GoldMining, Tech.HorseCollar, Tech.DoubleBitAxe, Tech.Loom);
        Assert.Equal(Tech.Loom, ResearchChoice.Next(w));
    }

    [Theory]
    [InlineData(200, 135, 40, true)]    // 100 Nahrung + 75 Holz, danach bleiben genau 100 / 60 / 40
    [InlineData(199, 135, 40, false)]
    [InlineData(200, 134, 40, false)]
    [InlineData(200, 135, 39, false)]
    public void Nach_der_Forschung_bleibt_genug_fuer_einen_Soldaten_und_ein_Haus(int nahrung, int holz, int gold, bool geht)
    {
        Assert.Equal(new ResourceVector(100, 60, 40, 0), ResearchChoice.Keep);
        var w = Welt(Age.Feudal, new ResourceVector(nahrung, holz, gold, 0), Tech.GoldMining);
        Assert.Equal(geht ? Tech.GoldMining : null, ResearchChoice.Next(w));
    }

    [Theory]
    [InlineData(Tech.Forging, 2, false)]
    [InlineData(Tech.Forging, 3, true)]
    [InlineData(Tech.LongSwordsman, 3, true)]      // 400 - noch nicht teuer
    [InlineData(Tech.Cavalier, 4, false)]          // 600
    [InlineData(Tech.Cavalier, 5, true)]
    [InlineData(Tech.Paladin, 4, false)]
    [InlineData(Tech.Paladin, 5, true)]
    public void Fuer_wenige_Soldaten_lohnt_es_nicht(Tech tech, int soldaten, bool geht)
    {
        var w = Soldaten(Welt(Age.Imperial, Reich, tech), (tech, soldaten));
        Assert.Equal(geht ? tech : null, ResearchChoice.Next(w));
    }

    [Fact]
    public void Die_Forschung_fuer_die_meisten_Soldaten_zuerst_bei_Gleichstand_die_billigere()
    {
        var w = Soldaten(Welt(Age.Imperial, Reich, Tech.Forging, Tech.Swordsman, Tech.Crossbowman, Tech.Pikeman),
                         (Tech.Forging, 9), (Tech.Swordsman, 6), (Tech.Crossbowman, 12), (Tech.Pikeman, 6));
        Assert.Equal(Tech.Crossbowman, ResearchChoice.Next(w));
        w.Researchable.Remove(Tech.Crossbowman);
        Assert.Equal(Tech.Forging, ResearchChoice.Next(w));
        w.Researchable.Remove(Tech.Forging);
        // beide 6 Soldaten: Pikenier 250, Schwertkämpfer 265
        Assert.Equal(Tech.Pikeman, ResearchChoice.Next(w));
        w.Researchable.Remove(Tech.Pikeman);
        Assert.Equal(Tech.Swordsman, ResearchChoice.Next(w));
    }

    [Fact]
    public void Bei_gleichem_Nutzen_und_gleichem_Preis_gilt_die_Reihenfolge_der_Forschungen()
    {
        // Schmiedekunst 150 Nahrung und Befiederte Pfeile 100 Nahrung + 50 Gold kosten beide 150
        var w = Soldaten(Welt(Age.Feudal, Reich, Tech.Fletching, Tech.Forging), (Tech.Fletching, 4), (Tech.Forging, 4));
        Assert.Equal(Tech.Forging, ResearchChoice.Next(w));
    }

    [Theory]
    [InlineData(Age.Castle, null, 1275, 940, true)]       // 175/100 + Imperialzeit 1000/800 + Rest 100/40
    [InlineData(Age.Castle, null, 1274, 940, false)]
    [InlineData(Age.Castle, null, 1275, 939, false)]
    [InlineData(Age.Castle, Age.Imperial, 275, 140, true)]  // der Aufstieg läuft und ist bezahlt
    [InlineData(Age.Castle, Age.Imperial, 274, 140, false)]
    [InlineData(Age.Imperial, null, 275, 140, true)]
    public void Teure_Forschung_verzoegert_den_Aufstieg_nicht(Age zeit, Age? ziel, int nahrung, int gold, bool geht)
    {
        var w = Soldaten(Welt(zeit, new ResourceVector(nahrung, 500, gold, 0), Tech.Crossbowman), (Tech.Crossbowman, 8));
        w.AgeTarget = ziel;
        Assert.Equal(geht ? Tech.Crossbowman : null, ResearchChoice.Next(w));
    }

    [Fact]
    public void Billige_Forschung_wartet_nicht_auf_den_Aufstieg()
    {
        // Krieger: 100 Nahrung + 40 Gold (unter 200); die Ritterzeit kostete 800 + 200
        var w = Soldaten(Welt(Age.Feudal, new ResourceVector(200, 60, 80, 0), Tech.ManAtArms), (Tech.ManAtArms, 3));
        Assert.Equal(Tech.ManAtArms, ResearchChoice.Next(w));
    }

    [Fact]
    public void Jede_Forschung_des_Spiels_kommt_einmal_dran()
    {
        foreach (var t in Enum.GetValues<Tech>())
        {
            var w = Soldaten(Welt(Age.Imperial, Reich, t), (t, 12));
            // Die Forschungen des Klosters lohnen erst mit Mönchen (F16)
            w.AllMonks.Add(new MonkSnapshot { Id = 901 });
            w.AllMonks.Add(new MonkSnapshot { Id = 902 });
            Assert.Equal(t, ResearchChoice.Next(w));
        }
    }

    [Fact]
    public void Wehrpflicht_Tretkran_und_Baukunst_kommen_nach_der_Armee_und_vor_dem_Kloster()
    {
        var alle = new[] { Tech.Architecture, Tech.TreadmillCrane, Tech.Conscription, Tech.Chemistry, Tech.Faith };
        var w = Soldaten(Welt(Age.Imperial, Reich, alle), (Tech.Chemistry, 12));
        w.AllMonks.Add(new MonkSnapshot { Id = 901 });
        w.AllMonks.Add(new MonkSnapshot { Id = 902 });
        foreach (var soll in new[] { Tech.Chemistry, Tech.Conscription, Tech.TreadmillCrane, Tech.Architecture, Tech.Faith })
        {
            Assert.Equal(soll, ResearchChoice.Next(w));
            w.Researchable.Remove(soll);
        }
        Assert.Null(ResearchChoice.Next(w));
    }

    // ------------------- TechEffects.Affects: wem hilft es? -------------------

    private static UnitEntity[] AlleArten() => new UnitEntity[]
    {
        new Villager(1, new Position(0, 0)), new Militia(1, new Position(0, 0)), new SpearMan(1, new Position(0, 0)),
        new Archer(1, new Position(0, 0)), new Skirmisher(1, new Position(0, 0)), new Scout(1, new Position(0, 0)),
        new Knight(1, new Position(0, 0)), new CamelRider(1, new Position(0, 0)), new Monk(1, new Position(0, 0)),
        new Mangonel(1, new Position(0, 0)), new Ram(1, new Position(0, 0)), new Trebuchet(1, new Position(0, 0)),
        new Longbowman(1, new Position(0, 0)),
    };

    [Fact]
    public void Affects_sagt_genau_wen_Apply_staerker_macht_und_aendert_nichts()
    {
        foreach (var tech in Enum.GetValues<Tech>())
        {
            foreach (var e in AlleArten())
            {
                var (lp, angriff, ruestung) = (e.Stats.HitPoints, e.Stats.BaseAttack, e.Stats.BaseArmor);
                bool sagt = TechEffects.Affects(tech, e);
                Assert.Equal((lp, angriff, ruestung), (e.Stats.HitPoints, e.Stats.BaseAttack, e.Stats.BaseArmor));
                Assert.True(sagt == TechEffects.Apply(tech, e), $"{tech} auf {e.GetType().Name}: Affects {sagt}");
            }
        }
    }

    // ------------------- EconomyAi: forschen und dafür bauen -------------------

    private static FakeWorld Dorf(Age zeit, ResourceVector vorrat, params BuildingType[] dazu)
    {
        var w = new FakeWorld { Resources = vorrat, Age = zeit, PopulationCapacity = 60, PopulationCount = 10 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddBuilding(BuildingType.Barracks, 26, 20, complete: true);
        w.AddBuilding(BuildingType.ArcheryRange, 26, 26, complete: true);
        w.AddBuilding(BuildingType.Market, 14, 26, complete: true);
        int y = 32;
        foreach (var t in dazu)
            w.AddBuilding(t, 20, y += 6, complete: true);
        for (int i = 0; i < 3; i++)
            w.AddVillager(18 + i, 24);
        return w;
    }

    private static List<string> Tick(FakeWorld w, AiProfile? profil = null)
    {
        new EconomyAi(profil ?? AiProfile.Standard).Tick(w, w, 0.1f, new AiContext(1));
        return w.Log;
    }

    [Fact]
    public void Er_gibt_die_gewaehlte_Forschung_in_Auftrag_je_Takt_eine()
    {
        var w = Dorf(Age.Imperial, Reich);
        w.Researchable.Add(Tech.Loom);
        w.Researchable.Add(Tech.GoldMining);
        Assert.Equal(new[] { "research(GoldMining)" }, Tick(w).Where(l => l.StartsWith("research(")));
    }

    [Fact]
    public void Wird_das_Dorf_angegriffen_forscht_er_nicht()
    {
        var w = Dorf(Age.Imperial, Reich);
        w.Researchable.Add(Tech.GoldMining);
        w.AddEnemy(new EnemyInfo(22, 22, IsBuilding: false, Health: 40, Kind: UnitKind.Militia));
        Assert.DoesNotContain(Tick(w), l => l.StartsWith("research("));
    }

    [Fact]
    public void Der_Aufstieg_geht_vor()
    {
        var w = Dorf(Age.Feudal, Reich);
        for (int i = 0; i < 8; i++)
            w.AddSoldier(22, 24);
        w.Researchable.Add(Tech.Loom);
        // Spielzeit nach allen Mindestzeiten der Stufen
        new EconomyAi(AiProfile.Standard).Tick(w, w, 0.1f, new AiContext(1) { Time = 3600 });
        var log = w.Log;
        int auf = log.IndexOf("ageup()"), forscht = log.IndexOf("research(Loom)");
        Assert.True(auf >= 0 && forscht > auf, string.Join(" ", log));
    }

    [Fact]
    public void Nach_dem_Markt_baut_er_eine_Schmiede()
    {
        Assert.Contains(Tick(Dorf(Age.Feudal, new ResourceVector(3000, 175, 300, 0))), l => l.StartsWith("build(Blacksmith,"));
        // zu wenig Holz, zu früh oder schon da
        Assert.DoesNotContain(Tick(Dorf(Age.Feudal, new ResourceVector(3000, 174, 300, 0))), l => l.StartsWith("build(Blacksmith,"));
        Assert.DoesNotContain(Tick(Dorf(Age.Dark, new ResourceVector(3000, 900, 300, 0))), l => l.StartsWith("build(Blacksmith,"));
        Assert.DoesNotContain(Tick(Dorf(Age.Feudal, new ResourceVector(3000, 900, 300, 0), BuildingType.Blacksmith)), l => l.StartsWith("build(Blacksmith,"));

        // ohne Markt kommt erst der Markt
        var ohne = Dorf(Age.Feudal, new ResourceVector(3000, 900, 300, 0));
        ohne.AllBuildings.RemoveAll(b => b.Type == BuildingType.Market);
        Assert.DoesNotContain(Tick(ohne), l => l.StartsWith("build(Blacksmith,"));
    }

    // ------------------- Burg (F17) -------------------

    private static readonly ResourceVector VielStein = new(3000, 100, 300, 650);

    [Fact]
    public void Ab_der_Ritterzeit_baut_er_mit_genug_Stein_eine_Burg_und_nur_eine()
    {
        Assert.Single(Tick(Dorf(Age.Castle, VielStein)), l => l.StartsWith("build(Castle,"));
        Assert.DoesNotContain(Tick(Dorf(Age.Castle, new ResourceVector(3000, 100, 300, 649))), l => l.StartsWith("build(Castle,"));
        Assert.DoesNotContain(Tick(Dorf(Age.Feudal, VielStein)), l => l.StartsWith("build(Castle,"));
        Assert.DoesNotContain(Tick(Dorf(Age.Castle, VielStein, BuildingType.Castle)), l => l.StartsWith("build(Castle,"));

        var baut = Dorf(Age.Castle, VielStein);
        baut.AddBuilding(BuildingType.Castle, 40, 40, complete: false);
        Assert.DoesNotContain(Tick(baut), l => l.StartsWith("build(Castle,"));

        var ohneKaserne = Dorf(Age.Castle, VielStein);
        ohneKaserne.AllBuildings.RemoveAll(b => b.Type == BuildingType.Barracks);
        Assert.DoesNotContain(Tick(ohneKaserne), l => l.StartsWith("build(Castle,"));
    }

    [Fact]
    public void Wachtuerme_des_Profils_gehen_der_Burg_vor()
    {
        Assert.DoesNotContain(Tick(Dorf(Age.Castle, VielStein, BuildingType.Tower), AiProfile.Defense), l => l.StartsWith("build(Castle,"));
        Assert.Contains(Tick(Dorf(Age.Castle, VielStein, BuildingType.Tower, BuildingType.Tower), AiProfile.Defense),
                        l => l.StartsWith("build(Castle,"));
    }

    [Fact]
    public void Mit_fertiger_Burg_kommen_die_Schuetzen_aus_der_Burg()
    {
        // Standard: ein Schütze aus der Burg zusätzlich zur Miliz, bis SoldierTarget / 4 erreicht ist
        var w = Dorf(Age.Castle, Reich, BuildingType.Castle);
        var log = Tick(w);
        Assert.Contains("soldier(Castle,Archer)", log);
        Assert.Contains("soldier(Barracks,Militia)", log);
        var genug = Dorf(Age.Castle, Reich, BuildingType.Castle);
        genug.AddSoldier(22, 24, UnitKind.Archer);
        genug.Queued[UnitKind.Archer] = 1;
        Assert.DoesNotContain("soldier(Castle,Archer)", Tick(genug));
        Assert.DoesNotContain("soldier(Castle,Archer)", Tick(Dorf(Age.Castle, Reich)));

        // gemischte Armee: der Anteil der Schützen kommt aus der Burg statt aus dem Schießstand
        var gemischt = Dorf(Age.Castle, Reich, BuildingType.Castle, BuildingType.Tower, BuildingType.Tower);
        for (int i = 0; i < 4; i++)
            gemischt.AddSoldier(22 + i, 24);
        var mlog = Tick(gemischt, AiProfile.Defense);
        Assert.Contains("soldier(Castle,Archer)", mlog);
        Assert.DoesNotContain("soldier(ArcheryRange,Archer)", mlog);
    }

    [Fact]
    public void Plaenkler_bleiben_im_Schiessstand()
    {
        var w = Dorf(Age.Castle, Reich, BuildingType.Castle);
        Assert.Equal(BuildingType.Castle, EconomyAi.TrainingPlace(w, BuildingType.ArcheryRange, UnitKind.Archer));
        Assert.Equal(BuildingType.ArcheryRange, EconomyAi.TrainingPlace(w, BuildingType.ArcheryRange, UnitKind.Skirmisher));
        Assert.Equal(BuildingType.Barracks, EconomyAi.TrainingPlace(w, BuildingType.Barracks, UnitKind.Militia));
        w.Age = Age.Feudal;
        Assert.Equal(BuildingType.ArcheryRange, EconomyAi.TrainingPlace(w, BuildingType.ArcheryRange, UnitKind.Archer));
        var baustelle = Dorf(Age.Castle, Reich);
        baustelle.AddBuilding(BuildingType.Castle, 40, 40, complete: false);
        Assert.Equal(BuildingType.ArcheryRange, EconomyAi.TrainingPlace(baustelle, BuildingType.ArcheryRange, UnitKind.Archer));
    }

    [Fact]
    public void Ab_der_Ritterzeit_baut_er_mit_reichlich_Holz_eine_Universitaet()
    {
        Assert.Contains(Tick(Dorf(Age.Castle, new ResourceVector(3000, 500, 300, 0), BuildingType.Blacksmith)), l => l.StartsWith("build(University,"));
        Assert.DoesNotContain(Tick(Dorf(Age.Castle, new ResourceVector(3000, 499, 300, 0), BuildingType.Blacksmith)), l => l.StartsWith("build(University,"));
        Assert.DoesNotContain(Tick(Dorf(Age.Feudal, new ResourceVector(3000, 900, 300, 0), BuildingType.Blacksmith)), l => l.StartsWith("build(University,"));
        Assert.DoesNotContain(Tick(Dorf(Age.Castle, new ResourceVector(3000, 900, 300, 0))), l => l.StartsWith("build(University,"));
        Assert.DoesNotContain(Tick(Dorf(Age.Castle, new ResourceVector(3000, 900, 300, 0), BuildingType.Blacksmith, BuildingType.University)), l => l.StartsWith("build(University,"));
    }
}
