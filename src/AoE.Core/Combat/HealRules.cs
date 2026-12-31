using System;
using AoE.Core.Economy;
using AoE.Core.Entities;

namespace AoE.Core.Combat;

/// <summary>
/// Heilen durch Mönche (F16, Nutzer 2026-12-17: „haben alle gebäude ... auch einen Sinn.
/// Zum Beispiel kloster haben mönche die Heilen“) - reine Logik ohne MonoGame, analog
/// <see cref="SiegeRules"/>. Ein Mönch heilt eigene verwundete Einheiten in seiner Reichweite,
/// Lebenspunkt für Lebenspunkt; Belagerungsgeräte, Schiffe und Gebäude heilt er nicht (die
/// reparieren Dorfbewohner). Typnamen wie <see cref="UnitEntity.Type"/> sie liefert.
/// </summary>
public static class HealRules
{
    /// <summary>Reichweite des Heilens in Kacheln, Mitte zu Mitte (AoE II: 4).</summary>
    public const float RANGE_TILES = 4f;

    /// <summary>Lebenspunkte je Sekunde, die ein Mönch heilt; mehrere Mönche heilen zusammen schneller.</summary>
    public const float HP_PER_SECOND = 1f;

    /// <summary>So weit (Kacheln, Mitte zu Mitte) sucht ein untätiger Mönch von selbst nach Verwundeten.</summary>
    public const float SEARCH_TILES = 6f;

    /// <summary>Faktor auf <see cref="HP_PER_SECOND"/> mit erforschter Heilkunde (<see cref="Tech.HerbalMedicine"/>, F16).</summary>
    public const float HERBAL_MEDICINE_FACTOR = 2f;

    /// <summary>
    /// Lebenspunkte je Sekunde, die ein Mönch des Spielers mit dem Forschungsstand
    /// <paramref name="techs"/> heilt.
    /// VERTRAG: HP_PER_SECOND; ist Tech.HerbalMedicine erforscht (techs.IsResearched),
    /// HP_PER_SECOND * HERBAL_MEDICINE_FACTOR. techs null zählt wie ohne Forschung.
    /// </summary>
    public static float HpPerSecond(TechProgress? techs)
    {
        if (techs != null && techs.IsResearched(Tech.HerbalMedicine))
            return HP_PER_SECOND * HERBAL_MEDICINE_FACTOR;
        return HP_PER_SECOND;
    }

    /// <summary>
    /// Ob die Einheit heilen kann.
    /// VERTRAG: true genau dann, wenn <paramref name="unit"/> ein <see cref="Monk"/> ist; null ergibt false.
    /// </summary>
    public static bool IsHealer(UnitEntity? unit)
    {
        // Nur Mönche heilen; null ist kein Monk.
        return unit is Monk;
    }

    /// <summary>
    /// Ob sich ein Einheitentyp heilen lässt.
    /// VERTRAG: false für die Belagerungsgeräte "Ram", "Mangonel", "Trebuchet", die Schiffe
    /// "TransportShip", "WarShip", "FishingBoat" und für "Building"; für jeden anderen Typ
    /// (auch null) true. Groß-/Kleinschreibung zählt (genau diese Schreibweisen).
    /// </summary>
    public static bool Healable(string? type)
    {
        // Belagerungsgeräte, Schiffe und Gebäude heilen Mönche nicht; alles andere schon.
        return type switch
        {
            "Ram" or "Mangonel" or "Trebuchet" or "TransportShip" or "WarShip" or "FishingBoat" or "Building" => false,
            _ => true
        };
    }

    /// <summary>
    /// Ob <paramref name="healer"/> die Einheit <paramref name="target"/> jetzt heilen kann.
    /// VERTRAG: true genau dann, wenn alles gilt:
    /// - healer und target sind nicht null;
    /// - <see cref="IsHealer"/>(healer) und healer.IsAlive;
    /// - target ist nicht healer selbst (ReferenceEquals) - ein Mönch heilt sich nicht selbst;
    /// - target ist kein <see cref="BuildingEntity"/>;
    /// - target.IsAlive;
    /// - target.OwnerId == healer.OwnerId oder <paramref name="allied"/> (eigene Einheiten und die Verbündeter);
    /// - target.CurrentHp kleiner target.Stats.HitPoints (verwundet);
    /// - <see cref="Healable"/>(target.Type).
    /// </summary>
    public static bool CanHeal(UnitEntity? healer, UnitEntity? target, bool allied = false)
    {
        // Alle Bedingungen des Vertrags, in der vorgegebenen Reihenfolge.
        return healer != null
            && target != null
            && IsHealer(healer)
            && healer.IsAlive
            && !ReferenceEquals(healer, target)
            && target is not BuildingEntity
            && target.IsAlive
            && (allied || target.OwnerId == healer.OwnerId)
            && target.CurrentHp < target.Stats.HitPoints
            && Healable(target.Type);
    }

    /// <summary>
    /// Wie viele ganze Lebenspunkte in <paramref name="dt"/> Sekunden dazukommen; der Bruchteil
    /// bleibt in <paramref name="carry"/> für das nächste Bild.
    /// VERTRAG: ist dt kleiner oder gleich 0, bleibt carry unverändert und die Rückgabe ist 0.
    /// Sonst carry += dt * <paramref name="hpPerSecond"/> (<see cref="HpPerSecond"/> des Besitzers, ohne
    /// Angabe <see cref="HP_PER_SECOND"/>); ganze = (int)carry (abgerundet); carry -= ganze; Rückgabe ganze.
    /// </summary>
    public static int Tick(ref float carry, float dt, float hpPerSecond = HP_PER_SECOND)
    {
        // Keine Zeit, kein Heilen; carry bleibt unverändert.
        if (dt <= 0f)
            return 0;

        // Bruchteil für das nächste Bild in carry aufheben.
        carry += dt * hpPerSecond;
        int ganze = (int)carry;
        carry -= ganze;
        return ganze;
    }

    /// <summary>
    /// Ob ein Patient in Heilreichweite steht.
    /// VERTRAG: true genau dann, wenn <paramref name="distancePixels"/> (Abstand Mitte zu Mitte in
    /// Weltpixeln) kleiner oder gleich <see cref="RANGE_TILES"/> * <paramref name="tileSize"/> ist.
    /// </summary>
    public static bool InRange(float distancePixels, int tileSize)
    {
        // Reichweite in Kacheln, Mitte zu Mitte, in Pixel umgerechnet.
        return distancePixels <= RANGE_TILES * tileSize;
    }
}
