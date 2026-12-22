using System;
using System.Collections.Generic;
using System.Linq;
using AoE.Core.Ai;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Plan Inselerweiterung (docs/Plan-Inselerweiterung.md, 2026-12-20). Die reine Planung der Außenposten
/// regelt drei Dinge: wann die KI auf der Wiking-Karte Dorfbewohner auf eine andere Insel schickt, an welche
/// Quelle und auf welchen Bauplatz, und wer mitfährt. Nutzer: „bei den Vikinger ist ein hafen sehr wichtig
/// um zu neuen resourcen zu kommen und den gegner zu finden“.
/// </summary>
public class OutpostPlannerTests
{
    // ---------- Werte ----------

    [Fact]
    public void Werte_wie_im_Plan()
    {
        Assert.Equal(300, OutpostPlanner.LowWood);
        Assert.Equal(200, OutpostPlanner.LowGold);
        Assert.Equal(200, OutpostPlanner.LowStone);
        Assert.Equal(4, OutpostPlanner.Team);
        Assert.Equal(6, OutpostPlanner.SiteRing);
        Assert.Equal(10, OutpostPlanner.CampReach);
        Assert.Equal(5f, OutpostPlanner.PlanInterval);
        Assert.Equal(240f, OutpostPlanner.Timeout);
        Assert.Equal(600f, OutpostPlanner.Retry);
        Assert.Equal(new[] { Resource.Gold, Resource.Wood, Resource.Stone }, OutpostPlanner.Order);
    }

    [Fact]
    public void Schwelle_und_Lagerart_je_Rohstoff()
    {
        Assert.Equal(300, OutpostPlanner.LowMark(Resource.Wood));
        Assert.Equal(200, OutpostPlanner.LowMark(Resource.Gold));
        Assert.Equal(200, OutpostPlanner.LowMark(Resource.Stone));
        Assert.Equal(-1, OutpostPlanner.LowMark(Resource.Food));
        Assert.Equal(BuildingType.LumberCamp, OutpostPlanner.CampFor(Resource.Wood));
        Assert.Equal(BuildingType.MiningCamp, OutpostPlanner.CampFor(Resource.Gold));
        Assert.Equal(BuildingType.MiningCamp, OutpostPlanner.CampFor(Resource.Stone));
        Assert.Throws<ArgumentException>(() => OutpostPlanner.CampFor(Resource.Food));
    }

    // ---------- Auslöser ----------

    private static bool Need(Resource r = Resource.Gold, int home = 200, bool island = true, bool dock = true,
        bool transport = true, bool outpost = false, bool afford = true, bool busy = false)
        => OutpostPlanner.NeedsOutpost(r, home, island, dock, transport, outpost, afford, busy);

    [Fact]
    public void Ausloeser_an_der_Schwelle()
    {
        Assert.True(Need(Resource.Gold, 200));
        Assert.False(Need(Resource.Gold, 201));
        Assert.True(Need(Resource.Gold, 0));
        Assert.True(Need(Resource.Wood, 300));
        Assert.False(Need(Resource.Wood, 301));
        Assert.True(Need(Resource.Stone, 200));
        Assert.False(Need(Resource.Stone, 201));
    }

    [Fact]
    public void Kein_Ausloeser_ohne_Inselkarte_Hafen_Schiff_Geld_oder_bei_Aussenposten()
    {
        Assert.False(Need(island: false));
        Assert.False(Need(dock: false));
        Assert.False(Need(transport: false));
        Assert.False(Need(outpost: true));
        Assert.False(Need(afford: false));
        Assert.False(Need(busy: true));
    }

    [Fact]
    public void Nahrung_braucht_nie_einen_Aussenposten()
    {
        Assert.False(Need(Resource.Food, 0));
    }

    // ---------- Ziel ----------

    // Karte aus Zeilen: Ziffer = Insel, '.' = Wasser (0); Großbuchstabe G = Quelle auf Insel 2,
    // H = Quelle auf Insel 1 (Heim), D = Quelle auf Insel 3, W = Quelle im Wasser (Fisch, Region 0)
    private static readonly string[] Inseln =
    {
        "111..222...333",
        "111..2G2...3D3",
        "1H1..222...333",
        "111.........W.",
    };

