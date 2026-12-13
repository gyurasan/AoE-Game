using System;

namespace AoE.Core.World;

/// <summary>Die vier Jahreszeiten in ihrer Reihenfolge; ein Spiel beginnt im Frühling.</summary>
public enum Season { Spring, Summer, Autumn, Winter }

/// <summary>
/// Das Klima einer Karte: <see cref="Temperate"/> (Europa, Wiking) mit Schnee, Frost und
/// Winterregeln, <see cref="Desert"/> (Ägypten) nur mit wechselnden Farben.
/// </summary>
public enum Climate { Temperate, Desert }

/// <summary>
/// Die Jahresuhr (JZ1): welche Jahreszeit gerade ist und wie weit sie fortgeschritten ist,
/// allein aus der Spielzeit. Sie hat keinen eigenen Zustand - ein Spielstand speichert nur
/// die Jahreslänge, alles andere folgt aus <c>GameSeconds</c>.
/// <list type="bullet">
///   <item>Ein Jahr dauert <see cref="YearSeconds"/>, der Winter <see cref="WINTER_SHARE"/>
///         davon, Frühling, Sommer und Herbst teilen sich den Rest zu gleichen Teilen
///         (Standard <see cref="STANDARD_YEAR_SECONDS"/>: 20 min - Frühling, Sommer und Herbst
///         je 5:20 min, Winter 4 min; <see cref="LengthOf"/>, <see cref="StartOf"/>).</item>
///   <item>Bei der Jahreslänge 0 sind die Jahreszeiten aus: es ist immer Sommer, und alle
///         Übergänge stehen auf 0 - das Spiel sieht aus und spielt sich wie ohne Jahreszeiten.</item>
///   <item>Die Übergänge (<see cref="SnowCover"/>, <see cref="LeafLoss"/>,
///         <see cref="LeafLitter"/>, <see cref="SpringGreen"/>) sind stetig in der Zeit: nichts
///         springt beim Wechsel der Jahreszeit. Einzige Ausnahme ist
///         <see cref="AutumnColour"/>, siehe dort.</item>
/// </list>
/// Reine Logik ohne MonoGame.
/// </summary>
public readonly struct SeasonClock
{
    /// <summary>Standard-Jahreslänge: 20 min (Entscheidung des Nutzers 2026-12-13).</summary>
    public const float STANDARD_YEAR_SECONDS = 1200f;

    /// <summary>
    /// Anteil des Winters am Jahr: ein Fünftel, also 20 % kürzer als ein Viertel (Nutzer
    /// 2026-12-13: „mache den Winter 20% Kürzer“). Die Jahreslänge bleibt, wie eingestellt;
    /// die gewonnene Zeit geht zu gleichen Teilen an Frühling, Sommer und Herbst.
    /// </summary>
    public const float WINTER_SHARE = 0.2f;

    /// <summary>So lange braucht der Schnee höchstens, bis er liegt bzw. bis er geschmolzen ist.</summary>
    public const float SNOW_RAMP_SECONDS = 60f;

    /// <summary>So lange treiben die Laubbäume im Frühling höchstens wieder aus - erst, wenn der
    /// Schnee geschmolzen ist (sonst stünde grünes Laub über dem Schnee).</summary>
    public const float LEAF_OUT_SECONDS = 60f;

    /// <summary>So lange frieren die Seen zu und tauen wieder auf - langsamer als der Schnee fällt.</summary>
    public const float ICE_RAMP_SECONDS = 90f;

    /// <summary>Die Uhr für eine Jahreslänge in Sekunden; 0 oder weniger heißt: aus.</summary>
    public SeasonClock(float yearSeconds)
    {
        YearSeconds = yearSeconds > 0f && float.IsFinite(yearSeconds) ? yearSeconds : 0f;
    }

    /// <summary>Die Uhr für eine Jahreslänge in Minuten (Einstellung); 0 heißt: aus.</summary>
    public static SeasonClock FromMinutes(int minutes) => new(minutes > 0 ? minutes * 60f : 0f);

    /// <summary>Jahreslänge in Sekunden, 0 = keine Jahreszeiten.</summary>
    public float YearSeconds { get; }

    /// <summary>Ob es Jahreszeiten gibt.</summary>
    public bool Enabled => YearSeconds > 0f;

    /// <summary>Wie lange <paramref name="season"/> dauert, in Sekunden (0, wenn aus): der Winter
    /// <see cref="WINTER_SHARE"/> des Jahres, jede andere Jahreszeit ein Drittel vom Rest.</summary>
    public float LengthOf(Season season)
        => season == Season.Winter ? YearSeconds * WINTER_SHARE : YearSeconds * (1f - WINTER_SHARE) / 3f;

    /// <summary>Wann <paramref name="season"/> beginnt, in Sekunden seit Jahresbeginn (Frühlingsanfang
    /// 0); die drei Jahreszeiten davor sind gleich lang.</summary>
    public float StartOf(Season season) => (int)season * LengthOf(Season.Spring);

    /// <summary>Sekunden seit Jahresbeginn (Frühlingsanfang), 0 bis unter YearSeconds.</summary>
    private double InYear(double gameSeconds)
    {
        if (!Enabled || gameSeconds <= 0 || double.IsNaN(gameSeconds)) return 0;
        double r = gameSeconds % YearSeconds;
        return r < 0 ? r + YearSeconds : r;
    }

    /// <summary>Die Jahreszeit zur Spielzeit; ohne Jahreszeiten immer Sommer.</summary>
    public Season At(double gameSeconds)
    {
        if (!Enabled) return Season.Summer;
        double y = InYear(gameSeconds);
        if (y >= StartOf(Season.Winter)) return Season.Winter;
        return (Season)Math.Clamp((int)(y / LengthOf(Season.Spring)), 0, 2);
    }

    /// <summary>Wie weit die laufende Jahreszeit ist, von 0 (Beginn) bis unter 1; ohne Jahreszeiten 0.</summary>
    public float Progress(double gameSeconds)
    {
        if (!Enabled) return 0f;
        var season = At(gameSeconds);
        double inSeason = InYear(gameSeconds) - StartOf(season);
        return (float)Math.Clamp(inSeason / LengthOf(season), 0.0, 1.0);
    }

    /// <summary>Sekunden, seit die laufende Jahreszeit begann; ohne Jahreszeiten 0.</summary>
    public float SecondsIntoSeason(double gameSeconds)
        => Enabled ? (float)Math.Max(0.0, InYear(gameSeconds) - StartOf(At(gameSeconds))) : 0f;

    /// <summary>Das wievielte Jahr läuft, ab 1; ohne Jahreszeiten immer 1.</summary>
    public int Year(double gameSeconds)
        => Enabled && gameSeconds > 0 ? (int)(gameSeconds / YearSeconds) + 1 : 1;

    /// <summary>
    /// Ob der erste Frühling des Spiels läuft. Er folgt auf keinen Winter: kein Schnee zum
    /// Schmelzen, kein Eis, volles Laub und gleich frisches Grün - sonst begänne jedes Spiel
    /// verschneit, mit kahlen Bäumen und (Schnee bremst) eine Minute lang langsameren Einheiten.
    /// </summary>
    public bool FirstSpring(double gameSeconds) => Enabled && !(gameSeconds >= StartOf(Season.Summer));

    /// <summary>Die Jahreszeit nach <paramref name="season"/>.</summary>
    public static Season Next(Season season) => (Season)(((int)season + 1) % 4);

    /// <summary>
    /// Sekunden, bis <paramref name="target"/> das nächste Mal beginnt. Läuft sie gerade, zählt
    /// erst ihr nächster Beginn ein Jahr später. Ohne Jahreszeiten: unendlich.
    /// </summary>
    public double SecondsUntil(Season target, double gameSeconds)
    {
        if (!Enabled) return double.PositiveInfinity;
        double start = StartOf(target);
        double now = InYear(gameSeconds);
        double d = start - now;
        if (d <= 0) d += YearSeconds;
        return d;
    }

    /// <summary>Sekunden bis zur nächsten Jahreszeit; ohne Jahreszeiten unendlich.</summary>
    public double SecondsUntilNext(double gameSeconds)
        => Enabled ? LengthOf(At(gameSeconds)) - SecondsIntoSeason(gameSeconds) : double.PositiveInfinity;

    /// <summary>Wie lange ein Übergang dauert: höchstens <paramref name="seconds"/>, bei kurzen
    /// Jahren höchstens ein Drittel der kürzesten Jahreszeit (des Winters) - Schneefall und
    /// Schmelze bleiben gleich lang.</summary>
    private float Ramp(float seconds) => MathF.Max(1f, MathF.Min(seconds, LengthOf(Season.Winter) / 3f));

    private static float Smooth(float x)
    {
        x = Math.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }

    /// <summary>
    /// Wie viel Schnee liegt, von 0 bis 1 - nur der Wert der Uhr, das Klima entscheidet der
    /// Aufrufer (<see cref="SeasonRules.HasSnow"/>). Im Winter wächst die Decke in den ersten
    /// <see cref="SNOW_RAMP_SECONDS"/> von 0 auf 1 und bleibt; im Frühling schmilzt sie in
    /// derselben Zeit (im ersten Frühling des Spiels liegt keiner, <see cref="FirstSpring"/>); sonst 0.
    /// </summary>
    public float SnowCover(double gameSeconds)
    {
        if (!Enabled || FirstSpring(gameSeconds)) return 0f;
        float t = SecondsIntoSeason(gameSeconds) / Ramp(SNOW_RAMP_SECONDS);
        return At(gameSeconds) switch
        {
            Season.Winter => Smooth(t),
            Season.Spring => 1f - Smooth(t),
            _ => 0f,
        };
    }

    /// <summary>
    /// Wie weit sich das Laub an den Bäumen färbt, von 0 (grün) bis 1 (voll herbstlich): im
    /// Herbst über dessen erste Hälfte, im Winter 1, im Frühling und Sommer 0. Als einzige
    /// Kurve springt sie (bei Frühlingsbeginn von 1 auf 0) - dann sind die Bäume kahl
    /// (<see cref="LeafLoss"/> 1), es ist also kein Blatt zu sehen, das die Farbe wechselt.
    /// Für das Laub am Boden gilt <see cref="LeafLitter"/>.
    /// </summary>
    public float AutumnColour(double gameSeconds)
    {
        if (!Enabled) return 0f;
        return At(gameSeconds) switch
        {
            Season.Autumn => Smooth(Progress(gameSeconds) * 2f),
            Season.Winter => 1f,
            _ => 0f,
        };
    }

    /// <summary>
    /// Wie kahl die Laubbäume sind, von 0 (volles Laub) bis 1 (kahl): im letzten Drittel des
    /// Herbsts fallen die Blätter, im Winter bleiben die Bäume kahl, im Frühling treiben sie wieder
    /// aus, sobald der Schnee geschmolzen ist (nach <see cref="SNOW_RAMP_SECONDS"/>), in
    /// <see cref="LEAF_OUT_SECONDS"/>. Im ersten Frühling des Spiels voll belaubt.
    /// </summary>
    public float LeafLoss(double gameSeconds)
    {
        if (!Enabled || FirstSpring(gameSeconds)) return 0f;
        return At(gameSeconds) switch
        {
            Season.Autumn => Smooth((Progress(gameSeconds) - 2f / 3f) * 3f),
            Season.Winter => 1f,
            Season.Spring => 1f - Smooth((SecondsIntoSeason(gameSeconds) - Ramp(SNOW_RAMP_SECONDS)) / Ramp(LEAF_OUT_SECONDS)),
            _ => 0f,
        };
    }

    /// <summary>
    /// Wie viel Laub am Boden liegt, von 0 bis 1: wächst mit dem Blattfall im Herbst, bleibt im
    /// Winter (unter dem Schnee) und verschwindet im Frühling, während der Schnee schmilzt.
    /// </summary>
    public float LeafLitter(double gameSeconds)
    {
        if (!Enabled) return 0f;
        return At(gameSeconds) switch
        {
            Season.Autumn => LeafLoss(gameSeconds),
            Season.Winter => 1f,
            Season.Spring => SnowCover(gameSeconds),
            _ => 0f,
        };
    }

    /// <summary>
    /// Wie frisch und hell das Grün ist, von 0 (wie im Sommer) bis 1: im Frühling voll, sobald
    /// der Schnee weg ist (im ersten Frühling des Spiels von Beginn an), zum Sommer hin über die
    /// zweite Hälfte des Frühlings abklingend.
    /// </summary>
    public float SpringGreen(double gameSeconds)
    {
        if (!Enabled || At(gameSeconds) != Season.Spring) return 0f;
        float p = Progress(gameSeconds);
        float up = FirstSpring(gameSeconds) ? 1f : Smooth(SecondsIntoSeason(gameSeconds) / Ramp(SNOW_RAMP_SECONDS));
        float down = 1f - Smooth((p - 0.5f) * 2f);
        return MathF.Min(up, down);
    }

    /// <summary>
    /// Wie weit die Seen zugefroren sind, von 0 bis 1 (nur Aussehen, JZ6): im Winter über
    /// <see cref="ICE_RAMP_SECONDS"/> zu, im Frühling in derselben Zeit wieder offen (im ersten
    /// Frühling des Spiels gar nicht zu); sonst 0. Wie <see cref="SnowCover"/> nur der Wert der Uhr.
    /// </summary>
    public float IceCover(double gameSeconds)
    {
        if (!Enabled || FirstSpring(gameSeconds)) return 0f;
        float t = SecondsIntoSeason(gameSeconds) / Ramp(ICE_RAMP_SECONDS);
        return At(gameSeconds) switch
        {
            Season.Winter => Smooth(t),
            Season.Spring => 1f - Smooth(t),
            _ => 0f,
        };
    }

    /// <summary>Kurvenhilfe für <see cref="SeasonLook"/>: x von 0 bis 1 weich.</summary>
    internal static float SmoothStep(float x) => Smooth(x);
}

