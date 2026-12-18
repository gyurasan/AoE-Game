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
/// Gruppe einheitenlinien (F14, Nutzer 2026-12-18: „alles in Punkt 1“): die übrigen Aufstiegslinien in
/// Kaserne (R: Pikenier, Hellebardier), Stall (E: Leichte Kavallerie, R: Kavalier, Paladin) und
/// Schießstand (E: nach dem Armbrustschützen der Schwere Armbrustschütze). Je Stufe: Taste, Kosten,
/// Werte, Name, Bild und Symbol; die anderen Linien und der Gegner bleiben unberührt, Laden erhält alles.
/// Die Forschung läuft hier im Zeitraffer, die echte Dauer prüfen milizlinie und schuetzenlinie.
/// </summary>
static class Einheitenlinien
{
    const string Ordner = "AgeOfEvolutions/AgeOfEvolutions.Core/Content/";

    sealed record Stufe(Age Ab, BuildingType Wo, Keys Taste, Tech Tech, UnitType Typ, int Nr, string Name, string Bild,
                        int Lp, int Angriff, int Reichweite, int Sicht);

    static readonly Stufe[] Stufen =
    {
        new(Age.Castle, BuildingType.Barracks, Keys.R, Tech.Pikeman, UnitType.SpearMan, 1, "Pikenier", "pikenier", 55, 4, 0, 4),
        new(Age.Castle, BuildingType.Stable, Keys.E, Tech.LightCavalry, UnitType.Scout, 1, "Leichte Kavallerie", "leichte_kavallerie", 60, 7, 0, 7),
        new(Age.Castle, BuildingType.ArcheryRange, Keys.E, Tech.Crossbowman, UnitType.Archer, 1, "Armbrustschütze", "armbrustschuetze", 40, 5, 5, 6),
        new(Age.Imperial, BuildingType.Barracks, Keys.R, Tech.Halberdier, UnitType.SpearMan, 2, "Hellebardier", "hellebardier", 60, 6, 0, 4),
        new(Age.Imperial, BuildingType.Stable, Keys.R, Tech.Cavalier, UnitType.Cavalry, 1, "Kavalier", "kavalier", 140, 14, 0, 5),
        new(Age.Imperial, BuildingType.Stable, Keys.R, Tech.Paladin, UnitType.Cavalry, 2, "Paladin", "paladin", 180, 16, 0, 6),
        new(Age.Imperial, BuildingType.ArcheryRange, Keys.E, Tech.HeavyCrossbowman, UnitType.Archer, 2, "Schwerer Armbrustschütze", "schwerer_armbrustschuetze", 50, 6, 5, 6),
    };

    static readonly Dictionary<UnitType, (UnitLine Linie, string Name, int Lp, int Angriff, int Reichweite, int Sicht)> Grund = new()
    {
        [UnitType.SpearMan] = (UnitLine.Spearman, "Speerkämpfer", 45, 3, 0, 4),
        [UnitType.Scout] = (UnitLine.Scout, "Späher", 45, 3, 0, 7),
        [UnitType.Cavalry] = (UnitLine.Knight, "Ritter", 120, 12, 0, 5),
        [UnitType.Archer] = (UnitLine.Archer, "Bogenschütze", 30, 4, 4, 5),
    };

