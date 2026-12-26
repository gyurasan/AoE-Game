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
/// 5. Abgedrängt (Partie 2026-12-25): ein Schiff, das zwei Kacheln vor seiner Landkachel liegen bleibt, weil ein
///    anderes es abdrängt, setzt trotzdem ab - vorher legte es endlos neu an.
/// 6. Ziel unter dem Schiff (Partie 2026-12-25): liegt das Ziel der Fahrgäste unter dem Bild des eigenen Schiffs,
///    bleiben sie nach dem Absetzen an Land - vorher stiegen sie sofort wieder ein, und das Schiff pendelte.
/// 7. Hafen als Ziel (Partie 2026-12-25): ein Soldat der KI, der einen Hafen mitten im Wasser angreifen soll, setzt
///    auf dessen Insel über - vorher gab es keine Überfahrt, und die Armee stand für den Rest der Partie daheim.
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
            Abgedraengt(karte, verstoesse);
            ZielUnterSchiff(karte, verstoesse);
            HafenAlsZiel(karte, verstoesse);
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
        return new AiAgent(SpielTyp.SimVon(w.Screen), new EconomyAi(AiProfile.Standard), owner: 1);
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

    private static void ZielUnterSchiff(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Außenposten-Ziel unter dem Schiff";
        var w = new Welt(MapSize.Standard, 1f, MapStyle.Wiking);
        var map = w.Map;
        var stelle = Enumerable.Range(3, map.Width - 6).SelectMany(x => Enumerable.Range(3, map.Height - 6).Select(y => new Point(x, y)))
            .Where(p => map.IsWalkable(p.X, p.Y) && map.IsWalkable(p.X, p.Y - 1) && map.IsNavigable(p.X + 1, p.Y)
                        && map.SameLand(p.X, p.Y, p.X, p.Y - 1) && map.ShoreCells(p, 3).Count == 3)
            .Cast<Point?>().FirstOrDefault();
        if (stelle is not { } land)
        {
            verstoesse.Add($"{wer}: Aufbau - keine Küste mit Wasser im Osten");
            return;
        }
        var schiff = map.AddUnit(UnitType.TransportShip, land.X + 1, land.Y, 1);
        w.P2.AddUnit(schiff);
        var leute = map.Units.Where(u => u.OwnerId == 1 && u.Type == UnitType.Villager).Take(3).ToList();
        foreach (var u in leute)
        {
            map.Units.Remove(u);
            u.Position = schiff.Position;
            schiff.Passengers.Add(u);
        }
        schiff.State = UnitState.Idle;
        schiff.UnloadAt = land;
        schiff.TargetPosition = map.GridToWorld(new Vector2(land.X, land.Y - 1));
        for (int i = 0; i < 3; i++) w.Call("UpdateShips");
        if (schiff.Passengers.Count > 0 || leute.Any(u => !map.Units.Contains(u) || u.BoardShip != null))
            verstoesse.Add($"{wer}: Ziel ({land.X},{land.Y - 1}): {schiff.Passengers.Count} von {leute.Count} sind wieder an Bord");
        else
            Console.WriteLine($"  ok  {wer}: alle {leute.Count} bleiben an Land");
    }

    private static void HafenAlsZiel(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Außenposten-Hafen als Ziel";
        var w = new Welt(MapSize.Standard, 1f, MapStyle.Wiking);
        var map = w.Map;
        var tc1 = Mitte(map, 0);
        var tc2 = Mitte(map, 1);
        int ziel = map.LandRegion(tc1.X, tc1.Y), heim = map.LandRegion(tc2.X, tc2.Y);
        var platz = Enumerable.Range(0, map.Width - 3).SelectMany(x => Enumerable.Range(0, map.Height - 3).Select(y => new Point(x, y)))
            .Where(p => map.CanPlaceDock(p.X, p.Y, 3) && map.LandRegion(p.X + 1, p.Y + 1) == 0
                        && map.LandRegionAround(p.X + 1, p.Y + 1) == ziel)
            .OrderBy(p => (p.X - tc1.X) * (p.X - tc1.X) + (p.Y - tc1.Y) * (p.Y - tc1.Y)).Cast<Point?>().FirstOrDefault();
        if (platz is not { } h)
        {
            verstoesse.Add($"{wer}: Aufbau - kein Platz für einen Hafen im Wasser");
            return;
        }
        map.AddBuilding(h.X, h.Y, "Hafen", 0, 3);
        var mitte = new Point(h.X + 1, h.Y + 1);
        var bruecke = new AiBridge(SpielTyp.SimVon(w.Screen)) { Owner = 1, UseFerry = true };
        var wasser = Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y)))
            .Where(p => map.IsNavigable(p.X, p.Y) && map.OpenWater(p.X, p.Y))
            .OrderBy(p => (p.X - tc2.X) * (p.X - tc2.X) + (p.Y - tc2.Y) * (p.Y - tc2.Y)).First();
        w.P2.AddUnit(map.AddUnit(UnitType.TransportShip, wasser.X, wasser.Y, 1));
        var start = map.WorldToGrid(map.Units.First(u => u.OwnerId == 1 && u.Type == UnitType.Villager).Position);
        var soldat = map.AddUnit(UnitType.Militia, (int)start.X, (int)start.Y, 1);
        w.P2.AddUnit(soldat);
        if (!bruecke.SameLand(tc1.X, tc1.Y, mitte.X, mitte.Y))
            verstoesse.Add($"{wer}: der Hafen ({mitte.X},{mitte.Y}) zählt nicht zur Insel seines Stadtzentrums");
        if (bruecke.SameLand(tc2.X, tc2.Y, mitte.X, mitte.Y))
            verstoesse.Add($"{wer}: der Hafen ({mitte.X},{mitte.Y}) zählt zur falschen Insel");
        bruecke.Attack(bruecke.Units.First(u => u.Kind == UnitKind.Militia).Id, mitte.X, mitte.Y);
        float takt = 0f;
        float zeit = w.LaufeBis(() =>
        {
            takt -= Dt;
            if (takt <= 0f) { bruecke.Ferry.Tick(0.5f); takt = 0.5f; }
            return map.Units.Contains(soldat) && InselVon(map, soldat) == ziel;
        }, 180f);
        if (!map.Units.Contains(soldat) || InselVon(map, soldat) != ziel)
            verstoesse.Add($"{wer}: nach {zeit:0} s ist der Soldat nicht auf der Insel des Hafens ({mitte.X},{mitte.Y}); wartend {bruecke.Ferry.Waiting}");
        else
            Console.WriteLine($"  ok  {wer}: der Soldat ist nach {zeit:0} s auf der Insel des Hafens");
    }

    private static void Abgedraengt(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Außenposten-Abgedrängt";
        var w = new Welt(MapSize.Standard, 1f, MapStyle.Wiking);
        var map = w.Map;
        var stelle = Enumerable.Range(3, map.Width - 6).SelectMany(x => Enumerable.Range(3, map.Height - 6).Select(y => new Point(x, y)))
            .Where(p => map.IsWalkable(p.X, p.Y) && map.IsNavigable(p.X + 1, p.Y) && map.IsNavigable(p.X + 2, p.Y)
                        && map.ShoreCells(p, 3).Count == 3)
            .Cast<Point?>().FirstOrDefault();
        if (stelle is not { } land)
        {
            verstoesse.Add($"{wer}: Aufbau - keine Küste mit Wasser im Osten");
            return;
        }
        var schiff = map.AddUnit(UnitType.TransportShip, land.X + 2, land.Y, 1);
        w.P2.AddUnit(schiff);
        var leute = map.Units.Where(u => u.OwnerId == 1 && u.Type == UnitType.Villager).Take(3).ToList();
        foreach (var u in leute)
        {
            map.Units.Remove(u);
            u.Position = schiff.Position;
            schiff.Passengers.Add(u);
        }
        schiff.State = UnitState.Idle;
        schiff.UnloadAt = land;
        w.Call("UpdateShips");
        if (schiff.Passengers.Count > 0 || leute.Any(u => !map.Units.Contains(u)))
            verstoesse.Add($"{wer}: zwei Kacheln vor ({land.X},{land.Y}) bleiben {schiff.Passengers.Count} von {leute.Count} an Bord");
        else
            Console.WriteLine($"  ok  {wer}: setzt zwei Kacheln vor der Landkachel alle {leute.Count} ab");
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
