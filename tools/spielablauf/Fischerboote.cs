using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;
using BuildingType = AoE.Core.Entities.BuildingType;

/// <summary>
/// Gruppe fischerboot (Nutzer 2026-12-16: „wurden die fischer boote schon realisiert“ → „bitte dann
/// gleich Einbauen und Testen“), auf der Wiking-Karte: der fertige Hafen bildet mit Taste E ein
/// Fischerboot aus (75 Holz), ein Linksklick des Boots auf einen Fischschwarm schickt es fangen; es
/// bleibt dabei immer auf befahrbarem Wasser, fängt 15 Nahrung in rund 30 s, liefert sie am Hafen ab
/// und fährt von selbst zurück; ist der Schwarm leer, nimmt es den nächsten im selben Gewässer.
/// Der Auftrag samt Traglast 15 übersteht Speichern und Laden. Die KI bildet am Hafen mit Fisch
/// Fischerboote aus und schickt sie fischen.
/// </summary>
static class Fischerboote
{
    public static void Pruefen(List<string> verstoesse)
    {
        string wer = "Fischerboot";
        int vorher = verstoesse.Count;
        var notiz = new List<string>();
        const int bw = 2406, bh = 1353;
        TileMap.TestNoFog = true;
        try
        {
            var w = new Welt(MapSize.Test, 1f, MapStyle.Wiking);
            w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
            w.Set("cameraZoom", 1f);
            w.Set("cameraPosition", Vector2.Zero);
            var map = w.Map;
            foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            {
                w.P1.Resources.Add(r, 5000);
                w.P2.Resources.Add(r, 5000);
            }
            var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
            void Taste(Keys k)
            {
                var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                          ButtonState.Released, ButtonState.Released, ButtonState.Released);
                w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
                w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
            }

            // Häuser: je Spieler vier, irgendwo auf Land (für die Bevölkerung zählt der Ort nicht)
            foreach (int owner in new[] { 0, 1 })
            {
                int gebaut = 0;
                for (int x = 0; x < map.Width && gebaut < 4; x++)
                    for (int y = 0; y < map.Height && gebaut < 4; y++)
                        if (map.CanPlaceBuilding(x, y, 2))
                        {
                            map.AddBuilding(x, y, "Haus", owner, 2);
                            gebaut++;
                        }
            }
            w.Call("UpdatePopulationLimits");

            // Ein fertiger Hafen je Spieler am Ufer der Startinsel, mit Fisch im Gewässer davor
            Building Hafen(int owner)
            {
                var tc = map.Buildings.First(b => b.OwnerId == owner && b.Core.BuildingType == BuildingType.TownCenter);
                int insel = map.LandRegion(tc.X + tc.Width / 2, tc.Y + tc.Height / 2);
                var kandidaten = new List<(int X, int Y, int D)>();
                for (int x = 0; x < map.Width - 2; x++)
                    for (int y = 0; y < map.Height - 2; y++)
                    {
                        if (!map.CanPlaceDock(x, y, 3)) continue;
                        bool amUfer = false;
                        for (int dx = -1; dx <= 3 && !amUfer; dx++)
                            for (int dy = -1; dy <= 3 && !amUfer; dy++)
                                amUfer = map.IsWalkable(x + dx, y + dy) && map.LandRegion(x + dx, y + dy) == insel;
                        if (!amUfer) continue;
                        int d = (x - tc.X) * (x - tc.X) + (y - tc.Y) * (y - tc.Y);
                        kandidaten.Add((x, y, d));
                    }
                foreach (var k in kandidaten.OrderBy(k => k.D))
                {
                    map.ClearFish(k.X, k.Y, 3);
                    var h = map.AddBuilding(k.X, k.Y, "Hafen", owner, 3);
                    if (Rand(h).Any(c => ((BoatGatherWorld)w.Prop("BoatWorld"))
                            .FindNearestSource(new AoE.Core.Entities.Position(c.X, c.Y), Resource.Food, 40) != null))
                        return h;
                    map.RemoveBuilding(h);
                }
                return null;
            }
            IEnumerable<Point> Rand(Building b)
            {
                for (int x = b.X - 1; x <= b.X + b.Width; x++)
                    for (int y = b.Y - 1; y <= b.Y + b.Height; y++)
                        if ((x == b.X - 1 || x == b.X + b.Width || y == b.Y - 1 || y == b.Y + b.Height) && map.IsNavigable(x, y))
                            yield return new Point(x, y);
            }
            var hafen = Hafen(0);
            if (hafen == null)
            {
                verstoesse.Add($"{wer}: kein Hafenplatz mit Fisch am Ufer der Startinsel");
                return;
            }
            notiz.Add($"Hafen bei ({hafen.X},{hafen.Y})");

            // 1. Ausbildung: Taste E am Hafen, 75 Holz, nach höchstens 40 s auf dem Wasser
            w.Waehle(new List<Unit>());
            w.Set("selectedBuilding", hafen);
            w.Call("LayoutButtons");
            var tasten = w.Tasten().Select(t => t.Label).ToList();
            if (!tasten.Contains("E"))
                verstoesse.Add($"{wer}: Tasten am Hafen {string.Join(" ", tasten)}, erwartet E (Fischerboot)");
            int holz = w.P1.Resources[Resource.Wood];
            Taste(Keys.E);
            if (holz - w.P1.Resources[Resource.Wood] != 75)
                verstoesse.Add($"{wer}: Ausbildung kostete {holz - w.P1.Resources[Resource.Wood]} Holz, erwartet 75");
            float aus = w.LaufeBis(() => map.Units.Any(u => u.OwnerId == 0 && u.Type == UnitType.FishingBoat), 45f);
            var boot = map.Units.FirstOrDefault(u => u.OwnerId == 0 && u.Type == UnitType.FishingBoat);
            if (boot == null)
            {
                verstoesse.Add($"{wer}: nach {aus:0} s kein Fischerboot (Ausbildung {hafen.Training.Count}, Bevölkerung {w.P1.PopulationCount}/{w.P1.PopulationLimit})");
                return;
            }
            notiz.Add($"ausgebildet in {aus:0} s");
            if (aus < 38f || aus > 42f)
                verstoesse.Add($"{wer}: Ausbildung dauerte {aus:0.0} s, erwartet 40 s");
            if (boot.Core is not AoE.Core.Entities.FishingBoat || !boot.IsShip)
                verstoesse.Add($"{wer}: Kern {boot.Core.GetType().Name}, IsShip {boot.IsShip}");
            bool Nass(Unit u)
            {
                var c = map.WorldToGrid(u.Position);
                return map.IsNavigable((int)c.X, (int)c.Y) || map.GetTile((int)c.X, (int)c.Y) is { Type: TileType.Water };
            }
            if (!Nass(boot))
                verstoesse.Add($"{wer}: das Boot erscheint an Land bei {map.WorldToGrid(boot.Position)}");
            // Frisch ausgebildet fährt es von selbst zum nächsten Schwarm (der Hafen hat Fisch vor sich)
            if (boot.Job is not { Resource: Resource.Food, Capacity: 15 })
                verstoesse.Add($"{wer}: nach der Ausbildung kein Fangauftrag (Auftrag {boot.Job?.Resource}, Zustand {boot.State})");

            // 2. Der nächste Schwarm im Gewässer des Boots - per Linksklick wie der Spieler
            //    lieber einer mindestens 6 Kacheln entfernt, damit die Fahrt etwas prüft
            var bootZelle = map.WorldToGrid(boot.Position);
            int gewaesser = map.WaterRegion((int)bootZelle.X, (int)bootZelle.Y);
            var schwaerme = new List<AoE.Core.Entities.Position>();
            for (int x = 0; x < map.Width; x++)
                for (int y = 0; y < map.Height; y++)
                    if (map.GetTile(x, y) is { Food: FoodSource.Fish, ResourceAmount: > 0 } && map.IsNavigable(x, y)
                        && map.WaterRegion(x, y) == gewaesser)
                        schwaerme.Add(new AoE.Core.Entities.Position(x, y));
            float Abstand(AoE.Core.Entities.Position p) => Vector2.Distance(new Vector2(p.X, p.Y), bootZelle);
            AoE.Core.Entities.Position? schwarm = schwaerme.Where(p => Abstand(p) >= 6f && Abstand(p) <= 20f).OrderBy(Abstand)
                .Cast<AoE.Core.Entities.Position?>().FirstOrDefault()
                ?? schwaerme.OrderBy(Abstand).Cast<AoE.Core.Entities.Position?>().FirstOrDefault();
            if (schwarm is not { } fisch)
            {
                verstoesse.Add($"{wer}: kein Schwarm im Gewässer des Boots");
                return;
            }
            w.Waehle(new List<Unit> { boot });
            w.Linksklick(map.GridToWorld(new Vector2(fisch.X, fisch.Y)));
            if (boot.Job == null)
            {
                verstoesse.Add($"{wer}: Linksklick auf den Schwarm {fisch} gibt dem Boot keinen Auftrag (Zustand {boot.State}, Meldung '{w.Get("hudMessage")}')");
                w.Call("IssueCommand", 0, new List<Unit> { boot }, new Vector2(fisch.X, fisch.Y));
                if (boot.Job == null)
                    return;
            }
            if (boot.Job.Resource != Resource.Food || boot.Job.Source != fisch || boot.Job.Capacity != 15)
                verstoesse.Add($"{wer}: Auftrag {boot.Job.Resource} an {boot.Job.Source} mit Traglast {boot.Job.Capacity}, erwartet Nahrung an {fisch} mit 15");

            // 3. Hinfahren und fangen - immer auf dem Wasser
            bool anLand = false;
            float hin = w.LaufeBis(() => { anLand |= !Nass(boot); return boot.Job is { Phase: GatherPhase.Gathering }; }, 90f);
            if (boot.Job is not { Phase: GatherPhase.Gathering })
            {
                verstoesse.Add($"{wer}: nach {hin:0} s fängt das Boot nicht (Zustand {boot.State}, Phase {boot.Job?.Phase}, bei {map.WorldToGrid(boot.Position)}, Schwarm {fisch})");
                return;
            }
            var amSchwarm = map.WorldToGrid(boot.Position);
            if (Math.Abs(amSchwarm.X - fisch.X) > 1 || Math.Abs(amSchwarm.Y - fisch.Y) > 1)
                verstoesse.Add($"{wer}: das Boot fängt bei {amSchwarm}, nicht am Schwarm {fisch}");
            notiz.Add($"Schwarm {fisch} ({Abstand(fisch):0.0} Kacheln) nach {hin:0} s");

            // 4. 15 Fisch in rund 30 s (0,33 je Sekunde mal 1,5), dann zum Hafen, abliefern. Liegt der
            //    Fangplatz direkt am Hafen, liefert das Boot im selben Bild ab und fängt weiter - darum
            //    zählt der Zuwachs an Nahrung, nicht die Phase
            int nahrung = w.P1.Resources[Resource.Food];
            int schwarmVorher = map.GetTile(fisch.X, fisch.Y).ResourceAmount;
            float fang = w.LaufeBis(() => { anLand |= !Nass(boot); return boot.Job is not { Phase: GatherPhase.Gathering } || w.P1.Resources[Resource.Food] > nahrung; }, 60f);
            if (w.P1.Resources[Resource.Food] == nahrung && (boot.Job?.Phase != GatherPhase.ToDropOff || boot.Job.Carrying != 15))
                verstoesse.Add($"{wer}: nach {fang:0} s Phase {boot.Job?.Phase}, Traglast {boot.Job?.Carrying}, erwartet ToDropOff mit 15");
            else if (fang < 26f || fang > 36f)
                verstoesse.Add($"{wer}: 15 Fisch in {fang:0.0} s, erwartet rund 30 s");
            notiz.Add($"15 Fisch in {fang:0} s");
            float heim = w.LaufeBis(() => { anLand |= !Nass(boot); return w.P1.Resources[Resource.Food] > nahrung; }, 90f);
            int geliefert = w.P1.Resources[Resource.Food] - nahrung;
            int verlor = schwarmVorher - map.GetTile(fisch.X, fisch.Y).ResourceAmount;
            if (verlor < 15 || verlor > 16)
                verstoesse.Add($"{wer}: der Schwarm verlor {verlor} bis zur Abgabe, erwartet 15 (höchstens 1 mehr, wenn das Boot im selben Bild weiterfängt)");
            if (geliefert != 15)
                verstoesse.Add($"{wer}: abgeliefert {geliefert} nach {heim:0} s, erwartet 15 (Phase {boot.Job?.Phase}, bei {map.WorldToGrid(boot.Position)}, Abgabe {boot.Job?.DropOff})");
            else
            {
                notiz.Add($"abgeliefert nach {heim:0} s");
                var ab = map.WorldToGrid(boot.Position);
                bool amHafen = ab.X >= hafen.X - 1 && ab.X <= hafen.X + hafen.Width && ab.Y >= hafen.Y - 1 && ab.Y <= hafen.Y + hafen.Height;
                if (!amHafen)
                    verstoesse.Add($"{wer}: abgeliefert bei {ab}, nicht am Hafen ({hafen.X},{hafen.Y})");
            }
            // ... und zurück an den Schwarm, von selbst
            float zurueck = w.LaufeBis(() => { anLand |= !Nass(boot); return boot.Job is { Phase: GatherPhase.Gathering }; }, 90f);
            if (boot.Job is not { Phase: GatherPhase.Gathering } || boot.Job.Source != fisch)
                verstoesse.Add($"{wer}: nach dem Abliefern nicht zurück am Schwarm ({zurueck:0} s, Phase {boot.Job?.Phase}, Quelle {boot.Job?.Source})");
            if (anLand)
                verstoesse.Add($"{wer}: das Boot war unterwegs auf einer Landkachel");

            // 5. Speichern und Laden: Auftrag und Traglast 15 bleiben
            w.LaufeBis(() => boot.Job is { Carrying: >= 11 }, 30f);
            int traglast = boot.Job?.Carrying ?? -1;
            var stand = (SaveGame)w.Call("CaptureSave");
            var geladen = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize(stand)));
            var boot2 = geladen.Map.Units.FirstOrDefault(u => u.Id == boot.Id);
            if (boot2 == null || boot2.Type != UnitType.FishingBoat)
                verstoesse.Add($"{wer}: nach dem Laden kein Fischerboot {boot.Id}");
            else if (boot2.Job is not { } j2 || j2.Capacity != 15 || j2.Carrying != traglast || j2.Source != fisch)
                verstoesse.Add($"{wer}: geladen Auftrag {boot2.Job?.Phase} Traglast {boot2.Job?.Carrying}/{boot2.Job?.Capacity} an {boot2.Job?.Source}, erwartet {traglast}/15 an {fisch}");
            else
            {
                int n2 = geladen.P1.Resources[Resource.Food];
                geladen.LaufeBis(() => geladen.P1.Resources[Resource.Food] > n2, 90f);
                if (geladen.P1.Resources[Resource.Food] - n2 != 15)
                    verstoesse.Add($"{wer}: geladen abgeliefert {geladen.P1.Resources[Resource.Food] - n2}, erwartet 15 (mehr als 10 trotz Laden)");
                else
                    notiz.Add("Laden ok");
            }

            // 6. Schwarm leer: das Boot nimmt den nächsten im selben Gewässer
            var tile = map.GetTile(fisch.X, fisch.Y);
            w.LaufeBis(() => boot.Job is { Phase: GatherPhase.Gathering }, 90f);
            int rest = tile.ResourceAmount;
            tile.ResourceAmount = 0;   // nur zum Suchen: welcher Schwarm wäre der nächste?
            var naechster = ((BoatGatherWorld)w.Prop("BoatWorld")).FindNearestSource(fisch, Resource.Food, 8);
            tile.ResourceAmount = rest > 0 ? 1 : 0;
            w.LaufeBis(() => boot.Job == null || boot.Job.Source != fisch, 20f);
            if (naechster is { } nf)
            {
                if (boot.Job == null || boot.Job.Source == fisch)
                    verstoesse.Add($"{wer}: Schwarm leer - das Boot nimmt keinen neuen (Auftrag {boot.Job?.Phase} an {boot.Job?.Source}, erwartet einen Schwarm wie {nf})");
                else if (map.GetTile(boot.Job.Source.X, boot.Job.Source.Y) is not { Food: FoodSource.Fish })
                    verstoesse.Add($"{wer}: neuer Auftrag an {boot.Job.Source} ist kein Fisch");
                else
                    notiz.Add($"nächster Schwarm {boot.Job.Source}");
            }
            else
                notiz.Add("kein zweiter Schwarm in Reichweite");

            // 7. Ein Klick des Boots aufs Land ist ein Fahrbefehl ohne Fang
            var land = map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
            w.Call("IssueCommand", 0, new List<Unit> { boot }, new Vector2(land.X, land.Y));
            if (boot.Job != null)
                verstoesse.Add($"{wer}: ein Klick aufs Land lässt dem Boot den Fangauftrag ({boot.Job.Phase})");

            // 8. KI: Hafen mit Fisch - sie bildet Fischerboote aus und schickt sie fischen
            var kiHafen = Hafen(1);
            if (kiHafen == null)
                notiz.Add("KI: kein Hafenplatz mit Fisch");
            else
            {
                var fahre = w.KiBruecke(1).Ferry;
                int kiNahrung = w.P2.Resources[Resource.Food];
                for (int s = 0; s < 360 && !map.Units.Any(u => u.OwnerId == 1 && u.Type == UnitType.FishingBoat && u.Job != null); s++)
                {
                    fahre.Tick(1f);
                    w.LaufeBis(() => false, 1f);
                }
                var kiBoote = map.Units.Where(u => u.OwnerId == 1 && u.Type == UnitType.FishingBoat).ToList();
                if (kiBoote.Count == 0)
                    verstoesse.Add($"{wer}: die KI bildet am Hafen ({kiHafen.X},{kiHafen.Y}) kein Fischerboot aus (Schiffe {string.Join(" ", map.Units.Where(u => u.OwnerId == 1 && u.IsShip).Select(u => u.Type))})");
                else if (!kiBoote.Any(b => b.Job != null))
                    verstoesse.Add($"{wer}: die KI schickt ihre {kiBoote.Count} Fischerboote nicht fischen ({string.Join(" ", kiBoote.Select(b => b.State))})");
                else
                {
                    for (int s = 0; s < 120 && w.P2.Resources[Resource.Food] <= kiNahrung; s++)
                    {
                        fahre.Tick(1f);
                        w.LaufeBis(() => false, 1f);
                    }
                    if (w.P2.Resources[Resource.Food] <= kiNahrung)
                        verstoesse.Add($"{wer}: die Fischerboote der KI liefern in 120 s nichts ab");
                    else
                        notiz.Add($"KI: {kiBoote.Count} Boot(e), +{w.P2.Resources[Resource.Food] - kiNahrung} Nahrung");
                }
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
