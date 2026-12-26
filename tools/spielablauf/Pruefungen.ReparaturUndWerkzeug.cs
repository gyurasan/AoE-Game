using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using CorePosition = AoE.Core.Entities.Position;
using GatherJob = AoE.Core.Economy.GatherJob;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Reparatur (C15): beschädigte Gebäude lassen sich wieder herstellen —
    // Kosten und Dauer fallen anteilig zum fehlenden Schadensvolumen: zu 50 %
    // angeschlagen kostet und dauert die Reparatur rund die Hälfte. Mehr
    // Arbeiter beschleunigen (AoE-II-Formel), ein unverletztes Gebäude wird
    // weder repariert noch bezahlt.
    internal static void Reparatur(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Reparatur";
        var w = new Welt();
        int vorher = verstoesse.Count;
        var arbeiter = w.Dorfbewohner().ToList();
        if (arbeiter.Count < 3)
        {
            verstoesse.Add($"{wer}: weniger als 3 Dorfbewohner auf der Karte");
            return;
        }

        // Haus in der Nähe des Dorfs (1 Erbauer), danach zu 50 % beschädigt.
        w.Waehle(new List<Unit> { arbeiter[0] });
        var platz = w.Bauplatz(BuildingType.House, arbeiter[0], 3);
        w.Call("PlaceBuilding", BuildingType.House, platz);
        var haus = w.Map.Buildings.Last();
        w.LaufeBis(() => haus.IsComplete, 60f);
        if (!haus.IsComplete)
        {
            verstoesse.Add($"{wer}: das Haus ist nach 60 s nicht fertig");
            return;
        }
        int max = haus.MaxHealth;
        haus.Health = max / 2;
        var erwartet = BuildingRules.RepairCostOf(BuildingType.House, haus.Health, max);

        // 1) Ein Reparateur: anteilige Kosten vor dem Auftrag, anteilige
        //    Dauer bis zum vollen Zustand.
        int holzVorher = w.P1.Resources[Resource.Wood];
        w.Waehle(new List<Unit> { arbeiter[1] });
        w.Linksklick(w.Map.GridToWorld(new Vector2(haus.X + 1, haus.Y + 1)));
        w.LaufeBis(() => false, 0.4f);
        int bezahlt = holzVorher - w.P1.Resources[Resource.Wood];
        if (bezahlt != erwartet[Resource.Wood])
            verstoesse.Add($"{wer}: 50 % Schaden kostet {bezahlt} Holz, erwartet {erwartet[Resource.Wood]} (die Hälfte von {25})");
        if (haus.Repair == null)
        {
            verstoesse.Add($"{wer}: nach dem Klick auf das beschädigte Haus fehlt der Reparatur-Auftrag");
            return;
        }
        if (arbeiter[1].BuildSite != haus)
            verstoesse.Add($"{wer}: der Dorfbewohner wurde nicht zur Reparatur geschickt");
        w.LaufeBis(() => arbeiter[1].BuildSite == haus && arbeiter[1].State == UnitState.Building, 30f);
        float tEins = w.LaufeBis(() => haus.Health >= max, 90f);
        float soll = BuildingRules.RepairSecondsOf(BuildingType.House, max / 2, max);
        if (haus.Health < max)
            verstoesse.Add($"{wer}: nach 90 s Reparatur stehen immer noch {haus.Health}/{max} LP");
        if (Math.Abs(tEins - soll) > 0.2f * soll)
            verstoesse.Add($"{wer}: 1 Reparateur braucht {tEins:0.0} s, erwartet rund {soll:0.0} s (die halbe Bauzeit)");
        w.LaufeBis(() => false, 0.5f);
        if (haus.Repair != null)
            verstoesse.Add($"{wer}: nach der Fertigstellung fehlt der Auftrag");
        if (arbeiter[1].BuildSite == haus)
            verstoesse.Add($"{wer}: nach der Fertigstellung fehlt der Arbeiter");

        // 1b) Klick aufs Dach des Turms, über der Grundfläche: repariert ebenso (Nutzer 2026-12-26)
        var turmplatz = w.Bauplatz(BuildingType.Tower, arbeiter[1], 3);
        var turm = w.Map.AddBuilding((int)turmplatz.X, (int)turmplatz.Y, "Wachturm", 0, 2);
        turm.Health = turm.MaxHealth * 9 / 10;
        w.P1.Resources.Add(Resource.Wood, 100);
        w.P1.Resources.Add(Resource.Stone, 100);
        w.Waehle(new List<Unit> { arbeiter[1] });
        // Das Prüfprogramm lädt keine Bilder: ein leeres in der Größe von wachturm_blau.png (256 x 455)
        var bild = (Microsoft.Xna.Framework.Graphics.Texture2D)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Microsoft.Xna.Framework.Graphics.Texture2D));
        GC.SuppressFinalize(bild);
        foreach (var (feld, wert) in new[] { ("width", 256), ("height", 455) })
            typeof(Microsoft.Xna.Framework.Graphics.Texture2D).GetField(feld, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(bild, wert);
        var bilder = (System.Collections.IDictionary)w.Wert("_buildingSprites");
        foreach (var zeitalter in Enum.GetValues<AoE.Core.Economy.Age>())
            bilder[(turm.Type, zeitalter, 0)] = bild;
        float dach = (turm.Y + turm.Height) * w.Map.TileSize - (float)w.Call("BuildingSpriteHeight", turm) + 4;
        if (dach >= turm.Y * w.Map.TileSize)
            verstoesse.Add($"{wer}: der Turm hat kein überstehendes Dach - Dachklick nicht geprüft");
        w.Linksklick(new Vector2((turm.X + 1.5f) * w.Map.TileSize, dach));
        w.LaufeBis(() => turm.Health >= turm.MaxHealth, 60f);
        if (turm.Health < turm.MaxHealth)
            verstoesse.Add($"{wer}: ein Klick aufs Dach repariert den Turm nicht ({turm.Health}/{turm.MaxHealth} LP)");
        bilder.Clear();
        w.LaufeBis(() => false, 0.5f);

        // 2) Mehr Reparateure sind schneller (2 + n-2)/3 = (n + 2) / 3 schnell).
        w.Waehle(new List<Unit> { arbeiter[0] });
        var platzB = w.Bauplatz(BuildingType.House, arbeiter[0], 3, nahAn: platz, hoechstens: 8);
        w.Call("PlaceBuilding", BuildingType.House, platzB);
        var hausB = w.Map.Buildings.Last();
        w.LaufeBis(() => hausB.IsComplete, 60f);
        if (!hausB.IsComplete)
        {
            verstoesse.Add($"{wer}: das zweite Haus ist nach 60 s nicht fertig");
            return;
        }
        hausB.Health = max / 2;
        w.Waehle(new List<Unit> { arbeiter[1], arbeiter[2] });
        w.Linksklick(w.Map.GridToWorld(new Vector2(hausB.X + 1, hausB.Y + 1)));
        w.LaufeBis(() => false, 0.1f);   // den Befehl ankommen lassen
        if (hausB.Repair == null)
        {
            verstoesse.Add($"{wer}: beim zweiten Haus fehlt der Reparatur-Auftrag");
            return;
        }
        int reparateure = Math.Max(1, arbeiter.Count(u => u.BuildSite == hausB));
        w.LaufeBis(() => arbeiter.Any(u => u.BuildSite == hausB && u.State == UnitState.Building), 30f);
        float tViele = w.LaufeBis(() => hausB.Health >= max, 90f);
        if (hausB.Health < max)
            verstoesse.Add($"{wer}: das zweite Haus ist nach 90 s nicht repariert");
        float vieleSoll = soll / ((reparateure + 2f) / 3f);
        if (Math.Abs(tViele - vieleSoll) > 0.2f * vieleSoll)
            verstoesse.Add($"{wer}: {reparateure} Reparateure brauchen {tViele:0.0} s, erwartet rund {vieleSoll:0.0} s");
        if (reparateure >= 2 && tViele >= tEins)
            verstoesse.Add($"{wer}: {reparateure} Reparateure ({tViele:0.0} s) sind nicht schneller als einer ({tEins:0.0} s)");

        // 3) Ein unverletztes Gebäude wird weder repariert noch bezahlt.
        int holzVor3 = w.P1.Resources[Resource.Wood];
        w.Waehle(new List<Unit> { arbeiter[2] });
        w.Linksklick(w.Map.GridToWorld(new Vector2(haus.X + 1, haus.Y + 1)));
        w.LaufeBis(() => false, 0.4f);
        if (w.P1.Resources[Resource.Wood] != holzVor3)
            verstoesse.Add($"{wer}: das unverletzte Haus wurde bezahlt ({holzVor3} → {w.P1.Resources[Resource.Wood]})");
        if (haus.Repair != null)
            verstoesse.Add($"{wer}: dem unverletzten Haus fehlt ein Reparatur-Auftrag");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: 50 % Schaden → {bezahlt} Holz (Hälfte) und {tEins:0.0} s mit 1, {tViele:0.0} s mit {reparateure}; unverletzt wird nichts bezahlt");
    }

    // Werkzeuge (C6t): jede Arbeit hat ihr Werkzeug, und der Schlag holt langsam aus
    // und schlägt schnell zu. Entstanden am 2026-10-03: die Dorfbewohner kippten beim
    // Arbeiten als Ganzes vor und zurück, statt ihr Werkzeug zu schwingen.
    internal static void Werkzeug(List<string> verstoesse)
    {
        const string wer = "Werkzeug";
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var w = new Welt();
        int vorher = verstoesse.Count;
        var dorf = w.Dorfbewohner().First();
        string Werkzeug() => w.Call("ToolFor", dorf).ToString()!;
        Tile Kachel(FoodSource quelle)
        {
            for (int x = 0; x < w.Map.Width; x++)
                for (int y = 0; y < w.Map.Height; y++)
                    if (w.Map.GetTile(x, y) is { } k && k.Food == quelle && k.ResourceAmount > 0)
                        return k;
            return null;
        }
        void Erwarte(string arbeit, string werkzeug)
        {
            if (Werkzeug() != werkzeug)
                verstoesse.Add($"{wer}: {arbeit} mit {Werkzeug()}, erwartet {werkzeug}");
        }

        dorf.Job = null;
        dorf.State = UnitState.Idle;
        Erwarte("ohne Auftrag", "Hoe");
        dorf.State = UnitState.Building;
        Erwarte("am Bau", "Hammer");
        dorf.State = UnitState.Gathering;
        foreach (var (rohstoff, werkzeug) in new[] { (Resource.Wood, "Axe"), (Resource.Stone, "Pickaxe"), (Resource.Gold, "Pickaxe") })
        {
            dorf.Job = new GatherJob(0, rohstoff, new CorePosition(0, 0));
            Erwarte($"an {rohstoff}", werkzeug);
        }
        w.Map.PlantCrop(1, 1, 3);
        foreach (var (quelle, werkzeug) in new[] { (FoodSource.Farm, "Hoe"), (FoodSource.Berries, "Sickle"), (FoodSource.Fish, "Rod") })
        {
            if (Kachel(quelle) is not { } k)
                continue;   // nicht jede Karte hat Beeren oder Fische
            dorf.Job = new GatherJob(0, Resource.Food, new CorePosition(k.X, k.Y));
            Erwarte($"an {quelle}", werkzeug);
        }

        // Der Schlag: bei Takt 0 unten, nach 70 % ausgeholt, dann schnell wieder unten
        var typ = SpielTyp.Beide;
        var stile = (System.Collections.IDictionary)(typ.GetField("ToolStyles", F)?.GetValue(null)
            ?? throw new InvalidOperationException("Feld RTSGameplayScreen.ToolStyles nicht gefunden - umbenannt?"));
        var werkzeugTyp = typ.GetNestedType("Tool", BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Typ RTSGameplayScreen.Tool nicht gefunden - umbenannt?");
        var schwung = typ.GetMethod("SwingAngle", F)
            ?? throw new InvalidOperationException("Methode RTSGameplayScreen.SwingAngle nicht gefunden - umbenannt?");
        foreach (var name in new[] { "Axe", "Pickaxe", "Hoe", "Hammer" })
        {
            var stil = stile[Enum.Parse(werkzeugTyp, name)]!;
            float Wert(string feld) => (float)stil.GetType().GetProperty(feld)!.GetValue(stil)!;
            float rate = Wert("Rate"), oben = Wert("Raised"), unten = Wert("Strike");
            float Winkel(float phase) => (float)schwung.Invoke(null, new object[] { stil, phase / rate })!;

            if (!(oben < -MathF.PI / 2 && unten > 0f))
                verstoesse.Add($"{wer}: {name} holt nicht über die Senkrechte aus ({oben:0.00}) oder schlägt nicht nach vorn unten ({unten:0.00})");
            if (Math.Abs(Winkel(0f) - unten) > 0.01f || Math.Abs(Winkel(0.7f) - oben) > 0.01f)
                verstoesse.Add($"{wer}: {name} beginnt nicht unten ({Winkel(0f):0.00}) oder ist bei 70 % nicht ausgeholt ({Winkel(0.7f):0.00})");
            float ausholen = 0f, zuschlagen = 0f;
            for (int i = 0; i < 100; i++)
            {
                float a = i / 100f, b = (i + 1) / 100f;
                float schritt = Math.Abs(Winkel(Math.Min(b, 0.9999f)) - Winkel(a));
                if (b <= 0.7f) ausholen = Math.Max(ausholen, schritt);
                else if (a >= 0.7f) zuschlagen = Math.Max(zuschlagen, schritt);
            }
            if (zuschlagen < 2f * ausholen)
                verstoesse.Add($"{wer}: {name} schlägt nicht deutlich schneller zu ({zuschlagen:0.000}) als es ausholt ({ausholen:0.000})");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: jede Arbeit hat ihr Werkzeug, langsam ausgeholt und schnell zugeschlagen");
    }
}
