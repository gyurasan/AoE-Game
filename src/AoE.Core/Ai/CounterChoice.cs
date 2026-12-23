using System.Collections.Generic;
using System.Linq;
using AoE.Core.Economy;

namespace AoE.Core.Ai;

/// <summary>
/// Lagebild: Was die KI zuletzt vom gegnerischen Heer gesehen hat.
/// </summary>
/// <param name="Soldiers">Anzahl der gesehenen gegnerischen Kampf-/Arbeits-Einheiten (ohne Gebäude, ohne Dorfbewohner).</param>
/// <param name="Cavalry">Davon als Kavallerie gezählte Einheiten (Kavallerie und Ritter).</param>
/// <param name="Archers">Davon als Bogenschützen gezählte Einheiten (Bogenschützen und Plänkler).</param>
public readonly record struct EnemyPicture(int Soldiers, int Cavalry, int Archers)
{
    /// <summary>
    /// Baut das Lagebild aus den gesehenen feindlichen Einheiten auf.
    /// Gebäude und Dorfbewohner werden ignoriert; Plänkler zählen als Archer, Ritter als Cavalry.
    /// </summary>
    /// <param name="seen">Die gesehenen feindlichen Einheiten.</param>
    /// <returns>Das gezählte Lagebild; bei leerer Folge (0, 0, 0).</returns>
    public static EnemyPicture Of(IEnumerable<EnemyInfo> seen)
    {
        int soldiers = 0;
        int cavalry = 0;
        int archers = 0;

        foreach (var e in seen)
        {
            if (e.IsBuilding)
            {
                continue;
            }

            if (e.Kind is not { } k)
            {
                continue;
            }

            // Dorfbewohner und Mönche (F16) kämpfen nicht
            if (k is UnitKind.Villager or UnitKind.Monk)
            {
                continue;
            }

            soldiers++;

            if (k is UnitKind.Cavalry or UnitKind.Knight)
            {
                cavalry++;
            }

            if (k is UnitKind.Archer or UnitKind.Skirmisher)
            {
                archers++;
            }
        }

        return new EnemyPicture(soldiers, cavalry, archers);
    }
}

/// <summary>
/// Bestimmt, welche Einheit die KI für eine Rolle tatsächlich ausbildet (Konter-Regel).
/// </summary>
public static class CounterChoice
{
    /// <summary>
    /// Mindestanzahl einer Einheitart, damit sie als dominant gilt.
    /// </summary>
    public const int MIN_SEEN = 2;

    /// <summary>
    /// Kosten eines Ritters: 60 Nahrung, 75 Gold.
    /// </summary>
    public static readonly ResourceVector KnightCost = new(60, 0, 75, 0);

    /// <summary>
    /// So viel Gold kostet eine Miliz; darunter nimmt die KI Speerkämpfer (35 Nahrung, 25 Holz), wenn dafür
    /// <see cref="SpearmanWood"/> Holz da ist (Bugliste 2026-12-23: ohne Gold stand Sparta ohne Armee da).
    /// </summary>
    public const int MilitiaGold = 20;

    /// <summary>So viel Holz muss für Speerkämpfer als Goldersatz da sein.</summary>
    public const int SpearmanWood = 100;

    /// <summary>
    /// Prüft, ob ein Anteil als dominant gilt: mindestens <see cref="MIN_SEEN"/> Einheiten und mindestens ein Drittel der Soldaten.
    /// </summary>
    /// <param name="part">Anzahl der gesehenen Einheiten dieser Art.</param>
    /// <param name="soldiers">Gesamtzahl der gesehenen Soldaten.</param>
    /// <returns>true, wenn part &gt;= MIN_SEEN und part * 3 &gt;= soldiers.</returns>
    public static bool Dominant(int part, int soldiers)
    {
        return part >= MIN_SEEN && part * 3 >= soldiers;
    }

    /// <summary>
    /// Wählt die tatsächlich auszubildende Einheit für eine Rolle anhand von Alter, Lagebild und Ressourcen.
    /// </summary>
    /// <param name="role">Die gewünschte Rolle (Militia, Archer, Cavalry, ...).</param>
    /// <param name="age">Aktuelles Zeitalter der KI.</param>
    /// <param name="seen">Zuletzt gesehenes gegnerisches Heer.</param>
    /// <param name="resources">Verfügbare Ressourcen der KI.</param>
    /// <returns>Die auszubildende Einheit; andernfalls die Rollen-Einheit unverändert.</returns>
    public static UnitKind For(UnitKind role, Age age, EnemyPicture seen, ResourceVector resources)
    {
        return role switch
        {
            UnitKind.Militia when age >= Age.Feudal && Dominant(seen.Cavalry, seen.Soldiers) => UnitKind.Spearman,
            UnitKind.Militia when age >= Age.Feudal && resources.Gold < MilitiaGold && resources.Wood >= SpearmanWood => UnitKind.Spearman,
            UnitKind.Archer when age >= Age.Feudal && Dominant(seen.Archers, seen.Soldiers) => UnitKind.Skirmisher,
            UnitKind.Cavalry when age >= Age.Castle && resources.CanAfford(KnightCost) => UnitKind.Knight,
            _ => role,
        };
    }
}