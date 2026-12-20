using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

static partial class Pruefungen
{
    // C5f: Farm anlegen (3×3-Feld). Jede Kachel ist 175 Nahrung, begehbar,
    // abbaubar von Dorfbewohnern und wächst nach. Kein Gebäude — kein Vision-,
    // kein Wegsuche-, kein Drop-Off-Eintrag. Kosten laut Spezifikation (60 Holz).
    internal static void FarmAnlegen(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, Farm";

        // 1) Pflügen an einem freien Punkt: 9 Kacheln, jede 175 Nahrung, alle begehbar.
        int vollesFeld = 0;
        w.Map.PlantCrop(30, 30, 3);
        for (int x = 30; x < 33; x++)
            for (int y = 30; y < 33; y++)
            {
                var kachel = w.Map.GetTile(x, y);
                if (kachel != null && kachel.Farm
                    && kachel.ResourceType == Resource.Food && kachel.ResourceAmount == 175
                    && w.Map.IsWalkable(x, y) && kachel.Food == FoodSource.Farm)
                    vollesFeld++;
            }
        if (vollesFeld != 9)
        {
            verstoesse.Add($"{wer}: Anlegen - nur {vollesFeld}/9 Kacheln mit 175 Nahrung, begehbar oder Farm-Graphik");
            return;
        }
        Console.WriteLine($"  ok  {wer}: 9 Feldkacheln × 175 Nahrung, alle begehbar");

        // 2) Feld ist nicht bebaubar: ein Haus (2×2) passt nicht mehr auf Feldkacheln.
        if (w.Map.CanPlaceBuilding(31, 31, 2))
            verstoesse.Add($"{wer}: ein Haus würde auf dem Feld erlaubt werden");
        else
            Console.WriteLine($"  ok  {wer}: keine andere Baugenehmigung auf dem Feld");

        // 3) Eine Kachel wird geerntet (Vorrat 0) - Farm-Status bleibt bestehen.
        var t31 = w.Map.GetTile(31, 31);
        int vor = t31.ResourceAmount;
        t31.ResourceType = null;
        t31.ResourceAmount = 0;
        if (!(vor == 175 && t31.Farm))
        {
            verstoesse.Add($"{wer}: Ernte - Kachel war nicht voll oder Farm-Flag weg");
            return;
        }
        Console.WriteLine($"  ok  {wer}: Kachel geerntet (Vorrat 175 → 0), bleibt Feld");

        // 4) Nachwachst: RegrowCrop zählt herunter, nach ~100 s ist die Kachel wieder 175.
        float nachwachst = w.LaufeBis(() => t31.ResourceType == Resource.Food && t31.ResourceAmount == 175, 130f);
        if (!(t31.ResourceType == Resource.Food && t31.ResourceAmount == 175))
            verstoesse.Add($"{wer}: Nachwachst - nach {nachwachst:0} s nicht wieder 175 (Type={t31.ResourceType}, Amount={t31.ResourceAmount})");
        else
            Console.WriteLine($"  ok  {wer}: Nachwachst - nach {nachwachst:0} s wieder 175 Nahrung");

        // 5) Die benachbarten 8 Kacheln sind nach wie vor voll (je 175) und unangetastet.
        int unangetastet = 0;
        for (int x = 30; x < 33; x++)
            for (int y = 30; y < 33; y++)
                if ((x != 31 || y != 31) && w.Map.GetTile(x, y).ResourceAmount == 175)
                    unangetastet++;
        if (unangetastet != 8)
            verstoesse.Add($"{wer}: Nachbar-Check - nur {unangetastet}/8 Kacheln noch 175");
        else
            Console.WriteLine($"  ok  {wer}: Nachbar-Check - 8 Kacheln unangetastet");
    }

    // E2E: Farm anlegen, Dorfbewohner befehligt die Mitte zu ernten. Läuft der
    // übliche Kreislauf, sammelt er 175 Nahrung und liefert sie an das
    // Stadtzentrum (die nächstgelegene Abgabestelle) — Nahrung steigt, die
    // Kachel wird leer und wächst nach.
    internal static void FarmErnte(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, Farm-Ernte";
        var tc = w.Map.Buildings.FirstOrDefault(b => b.Core.BuildingType == BuildingType.TownCenter && b.OwnerId == 0);
        if (tc == null)
        {
            verstoesse.Add($"{wer}: kein Stadttz. gefunden");
            return;
        }
        // Bauplatz: 3×3 in Laufweite des TC, ohne auf bestehende Gebäude zu
        // stoßen. Die angeklickte Mittelkachel muss erkundet sein - die Start-
        // plätze sind zufällig (SZ1), und ein Klick in den Nebel ist nur ein
        // Laufbefehl, keine Ernte.
        Vector2? platz = null;
        for (int r = 2; r <= 8 && platz == null; r++)
        {
            for (int dx = -r; dx <= r && platz == null; dx++)
                for (int dy = -r; dy <= r && dy <= r; dy++)
                {
                    var c = new Vector2(tc.X + dx, tc.Y + dy);
                    if (w.Map.CanPlaceBuilding((int)c.X, (int)c.Y, 3)
                        && w.Map.IsTileExplored((int)c.X + 1, (int)c.Y + 1, 0))
                    {
                        platz = c; break;
                    }
                }
        }
        if (platz == null)
        {
            verstoesse.Add($"{wer}: kein Platz für eine 3×3-Farm in Laufweite");
            return;
        }
        int tx = (int)platz.Value.X, ty = (int)platz.Value.Y;
        w.Map.PlantCrop(tx, ty, 3);

        var v = w.Dorfbewohner().First();
        w.Waehle(new List<Unit> { v });
        int nahrungVor = w.P1.Resources[Resource.Food];
        var center = new Vector2(tx + 1, ty + 1);
        var kachel = w.Map.GetTile((int)center.X, (int)center.Y);
        int vor = kachel?.ResourceAmount ?? 0;
        if (vor != 175)
        {
            verstoesse.Add($"{wer}: Farm-Kachel war nicht voll (vor={vor})");
            return;
        }

        // Befehligt den Dorfbewohner, auf die Mitte zu gehen — er erkennt als
        // Ressource "Food" die Ernte und setzt den üblichen Kreislauf los.
        w.Call("IssueCommand", center);
        float t = w.LaufeBis(() => w.P1.Resources[Resource.Food] > nahrungVor, 120f);
        int nach = w.P1.Resources[Resource.Food];
        if (nach <= nahrungVor)
            verstoesse.Add($"{wer}: nach {t:0} s Nahrung {nahrungVor} → {nach} (erwartete > {nahrungVor})");
        else
            Console.WriteLine($"  ok  {wer}: +{nach - nahrungVor} Nahrung nach {t:0} s, Kachel vor={vor} nach={kachel.ResourceAmount}");
    }
}