    public static void Pruefen(int karte, List<string> verstoesse)
    {
        const int bw = 2406, bh = 1353;
        string wer = $"Karte {karte}, Einheitenlinien";
        int vorher = verstoesse.Count;
        TileMap.TestNoFog = true;
        try
        {
            var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
            var w = new Welt();
            w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
            w.Set("cameraZoom", 1f);
            w.Set("cameraPosition", Vector2.Zero);
            foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
                w.P1.Resources.Add(r, 30000);
            var map = w.Map;
            var dorf = w.Dorfbewohner().First();

            void Taste(Keys k)
            {
                var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                          ButtonState.Released, ButtonState.Released, ButtonState.Released);
                w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
                w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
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
            List<(string Label, string Name)> Tasten(Building b)
            {
                w.Call("SelectBuilding", b);
                w.Call("LayoutButtons");
                return w.TastenDetails().Select(t => (t.Label, t.Name)).ToList();
            }
            void Erwarte(Welt welt, Unit u, string was, int stufe, int lp, int angriff, int reichweite, int sicht, int jetzt)
            {
                var s = u.Core.Stats;
                if ((u.MaxHealth, s.BaseAttack, u.AttackRange, s.VisionRange, u.Health) != (lp, angriff, reichweite, sicht, jetzt))
                    verstoesse.Add($"{wer}: {was} hat {u.Health}/{u.MaxHealth} LP, Angriff {s.BaseAttack}, Reichweite {u.AttackRange}, Sicht {s.VisionRange}; "
                                   + $"erwartet {jetzt}/{lp}, {angriff}, {reichweite}, {sicht}");
                string soll = stufe == 0 ? Grund[u.Type].Name : Stufen.First(x => x.Typ == u.Type && x.Nr == stufe).Name;
                string name = (string)welt.Call("UnitName", u.Type, u.OwnerId);
                if (name != soll)
                    verstoesse.Add($"{wer}: {was} heißt '{name}', erwartet '{soll}'");
                var figur = ((UnitType Unit, int Stage, int Owner))welt.Call("FigureOf", u);
                if (figur != (u.Type, stufe, u.OwnerId))
                    verstoesse.Add($"{wer}: {was} zeigt das Bild {figur}, erwartet Stufe {stufe}");
            }

            var haeuser = new Dictionary<BuildingType, Building>();
            float abstand = 6;
            foreach (var (typ, name) in new[] { (BuildingType.Barracks, "Kaserne"), (BuildingType.Stable, "Stall"), (BuildingType.ArcheryRange, "Schießstand") })
            {
                var p = w.Bauplatz(typ, dorf, abstand);
                haeuser[typ] = map.AddBuilding((int)p.X, (int)p.Y, name, 0, BuildingRules.SizeOf(typ));
                abstand += 5;
            }

            // je Art eine verwundete eigene Einheit (um 10 Punkte) und eine des Gegners
            var eigene = new Dictionary<UnitType, Unit>();
            var fremde = new Dictionary<UnitType, Unit>();
            var stufeVon = Grund.Keys.ToDictionary(t => t, _ => 0);
            foreach (var typ in Grund.Keys)
            {
                eigene[typ] = Neu(typ, 0);
                eigene[typ].Health -= 10;
                fremde[typ] = Neu(typ, 1);
            }
            void AlleWieErwartet(string lage)
            {
                foreach (var (typ, g) in Grund)
                {
                    var st = stufeVon[typ] == 0 ? null : Stufen.First(x => x.Typ == typ && x.Nr == stufeVon[typ]);
                    Erwarte(w, eigene[typ], $"{lage} - eigener {st?.Name ?? g.Name}", stufeVon[typ], st?.Lp ?? g.Lp, st?.Angriff ?? g.Angriff,
                            st?.Reichweite ?? g.Reichweite, st?.Sicht ?? g.Sicht, (st?.Lp ?? g.Lp) - 10);
                    Erwarte(w, fremde[typ], $"{lage} - {g.Name} des Gegners", 0, g.Lp, g.Angriff, g.Reichweite, g.Sicht, g.Lp);
                }
            }

            // Feudalzeit: auf E und R liegt in Stall und Schießstand nichts, in der Kaserne nur der Krieger
            Aufstieg(Age.Feudal);
            AlleWieErwartet("Feudalzeit");
            foreach (var (typ, label, name) in new[] { (BuildingType.Barracks, "R", null), (BuildingType.Stable, "E", null), (BuildingType.Stable, "R", null), (BuildingType.ArcheryRange, "E", (string)null) })
                foreach (var t in Tasten(haeuser[typ]).Where(t => t.Label == label && t.Name != name))
                    verstoesse.Add($"{wer}: Feudalzeit, {typ} - Taste {label} ist schon '{t.Name}'");

            foreach (var st in Stufen)
            {
                Aufstieg(st.Ab);
                var haus = haeuser[st.Wo];
                string taste = st.Taste.ToString();
                var namen = Tasten(haus).Where(t => t.Label == taste).Select(t => t.Name).ToList();
                if (!namen.SequenceEqual(new[] { st.Name }))
                    verstoesse.Add($"{wer}: {st.Ab}, {st.Wo} - Taste {taste} ist [{string.Join(",", namen)}], erwartet '{st.Name}'");
                var kosten = TechRules.CostOf(st.Tech);
                var vor = kosten.Keys.ToDictionary(r => r, r => w.P1.Resources[r]);
                w.Set("hudMessage", null);
                Taste(st.Taste);
                if (haus.Research.Current != st.Tech || w.Get("hudMessage") != null)
                {
                    verstoesse.Add($"{wer}: {st.Wo}, Taste {taste} - es forscht {haus.Research.Current?.ToString() ?? "nichts"}, Meldung '{w.Get("hudMessage")}'; erwartet {st.Tech}");
                    break;
                }
                foreach (var (r, menge) in kosten)
                    if (w.P1.Resources[r] != vor[r] - menge)
                        verstoesse.Add($"{wer}: {st.Name} - {r} {vor[r]} -> {w.P1.Resources[r]}, erwartet {menge} weniger");
                w.Call("UpdateResearch", TechRules.SecondsOf(st.Tech) + 1f);
                if (!w.P1.Techs.IsResearched(st.Tech) || w.Get("hudMessage") as string != $"{st.Name} erforscht")
                    verstoesse.Add($"{wer}: {st.Name} nicht erforscht, Meldung '{w.Get("hudMessage")}'");
                stufeVon[st.Typ] = st.Nr;
                AlleWieErwartet($"nach {st.Name}");
                // die Ausbildungstaste trägt den neuen Namen, der alte ist weg
                var danach = Tasten(haus).Select(t => t.Name).ToList();
                string alt = st.Nr == 1 ? Grund[st.Typ].Name : Stufen.First(x => x.Typ == st.Typ && x.Nr == st.Nr - 1).Name;
                if (danach.Count(n => n == st.Name) != 1 || danach.Contains(alt))
                    verstoesse.Add($"{wer}: nach {st.Name} zeigt {st.Wo} [{string.Join(",", danach)}]");
            }

            // Laden: Stufe, Werte und Wunden bleiben
            var gespeichert = (SaveGame)w.Call("CaptureSave");
            var geladen = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize(gespeichert)));
            foreach (var (typ, u) in eigene)
            {
                var st = Stufen.First(x => x.Typ == typ && x.Nr == stufeVon[typ]);
                if (geladen.Map.Units.FirstOrDefault(x => x.Id == u.Id) is { } u2)
                    Erwarte(geladen, u2, $"geladener {st.Name}", st.Nr, st.Lp, st.Angriff, st.Reichweite, st.Sicht, st.Lp - 10);
                else
                    verstoesse.Add($"{wer}: nach dem Laden fehlt {st.Name}");
            }

