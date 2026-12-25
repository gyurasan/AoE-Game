using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Age = AoE.Core.Economy.Age;
using AgeProgress = AoE.Core.Economy.AgeProgress;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

static partial class Pruefungen
{
    // Zeitalter (C4): die Taste „A" in der Leiste startet im Stadtzentrum den
    // Aufstieg und bezahlt sofort; solange er läuft, bildet das Stadtzentrum nicht
    // aus, danach wieder. Nach 130 s gilt die Feudalzeit; ab der Imperialzeit gibt es
    // die Taste nicht mehr.
    internal static void Zeitalter(List<string> verstoesse)
    {
        const string wer = "Zeitalter";
        var w = new Welt();
        int vorher = verstoesse.Count;
        w.Set("screenBounds", new Rectangle(0, 0, 2406, 1353));
        w.Call("UpdateAges", 0f);   // bricht mit klarer Meldung ab, wenn es sie nicht gibt
        var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
            ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
        w.P1.Resources.Add(Resource.Food, 600);      // 800: Aufstieg (500) und ein Dorfbewohner

        w.Waehle(new List<Unit>());
        w.Call("SelectBuilding", w.Map.Buildings.First(b => b.OwnerId == 0 && b.Type == "Stadtzentrum"));
        w.Call("LayoutButtons");
        var a = w.Tasten().FirstOrDefault(t => t.Label == "A");
        if (a.Label == null)
        {
            verstoesse.Add($"{wer}: keine Taste A in der Leiste");
            return;
        }
        int nahrung = w.P1.Resources[Resource.Food];
        w.Klick(a.Rect.Center);
        if (ages.Target != Age.Feudal)
            verstoesse.Add($"{wer}: Klick auf A - kein Aufstieg in die Feudalzeit (Ziel {ages.Target?.ToString() ?? "keins"})");
        if (w.P1.Resources[Resource.Food] != nahrung - 500)
            verstoesse.Add($"{wer}: Nahrung {nahrung} -> {w.P1.Resources[Resource.Food]}, erwartet 500 weniger");

        // Während des Aufstiegs wartet die Ausbildung
        int dorf = w.Dorfbewohner().Count();
        w.Call("TrainVillager");
        w.LaufeBis(() => false, 60f);
        if (w.Dorfbewohner().Count() != dorf)
            verstoesse.Add($"{wer}: das Stadtzentrum bildet während des Aufstiegs aus");
        if (ages.Current != Age.Dark)
            verstoesse.Add($"{wer}: nach 60 s schon {ages.Current} - der Aufstieg dauert 130 s");

        w.LaufeBis(() => ages.Current == Age.Feudal, 80f);
        if (ages.Current != Age.Feudal)
            verstoesse.Add($"{wer}: nach 140 s nicht in der Feudalzeit ({ages.Progress:P0})");
        w.LaufeBis(() => w.Dorfbewohner().Count() > dorf, 30f);
        if (w.Dorfbewohner().Count() <= dorf)
            verstoesse.Add($"{wer}: nach dem Aufstieg bildet das Stadtzentrum nicht weiter aus");

        // Weiter bis zur Imperialzeit - danach gibt es die Taste A nicht mehr
        w.P1.Resources.Add(Resource.Food, 2000);
        w.P1.Resources.Add(Resource.Gold, 1000);
        foreach (var (ziel, sekunden) in new[] { (Age.Castle, 160f), (Age.Imperial, 190f) })
        {
            w.Call("AdvanceAge");
            w.LaufeBis(() => ages.Current == ziel, sekunden + 1f);
            if (ages.Current != ziel)
                verstoesse.Add($"{wer}: nach {sekunden} s nicht in {ziel} (jetzt {ages.Current})");
        }
        w.Call("LayoutButtons");
        if (w.Tasten().Any(t => t.Label == "A"))
            verstoesse.Add($"{wer}: Taste A auch nach der Imperialzeit");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: A bezahlt und forscht, Ausbildung wartet, Feudal- bis Imperialzeit, danach keine Taste A");
    }

