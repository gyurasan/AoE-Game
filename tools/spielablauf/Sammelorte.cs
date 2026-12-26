using AgeOfEvolutions.Core.AI;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe sammelorte (Partie 2026-12-25: bis zu 76 Dorfbewohner der KI standen auf Wiking untätig herum).
/// 1. Arbeitsquelle: ohne Lager auf der Insel findet die KI dort keine Arbeit (FindWorkSource), mit Lager schon.
/// 2. Holz-Vorrat: fehlt daheim ein Rohstoff und reicht das Holz nicht fürs Lager drüben, hält der Außenposten es zurück -
///    die Wirtschaft sieht es nicht. Ist genug da, fährt die Mannschaft los.
/// 3. Andere Kachel: ist die bevorzugte Kachel neben der Quelle zu Fuß nicht erreichbar, arbeitet der Dorfbewohner
///    von einer anderen aus.
/// </summary>
static class Sammelorte
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        TileMap.TestNoFog = true;
        try
        {
            Arbeitsquelle(karte, verstoesse);
            HolzVorrat(karte, verstoesse);
            AndereKachel(karte, verstoesse);
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }

    private static Point Mitte(TileMap map, int owner)
    {
        var b = map.Buildings.First(x => x.OwnerId == owner && x.Core.BuildingType == BuildingType.TownCenter);
        return new Point(b.X + b.Width / 2, b.Y + b.Height / 2);
    }

    private static IEnumerable<Point> Kacheln(TileMap map)
        => Enumerable.Range(3, map.Width - 6).SelectMany(x => Enumerable.Range(3, map.Height - 6).Select(y => new Point(x, y)));

    private static void Arbeitsquelle(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Arbeitsquelle";
        var w = new Welt(MapSize.Standard, 1f, MapStyle.Wiking);
        var map = w.Map;
        var heim = Mitte(map, 1);
        int daheim = map.LandRegion(heim.X, heim.Y), gegner = map.LandRegion(Mitte(map, 0).X, Mitte(map, 0).Y);
        var ki = new AiBridge(SpielTyp.SimVon(w.Screen)) { Owner = 1, UseFerry = true };
        // Ein Platz für ein Holzfällerlager auf einer neutralen Insel, daneben Holz
        var platz = Kacheln(map).Where(p => map.LandRegion(p.X, p.Y) is var r && r != 0 && r != daheim && r != gegner
                                            && Enumerable.Range(-1, 5).All(dx => Enumerable.Range(-1, 5).All(dy =>
                                                map.IsWalkable(p.X + dx, p.Y + dy) && map.GetTile(p.X + dx, p.Y + dy)!.ResourceType == null)))
            .Cast<Point?>().FirstOrDefault(p => ki.FindSource(Resource.Wood, p!.Value.X - 1, p.Value.Y, 12) != null);
        if (platz is not { } l)
        {
            Console.WriteLine($"  ok  {wer}: übersprungen, keine neutrale Insel mit Holz und Platz");
            return;
        }
        ki.NewTick();
        if (ki.FindWorkSource(Resource.Wood, l.X - 1, l.Y, 12) is { } ohne)
            verstoesse.Add($"{wer}: ohne Lager auf der Insel liefert die KI Holz bei {ohne}");
        map.AddBuilding(l.X, l.Y, "Holzfällerlager", 1, 3);
        ki.NewTick();
        var mit = ki.FindWorkSource(Resource.Wood, l.X - 1, l.Y, 12);
        if (mit == null)
            verstoesse.Add($"{wer}: mit Lager bei ({l.X},{l.Y}) findet die KI kein Holz");
        if (ki.FindWorkSource(Resource.Gold, l.X - 1, l.Y, 12) is { } gold)
            verstoesse.Add($"{wer}: ein Holzfällerlager reicht nicht für Gold bei {gold}");
        Console.WriteLine($"  ok  {wer}: Lager bei ({l.X},{l.Y}), Holz bei {mit}");
    }

    private static void HolzVorrat(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Holz-Vorrat";
        var w = new Welt(MapSize.Standard, 1f, MapStyle.Wiking);
        var map = w.Map;
        var tc = Mitte(map, 1);
        int heim = map.LandRegion(tc.X, tc.Y), gegner = map.LandRegion(Mitte(map, 0).X, Mitte(map, 0).Y);
        // Der Rohstoff, den eine neutrale Insel hat - daheim wird er entfernt
        var art = new[] { Resource.Gold, Resource.Stone, Resource.Wood }.Cast<Resource?>().FirstOrDefault(a =>
            Kacheln(map).Count(p => map.GetTile(p.X, p.Y) is { ResourceAmount: > 0 } t && t.ResourceType == a
                                    && map.LandRegion(p.X, p.Y) is var r && r != 0 && r != heim && r != gegner) >= 4);
        if (art == null)
        {
            Console.WriteLine($"  ok  {wer}: übersprungen, keine neutrale Insel mit Gold, Stein oder Holz");
            return;
        }
        foreach (var p in Kacheln(map).Where(p => map.LandRegion(p.X, p.Y) == heim))
            if (map.GetTile(p.X, p.Y) is { } t && t.ResourceType == art)
            {
                t.ResourceType = null;
                t.ResourceAmount = 0;
            }
        var hafen = Kacheln(map).Where(p => map.CanPlaceDock(p.X, p.Y, 3) && map.LandRegionAround(p.X + 1, p.Y + 1) == heim)
            .OrderBy(p => (p.X - tc.X) * (p.X - tc.X) + (p.Y - tc.Y) * (p.Y - tc.Y)).First();
        map.AddBuilding(hafen.X, hafen.Y, "Hafen", 1, 3);
        var see = Kacheln(map).Where(p => map.IsNavigable(p.X, p.Y) && map.OpenWater(p.X, p.Y))
            .OrderBy(p => (p.X - hafen.X) * (p.X - hafen.X) + (p.Y - hafen.Y) * (p.Y - hafen.Y)).First();
        w.P2.AddUnit(map.AddUnit(UnitType.TransportShip, see.X, see.Y, 1));
        var ki = new AiBridge(SpielTyp.SimVon(w.Screen)) { Owner = 1, UseFerry = true };
        int da = w.P2.Resources[Resource.Wood];
        w.P2.Resources.Add(Resource.Wood, 60 - da);
        ki.Ferry.Tick(0.5f);   // erst der Fährdienst erkennt die Inselkarte
        ki.Outpost.Tick(0.5f);
        if (ki.Outpost.WoodHold != 100 || ki.Resources.Wood != 0 || !ki.CampWoodMissing || ki.Outpost.Active != null)
            verstoesse.Add($"{wer}: mit 60 Holz zurückgelegt {ki.Outpost.WoodHold}, sichtbar {ki.Resources.Wood}, fehlt {ki.CampWoodMissing}, Fahrt {ki.Outpost.Active != null}; erwartet 100, 0, True, False");
        w.P2.Resources.Add(Resource.Wood, 100);
        for (int i = 0; i < 12; i++) ki.Outpost.Tick(0.5f);
        if (ki.Outpost.WoodHold != 100 || ki.Resources.Wood != 60 || ki.CampWoodMissing || ki.Outpost.Active == null)
            verstoesse.Add($"{wer}: mit 160 Holz zurückgelegt {ki.Outpost.WoodHold}, sichtbar {ki.Resources.Wood}, fehlt {ki.CampWoodMissing}, Fahrt {ki.Outpost.Active != null}; erwartet 100, 60, False, True");
        Console.WriteLine($"  ok  {wer}: {art} fehlt daheim, 100 Holz zurückgelegt");
    }

    private static void AndereKachel(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, andere Kachel";
        var w = new Welt();
        var map = w.Map;
        var frei = Kacheln(map).Where(p => Enumerable.Range(-3, 7).All(dx => Enumerable.Range(-3, 7).All(dy =>
                map.IsWalkable(p.X + dx, p.Y + dy) && map.GetTile(p.X + dx, p.Y + dy) is { ResourceType: null })))
            .Cast<Point?>().FirstOrDefault();
        if (frei is not { } q)
        {
            verstoesse.Add($"{wer}: Aufbau - keine freie Fläche von 7 x 7 Kacheln");
            return;
        }
        // Stein bei q; links daneben eine Kachel ohne Zugang, erreichbar ist nur die darüber
        for (int dx = -2; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if ((dx, dy) is not ((-1, 0) or (0, -1)))
                    map.GetTile(q.X + dx, q.Y + dy)!.Walkable = false;
        map.InvalidateNavigation();
        var stein = map.GetTile(q.X, q.Y)!;
        stein.ResourceType = Resource.Stone;
        stein.ResourceAmount = 100;
        var mann = map.AddUnit(UnitType.Villager, q.X, q.Y - 3, 0);
        w.P1.AddUnit(mann);
        w.Call("IssueCommand", 0, new List<Unit> { mann }, new Vector2(q.X, q.Y));
        float zeit = w.LaufeBis(() => mann.State == UnitState.Gathering || mann.State == UnitState.Idle, 20f);
        if (mann.State != UnitState.Gathering)
            verstoesse.Add($"{wer}: nach {zeit:0} s {mann.State} bei {map.WorldToGrid(mann.Position)}, erwartet Gathering an ({q.X},{q.Y})");
        else
            Console.WriteLine($"  ok  {wer}: sammelt nach {zeit:0} s bei {map.WorldToGrid(mann.Position)}");
    }
}
