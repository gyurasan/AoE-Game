using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Die KI am Markt (F8): ab der Feudalzeit baut sie einen, und sie handelt, wenn ihr eine
/// Ressource ausgeht - Überschuss gegen Gold, oder Nahrung und Holz mit übrigem Gold.
/// </summary>
public class MarktKiTests
{
    readonly EconomyAi ai = new();

    /// <summary>Ein Dorf in der Feudalzeit mit Kaserne, Schießstand und genug Platz im Haus.</summary>
    private static FakeWorld Dorf(ResourceVector vorrat, bool markt = true, bool marktFertig = true,
                                  Age zeitalter = Age.Feudal)
    {
        var w = new FakeWorld { Resources = vorrat, Age = zeitalter, PopulationCapacity = 40, PopulationCount = 10 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddBuilding(BuildingType.Barracks, 26, 20, complete: true);
        w.AddBuilding(BuildingType.ArcheryRange, 26, 26, complete: true);
        if (markt)
            w.AddBuilding(BuildingType.Market, 14, 26, complete: marktFertig);
        for (int i = 0; i < 3; i++)
            w.AddVillager(18 + i, 24);
        return w;
    }

    private static List<string> Handel(FakeWorld w)
        => w.Log.Where(l => l.StartsWith("buy(") || l.StartsWith("sell(")).ToList();

    [Fact]
    public void BautAbDerFeudalzeitNachDemSchiessstandEinenMarkt()
    {
        var w = Dorf(new ResourceVector(2000, 500, 300, 0), markt: false);
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains(w.Log, l => l.StartsWith("build(Market,"));
    }

    [Fact]
    public void BautKeinenMarktInDerDunkelzeitOhneSchiessstandOderMitMarkt()
    {
        var dunkel = Dorf(new ResourceVector(2000, 500, 300, 0), markt: false, zeitalter: Age.Dark);
        ai.Tick(dunkel, dunkel, 0.1f, new AiContext(1));
        Assert.DoesNotContain(dunkel.Log, l => l.StartsWith("build(Market,"));

        var ohneSchiessstand = new FakeWorld { Resources = new ResourceVector(2000, 500, 300, 0), Age = Age.Feudal,
                                               PopulationCapacity = 40, PopulationCount = 10 };
        ohneSchiessstand.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        ohneSchiessstand.AddBuilding(BuildingType.Barracks, 26, 20, complete: true);
        ohneSchiessstand.AddVillager(18, 24);
        new EconomyAi().Tick(ohneSchiessstand, ohneSchiessstand, 0.1f, new AiContext(1));
        Assert.DoesNotContain(ohneSchiessstand.Log, l => l.StartsWith("build(Market,"));

        var imBau = Dorf(new ResourceVector(2000, 500, 300, 0), marktFertig: false);
        new EconomyAi().Tick(imBau, imBau, 0.1f, new AiContext(1));
        Assert.DoesNotContain(imBau.Log, l => l.StartsWith("build(Market,"));
    }

    [Fact]
    public void GehtDasGoldAusVerkauftSieDenGroesstenUeberschuss()
    {
        // Gold 50 unter 200 (Bedarf der Ritterzeit); Stein 800 ist der größte Überschuss -
        // Nahrung bleibt für die Ritterzeit (800 + 300), Holz hat nichts übrig
        var w = Dorf(new ResourceVector(1000, 350, 50, 800));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Equal(new[] { "sell(Stone)" }, Handel(w));
    }

    [Fact]
    public void OhneUeberschussVerkauftSieNichts()
    {
        // Nahrung 1100 = Bedarf 800 + 300: nach dem Verkauf wären es zu wenig
        var w = Dorf(new ResourceVector(1100, 399, 0, 399));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Empty(Handel(w));
    }

    [Fact]
    public void GehtHolzAusKauftSieMitUebrigemGold()
    {
        // Gold 600: nach dem Kauf (130) bleiben 470, mehr als 200 Bedarf + 200 Rückhalt
        var w = Dorf(new ResourceVector(2000, 40, 600, 0));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Equal(new[] { "buy(Wood)" }, Handel(w));
    }

    [Fact]
    public void KauftNichtWennDasGoldFuerDenAufstiegFehlte()
    {
        // 520 - 130 = 390 < 400: das Gold fürs nächste Zeitalter geht vor
        // (Nahrung 1200: kein großer Überschuss, den sie dagegen tauschen könnte)
        var w = Dorf(new ResourceVector(1200, 40, 520, 0));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Empty(Handel(w));

        // Teurer Kurs: auch mit 600 Gold nicht, wenn das Los 250 kostet
        var teuer = Dorf(new ResourceVector(1200, 40, 600, 0));
        teuer.BuyCosts[Resource.Wood] = 250;
        new EconomyAi().Tick(teuer, teuer, 0.1f, new AiContext(1));
        Assert.Empty(Handel(teuer));
    }

    /// <summary>Nutzer 2026-12-23: 17.000 Nahrung und kein Holz - dann soll der Marktplatz tauschen, auch bei der
    /// höchsten Stufe. Kauf 130, Erlös 70 je Los: zwei Lose decken ihn, ein drittes als Reserve.</summary>
    [Fact]
    public void GrossenUeberschussTauschtSieGegenFehlendesHolz()
    {
        foreach (var profil in new[] { AiProfile.Standard, AiProfile.Defense, AiProfile.Sparta })
        {
            var w = Dorf(new ResourceVector(17000, 40, 0, 0));
            new EconomyAi(profil).Tick(w, w, 0.1f, new AiContext(1));
            Assert.Equal(new[] { "sell(Food)", "sell(Food)", "sell(Food)", "buy(Wood)" }, Handel(w));
        }
    }

    [Fact]
    public void TauschtNichtWennDerKursZuSchlechtIst()
    {
        // 130 Gold bei 14 je Los wären elf Lose - dafür verkauft sie nur ein Los gegen Gold
        var w = Dorf(new ResourceVector(5000, 40, 0, 0));
        w.SellGains[Resource.Food] = 14;
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Equal(new[] { "sell(Food)" }, Handel(w));
    }

    [Fact]
    public void GrossenUeberschussVerkauftSieBisZumGoldpolster()
    {
        // Gold 400 reicht für die Ritterzeit (200); Holz ist genug da, Nahrung im Überfluss
        var viel = Dorf(new ResourceVector(5000, 250, 400, 0));
        ai.Tick(viel, viel, 0.1f, new AiContext(1));
        Assert.Equal(new[] { "sell(Food)" }, Handel(viel));

        var genug = Dorf(new ResourceVector(5000, 250, EconomyAi.TradeGoldComfort, 0));
        new EconomyAi().Tick(genug, genug, 0.1f, new AiContext(1));
        Assert.Empty(Handel(genug));
    }

    [Fact]
    public void AufDerInselSpartSieZuerstFuerDenMarkt()
    {
        // Mit Hafen und 120 Holz: kein Feld, das Holz bleibt für den Markt; ab 175 baut sie ihn
        var w = Dorf(new ResourceVector(0, 120, 0, 0), markt: false);
        w.AddBuilding(BuildingType.Dock, 5, 5, complete: true);
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.DoesNotContain(w.Log, l => l.StartsWith("build(Farm,"));

        var reich = Dorf(new ResourceVector(0, 200, 0, 0), markt: false);
        reich.AddBuilding(BuildingType.Dock, 5, 5, complete: true);
        new EconomyAi().Tick(reich, reich, 0.1f, new AiContext(1));
        Assert.Contains(reich.Log, l => l.StartsWith("build(Market,"));
    }

    [Fact]
    public void SteinKauftSieNie()
    {
        var w = Dorf(new ResourceVector(2000, 2000, 5000, 0));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Empty(Handel(w));
    }

    [Fact]
    public void OhneFertigenMarktHandeltSieNicht()
    {
        var ohne = Dorf(new ResourceVector(1000, 350, 50, 800), markt: false);
        ai.Tick(ohne, ohne, 0.1f, new AiContext(1));
        Assert.Empty(Handel(ohne));

        var imBau = Dorf(new ResourceVector(1000, 350, 50, 800), marktFertig: false);
        new EconomyAi().Tick(imBau, imBau, 0.1f, new AiContext(1));
        Assert.Empty(Handel(imBau));
    }

    [Fact]
    public void HoechstensEinHandelJeAbstand()
    {
        var w = Dorf(new ResourceVector(1000, 350, 50, 2000));
        var ctx = new AiContext(1);
        ai.Tick(w, w, 0.1f, ctx);
        Assert.Single(Handel(w));

        // Zwei Sekunden später: noch zu früh
        for (int i = 0; i < 20; i++)
            ai.Tick(w, w, 0.1f, ctx);
        Assert.Single(Handel(w));

        // Nach dem Abstand das nächste Los
        ai.Tick(w, w, (float)EconomyAi.TradeIntervalSeconds, ctx);
        Assert.Equal(2, Handel(w).Count);
    }

    // --- Bugliste 2026-12-19 (4): ohne Leute kauft sie Nahrung für den nächsten Dorfbewohner -----------

    /// <summary>Das Dorf ohne einen einzigen Dorfbewohner: Stadtzentrum, Kaserne, Schießstand, Markt.</summary>
    private static FakeWorld OhneLeute(ResourceVector vorrat, int eingereiht = 0)
    {
        var w = new FakeWorld { Resources = vorrat, Age = Age.Feudal, PopulationCapacity = 20, PopulationCount = 0,
                                VillagerTrainingCount = eingereiht };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddBuilding(BuildingType.Barracks, 26, 20, complete: true);
        w.AddBuilding(BuildingType.ArcheryRange, 26, 26, complete: true);
        w.AddBuilding(BuildingType.Market, 14, 26, complete: true);
        return w;
    }

    [Fact]
    public void OhneDorfbewohnerKauftSieNahrungAuchGegenDieRuecklage()
    {
        // Der Fall der Partie: 500 - 130 = 370 < 400 hielt sonst das Gold für die Ritterzeit fest
        var w = OhneLeute(new ResourceVector(0, 500, 500, 0));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Equal(new[] { "buy(Food)" }, Handel(w));
    }

    [Fact]
    public void OhneDorfbewohnerUndOhneGoldVerkauftSieZuerstHolz()
    {
        // Kauf 130, Erlös 70: zwei Lose decken ihn, ein drittes, weil der Kurs beim Verkaufen fällt
        var w = OhneLeute(new ResourceVector(0, 500, 0, 300));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Equal(new[] { "sell(Wood)", "sell(Wood)", "sell(Wood)", "buy(Food)" }, Handel(w));

        // Mehr Stein als Holz: dann Stein; genau zwei Lose da - ohne das dritte
        var stein = OhneLeute(new ResourceVector(10, 100, 0, 200));
        new EconomyAi().Tick(stein, stein, 0.1f, new AiContext(1));
        Assert.Equal(new[] { "sell(Stone)", "sell(Stone)", "buy(Food)" }, Handel(stein));
    }

    [Fact]
    public void OhneDorfbewohnerHandeltSieNichtWennEsNichtReicht()
    {
        // 100 Holz bringen 70 Gold, das Los kostet 130
        var arm = OhneLeute(new ResourceVector(0, 100, 0, 0));
        ai.Tick(arm, arm, 0.1f, new AiContext(1));
        Assert.Empty(Handel(arm));

        // Nahrung für einen Dorfbewohner ist schon da: kein Notkauf, er wird ausgebildet
        var satt = OhneLeute(new ResourceVector(EconomyAi.VillagerFoodCost, 500, 500, 0));
        new EconomyAi().Tick(satt, satt, 0.1f, new AiContext(1));
        Assert.Empty(Handel(satt));
        Assert.Contains("train()", satt.Log);
    }

    [Fact]
    public void OhneDorfbewohnerGehtDerDorfbewohnerDerKaserneVor()
    {
        // Genug für Miliz und Dorfbewohner, zwei Soldaten (Soll 8): zuerst wird der Dorfbewohner eingereiht -
        // im Spiel nimmt sonst die Miliz die Nahrung, die er braucht
        var w = OhneLeute(new ResourceVector(70, 500, 500, 0));
        for (int i = 0; i < 2; i++)
            w.AddSoldier(24, 24);
        ai.Tick(w, w, 0.1f, new AiContext(1));
        int dorfbewohner = w.Log.IndexOf("train()");
        int soldat = w.Log.FindIndex(l => l.StartsWith("soldier("));
        Assert.True(dorfbewohner >= 0 && (soldat < 0 || dorfbewohner < soldat), string.Join(", ", w.Log));
        Assert.Single(w.Log, l => l == "train()");

        // Ist schon einer eingereiht, bleibt alles wie sonst: erst die Kaserne
        var eingereiht = OhneLeute(new ResourceVector(70, 500, 500, 0), eingereiht: 1);
        for (int i = 0; i < 2; i++)
            eingereiht.AddSoldier(24, 24);
        new EconomyAi().Tick(eingereiht, eingereiht, 0.1f, new AiContext(1));
        int s2 = eingereiht.Log.FindIndex(l => l.StartsWith("soldier("));
        int d2 = eingereiht.Log.IndexOf("train()");
        Assert.True(s2 >= 0 && (d2 < 0 || s2 < d2), string.Join(", ", eingereiht.Log));
    }
}
