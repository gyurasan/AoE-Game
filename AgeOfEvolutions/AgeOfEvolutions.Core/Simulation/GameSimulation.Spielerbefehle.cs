using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using AgeRules = AoE.Core.Economy.AgeRules;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using CoreVillager = AoE.Core.Entities.Villager;
using MarketPrices = AoE.Core.Economy.MarketPrices;
using Resource = AoE.Core.Entities.Resource;
using Tech = AoE.Core.Economy.Tech;
using TechRules = AoE.Core.Economy.TechRules;

namespace AgeOfEvolutions.Core.Simulation;

/// <summary>
/// Was ein Mensch über Leiste und Tasten befiehlt: bauen, ausbilden, forschen, handeln. Anders als die
/// Fassungen der KI (TrainSoldierForOwner, ResearchForOwner, …) sagen sie dem Spieler, warum etwas nicht geht.
/// Bis Etappe 1d standen sie im Bildschirm, fest für Spieler 0.
/// </summary>
public sealed partial class GameSimulation
{
    /// <summary>
    /// Bildet im Gebäude <paramref name="b"/> eine Einheit aus (P1).
    /// VERTRAG:
    /// - Nur in einem fertigen eigenen Gebäude, das laut Products diese Einheit ausbildet, und erst ab deren
    ///   Zeitalter; sonst false, ohne Meldung.
    /// - Ist die Warteschlange voll (TrainingQueue&lt;UnitType&gt;.MAX_LENGTH) oder reichen die Rohstoffe nicht:
    ///   Meldung, false. Sonst bezahlt und eingereiht: true.
    /// </summary>
    internal bool Train(int ownerId, Building b, UnitType unit)
    {
        var owner = PlayerById(ownerId);
        var entry = Products.FirstOrDefault(p => p.Building == b.Core.BuildingType && p.Unit == unit);
        if (b.OwnerId != ownerId || !b.IsComplete || entry == default || entry.From > owner.Ages.Current)
            return false;

        if (b.Training.Count >= AoE.Core.Economy.TrainingQueue<UnitType>.MAX_LENGTH)
        {
            Notify(ownerId, Lang.T("Warteschlange voll"));
            return false;
        }

        if (!b.Training.Enqueue(unit, entry.Cost, entry.Seconds, owner.Resources))
        {
            Notify(ownerId, Lang.F("Nicht genug Rohstoffe ({0})", CostText(entry.Cost)));
            return false;
        }
        return true;
    }

    /// <summary>
    /// Bricht im Gebäude <paramref name="b"/> bis zu <paramref name="count"/> eingereihte Einheiten der Art
    /// <paramref name="unit"/> ab (wie AoE II).
    /// VERTRAG:
    /// - Nur in einem eigenen Gebäude; sonst 0, nichts ändert sich.
    /// - Von hinten nach vorn, von der Stelle Math.Min(last, Training.Count - 1) bis Math.Max(first, 0): jede
    ///   Einheit der Art unit nimmt Training.CancelAt heraus und erstattet ihre Kosten voll, bis count
    ///   abgebrochen sind. Die gerade ausgebildete (Stelle 0) kommt so zuletzt an die Reihe; erst ihr Abbruch
    ///   kostet den Fortschritt.
    /// - Rückgabe: die Zahl der abgebrochenen Einheiten.
    /// </summary>
    internal int CancelTraining(int ownerId, Building b, UnitType unit, int count, int first, int last)
    {
        if (b == null || b.OwnerId != ownerId)
            return 0;
        // Von hinten nach vorn: was vor der Stelle i liegt, behält seine Stelle
        var queued = b.Training.Units;
        int cancelled = 0;
        for (int i = Math.Min(last, queued.Count - 1); i >= Math.Max(first, 0) && cancelled < count; i--)
        {
            if (queued[i] == unit && b.Training.CancelAt(i, PlayerById(ownerId).Resources))
                cancelled++;
        }
        return cancelled;
    }

