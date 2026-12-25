using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using AgeProgress = AoE.Core.Economy.AgeProgress;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // B2 (Nutzer 2026-11-08: „wenn ein oder mehrere Dorfbewohner ausgewählt ist und man ein
    // Transportschiff anklickt, soll nicht das Schiff ausgewählt werden sondern die Dorfbewohner
    // sollen an board gehen. Nur wenn keine Dorfbewohner ausgewählt sind, kann das Schiff mit
    // links klick ausgewählt werden.“): Linksklick aufs eigene Transportschiff — mit
    // ausgewählten Landeinheiten steigen sie ein, ohne Auswahl wird das Schiff gewählt.
    internal static void Schiffsklick(List<string> verstoesse)
    {
        string wer = "Schiffsklick";
        int vorher = verstoesse.Count;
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
        TileMap.TestNoFog = true;
        try
        {
            // Hafen und Dorfbewohner auf der Startinsel (wie Anlegen): auf einer fremden
            // Insel kämen die Bausoldaten nie an; Raubtiere in der Nähe töten sie (wie Anlegen)
            var tcB = map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
            var tcPos = new Point(tcB.X + tcB.Width / 2, tcB.Y + tcB.Height / 2);
            var insel = map.LandRegion(tcPos.X, tcPos.Y);
            var raubtiere = (int x, int y) =>
            {
                for (int dx = -12; dx <= 12; dx++)
                    for (int dy = -12; dy <= 12; dy++)
                        if (map.IsLivePredator(x + dx, y + dy))
                            return true;
                return false;
            };
            var hafenKandidaten = new List<Point>();
            for (int x = 0; x < map.Width; x++)
                for (int y = 0; y < map.Height; y++)
                {
                    if (map.LandRegion(x, y) != insel || !map.IsWalkable(x, y))
                        continue;
                    if (Math.Max(Math.Abs(x - tcPos.X), Math.Abs(y - tcPos.Y)) > 20)
                        continue;
                    if (raubtiere(x, y))
                        continue;
                    if (!(bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(x, y)))
                        continue;
                    hafenKandidaten.Add(new Point(x, y));
                }
            hafenKandidaten.Sort((a, b) =>
                Math.Max(Math.Abs(a.X - tcPos.X), Math.Abs(a.Y - tcPos.Y)).CompareTo(
                Math.Max(Math.Abs(b.X - tcPos.X), Math.Abs(b.Y - tcPos.Y))));
            Point? hafenKachel = hafenKandidaten.FirstOrDefault() is { } hk ? hk : null;
            if (hafenKachel == null)
            {
                verstoesse.Add($"{wer}: kein Hafen-Platz auf der Startinsel");
                return;
            }
            var dorf = w.Dorfbewohner()
                .Where(u => u.OwnerId == 0
                    && map.LandRegion((int)map.WorldToGrid(u.Position).X, (int)map.WorldToGrid(u.Position).Y) == insel)
                .OrderBy(u => Vector2.Distance(u.Position, new Vector2(hafenKachel.Value.X * T, hafenKachel.Value.Y * T)))
                .Take(2).ToList();
            if (dorf.Count < 2)
            {
                Console.WriteLine($"      {wer}: nicht genug Dorfbewohner auf der Startinsel - übersprungen");
                return;
            }
            w.Waehle(dorf);
            if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Dock, new Vector2(hafenKachel.Value.X, hafenKachel.Value.Y), dorf))
            {
                verstoesse.Add($"{wer}: der Hafen lässt sich nicht bauen");
                return;
            }
            var hafenB = map.Buildings.Last(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.Dock);
            w.LaufeBis(() => hafenB.IsComplete, 90f);
            if (!hafenB.IsComplete)
            {
                verstoesse.Add($"{wer}: der Hafen ist nach 90 s nicht fertig");
                return;
            }
            if (!(bool)w.Call("TrainSoldierForOwner", 0, hafenB, UnitType.TransportShip))
            {
                verstoesse.Add($"{wer}: das Transportschiff lässt sich nicht ausbilden");
                return;
            }
            w.LaufeBis(() => map.Units.Any(u => u.Type == UnitType.TransportShip && u.OwnerId == 0), 60f);
            var schiff = map.Units.LastOrDefault(u => u.Type == UnitType.TransportShip && u.OwnerId == 0);
            if (schiff == null)
            {
                verstoesse.Add($"{wer}: das Transportschiff erscheint nicht");
                return;
            }

            // 1) Dorfbewohner auswählen und links aufs Schiff klicken: er steigt ein,
            //    die Auswahl bleibt beim Dorfbewohner (nicht das Schiff)
            var schiffK = map.WorldToGrid(schiff.Position);
            Point? dorfKachel = null;
            for (int x = 0; x < map.Width && dorfKachel == null; x++)
                for (int y = 0; y < map.Height && dorfKachel == null; y++)
                {
                    if (map.LandRegion(x, y) != insel || !map.IsWalkable(x, y))
                        continue;
                    if (map.GetTile(x, y) is not { ResourceType: null, Building: null })
                        continue;
                    if (map.Units.Any(u => !u.IsShip && map.WorldToGrid(u.Position) == new Vector2(x, y)))
                        continue;
                    float dist = Math.Max(Math.Abs(x - schiffK.X), Math.Abs(y - schiffK.Y));
                    if (dist < 3f || dist > 6f)
                        continue;
                    dorfKachel = new Point(x, y);
                }
            if (dorfKachel == null)
            {
                verstoesse.Add($"{wer}: kein Landkacheln-Ring 3–6 Kacheln um das Schiff gefunden");
                return;
            }
            var d = map.AddUnit(UnitType.Villager, dorfKachel.Value.X, dorfKachel.Value.Y, 0);
            w.P1.AddUnit(d);
            w.Waehle(new List<Unit> { d });
            w.Linksklick(schiff.Position);
            var auswahl1 = w.Auswahl();
            if (auswahl1.Count != 1 || auswahl1[0] != d)
                verstoesse.Add($"{wer}: Linksklick aufs Schiff mit Dorfbewohner-Auswahl wählt das Schiff aus ({auswahl1.Count} in der Auswahl)");
            if (d.BoardShip != schiff)
                verstoesse.Add($"{wer}: der Dorfbewohner geht nicht an Bord (BoardShip {(d.BoardShip != null ? "gesetzt" : "leer")})");
            w.LaufeBis(() => schiff.Passengers.Contains(d), 120f);
            if (!schiff.Passengers.Contains(d))
                verstoesse.Add($"{wer}: nach dem Linksklick ist der Dorfbewohner in 120 s nicht an Bord ({d.State})");
            else
                Console.WriteLine($"  ok  {wer}: Linksklick aufs Schiff mit Dorfbewohner-Auswahl = an Bord gehen, die Auswahl bleibt beim Dorfbewohner");

            // 1b) Bugliste 2026-12-23: Klick mit dem beladenen Schiff auf ein feindliches Gebäude - es fährt hin
            //     und merkt sich eine Anlegestelle, statt stehen zu bleiben
            var feind = map.Buildings.First(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.TownCenter);
            w.Call("IssueCommand", 0, new List<Unit> { schiff }, new Vector2(feind.X + 1, feind.Y + 1));
            if (schiff.UnloadAt == null || schiff.State != UnitState.Moving || schiff.AttackTarget != null)
                verstoesse.Add($"{wer}: das beladene Schiff fährt beim Klick auf ein feindliches Gebäude nicht hin ({schiff.State}, Anlegestelle {schiff.UnloadAt})");
            else
                Console.WriteLine($"  ok  {wer}: beladenes Schiff fährt beim Klick auf ein feindliches Gebäude an die Küste");
            w.Call("IssueCommand", 0, new List<Unit> { schiff }, map.WorldToGrid(schiff.Position));

            // 2) Ohne Auswahl: Linksklick aufs Schiff wählt es aus
            w.Waehle(new List<Unit>());
            w.Linksklick(schiff.Position);
            var auswahl2 = w.Auswahl();
            if (auswahl2.Count != 1 || auswahl2[0] != schiff)
                verstoesse.Add($"{wer}: ohne Auswahl wählt der Linksklick das Schiff nicht aus ({auswahl2.Count} in der Auswahl)");
            else
                Console.WriteLine($"  ok  {wer}: ohne Auswahl wählt der Linksklick das Schiff aus");

            if (verstoesse.Count == vorher)
                Console.WriteLine($"  ok  {wer}: alles nach Nutzerwille (2026-11-08)");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }
}
