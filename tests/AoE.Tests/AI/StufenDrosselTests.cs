using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Bugliste 2026-12-20, Punkte 0, 3 und 4. Nutzer: „nur die "This is Sparta" variante so stark sein
/// darf“ und „Die Leichteste variante sollte sich dann nur verteidigen“. Die Wirtschaft wird je Stufe
/// gedrosselt: höchstens <see cref="AiProfile.MaxVillagers"/> Dorfbewohner (lebende plus eingereihte) und
/// frühestens ab einer Spielminute je Zeitalter (<see cref="AiProfile.EarliestAgeUpSeconds"/>). Sparta
/// steigt ohne Mindestzeit auf. Dazu zählt das Soldaten-Soll auch ohne gemischte Armee die
/// Warteschlange mit (Punkt 4).
/// </summary>
public class StufenDrosselTests
{
    private static FakeWorld Dorf(int dorfbewohner, int platz = 200)
    {
        var w = new FakeWorld { PopulationCount = dorfbewohner, PopulationCapacity = platz,
                                Resources = new ResourceVector(5000, 5000, 5000, 5000) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        for (int i = 0; i < dorfbewohner; i++)
            w.AddVillager(12, 12, UnitStateKind.Gathering, (13, 13, Resource.Food));
        return w;
    }

    private static List<string> Tick(AiProfile p, FakeWorld w, double minuten = 0)
    {
        new EconomyAi(p).Tick(w, w, 0.1f, new AiContext(1) { Time = minuten * 60 });
        return w.Log;
    }

    [Fact]
    public void Die_Stufen_haben_ihre_Drosseln()
    {
        Assert.Equal(40, AiProfile.Defense.MaxVillagers);
        Assert.Equal(50, AiProfile.Standard.MaxVillagers);
        Assert.Equal(100, AiProfile.Sparta.MaxVillagers);
        Assert.Equal((14, 26, 40), (AiProfile.Defense.FeudalMinute, AiProfile.Defense.CastleMinute, AiProfile.Defense.ImperialMinute));
        Assert.Equal((12, 22, 34), (AiProfile.Standard.FeudalMinute, AiProfile.Standard.CastleMinute, AiProfile.Standard.ImperialMinute));
        Assert.Equal((0, 0, 0), (AiProfile.Sparta.FeudalMinute, AiProfile.Sparta.CastleMinute, AiProfile.Sparta.ImperialMinute));
        Assert.Equal(720, AiProfile.Standard.EarliestAgeUpSeconds(Age.Feudal));
        Assert.Equal(1320, AiProfile.Standard.EarliestAgeUpSeconds(Age.Castle));
        Assert.Equal(2040, AiProfile.Standard.EarliestAgeUpSeconds(Age.Imperial));
        Assert.Equal(0, AiProfile.Standard.EarliestAgeUpSeconds(Age.Dark));
        Assert.Equal(0, AiProfile.Sparta.EarliestAgeUpSeconds(Age.Imperial));
    }

    [Fact]
    public void Ohne_Angabe_keine_Drossel()
    {
        var p = new AiProfile();
        Assert.Equal(0, p.MaxVillagers);
        Assert.Equal(0, p.EarliestAgeUpSeconds(Age.Imperial));
    }

    [Theory]
    [InlineData(0, 40)]
    [InlineData(1, 50)]
    [InlineData(2, 100)]
    public void Dorfbewohner_bis_zur_Obergrenze_der_Stufe(int stufe, int grenze)
    {
        var p = AiProfile.ForLevel(stufe);
        Assert.Contains("train()", Tick(p, Dorf(grenze - 1)));
        Assert.DoesNotContain("train()", Tick(p, Dorf(grenze)));
        // Eingereihte zählen mit
        var w = Dorf(grenze - 1);
        w.VillagerTrainingCount = 1;
        Assert.DoesNotContain("train()", Tick(p, w));
    }

    [Fact]
    public void Ohne_Obergrenze_bis_zur_Bevoelkerungsgrenze()
    {
        var p = new AiProfile();
        Assert.Contains("train()", Tick(p, Dorf(150)));
    }

    private static FakeWorld Aufstiegsbereit(Age alter)
    {
        var w = new FakeWorld { Age = alter, PopulationCount = 20, PopulationCapacity = 60,
                                Resources = new ResourceVector(5000, 5000, 5000, 5000) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        w.AddBuilding(BuildingType.Barracks, 20, 10, complete: true);
        for (int i = 0; i < 6; i++) w.AddSoldier(30, 30, UnitKind.Militia);
        return w;
    }

    [Theory]
    [InlineData(1, Age.Dark, 12)]
    [InlineData(1, Age.Feudal, 22)]
    [InlineData(1, Age.Castle, 34)]
    [InlineData(0, Age.Dark, 14)]
    [InlineData(0, Age.Feudal, 26)]
    [InlineData(0, Age.Castle, 40)]
    public void Aufstieg_erst_ab_der_Minute_der_Stufe(int stufe, Age jetzt, int minute)
    {
        var p = AiProfile.ForLevel(stufe);
        Assert.DoesNotContain("ageup()", Tick(p, Aufstiegsbereit(jetzt), minute - 0.5));
        Assert.Contains("ageup()", Tick(p, Aufstiegsbereit(jetzt), minute));
    }

    [Fact]
    public void Sparta_steigt_ohne_Mindestzeit_auf()
    {
        Assert.Contains("ageup()", Tick(AiProfile.Sparta, Aufstiegsbereit(Age.Dark), 0));
    }

    [Fact]
    public void Eingereihte_Soldaten_zaehlen_fuer_den_Aufstieg()
    {
        // Partie auf Ägypten (2026-12-20): seit das Soll die Warteschlange mitzählt, standen bei „Standard“ oft
        // nur 3 Milizen im Feld und 5 bezahlt in der Kaserne. Wurden die 3 aufgerieben, stieg die KI nie auf und
        // saß mit 5000 Nahrung in der Dunklen Zeit, bis ihr Stadtzentrum fiel (Minute 19,9).
        var w = new FakeWorld { Age = Age.Dark, PopulationCount = 50, PopulationCapacity = 60,
                                Resources = new ResourceVector(5000, 5000, 5000, 5000) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        w.AddBuilding(BuildingType.Barracks, 20, 10, complete: true);
        for (int i = 0; i < 3; i++) w.AddSoldier(30, 30, UnitKind.Militia);
        w.Queued[UnitKind.Militia] = 2;                                   // 3 + 2 = AgeUpArmy 5
        Tick(AiProfile.Standard, w, 12);
        Assert.Contains("ageup()", w.Log);

        var zuWenig = new FakeWorld { Age = Age.Dark, PopulationCount = 50, PopulationCapacity = 60,
                                      Resources = new ResourceVector(5000, 5000, 5000, 5000) };
        zuWenig.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        zuWenig.AddBuilding(BuildingType.Barracks, 20, 10, complete: true);
        for (int i = 0; i < 3; i++) zuWenig.AddSoldier(30, 30, UnitKind.Militia);
        zuWenig.Queued[UnitKind.Militia] = 1;                             // 3 + 1 < 5
        Tick(AiProfile.Standard, zuWenig, 12);
        Assert.DoesNotContain("ageup()", zuWenig.Log);
    }

    [Fact]
    public void Das_Soll_zaehlt_die_Warteschlange_mit()
    {
        // Standard: Soll 8, ohne gemischte Armee. 7 im Feld und 1 eingereiht sind 8 - keine neue Miliz.
        var w = new FakeWorld { PopulationCount = 20, PopulationCapacity = 60,
                                Resources = new ResourceVector(5000, 5000, 5000, 5000) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        w.AddBuilding(BuildingType.Barracks, 20, 10, complete: true);
        for (int i = 0; i < 7; i++) w.AddSoldier(30, 30, UnitKind.Militia);
        Assert.Equal(8, AiProfile.Standard.SoldierTarget);
        w.Queued[UnitKind.Militia] = 1;
        Assert.DoesNotContain(Tick(AiProfile.Standard, w), l => l.StartsWith("soldier("));

        // 7 im Feld, keiner eingereiht: eine Miliz kommt dazu
        var leer = new FakeWorld { PopulationCount = 20, PopulationCapacity = 60,
                                   Resources = new ResourceVector(5000, 5000, 5000, 5000) };
        leer.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        leer.AddBuilding(BuildingType.Barracks, 20, 10, complete: true);
        for (int i = 0; i < 7; i++) leer.AddSoldier(30, 30, UnitKind.Militia);
        Assert.Contains(Tick(AiProfile.Standard, leer), l => l.StartsWith("soldier(Barracks,"));
    }
}