            // Bilder und Symbole: Dateien da, gebaut und als Stufe bekannt
            string mgcb = File.ReadAllText(Ordner + "AgeOfEvolutions.mgcb");
            bool Gebaut(string asset) => File.Exists(Ordner + asset + ".png") && mgcb.Contains($"/build:{asset}.png");
            var figuren = ((IEnumerable<(UnitType Unit, int Stage, string Asset)>)typeof(RTSGameplayScreen)
                .GetMethod("SoldierFigures", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, null)!).ToList();
            var icons = ((ValueTuple<string, string>[])Welt.Konstante("NameIcons")).ToDictionary(s => s.Item1, s => s.Item2);
            var fehlt = new List<string>();
            foreach (var st in Stufen)
            {
                string bild = "Einheiten/" + st.Bild, symbol = "Icons/" + st.Bild;
                if (!figuren.Contains((st.Typ, st.Nr, bild)))
                    verstoesse.Add($"{wer}: SoldierFigures kennt {bild} nicht als Stufe {st.Nr} von {st.Typ}");
                if (icons.GetValueOrDefault(st.Name) != symbol)
                    verstoesse.Add($"{wer}: Symbol für {st.Name} - {icons.GetValueOrDefault(st.Name) ?? "fehlt"}, erwartet {symbol}");
                if (!Gebaut(symbol)) fehlt.Add(symbol);
                foreach (var farbe in new[] { "_blau", "_rot" })
                {
                    if (!Gebaut(bild + farbe)) fehlt.Add(bild + farbe);
                    for (int i = 1; i <= 8; i++)
                        foreach (var art in new[] { "lauf", "schlag" })
                            if (!Gebaut($"{bild}_{art}{i}{farbe}")) fehlt.Add($"{bild}_{art}{i}{farbe}");
                }
            }
            if (fehlt.Count > 0)
                verstoesse.Add($"{wer}: {fehlt.Count} Bilder fehlen oder nicht in der mgcb: {string.Join(", ", fehlt.Take(5))}");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(", ", Stufen.Select(s => s.Name))}; Taste, Kosten, Werte, Name, Bild und Symbol je Stufe, Gegner unberührt, Laden ok");
    }
}
