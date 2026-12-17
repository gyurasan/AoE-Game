using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Age = AoE.Core.Economy.Age;
using AgeProgress = AoE.Core.Economy.AgeProgress;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe konter (F2, Nutzer 2026-12-17: „ja“ zu „F2 als Nächstes“): Kaserne, Schießstand und
/// Stall bilden je eine zweite Einheit aus, wie in AoE II mit Taste W:
/// Kaserne W Speerkämpfer (35 Nahrung + 25 Holz, 22 s, ab der Feudalzeit),
/// Schießstand W Plänkler (25 Nahrung + 35 Holz, 22 s, ab der Feudalzeit),
/// Stall W Ritter (60 Nahrung + 75 Gold, 30 s, ab der Ritterzeit).
/// Vorher gesperrt (keine Taste, W tut nichts), Q bleibt wie es war. Jede bekommt ihr Bild
/// (SoldierSprites: Einheiten/speerkaempfer 1, Einheiten/plaenkler 1, Einheiten/ritter 1,4 wie zu
/// Pferd) und ihr Tastensymbol (NameIcons). Im Kampf gilt das Konter-Dreieck mit den Werten aus
/// AoE.Core (vom Nutzer 2026-10-18 so abgestimmt: ein Ritter schlägt einen Speerkämpfer allein):
/// der Plänkler schlägt den Bogenschützen, der Ritter Bogenschütze und Miliz, der Speerkämpfer
/// trifft Reiter härter als die Miliz und drei Speerkämpfer bringen einen Ritter zu Fall.
/// Die Einheiten überstehen Speichern und Laden.
/// </summary>
static class Konter
{
    const string Ordner = "AgeOfEvolutions/AgeOfEvolutions.Core/Content/";
    static readonly Resource[] Alle = { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone };

    public static void Pruefen(int karte, List<string> verstoesse)
    {
        const int bw = 2406, bh = 1353;
        string wer = $"Karte {karte}, Konter";
        int vorher = verstoesse.Count;
        var notiz = new List<string>();
        TileMap.TestNoFog = true;
        try
        {
            var w = new Welt();
            w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
            w.Set("cameraZoom", 1f);
            w.Set("cameraPosition", Vector2.Zero);
            var map = w.Map;
            int T = map.TileSize;
            var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
                ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
            foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
                w.P1.Resources.Add(r, 20000);
            var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
            void Taste(Keys k)
            {
                var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                          ButtonState.Released, ButtonState.Released, ButtonState.Released);
                w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
                w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
            }
            List<(string Label, string Name)> Tasten(Building g)
            {
                w.Call("SelectBuilding", g);
                w.Call("LayoutButtons");
                return ((System.Collections.IEnumerable)w.Get("_buttons")).Cast<object>()
                    .Select(b => ((string)b.GetType().GetField("Label").GetValue(b), (string)b.GetType().GetField("Name").GetValue(b)))
                    .ToList();
            }
            string Liste(List<(string Label, string Name)> t) => string.Join(" ", t.Select(x => x.Label + ":" + x.Name));
            int Anzahl(UnitType typ) => map.Units.Count(u => u.OwnerId == 0 && u.Type == typ);
            var dorf = w.Dorfbewohner().ToList();
            for (int i = 0; i < 4; i++)
            {
                var h = w.Bauplatz(BuildingType.House, dorf[0], 9 + i * 2);
                map.AddBuilding((int)h.X, (int)h.Y, "Haus", 0, 2);
            }
            w.Call("UpdatePopulationLimits");
            Building Setze(BuildingType typ, string name, float abstand)
            {
                var p = w.Bauplatz(typ, dorf[0], abstand);
                return map.AddBuilding((int)p.X, (int)p.Y, name, 0, BuildingRules.SizeOf(typ));
            }

            // Eine Taste, die (noch) nichts ausbilden darf: keine Taste in der Leiste, W reiht nichts
            // ein und kostet nichts
            void Gesperrt(Building g, string gebaeude, string einheit, string zeit)
            {
                var tasten = Tasten(g);
                if (tasten.Any(t => t.Name == einheit))
                    verstoesse.Add($"{wer}: {gebaeude} zeigt {einheit} schon in der {zeit} [{Liste(tasten)}]");
                var vor = Alle.ToDictionary(r => r, r => w.P1.Resources[r]);
                int n = g.Training.Count;
                Taste(Keys.W);
                if (g.Training.Count != n || Alle.Any(r => vor[r] != w.P1.Resources[r]))
                    verstoesse.Add($"{wer}: W im {gebaeude} in der {zeit} - {g.Training.Count - n} eingereiht, Rohstoffe verändert");
                while (g.Training.Count > 0) g.Training.CancelLast(w.P1.Resources);
            }

            // Ausbilden mit W: Taste in der Leiste, Kosten, Dauer, Kern, Nah-/Fernkampf; Q bleibt
            Unit Ausbilden(Building g, string gebaeude, string q, UnitType typ, string name, Type kern,
                           Dictionary<Resource, int> kosten, float sekunden, bool fern)
            {
                var tasten = Tasten(g);
                if (!tasten.Any(t => t.Label == "Q" && t.Name == q) || !tasten.Any(t => t.Label == "W" && t.Name == name))
                    verstoesse.Add($"{wer}: {gebaeude} - Tasten [{Liste(tasten)}], erwartet Q:{q} W:{name}");
                var vor = kosten.Keys.ToDictionary(r => r, r => w.P1.Resources[r]);
                int n = Anzahl(typ);
                Taste(Keys.W);
                foreach (var (r, menge) in kosten)
                    if (w.P1.Resources[r] != vor[r] - menge)
                        verstoesse.Add($"{wer}: {name} - {r} {vor[r]} -> {w.P1.Resources[r]}, erwartet {menge} weniger");
                if (g.Training.Count != 1)
                {
                    verstoesse.Add($"{wer}: W im {gebaeude} - {g.Training.Count} in der Ausbildung, erwartet 1");
                    while (g.Training.Count > 0) g.Training.CancelLast(w.P1.Resources);
                    return null;
                }
                float dauer = w.LaufeBis(() => Anzahl(typ) > n, sekunden + 5f);
                var neu = map.Units.LastOrDefault(u => u.OwnerId == 0 && u.Type == typ);
                if (Anzahl(typ) <= n || neu == null)
                {
                    verstoesse.Add($"{wer}: {name} nach {dauer:0} s nicht ausgebildet");
                    return null;
                }
                if (Math.Abs(dauer - sekunden) > 1.5f)
                    verstoesse.Add($"{wer}: {name} nach {dauer:0.0} s, erwartet {sekunden} s");
                if (neu.Core.GetType() != kern)
                    verstoesse.Add($"{wer}: {name} ist im Kern {neu.Core.GetType().Name}, erwartet {kern.Name}");
                if ((neu.AttackType == AttackType.Ranged) != fern)
                    verstoesse.Add($"{wer}: {name} kämpft {neu.AttackType}, erwartet {(fern ? "Ranged" : "Melee")}");
                notiz.Add($"{name} {dauer:0} s");
                return neu;
            }

            // 1. Dunkle Zeit: die Kaserne bildet nur die Miliz aus
            var kaserne = Setze(BuildingType.Barracks, "Kaserne", 6);
            Gesperrt(kaserne, "Kaserne", "Speerkämpfer", "Dunklen Zeit");

            // 2. Feudalzeit: Speerkämpfer und Plänkler, der Ritter noch nicht
            ages.TryStart(w.P1.Resources);
            ages.Update(1000f);
            if (ages.Current != Age.Feudal)
            {
                verstoesse.Add($"{wer}: Aufbau - Zeitalter {ages.Current}, erwartet Feudal");
                return;
            }
            var schiessstand = Setze(BuildingType.ArcheryRange, "Schießstand", 7);
            var stall = Setze(BuildingType.Stable, "Stall", 8);
            var speer = Ausbilden(kaserne, "Kaserne", "Miliz", UnitType.SpearMan, "Speerkämpfer",
                                  typeof(AoE.Core.Entities.SpearMan),
                                  new Dictionary<Resource, int> { [Resource.Food] = 35, [Resource.Wood] = 25 }, 22f, false);
            var plaenkler = Ausbilden(schiessstand, "Schießstand", "Bogenschütze", UnitType.Skirmisher, "Plänkler",
                                      typeof(AoE.Core.Entities.Skirmisher),
                                      new Dictionary<Resource, int> { [Resource.Food] = 25, [Resource.Wood] = 35 }, 22f, true);
            Gesperrt(stall, "Stall", "Ritter", "Feudalzeit");

            // 3. Ritterzeit: der Ritter
            ages.TryStart(w.P1.Resources);
            ages.Update(1000f);
            if (ages.Current != Age.Castle)
            {
                verstoesse.Add($"{wer}: Aufbau - Zeitalter {ages.Current}, erwartet Castle");
                return;
            }
            var ritter = Ausbilden(stall, "Stall", "Späher", UnitType.Cavalry, "Ritter",
                                   typeof(AoE.Core.Entities.Knight),
                                   new Dictionary<Resource, int> { [Resource.Food] = 60, [Resource.Gold] = 75 }, 30f, false);

            // 4. Speichern und Laden: alle drei kommen mit Typ und Lebenspunkten zurück
            if (speer != null && plaenkler != null && ritter != null)
            {
                ritter.Health = ritter.MaxHealth - 7;
                var stand = (SaveGame)w.Call("CaptureSave");
                var geladen = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize(stand)));
                foreach (var (typ, kern, lp) in new[] { (UnitType.SpearMan, typeof(AoE.Core.Entities.SpearMan), speer.Health),
                                                       (UnitType.Skirmisher, typeof(AoE.Core.Entities.Skirmisher), plaenkler.Health),
                                                       (UnitType.Cavalry, typeof(AoE.Core.Entities.Knight), ritter.Health) })
                {
                    var u = geladen.Map.Units.FirstOrDefault(x => x.OwnerId == 0 && x.Type == typ);
                    if (u == null || u.Core.GetType() != kern || u.Health != lp)
                        verstoesse.Add($"{wer}: nach dem Laden {typ} - {(u == null ? "fehlt" : $"Kern {u.Core.GetType().Name}, LP {u.Health}, erwartet {lp}")}");
                }
            }

            // 5. Bilder und Symbole: Eintrag in SoldierSprites und NameIcons, Dateien da und gebaut
            var sprites = ((ValueTuple<UnitType, string, float>[])Welt.Konstante("SoldierSprites"))
                .ToDictionary(s => s.Item1, s => (Asset: s.Item2, Scale: s.Item3));
            var icons = ((ValueTuple<string, string>[])Welt.Konstante("NameIcons"))
                .ToDictionary(s => s.Item1, s => s.Item2);
            string mgcb = File.ReadAllText(Ordner + "AgeOfEvolutions.mgcb");
            bool Gebaut(string asset) => File.Exists(Ordner + asset + ".png") && mgcb.Contains($"/build:{asset}.png");
            foreach (var (typ, name, asset, scale, schlag, symbol) in new[]
            {
                (UnitType.SpearMan, "Speerkämpfer", "Einheiten/speerkaempfer", 1f, true, "Icons/speerkaempfer"),
                (UnitType.Skirmisher, "Plänkler", "Einheiten/plaenkler", 1f, false, "Icons/plaenkler"),
                (UnitType.Cavalry, "Ritter", "Einheiten/ritter", 1.4f, true, "Icons/ritter"),
            })
            {
                if (!sprites.TryGetValue(typ, out var s) || s.Asset != asset || Math.Abs(s.Scale - scale) > 0.01f)
                    verstoesse.Add($"{wer}: SoldierSprites für {typ} - {(sprites.ContainsKey(typ) ? $"{s.Asset}, {s.Scale}" : "fehlt")}, erwartet {asset}, {scale}");
                if (!icons.TryGetValue(name, out var ic) || ic != symbol)
                    verstoesse.Add($"{wer}: NameIcons für {name} - {ic ?? "fehlt"}, erwartet {symbol}");
                var fehlt = new List<string>();
                foreach (var farbe in new[] { "_blau", "_rot" })
                {
                    if (!Gebaut(asset + farbe)) fehlt.Add(asset + farbe);
                    for (int i = 1; i <= 8; i++)
                    {
                        if (!Gebaut($"{asset}_lauf{i}{farbe}")) fehlt.Add($"{asset}_lauf{i}{farbe}");
                        if (schlag && !Gebaut($"{asset}_schlag{i}{farbe}")) fehlt.Add($"{asset}_schlag{i}{farbe}");
                    }
                }
                if (!Gebaut(symbol)) fehlt.Add(symbol);
                if (fehlt.Count > 0)
                    verstoesse.Add($"{wer}: Bilder fehlen oder nicht in der mgcb: {string.Join(", ", fehlt.Take(5))}");
            }

            // 6. Kämpfe im Spiel (je eine frische Welt, eigene links, Gegner rechts)
            var pb = Kampf(new[] { UnitType.Skirmisher }, new[] { UnitType.Archer }, 3f);
            if (pb.B.Any(Lebt(pb.W)) || !pb.A.All(Lebt(pb.W)) || pb.A[0].Health * 2 <= pb.A[0].MaxHealth)
                verstoesse.Add($"{wer}: Plänkler gegen Bogenschütze nach {pb.S:0} s - {Stand(pb)}, erwartet der Plänkler gewinnt mit mehr als halben Lebenspunkten");
            else
                notiz.Add($"Plänkler schlägt Bogenschütze ({pb.A[0].Health}/{pb.A[0].MaxHealth} LP übrig)");

            var rb = Kampf(new[] { UnitType.Cavalry }, new[] { UnitType.Archer }, 3f);
            if (rb.B.Any(Lebt(rb.W)) || !rb.A.All(Lebt(rb.W)))
                verstoesse.Add($"{wer}: Ritter gegen Bogenschütze nach {rb.S:0} s - {Stand(rb)}, erwartet der Ritter gewinnt");
            var rm = Kampf(new[] { UnitType.Cavalry }, new[] { UnitType.Militia }, 1.2f);
            if (rm.B.Any(Lebt(rm.W)) || !rm.A.All(Lebt(rm.W)))
                verstoesse.Add($"{wer}: Ritter gegen Miliz nach {rm.S:0} s - {Stand(rm)}, erwartet der Ritter gewinnt");

            int speerRitter = ErsterTreffer(UnitType.SpearMan, UnitType.Cavalry);
            int milizRitter = ErsterTreffer(UnitType.Militia, UnitType.Cavalry);
            int speerMiliz = ErsterTreffer(UnitType.SpearMan, UnitType.Militia);
            if (!(speerRitter > milizRitter && speerRitter > speerMiliz))
                verstoesse.Add($"{wer}: ein Speerstoß nimmt dem Ritter {speerRitter} LP, ein Schwerthieb der Miliz {milizRitter}, "
                    + $"der Speer der Miliz {speerMiliz} - erwartet der Speer trifft Reiter am härtesten");
            else
                notiz.Add($"Speer gegen Ritter {speerRitter} LP je Stoß (Miliz {milizRitter}, gegen Miliz {speerMiliz})");

            var sr = Kampf(new[] { UnitType.SpearMan, UnitType.SpearMan, UnitType.SpearMan }, new[] { UnitType.Cavalry }, 1.4f);
            if (sr.B.Any(Lebt(sr.W)) || sr.A.Count(Lebt(sr.W)) < 2)
                verstoesse.Add($"{wer}: drei Speerkämpfer gegen einen Ritter nach {sr.S:0} s - {Stand(sr)}, erwartet der Ritter fällt, höchstens ein Speer mit ihm");
            else
                notiz.Add($"3 Speere fällen den Ritter in {sr.S:0} s ({sr.A.Count(Lebt(sr.W))} stehen)");

            if (verstoesse.Count == vorher)
                Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}; vorher gesperrt, Bilder und Symbole da, Laden ok");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }

    static Func<Unit, bool> Lebt(Welt w) => u => w.Map.Units.Contains(u) && u.State != UnitState.Dead && u.Health > 0;

    static string Stand((Welt W, List<Unit> A, List<Unit> B, float S) k)
        => $"eigene [{string.Join(" ", k.A.Select(u => $"{u.Type} {(Lebt(k.W)(u) ? u.Health : 0)}/{u.MaxHealth}"))}], "
         + $"Gegner [{string.Join(" ", k.B.Select(u => $"{u.Type} {(Lebt(k.W)(u) ? u.Health : 0)}/{u.MaxHealth}"))}]";

    /// <summary>
    /// Eine freie Fläche (alle Kacheln im Umkreis r begehbar, ohne Rohstoff, ohne Einheit in der
    /// Nähe), mindestens 7 Kacheln vom ersten Dorfbewohner - für einen Kampf ohne Hindernisse.
    /// </summary>
    static Vector2 Freiflaeche(Welt w, int r)
    {
        var map = w.Map;
        var start = map.WorldToGrid(w.Dorfbewohner().First().Position);
        bool Frei(int x, int y) => map.IsWalkable(x, y) && map.GetTile(x, y)?.ResourceType == null;
        return Enumerable.Range(r, map.Width - 2 * r)
            .SelectMany(x => Enumerable.Range(r, map.Height - 2 * r).Select(y => new Vector2(x, y)))
            .Where(c => Vector2.Distance(c, start) >= 7
                        && Enumerable.Range(-r, 2 * r + 1).All(dx => Enumerable.Range(-r, 2 * r + 1)
                               .All(dy => Frei((int)c.X + dx, (int)c.Y + dy)))
                        && !map.Units.Any(u => Vector2.Distance(map.WorldToGrid(u.Position), c) < r + 3))
            .OrderBy(c => Vector2.Distance(c, start))
            .First();
    }

    static Unit Setze(Welt w, UnitType typ, int besitzer, Vector2 kachel, Vector2 ort)
    {
        var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
        (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
        u.Position = ort;
        return u;
    }

    /// <summary>
    /// Ein Kampf in einer frischen Welt ohne andere Einheiten: die eigenen (Spieler 0) stehen links, die
    /// Gegner (Spieler 1) abstand Kacheln rechts davon, untereinander je eine Kachel versetzt. Die eigenen
    /// greifen den ersten Gegner an, die Gegner den ersten eigenen; es läuft, bis eine Seite ganz
    /// gefallen ist, höchstens 90 s.
    /// </summary>
    static (Welt W, List<Unit> A, List<Unit> B, float S) Kampf(UnitType[] eigene, UnitType[] feinde, float abstand)
    {
        var w = new Welt();
        int T = w.Map.TileSize;
        var c = Freiflaeche(w, 3);
        var mitte = w.Map.GridToWorld(c);
        // Nur die Kämpfer: sonst greifen auf manchen Karten nahe gegnerische Dorfbewohner mit ein
        foreach (var u in w.Map.Units.ToList())
            w.Call("DestroyUnit", u);
        var a = eigene.Select((t, i) => Setze(w, t, 0, c, mitte + new Vector2(-abstand * T / 2f, (i - (eigene.Length - 1) / 2f) * T))).ToList();
        var b = feinde.Select((t, i) => Setze(w, t, 1, c, mitte + new Vector2(abstand * T / 2f, (i - (feinde.Length - 1) / 2f) * T))).ToList();
        w.Call("AttackUnit", a, b[0]);
        w.Call("AttackUnit", b, a[0]);
        var lebt = Lebt(w);
        float s = w.LaufeBis(() => !a.Any(lebt) || !b.Any(lebt), 90f);
        return (w, a, b, s);
    }

    /// <summary>Lebenspunkte, die der erste Treffer eines eigenen angreifer einem Gegner ziel nimmt.</summary>
    static int ErsterTreffer(UnitType angreifer, UnitType ziel)
    {
        var w = new Welt();
        int T = w.Map.TileSize;
        var c = Freiflaeche(w, 3);
        var mitte = w.Map.GridToWorld(c);
        // Nur die Kämpfer: sonst greifen auf manchen Karten nahe gegnerische Dorfbewohner mit ein
        foreach (var u in w.Map.Units.ToList())
            w.Call("DestroyUnit", u);
        var a = Setze(w, angreifer, 0, c, mitte - new Vector2(0.6f * T, 0));
        var z = Setze(w, ziel, 1, c, mitte + new Vector2(0.6f * T, 0));
        int lp = z.Health;
        w.Call("AttackUnit", new List<Unit> { a }, z);
        w.LaufeBis(() => z.Health < lp, 20f);
        return lp - z.Health;
    }
}
