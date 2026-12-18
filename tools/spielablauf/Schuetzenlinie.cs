using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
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
/// Gruppe schuetzenlinie (F14, Nutzer 2026-12-18: „gut das ist der weg für die Miliz. Wie sieht das aus
/// führ die Bogenschützen“): der Schießstand forscht ab der Ritterzeit mit E den Armbrustschützen und
/// mit R den Elite-Plänkler, jede Linie für sich. Fertig, sind alle Bogenschützen bzw. Plänkler des
/// Spielers die neue Stufe (Werte, Reichweite, Sicht, Name, Bild), auch die danach ausgebildeten und die
/// geladenen; die andere Linie und die Einheiten des Gegners bleiben, was sie sind.
/// </summary>
static class Schuetzenlinie
{
    const string Ordner = "AgeOfEvolutions/AgeOfEvolutions.Core/Content/";

    public static void Pruefen(int karte, List<string> verstoesse)
    {
        const int bw = 2406, bh = 1353;
        string wer = $"Karte {karte}, Schuetzenlinie";
        int vorher = verstoesse.Count;
        var notiz = new List<string>();
        TileMap.TestNoFog = true;
        try
        {
            var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
            var w = new Welt();
            w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
            w.Set("cameraZoom", 1f);
            w.Set("cameraPosition", Vector2.Zero);
            foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
                w.P1.Resources.Add(r, 20000);
            var map = w.Map;
            var dorf = w.Dorfbewohner().First();

            void Taste(Keys k)
            {
                var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                          ButtonState.Released, ButtonState.Released, ButtonState.Released);
                w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
                w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
            }
            Building Setze(BuildingType typ, string name, float abstand)
            {
                var p = w.Bauplatz(typ, dorf, abstand);
                return map.AddBuilding((int)p.X, (int)p.Y, name, 0, BuildingRules.SizeOf(typ));
            }
            void Aufstieg(Age ziel)
            {
                while (w.P1.Ages.Current < ziel)
                {
                    w.P1.Ages.TryStart(w.P1.Resources);
                    w.P1.Ages.Update(1000f);
                }
            }
            Unit Neu(UnitType typ, int besitzer)
            {
                var bei = besitzer == 0 ? dorf : map.Units.FirstOrDefault(u => u.OwnerId == 1) ?? dorf;
                var c = w.FreieKachel(bei, 4);
                var u = map.AddUnit(typ, (int)c.X, (int)c.Y, besitzer);
                (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
                return u;
            }
            // Schießstand ausgewählt: genau diese Tasten mit diesen Namen (andere Tasten ohne Buchstaben zählen nicht)
            void ErwarteTasten(Building stand, string lage, params (string Label, string Name)[] soll)
            {
                w.Call("SelectBuilding", stand);
                w.Call("LayoutButtons");
                var da = w.TastenDetails().Select(t => (t.Label, t.Name)).ToList();
                foreach (var (label, name) in soll)
                {
                    var namen = da.Where(t => t.Label == label).Select(t => t.Name).ToList();
                    if (!namen.SequenceEqual(name == null ? [] : new[] { name }))
                        verstoesse.Add($"{wer}: {lage} - Taste {label} ist [{string.Join(",", namen)}], erwartet '{name ?? "keine"}'");
                }
            }
            void Erwarte(Welt welt, Unit u, string was, UnitLine linie, int stufe, int lp, int angriff, int reichweite, int sicht, int jetzt)
            {
                var s = u.Core.Stats;
                if ((u.MaxHealth, s.BaseAttack, u.AttackRange, s.VisionRange, u.Health) != (lp, angriff, reichweite, sicht, jetzt))
                    verstoesse.Add($"{wer}: {was} hat {u.Health}/{u.MaxHealth} LP, Angriff {s.BaseAttack}, Reichweite {u.AttackRange}, Sicht {s.VisionRange}; "
                                   + $"erwartet {jetzt}/{lp}, {angriff}, {reichweite}, {sicht}");
                string name = (string)welt.Call("UnitName", u.Type, u.OwnerId);
                if (name != linie.NameOf(stufe))
                    verstoesse.Add($"{wer}: {was} heißt '{name}', erwartet '{linie.NameOf(stufe)}'");
                var figur = ((UnitType Unit, int Stage, int Owner))welt.Call("FigureOf", u);
                if (figur != (u.Type, stufe, u.OwnerId))
                    verstoesse.Add($"{wer}: {was} zeigt das Bild {figur}, erwartet Stufe {stufe}");
            }

            for (int i = 0; i < 3; i++)
            {
                var h = w.Bauplatz(BuildingType.House, dorf, 9 + i * 2);
                map.AddBuilding((int)h.X, (int)h.Y, "Haus", 0, 2);
            }
            w.Call("UpdatePopulationLimits");
            var stand = Setze(BuildingType.ArcheryRange, "Schießstand", 6);
            var zweiter = Setze(BuildingType.ArcheryRange, "Schießstand", 12);

            // 1. Feudalzeit: Q und W bilden aus, E und R gibt es noch nicht
            Aufstieg(Age.Feudal);
            var schuetze = Neu(UnitType.Archer, 0);
            schuetze.Health = 20;
            var plaenkler = Neu(UnitType.Skirmisher, 0);
            plaenkler.Health = 12;
            var feindS = Neu(UnitType.Archer, 1);
            var feindP = Neu(UnitType.Skirmisher, 1);
            ErwarteTasten(stand, "Feudalzeit", ("Q", "Bogenschütze"), ("W", "Plänkler"), ("E", null), ("R", null));
            Erwarte(w, schuetze, "der Bogenschütze", UnitLine.Archer, 0, 30, 4, 4, 5, 20);
            Erwarte(w, plaenkler, "der Plänkler", UnitLine.Skirmisher, 0, 30, 2, 4, 5, 12);
            int gold = w.P1.Resources[Resource.Gold];
            w.Set("hudMessage", null);
            Taste(Keys.E);
            Taste(Keys.R);
            if (stand.Research.IsBusy || w.P1.Resources[Resource.Gold] != gold || w.Get("hudMessage") != null)
                verstoesse.Add($"{wer}: E oder R in der Feudalzeit - forscht {stand.Research.Current}, Meldung '{w.Get("hudMessage")}'");

            // 2. Ritterzeit: beide Linien, jede auf ihrer Taste und unabhängig von der anderen
            Aufstieg(Age.Castle);
            ErwarteTasten(stand, "Ritterzeit", ("Q", "Bogenschütze"), ("W", "Plänkler"), ("E", "Armbrustschütze"), ("R", "Elite-Plänkler"));

            // die Lebenspunkte bleiben in jedem Bild fest - ein Wolf oder Gegner soll die Messung nicht stören
            int lebenS = 20, lebenP = 12;
            float Laufe(Func<bool> fertig, float sekunden) => w.LaufeBis(() =>
            {
                if (fertig()) return true;
                (schuetze.Health, plaenkler.Health, feindS.Health, feindP.Health) = (lebenS, lebenP, 30, 30);
                return false;
            }, sekunden);
            void Forsche(Building wo, Keys taste, Tech tech, UnitLine linie, Action danach)
            {
                string neu = linie.NameOf(1);
                var kosten = TechRules.CostOf(tech);
                var vor = kosten.Keys.ToDictionary(r => r, r => w.P1.Resources[r]);
                w.Call("SelectBuilding", wo);
                w.Set("hudMessage", null);
                Taste(taste);
                foreach (var (r, menge) in kosten)
                    if (w.P1.Resources[r] != vor[r] - menge)
                        verstoesse.Add($"{wer}: {neu} - {r} {vor[r]} -> {w.P1.Resources[r]}, erwartet {menge} weniger");
                if (wo.Research.Current != tech || w.Get("hudMessage") != null)
                    verstoesse.Add($"{wer}: Taste {taste} - es forscht {wo.Research.Current?.ToString() ?? "nichts"}, Meldung '{w.Get("hudMessage")}'; erwartet {tech} ohne Meldung");
                float dauer = Laufe(() => w.P1.Techs.IsResearched(tech), TechRules.SecondsOf(tech) + 5f);
                if (!w.P1.Techs.IsResearched(tech) || Math.Abs(dauer - TechRules.SecondsOf(tech)) > 1.5f)
                    verstoesse.Add($"{wer}: {neu} nach {dauer:0.0} s {(w.P1.Techs.IsResearched(tech) ? "" : "nicht ")}erforscht, erwartet {TechRules.SecondsOf(tech)} s");
                if (w.Get("hudMessage") as string != $"{neu} erforscht")
                    verstoesse.Add($"{wer}: nach der Forschung meldet die Leiste '{w.Get("hudMessage")}', erwartet '{neu} erforscht'");
                notiz.Add($"{neu} {dauer:0} s");
                danach();
            }
            // eine frisch ausgebildete Einheit kommt schon als neue Stufe
            void Bilde(Keys taste, UnitType typ, UnitLine linie, int angriff)
            {
                string neu = linie.NameOf(1);
                var alte = map.Units.Where(u => u.OwnerId == 0 && u.Type == typ).ToHashSet();
                w.Call("SelectBuilding", stand);
                Taste(taste);
                Laufe(() => false, 0.5f);
                string status = (string)w.Call("BuildingStatus", stand);
                if (!status.Contains($"bildet aus: {neu} "))
                    verstoesse.Add($"{wer}: Status des Schießstands '{status}', erwartet 'bildet aus: {neu}'");
                Unit frisch = null;
                Laufe(() => (frisch = map.Units.FirstOrDefault(u => u.OwnerId == 0 && u.Type == typ && !alte.Contains(u))) != null, 40f);
                if (frisch == null)
                    verstoesse.Add($"{wer}: {neu} wird nicht ausgebildet");
                else
                    Erwarte(w, frisch, $"neu ausgebildeter {neu}", linie, 1, 40, angriff, 5, 6, 40);
            }

            Forsche(stand, Keys.E, Tech.Crossbowman, UnitLine.Archer, () =>
            {
                lebenS += 10;
                Erwarte(w, schuetze, "der Armbrustschütze", UnitLine.Archer, 1, 40, 5, 5, 6, lebenS);
                Erwarte(w, plaenkler, "der Plänkler neben dem Armbrustschützen", UnitLine.Skirmisher, 0, 30, 2, 4, 5, lebenP);
                Erwarte(w, feindS, "der Bogenschütze des Gegners", UnitLine.Archer, 0, 30, 4, 4, 5, feindS.Health);
            });
            ErwarteTasten(stand, "Armbrustschütze erforscht", ("Q", "Armbrustschütze"), ("W", "Plänkler"), ("E", null), ("R", "Elite-Plänkler"));
            Bilde(Keys.Q, UnitType.Archer, UnitLine.Archer, 5);
            Forsche(zweiter, Keys.R, Tech.EliteSkirmisher, UnitLine.Skirmisher, () =>
            {
                lebenP += 10;
                Erwarte(w, plaenkler, "der Elite-Plänkler", UnitLine.Skirmisher, 1, 40, 3, 5, 6, lebenP);
                Erwarte(w, schuetze, "der Armbrustschütze neben dem Elite-Plänkler", UnitLine.Archer, 1, 40, 5, 5, 6, lebenS);
                Erwarte(w, feindP, "der Plänkler des Gegners", UnitLine.Skirmisher, 0, 30, 2, 4, 5, feindP.Health);
            });
            ErwarteTasten(stand, "beide erforscht", ("Q", "Armbrustschütze"), ("W", "Elite-Plänkler"), ("E", null), ("R", null));
            Bilde(Keys.W, UnitType.Skirmisher, UnitLine.Skirmisher, 3);

            // 3. Laden: Stufe, Werte und Wunden bleiben
            (schuetze.Health, plaenkler.Health) = (17, 23);
            var gespeichert = (SaveGame)w.Call("CaptureSave");
            var geladen = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize(gespeichert)));
            foreach (var (id, was, linie, angriff, jetzt) in new[]
                     {
                         (schuetze.Id, "der geladene Armbrustschütze", UnitLine.Archer, 5, 17),
                         (plaenkler.Id, "der geladene Elite-Plänkler", UnitLine.Skirmisher, 3, 23),
                     })
                if (geladen.Map.Units.FirstOrDefault(u => u.Id == id) is { } u2)
                    Erwarte(geladen, u2, was, linie, 1, 40, angriff, 5, 6, jetzt);
                else
                    verstoesse.Add($"{wer}: nach dem Laden fehlt {was}");

