using AoE.Core.World;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Die Jahresuhr und die Winterregeln (JZ1): 20 min je Jahr, der Winter 4 min (20 % kürzer
/// als ein Viertel), Frühling, Sommer und Herbst je 5:20 min, Beginn im Frühling; stetige Übergänge für Schnee und Laub; Frost, Saat, Beeren und Schnee-Tempo nur im
/// gemäßigten Klima (Europa, Wiking), in der Wüste (Ägypten) nur Farben.
/// </summary>
public class JahreszeitenTests
{
    private static readonly SeasonClock Uhr = new(SeasonClock.STANDARD_YEAR_SECONDS);

    [Theory]
    [InlineData(0.0, Season.Spring)]
    [InlineData(319.9, Season.Spring)]
    [InlineData(320.0, Season.Summer)]
    [InlineData(639.9, Season.Summer)]
    [InlineData(640.0, Season.Autumn)]
    [InlineData(959.9, Season.Autumn)]
    [InlineData(960.0, Season.Winter)]
    [InlineData(1199.9, Season.Winter)]
    [InlineData(1200.0, Season.Spring)]
    [InlineData(2100.0, Season.Autumn)]
    [InlineData(2160.0, Season.Winter)]
    public void ZwanzigMinutenJeJahrWinterVierMinutenBeginnImFruehling(double sekunden, Season erwartet)
    {
        Assert.Equal(erwartet, Uhr.At(sekunden));
        Assert.Equal(240f, Uhr.LengthOf(Season.Winter));
        Assert.Equal(960f, Uhr.StartOf(Season.Winter));
    }

    // Nutzer 2026-12-13: „mache den Winter 20% Kürzer“ - die Jahreslänge bleibt, wie eingestellt,
    // die Zeit geht zu gleichen Teilen an Frühling, Sommer und Herbst
    [Theory]
    [InlineData(12)]
    [InlineData(20)]
    [InlineData(40)]
    public void WinterIstZwanzigProzentKuerzerAlsEinViertel(int minuten)
    {
        var uhr = SeasonClock.FromMinutes(minuten);
        float jahr = uhr.YearSeconds;
        Assert.Equal(0.8f * jahr / 4f, uhr.LengthOf(Season.Winter), 3);
        foreach (var zeit in new[] { Season.Spring, Season.Summer, Season.Autumn })
            Assert.Equal(jahr * 0.8f / 3f, uhr.LengthOf(zeit), 3);
        Assert.Equal(jahr, uhr.LengthOf(Season.Spring) + uhr.LengthOf(Season.Summer)
                           + uhr.LengthOf(Season.Autumn) + uhr.LengthOf(Season.Winter), 2);
        Assert.Equal(0f, uhr.StartOf(Season.Spring));
        Assert.Equal(jahr - uhr.LengthOf(Season.Winter), uhr.StartOf(Season.Winter), 2);
        // jede Jahreszeit dauert so lange, wie die Uhr sie zeigt (Schritt 0,25 s)
        var dauer = new double[4];
        for (double t = 0; t < jahr; t += 0.25)
            dauer[(int)uhr.At(t)] += 0.25;
        foreach (var zeit in Enum.GetValues<Season>())
            Assert.Equal(uhr.LengthOf(zeit), dauer[(int)zeit], 0);
        Assert.Equal(0f, SeasonClock.FromMinutes(0).LengthOf(Season.Winter));
    }

    [Fact]
    public void JahreZaehlenAbEins()
    {
        Assert.Equal(1, Uhr.Year(0));
        Assert.Equal(1, Uhr.Year(1199));
        Assert.Equal(2, Uhr.Year(1200));
        Assert.Equal(3, Uhr.Year(2500));
    }

    [Fact]
    public void FortschrittUndRestzeitDerJahreszeit()
    {
        Assert.Equal(0f, Uhr.Progress(0));
        Assert.Equal(0.5f, Uhr.Progress(160), 3);
        Assert.Equal(0.5f, Uhr.Progress(480), 3);
        Assert.Equal(0.5f, Uhr.Progress(1080), 3);
        Assert.Equal(120f, Uhr.SecondsIntoSeason(1080), 3);
        Assert.Equal(120.0, Uhr.SecondsUntilNext(1080), 3);
        Assert.Equal(160.0, Uhr.SecondsUntilNext(800), 3);
    }

    [Theory]
    [InlineData(0.0, Season.Winter, 960.0)]
    [InlineData(850.0, Season.Winter, 110.0)]
    [InlineData(960.0, Season.Winter, 1200.0)]     // läuft gerade: der nächste Winter
    [InlineData(1000.0, Season.Winter, 1160.0)]
    [InlineData(1000.0, Season.Spring, 200.0)]
    [InlineData(1200.0, Season.Summer, 320.0)]
    public void SekundenBisZurNaechstenJahreszeit(double jetzt, Season ziel, double erwartet)
    {
        Assert.Equal(erwartet, Uhr.SecondsUntil(ziel, jetzt), 3);
    }

    [Fact]
    public void AusHeisstImmerSommerUndKeinUebergang()
    {
        foreach (var uhr in new[] { new SeasonClock(0f), new SeasonClock(-5f), new SeasonClock(float.NaN), SeasonClock.FromMinutes(0), default })
        {
            Assert.False(uhr.Enabled);
            foreach (double t in new[] { 0.0, 100.0, 950.0, 5000.0 })
            {
                Assert.Equal(Season.Summer, uhr.At(t));
                Assert.Equal(0f, uhr.SnowCover(t));
                Assert.Equal(0f, uhr.AutumnColour(t));
                Assert.Equal(0f, uhr.LeafLoss(t));
                Assert.Equal(0f, uhr.LeafLitter(t));
                Assert.Equal(0f, uhr.SpringGreen(t));
                Assert.Equal(1, uhr.Year(t));
                Assert.True(double.IsPositiveInfinity(uhr.SecondsUntil(Season.Winter, t)));
            }
        }
    }

    [Theory]
    [InlineData(12, 720f)]
    [InlineData(20, 1200f)]
    [InlineData(40, 2400f)]
    public void JahreslaengeAusMinuten(int minuten, float sekunden)
    {
        Assert.Equal(sekunden, SeasonClock.FromMinutes(minuten).YearSeconds);
    }

    [Fact]
    public void SchneeLiegtNachEinerMinuteWinterUndIstNachEinerMinuteFruehlingWeg()
    {
        Assert.Equal(0f, Uhr.SnowCover(959));
        Assert.Equal(0f, Uhr.SnowCover(960));
        Assert.Equal(0.5f, Uhr.SnowCover(990), 3);
        Assert.Equal(1f, Uhr.SnowCover(1020));
        Assert.Equal(1f, Uhr.SnowCover(1199));
        Assert.Equal(1f, Uhr.SnowCover(1200));
        Assert.Equal(0.5f, Uhr.SnowCover(1230), 3);
        Assert.Equal(0f, Uhr.SnowCover(1260));
        Assert.Equal(0f, Uhr.SnowCover(400));
    }

    [Fact]
    public void LaubFaerbtSichInDerErstenHerbsthaelfteUndFaelltImLetztenDrittel()
    {
        Assert.Equal(0f, Uhr.AutumnColour(639));
        Assert.Equal(0.5f, Uhr.AutumnColour(720), 3);
        Assert.Equal(1f, Uhr.AutumnColour(800));
        Assert.Equal(0f, Uhr.LeafLoss(800));
        Assert.Equal(0f, Uhr.LeafLoss(853));
        Assert.Equal(0.5f, Uhr.LeafLoss(640 + 320 * 5 / 6.0), 3);
        Assert.Equal(1f, Uhr.LeafLoss(960));
        Assert.Equal(1f, Uhr.LeafLoss(1199));
        // im Frühling treiben die Bäume erst aus, wenn der Schnee weg ist (60 s), dann in 60 s
        Assert.Equal(1f, Uhr.LeafLoss(1200));
        Assert.Equal(0f, Uhr.SnowCover(1260));
        Assert.Equal(1f, Uhr.LeafLoss(1260));
        Assert.Equal(0.5f, Uhr.LeafLoss(1290), 3);
        Assert.Equal(0f, Uhr.LeafLoss(1320));
        // im kurzen Jahr (12 min, Winter 144 s) ebenso: Schnee und Austrieb je höchstens ein
        // Drittel des Winters (48 s)
        var kurz = SeasonClock.FromMinutes(12);
        Assert.Equal(0f, kurz.SnowCover(720 + 48));
        Assert.Equal(1f, kurz.LeafLoss(720 + 48));
        Assert.Equal(0.5f, kurz.LeafLoss(720 + 72), 3);
        Assert.Equal(0f, kurz.LeafLoss(720 + 96));
        Assert.Equal(0f, Uhr.AutumnColour(1200));
    }

    [Fact]
    public void FruehlingsgruenKommtMitDerSchneeschmelzeUndKlingtZumSommerAb()
    {
        Assert.Equal(0f, Uhr.SpringGreen(1200));
        Assert.Equal(1f, Uhr.SpringGreen(1260 + 50));
        Assert.Equal(0f, Uhr.SpringGreen(1519.99), 2);
        Assert.Equal(0f, Uhr.SpringGreen(1520));
        Assert.Equal(0f, Uhr.SpringGreen(1000));
    }

    /// <summary>Alle Übergänge außer der Laubfarbe springen nie - auch nicht beim Wechsel der
    /// Jahreszeit -, bei jeder Jahreslänge.</summary>
    [Theory]
    [InlineData(12)]
    [InlineData(20)]
    [InlineData(40)]
    public void ErsterFruehlingFolgtAufKeinenWinter(int minuten)
    {
        // Ein neues Spiel beginnt im Frühling, aber nicht verschneit: kein Schnee (der auch
        // bremsen würde), kein Eis, volles Laub, gleich frisches Grün
        var uhr = SeasonClock.FromMinutes(minuten);
        foreach (double t in new[] { 0.0, 1.0, 30.0, uhr.LengthOf(Season.Spring) - 0.01 })
        {
            Assert.True(uhr.FirstSpring(t));
            Assert.Equal(Season.Spring, uhr.At(t));
            Assert.Equal(0f, uhr.SnowCover(t));
            Assert.Equal(0f, uhr.IceCover(t));
            Assert.Equal(0f, uhr.LeafLoss(t));
            Assert.Equal(0f, uhr.LeafLitter(t));
            Assert.Equal(1f, SeasonRules.SpeedFactor(uhr.SnowCover(t), false, Climate.Temperate));
            Assert.Equal(SeasonLook.At(uhr, t, Climate.Temperate).Green, uhr.SpringGreen(t));
        }
        Assert.Equal(1f, uhr.SpringGreen(0));
        // ab dem Sommer und im zweiten Frühling gilt der Ablauf wie immer
        Assert.False(uhr.FirstSpring(uhr.LengthOf(Season.Spring)));
        Assert.Equal(1f, uhr.SnowCover(uhr.YearSeconds));
        Assert.Equal(1f, uhr.IceCover(uhr.YearSeconds));
        Assert.Equal(1f, uhr.LeafLoss(uhr.YearSeconds));
        Assert.Equal(0f, uhr.SpringGreen(uhr.YearSeconds));
        // ohne Jahreszeiten gibt es keinen Frühling
        Assert.False(SeasonClock.FromMinutes(0).FirstSpring(0));
    }

    [Theory]
    [InlineData(12)]
    [InlineData(20)]
    [InlineData(40)]
    public void UebergaengeSindStetig(int minuten)
    {
        var uhr = SeasonClock.FromMinutes(minuten);
        const double schritt = 0.05;
        for (double t = 0; t < uhr.YearSeconds * 2; t += schritt)
        {
            Assert.True(MathF.Abs(uhr.SnowCover(t + schritt) - uhr.SnowCover(t)) < 0.01f, $"Schnee bei {t}");
            Assert.True(MathF.Abs(uhr.LeafLoss(t + schritt) - uhr.LeafLoss(t)) < 0.01f, $"Blattfall bei {t}");
            Assert.True(MathF.Abs(uhr.LeafLitter(t + schritt) - uhr.LeafLitter(t)) < 0.01f, $"Laubstreu bei {t}");
            Assert.True(MathF.Abs(uhr.SpringGreen(t + schritt) - uhr.SpringGreen(t)) < 0.01f, $"Frühlingsgrün bei {t}");
        }
    }

    [Fact]
    public void KurzeJahreStauchenDieUebergaenge()
    {
        // 4 min je Jahr: der Winter dauert 48 s (ab 192 s), der Schnee liegt nach 16 s (ein
        // Drittel davon) und ist im Frühling nach 16 s wieder weg
        var uhr = new SeasonClock(240f);
        Assert.Equal(Season.Autumn, uhr.At(191.9));
        Assert.Equal(Season.Winter, uhr.At(192));
        Assert.Equal(0.5f, uhr.SnowCover(200), 3);
        Assert.Equal(1f, uhr.SnowCover(208));
        Assert.Equal(0f, uhr.SnowCover(256));
    }

    [Theory]
    [InlineData(Season.Spring, Climate.Temperate, true)]
    [InlineData(Season.Summer, Climate.Temperate, true)]
    [InlineData(Season.Autumn, Climate.Temperate, true)]
    [InlineData(Season.Winter, Climate.Temperate, false)]
    [InlineData(Season.Winter, Climate.Desert, true)]
    public void ImWinterWirdNichtGesaetUndBeerenTragenNicht_AusserInDerWueste(Season zeit, Climate klima, bool erlaubt)
    {
        Assert.Equal(erlaubt, SeasonRules.CanSow(zeit, klima));
        Assert.Equal(erlaubt, SeasonRules.BerriesBear(zeit, klima));
        Assert.Equal(!erlaubt, SeasonRules.IsHardWinter(zeit, klima));
    }

    // Nutzer 2026-12-13: „nur im Winter [kann] das Feld nicht bestellt werden … In allen
    // anderen Jahreszeiten schon“ - über zwei ganze Jahre jeder Jahreslänge, sekundengenau
    // an den Grenzen: gesät wird genau außerhalb des Winters [80 % des Jahres, 1 Jahr)
    [Theory]
    [InlineData(12)]
    [InlineData(20)]
    [InlineData(40)]
    public void FelderNurImWinterNicht_SonstImmer(int minuten)
    {
        var uhr = SeasonClock.FromMinutes(minuten);
        double jahr = uhr.YearSeconds;
        for (double t = 0; t < 2 * jahr; t += 0.5)
        {
            double imJahr = t % jahr;
            bool winter = imJahr >= uhr.StartOf(Season.Winter);
            Assert.Equal(!winter, SeasonRules.CanSow(uhr.At(t), Climate.Temperate));
            Assert.True(SeasonRules.CanSow(uhr.At(t), Climate.Desert));
        }
        Assert.Equal((1 - SeasonClock.WINTER_SHARE) * jahr, uhr.StartOf(Season.Winter), 3);
        foreach (int j in new[] { 0, 1 })
        {
            double winterAb = j * jahr + uhr.StartOf(Season.Winter), fruehlingAb = (j + 1) * jahr;
            Assert.True(SeasonRules.CanSow(uhr.At(winterAb - 0.01), Climate.Temperate));
            Assert.False(SeasonRules.CanSow(uhr.At(winterAb), Climate.Temperate));
            Assert.False(SeasonRules.CanSow(uhr.At(fruehlingAb - 0.01), Climate.Temperate));
            Assert.True(SeasonRules.CanSow(uhr.At(fruehlingAb), Climate.Temperate));
        }
        // ohne Jahreszeiten ist immer Sommer
        Assert.True(SeasonRules.CanSow(SeasonClock.FromMinutes(0).At(1000), Climate.Temperate));
    }

    [Fact]
    public void FrostKommtNurBeimBeginnDesWintersImGemaessigtenKlima()
    {
        Assert.True(SeasonRules.FrostAtWinterStart(Season.Autumn, Season.Winter, Climate.Temperate));
        Assert.False(SeasonRules.FrostAtWinterStart(Season.Winter, Season.Winter, Climate.Temperate));
        Assert.False(SeasonRules.FrostAtWinterStart(Season.Winter, Season.Spring, Climate.Temperate));
        Assert.False(SeasonRules.FrostAtWinterStart(Season.Autumn, Season.Winter, Climate.Desert));
        // Ein Spielstand, der im Spätherbst gespeichert wurde und nach einem langen Takt im
        // Winter weiterläuft, bekommt den Frost trotzdem
        Assert.True(SeasonRules.FrostAtWinterStart(Season.Summer, Season.Winter, Climate.Temperate));
    }

    [Fact]
    public void SchneeBremstUmHoechstensFuenfzehnProzentAbseitsDerWege()
    {
        Assert.Equal(1f, SeasonRules.SpeedFactor(0f, false, Climate.Temperate));
        Assert.Equal(0.85f, SeasonRules.SpeedFactor(1f, false, Climate.Temperate), 4);
        Assert.Equal(0.925f, SeasonRules.SpeedFactor(0.5f, false, Climate.Temperate), 4);
        Assert.Equal(1f, SeasonRules.SpeedFactor(1f, true, Climate.Temperate));
        Assert.Equal(1f, SeasonRules.SpeedFactor(1f, false, Climate.Desert));
        Assert.Equal(0.85f, SeasonRules.SpeedFactor(7f, false, Climate.Temperate), 4);
        Assert.Equal(1f, SeasonRules.SpeedFactor(float.NaN, false, Climate.Temperate));
    }

    [Fact]
    public void NamenDerJahreszeiten()
    {
        Assert.Equal("Frühling", SeasonRules.Name(Season.Spring));
        Assert.Equal("Sommer", SeasonRules.Name(Season.Summer));
        Assert.Equal("Herbst", SeasonRules.Name(Season.Autumn));
        Assert.Equal("Winter", SeasonRules.Name(Season.Winter));
        Assert.Equal(Season.Spring, SeasonClock.Next(Season.Winter));
    }

    // --- Winterkleidung (JZ7) ------------------------------------------------------------

    [Theory]
    [InlineData("Einheiten/dorfbewohner_blau", "Einheiten/dorfbewohner_winter_blau")]
    [InlineData("Einheiten/feudal/dorfbewohner_holz1_rot", "Einheiten/feudal/dorfbewohner_holz1_winter_rot")]
    [InlineData("Einheiten/miliz_lauf3_blau", "Einheiten/miliz_lauf3_winter_blau")]
    [InlineData("Einheiten/miliz_winter_blau", null)]      // schon Winter
    [InlineData("Einheiten/miliz", null)]                  // ohne Spielerfarbe
    [InlineData("_blau", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Winterbild_heisst_wie_das_Sommerbild_mit_winter_vor_der_Farbe(string? sommer, string? winter)
    {
        Assert.Equal(winter, WinterClothes.WinterAsset(sommer));
    }

    [Fact]
    public void Winterkleidung_nach_und_nach_mit_dem_Schnee_und_fest_je_Einheit()
    {
        // ohne Schnee niemand, unter der ersten Schwelle niemand, ab der letzten alle
        for (int e = 0; e < 500; e++)
        {
            Assert.False(WinterClothes.Wears(0f, e));
            Assert.False(WinterClothes.Wears(float.NaN, e));
            Assert.False(WinterClothes.Wears(WinterClothes.DRESS_FROM_SNOW, e));
            Assert.True(WinterClothes.Wears(WinterClothes.DRESS_ALL_SNOW + 0.001f, e));
            Assert.True(WinterClothes.Wears(1f, e));
            // wer einmal umgezogen ist, bleibt es bei mehr Schnee (kein Hin und Her)
            bool an = false;
            for (float s = 0f; s <= 1f; s += 0.01f)
            {
                bool jetzt = WinterClothes.Wears(s, e);
                Assert.False(an && !jetzt, $"Einheit {e} zieht sich bei Schnee {s} wieder aus");
                an = jetzt;
            }
        }
        // in der Mitte etwa die Hälfte: das Dorf zieht sich nach und nach um
        int halb = Enumerable.Range(0, 1000).Count(e => WinterClothes.Wears(0.5f, e));
        Assert.InRange(halb, 400, 600);
    }

    private sealed record Figurbild(string Name, int W, int H);

    [Fact]
    public void Eine_Figur_wechselt_nur_ganz_oder_gar_nicht()
    {
        var stand = new Figurbild("stand", 128, 234);
        var lauf = new[] { new Figurbild("lauf1", 128, 234), new Figurbild("lauf2", 128, 234) };
        var holz = new Figurbild("holz1", 281, 305);
        var winter = new Dictionary<Figurbild, Figurbild>
        {
            [stand] = new("stand_w", 128, 234), [lauf[0]] = new("lauf1_w", 128, 234),
            [lauf[1]] = new("lauf2_w", 128, 234), [holz] = new("holz1_w", 281, 305),
        };
        Figurbild? Von(Figurbild b) => winter.GetValueOrDefault(b);
        (int, int) Groesse(Figurbild b) => (b.W, b.H);

        var alle = WinterClothes.CompleteSet(new[] { stand, lauf[0], lauf[1], stand, holz }, Von, Groesse);
        Assert.NotNull(alle);
        Assert.Equal(4, alle!.Count);
        Assert.Equal("holz1_w", alle[holz].Name);

        // ein Gehbild ohne Winterbild: die ganze Figur bleibt im Sommer
        winter.Remove(lauf[1]);
        Assert.Null(WinterClothes.CompleteSet(new[] { stand, lauf[0], lauf[1], holz }, Von, Groesse));
        // ein Winterbild in anderer Größe: ebenso (die Figur spränge im Bild)
        winter[lauf[1]] = new("lauf2_w", 128, 236);
        Assert.Null(WinterClothes.CompleteSet(new[] { stand, lauf[0], lauf[1], holz }, Von, Groesse));
        // keine Bilder: nichts zu wechseln
        Assert.Null(WinterClothes.CompleteSet(Array.Empty<Figurbild>(), Von, Groesse));
    }

    // --- Aussehen (JZ6) ---------------------------------------------------------------

    [Fact]
    public void Look_ohne_Jahreszeiten_ist_schlicht()
    {
        Assert.True(SeasonLook.At(new SeasonClock(0), 1000, Climate.Temperate).IsPlain);
        Assert.True(SeasonLook.At(Uhr, 480, Climate.Temperate).IsPlain);   // Sommermitte
    }

    [Theory]
    [InlineData(10.0)] [InlineData(160.0)] [InlineData(480.0)] [InlineData(720.0)]
    [InlineData(900.0)] [InlineData(965.0)] [InlineData(1080.0)] [InlineData(1230.0)]
    public void Look_gemaessigt_folgt_den_Kurven(double t)
    {
        var l = SeasonLook.At(Uhr, t, Climate.Temperate);
        Assert.Equal(Uhr.SnowCover(t), l.Snow);
        Assert.Equal(Uhr.IceCover(t), l.Ice);
        Assert.Equal(Uhr.LeafLitter(t), l.Litter);
        Assert.Equal(Uhr.LeafLoss(t), l.Bare);
        Assert.Equal(Uhr.SpringGreen(t), l.Green);
        Assert.Equal(Uhr.AutumnColour(t), l.Autumn);
        Assert.Equal(0f, l.Dry);
    }

    [Fact]
    public void Wueste_hat_weder_Schnee_noch_Eis_noch_kahle_Baeume()
    {
        for (double t = 0; t < 2400; t += 7.3)
        {
            var l = SeasonLook.At(Uhr, t, Climate.Desert);
            Assert.True(l.Snow == 0 && l.Ice == 0 && l.Litter == 0 && l.Bare == 0 && l.Autumn == 0, $"t={t}: {l}");
            Assert.InRange(l.Green, 0f, 1f);
            Assert.InRange(l.Dry, 0f, 1f);
        }
        Assert.Equal(1f, SeasonLook.At(Uhr, 480, Climate.Desert).Dry);    // Sommermitte: dürr
        Assert.Equal(1f, SeasonLook.At(Uhr, 1080, Climate.Desert).Green); // Wintermitte: grün
    }

    [Fact]
    public void Look_ist_stetig()
    {
        // Schritt 0,5 s: kein Wert springt um mehr als 0,05 (Autumn ausgenommen, siehe AutumnColour)
        foreach (var klima in new[] { Climate.Temperate, Climate.Desert })
        {
            var vor = SeasonLook.At(Uhr, 0, klima);
            for (double t = 0.5; t < 2400; t += 0.5)
            {
                var l = SeasonLook.At(Uhr, t, klima);
                foreach (var (a, b, n) in new[] { (vor.Green, l.Green, "Green"), (vor.Dry, l.Dry, "Dry"), (vor.Snow, l.Snow, "Snow"),
                                                  (vor.Ice, l.Ice, "Ice"), (vor.Litter, l.Litter, "Litter"), (vor.Bare, l.Bare, "Bare") })
                    Assert.True(MathF.Abs(a - b) <= 0.05f, $"{klima} {n} springt bei t={t}: {a} -> {b}");
                vor = l;
            }
        }
    }

    [Fact]
    public void Eis_kommt_langsamer_als_Schnee()
    {
        Assert.True(Uhr.IceCover(960 + 30) < Uhr.SnowCover(960 + 30));
        Assert.Equal(1f, Uhr.IceCover(960 + SeasonClock.ICE_RAMP_SECONDS));
        Assert.Equal(0f, Uhr.IceCover(SeasonClock.ICE_RAMP_SECONDS + 1));   // Frühling: getaut
    }

    // --- Bilder (JZ7) -------------------------------------------------------------------

    private static byte[] Bild(int w, int h, Func<int, int, (byte R, byte G, byte B, byte A)> f)
    {
        var b = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var (r, g, bl, a) = f(x, y);
                int i = (y * w + x) * 4;
                b[i] = r; b[i + 1] = g; b[i + 2] = bl; b[i + 3] = a;
            }
        return b;
    }

    [Theory]
    [InlineData(40, 120, 30, 1f)]     // Laub
    [InlineData(90, 60, 30, 0f)]      // Rinde
    [InlineData(120, 120, 120, 0f)]   // Grau
    [InlineData(200, 30, 30, 0f)]     // Beere
    public void Laubanteil(byte r, byte g, byte b, float erwartet)
        => Assert.Equal(erwartet, SeasonSprites.Leafiness(r, g, b), 2);

    [Theory]
    [InlineData(AutumnPalette.Beech)]
    [InlineData(AutumnPalette.Birch)]
    [InlineData(AutumnPalette.Red)]
    public void Herbstauflage_faerbt_nur_das_Laub(AutumnPalette palette)
    {
        // links Laub, rechts Rinde, unten eine Zeile durchsichtig
        var src = Bild(16, 9, (x, y) => y == 8 ? ((byte)0, (byte)0, (byte)0, (byte)0)
                                       : x < 8 ? ((byte)50, (byte)130, (byte)35, (byte)255) : ((byte)95, (byte)62, (byte)30, (byte)255));
        var dst = new byte[src.Length];
        SeasonSprites.AutumnOverlay(src, dst, 16, 9, palette);
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 16; x++)
            {
                int i = (y * 16 + x) * 4;
                if (y == 8 || x >= 8)
                    Assert.True(dst[i + 3] == 0 && dst[i] == 0, $"({x},{y}) sollte durchsichtig sein");
                else
                {
                    Assert.InRange(dst[i + 3], 180, 255);
                    Assert.True(dst[i] > dst[i + 1] && dst[i + 1] > dst[i + 2], $"({x},{y}) nicht herbstlich: {dst[i]},{dst[i + 1]},{dst[i + 2]}");
                    Assert.True(dst[i] <= dst[i + 3] && dst[i + 1] <= dst[i + 3], "nicht vormultipliziert");
                }
            }
    }

    [Fact]
    public void Herbstauflage_bleibt_vormultipliziert_am_Rand()
    {
        var src = Bild(8, 8, (x, y) => ((byte)25, (byte)65, (byte)18, (byte)128));   // halbdurchsichtiges Laub
        var dst = new byte[src.Length];
        SeasonSprites.AutumnOverlay(src, dst, 8, 8, AutumnPalette.Oak);
        for (int i = 0; i < dst.Length; i += 4)
        {
            Assert.InRange(dst[i + 3], 1, 128);
            Assert.True(dst[i] <= dst[i + 3] && dst[i + 1] <= dst[i + 3] && dst[i + 2] <= dst[i + 3]);
        }
    }

    [Fact]
    public void Schnee_liegt_oben_auf_dicken_Flaechen_nicht_auf_Zweigen()
    {
        // unit 4: ein Block 40 hoch ab Zeile 10, darüber frei; ein Zweig (2 Bildpunkte dick) in Zeile 3-4
        const int w = 12, h = 60;
        var src = Bild(w, h, (x, y) => y >= 10 && y < 50 || (y == 3 || y == 4) ? ((byte)90, (byte)70, (byte)50, (byte)255) : ((byte)0, (byte)0, (byte)0, (byte)0));
        var dst = new byte[src.Length];
        SeasonSprites.SnowOverlay(src, dst, w, h, 4f);
        byte A(int y) => dst[(y * w + 5) * 4 + 3];
        Assert.InRange(A(10), 240, 255);          // oberste Reihe: voller Schnee
        Assert.InRange(A(13), 240, 255);          // bis eine Welteinheit tief
        Assert.Equal(0, A(25));                    // tief im Block: keiner
        Assert.Equal(0, A(3));                     // dünner Zweig: keiner
        Assert.Equal(0, A(7));                     // durchsichtig bleibt durchsichtig
        Assert.True(dst[(10 * w + 5) * 4 + 2] >= dst[(10 * w + 5) * 4], "Schnee ist bläulich weiß");
    }

    [Fact]
    public void Schnee_auch_auf_einer_Stufe_unter_einer_Luecke()
    {
        // zwei Lagen wie bei einer Tanne: oben ein Block, Lücke, darunter wieder ein Block
        const int w = 6, h = 50;
        var src = Bild(w, h, (x, y) => y is >= 5 and < 20 or >= 24 and < 45 ? ((byte)30, (byte)70, (byte)40, (byte)255) : ((byte)0, (byte)0, (byte)0, (byte)0));
        var dst = new byte[src.Length];
        SeasonSprites.SnowOverlay(src, dst, w, h, 3f);
        Assert.InRange(dst[(24 * w + 2) * 4 + 3], 240, 255);
        Assert.InRange(dst[(5 * w + 2) * 4 + 3], 240, 255);
    }

    [Fact]
    public void Tiefe_Schneekappe_fuer_Daecher()
    {
        // depth 3: auf einem Dach liegt der Schnee dreimal so tief wie auf einem Ast
        const int w = 4, h = 80;
        var src = Bild(w, h, (x, y) => y >= 10 ? ((byte)180, (byte)150, (byte)60, (byte)255) : ((byte)0, (byte)0, (byte)0, (byte)0));
        var flach = new byte[src.Length];
        var tief = new byte[src.Length];
        SeasonSprites.SnowOverlay(src, flach, w, h, 4f);
        SeasonSprites.SnowOverlay(src, tief, w, h, 4f, depth: 3f);
        byte A(byte[] d, int y) => d[(y * w + 1) * 4 + 3];
        Assert.Equal(0, A(flach, 10 + 14));
        Assert.InRange(A(tief, 10 + 11), 240, 255);
        Assert.Equal(0, A(tief, 10 + 31));
    }

    [Fact]
    public void Falsche_Bildgroesse_wird_abgelehnt()
        => Assert.Throws<ArgumentException>(() => SeasonSprites.SnowOverlay(new byte[16], new byte[16], 3, 2, 1f));
}