    // Wachturm (C4c), das erste Gebäude der Feudalzeit: in der Dunklen Zeit weder
    // Taste T noch Setzmodus, danach beides. Er kostet 50 Holz und 125 Stein und
    // sieht fertig gebaut eine Kachel, die weder ein Dorfbewohner (3 Kacheln) noch
    // ein anderes Gebäude (Stadtzentrum 5, Haus und Lager 3) sehen kann - halb gebaut
    // noch nicht: eine Baustelle deckt keinen Nebel auf (C7b).
    internal static void Turm(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Wachturm";
        var w = new Welt();
        int vorher = verstoesse.Count;
        w.Set("screenBounds", new Rectangle(0, 0, 2406, 1353));
        var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
            ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
        var arbeiter = w.Dorfbewohner().Take(2).ToList();
        w.Waehle(arbeiter);

        w.Call("LayoutButtons");
        if (w.Tasten().Any(t => t.Label == "T"))
            verstoesse.Add($"{wer}: Taste T schon in der Dunklen Zeit");
        w.Call("TogglePlacing", BuildingType.Tower);
        if (w.Get("placing") != null)
            verstoesse.Add($"{wer}: Setzmodus {w.Get("placing")} schon in der Dunklen Zeit");
        w.Set("placing", null);

        w.P1.Resources.Add(Resource.Food, 300);
        ages.TryStart(w.P1.Resources);
        ages.Update(130f);
        w.Call("LayoutButtons");
        if (!w.Tasten().Any(t => t.Label == "T"))
            verstoesse.Add($"{wer}: keine Taste T in der Feudalzeit (da: {string.Join(" ", w.Tasten().Select(t => t.Label))})");
        w.Call("TogglePlacing", BuildingType.Tower);
        if (!Equals(w.Get("placing"), BuildingType.Tower))
            verstoesse.Add($"{wer}: kein Setzmodus Wachturm in der Feudalzeit");
        w.Set("placing", null);

        int holz = w.P1.Resources[Resource.Wood], stein = w.P1.Resources[Resource.Stone];
        var platz = w.Bauplatz(BuildingType.Tower, arbeiter[0], 5);
        w.Call("PlaceBuilding", BuildingType.Tower, platz);
        var turm = w.Map.Buildings.Last();
        if (turm.Core.BuildingType != BuildingType.Tower)
        {
            verstoesse.Add($"{wer}: kein Wachturm gesetzt (zuletzt {turm.Core.BuildingType})");
            return;
        }
        if (w.P1.Resources[Resource.Wood] != holz - 50 || w.P1.Resources[Resource.Stone] != stein - 125)
            verstoesse.Add($"{wer}: Holz {holz} -> {w.P1.Resources[Resource.Wood]}, Stein {stein} -> "
                           + $"{w.P1.Resources[Resource.Stone]} - erwartet 50 Holz und 125 Stein");
        // Prüfkachel 7 bis 9 Kacheln von der Turmmitte, außer Sicht von allem anderen
        var mitte = new Vector2(turm.Core.Position.X, turm.Core.Position.Y);
        Vector2? Pruefkachel()
        {
            var andere = w.Map.Buildings.Where(b => b != turm && b.OwnerId == 0)
                .Select(b => (Ort: new Vector2(b.Core.Position.X, b.Core.Position.Y), Weit: b.Core.Stats.VisionRange + 1.5f)).ToList();
            var einheiten = w.Dorfbewohner().Select(u => w.Map.WorldToGrid(u.Position)).ToList();
            return Enumerable.Range(0, w.Map.Width).SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
                .Where(c => Vector2.Distance(c, mitte) is >= 7f and <= 9f
                            && einheiten.All(e => Vector2.Distance(c, e) > 5f)
                            && andere.All(b => Vector2.Distance(c, b.Ort) > b.Weit))
                .Cast<Vector2?>().FirstOrDefault();
        }

        // Halb gebaut sieht der Turm noch nichts
        w.LaufeBis(() => turm.Construction.Progress >= 0.5f, 90f);
        w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
        var halb = Pruefkachel();
        if (halb != null && w.Map.IsTileVisible((int)halb.Value.X, (int)halb.Value.Y, 0))
            verstoesse.Add($"{wer}: Baustelle bei {turm.Construction.Progress * 100:0} % deckt schon Kachel {halb.Value} "
                           + $"({Vector2.Distance(halb.Value, mitte):0.0} vom Turm) auf - Sicht erst fertig gebaut");

        float bauzeit = w.LaufeBis(() => turm.IsComplete, 90f);
        if (!turm.IsComplete)
        {
            verstoesse.Add($"{wer}: nach 90 s nicht fertig ({turm.Construction.Progress * 100:0} %)");
            return;
        }

        w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
        var probe = Pruefkachel();
        if (probe == null)
            Console.WriteLine($"      {wer}: keine Prüfkachel außer Sicht der übrigen - Sichttest übersprungen");
        else if (!w.Map.IsTileVisible((int)probe.Value.X, (int)probe.Value.Y, 0))
            verstoesse.Add($"{wer}: Kachel {probe.Value} ({Vector2.Distance(probe.Value, mitte):0.0} vom Turm) nicht in Sicht");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: erst ab der Feudalzeit, 50 Holz + 125 Stein, halb gebaut ohne Sicht"
                              + $"{(halb == null ? " (ungeprüft)" : "")}, fertig nach {bauzeit:0} s, sieht "
                              + $"{(probe == null ? "-" : Vector2.Distance(probe.Value, mitte).ToString("0.0"))} Kacheln weit");
    }
}
