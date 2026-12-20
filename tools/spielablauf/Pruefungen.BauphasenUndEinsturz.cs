using System.Reflection;
using AgeOfEvolutions.Core.Screens;
using BuildingType = AoE.Core.Entities.BuildingType;

static partial class Pruefungen
{
    // Bauphasen (A1): vier Phasen zu je einem Viertel des Baufortschritts
    internal static void Bauphasen(int karte, List<string> verstoesse)
    {
        var wer = $"Karte {karte}, Bauphasen";
        int vorher = verstoesse.Count;
        var phase = typeof(RTSGameplayScreen).GetMethod("ConstructionStage", BindingFlags.NonPublic | BindingFlags.Static);
        foreach (var (p, soll) in new[] { (0f, 0), (0.1f, 0), (0.249f, 0), (0.25f, 1), (0.49f, 1), (0.5f, 2), (0.74f, 2), (0.75f, 3), (0.99f, 3), (1f, 3) })
        {
            int ist = (int)phase.Invoke(null, new object[] { p });
            if (ist != soll)
                verstoesse.Add($"{wer}: Fortschritt {p:0.000} ergibt Phase {ist}, erwartet {soll}");
        }
        // Ohne geladene Bilder (kein Grafikgerät) gibt es kein Gebäudebild - dann der gezeichnete Bauplatz
        var w = new Welt();
        var tc = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
        if (w.Call("BuildingSpriteOf", tc) != null)
            verstoesse.Add($"{wer}: BuildingSpriteOf liefert ohne geladene Bilder ein Bild");
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: 0 bis 24 % abgesteckt, ab 25 % Fundament, ab 50 % Rohbau, ab 75 % fast fertig");
    }

    // Einsturz (A2): ein zerstörtes Gebäude verschwindet aus der Spiellogik sofort, die Animation
    // merkt sich Lage und Größe und altert mit der Spielschleife, bis die Trümmer vergangen sind
    internal static void Einsturz(int karte, List<string> verstoesse)
    {
        var wer = $"Karte {karte}, Einsturz";
        int vorher = verstoesse.Count;
        var w = new Welt();
        var liste = (System.Collections.IList)w.Get("_collapses");
        var platz = w.FreieKachel(w.Dorfbewohner().First(), 6);
        var haus = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 1, 2);
        w.Call("DestroyBuilding", haus);
        if (w.Map.Buildings.Contains(haus))
            verstoesse.Add($"{wer}: das zerstörte Haus steht noch auf der Karte");
        if (liste.Count != 1)
        {
            verstoesse.Add($"{wer}: nach DestroyBuilding {liste.Count} Einstürze, erwartet einer");
            return;
        }
        var c = liste[0];
        var lage = ((int)Feldwert(c, "X"), (int)Feldwert(c, "Y"), (int)Feldwert(c, "Width"), (int)Feldwert(c, "Height"));
        if (lage != (haus.X, haus.Y, haus.Width, haus.Height) || (float)Feldwert(c, "Age") != 0f)
            verstoesse.Add($"{wer}: Einsturz bei {lage}, Alter {Feldwert(c, "Age")}, erwartet ({haus.X}, {haus.Y}, {haus.Width}, {haus.Height}) und 0");
        // Die Spielschleife lässt ihn altern
        w.LaufeBis(() => false, 2f);
        float alter = (float)Feldwert(c, "Age");
        if (Math.Abs(alter - 2f) > 0.05f)
            verstoesse.Add($"{wer}: nach 2 s Spielschleife ist der Einsturz {alter:0.00} s alt");
        // Trümmer bleiben RUBBLE_SECONDS, dann ist er fort
        float trummer = (float)typeof(RTSGameplayScreen).GetField("RUBBLE_SECONDS", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        w.Call("UpdateEffects", trummer - 2f - 0.5f);
        if (liste.Count != 1)
            verstoesse.Add($"{wer}: die Trümmer verschwanden vor {trummer} s");
        w.Call("UpdateEffects", 1f);
        if (liste.Count != 0)
            verstoesse.Add($"{wer}: nach {trummer} s liegen die Trümmer noch");
        // Eine Mauer stürzt genauso ein, zwei Gebäude zugleich je für sich
        var a = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 1, 2);
        var b2 = w.Map.AddBuilding((int)platz.X + 3, (int)platz.Y, "Palisadenmauer", 1, 1);
        w.Call("DestroyBuilding", a);
        w.Call("UpdateEffects", 1f);
        w.Call("DestroyBuilding", b2);
        if (liste.Count != 2 || (float)Feldwert(liste[0], "Age") != 1f || (float)Feldwert(liste[1], "Age") != 0f)
            verstoesse.Add($"{wer}: zwei Einstürze nacheinander: {liste.Count} in der Liste, Alter falsch");
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Haus sofort fort, Einsturz an seiner Stelle, altert mit der Spielschleife, Trümmer {trummer} s");
    }
}
