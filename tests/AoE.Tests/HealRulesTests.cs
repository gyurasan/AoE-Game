using AoE.Core.Combat;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>Heilen durch Mönche (F16): wer heilt, wen er heilen kann, das Tempo mit
/// Übertrag und die Reichweite.</summary>
public class HealRulesTests
{
    static readonly Position Ort = new(5, 5);

    static T Verwundet<T>(T einheit, int fehlt) where T : UnitEntity
    {
        einheit.CurrentHp = einheit.Stats.HitPoints - fehlt;
        return einheit;
    }

    // --- Wer heilt ---

    [Fact]
    public void Nur_der_Moench_heilt()
    {
        Assert.True(HealRules.IsHealer(new Monk(0, Ort)));
        Assert.False(HealRules.IsHealer(new Villager(0, Ort)));
        Assert.False(HealRules.IsHealer(new Militia(0, Ort)));
        Assert.False(HealRules.IsHealer(new Archer(0, Ort)));
        Assert.False(HealRules.IsHealer(null));
    }

    // --- Was sich heilen lässt ---

    [Theory]
    [InlineData("Villager", true)]
    [InlineData("Militia", true)]
    [InlineData("Archer", true)]
    [InlineData("Scout", true)]
    [InlineData("Monk", true)]
    [InlineData("Ram", false)]
    [InlineData("Mangonel", false)]
    [InlineData("Trebuchet", false)]
    [InlineData("TransportShip", false)]
    [InlineData("WarShip", false)]
    [InlineData("FishingBoat", false)]
    [InlineData("Building", false)]
    public void Geraete_Schiffe_und_Gebaeude_heilt_kein_Moench(string typ, bool erwartet)
        => Assert.Equal(erwartet, HealRules.Healable(typ));

    [Fact]
    public void Ohne_Typ_gilt_heilbar()
        => Assert.True(HealRules.Healable(null));

    // --- Wen ein Mönch jetzt heilen kann ---

    [Fact]
    public void Eigene_verwundete_Einheit_wird_geheilt()
    {
        var moench = new Monk(0, Ort);
        Assert.True(HealRules.CanHeal(moench, Verwundet(new Militia(0, Ort), 10)));
        Assert.True(HealRules.CanHeal(moench, Verwundet(new Villager(0, Ort), 1)));
        Assert.True(HealRules.CanHeal(moench, Verwundet(new Monk(0, Ort), 5)));   // ein anderer Mönch
    }

    [Fact]
    public void Unverletzte_fremde_tote_und_eigene_Person_nicht()
    {
        var moench = new Monk(0, Ort);
        Assert.False(HealRules.CanHeal(moench, new Militia(0, Ort)));                 // voll
        Assert.False(HealRules.CanHeal(moench, Verwundet(new Militia(1, Ort), 10)));   // fremd
        var tot = new Militia(0, Ort) { CurrentHp = 0 };
        Assert.False(HealRules.CanHeal(moench, tot));                                  // tot
        Verwundet(moench, 10);
        Assert.False(HealRules.CanHeal(moench, moench));                                // sich selbst
        Assert.False(HealRules.CanHeal(moench, null));
        Assert.False(HealRules.CanHeal(null, Verwundet(new Militia(0, Ort), 10)));
    }

    [Fact]
    public void Nur_ein_lebender_Moench_heilt()
    {
        var patient = Verwundet(new Militia(0, Ort), 10);
        Assert.False(HealRules.CanHeal(Verwundet(new Militia(0, Ort), 1), patient));     // kein Mönch
        Assert.False(HealRules.CanHeal(new Monk(0, Ort) { CurrentHp = 0 }, patient));   // toter Mönch
    }

    [Fact]
    public void Geraete_Schiffe_und_Gebaeude_bleiben_wie_sie_sind()
    {
        var moench = new Monk(0, Ort);
        Assert.False(HealRules.CanHeal(moench, Verwundet(new Ram(0, Ort), 20)));
        Assert.False(HealRules.CanHeal(moench, Verwundet(new Mangonel(0, Ort), 20)));
        Assert.False(HealRules.CanHeal(moench, Verwundet(new TransportShip(0, Ort), 20)));
        Assert.False(HealRules.CanHeal(moench, Verwundet(new FishingBoat(0, Ort), 20)));
        var haus = BuildingEntity.Create(BuildingType.House, 0, Ort);
        haus.CurrentHp = haus.Stats.HitPoints - 50;
        Assert.False(HealRules.CanHeal(moench, haus));
    }

    // --- Tempo mit Übertrag ---

    [Fact]
    public void Bruchteile_sammeln_sich_zu_ganzen_Lebenspunkten()
    {
        float uebertrag = 0f;
        Assert.Equal(0, HealRules.Tick(ref uebertrag, 0.4f));
        Assert.Equal(0.4f * HealRules.HP_PER_SECOND, uebertrag, 3);
        int summe = 0;
        // 60 Bilder je Sekunde, 10 Sekunden lang: 10 * HP_PER_SECOND Lebenspunkte, ohne Verlust
        uebertrag = 0f;
        for (int i = 0; i < 600; i++)
            summe += HealRules.Tick(ref uebertrag, 1f / 60f);
        Assert.InRange(summe, (int)(10 * HealRules.HP_PER_SECOND) - 1, (int)(10 * HealRules.HP_PER_SECOND));
        Assert.InRange(uebertrag, 0f, 1f);
    }

    [Fact]
    public void Langer_Schritt_gibt_mehrere_Punkte_und_behaelt_den_Rest()
    {
        float uebertrag = 0.25f;
        int punkte = HealRules.Tick(ref uebertrag, 2.5f / HealRules.HP_PER_SECOND);
        Assert.Equal(2, punkte);
        Assert.Equal(0.75f, uebertrag, 3);
    }

    [Fact]
    public void Heilkunde_verdoppelt_das_Tempo()
    {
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

        Assert.Equal(HealRules.HP_PER_SECOND, HealRules.HpPerSecond(new TechProgress()));
        Assert.Equal(HealRules.HP_PER_SECOND, HealRules.HpPerSecond(null));
        Assert.Equal(HealRules.HP_PER_SECOND, HealRules.HpPerSecond(Erforscht(Tech.Faith, Tech.Sanctity)));
        Assert.Equal(2f * HealRules.HP_PER_SECOND, HealRules.HpPerSecond(Erforscht(Tech.HerbalMedicine)));
        var laufend = new TechProgress();
        laufend.Begin(Tech.HerbalMedicine);
        Assert.Equal(HealRules.HP_PER_SECOND, HealRules.HpPerSecond(laufend));   // erst fertig zählt
    }

    [Fact]
    public void Ohne_Zeit_heilt_nichts()
    {
        float uebertrag = 0.5f;
        Assert.Equal(0, HealRules.Tick(ref uebertrag, 0f));
        Assert.Equal(0, HealRules.Tick(ref uebertrag, -1f));
        Assert.Equal(0.5f, uebertrag);
    }

    // --- Reichweite ---

    [Theory]
    [InlineData(0f, true)]
    [InlineData(100f, true)]
    [InlineData(128f, true)]     // genau 4 Kacheln à 32
    [InlineData(128.5f, false)]
    [InlineData(500f, false)]
    public void Reichweite_vier_Kacheln(float abstand, bool erwartet)
        => Assert.Equal(erwartet, HealRules.InRange(abstand, 32));
}
