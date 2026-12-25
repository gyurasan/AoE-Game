using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Age = AoE.Core.Economy.Age;
using AgeProgress = AoE.Core.Economy.AgeProgress;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

static partial class Pruefungen
{
    internal static void Werkstatt(int karte, List<string> verstoesse)
    {
        const int bw = 2406, bh = 1353;
        string wer = $"Karte {karte}, Werkstatt";
        int vorher = verstoesse.Count;
        var w = new Welt();
        w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        int T = w.Map.TileSize;
        var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
            ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            w.P1.Resources.Add(r, 20000);
        void Aufstieg()
        {
            ages.TryStart(w.P1.Resources);
            ages.Update(1000f);
        }
        Aufstieg();
        Aufstieg();   // Feudal-, dann Ritterzeit
        if (ages.Current != Age.Castle)
        {
            verstoesse.Add($"{wer}: Aufbau - Zeitalter {ages.Current}, erwartet Castle");
            return;
        }
        var dorf = w.Dorfbewohner().ToList();
        var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
        void Taste(Keys k)
        {
            var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                      ButtonState.Released, ButtonState.Released, ButtonState.Released);
            w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
            w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
        }
        List<(string Label, string Name)> Tasten()
        {
            w.Call("LayoutButtons");
            return ((System.Collections.IEnumerable)w.Get("_buttons")).Cast<object>()
                .Select(b => ((string)b.GetType().GetField("Label").GetValue(b), (string)b.GetType().GetField("Name").GetValue(b)))
                .ToList();
        }
        string Liste(List<(string Label, string Name)> t) => string.Join(" ", t.Select(x => x.Label + ":" + x.Name));
        float Abstand(Vector2 p, Building g)
        {
            float dx = Math.Max(Math.Max(g.X * T - p.X, 0), p.X - (g.X + g.Width) * T);
            float dy = Math.Max(Math.Max(g.Y * T - p.Y, 0), p.Y - (g.Y + g.Height) * T);
            return MathF.Sqrt(dx * dx + dy * dy);
        }
        int Anzahl(UnitType typ) => w.Map.Units.Count(u => u.OwnerId == 0 && u.Type == typ);
        var notiz = new List<string>();

        // Eine Einheit per Taste ausbilden und prüfen: Kosten, Status, Dauer, Platz, Kern-Typ
        void Ausbilden(Building g, string gebaeude, Keys taste, UnitType einheit, string name, Type kern,
                       Dictionary<Resource, int> kosten, float sekunden)
        {
            var vor = kosten.Keys.ToDictionary(r => r, r => w.P1.Resources[r]);
            int anzahl = Anzahl(einheit);
            Taste(taste);
            if (g.Training.Count != 1)
            {
                verstoesse.Add($"{wer}: {taste} in {gebaeude} - {g.Training.Count} in der Ausbildung, erwartet 1 ({name})");
                return;
            }
            foreach (var (r, menge) in kosten)
                if (w.P1.Resources[r] != vor[r] - menge)
                    verstoesse.Add($"{wer}: {name} - {r} {vor[r]} -> {w.P1.Resources[r]}, erwartet {menge} weniger");
            w.LaufeBis(() => false, 1f);
            string status = (string)w.Call("BuildingStatus", g);
            if (!status.Contains($"bildet aus: {name}"))
                verstoesse.Add($"{wer}: Status von {gebaeude} '{status}', erwartet 'bildet aus: {name}'");
            float dauer = 1f + w.LaufeBis(() => Anzahl(einheit) > anzahl, sekunden + 5f);
            var neu = w.Map.Units.LastOrDefault(u => u.OwnerId == 0 && u.Type == einheit);
            if (Anzahl(einheit) <= anzahl || neu == null)
            {
                verstoesse.Add($"{wer}: {name} nach {dauer:0} s nicht ausgebildet");
                return;
            }
            if (Math.Abs(dauer - sekunden) > 1.5f)
                verstoesse.Add($"{wer}: {name} nach {dauer:0.0} s, erwartet {sekunden} s");
            if (Abstand(neu.Position, g) > 2.5f * T)
                verstoesse.Add($"{wer}: {name} steht {Abstand(neu.Position, g) / T:0.0} Kacheln von {gebaeude}");
            if (neu.Core.GetType() != kern)
                verstoesse.Add($"{wer}: {name} ist im Kern {neu.Core.GetType().Name}, erwartet {kern.Name}");
            notiz.Add($"{name} {dauer:0} s");
        }

