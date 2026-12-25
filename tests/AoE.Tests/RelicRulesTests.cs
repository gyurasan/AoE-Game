using AoE.Core.Economy;
using Xunit;

namespace AoE.Tests;

/// <summary>Reliquien (F16): wie viele eine Karte bekommt und wohin sie kommen.</summary>
public class RelicRulesTests
{
    static double Abstand((int X, int Y) a, (int X, int Y) b)
        => Math.Sqrt((double)(a.X - b.X) * (a.X - b.X) + (double)(a.Y - b.Y) * (a.Y - b.Y));

    [Theory]
    [InlineData(90, 90, 5)]
    [InlineData(128, 128, 7)]
    [InlineData(181, 181, 10)]
    [InlineData(32, 32, 2)]
    [InlineData(120, 68, 5)]      // Standardfläche im Bildschirmformat 16:9
    [InlineData(10, 10, 2)]
    [InlineData(0, 90, 0)]
    [InlineData(90, -1, 0)]
    public void Anzahl_nach_Kartengroesse(int breite, int hoehe, int soll)
        => Assert.Equal(soll, RelicRules.CountFor(breite, hoehe));

    [Fact]
    public void Gold_je_Reliquie_dreissig_je_Minute()
        => Assert.Equal(30f, RelicRules.GOLD_PER_SECOND * 60f, 3);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Plaetze_auf_freier_Standardkarte_halten_alle_Abstaende(int saat)
    {
        var s1 = (X: 12, Y: 45);
        var s2 = (X: 77, Y: 45);
        var plaetze = RelicRules.ChoosePlaces(90, 90, (_, _) => true, s1, s2, 5, new Random(saat));
        Assert.Equal(5, plaetze.Count);
        Assert.Equal(5, plaetze.Distinct().Count());
        foreach (var p in plaetze)
        {
            double d1 = Abstand(p, s1), d2 = Abstand(p, s2);
            Assert.True(Math.Min(d1, d2) >= RelicRules.MIN_START_DISTANCE, $"{p}: {d1:F1} / {d2:F1}");
            Assert.True(Math.Abs(d1 - d2) <= RelicRules.MAX_FAIRNESS_GAP * Math.Max(d1, d2) + 1e-9,
                        $"{p} liegt einem Spieler deutlich näher: {d1:F1} / {d2:F1}");
            Assert.InRange(p.X, 0, 89);
            Assert.InRange(p.Y, 0, 89);
            foreach (var q in plaetze.Where(q => q != p))
                Assert.True(Abstand(p, q) >= RelicRules.MIN_SPACING, $"{p} und {q} zu nah");
        }
    }

    [Fact]
    public void Gleiche_Saat_gleiche_Plaetze()
    {
        var a = RelicRules.ChoosePlaces(90, 90, (_, _) => true, (10, 10), (80, 80), 5, new Random(42));
        var b = RelicRules.ChoosePlaces(90, 90, (_, _) => true, (10, 10), (80, 80), 5, new Random(42));
        Assert.Equal(a, b);
        var c = RelicRules.ChoosePlaces(90, 90, (_, _) => true, (10, 10), (80, 80), 5, new Random(43));
        Assert.NotEqual(a, c);
    }

    [Fact]
    public void Nur_freie_Kacheln()
    {
        // frei ist nur jede dritte Spalte
        bool Frei(int x, int y) => x % 3 == 0;
        var plaetze = RelicRules.ChoosePlaces(90, 90, Frei, (12, 45), (77, 45), 5, new Random(7));
        Assert.Equal(5, plaetze.Count);
        Assert.All(plaetze, p => Assert.Equal(0, p.X % 3));
    }

    [Fact]
    public void Erster_Durchgang_nur_faire_ferne_Plaetze()
    {
        // Genau eine faire, ferne Kachel; der Zufall bestimmt nur die Reihenfolge der Ziehung.
        // Frei sind (45, 10) (fair) und (5, 10) (zu nah an Start 1).
        bool Frei(int x, int y) => (x, y) == (45, 10) || (x, y) == (5, 10);
        var plaetze = RelicRules.ChoosePlaces(90, 90, Frei, (10, 60), (80, 60), 1, new Random(3));
        Assert.Equal(new[] { (45, 10) }, plaetze);
    }

    [Fact]
    public void Auf_kleiner_Karte_lockern_die_weiteren_Durchgaenge()
    {
        // Testkarte 32 × 32, Startplätze 20 Kacheln auseinander: mit 15 Kacheln Abstand zu beiden
        // gibt es kaum einen fairen Platz - Durchgang 2 und 3 füllen auf.
        var s1 = (X: 6, Y: 16);
        var s2 = (X: 26, Y: 16);
        var plaetze = RelicRules.ChoosePlaces(32, 32, (_, _) => true, s1, s2, 2, new Random(1));
        Assert.Equal(2, plaetze.Count);
        Assert.NotEqual(plaetze[0], plaetze[1]);
        Assert.All(plaetze, p => Assert.True(Math.Min(Abstand(p, s1), Abstand(p, s2)) >= RelicRules.MIN_START_DISTANCE / 2.0));
    }

    [Fact]
    public void Dritter_Durchgang_nimmt_jede_freie_Kachel()
    {
        // Frei sind nur zwei Kacheln direkt neben Start 1
        bool Frei(int x, int y) => (x, y) == (11, 10) || (x, y) == (12, 10);
        var plaetze = RelicRules.ChoosePlaces(90, 90, Frei, (10, 10), (80, 80), 5, new Random(9));
        Assert.Equal(2, plaetze.Count);
        Assert.Contains((11, 10), plaetze);
        Assert.Contains((12, 10), plaetze);
    }

    [Fact]
    public void Ohne_freie_Kachel_oder_Anzahl_leer_und_ohne_Zufall()
    {
        Assert.Empty(RelicRules.ChoosePlaces(90, 90, (_, _) => false, (10, 10), (80, 80), 5, new Random(1)));
        var zufall = new ZaehlZufall();
        Assert.Empty(RelicRules.ChoosePlaces(90, 90, (_, _) => true, (10, 10), (80, 80), 0, zufall));
        Assert.Empty(RelicRules.ChoosePlaces(90, 90, (_, _) => true, (10, 10), (80, 80), -2, zufall));
        Assert.Equal(0, zufall.Aufrufe);
    }

    [Fact]
    public void Nie_mehr_als_verlangt()
    {
        var plaetze = RelicRules.ChoosePlaces(181, 181, (_, _) => true, (20, 90), (160, 90), 10, new Random(5));
        Assert.Equal(10, plaetze.Count);
    }

    /// <summary>Zählt die Aufrufe von Next - ohne Anzahl darf der Zufall nicht befragt werden.</summary>
    sealed class ZaehlZufall : Random
    {
        public int Aufrufe;
        public override int Next(int maxValue) { Aufrufe++; return base.Next(maxValue); }
        public override int Next() { Aufrufe++; return base.Next(); }
        public override int Next(int minValue, int maxValue) { Aufrufe++; return base.Next(minValue, maxValue); }
        public override double NextDouble() { Aufrufe++; return base.NextDouble(); }
    }
}