/// <summary>
/// Was man von der Jahreszeit sieht (JZ6/JZ7), jeder Wert von 0 bis 1 - der Bodenshader, die
/// Bäume und die Minikarte lesen nur das. Im Sommer und ohne Jahreszeiten alles 0.
/// <list type="bullet">
///   <item><see cref="Green"/>: frisches, helles Grün (gemäßigt im Frühling; Wüste vom Winter
///   bis in den Frühling, wenn es dort regnet).</item>
///   <item><see cref="Autumn"/>: Gras und Laub gelb bis braun (gemäßigt Herbst und Winter).</item>
///   <item><see cref="Dry"/>: ausgedörrtes, strohgelbes Gras (Wüste im Sommer und Frühherbst).</item>
///   <item><see cref="Snow"/>, <see cref="Ice"/>, <see cref="Litter"/>, <see cref="Bare"/>: Schneedecke,
///   zugefrorene Seen, Laub am Boden, kahle Laubbäume - nur gemäßigt.</item>
/// </list>
/// </summary>
public readonly record struct SeasonLook(float Green, float Autumn, float Dry, float Snow, float Ice, float Litter, float Bare)
{
    /// <summary>Nichts zu sehen: wie im Sommer.</summary>
    public bool IsPlain => Green <= 0f && Autumn <= 0f && Dry <= 0f && Snow <= 0f && Ice <= 0f && Litter <= 0f && Bare <= 0f;

    /// <summary>
    /// Das Aussehen zur Spielzeit <paramref name="gameSeconds"/>.
    /// VERTRAG:
    /// - Ohne Jahreszeiten (clock.Enabled false) default.
    /// - Gemäßigt: Green = SpringGreen, Autumn = AutumnColour, Dry = 0, Snow = SnowCover,
    ///   Ice = IceCover, Litter = LeafLitter, Bare = LeafLoss.
    /// - Wüste: Autumn, Snow, Ice, Litter und Bare 0; Green im Winter über dessen erste Hälfte
    ///   auf 1, im Frühling über dessen zweite Hälfte zurück auf 0, sonst 0; Dry im Sommer über
    ///   dessen erste Hälfte auf 1, im Herbst über dessen zweite Hälfte zurück auf 0, sonst 0.
    /// - Alle Werte zwischen 0 und 1, stetig in der Zeit (bis auf Autumn bei Frühlingsbeginn,
    ///   siehe <see cref="SeasonClock.AutumnColour"/>).
    /// </summary>
    public static SeasonLook At(SeasonClock clock, double gameSeconds, Climate climate)
    {
        if (!clock.Enabled) return default;
        if (climate == Climate.Temperate)
            return new SeasonLook(clock.SpringGreen(gameSeconds), clock.AutumnColour(gameSeconds), 0f,
                                  clock.SnowCover(gameSeconds), clock.IceCover(gameSeconds),
                                  clock.LeafLitter(gameSeconds), clock.LeafLoss(gameSeconds));
        float p = clock.Progress(gameSeconds);
        var season = clock.At(gameSeconds);
        float green = season switch
        {
            Season.Winter => SeasonClock.SmoothStep(p * 2f),
            Season.Spring => 1f - SeasonClock.SmoothStep((p - 0.5f) * 2f),
            _ => 0f,
        };
        float dry = season switch
        {
            Season.Summer => SeasonClock.SmoothStep(p * 2f),
            Season.Autumn => 1f - SeasonClock.SmoothStep((p - 0.5f) * 2f),
            _ => 0f,
        };
        return new SeasonLook(green, 0f, dry, 0f, 0f, 0f, 0f);
    }
}