        var tribokKosten = new Dictionary<Resource, int> { [Resource.Wood] = 200, [Resource.Gold] = 200 };
        TileMap.TestNoFog = true;
        try
        {
            // Platz in der Bevölkerung: vier Häuser
            for (int i = 0; i < 4; i++)
            {
                var h = w.Bauplatz(BuildingType.House, dorf[0], 9 + i * 2);
                w.Map.AddBuilding((int)h.X, (int)h.Y, "Haus", 0, 2);
            }
            var platz = w.Bauplatz(BuildingType.SiegeWorkshop, dorf[0], 6);
            var werkstatt = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Belagerungswerkstatt", 0,
                                              AoE.Core.Economy.BuildingRules.SizeOf(BuildingType.SiegeWorkshop));
            w.Call("SelectBuilding", werkstatt);

            // Ritterzeit: Rammbock und Katapult, noch kein Tribok
            var tasten = Tasten();
            if (!tasten.Any(t => t.Label == "Q" && t.Name == "Rammbock") || !tasten.Any(t => t.Label == "W" && t.Name == "Katapult"))
                verstoesse.Add($"{wer}: Werkstatt in der Ritterzeit - Tasten [{Liste(tasten)}], erwartet Q:Rammbock W:Katapult");
            if (tasten.Any(t => t.Name == "Tribok"))
                verstoesse.Add($"{wer}: Werkstatt zeigt den Tribok schon in der Ritterzeit [{Liste(tasten)}]");
            int holz = w.P1.Resources[Resource.Wood], gold = w.P1.Resources[Resource.Gold];
            Taste(Keys.E);
            if (werkstatt.Training.Count != 0 || w.P1.Resources[Resource.Wood] != holz || w.P1.Resources[Resource.Gold] != gold)
                verstoesse.Add($"{wer}: E in der Ritterzeit - {werkstatt.Training.Count} eingereiht, Holz {holz} -> {w.P1.Resources[Resource.Wood]}, "
                    + $"Gold {gold} -> {w.P1.Resources[Resource.Gold]}, erwartet nichts");

            Ausbilden(werkstatt, "Werkstatt", Keys.Q, UnitType.Ram, "Rammbock", typeof(AoE.Core.Entities.Ram),
                      new Dictionary<Resource, int> { [Resource.Wood] = 160, [Resource.Gold] = 75 }, 36f);
            Ausbilden(werkstatt, "Werkstatt", Keys.W, UnitType.Catapult, "Katapult", typeof(AoE.Core.Entities.Mangonel),
                      new Dictionary<Resource, int> { [Resource.Wood] = 160, [Resource.Gold] = 135 }, 46f);

            // Imperialzeit: der Tribok kommt aus der Burg, nicht aus der Werkstatt (F17)
            Aufstieg();
            if (ages.Current != Age.Imperial)
                verstoesse.Add($"{wer}: Aufstieg - Zeitalter {ages.Current}, erwartet Imperial");
            w.Call("SelectBuilding", werkstatt);
            tasten = Tasten();
            if (tasten.Any(t => t.Name == "Tribok"))
                verstoesse.Add($"{wer}: Werkstatt in der Imperialzeit - Tasten [{Liste(tasten)}], den Tribok baut nur die Burg");
            Taste(Keys.E);
            if (werkstatt.Training.Count != 0)
                verstoesse.Add($"{wer}: E in der Werkstatt bildet in der Imperialzeit noch etwas aus");

            var bp = w.Bauplatz(BuildingType.Castle, dorf[0], 8);
            var burg = w.Map.AddBuilding((int)bp.X, (int)bp.Y, "Burg", 0,
                                         AoE.Core.Economy.BuildingRules.SizeOf(BuildingType.Castle));
            w.Call("SelectBuilding", burg);
            tasten = Tasten();
            if (!tasten.Any(t => t.Label == "W" && t.Name == "Tribok"))
                verstoesse.Add($"{wer}: Burg in der Imperialzeit - Tasten [{Liste(tasten)}], erwartet W:Tribok");
            Ausbilden(burg, "Burg", Keys.W, UnitType.Trebuchet, "Tribok", typeof(AoE.Core.Entities.Trebuchet),
                      tribokKosten, 50f);

            if (verstoesse.Count == vorher)
                Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}; Tribok erst ab der Imperialzeit und nur in der Burg");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }
}
