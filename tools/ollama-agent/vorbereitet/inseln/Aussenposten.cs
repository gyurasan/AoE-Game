using AgeOfEvolutions.Core.AI;
using AgeOfEvolutions.Core.Data;
using AoE.Core.Ai;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe aussenposten (Plan Inselerweiterung, docs/Plan-Inselerweiterung.md, 2026-12-20). Nutzer: „bei den
/// Vikinger ist ein hafen sehr wichtig um zu neuen resourcen zu kommen und den gegner zu finden“.
/// Wiking-Karte in Standardgröße, die KI „Standard“ spielt Spieler 2, alles ist aufgedeckt.
/// 1. Hauptfall: Auf der Heiminsel von Spieler 2 fehlt ein Rohstoff ganz (Gold, sonst Stein, sonst Holz, je
///    nachdem, was eine neutrale Insel hat). Die KI baut Hafen und Transportschiff, fährt hinüber, baut dort ein
///    Lager, und der Rohstoff kommt an. Auf der Insel des Gegners entsteht nie ein Außenposten.
/// 2. Gegenprobe: dieselbe Karte mit allen Rohstoffen daheim - keine Fahrt.
/// 3. Gegenprobe: Europa ohne jedes Gold - keine Fahrt (keine Inselkarte).
/// 4. Gestrandet (Partie 2026-12-23): ein Transportschiff der KI liegt mit drei Dorfbewohnern, aber ohne Fahrt vor
///    der Heiminsel. Es setzt sie von selbst wieder an Land, statt für den Rest der Partie auszufallen.
/// </summary>
static class Aussenposten
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        TileMap.TestNoFog = true;
        try
        {
            Hauptfall(karte, verstoesse);
            HeimHatGenug(karte, verstoesse);
            Europa(karte, verstoesse);
            Gestrandet(karte, verstoesse);
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }

    private const float Dt = 1f / 60f;

    private static Point Mitte(TileMap map, int owner)
    {
        var b = map.Buildings.First(x => x.OwnerId == owner && x.Core.BuildingType == BuildingType.TownCenter);
        return new Point(b.X + b.Width / 2, b.Y + b.Height / 2);
    }

    private static int InselVon(TileMap map, Unit u)
    {
        var c = map.WorldToGrid(u.Position);
        return map.LandRegionAround((int)c.X, (int)c.Y);
    }

    // Spieler 2 bekommt Rohstoffe und 8 Dorfbewohner (der Fährdienst baut erst ab AiFerry.DOCK_VILLAGERS einen
    // Hafen) und die KI „Standard“ mit Fährdienst und Außenposten (AiAgent)
    private static AiAgent KiAufstellen(Welt w, int insel, Point nahe, int menge, Resource? wenig = null)
    {
        var map = w.Map;
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            w.P2.Resources.Add(r, r == wenig ? 1000 : menge);
        var frei = Enumerable.Range(nahe.X - 8, 17)
            .SelectMany(x => Enumerable.Range(nahe.Y - 8, 17).Select(y => new Point(x, y)))
            .Where(p => map.IsWalkable(p.X, p.Y) && map.LandRegion(p.X, p.Y) == insel
                        && map.GetTile(p.X, p.Y) is { ResourceType: null } t && string.IsNullOrEmpty(t.Building)
                        && !map.Units.Any(u => map.WorldToGrid(u.Position) == new Vector2(p.X, p.Y)))
            .OrderBy(p => (p.X - nahe.X) * (p.X - nahe.X) + (p.Y - nahe.Y) * (p.Y - nahe.Y))
            .Take(8).ToList();
        foreach (var p in frei)
        {
            var u = map.AddUnit(UnitType.Villager, p.X, p.Y, 1);
            w.P2.AddUnit(u);
        }
        w.Call("UpdatePopulationLimits");
        return new AiAgent(w.Screen, new EconomyAi(AiProfile.Standard), owner: 1);
    }

    private static string Lage(Welt w, AiAgent ki, List<string> log)
    {
        var map = w.Map;
        var hafen = map.Buildings.FirstOrDefault(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.Dock);
        int schiffe = map.Units.Count(u => u.OwnerId == 1 && u.Type == UnitType.TransportShip && u.State != UnitState.Dead);
        var dorf = map.Units.Where(u => u.OwnerId == 1 && u.Type == UnitType.Villager && u.State != UnitState.Dead).ToList();
        string inseln = string.Join(" ", dorf.GroupBy(u => InselVon(map, u)).OrderBy(g => g.Key)
            .Select(g => $"Insel {g.Key}: {g.Count()} ({string.Join(",", g.GroupBy(u => u.State).Select(s => $"{s.Count()} {s.Key}"))})"));
        var e = ki.Bridge.Outpost.Active;
        return $"Hafen {(hafen == null ? "keiner" : hafen.IsComplete ? $"fertig bei ({hafen.X},{hafen.Y})" : "im Bau")}, {schiffe} Transportschiffe"
               + $", warten auf die Fähre {ki.Bridge.Ferry.Waiting}, Expedition {(e == null ? "keine" : $"{e.Resource} Insel {e.Region} Lager ({e.Site.X},{e.Site.Y}) Mannschaft {e.Team.Count} Alter {e.Age:0} s Baustelle {(e.Building == null ? "nein" : "ja")}")}"
               + $"; Dorfbewohner: {inseln}; Holz {w.P2.Resources[Resource.Wood]} Gold {w.P2.Resources[Resource.Gold]} Stein {w.P2.Resources[Resource.Stone]}"
               + $"; letzte Meldungen: {string.Join(" | ", log.TakeLast(12))}";
    }

    private static void Hauptfall(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Außenposten";
        var w = new Welt(MapSize.Standard, 1f, MapStyle.Wiking);
        var map = w.Map;
        var tc1 = Mitte(map, 0);
        var tc2 = Mitte(map, 1);
        int heim1 = map.LandRegion(tc1.X, tc1.Y), heim2 = map.LandRegion(tc2.X, tc2.Y);
        if (heim1 == 0 || heim2 == 0 || heim1 == heim2)
        {
            verstoesse.Add($"{wer}: Aufbau - Heiminseln {heim1} und {heim2}, erwartet zwei verschiedene Landmassen");
            return;
        }

        // Der Rohstoff: der erste aus Gold, Stein, Holz, von dem eine neutrale Insel mindestens 400 hat
        var menge = new Dictionary<(int, Resource), int>();
        for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
                if (map.GetTile(x, y) is { ResourceType: { } rt, ResourceAmount: > 0 } t)
                    menge[(map.LandRegion(x, y), rt)] = menge.GetValueOrDefault((map.LandRegion(x, y), rt)) + t.ResourceAmount;
        Resource? art = new[] { Resource.Gold, Resource.Stone, Resource.Wood }
            .Cast<Resource?>()
            .FirstOrDefault(r => menge.Any(m => m.Key.Item2 == r && m.Key.Item1 != 0 && m.Key.Item1 != heim1
                                               && m.Key.Item1 != heim2 && m.Value >= 400));
        if (art == null)
        {
            Console.WriteLine($"  ok  {wer}: übersprungen, keine neutrale Insel mit Gold, Stein oder Holz");
            return;
        }
        var r0 = art.Value;
        int entfernt = 0;
        for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
                if (map.LandRegion(x, y) == heim2 && map.GetTile(x, y) is { } t && t.ResourceType == r0)
                {
                    map.ClearResource(t);
                    entfernt++;
                }
        map.InvalidateNavigation();

        var ki = KiAufstellen(w, heim2, tc2, 3000, wenig: r0);
        var log = new List<string>();
        ki.Bridge.Outpost.Log = s => log.Add(s);
        ki.Bridge.Ferry.Log = s => log.Add(s);
        var lagerArt = OutpostPlanner.CampFor(r0);

        Building lager = null;
        float uhr = 0f, lagerZeit = 0f;
        int zugaenge = 0, letzter = w.P2.Resources[r0];
        var ziele = new HashSet<int>();
        float zeit = w.LaufeBis(() =>
        {
            uhr += Dt;
            ki.Tick(Dt);
            if (ki.Bridge.Outpost.Active is { } e)
                ziele.Add(e.Region);
            if (lager == null)
            {
                lager = map.Buildings.FirstOrDefault(b => b.OwnerId == 1 && b.Core.BuildingType == lagerArt && b.IsComplete
                                                          && map.LandRegion(b.X, b.Y) is var rg && rg != 0 && rg != heim2);
                if (lager != null) lagerZeit = uhr;
            }
            int jetzt = w.P2.Resources[r0];
            if (lager != null && jetzt > letzter) zugaenge++;
            letzter = jetzt;
            return lager != null && zugaenge >= 3;
        }, 900f);

        if (ziele.Contains(heim1)
            || map.Buildings.Any(b => b.OwnerId == 1 && (b.Core.BuildingType is BuildingType.LumberCamp or BuildingType.MiningCamp)
                                      && map.LandRegion(b.X, b.Y) == heim1))
            verstoesse.Add($"{wer}: die KI schickt Dorfbewohner für einen Außenposten auf die Insel des Gegners (Insel {heim1}); Ziele {string.Join(",", ziele)}");

        if (lager == null)
        {
            verstoesse.Add($"{wer}: ohne {r0} auf der Heiminsel ({entfernt} Kacheln entfernt) steht nach {zeit:0} s kein fertiges {lagerArt} auf einer anderen Insel; {Lage(w, ki, log)}");
            return;
        }
        int inselLager = map.LandRegion(lager.X, lager.Y);
        int sammler = map.Units.Count(u => u.OwnerId == 1 && u.State != UnitState.Dead && u.Job is { } j && j.Resource == r0
                                          && map.LandRegion(j.Source.X, j.Source.Y) == inselLager);
        if (zugaenge < 3)
            verstoesse.Add($"{wer}: {lagerArt} auf Insel {inselLager} bei ({lager.X},{lager.Y}) fertig nach {lagerZeit:0} s, aber {r0} kam bis {zeit:0} s nur {zugaenge}-mal an (erwartet 3); {sammler} sammeln dort; {Lage(w, ki, log)}");
        else if (sammler < 2)
            verstoesse.Add($"{wer}: {lagerArt} auf Insel {inselLager} fertig nach {lagerZeit:0} s, aber nur {sammler} Dorfbewohner sammeln dort {r0} (erwartet 2); {Lage(w, ki, log)}");
        else
            Console.WriteLine($"  ok  {wer}: {r0} fehlte daheim, {lagerArt} auf Insel {inselLager} fertig nach {lagerZeit:0} s, dritte Lieferung nach {zeit:0} s, {sammler} sammeln dort");
    }

    private static void HeimHatGenug(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Außenposten-Gegenprobe Wiking";
        var w = new Welt(MapSize.Standard, 1f, MapStyle.Wiking);   // dieselbe Saat, dieselbe Karte
        var map = w.Map;
        var tc2 = Mitte(map, 1);
        var ki = KiAufstellen(w, map.LandRegion(tc2.X, tc2.Y), tc2, 3000);
        var log = new List<string>();
        ki.Bridge.Outpost.Log = s => log.Add(s);
        bool jeAktiv = false;
        float schiffSeit = -1f, uhr = 0f;
        float zeit = w.LaufeBis(() =>
        {
            uhr += Dt;
            ki.Tick(Dt);
            jeAktiv |= ki.Bridge.Outpost.Active != null;
            if (schiffSeit < 0f && map.Units.Any(u => u.OwnerId == 1 && u.Type == UnitType.TransportShip && u.State != UnitState.Dead))
                schiffSeit = uhr;
            return schiffSeit >= 0f && uhr - schiffSeit >= 60f;
        }, 420f);
        if (jeAktiv)
            verstoesse.Add($"{wer}: mit allen Rohstoffen auf der Heiminsel startet trotzdem eine Expedition; {Lage(w, ki, log)}");
        else if (schiffSeit < 0f)
            verstoesse.Add($"{wer}: nicht aussagekräftig, die KI hat nach {zeit:0} s kein Transportschiff; {Lage(w, ki, log)}");
        else
            Console.WriteLine($"  ok  {wer}: Schiff nach {schiffSeit:0} s, danach 60 s keine Expedition");
    }

    private static void Europa(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Außenposten-Gegenprobe Europa";
        var w = new Welt(MapSize.Standard, 1f, MapStyle.Europa);
        var map = w.Map;
        for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
                if (map.GetTile(x, y) is { ResourceType: Resource.Gold } t)
                    map.ClearResource(t);
        map.InvalidateNavigation();
        var tc2 = Mitte(map, 1);
        var ki = KiAufstellen(w, map.LandRegion(tc2.X, tc2.Y), tc2, 3000);
        var log = new List<string>();
        ki.Bridge.Outpost.Log = s => log.Add(s);
        bool jeAktiv = false;
        w.LaufeBis(() =>
        {
            ki.Tick(Dt);
            jeAktiv |= ki.Bridge.Outpost.Active != null;
            return false;
        }, 60f);
        if (jeAktiv || log.Count > 0)
            verstoesse.Add($"{wer}: auf der Europa-Karte (keine Inseln) plant die KI einen Außenposten; {Lage(w, ki, log)}");
        else
            Console.WriteLine($"  ok  {wer}: ohne Gold 60 s keine Expedition");
    }

    private static void Gestrandet(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Außenposten-Gestrandet";
        var w = new Welt(MapSize.Standard, 1f, MapStyle.Wiking);
        var map = w.Map;
        var tc2 = Mitte(map, 1);
        var ki = KiAufstellen(w, map.LandRegion(tc2.X, tc2.Y), tc2, 3000);
        var log = new List<string>();
        ki.Bridge.Ferry.Log = s => log.Add(s);
        var wasser = Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y)))
            .Where(p => map.IsNavigable(p.X, p.Y))
            .OrderBy(p => (p.X - tc2.X) * (p.X - tc2.X) + (p.Y - tc2.Y) * (p.Y - tc2.Y)).First();
        var schiff = map.AddUnit(UnitType.TransportShip, wasser.X, wasser.Y, 1);
        w.P2.AddUnit(schiff);
        var leute = map.Units.Where(u => u.OwnerId == 1 && u.Type == UnitType.Villager).Take(3).ToList();
        foreach (var u in leute)
        {
            map.Units.Remove(u);
            u.Position = schiff.Position;
            schiff.Passengers.Add(u);
        }
        float zeit = w.LaufeBis(() =>
        {
            ki.Tick(Dt);
            return leute.All(u => map.Units.Contains(u));
        }, 90f);
        int fest = leute.Count(u => schiff.Passengers.Contains(u));
        if (fest > 0)
            verstoesse.Add($"{wer}: nach {zeit:0} s sind noch {fest} von {leute.Count} an Bord eines Schiffs ohne Fahrt bei ({wasser.X},{wasser.Y}); {Lage(w, ki, log)}");
        else
            Console.WriteLine($"  ok  {wer}: Schiff ohne Fahrt setzt alle {leute.Count} nach {zeit:0} s an Land");
    }
}