/// <summary>
/// Die Spielregeln der Jahreszeiten (Entscheidungen des Nutzers 2026-12-13): nur im gemäßigten
/// Klima gibt es Winter mit Schnee und Frost.
/// <list type="bullet">
///   <item>Bei Winterbeginn erfriert das stehende Getreide (<see cref="FrostAtWinterStart"/>).</item>
///   <item>Im Winter wird nicht gesät und nichts wächst nach (<see cref="CanSow"/>).</item>
///   <item>Beerenbüsche tragen im Winter nicht (<see cref="BerriesBear"/>).</item>
///   <item>Schnee bremst Einheiten abseits der Wege (<see cref="SpeedFactor"/>).</item>
/// </list>
/// In der Wüste (Ägypten) wechseln nur die Farben; Felder und Beeren gehen das ganze Jahr.
/// </summary>
public static class SeasonRules
{
    /// <summary>So schnell laufen Einheiten im tiefen Schnee: 15 % langsamer.</summary>
    public const float SNOW_SPEED_FACTOR = 0.85f;

    /// <summary>Ob das Klima einen Winter mit Schnee und Frost kennt.</summary>
    public static bool HasWinter(Climate climate) => climate == Climate.Temperate;

    /// <summary>Ob in diesem Klima Schnee fällt und liegen bleibt.</summary>
    public static bool HasSnow(Climate climate) => HasWinter(climate);