    /// <summary>
    /// Beginnt im Gebäude <paramref name="b"/> die Forschung <paramref name="tech"/> (P2).
    /// VERTRAG:
    /// - Nur in einem fertigen eigenen Gebäude, in dem tech erforscht wird (TechRules.BuildingOf), und nur, wenn
    ///   Techs.CanStart gilt (Zeitalter, Vorgänger, noch nicht erforscht); sonst false, ohne Meldung.
    /// - Forscht das Gebäude schon, steigt das Stadtzentrum gerade auf oder fehlen Rohstoffe: Meldung, false.
    ///   Sonst bezahlt und begonnen: true.
    /// </summary>
    internal bool Research(int ownerId, Building b, Tech tech)
    {
        var owner = PlayerById(ownerId);
        if (b.OwnerId != ownerId || !b.IsComplete || TechRules.BuildingOf(tech) != b.Core.BuildingType)
            return false;
        if (!owner.Techs.CanStart(tech, owner.Ages.Current))
            return false;

        if (b.Research.IsBusy || IsAdvancing(b))
        {
            Notify(ownerId, Lang.T("Das Gebäude ist beschäftigt"));
            return false;
        }

        if (!b.Research.TryStart(tech, owner.Ages.Current, owner.Techs, owner.Resources))
        {
            Notify(ownerId, Lang.F("Nicht genug Rohstoffe ({0})", CostText(TechRules.CostOf(tech))));
            return false;
        }
        return true;
    }

    /// <summary>
    /// Startet im Hauptzentrum den Aufstieg ins nächste Zeitalter; Kosten und Dauer nach AgeRules, bezahlt wird
    /// sofort. Forscht es gerade, läuft schon ein Aufstieg, ist die Imperialzeit erreicht oder reichen die
    /// Rohstoffe nicht, kommt eine Meldung und false; ohne fertiges Stadtzentrum false ohne Meldung.
    /// </summary>
    internal bool StartAgeAdvance(int ownerId)
    {
        var owner = PlayerById(ownerId);
        var ages = owner.Ages;
        if (TownCenterOf(ownerId) is not { IsComplete: true } townCenter)
            return false;
        if (townCenter.Research.IsBusy)
            Notify(ownerId, Lang.T("Das Gebäude ist beschäftigt"));
        else if (ages.Target is { } target)
            Notify(ownerId, Lang.F("Aufstieg in die {0} läuft ({1} %)", Lang.T(AgeRules.NameOf(target)), (int)(ages.Progress * 100)));
        else if (AgeRules.Next(ages.Current) is not { } next)
            Notify(ownerId, Lang.T("Letztes Zeitalter erreicht"));
        else if (!ages.TryStart(owner.Resources))
            Notify(ownerId, Lang.F("{0} braucht {1}", Lang.T(AgeRules.NameOf(next)), CostText(AgeRules.CostOf(next))));
        else
            return true;
        return false;
    }

    /// <summary>
    /// Handelt am Markt <paramref name="b"/> (F8).
    /// VERTRAG:
    /// - Nur an einem fertigen eigenen Markt, nur für Nahrung, Holz, Stein (MarketPrices.IsGood) und mit
    ///   <paramref name="lots"/> &gt; 0; sonst 0, ohne Meldung, nichts ändert sich.
    /// - Sonst tileMap.Market.Trade: bis zu lots Lose zu je MarketPrices.LOT, jedes zum dann gültigen Kurs. Kam
    ///   kein Los zustande, sagt eine Meldung, was fehlt.
    /// - Rückgabe: die Zahl der gehandelten Lose.
    /// </summary>
    internal int TradeAtMarket(int ownerId, Building b, Resource good, bool buy, int lots)
    {
        if (b == null || b.OwnerId != ownerId || !b.IsComplete || b.Core.BuildingType != BuildingType.Market
            || !MarketPrices.IsGood(good) || lots <= 0)
            return 0;
        var market = tileMap.Market;
        int cost = market.BuyCost(good);
        int done = market.Trade(good, buy, lots, PlayerById(ownerId).Resources);
        if (done == 0)
            Notify(ownerId, buy ? Lang.F("Nicht genug Gold ({0} Gold für 100 {1})", cost, ResourceName(good))
                                : Lang.F("Nicht genug {0} (100 zum Verkaufen)", ResourceName(good)));
        return done;
    }