            // 4. Bilder und Symbole: Dateien da und gebaut. Der Armbrustschütze schießt mit eigenen Bildern wie
            // der Bogenschütze; der Elite-Plänkler wirft aus dem Stand wie der Plänkler (noch keine Wurfbilder)
            string mgcb = File.ReadAllText(Ordner + "AgeOfEvolutions.mgcb");
            bool Gebaut(string asset) => File.Exists(Ordner + asset + ".png") && mgcb.Contains($"/build:{asset}.png");
            var figuren = ((IEnumerable<(UnitType Unit, int Stage, string Asset)>)typeof(RTSGameplayScreen)
                .GetMethod("SoldierFigures", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, null)!).ToList();
            var fehlt = new List<string>();
            foreach (var (typ, asset, name, symbol, schuss) in new[]
                     {
                         (UnitType.Archer, "Einheiten/armbrustschuetze", "Armbrustschütze", "Icons/armbrustschuetze", true),
                         (UnitType.Skirmisher, "Einheiten/elite_plaenkler", "Elite-Plänkler", "Icons/elite_plaenkler", false),
                     })
            {
                if (!figuren.Contains((typ, 1, asset)))
                    verstoesse.Add($"{wer}: SoldierFigures kennt {asset} nicht als Stufe 1 von {typ}");
                foreach (var farbe in new[] { "_blau", "_rot" })
                {
                    if (!Gebaut(asset + farbe)) fehlt.Add(asset + farbe);
                    for (int i = 1; i <= 8; i++)
                        foreach (var art in schuss ? new[] { "lauf", "schlag" } : new[] { "lauf" })
                            if (!Gebaut($"{asset}_{art}{i}{farbe}")) fehlt.Add($"{asset}_{art}{i}{farbe}");
                }
                var icons = ((ValueTuple<string, string>[])Welt.Konstante("NameIcons")).ToDictionary(s => s.Item1, s => s.Item2);
                if (icons.GetValueOrDefault(name) != symbol)
                    verstoesse.Add($"{wer}: Symbol für {name} - {icons.GetValueOrDefault(name) ?? "fehlt"}, erwartet {symbol}");
                if (!Gebaut(symbol)) fehlt.Add(symbol);
            }
            if (fehlt.Count > 0)
                verstoesse.Add($"{wer}: {fehlt.Count} Bilder fehlen oder nicht in der mgcb: {string.Join(", ", fehlt.Take(5))}");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}; je eigene Taste und Linie, Gegner unberührt, Reichweite 5, Sicht 6, Name, Bild und Symbol je Stufe, Laden ok");
    }
}