    private static int Region(int x, int y)
    {
        if (y < 0 || y >= Inseln.Length || x < 0 || x >= Inseln[0].Length) return 0;
        char c = Inseln[y][x];
        return c switch
        {
            '.' or 'W' => 0,
            'H' => 1,
            'G' => 2,
            'D' => 3,
            _ => c - '0',
        };
    }

    private static bool Quelle(int x, int y) => Inseln[y][x] is 'G' or 'H' or 'D' or 'W';

    private static (int X, int Y)? Ziel(Func<int, int, bool>? explored = null, ICollection<int>? excluded = null,
        int fromX = 1, int fromY = 1, int home = 1)
        => OutpostPlanner.ChooseTarget(Inseln[0].Length, Inseln.Length, Quelle, explored ?? ((_, _) => true),
            Region, home, excluded ?? new HashSet<int>(), fromX, fromY);

    [Fact]
    public void Ziel_ist_die_naechste_Quelle_auf_einer_anderen_Insel()
    {
        Assert.Equal((6, 1), Ziel());
    }

    [Fact]
    public void Ziel_vom_anderen_Ende_aus_gesehen()
    {
        // von (13,3) aus ist D (12,1) näher als G (6,1); die Fischkachel W (12,3) liegt im Wasser
        Assert.Equal((12, 1), Ziel(fromX: 13, fromY: 3));
    }

    [Fact]
    public void Nur_erkundete_Quellen()
    {
        Assert.Equal((12, 1), Ziel(explored: (x, y) => x != 6));
        Assert.Null(Ziel(explored: (_, _) => false));
    }

    [Fact]
    public void Ausgeschlossene_Inseln_zaehlen_nicht()
    {
        Assert.Equal((12, 1), Ziel(excluded: new HashSet<int> { 2 }));
        Assert.Null(Ziel(excluded: new HashSet<int> { 2, 3 }));
    }

    [Fact]
    public void Die_Heiminsel_und_das_Wasser_zaehlen_nie()
    {
        // Heim ist Insel 2: H (1,2) auf Insel 1 ist jetzt fremd und am nächsten
        Assert.Equal((1, 2), Ziel(home: 2, fromX: 6, fromY: 3));
        // nur noch die Fischkachel W im Wasser bleibt übrig - die zählt nicht
        Assert.Null(Ziel(excluded: new HashSet<int> { 2, 3 }, home: 1));
    }

    [Fact]
    public void Gleicher_Abstand_kleineres_Y_dann_kleineres_X()
    {
        var quellen = new HashSet<(int, int)> { (5, 1), (3, 3), (3, 2), (5, 2) };
        (int X, int Y)? Wahl(ICollection<(int, int)> q)
            => OutpostPlanner.ChooseTarget(8, 6, (x, y) => q.Contains((x, y)), (_, _) => true,
                (x, y) => x == 0 ? 1 : 2, 1, new HashSet<int>(), 4, 2);
        // (3,2) und (5,2) haben Abstand 1, kleineres X gewinnt
        Assert.Equal((3, 2), Wahl(quellen));
        // ohne die beiden: (5,1) und (3,3) haben Abstand 2, kleineres Y gewinnt
        Assert.Equal((5, 1), Wahl(new HashSet<(int, int)> { (5, 1), (3, 3) }));
    }

    // ---------- Bauplatz ----------

    [Fact]
    public void Bauplatz_in_der_Ringreihenfolge_der_KI_und_nicht_auf_der_Quelle()
    {
        // Ring 1 um (5,5), Ecken x 4..6 außen, y 4..6 innen: (4,4) und (4,5) überdecken die Quelle,
        // (4,6) ist die erste freie
        Assert.Equal((4, 6), OutpostPlanner.CampSite(5, 5, 2, 12, 12, (_, _) => true, (_, _) => 2));
    }

    [Fact]
    public void Bauplatz_nur_auf_der_Insel_der_Quelle()
    {
        // Insel 2 sind die Zeilen 0..5, darunter Insel 1: (4,6) und (5,6) liegen auf Insel 1
        Assert.Equal((6, 4), OutpostPlanner.CampSite(5, 5, 2, 12, 12, (_, _) => true, (x, y) => y <= 5 ? 2 : 1));
    }