    /// <summary>
    /// Legt eine Baustelle mit der linken oberen Ecke auf <paramref name="cell"/> an und bezahlt sie; die
    /// Dorfbewohner unter <paramref name="builders"/> gehen bauen. Passt das Gebäude nicht hin, ist Winter (Farm)
    /// oder fehlen Rohstoffe, sagt eine Meldung den Grund, und es kommt false.
    /// </summary>
    internal bool PlaceBuilding(int ownerId, BuildingType type, Vector2 cell, List<Unit> builders)
    {
        if (!CanPlace(ownerId, type, cell, ordered: true))
        {
            Notify(ownerId, Lang.T("Hier kann nicht gebaut werden"));
            return false;
        }
        // JZ3: im Winter wird nicht gesät (der Setzmodus kann aus dem Herbst stammen)
        if (type == BuildingType.Farm && !tileMap.CanSow)
        {
            Notify(ownerId, WinterFarmMessage());
            return false;
        }
        // Die fehlenden Mengen benennen, statt „Hier kann nicht gebaut werden" zu melden (Nutzer 2026-10-11:
        // „Macht keinen Sinn wenn einfach bestimmte Rohstoffe fehlen").
        var owner = PlayerById(ownerId);
        var cost = BuildingRules.CostOf(type);
        if (!owner.Resources.HasEnough(cost))
        {
            Notify(ownerId, Lang.T("Fehlende Rohstoffe: ") + MissingText(owner, cost));
            return false;
        }
        return PlaceBuildingFor(ownerId, type, cell, builders, ordered: true);
    }

    /// <summary>Die Rohstoffe aus <paramref name="cost"/>, von denen der Spieler zu wenig hat, je mit der verlangten Menge.</summary>
    internal static string MissingText(Player owner, IReadOnlyDictionary<Resource, int> cost)
        => string.Join(" + ", cost.Where(c => owner.Resources[c.Key] < c.Value).Select(c => $"{c.Value} {ResourceName(c.Key)}"));

    /// <summary>
    /// Die Kacheln von <paramref name="from"/> bis <paramref name="to"/>, beide eingeschlossen, möglichst nah an der
    /// geraden Linie. Zwei aufeinanderfolgende teilen immer eine ganze Seite - schräge Mauern haben so keine Lücke.
    /// </summary>
    internal static List<Vector2> WallLine(Vector2 from, Vector2 to)
    {
        int x = (int)from.X, y = (int)from.Y;
        int nx = Math.Abs((int)to.X - x), ny = Math.Abs((int)to.Y - y);
        int sx = to.X < from.X ? -1 : 1, sy = to.Y < from.Y ? -1 : 1;
        var line = new List<Vector2> { new(x, y) };
        for (int ix = 0, iy = 0; ix < nx || iy < ny;)
        {
            if ((1 + 2 * ix) * ny < (1 + 2 * iy) * nx)
            {
                x += sx;
                ix++;
            }
            else
            {
                y += sy;
                iy++;
            }
            line.Add(new Vector2(x, y));
        }
        return line;
    }

    /// <summary>
    /// Baut die Mauer von <paramref name="from"/> bis <paramref name="to"/>. Wald, Wasser, Gebäude und vorhandene Mauern
    /// auf der Linie bleiben stehen; reichen die Rohstoffe nicht, entstehen so viele Stücke ab dem Anfang, wie bezahlbar
    /// sind. Die Dorfbewohner unter <paramref name="helpers"/> verteilen sich über die Mauer. Rückgabe: die Zahl der
    /// angelegten oder wartenden Stücke.
    /// </summary>
    internal int PlaceWall(int ownerId, BuildingType type, Vector2 from, Vector2 to, List<Unit> helpers)
    {
        var line = WallLine(from, to);
        if (line.Count == 1)
            return PlaceBuilding(ownerId, type, from, helpers) ? 1 : 0;
        var fits = line.Where(c => WallFits(ownerId, c)).ToList();
        int affordable = AffordableWalls(ownerId, type);
        if (fits.Count == 0 || affordable == 0)
            // PlaceBuilding nennt den Grund: kein Platz oder welche Rohstoffe fehlen
            return PlaceBuilding(ownerId, type, fits.Count == 0 ? from : fits[0], helpers) ? 1 : 0;
        if (fits.Count > affordable)
            Notify(ownerId, Lang.F("Die Rohstoffe reichen nur für {0} von {1} Mauerstücken", affordable, fits.Count));

        var builders = helpers.Where(u => u.Core is CoreVillager).ToList();
        var sites = new List<Building>();
        int pieces = 0;
        foreach (var cell in fits.Take(affordable))
        {
            if (PlaceBuildingFor(ownerId, type, cell, new List<Unit>(), ordered: true))
                sites.Add(tileMap.Buildings[^1]);
            // Derselbe Zug noch einmal: das Stück wartet schon
            else if (_waitingWalls.Any(w => w.Owner == ownerId && w.Cell == cell))
                continue;
            else
                _waitingWalls.Add(new WaitingWall(ownerId, type, cell, builders));
            pieces++;
        }
        for (int i = 0; i < builders.Count && sites.Count > 0; i++)
            AssignBuilder(builders[i], sites[i * sites.Count / builders.Count]);
        _wallRetry = 0f;
        return pieces;
    }
}
