using AoE.Core.Economy;
using AoE.Core.Entities;

namespace AoE.Core.Combat;

/// <summary>
/// Regeln der Mönche (F16, Nutzer 2026-12-06: „wofür kann ein Kloster gebaut werden. Hier muss
/// noch ein Sinn dazu“) - reine Logik ohne MonoGame. Ein Mönch bekehrt feindliche Einheiten: nach
/// einigen Sekunden wechselt das Ziel die Seite. Danach muss er sich erholen, bevor er wieder
/// bekehren kann. Das Heilen regelt <see cref="HealRules"/>. Werte nach AoE II.
/// </summary>
public static class MonkRules
{
    /// <summary>Bis zu dieser Luftlinie in Kacheln bekehrt ein Mönch (AoE II: 9).</summary>
    public const float CONVERT_RANGE_TILES = 9f;

    /// <summary>Kürzeste Dauer einer Bekehrung in Sekunden.</summary>
    public const float CONVERT_MIN_SECONDS = 4f;

    /// <summary>Längste Dauer einer Bekehrung in Sekunden (ohne Glaube).</summary>
    public const float CONVERT_MAX_SECONDS = 10f;

    /// <summary>Faktor auf die Dauer, wenn der Besitzer des Ziels Glaube (<see cref="Tech.Faith"/>) erforscht hat.</summary>
    public const float FAITH_FACTOR = 1.5f;

    /// <summary>So lange erholt sich ein Mönch nach einer gelungenen Bekehrung, in Sekunden.</summary>
    public const float REST_SECONDS = 30f;

    /// <summary>Mehr Lebenspunkte je Mönch durch Heiligkeit (<see cref="Tech.Sanctity"/>).</summary>
    public const int SANCTITY_HP = 15;

    /// <summary>
    /// Kann ein Mönch <paramref name="target"/> bekehren?
    /// VERTRAG: false, wenn target null ist, nicht lebt (IsAlive false) oder eines davon ist:
    /// BuildingEntity, Ram, Mangonel, Trebuchet, Monk, TransportShip, WarShip, FishingBoat. Sonst true.
    /// Wem das Ziel gehört, prüft der Aufrufer.
    /// </summary>
    public static bool CanConvert(UnitEntity target)
    {
        if (target is null || !target.IsAlive)
            return false;
        if (target is BuildingEntity or Ram or Mangonel or Trebuchet or Monk or TransportShip or WarShip or FishingBoat)
            return false;
        return true;
    }

    /// <summary>
    /// Wie lange eine Bekehrung dauert, in Sekunden, aus einer Zufallszahl.
    /// VERTRAG: r ist <paramref name="roll"/> auf 0 bis 1 begrenzt (kleiner als 0 zählt als 0,
    /// größer als 1 als 1, NaN als 0). Dauer = CONVERT_MIN_SECONDS + (float)r *
    /// (CONVERT_MAX_SECONDS - CONVERT_MIN_SECONDS); ist <paramref name="targetHasFaith"/> true,
    /// mal FAITH_FACTOR.
    /// </summary>
    public static float ConversionSeconds(double roll, bool targetHasFaith)
    {
        double r = double.IsNaN(roll) ? 0 : Math.Clamp(roll, 0, 1);
        float seconds = CONVERT_MIN_SECONDS + (float)r * (CONVERT_MAX_SECONDS - CONVERT_MIN_SECONDS);
        if (targetHasFaith)
            seconds *= FAITH_FACTOR;
        return seconds;
    }
}

/// <summary>
/// Gleichmäßiger Zufluss in ganzen Stücken (F16), etwa Reliquiengold in Goldstücken. Der Bruchteil
/// bleibt im Speicher <c>carry</c> bis zum nächsten Schritt, so geht über viele kleine Zeitschritte
/// nichts verloren.
/// </summary>
public static class Accrual
{
    /// <summary>
    /// Ein Zeitschritt.
    /// VERTRAG: Ist <paramref name="perSecond"/> nicht größer als 0 oder <paramref name="dt"/> nicht
    /// größer als 0: Rückgabe 0, carry bleibt unverändert. Sonst carry += perSecond * dt; die
    /// ganzen Stücke darin (abgerundet, (int)MathF.Floor(carry)) werden zurückgegeben und von
    /// carry abgezogen - danach gilt 0 &lt;= carry &lt; 1, sofern carry vorher nicht negativ war.
    /// </summary>
    public static int Step(ref float carry, float perSecond, float dt)
    {
        if (perSecond <= 0f || dt <= 0f)
            return 0;
        carry += perSecond * dt;
        int whole = (int)MathF.Floor(carry);
        carry -= whole;
        return whole;
    }
}
