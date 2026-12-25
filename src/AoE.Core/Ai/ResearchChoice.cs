namespace AoE.Core.Ai;

using AoE.Core.Economy;
using AoE.Core.Entities;

/// <summary>Was der Computergegner als Nächstes erforscht (Nutzer 2026-12-18) - reine Logik über IWorldState.</summary>
public static class ResearchChoice
{
    /// <summary>So vielen Einheiten muss eine Kampfforschung helfen.</summary>
    public const int MIN_SOLDIERS = 3;

    /// <summary>Bei teuren (COSTLY) so vielen.</summary>
    public const int MIN_SOLDIERS_COSTLY = 5;

    /// <summary>Ab dieser Summe aller Rohstoffe gilt eine Forschung als teuer.</summary>
    public const int COSTLY = 600;

    /// <summary>Unter dieser Summe wartet eine Forschung nicht auf den nächsten Aufstieg.</summary>
    public const int CHEAP = 200;

    /// <summary>Bleibt nach dem Bezahlen übrig: der nächste Soldat, ein Haus.</summary>
    public static readonly ResourceVector Keep = new(100, 60, 40, 0);

    /// <summary>Ab so vielen eigenen Mönchen lohnen die Forschungen des Klosters (F16).</summary>
    public const int MIN_MONKS = 2;

    /// <summary>Erst nach den Forschungen der Armee (F17), in dieser Reihenfolge. VERTRAG: Next nimmt daraus die
    /// erste, die geht (CanResearch) und bezahlbar ist (Affordable), wenn die Armee gerade keine Forschung
    /// braucht - ohne Mindestzahl an Soldaten und vor dem Kloster. Im Armee-Schritt zählen sie nicht mit.</summary>
    public static readonly Tech[] Late = [Tech.Conscription, Tech.TreadmillCrane, Tech.Architecture];

    private static readonly Tech[] Monastery = [Tech.HerbalMedicine, Tech.Sanctity, Tech.Faith];

    private static readonly Tech[] Economy =
    [
        Tech.GoldMining, Tech.HorseCollar, Tech.DoubleBitAxe, Tech.Loom, Tech.Masonry
    ];

    /// <summary>Die nächste Forschung, die der Computergegner in Auftrag geben soll, oder null.</summary>
    public static Tech? Next(IWorldState state)
    {
        // 1) Vor der Feudalzeit wird nicht geforscht.
        if (state.Age < Age.Feudal) return null;

        // 2) Zuerst die Wirtschaft, in dieser Reihenfolge; eine unbezahlbare hält die folgenden nicht auf.
        foreach (var tech in Economy)
        {
            if (state.CanResearch(tech) && Affordable(state, tech)) return tech;
        }

        // 3) Dann was den meisten Soldaten hilft.
        var other = Economy.Concat(Monastery).Concat(Late).ToHashSet();
        var army = Enum.GetValues<Tech>()
            .Where(t => !other.Contains(t))
            .Where(t => state.CanResearch(t) && Affordable(state, t))
            .Where(t => state.SoldiersImprovedBy(t) >= (TotalCost(t) >= COSTLY ? MIN_SOLDIERS_COSTLY : MIN_SOLDIERS))
            .OrderByDescending(t => state.SoldiersImprovedBy(t))
            .ThenBy(t => TotalCost(t))
            .Select(t => (Tech?)t)   // kein Kandidat: null statt des ersten Werts der Aufzählung
            .FirstOrDefault();
        if (army is not null) return army;

        // 4) Dann die späten Forschungen, in dieser Reihenfolge.
        var late = Late.Where(t => state.CanResearch(t) && Affordable(state, t))
                       .Select(t => (Tech?)t).FirstOrDefault();
        if (late is not null || state.Monks.Count < MIN_MONKS) return late;

        // 5) Zuletzt das Kloster (F16), in dieser Reihenfolge.
        return Monastery.Where(t => state.CanResearch(t) && Affordable(state, t))
                        .Select(t => (Tech?)t).FirstOrDefault();
    }

    private static bool Affordable(IWorldState state, Tech tech)
    {
        var cost = TechRules.CostOf(tech);

        // Rücklage: die Kosten des nächsten Zeitalters, aber nur bei teurer Forschung, vor dem Imperial
        // und wenn der Aufstieg noch nicht läuft - dann ist er bezahlt.
        var reserve = new ResourceVector();
        if (TotalCost(tech) >= CHEAP && state.Age < Age.Imperial && state.AgeTarget is null)
        {
            var next = AgeRules.CostOf((Age)((int)state.Age + 1));
            reserve = new ResourceVector(
                next.GetValueOrDefault(Resource.Food),
                next.GetValueOrDefault(Resource.Wood),
                next.GetValueOrDefault(Resource.Gold),
                next.GetValueOrDefault(Resource.Stone));
        }

        var needed = new ResourceVector(
            cost.GetValueOrDefault(Resource.Food) + Keep.Food + reserve.Food,
            cost.GetValueOrDefault(Resource.Wood) + Keep.Wood + reserve.Wood,
            cost.GetValueOrDefault(Resource.Gold) + Keep.Gold + reserve.Gold,
            cost.GetValueOrDefault(Resource.Stone) + Keep.Stone + reserve.Stone);

        return state.Resources.CanAfford(needed);
    }

    private static int TotalCost(Tech tech)
    {
        var sum = 0;
        foreach (var value in TechRules.CostOf(tech).Values) sum += value;
        return sum;
    }
}