    /// <summary>Ob <paramref name="season"/> im Klima ein Winter mit seinen Regeln ist.</summary>
    public static bool IsHardWinter(Season season, Climate climate)
        => season == Season.Winter && HasWinter(climate);

    /// <summary>Ob gesät werden darf und Felder nachwachsen: nicht im harten Winter.</summary>
    public static bool CanSow(Season season, Climate climate) => !IsHardWinter(season, climate);

    /// <summary>Ob Beerenbüsche tragen: nicht im harten Winter.</summary>
    public static bool BerriesBear(Season season, Climate climate) => !IsHardWinter(season, climate);

    /// <summary>
    /// Ob zwischen den Jahreszeiten <paramref name="before"/> und <paramref name="now"/> der
    /// Frost kam: wenn ein harter Winter begann.
    /// </summary>
    public static bool FrostAtWinterStart(Season before, Season now, Climate climate)
        => before != Season.Winter && IsHardWinter(now, climate);

    /// <summary>
    /// Tempofaktor einer Einheit an Land: 1 ohne Schnee, <see cref="SNOW_SPEED_FACTOR"/> im
    /// tiefen Schnee (<paramref name="snowCover"/> 1), dazwischen anteilig. Auf Wegen und
    /// Trampelpfaden (<paramref name="onPath"/>) und ohne Schnee im Klima immer 1.
    /// </summary>
    public static float SpeedFactor(float snowCover, bool onPath, Climate climate)
    {
        if (onPath || !HasSnow(climate)) return 1f;
        float s = Math.Clamp(float.IsNaN(snowCover) ? 0f : snowCover, 0f, 1f);
        return 1f - (1f - SNOW_SPEED_FACTOR) * s;
    }

    /// <summary>Deutscher Name der Jahreszeit für Leiste und Meldungen.</summary>
    public static string Name(Season season) => season switch
    {
        Season.Spring => "Frühling",
        Season.Summer => "Sommer",
        Season.Autumn => "Herbst",
        _ => "Winter",
    };
}
