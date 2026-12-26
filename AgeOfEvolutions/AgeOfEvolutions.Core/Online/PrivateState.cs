using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using Age = AoE.Core.Economy.Age;
using FormationLayout = AoE.Core.Ai.FormationLayout;
using MarketPrices = AoE.Core.Economy.MarketPrices;
using Resource = AoE.Core.Entities.Resource;
using Tech = AoE.Core.Economy.Tech;

namespace AgeOfEvolutions.Core.Online;

/// <summary>Was ein Gebäude gerade ausbildet und erforscht. Fortschritte in Prozent.</summary>
public sealed record BuildingWork(int NetId, UnitType[] Training, int TrainingProgress, bool Blocked, Tech? Research, int ResearchProgress);

/// <summary>Die Daten, die nur der Besitzer erfährt: Vorräte, Bevölkerung, Zeitalter, Forschungen, Warteschlangen, Marktpreise.</summary>
public sealed record PrivateState(int[] Resources, int Population, int PopulationLimit, Age Age, Age? NextAge, int AgeProgress,
                                  FormationLayout Formation, (int Buy, int Sell)[] Market, Tech[] Techs, BuildingWork[] Work)
{
    private static readonly Resource[] Order = { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone };

    private static int Percent(float progress) => (int)(System.Math.Clamp(progress, 0f, 1f) * 100);

    internal static int[] Write(GameSimulation sim, int owner)
    {
        var p = sim.players[owner];
        var n = new List<int>(64);
        n.AddRange(Order.Select(r => p.Resources[r]));
        n.Add(p.PopulationCount);
        n.Add(p.PopulationLimit);
        n.Add((int)p.Ages.Current);
        n.Add(p.Ages.Target is { } next ? (int)next + 1 : 0);
        n.Add(p.Ages.Target != null ? Percent(p.Ages.Progress) : 0);
        n.Add((int)sim.FormationOf(owner));
        foreach (var good in MarketPrices.Goods)
        {
            n.Add(sim.tileMap.Market.BuyCost(good));
            n.Add(sim.tileMap.Market.SellGain(good));
        }
        var techs = p.Techs.ToState().Researched;
        n.Add(techs.Count);
        n.AddRange(techs.Select(t => (int)t));
        foreach (var b in sim.tileMap.Buildings)
        {
            if (b.OwnerId != owner || (b.Training.Count == 0 && !b.Research.IsBusy))
                continue;
            n.Add(b.NetId);
            n.Add(b.Training.Count);
            n.AddRange(b.Training.Units.Select(u => (int)u));
            n.Add(Percent(b.Training.Progress));
            n.Add(b.Training.IsBlocked ? 1 : 0);
            n.Add(b.Research.Current is { } tech ? (int)tech + 1 : 0);
            n.Add(b.Research.IsBusy ? Percent(b.Research.Progress) : 0);
        }
        return n.ToArray();
    }

    /// <summary>Liest die Zahlenreihe, die <see cref="IntDelta.Decode"/> auf der Seite des Clients liefert.</summary>
    /// <exception cref="ProtocolException">Die Reihe ist unvollständig.</exception>
    public static PrivateState Read(int[] n)
    {
        int at = 0;
        int Next() => at < n.Length ? n[at++] : throw new ProtocolException("private Daten unvollständig");
        int[] Many(int count)
        {
            if (count < 0 || count > n.Length - at)
                throw new ProtocolException("private Daten unvollständig");
            at += count;
            return n[(at - count)..at];
        }

        var resources = Many(Order.Length);
        int population = Next(), limit = Next();
        var age = (Age)Next();
        int target = Next(), progress = Next();
        var formation = (FormationLayout)Next();
        var market = MarketPrices.Goods.Select(_ => (Next(), Next())).ToArray();
        var techs = Many(Next()).Select(t => (Tech)t).ToArray();
        var work = new List<BuildingWork>();
        while (at < n.Length)
        {
            int id = Next();
            var training = Many(Next()).Select(u => (UnitType)u).ToArray();
            int done = Next();
            bool blocked = Next() != 0;
            int tech = Next();
            work.Add(new BuildingWork(id, training, done, blocked, tech == 0 ? null : (Tech)(tech - 1), Next()));
        }
        return new PrivateState(resources, population, limit, age, target == 0 ? null : (Age)(target - 1), progress, formation, market, techs, work.ToArray());
    }
}