    [Fact]
    public void Bauplatz_weiter_draussen_wenn_innen_alles_belegt()
    {
        Assert.Equal((1, 9), OutpostPlanner.CampSite(5, 5, 2, 12, 12, (x, y) => x == 1 && y == 9, (_, _) => 2));
        // Ring 7 ist zu weit
        Assert.Null(OutpostPlanner.CampSite(5, 5, 2, 20, 20, (x, y) => x == 12 && y == 5, (_, _) => 2));
    }

    [Fact]
    public void Bauplatz_bleibt_auf_der_Karte()
    {
        // Quelle in der Ecke (0,0): Ecken mit x < 0 oder y < 0 fallen weg; (0,1) überdeckt die Quelle nicht
        // (Grundfläche y 1..2) und kommt in der Ringreihenfolge (x außen, y innen) vor (1,0)
        Assert.Equal((0, 1), OutpostPlanner.CampSite(0, 0, 2, 12, 12, (_, _) => true, (_, _) => 2));
        // Quelle am rechten unteren Rand (11,11) einer 12×12-Karte: Ecken mit x + 2 > 12 oder y + 2 > 12 fallen
        // weg; Ring 1: (10,10) überdeckt die Quelle, (10,11) und (11,*) ragen hinaus, also Ring 2: (9,9) zuerst
        Assert.Equal((9, 9), OutpostPlanner.CampSite(11, 11, 2, 12, 12, (_, _) => true, (_, _) => 2));
        Assert.Null(OutpostPlanner.CampSite(5, 5, 2, 12, 12, (_, _) => false, (_, _) => 2));
    }

    // ---------- Mannschaft ----------

    [Fact]
    public void Mannschaft_erst_Untaetige_dann_Nahrung_dann_andere_Sammler_nie_Beschaeftigte()
    {
        var c = new List<TeamCandidate>
        {
            new(1, 20, 0, TeamRole.Idle),      // weit
            new(2, 2, 0, TeamRole.Food),       // nah
            new(3, 1, 0, TeamRole.Gatherer),   // sehr nah
            new(4, 0, 0, TeamRole.Busy),       // am nächsten, baut
            new(5, 3, 0, TeamRole.Idle),       // nah
            new(6, 30, 0, TeamRole.Food),      // weit
        };
        Assert.Equal(new List<int> { 5, 1, 2, 6 }, OutpostPlanner.PickTeam(c, 0, 0));
    }

    [Fact]
    public void Mannschaft_bei_gleichem_Abstand_kleinere_Id_zuerst()
    {
        var c = new List<TeamCandidate>
        {
            new(9, 0, 3, TeamRole.Idle),
            new(7, 3, 0, TeamRole.Idle),
            new(8, 0, -3, TeamRole.Gatherer),
            new(2, -3, 0, TeamRole.Gatherer),
        };
        Assert.Equal(new List<int> { 7, 9, 2, 8 }, OutpostPlanner.PickTeam(c, 0, 0));
    }

    [Fact]
    public void Mannschaft_hoechstens_Team_und_auch_weniger_oder_keine()
    {
        var viele = Enumerable.Range(1, 9).Select(i => new TeamCandidate(i, i, 0, TeamRole.Idle)).ToList();
        Assert.Equal(new List<int> { 1, 2, 3, 4 }, OutpostPlanner.PickTeam(viele, 0, 0));
        var zwei = new List<TeamCandidate> { new(1, 5, 5, TeamRole.Gatherer), new(2, 1, 1, TeamRole.Busy), new(3, 9, 9, TeamRole.Food) };
        Assert.Equal(new List<int> { 3, 1 }, OutpostPlanner.PickTeam(zwei, 0, 0));
        Assert.Empty(OutpostPlanner.PickTeam(new List<TeamCandidate> { new(1, 0, 0, TeamRole.Busy) }, 0, 0));
        Assert.Empty(OutpostPlanner.PickTeam(new List<TeamCandidate>(), 0, 0));
    }
}
