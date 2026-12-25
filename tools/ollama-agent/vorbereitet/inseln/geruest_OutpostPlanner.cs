using System;
using System.Collections.Generic;
using AoE.Core.Entities;

namespace AoE.Core.Ai;

/// <summary>Wofür ein Dorfbewohner gerade eingeteilt ist - die Reihenfolge, in der er mitfährt.</summary>
public enum TeamRole
{
    Idle,
    Food,
    Gatherer,
    Busy,
}

/// <summary>Ein Dorfbewohner, der für eine Expedition in Frage kommt.</summary>
public readonly record struct TeamCandidate(int Id, int X, int Y, TeamRole Role);

/// <summary>
/// Planung der Außenposten auf Inselkarten (Plan Inselerweiterung, docs/Plan-Inselerweiterung.md, 2026-12-20).
/// Nutzer: „bei den Vikinger ist ein hafen sehr wichtig um zu neuen resourcen zu kommen und den gegner zu
/// finden“. Wann die KI Dorfbewohner auf eine andere Insel schickt, wohin, wo das Lager hinkommt und wer
/// mitfährt. Reine Funktionen ohne Spielbezug: das Spiel (AiOutpost) reicht die Karte über Funktionen herein.
/// </summary>
public static class OutpostPlanner
{
    /// <summary>Höchstens so viel Holz auf der Heiminsel: Zeit für einen Außenposten.</summary>
    public const int LowWood = 300;

    /// <summary>Höchstens so viel Gold auf der Heiminsel: Zeit für einen Außenposten.</summary>
    public const int LowGold = 200;

    /// <summary>Höchstens so viel Stein auf der Heiminsel: Zeit für einen Außenposten.</summary>
    public const int LowStone = 200;

    /// <summary>So viele Dorfbewohner fahren höchstens mit.</summary>
    public const int Team = 4;

    /// <summary>So weit (Ringe) sucht <see cref="CampSite"/> um die Quelle.</summary>
    public const int SiteRing = 6;

    /// <summary>Ein Außenposten lebt, solange in so vielen Kacheln noch eine Quelle liegt.</summary>
    public const int CampReach = 10;

    /// <summary>So oft (Sekunden) prüft die KI den Bedarf.</summary>
    public const float PlanInterval = 5f;

    /// <summary>Steht nach so vielen Sekunden keine Baustelle, bricht die Expedition ab.</summary>
    public const float Timeout = 240f;

    /// <summary>So lange (Sekunden) bleibt eine Insel nach einem Abbruch gesperrt.</summary>
    public const float Retry = 600f;

    /// <summary>In dieser Reihenfolge prüft die KI den Bedarf.</summary>
    public static readonly Resource[] Order = { Resource.Gold, Resource.Wood, Resource.Stone };

    /// <summary>
    /// VERTRAG: Resource.Wood → LowWood, Resource.Gold → LowGold, Resource.Stone → LowStone, jeder andere
    /// Rohstoff → -1 (Nahrung braucht nie einen Außenposten).
    /// </summary>
    public static int LowMark(Resource r)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// VERTRAG: Resource.Wood → BuildingType.LumberCamp, Resource.Gold und Resource.Stone →
    /// BuildingType.MiningCamp, jeder andere Rohstoff → throw new ArgumentException(...).
    /// </summary>
    public static BuildingType CampFor(Resource r)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// VERTRAG: true genau dann, wenn alles zutrifft: islandMap, hasDock, hasTransport, nicht hasOutpost,
    /// canAfford, nicht busy, LowMark(r) &gt;= 0 und homeAmount &lt;= LowMark(r).
    /// </summary>
    public static bool NeedsOutpost(Resource r, int homeAmount, bool islandMap, bool hasDock, bool hasTransport,
                                    bool hasOutpost, bool canAfford, bool busy)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// VERTRAG: Die Zielquelle. Kandidat ist jede Kachel (x, y) mit 0 &lt;= x &lt; width und 0 &lt;= y &lt; height,
    /// für die gilt: isSource(x, y), explored(x, y), region(x, y) != 0, region(x, y) != homeRegion und
    /// excluded.Contains(region(x, y)) ist falsch. Ergebnis ist der Kandidat mit dem kleinsten quadrierten Abstand
    /// (x - fromX)² + (y - fromY)²; bei Gleichstand das kleinere y, dann das kleinere x. So geht es: äußere
    /// Schleife y von 0 bis height - 1, innere Schleife x von 0 bis width - 1, und nur ein echt kleinerer Abstand
    /// ersetzt den bisher besten - dann gewinnt bei Gleichstand von selbst der zuerst gefundene. Kein Kandidat:
    /// null.
    /// </summary>
    public static (int X, int Y)? ChooseTarget(int width, int height,
                                               Func<int, int, bool> isSource,
                                               Func<int, int, bool> explored,
                                               Func<int, int, int> region,
                                               int homeRegion,
                                               ICollection<int> excluded,
                                               int fromX, int fromY)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// VERTRAG: Der Bauplatz (linke obere Ecke) für ein size × size großes Lager an der Quelle (sx, sy). Ring um
    /// Ring r = 1 bis SiteRing; in jedem Ring äußere Schleife x von sx - r bis sx + r, innere Schleife y von
    /// sy - r bis sy + r, und nur Ecken mit Math.Max(Math.Abs(x - sx), Math.Abs(y - sy)) == r (wie
    /// EconomyAi.TryBuildNear). Eine Ecke fällt weg, wenn x &lt; 0, y &lt; 0, x + size &gt; width oder
    /// y + size &gt; height; wenn die Grundfläche x..x+size-1, y..y+size-1 die Quelle (sx, sy) enthält; wenn
    /// region(x, y) != region(sx, sy); wenn canPlace(x, y) falsch ist. Die erste Ecke, die bleibt, ist das
    /// Ergebnis; keine: null.
    /// </summary>
    public static (int X, int Y)? CampSite(int sx, int sy, int size, int width, int height,
                                           Func<int, int, bool> canPlace,
                                           Func<int, int, int> region)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// VERTRAG: Bis zu Team Dorfbewohner für die Fahrt. Kandidaten mit Role == TeamRole.Busy fahren nie mit.
    /// Reihenfolge: zuerst alle mit TeamRole.Idle, dann TeamRole.Food, dann TeamRole.Gatherer; innerhalb einer
    /// Rolle der kleinste quadrierte Abstand (X - dockX)² + (Y - dockY)², bei Gleichstand die kleinere Id.
    /// Ergebnis: die Ids in dieser Reihenfolge, höchstens Team Stück, auch weniger oder keine.
    /// </summary>
    public static List<int> PickTeam(IReadOnlyList<TeamCandidate> candidates, int dockX, int dockY)
    {
        throw new NotImplementedException();
    }
}
