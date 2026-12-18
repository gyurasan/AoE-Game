using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Age = AoE.Core.Economy.Age;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using Tech = AoE.Core.Economy.Tech;
using TechRules = AoE.Core.Economy.TechRules;
using UnitLine = AoE.Core.Economy.UnitLine;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe milizlinie (F14, Nutzer 2026-12-18: „In AoE II wird sie in der Feudalzeit zum Krieger und
/// später zum Schwertkämpfer ... das würde ich auch gerne ähnlich machen“): die Kaserne forscht mit
/// Taste E die nächste Stufe der Miliz - Krieger ab der Feudalzeit, Schwertkämpfer ab der Ritterzeit,
/// Langschwertkämpfer ab der Imperialzeit, immer nur die nächste. Fertig, sind alle Milizen des
/// Spielers die neue Stufe (Werte, Name, Bild), auch die danach ausgebildeten und die geladenen; die
/// des Gegners bleiben, was sie sind. E meldet nichts Falsches („beschäftigt“), obwohl drei
/// Forschungen auf derselben Taste liegen.
/// </summary>
static class Milizlinie
{
    const string Ordner = "AgeOfEvolutions/AgeOfEvolutions.Core/Content/";

    public static void Pruefen(int karte, List<string> verstoesse)
    {
        const int bw = 2406, bh = 1353;
        string wer = $"Karte {karte}, Milizlinie";
        int vorher = verstoesse.Count;
        var notiz = new List<string>();
        TileMap.TestNoFog = true;
        try
        {
            var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
            Welt NeueWelt()
            {
                var neu = new Welt();
                neu.Set("screenBounds", new Rectangle(0, 0, bw, bh));
                neu.Set("cameraZoom", 1f);
                neu.Set("cameraPosition", Vector2.Zero);
                foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
                    neu.P1.Resources.Add(r, 20000);
                return neu;
            }
            void Taste(Welt w, Keys k)
            {
                var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                          ButtonState.Released, ButtonState.Released, ButtonState.Released);
                w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
                w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
            }
            List<(string Label, string Name)> Tasten(Welt w)
            {
                w.Call("LayoutButtons");
                return w.TastenDetails().Select(t => (t.Label, t.Name)).ToList();
            }
            string Liste(Welt w) => string.Join(" ", Tasten(w).Select(x => x.Label + ":" + x.Name));
            Building Setze(Welt w, BuildingType typ, string name, float abstand)
            {
                var p = w.Bauplatz(typ, w.Dorfbewohner().First(), abstand);
                return w.Map.AddBuilding((int)p.X, (int)p.Y, name, 0, BuildingRules.SizeOf(typ));
            }
            void Aufstieg(Welt w, Age ziel)
            {
                while (w.P1.Ages.Current < ziel)
                {
                    w.P1.Ages.TryStart(w.P1.Resources);
                    w.P1.Ages.Update(1000f);
                }
            }
            // Kaserne ausgewählt: Q heißt wie die Stufe, E ist genau die erwartete Forschung (oder keine)
            void ErwarteTasten(Welt w, Building kaserne, string q, string e, string lage)
            {
                w.Call("SelectBuilding", kaserne);
                var tasten = Tasten(w);
                var forscht = tasten.Where(t => t.Label == "E").Select(t => t.Name).ToList();
                if (!tasten.Any(t => t.Label == "Q" && t.Name == q) || !forscht.SequenceEqual(e == null ? [] : new[] { e }))
                    verstoesse.Add($"{wer}: {lage} - Tasten [{Liste(w)}], erwartet Q:{q} und {(e == null ? "kein E" : "E:" + e)}");
            }
            void ErwarteMiliz(Welt w, Unit u, string was, int stufe, int lp, int angriff, int jetzt)
            {
                string name = (string)w.Call("UnitName", u.Type, u.OwnerId);
                var figur = ((UnitType Unit, int Stage, int Owner))w.Call("FigureOf", u);
                if (u.MaxHealth != lp || u.Core.Stats.BaseAttack != angriff || u.Health != jetzt)
                    verstoesse.Add($"{wer}: {was} hat {u.Health}/{u.MaxHealth} LP, Angriff {u.Core.Stats.BaseAttack}; erwartet {jetzt}/{lp} und {angriff}");
                if (name != UnitLine.Militia.NameOf(stufe))
                    verstoesse.Add($"{wer}: {was} heißt '{name}', erwartet '{UnitLine.Militia.NameOf(stufe)}'");
                if (figur != (UnitType.Militia, stufe, u.OwnerId))
                    verstoesse.Add($"{wer}: {was} zeigt das Bild {figur}, erwartet Stufe {stufe}");
            }

            var w = NeueWelt();
            var map = w.Map;
            var dorf = w.Dorfbewohner().First();
            for (int i = 0; i < 3; i++)
            {
                var h = w.Bauplatz(BuildingType.House, dorf, 9 + i * 2);
                map.AddBuilding((int)h.X, (int)h.Y, "Haus", 0, 2);
            }
            w.Call("UpdatePopulationLimits");
            var kaserne = Setze(w, BuildingType.Barracks, "Kaserne", 6);
            Unit Neu(UnitType typ, int besitzer)
            {
                var bei = besitzer == 0 ? dorf : map.Units.FirstOrDefault(u => u.OwnerId == 1) ?? dorf;
                var c = w.FreieKachel(bei, 4);
                var u = map.AddUnit(typ, (int)c.X, (int)c.Y, besitzer);
                (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
                return u;
            }

            // 1. Dunkle Zeit: nur die Miliz, E tut nichts
            var miliz = Neu(UnitType.Militia, 0);
            miliz.Health = 25;
            var feind = Neu(UnitType.Militia, 1);
            var speer = Neu(UnitType.SpearMan, 0);
            ErwarteTasten(w, kaserne, "Miliz", null, "Dunkle Zeit");
            ErwarteMiliz(w, miliz, "die Miliz", 0, 40, 4, 25);
            int nahrung = w.P1.Resources[Resource.Food];
            w.Set("hudMessage", null);
            Taste(w, Keys.E);
            if (kaserne.Research.IsBusy || w.P1.Resources[Resource.Food] != nahrung || w.Get("hudMessage") != null)
                verstoesse.Add($"{wer}: E in der Dunklen Zeit - forscht {kaserne.Research.Current}, Meldung '{w.Get("hudMessage")}'");

            // 2. bis 4. Je Zeitalter die nächste Stufe
            int leben = 25;
            foreach (var (zeit, tech, stufe, lp, angriff, mehr, naechste) in new[]
                     {
                         (Age.Feudal, Tech.ManAtArms, 1, 45, 6, 5, "Schwertkämpfer"),
                         (Age.Castle, Tech.Swordsman, 2, 55, 9, 10, "Langschwertkämpfer"),
                         (Age.Imperial, Tech.LongSwordsman, 3, 60, 11, 5, null),
                     })
            {
                string alt = UnitLine.Militia.NameOf(stufe - 1), neu = UnitLine.Militia.NameOf(stufe), lage = AoE.Core.Economy.AgeRules.NameOf(zeit);
                if (stufe == 1)
                {
                    Aufstieg(w, zeit);
                }
                else
                {
                    // noch im vorigen Zeitalter: die nächste Stufe gibt es nicht
                    ErwarteTasten(w, kaserne, alt, null, $"vor der {lage}");
                    Aufstieg(w, zeit);
                }
                ErwarteTasten(w, kaserne, alt, neu, lage);
                var kosten = TechRules.CostOf(tech);
                var vor = kosten.Keys.ToDictionary(r => r, r => w.P1.Resources[r]);
                w.Set("hudMessage", null);
                Taste(w, Keys.E);
                foreach (var (r, menge) in kosten)
                    if (w.P1.Resources[r] != vor[r] - menge)
                        verstoesse.Add($"{wer}: {neu} - {r} {vor[r]} -> {w.P1.Resources[r]}, erwartet {menge} weniger");
                if (kaserne.Research.Current != tech)
                    verstoesse.Add($"{wer}: E in der {lage} - es forscht {kaserne.Research.Current?.ToString() ?? "nichts"}, erwartet {tech}");
                if (w.Get("hudMessage") is string falsch)
                    verstoesse.Add($"{wer}: E für {neu} meldet '{falsch}', erwartet nichts");
                Taste(w, Keys.E);   // läuft schon: nichts, auch keine Meldung
                if (w.Get("hudMessage") is string zweite)
                    verstoesse.Add($"{wer}: E ein zweites Mal bei {neu} meldet '{zweite}', erwartet nichts");
                ErwarteTasten(w, kaserne, alt, null, $"{neu} läuft");
                // bis zum Schluss bei festen Lebenspunkten - ein Wolf oder Gegner soll die Messung nicht stören
                float dauer = w.LaufeBis(() =>
                {
                    if (w.P1.Techs.IsResearched(tech)) return true;
                    miliz.Health = leben;
                    return false;
                }, TechRules.SecondsOf(tech) + 5f);
                if (!w.P1.Techs.IsResearched(tech) || Math.Abs(dauer - TechRules.SecondsOf(tech)) > 1.5f)
                {
                    verstoesse.Add($"{wer}: {neu} nach {dauer:0.0} s {(w.P1.Techs.IsResearched(tech) ? "" : "nicht ")}erforscht, erwartet {TechRules.SecondsOf(tech)} s");
                    return;
                }
                if (w.Get("hudMessage") as string != $"{neu} erforscht")
                    verstoesse.Add($"{wer}: nach der Forschung meldet die Leiste '{w.Get("hudMessage")}', erwartet '{neu} erforscht'");
                leben += mehr;
                ErwarteMiliz(w, miliz, $"die Miliz als {neu}", stufe, lp, angriff, leben);
                ErwarteMiliz(w, feind, "die Miliz des Gegners", 0, 40, 4, feind.Health);
                ErwarteTasten(w, kaserne, neu, null, $"{neu} erforscht");
                notiz.Add($"{neu} {dauer:0} s {miliz.MaxHealth}/{miliz.Core.Stats.BaseAttack}");

                // eine frisch ausgebildete kommt schon als neue Stufe
                int n = map.Units.Count(u => u.OwnerId == 0 && u.Type == UnitType.Militia);
                w.Call("SelectBuilding", kaserne);
                Taste(w, Keys.Q);
                w.LaufeBis(() => false, 0.5f);
                string status = (string)w.Call("BuildingStatus", kaserne);
                if (!status.Contains($"bildet aus: {neu} "))
                    verstoesse.Add($"{wer}: Status der Kaserne '{status}', erwartet 'bildet aus: {neu}'");
                w.LaufeBis(() => map.Units.Count(u => u.OwnerId == 0 && u.Type == UnitType.Militia) > n, 26f);
                if (map.Units.Count(u => u.OwnerId == 0 && u.Type == UnitType.Militia) <= n)
                    verstoesse.Add($"{wer}: {neu} wird nicht ausgebildet");
                else
                    ErwarteMiliz(w, map.Units.Last(u => u.OwnerId == 0 && u.Type == UnitType.Militia), $"neu ausgebildeter {neu}", stufe, lp, angriff, lp);
            }
            if (speer.MaxHealth != 45 || (string)w.Call("UnitName", speer.Type, 0) != "Speerkämpfer"
                || ((UnitType, int, int))w.Call("FigureOf", speer) != (UnitType.SpearMan, 0, 0))
                verstoesse.Add($"{wer}: der Speerkämpfer ist betroffen - {speer.MaxHealth} LP, '{w.Call("UnitName", speer.Type, 0)}', {w.Call("FigureOf", speer)}");

            // 5. Laden: Stufe, Werte und Wunden bleiben
            miliz.Health = 33;
            var stand = (SaveGame)w.Call("CaptureSave");
            var geladen = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize(stand)));
            var m2 = geladen.Map.Units.FirstOrDefault(u => u.Id == miliz.Id);
            if (m2 == null)
                verstoesse.Add($"{wer}: nach dem Laden fehlt die Miliz");
            else
                ErwarteMiliz(geladen, m2, "der geladene Langschwertkämpfer", 3, 60, 11, 33);

            // 6. Wer den Krieger auslässt, bekommt auch in der Imperialzeit zuerst ihn angeboten
            var spaet = NeueWelt();
            var kaserne2 = Setze(spaet, BuildingType.Barracks, "Kaserne", 6);
            Aufstieg(spaet, Age.Imperial);
            ErwarteTasten(spaet, kaserne2, "Miliz", "Krieger", "Imperialzeit ohne Krieger");
            // E startet genau ihn; die beiden anderen Forschungen auf derselben Taste melden nicht „beschäftigt“
            spaet.Set("hudMessage", null);
            Taste(spaet, Keys.E);
            if (kaserne2.Research.Current != Tech.ManAtArms || spaet.Get("hudMessage") != null)
                verstoesse.Add($"{wer}: E in der Imperialzeit ohne Krieger - es forscht {kaserne2.Research.Current?.ToString() ?? "nichts"}, Meldung '{spaet.Get("hudMessage")}'; erwartet ManAtArms ohne Meldung");

            // 7. Bilder und Symbole: je Stufe ein eigenes, Dateien da und gebaut. Die Miliz trägt Fell und
            // Mütze (krieger_*), der Krieger Helm und Brustpanzer (miliz_*) - sonst sähe der Aufstieg wie
            // ein Abstieg aus
            string mgcb = File.ReadAllText(Ordner + "AgeOfEvolutions.mgcb");
            bool Gebaut(string asset) => File.Exists(Ordner + asset + ".png") && mgcb.Contains($"/build:{asset}.png");
            var bilder = new List<string>
            {
                ((ValueTuple<UnitType, string, float>[])Welt.Konstante("SoldierSprites")).First(s => s.Item1 == UnitType.Militia).Item2,
            };
            bilder.AddRange(((Dictionary<UnitType, (UnitLine Line, string[] Sprites)>)Welt.Konstante("UnitLines"))[UnitType.Militia].Sprites);
            var soll = new[] { "Einheiten/krieger", "Einheiten/miliz", "Einheiten/schwertkaempfer", "Einheiten/langschwertkaempfer" };
            if (!bilder.SequenceEqual(soll))
                verstoesse.Add($"{wer}: Bilder der Stufen [{string.Join(" ", bilder)}], erwartet [{string.Join(" ", soll)}]");
            var fehlt = new List<string>();
            foreach (var asset in bilder)
                foreach (var farbe in new[] { "_blau", "_rot" })
                {
                    if (!Gebaut(asset + farbe)) fehlt.Add(asset + farbe);
                    for (int i = 1; i <= 8; i++)
                        foreach (var art in new[] { "lauf", "schlag" })
                            if (!Gebaut($"{asset}_{art}{i}{farbe}")) fehlt.Add($"{asset}_{art}{i}{farbe}");
                }
            var icons = ((ValueTuple<string, string>[])Welt.Konstante("NameIcons")).ToDictionary(s => s.Item1, s => s.Item2);
            foreach (var (name, symbol) in new[]
                     {
                         ("Miliz", "Icons/krieger"), ("Krieger", "Icons/miliz"),
                         ("Schwertkämpfer", "Icons/schwertkaempfer"), ("Langschwertkämpfer", "Icons/langschwertkaempfer"),
                     })
            {
                if (icons.GetValueOrDefault(name) != symbol)
                    verstoesse.Add($"{wer}: Symbol für {name} - {icons.GetValueOrDefault(name) ?? "fehlt"}, erwartet {symbol}");
                if (!Gebaut(symbol)) fehlt.Add(symbol);
            }
            if (fehlt.Count > 0)
                verstoesse.Add($"{wer}: Bilder fehlen oder nicht in der mgcb: {string.Join(", ", fehlt.Take(5))}");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)} (LP/Angriff); immer nur die nächste Stufe, Gegner unberührt, Name, Bild und Symbol je Stufe, Laden ok");
    }
}
