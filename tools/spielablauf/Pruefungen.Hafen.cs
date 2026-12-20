using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using AgeProgress = AoE.Core.Economy.AgeProgress;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

static partial class Pruefungen
{
    // Belagerungswerkstatt (F15): in der Ritterzeit zeigt die ausgewählte Werkstatt Q Rammbock und
    // W Katapult, aber noch keinen Tribok - E bildet dann nichts aus und kostet nichts. Q und W
    // ziehen die Kosten ab (160 Holz + 75 Gold, 160 Holz + 135 Gold) und liefern nach 36 und 46 s
    // einen Ram und einen Mangonel am Gebäude. In der Imperialzeit bildet die Burg mit W den Tribok aus
    // (200 Holz + 200 Gold, 50 s, Trebuchet), die Werkstatt nicht (F17). Ohne Nebel: Werkstatt (3x3) und Burg
    // (4x4) brauchen Platz im Startgebiet.
    // Hafen und Schiffe (Nutzer 2026-11-07: „In der Wiking Version müssen wir dann noch Hafen
    // erstellen können. Die Inseln müssen da komplett von Wasser umgeben sein und man wird nur mit
    // booten von einer zur nächsten insel kommen.“ und „auch die Schiffe Truppentransport schiffe und
    // Kriegsschiffe erstellen“). Auf der Wiking-Karte: Hafen nur auf Wasser am eigenen Ufer, Bau,
    // Transportschiff (Q) und Kriegsschiff (W, Feudalzeit) aus dem Hafen, fünf steigen ein, der sechste
    // nicht, Übersetzen auf die Gegnerinsel, Spielstand mit Passagieren, ein sinkendes Schiff nimmt alle
    // mit, das Kriegsschiff trifft einen Gegner am Ufer, Nahkämpfer greifen kein Schiff an, Sammeln
    // bleibt auf der eigenen Insel, und der Fährdienst der KI (AiFerry) setzt Soldaten über und baut
    // selbst Hafen und Transportschiffe.
    internal static void Hafen(List<string> verstoesse)
    {
        const int bw = 2406, bh = 1353;
        string wer = "Hafen";
        int vorher = verstoesse.Count;
        var w = new Welt(MapSize.Test, 1f, MapStyle.Wiking);
        w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        var map = w.Map;
        int T = map.TileSize;
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            w.P1.Resources.Add(r, 20000);
        var ages = (AgeProgress)typeof(Player).GetProperty("Ages")!.GetValue(w.P1)!;
        ages.TryStart(w.P1.Resources);
        ages.Update(1000f);   // Feudalzeit: das Kriegsschiff
        Point Mitte(int owner)
        {
            var b = map.Buildings.First(x => x.OwnerId == owner && x.Core.BuildingType == BuildingType.TownCenter);
            return new Point(b.X + b.Width / 2, b.Y + b.Height / 2);
        }
        var tc1 = Mitte(0);
        var tc2 = Mitte(1);
        int insel1 = map.LandRegion(tc1.X, tc1.Y), insel2 = map.LandRegion(tc2.X, tc2.Y);
        if (insel1 == 0 || insel1 == insel2)
        {
            verstoesse.Add($"{wer}: Aufbau - Inseln {insel1} und {insel2}, erwartet zwei verschiedene Landmassen");
            return;
        }
        int InselVon(Unit u)
        {
            var c = map.WorldToGrid(u.Position);
            return map.LandRegionAround((int)c.X, (int)c.Y);
        }
        string hud() => (string)w.Get("hudMessage") ?? "";
        var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
        void Taste(Keys k)
        {
            var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                      ButtonState.Released, ButtonState.Released, ButtonState.Released);
            w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
            w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
        }
        Unit Neu(UnitType typ, int owner, Point kachel)
        {
            var u = map.AddUnit(typ, kachel.X, kachel.Y, owner);
            (owner == 0 ? w.P1 : w.P2).AddUnit(u);
            return u;
        }
        // Freie Landkacheln einer Insel, die man von einem Dorfbewohner des Besitzers aus zu Fuß
        // erreicht (Wald und das Stadtzentrum schneiden sonst Stücke ab), die dem Punkt am nächsten zuerst
        Unit Anker(int owner)
        {
            var b = map.Buildings.First(x => x.OwnerId == owner && x.Core.BuildingType == BuildingType.TownCenter);
            var mitte = map.GridToWorld(new Vector2(b.X + b.Width / 2, b.Y + b.Height / 2));
            return map.Units.Where(u => u.OwnerId == owner && u.Type == UnitType.Villager)
                .OrderBy(u => Vector2.DistanceSquared(u.Position, mitte)).FirstOrDefault();
        }
        HashSet<Point> Zufuss(int owner)
        {
            if (Anker(owner) is { } a)
                return w.KiBruecke(owner).Ferry.Reachable(a, 1000);
            // Kein Dorfbewohner mehr: vom Rand des Stadtzentrums aus
            var b = map.Buildings.First(x => x.OwnerId == owner && x.Core.BuildingType == BuildingType.TownCenter);
            var rand = Enumerable.Range(b.X - 1, b.Width + 2).SelectMany(x => new[] { new Point(x, b.Y - 1), new Point(x, b.Y + b.Height) })
                .Concat(Enumerable.Range(b.Y, b.Height).SelectMany(y => new[] { new Point(b.X - 1, y), new Point(b.X + b.Width, y) }))
                .First(p => map.IsWalkable(p.X, p.Y));
            return map.WalkReach(rand);
        }
        List<Point> Land(int insel, Point nahe, int anzahl, bool zuFuss = true)
        {
            var fuss = zuFuss ? Zufuss(insel == map.LandRegion(tc1.X, tc1.Y) ? 0 : 1)
                : Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y)))
                    .Where(p => map.IsWalkable(p.X, p.Y)).ToHashSet();
            return fuss.Where(p => map.LandRegion(p.X, p.Y) == insel
                                   && map.GetTile(p.X, p.Y).ResourceType == null
                                   && !map.Units.Any(u => map.WorldToGrid(u.Position) == new Vector2(p.X, p.Y)))
                .OrderBy(p => (p.X - nahe.X) * (p.X - nahe.X) + (p.Y - nahe.Y) * (p.Y - nahe.Y))
                .Take(anzahl).ToList();
        }
        // Häuser für die Bevölkerung: je Spieler vier auf der eigenen Insel
        void Haeuser(int owner, Point nahe, int insel)
        {
            int gebaut = 0;
            foreach (var p in Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y)))
                         .OrderBy(p => (p.X - nahe.X) * (p.X - nahe.X) + (p.Y - nahe.Y) * (p.Y - nahe.Y)))
            {
                if (gebaut == 4) break;
                if (map.LandRegion(p.X, p.Y) != insel || Math.Abs(p.X - nahe.X) + Math.Abs(p.Y - nahe.Y) < 4
                    || !(bool)w.Call("CanPlace", owner, BuildingType.House, new Vector2(p.X, p.Y)))
                    continue;
                // Kein Haus, das auf der kleinen Testinsel ein Stück Ufer abriegelt: zu Fuß gehen
                // höchstens die vier Hauskacheln verloren
                int vorher = Zufuss(owner).Count;
                var haus = map.AddBuilding(p.X, p.Y, "Haus", owner, 2);
                if (Zufuss(owner).Count < vorher - 4)
                {
                    map.RemoveBuilding(haus);
                    continue;
                }
                gebaut++;
            }
            // Was auf der kleinen Startinsel keinen Platz fand, steht auf einer neutralen Insel -
            // Häuser zählen für die Bevölkerung, wo immer sie stehen
            foreach (var p in Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y))))
            {
                if (gebaut == 4) break;
                int r = map.LandRegion(p.X, p.Y);
                // Unerkundet - CanPlace des Bildschirms lehnte ab; die Karte selbst muss passen
                if (r == 0 || r == insel1 || r == insel2 || !map.CanPlaceBuilding(p.X, p.Y, 2))
                    continue;
                map.AddBuilding(p.X, p.Y, "Haus", owner, 2);
                gebaut++;
            }
            w.Call("UpdatePopulationLimits");
        }
        var notiz = new List<string>();
        TileMap.TestNoFog = true;
        try
        {
            Haeuser(0, tc1, insel1);
            Haeuser(1, tc2, insel2);
            string HausListe(int owner) => string.Join(" ", map.Buildings.Where(b => b.OwnerId == owner && b.Core.BuildingType == BuildingType.House)
                .Select(b => $"({b.X},{b.Y}){(b.IsComplete ? "" : "Bau")}/I{map.LandRegion(b.X, b.Y)}"));
            string hausStart = $"P1 {w.P1.PopulationLimit}: {HausListe(0)}; P2 {w.P2.PopulationLimit}: {HausListe(1)}";

            // 1. Bauplatz: am Strand, ein Teil im Wasser, ein Teil auf Land (Nutzer 2026-11-07: „es muss
            //    am strand möglich sein, also ein Teil im Wasser ein Teil auf land“) - der nächste zu Fuß
            //    erreichbare, wie ihn die KI wählt
            var platz = w.KiBruecke(0).Ferry.FindDockSite(Anker(0));
            if (platz is { } kp && !(bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(kp.X, kp.Y)))
                verstoesse.Add($"{wer}: der Hafenplatz {kp} der Fähr-KI passt nicht (CanPlace)");
            if (platz is not { } hp)
            {
                var alleKacheln = Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y))).ToList();
                var amUfer = alleKacheln.Where(p => map.CanPlaceDock(p.X, p.Y, 3)
                    && Enumerable.Range(0, 9).Any(i => map.LandRegion(p.X + i % 3, p.Y + i / 3) == insel1)).ToList();
                var bildschirm = amUfer.Where(p => (bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(p.X, p.Y))).ToList();
                var fuss0 = Zufuss(0);
                verstoesse.Add($"{wer}: kein Hafenplatz am Ufer der Startinsel (CanPlaceDock an Insel {insel1}: {amUfer.Count}, davon CanPlace {bildschirm.Count}: {string.Join(" ", bildschirm.Take(6))}; zu Fuß erreichbar {fuss0.Count} Kacheln)");
                Console.WriteLine("     Karte (Ziffer = Landmasse, . Wasser, T Gebäude, W Wald, M Fels, G Gold):");
                for (int y = 0; y < map.Height; y++)
                    Console.WriteLine("       " + new string(Enumerable.Range(0, map.Width).Select(x =>
                        map.GetTile(x, y) is { } kt && !string.IsNullOrEmpty(kt.Building) ? 'T'
                        : map.GetTile(x, y) is { Type: TileType.Forest } ? 'W' : map.GetTile(x, y) is { Type: TileType.Mountain } ? 'M'
                        : map.GetTile(x, y) is { Type: TileType.GoldMine } ? 'G'
                        : map.LandRegion(x, y) is var r && r == 0 ? '.' : (char)('0' + r % 10)).ToArray()));
                return;
            }
            // Ganz auf Land (keine Wasserkachel in der Grundfläche) passt er nicht
            var ganzLand = Land(insel1, tc1, 200).FirstOrDefault(p => Enumerable.Range(0, 9).All(i => map.GetTile(p.X + i % 3, p.Y + i / 3) is { Type: not TileType.Water }));
            if (ganzLand != default && (bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(ganzLand.X, ganzLand.Y)))
                verstoesse.Add($"{wer}: Hafen passt ganz auf Land ({ganzLand})");
            int nass = 0, trocken = 0;
            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 3; y++)
                    if (map.GetTile(hp.X + x, hp.Y + y).Type == TileType.Water) nass++; else trocken++;
            if (nass < 3)
                verstoesse.Add($"{wer}: Hafenplatz {hp} hat nur {nass} Wasserkacheln, erwartet mindestens 3 (am Strand)");
            // Ganz im Wasser geht nur direkt am Strand (Nutzer 2026-11-07: „1 kachel maximal von
            // land“): eine Grundfläche ohne Land im Ring passt nicht, eine mit Strand daneben schon
            bool Strand(Point p) => Enumerable.Range(0, 3).Any(i => map.IsWalkable(p.X + i, p.Y - 1) || map.IsWalkable(p.X + i, p.Y + 3)
                                                                || map.IsWalkable(p.X - 1, p.Y + i) || map.IsWalkable(p.X + 3, p.Y + i));
            bool Nass(Point p) => Enumerable.Range(0, 9).All(i => map.GetTile(p.X + i % 3, p.Y + i / 3) is { Type: TileType.Water, Building: null or "" });
            var kacheln = Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y))).ToList();
            var weitDraussen = kacheln.FirstOrDefault(p => Nass(p) && !Strand(p) && map.OpenWater(p.X + 1, p.Y - 1)
                && Enumerable.Range(-2, 7).All(i => map.GetTile(p.X + i, p.Y - 2) is not { Type: not TileType.Water } && map.GetTile(p.X + i, p.Y + 4) is not { Type: not TileType.Water }
                                                 && map.GetTile(p.X - 2, p.Y + i) is not { Type: not TileType.Water } && map.GetTile(p.X + 4, p.Y + i) is not { Type: not TileType.Water }));
            if (weitDraussen != default && map.CanPlaceDock(weitDraussen.X, weitDraussen.Y, 3))
                verstoesse.Add($"{wer}: Hafen passt draußen im Wasser ({weitDraussen}) - mehr als eine Kachel vom Strand");
            var amStrandNass = kacheln.Where(p => Nass(p) && Strand(p)).ToList();
            if (amStrandNass.Count > 0 && !amStrandNass.Any(p => map.CanPlaceDock(p.X, p.Y, 3)))
                verstoesse.Add($"{wer}: kein Hafen ganz im Wasser direkt am Strand möglich ({amStrandNass.Count} Kandidaten)");

            // 2. Bauen: 150 Holz, zwei Dorfbewohner, fertig nach höchstens 60 s
            var dorfFuss = Zufuss(0);
            var dorf = w.Dorfbewohner().Where(u => dorfFuss.Contains(new Point((int)map.WorldToGrid(u.Position).X, (int)map.WorldToGrid(u.Position).Y)))
                .OrderBy(u => Vector2.Distance(u.Position, new Vector2(hp.X * T, hp.Y * T))).Take(2).ToList();
            int holz = w.P1.Resources[Resource.Wood];
            // Wie der Spieler: Dorfbewohner wählen, im Baumenü D (Hafen), Linksklick auf den Strand
            w.Waehle(dorf);
            w.Call("LayoutButtons");
            var hafenTaste = w.Tasten().FirstOrDefault(t => t.Label == "D");
            if (hafenTaste.Label == null)
                verstoesse.Add($"{wer}: Dorfbewohner ohne Taste D für den Hafen (da: {string.Join(" ", w.Tasten().Select(t => t.Label))})");
            else
                w.Klick(hafenTaste.Rect.Center);
            if (!Equals(w.Get("placing"), BuildingType.Dock))
            {
                verstoesse.Add($"{wer}: nach Taste D Setzmodus {w.Get("placing") ?? "aus"}, erwartet Dock");
                w.Set("placing", BuildingType.Dock);
            }
            bool vorschauGruen = (bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(hp.X, hp.Y));
            // Den Strand so anklicken, wie er auf dem Bildschirm liegt (die Kamera zentriert kleine Karten)
            var strand = (Vector2)w.Call("WorldToScreen", new Vector2(hp.X * T + T / 2, hp.Y * T + T / 2));
            w.Klick(new Point((int)strand.X, (int)strand.Y));
            if (!map.Buildings.Any(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.Dock && b.X == hp.X && b.Y == hp.Y))
            {
                verstoesse.Add($"{wer}: Klick auf den Strand bei {hp} setzt keinen Hafen (Vorschau grün {vorschauGruen}, Meldung '{w.Get("hudMessage")}', Kamera {w.Get("cameraPosition")} Zoom {w.Get("cameraZoom")}, Zeiger auf {w.Get("mouseGridCell")})");
                if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Dock, new Vector2(hp.X, hp.Y), dorf))
                    return;
            }
            if (holz - w.P1.Resources[Resource.Wood] != 150)
                verstoesse.Add($"{wer}: Hafen kostete {holz - w.P1.Resources[Resource.Wood]} Holz, erwartet 150");
            var hafen = map.Buildings.Last(b => b.OwnerId == 0);
            if (hafen.Core.BuildingType != BuildingType.Dock || hafen.Type != "Hafen")
                verstoesse.Add($"{wer}: Baustelle ist {hafen.Type}/{hafen.Core.BuildingType}, erwartet Hafen/Dock");
            float bau = w.LaufeBis(() => hafen.IsComplete, 90f);
            if (!hafen.IsComplete)
            {
                var fuss = Zufuss(0);
                verstoesse.Add($"{wer}: Hafen bei {hp} nach {bau:0} s nicht fertig (Dorfbewohner: {string.Join(", ", dorf.Select(d => d.State + "@" + map.WorldToGrid(d.Position) + "/I" + InselVon(d)))}; Rand begehbar: {string.Join(" ", Enumerable.Range(-1, 5).SelectMany(x => Enumerable.Range(-1, 5).Select(y => (x, y))).Where(q => map.IsWalkable(hp.X + q.x, hp.Y + q.y)).Select(q => $"({hp.X + q.x},{hp.Y + q.y}) zu Fuß {fuss.Contains(new Point(hp.X + q.x, hp.Y + q.y))} Weg {map.FindPath(dorf[0].Position, map.GridToWorld(new Vector2(hp.X + q.x, hp.Y + q.y))).Count}"))})");
                return;
            }
            notiz.Add($"Hafen bei {hp} in {bau:0} s");
            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 3; y++)
                    if (map.IsWalkable(hp.X + x, hp.Y + y) || map.IsNavigable(hp.X + x, hp.Y + y))
                        verstoesse.Add($"{wer}: unter dem Hafen ist ({hp.X + x},{hp.Y + y}) begehbar oder befahrbar");

            // 3. Ausbildung: Q Transportschiff, W Kriegsschiff
            w.Set("selectedBuilding", hafen);
            w.Call("LayoutButtons");
            var tasten = w.Tasten().Select(t => t.Label).ToList();
            if (!tasten.Contains("Q") || !tasten.Contains("W"))
                verstoesse.Add($"{wer}: Tasten am Hafen {string.Join(" ", tasten)}, erwartet Q (Transportschiff) und W (Kriegsschiff)");
            Unit Ausbilden(Keys taste, UnitType typ, float sekunden)
            {
                int vor = map.Units.Count(u => u.Type == typ);
                Taste(taste);
                float t = w.LaufeBis(() => map.Units.Count(u => u.Type == typ) > vor, sekunden + 5f);
                var schiff = map.Units.LastOrDefault(u => u.Type == typ && u.OwnerId == 0);
                if (schiff == null || map.Units.Count(u => u.Type == typ) <= vor)
                {
                    var wartend = (System.Collections.IDictionary)w.Get("_waitingSpawn");
                    verstoesse.Add($"{wer}: {typ} nach {t:0} s nicht ausgebildet (Ausbildung {hafen.Training.Count}, Bevölkerung {w.P1.PopulationCount}/{w.P1.PopulationLimit}, Platz {w.Call("ShipSpawnCell", hafen) ?? "keiner"}, wartet {(wartend.Contains(hafen) ? wartend[hafen] : "-")}, Schiffe {string.Join(" ", map.Units.Where(u => u.IsShip).Select(u => $"{u.Type}@{map.WorldToGrid(u.Position)}"))})");
                    return null;
                }
                var c = map.WorldToGrid(schiff.Position);
                if (!map.IsNavigable((int)c.X, (int)c.Y))
                    verstoesse.Add($"{wer}: {typ} erscheint auf ({c.X},{c.Y}) - kein befahrbares Wasser");
                if (!schiff.IsShip)
                    verstoesse.Add($"{wer}: {typ} ist kein Schiff (IsShip)");
                notiz.Add($"{typ} {t:0} s");
                return schiff;
            }
            var faehre = Ausbilden(Keys.Q, UnitType.TransportShip, 46f);
            if (faehre == null) return;
            if (faehre.Core is not AoE.Core.Entities.TransportShip)
                verstoesse.Add($"{wer}: das Transportschiff ist im Kern {faehre.Core.GetType().Name}");

            // 4. Einsteigen: sechs Milizen, fünf passen hinein
            var milizen = Land(insel1, new Point(hp.X + 1, hp.Y + 1), 6).Select(p => Neu(UnitType.Militia, 0, p)).ToList();
            int bevoelkerung = w.P1.PopulationCount;
            w.Waehle(milizen);
            w.Call("IssueCommand", 0, new List<Unit>(milizen), map.WorldToGrid(faehre.Position));
            float ein = w.LaufeBis(() => faehre.Passengers.Count >= 5 && milizen.All(m => m.BoardShip == null), 60f);
            if (faehre.Passengers.Count != 5)
                verstoesse.Add($"{wer}: nach {ein:0} s {faehre.Passengers.Count} an Bord, erwartet 5 (Zustände: {string.Join(", ", milizen.Select(m => m.State + (m.BoardShip != null ? "+Bord" : "")))})");
            var draussen = milizen.Where(m => !faehre.Passengers.Contains(m)).ToList();
            if (draussen.Count != 1 || !map.Units.Contains(draussen[0]))
                verstoesse.Add($"{wer}: {draussen.Count} Milizen an Land, erwartet genau eine");
            if (!hud().Contains("Schiff voll"))
                verstoesse.Add($"{wer}: Meldung '{hud()}', erwartet 'Schiff voll ...' für die sechste");
            if (faehre.Passengers.Any(p => map.Units.Contains(p) || w.Auswahl().Contains(p)))
                verstoesse.Add($"{wer}: Passagiere stehen noch in der Einheitenliste oder Auswahl");
            if (w.P1.PopulationCount != bevoelkerung || faehre.Passengers.Any(p => !w.P1.Units.Contains(p)))
                verstoesse.Add($"{wer}: Bevölkerung {bevoelkerung} -> {w.P1.PopulationCount} - Passagiere zählen weiter");

            // 5. Spielstand: die Passagiere kommen an Bord zurück
            var stand = (SaveGame)w.Call("CaptureSave");
            var geladen = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize(stand)));
            var faehre2 = geladen.Map.Units.FirstOrDefault(u => u.Id == faehre.Id);
            if (faehre2 == null || faehre2.Passengers.Count != 5
                || faehre2.Passengers.Any(p => geladen.Map.Units.Contains(p))
                || geladen.P1.PopulationCount != w.P1.PopulationCount)
                verstoesse.Add($"{wer}: nach dem Laden {faehre2?.Passengers.Count} an Bord (erwartet 5), Bevölkerung {geladen.P1.PopulationCount} (erwartet {w.P1.PopulationCount})");

            // 6. Untergang (im geladenen Stand): alle an Bord ertrinken
            if (faehre2 != null)
            {
                int vorUntergang = geladen.P1.PopulationCount;
                var bord = faehre2.Passengers.ToList();
                faehre2.Health = 0;
                faehre2.State = AoE.Core.Entities.UnitState.Dead;
                geladen.LaufeBis(() => false, 0.1f);
                if (geladen.Map.Units.Contains(faehre2) || bord.Any(p => p.State != AoE.Core.Entities.UnitState.Dead)
                    || geladen.P1.PopulationCount != vorUntergang - 6)
                    verstoesse.Add($"{wer}: Untergang - Bevölkerung {vorUntergang} -> {geladen.P1.PopulationCount}, erwartet {vorUntergang - 6} (Schiff und fünf an Bord)");
            }

            // 7. Übersetzen: Linksklick des Schiffs auf die Gegnerinsel
            var ziel = Land(insel2, tc1, 1, zuFuss: false).First();
            w.Waehle(new List<Unit> { faehre });
            w.Call("IssueCommand", 0, new List<Unit> { faehre }, new Vector2(ziel.X, ziel.Y));
            if (faehre.UnloadAt == null)
            {
                var sc = map.WorldToGrid(faehre.Position);
                var seen = new HashSet<Point>(); var q = new Queue<Point>(); var s0 = new Point((int)sc.X, (int)sc.Y);
                if (map.IsNavigable(s0.X, s0.Y)) { seen.Add(s0); q.Enqueue(s0); }
                while (q.Count > 0) { var c = q.Dequeue(); foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var n = new Point(c.X + dx, c.Y + dy); if (map.IsNavigable(n.X, n.Y) && seen.Add(n)) q.Enqueue(n); } }
                int wasserGesamt = Enumerable.Range(0, map.Width).Sum(x => Enumerable.Range(0, map.Height).Count(y => map.IsNavigable(x, y)));
                verstoesse.Add($"{wer}: Klick auf die Gegnerinsel ({ziel}) - das Schiff plant keine Anlegestelle (Schiff bei {sc}, Hafen bei {hp}, erreicht {seen.Count} von {wasserGesamt} Wasserkacheln, Karte {map.Width}x{map.Height})");
            }
            var bord7 = faehre.Passengers.ToList();
            float fahrt = w.LaufeBis(() => faehre.Passengers.Count == 0, 240f);
            if (faehre.Passengers.Count > 0)
            {
                verstoesse.Add($"{wer}: nach {fahrt:0} s noch {faehre.Passengers.Count} an Bord (Schiff {faehre.State} bei {map.WorldToGrid(faehre.Position)}, Weg {faehre.Path.Count}, UnloadAt {faehre.UnloadAt}, Ziel {ziel}, abgesetzt: {string.Join(" ", bord7.Where(p => map.Units.Contains(p)).Select(p => map.WorldToGrid(p.Position)))})");
                Console.WriteLine("     Karte (Ziffer = Landmasse, . Wasser, H Hafen, T Gebäude, Z Ziel, S Schiff, W Wald, M Fels, G Gold):");
                var sz = map.WorldToGrid(faehre.Position);
                for (int y = 0; y < map.Height; y++)
                    Console.WriteLine("       " + new string(Enumerable.Range(0, map.Width).Select(x =>
                        x == ziel.X && y == ziel.Y ? 'Z' : new Vector2(x, y) == sz ? 'S'
                        : map.GetTile(x, y) is { } kt && !string.IsNullOrEmpty(kt.Building) ? (kt.Type == TileType.Water ? 'H' : 'T')
                        : map.GetTile(x, y) is { Type: TileType.Forest } ? 'W' : map.GetTile(x, y) is { Type: TileType.Mountain } ? 'M'
                        : map.GetTile(x, y) is { Type: TileType.GoldMine } ? 'G'
                        : map.LandRegion(x, y) is var r && r == 0 ? '.' : (char)('0' + r % 10)).ToArray()));
            }
            else
            {
                notiz.Add($"übergesetzt in {fahrt:0} s");
                var falsch = bord7.Where(p => !map.Units.Contains(p) || InselVon(p) != insel2).ToList();
                if (falsch.Count > 0)
                    verstoesse.Add($"{wer}: {falsch.Count} Abgesetzte nicht auf der Gegnerinsel {insel2} (Inseln {string.Join(",", bord7.Select(InselVon))})");
                var felder = bord7.Select(p => map.WorldToGrid(p.Position)).Distinct().Count();
                if (felder < bord7.Count)
                    verstoesse.Add($"{wer}: Abgesetzte stehen auf {felder} Kacheln für {bord7.Count} Einheiten");
            }
            // Nahkämpfer greifen kein Schiff an
            var gegnerSchiff = Neu(UnitType.TransportShip, 1, new Point((int)map.WorldToGrid(faehre.Position).X, (int)map.WorldToGrid(faehre.Position).Y));
            gegnerSchiff.Position = faehre.Position + new Vector2(T, 0);
            if (!map.IsNavigable((int)(gegnerSchiff.Position.X / T), (int)(gegnerSchiff.Position.Y / T)))
                gegnerSchiff.Position = faehre.Position;
            var nah = bord7.FirstOrDefault(p => map.Units.Contains(p));
            if (nah != null)
            {
                w.Call("AttackUnit", new List<Unit> { nah }, gegnerSchiff);
                if (nah.UnitTarget != null)
                    verstoesse.Add($"{wer}: eine Miliz (Nahkampf) greift ein Schiff an");
            }

            // 8. Kriegsschiff gegen einen Gegner am Ufer
            w.Waehle(new List<Unit>());
            w.Set("selectedBuilding", hafen);
            var krieg = Ausbilden(Keys.W, UnitType.WarShip, 60f);
            if (krieg != null)
            {
                if (krieg.Core is not AoE.Core.Entities.WarShip || krieg.AttackRange < 4)
                    verstoesse.Add($"{wer}: Kriegsschiff im Kern {krieg.Core.GetType().Name}, Reichweite {krieg.AttackRange}");
                // ein Gegner auf der eigenen Insel an der Küste nahe dem Hafen
                var kueste = Land(insel1, new Point(hp.X + 1, hp.Y + 1), 12)
                    .First(p => Enumerable.Range(-1, 3).Any(dx => Enumerable.Range(-1, 3).Any(dy => map.IsNavigable(p.X + dx, p.Y + dy))));
                var feind = Neu(UnitType.Militia, 1, kueste);
                int lp = feind.Health;
                w.Call("IssueCommand", 0, new List<Unit> { krieg }, new Vector2(kueste.X, kueste.Y));
                float kampf = w.LaufeBis(() => feind.Health < lp || feind.State == AoE.Core.Entities.UnitState.Dead, 40f);
                if (feind.Health >= lp && feind.State != AoE.Core.Entities.UnitState.Dead)
                    verstoesse.Add($"{wer}: das Kriegsschiff trifft den Gegner am Ufer in {kampf:0} s nicht (Ziel {krieg.UnitTarget != null}, {krieg.State})");
                else
                    notiz.Add($"Kriegsschiff trifft nach {kampf:0} s");
            }
            // Die Kriegsschiffe liegen jetzt vor der Gegnerküste und schössen in den nächsten Schritten
            // Häuser und Hafen der KI zusammen - sie verlassen die Karte, damit Fähre und Werft der KI
            // ungestört gemessen werden
            foreach (var k in map.Units.Where(u => u.OwnerId == 0 && u.Type == UnitType.WarShip).ToList())
                w.Call("DestroyUnit", k);

            // 9. Sammeln bleibt auf der eigenen Insel
            var gather = (TileMapGatherWorld)w.Get("gatherWorld");
            foreach (var res in new[] { Resource.Wood, Resource.Stone, Resource.Gold })
            {
                if (gather.FindNearestSource(new AoE.Core.Entities.Position(tc1.X, tc1.Y), res, 200) is { } q
                    && map.LandRegion(q.X, q.Y) != insel1)
                    verstoesse.Add($"{wer}: Sammeln von {res} führt auf Insel {map.LandRegion(q.X, q.Y)} statt der eigenen ({insel1})");
            }

            // 10. Fährdienst der KI: Angriffsbefehl auf die Gegnerinsel -> Schiff, absetzen, weiter
            var bruecke = w.KiBruecke(0);
            bruecke.UseFerry = true;
            var fahrLog = new List<string>();
            bruecke.Ferry.Log = s => fahrLog.Add(s);
            var welle = Land(insel1, new Point(hp.X + 1, hp.Y + 1), 3).Select(p => Neu(UnitType.Militia, 0, p)).ToList();
            foreach (var m in welle)
                bruecke.Attack(m.Id.GetHashCode(), tc2.X, tc2.Y);
            if (bruecke.Ferry.Waiting != 3)
                verstoesse.Add($"{wer}: Fährdienst - {bruecke.Ferry.Waiting} warten, erwartet 3");
            float takt = 0f;
            float ueber = w.LaufeBis(() =>
            {
                takt += 1f / 60f;
                if (takt >= 0.5f) { takt = 0f; bruecke.Ferry.Tick(0.5f); }
                return Angekommen();
            }, 300f);
            // Alle Überlebenden sind drüben, mindestens zwei (eine Miliz kann unterwegs fallen - Raubtiere,
            // Soldaten der KI)
            bool Angekommen() => welle.Count(m => map.Units.Contains(m) && InselVon(m) == insel2) >= 2
                                 && welle.All(m => m.State == AoE.Core.Entities.UnitState.Dead || map.Units.Contains(m) && InselVon(m) == insel2);
            if (!Angekommen())
            {
                verstoesse.Add($"{wer}: Fährdienst - nach {ueber:0} s sind {welle.Count(m => map.Units.Contains(m) && InselVon(m) == insel2)} von 3 auf der Gegnerinsel (Schiff {faehre.State} bei {map.WorldToGrid(faehre.Position)}, an Bord {faehre.Passengers.Count}, warten {bruecke.Ferry.Waiting}; Inseln zu Beginn {insel1}/{insel2}, jetzt {map.LandRegion(tc1.X, tc1.Y)}/{map.LandRegion(tc2.X, tc2.Y)}; Einheiten: {string.Join("; ", welle.Select(m => $"{m.State} {map.WorldToGrid(m.Position)} Insel {InselVon(m)} in Liste {map.Units.Contains(m)} Bord {m.BoardShip != null} LP {m.Health} braucht Fähre {bruecke.Ferry.NeedsFerry(m, tc2.X, tc2.Y)}"))})");
                Console.WriteLine("     Karte (Ziffer = Landmasse, . Wasser, H Hafen, T Gebäude, m Miliz der Welle):");
                for (int y = 0; y < map.Height; y++)
                    Console.WriteLine("       " + new string(Enumerable.Range(0, map.Width).Select(x =>
                        welle.Any(m => map.WorldToGrid(m.Position) == new Vector2(x, y)) ? 'm'
                        : map.GetTile(x, y) is { } kt && !string.IsNullOrEmpty(kt.Building) ? (kt.Type == TileType.Water ? 'H' : 'T')
                        : map.LandRegion(x, y) is var r && r == 0 ? '.' : (char)('0' + r % 10)).ToArray()));
                foreach (var zeile in fahrLog.TakeLast(25))
                    Console.WriteLine("     " + zeile);
            }
            else
                notiz.Add($"KI-Fähre {ueber:0} s");

            // 11. Die KI baut selbst Hafen und zwei Transportschiffe (Spieler 2). Die Milizen des Spielers
            //     aus dem Übersetzen und der Fähre stehen auf der Gegnerinsel und rissen Häuser und Hafen
            //     der KI ein - sie verlassen die Karte, damit der Schritt nur die Werft misst
            foreach (var m in map.Units.Where(u => u.OwnerId == 0 && !u.IsShip && InselVon(u) == insel2).ToList())
                w.Call("DestroyUnit", m);
            foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
                w.P2.Resources.Add(r, 5000);
            foreach (var p in Land(insel2, tc2, 12).Take(8))
                Neu(UnitType.Villager, 1, p);
            var ki = w.KiBruecke(1);
            ki.UseFerry = true;
            var werftLog = new List<string>();
            ki.Ferry.Log = s => werftLog.Add(s);
            takt = 0f;
            float werft = w.LaufeBis(() =>
            {
                takt += 1f / 60f;
                if (takt >= 0.5f) { takt = 0f; ki.Ferry.Tick(0.5f); }
                return map.Units.Count(u => u.OwnerId == 1 && u.Type == UnitType.TransportShip) >= 2;
            }, 300f);
            var kiHafen = map.Buildings.FirstOrDefault(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.Dock);
            int kiSchiffe = map.Units.Count(u => u.OwnerId == 1 && u.Type == UnitType.TransportShip);
            if (kiHafen == null || kiSchiffe < 2)
            {
                var wartend = (System.Collections.IDictionary)w.Get("_waitingSpawn");
                verstoesse.Add($"{wer}: KI nach {werft:0} s - Hafen {(kiHafen == null ? "fehlt" : kiHafen.IsComplete ? "fertig" : "im Bau")}"
                    + $"{(kiHafen != null ? $" bei ({kiHafen.X},{kiHafen.Y}), Ausbildung {kiHafen.Training.Count}, Platz {w.Call("ShipSpawnCell", kiHafen) ?? "keiner"}, wartet {(wartend.Contains(kiHafen) ? wartend[kiHafen] : "-")}" : "")}"
                    + $", {kiSchiffe} Transportschiffe (erwartet 2); Bevölkerung {w.P2.PopulationCount}/{w.P2.PopulationLimit}, Holz {w.P2.Resources[Resource.Wood]}"
                    + $"; Schiffe: {string.Join(" ", map.Units.Where(u => u.IsShip).Select(u => $"{u.Type}/{u.OwnerId}@{map.WorldToGrid(u.Position)}"))}"
                    + $"; Hafen Spieler 2: {map.Buildings.Count(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.Dock)}"
                    + $"; Häuser zu Beginn {hausStart}; jetzt P2: {HausListe(1)}");
                foreach (var zeile in werftLog.TakeLast(12))
                    Console.WriteLine("     " + zeile);
            }
            else
            {
                notiz.Add($"KI-Werft {werft:0} s");
                if (Math.Abs(kiHafen.X - tc2.X) > AgeOfEvolutions.Core.AI.AiFerry.DOCK_SEARCH_RADIUS + 3
                    || Math.Abs(kiHafen.Y - tc2.Y) > AgeOfEvolutions.Core.AI.AiFerry.DOCK_SEARCH_RADIUS + 3)
                    verstoesse.Add($"{wer}: KI-Hafen bei ({kiHafen.X},{kiHafen.Y}) weit weg vom Stadtzentrum {tc2}");
            }
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}");
    }
}
