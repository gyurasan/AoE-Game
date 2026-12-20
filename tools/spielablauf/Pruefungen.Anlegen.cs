using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using AgeProgress = AoE.Core.Economy.AgeProgress;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Anlegen: Auswahl + Klick aufs Transportschiff — die Dorfbewohner laufen zum Ufer,
    // das Schiff fährt herbei (auch aus freiem Wasser) und sie steigen ein; am Schiffsrand
    // anklicken zählt auch, und ein volles Schiff meldet sich statt zu schweigen.
    // (Wiking-Karte, Karte 1)
    internal static void Anlegen(List<string> verstoesse)
    {
        string wer = "Anlegen";
        int vorher = verstoesse.Count;
        // Standardgröße: auf der winzigen Testkarte ist die Startinsel zu klein,
        // um „aus dem Inselinneren“ und „verstreut“ zu testen
        var w = new Welt(MapSize.Standard, 1f, MapStyle.Wiking);
        var map = w.Map;
        int T = map.TileSize;
        w.Set("screenBounds", new Rectangle(0, 0, map.Width * T, map.Height * T));
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            w.P1.Resources.Add(r, 20000);
        var ages = (AgeProgress)typeof(Player).GetProperty("Ages")!.GetValue(w.P1)!;
        ages.TryStart(w.P1.Resources);
        ages.Update(1000f);
        string hud() => (string)w.Get("hudMessage") ?? "";
        int cap = AoE.Core.Entities.TransportShip.CAPACITY;
        TileMap.TestNoFog = true;
        try
        {
            Unit Neu(int owner, Point kachel)
            {
                var u = map.AddUnit(UnitType.Villager, kachel.X, kachel.Y, owner);
                u.TargetPosition = u.Position;
                u.State = UnitState.Idle;
                w.P1.AddUnit(u);
                return u;
            }

            int WasserDistanz(Point p)
            {
                int best = 9999;
                for (int x = Math.Max(0, p.X - 40); x <= Math.Min(map.Width - 1, p.X + 40); x++)
                    for (int y = Math.Max(0, p.Y - 40); y <= Math.Min(map.Height - 1, p.Y + 40); y++)
                    {
                        if (map.GetTile(x, y)?.Type != TileType.Water)
                            continue;
                        best = Math.Min(best, Math.Max(Math.Abs(x - p.X), Math.Abs(y - p.Y)));
                    }
                return best;
            }

            var tcB = map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
            var tcPos = new Point(tcB.X + tcB.Width / 2, tcB.Y + tcB.Height / 2);
            int insel1 = map.LandRegion(tcPos.X, tcPos.Y);
            // Keine Dorfbewohner ins Raubtier-Territorium: Wölfe in Rudeln (oder ein Bär)
            // würden sie auf dem Weg ans Schiff erledigen
            bool Raubtiere(int x, int y)
            {
                for (int dx = -12; dx <= 12; dx++)
                    for (int dy = -12; dy <= 12; dy++)
                        if (map.IsLivePredator(x + dx, y + dy))
                            return true;
                return false;
            }
            var land = new List<(Point p, int dist)>();
            for (int x = 0; x < map.Width; x++)
                for (int y = 0; y < map.Height; y++)
                {
                    if (map.LandRegion(x, y) != insel1 || !map.IsWalkable(x, y))
                        continue;
                    var tile = map.GetTile(x, y)!;
                    if (tile.Building != null || tile.Type == TileType.Forest || tile.ResourceType != null)
                        continue;
                    if (Raubtiere(x, y))
                        continue;
                    if (map.Units.Any(u => !u.IsShip && Vector2.Distance(u.Position, new Vector2(x * T + T / 2, y * T + T / 2)) <= T))
                        continue;
                    land.Add((new Point(x, y), WasserDistanz(new Point(x, y))));
                }
            var kueste = land.Where(t => t.dist >= 1 && t.dist <= 3).Select(t => t.p).ToList();
            var mittig = land.Where(t => t.dist >= 4 && t.dist <= 8).Select(t => t.p).ToList();
            var tief = land.Where(t => t.dist >= 9).Select(t => t.p).ToList();
            if (kueste.Count < 3 || mittig.Count == 0 || tief.Count == 0)
            {
                verstoesse.Add($"{wer}: die Startinsel der Testkarte hat nicht genug freie Landkacheln (Küste {kueste.Count}, Mitte {mittig.Count}, innen {tief.Count})");
                return;
            }

            // 1) Hafen und Transportboot am Ufer (Schnellweg wie die KI)
            Point? hafenKachel = null;
            for (int x = 0; x < map.Width && hafenKachel == null; x++)
                for (int y = 0; y < map.Height && hafenKachel == null; y++)
                {
                    if (map.LandRegion(x, y) != insel1 || !map.CanPlaceDock(x, y, 3))
                        continue;
                    if (!(bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(x, y)))
                        continue;
                    hafenKachel = new Point(x, y);
                }
            if (hafenKachel == null)
            {
                verstoesse.Add($"{wer}: kein Hafen-Platz an der Startinsel");
                return;
            }
            var dorf = w.Dorfbewohner().OrderBy(u => Vector2.Distance(u.Position, new Vector2(hafenKachel.Value.X * T, hafenKachel.Value.Y * T))).Take(2).ToList();
            if (dorf.Count == 0)
            {
                dorf = new List<Unit> { Neu(0, tcPos), Neu(0, tcPos) };
            }
            w.Waehle(dorf);
            if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Dock, new Vector2(hafenKachel.Value.X, hafenKachel.Value.Y), dorf))
            {
                verstoesse.Add($"{wer}: der Hafen lässt sich nicht bauen (Meldung '{hud()}')");
                return;
            }
            var hafenB = map.Buildings.Last(b => b.OwnerId == 0);
            w.LaufeBis(() => hafenB.IsComplete, 90f);
            if (!hafenB.IsComplete)
            {
                verstoesse.Add($"{wer}: der Hafen ist nach 90 s nicht fertig");
                return;
            }
            if (!(bool)w.Call("TrainSoldierForOwner", 0, hafenB, UnitType.TransportShip))
            {
                verstoesse.Add($"{wer}: das Transportschiff lässt sich nicht ausbilden (Meldung '{hud()}')");
                return;
            }
            w.LaufeBis(() => map.Units.Any(u => u.Type == UnitType.TransportShip && u.OwnerId == 0), 60f);
            var schiff = map.Units.LastOrDefault(u => u.Type == UnitType.TransportShip && u.OwnerId == 0);
            if (schiff == null)
            {
                verstoesse.Add($"{wer}: das Transportschiff erscheint nicht");
                return;
            }

            // 2) Aus dem Inselinneren: auswählen, aufs Schiff klicken → läuft ans Ufer und steigt ein
            var innen = Neu(0, tief[tief.Count - 1]);
            w.Waehle(new List<Unit> { innen });
            w.Call("IssueCommand", 0, new List<Unit> { innen }, map.WorldToGrid(schiff.Position));
            w.LaufeBis(() => schiff.Passengers.Contains(innen), 120f);
            if (!schiff.Passengers.Contains(innen))
                verstoesse.Add($"{wer}: der Dorfbewohner aus dem Inselinneren ({map.WorldToGrid(innen.Position)}) ist nach 120 s nicht an Bord (Zustand {innen.State}, BoardShip={(innen.BoardShip != null ? "gesetzt" : "leer")}, Schiff {schiff.State} @ {map.WorldToGrid(schiff.Position)}, Route {schiff.Path.Count}, Meldung '{hud()}')");

            // 3) Drei verstreute Dorfbewohner (Küste, Mitte, innen) steigen gemeinsam ein
            var k = Neu(0, kueste[0]);
            var m = Neu(0, mittig[0]);
            var i2 = Neu(0, tief[Math.Min(1, tief.Count - 1)]);
            var drey = new List<Unit> { k, m, i2 };
            w.Waehle(drey);
            w.Call("IssueCommand", 0, drey, map.WorldToGrid(schiff.Position));
            w.LaufeBis(() => schiff.Passengers.Count >= 4, 150f);
            foreach (var g in drey.Where(u => !schiff.Passengers.Contains(u)))
                verstoesse.Add($"{wer}: der verstreute Dorfbewohner bei {map.WorldToGrid(g.Position)} ist nicht an Bord (Zustand {g.State}, BoardShip={(g.BoardShip != null ? "gesetzt" : "leer")}, Meldung '{hud()}')");

            // 4) Schiff in freiem Wasser: es kommt zum Ufer, die Einheiten steigen ein
            Point schiffKachel = new Point((int)map.WorldToGrid(schiff.Position).X, (int)map.WorldToGrid(schiff.Position).Y);
            var seePunkte = new List<Point>();
            for (int x = 0; x < map.Width; x++)
                for (int y = 0; y < map.Height; y++)
                {
                    if (!map.IsNavigable(x, y))
                        continue;
                    int d = Math.Max(Math.Abs(x - schiffKachel.X), Math.Abs(y - schiffKachel.Y));
                    if (d >= 8 && d <= 14)
                        seePunkte.Add(new Point(x, y));
                }
            if (seePunkte.Count == 0)
            {
                verstoesse.Add($"{wer}: kein freies Wasser in 8–14 Kacheln um den Hafen ({schiffKachel})");
                return;
            }
            Point see = seePunkte[seePunkte.Count / 2];
            var seeZiel = new Vector2(see.X * T + T / 2, see.Y * T + T / 2);
            w.Waehle(new List<Unit> { schiff });
            w.Call("CommandShips", new List<Unit> { schiff }, new Vector2(see.X, see.Y));
            w.LaufeBis(() => schiff.State == UnitState.Idle && schiff.Path.Count == 0, 60f);
            if (Vector2.Distance(schiff.Position, seeZiel) > T * 1.5f)
                verstoesse.Add($"{wer}: das Schiff mit {schiff.Passengers.Count} Passagieren ist nicht im freien Wasser angekommen ({map.WorldToGrid(schiff.Position)} statt {see})");
            var fuenfte = Neu(0, tief[2 % tief.Count]);
            w.Waehle(new List<Unit> { fuenfte });
            w.Call("IssueCommand", 0, new List<Unit> { fuenfte }, map.WorldToGrid(schiff.Position));
            w.LaufeBis(() => schiff.Passengers.Contains(fuenfte), 150f);
            if (!schiff.Passengers.Contains(fuenfte))
                verstoesse.Add($"{wer}: der fünfte Dorfbewohner steigt nicht ins Schiff, das aus dem freien Wasser heranfährt (Zustand {fuenfte.State}, Schiff {schiff.State} @ {map.WorldToGrid(schiff.Position)}, Meldung '{hud()}')");

            // 5) Am Schiffsrand anklicken (Bug-Kachel, Bug zeigt aufs offene Wasser) → zählt aufs Schiff;
            //    das Schiff ist voll → "Schiff voll", statt dass der Klick in ein Leerlaufen mündet
            if (schiff.Passengers.Count < cap)
            {
                var fuell = Neu(0, kueste[1]);
                w.Waehle(new List<Unit> { fuell });
                w.Call("IssueCommand", 0, new List<Unit> { fuell }, map.WorldToGrid(schiff.Position));
                w.LaufeBis(() => schiff.Passengers.Count == cap, 90f);
            }
            var vorHinfahrt = schiff.Position;
            w.Waehle(new List<Unit> { schiff });
            w.Call("CommandShips", new List<Unit> { schiff }, new Vector2(see.X, see.Y));
            w.LaufeBis(() => schiff.State == UnitState.Idle && schiff.Path.Count == 0, 60f);
            var richtung = Vector2.Normalize(seeZiel - vorHinfahrt);
            var bugKachel = map.WorldToGrid(schiff.Position + richtung * T);
            var sechste = Neu(0, kueste[2]);
            w.Waehle(new List<Unit> { sechste });
            w.Call("IssueCommand", 0, new List<Unit> { sechste }, bugKachel);
            w.LaufeBis(() => hud().Contains("Schiff voll"), 150f);
            if (!hud().Contains("Schiff voll"))
                verstoesse.Add($"{wer}: der Klick auf die Bug-Kachel ({bugKachel}) wird nicht als Schiff erkannt (Dorfbewohner {map.WorldToGrid(sechste.Position)}, Zustand {sechste.State}, Meldung '{hud()}')");

            // Zusammenfassung
            Console.WriteLine($"{wer}: {schiff.Passengers.Count}/{cap} an Bord, " +
                $"Schiff {map.WorldToGrid(schiff.Position)}, {verstoesse.Count - vorher} Verstöße");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }
}
