using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Age = AoE.Core.Economy.Age;
using AgeProgress = AoE.Core.Economy.AgeProgress;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using HealRules = AoE.Core.Combat.HealRules;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe kloster (F16, Nutzer 2026-12-17: „haben alle gebäude bis auf Weltwunder auch einen
/// Sinn. Zum Beispiel kloster haben mönche die Heilen“ → „ja“): das Kloster bildet in der
/// Ritterzeit mit Taste Q einen Mönch aus (100 Gold, 51 s). Ein untätiger Mönch heilt eine
/// verwundete eigene Einheit in der Nähe von selbst, HealRules.HP_PER_SECOND Lebenspunkte je
/// Sekunde, bis sie voll ist, und steht dann wieder untätig. Mit dem Mönch ausgewählt ist der
/// Linksklick auf eine verwundete eigene Einheit ein Heilauftrag (statt sie auszuwählen): er läuft
/// hin, heilt und folgt ihr, wenn sie weggeht. Belagerungsgeräte, Gegner und sich selbst heilt er
/// nicht; ein Laufbefehl beendet das Heilen; der Heilauftrag übersteht Speichern und Laden; der
/// Mönch kämpft nicht.
/// </summary>
static class Kloster
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        const int bw = 2406, bh = 1353;
        string wer = $"Karte {karte}, Kloster";
        int vorher = verstoesse.Count;
        var notiz = new List<string>();
        var w = new Welt();
        w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        var map = w.Map;
        KlosterFeld.Ebnen(map);   // kein Wald, kein Wasser: jede freie Kachel ist erreichbar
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
        List<(string Label, string Name)> Tasten()
        {
            w.Call("LayoutButtons");
            return ((System.Collections.IEnumerable)w.Get("_buttons")).Cast<object>()
                .Select(b => ((string)b.GetType().GetField("Label").GetValue(b), (string)b.GetType().GetField("Name").GetValue(b)))
                .ToList();
        }
        Unit Neu(UnitType typ, int besitzer, Vector2 kachel)
        {
            var u = map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
            (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
            return u;
        }
        float Kacheln(Unit a, Unit b) => Vector2.Distance(a.Position, b.Position) / T;
        string Lage(Unit m) => $"Zustand {m.State}, Ziel {m.HealTarget?.Type.ToString() ?? "-"}";
        // Ein Linksklick auf die Figur (knapp über den Füßen), wie der Spieler klickt
        void KlickAuf(Unit u) => w.Linksklick(u.Position - new Vector2(0, 12));

        TileMap.TestNoFog = true;
        try
        {
            // Aufbau: Ritterzeit, vier Häuser, ein fertiges Kloster
            ages.TryStart(w.P1.Resources);
            ages.Update(1000f);
            ages.TryStart(w.P1.Resources);
            ages.Update(1000f);
            if (ages.Current != Age.Castle)
            {
                verstoesse.Add($"{wer}: Aufbau - Zeitalter {ages.Current}, erwartet Castle");
                return;
            }
            var dorf = w.Dorfbewohner().ToList();
            for (int i = 0; i < 4; i++)
            {
                var h = w.Bauplatz(BuildingType.House, dorf[0], 9 + i * 2);
                map.AddBuilding((int)h.X, (int)h.Y, "Haus", 0, 2);
            }
            w.Call("UpdatePopulationLimits");
            var platz = w.Bauplatz(BuildingType.Monastery, dorf[0], 6);
            var kloster = map.AddBuilding((int)platz.X, (int)platz.Y, "Kloster", 0,
                                          BuildingRules.SizeOf(BuildingType.Monastery));
            w.Call("SelectBuilding", kloster);

            // 1. Ausbildung: Taste Q, 100 Gold, 51 s, ein Mönch ohne Angriff
            var tasten = Tasten();
            if (!tasten.Any(t => t.Label == "Q" && t.Name == "Mönch"))
                verstoesse.Add($"{wer}: Tasten im Kloster [{string.Join(" ", tasten.Select(t => t.Label + ":" + t.Name))}], erwartet Q:Mönch");
            int gold = w.P1.Resources[Resource.Gold];
            Taste(Keys.Q);
            if (gold - w.P1.Resources[Resource.Gold] != 100)
                verstoesse.Add($"{wer}: der Mönch kostete {gold - w.P1.Resources[Resource.Gold]} Gold, erwartet 100");
            float dauer = w.LaufeBis(() => map.Units.Any(u => u.OwnerId == 0 && u.Type == UnitType.Monk), 60f);
            var moench = map.Units.FirstOrDefault(u => u.OwnerId == 0 && u.Type == UnitType.Monk);
            if (moench == null)
            {
                verstoesse.Add($"{wer}: nach {dauer:0} s kein Mönch (Ausbildung {kloster.Training.Count}, Bevölkerung {w.P1.PopulationCount}/{w.P1.PopulationLimit})");
                return;
            }
            if (Math.Abs(dauer - 51f) > 1.5f)
                verstoesse.Add($"{wer}: Ausbildung dauerte {dauer:0.0} s, erwartet 51 s");
            if (moench.Core is not AoE.Core.Entities.Monk || moench.AttackPower != 0)
                verstoesse.Add($"{wer}: Mönch mit Kern {moench.Core.GetType().Name}, Angriff {moench.AttackPower}");
            notiz.Add($"ausgebildet in {dauer:0} s");

            // 2. Von selbst: eine verwundete Miliz rund 3 Kacheln weg wird geheilt, bis sie voll ist
            var p1 = Neu(UnitType.Militia, 0, w.FreieKachel(moench, 3));
            p1.Health = 10;
            w.LaufeBis(() => moench.HealTarget == p1, 2f);
            if (moench.HealTarget != p1)
                verstoesse.Add($"{wer}: eine verwundete Miliz {Kacheln(moench, p1):0.0} Kacheln weg - der untätige Mönch heilt sie nicht von selbst ({Lage(moench)})");
            else
            {
                w.LaufeBis(() => moench.State == UnitState.Healing, 10f);
                int start = p1.Health;
                w.LaufeBis(() => false, 10f);
                int plus = p1.Health - start;
                float soll = 10f * HealRules.HP_PER_SECOND;
                if (plus < soll - 1.5f || plus > soll + 1.5f)
                    verstoesse.Add($"{wer}: in 10 s +{plus} Lebenspunkte, erwartet rund {soll:0} ({Lage(moench)}, Abstand {Kacheln(moench, p1):0.0})");
                float voll = w.LaufeBis(() => p1.Health >= p1.MaxHealth, 60f);
                if (p1.Health != p1.MaxHealth)
                    verstoesse.Add($"{wer}: nach {voll:0} s hat die Miliz {p1.Health}/{p1.MaxHealth} Lebenspunkte");
                w.LaufeBis(() => moench.HealTarget == null && moench.State == UnitState.Idle, 2f);
                if (moench.HealTarget != null || moench.State != UnitState.Idle)
                    verstoesse.Add($"{wer}: nach dem Heilen nicht untätig ({Lage(moench)})");
                notiz.Add($"von selbst +{plus} in 10 s");
            }

            // 3. Auf Befehl: eine Miliz rund 10 Kacheln weg (außer der Suchweite) heilt er erst nach
            //    dem Linksklick; der Klick wählt sie nicht aus, der Mönch läuft hin und heilt
            var p2 = Neu(UnitType.Militia, 0, w.FreieKachel(moench, 10));
            p2.Health = 15;
            float weit = Kacheln(moench, p2);
            w.LaufeBis(() => false, 2f);
            if (weit > HealRules.SEARCH_TILES + 0.5f && moench.HealTarget != null)
                verstoesse.Add($"{wer}: der Mönch heilt von selbst {weit:0.0} Kacheln weit, sucht aber nur {HealRules.SEARCH_TILES} ({Lage(moench)})");
            w.Waehle(new List<Unit> { moench });
            KlickAuf(p2);
            var auswahl = w.Auswahl();
            if (auswahl.Count != 1 || auswahl[0] != moench)
                verstoesse.Add($"{wer}: der Klick auf die Verwundete wählte aus ({string.Join(" ", auswahl.Select(u => u.Type))}) statt den Mönch zu schicken");
            if (moench.HealTarget != p2)
                verstoesse.Add($"{wer}: Linksklick mit dem Mönch auf die verwundete Miliz {weit:0.0} Kacheln weg - kein Heilauftrag ({Lage(moench)})");
            else
            {
                float hin = w.LaufeBis(() => moench.State == UnitState.Healing, 30f);
                if (moench.State != UnitState.Healing)
                    verstoesse.Add($"{wer}: nach {hin:0} s heilt der Mönch nicht ({Lage(moench)}, Abstand {Kacheln(moench, p2):0.0})");
                else
                {
                    if (Kacheln(moench, p2) > HealRules.RANGE_TILES + 0.01f)
                        verstoesse.Add($"{wer}: der Mönch heilt aus {Kacheln(moench, p2):0.0} Kacheln, Reichweite {HealRules.RANGE_TILES}");
                    int h2 = p2.Health;
                    w.LaufeBis(() => false, 4f);
                    if (p2.Health <= h2)
                        verstoesse.Add($"{wer}: der Mönch steht bei der Miliz, sie bekommt aber nichts ({h2} -> {p2.Health})");
                    notiz.Add($"auf Befehl {weit:0} Kacheln, nach {hin:0} s am Patienten");
                }
            }

            // 4. Die Patientin geht weg: der Mönch folgt ihr und heilt weiter
            if (moench.HealTarget == p2 && p2.Health < p2.MaxHealth)
            {
                var weg = w.FreieKachel(p2, 7);
                w.Call("IssueCommand", 0, new List<Unit> { p2 }, weg);
                float folge = w.LaufeBis(() => p2.State == UnitState.Idle && moench.State == UnitState.Healing
                                             && Kacheln(moench, p2) <= HealRules.RANGE_TILES, 40f);
                if (moench.HealTarget != p2 || moench.State != UnitState.Healing || Kacheln(moench, p2) > HealRules.RANGE_TILES)
                    verstoesse.Add($"{wer}: die Miliz ging 7 Kacheln weg - der Mönch folgt nicht ({Lage(moench)}, Abstand {Kacheln(moench, p2):0.0}, nach {folge:0} s)");
                else
                    notiz.Add($"folgt nach {folge:0} s");
            }
            w.LaufeBis(() => p2.Health >= p2.MaxHealth, 40f);
            w.LaufeBis(() => moench.State == UnitState.Idle, 2f);

            // 5. Was er nicht heilt: ein Rammbock (Geräte reparieren Dorfbewohner), einen Gegner, sich selbst
            var ramm = Neu(UnitType.Ram, 0, w.FreieKachel(moench, 2));
            ramm.Health = ramm.MaxHealth / 2;
            var fremd = Neu(UnitType.Villager, 1, w.FreieKachel(moench, 2));
            fremd.Health = 5;
            moench.Health = moench.MaxHealth - 10;
            w.LaufeBis(() => false, 4f);
            if (moench.HealTarget != null)
                verstoesse.Add($"{wer}: der Mönch heilt {moench.HealTarget.Type} von Spieler {moench.HealTarget.OwnerId} ({Lage(moench)})");
            if (ramm.Health != ramm.MaxHealth / 2 || fremd.Health != 5 || moench.Health != moench.MaxHealth - 10)
                verstoesse.Add($"{wer}: geheilt wurde, was nicht soll - Rammbock {ramm.Health}/{ramm.MaxHealth}, Gegner {fremd.Health}, Mönch {moench.Health}/{moench.MaxHealth}");
            w.Waehle(new List<Unit> { moench });
            KlickAuf(ramm);
            if (moench.HealTarget != null)
                verstoesse.Add($"{wer}: Klick mit dem Mönch auf den Rammbock gibt einen Heilauftrag");
            moench.Health = moench.MaxHealth;

            // 6. Ein Laufbefehl beendet das Heilen
            var p3 = Neu(UnitType.Archer, 0, w.FreieKachel(moench, 2));
            p3.Health = 5;
            w.LaufeBis(() => moench.State == UnitState.Healing && moench.HealTarget == p3, 4f);
            if (moench.HealTarget != p3)
                verstoesse.Add($"{wer}: den verwundeten Bogenschützen nebenan heilt der Mönch nicht von selbst ({Lage(moench)})");
            var ziel = w.FreieKachel(moench, 14);
            w.Call("IssueCommand", 0, new List<Unit> { moench }, ziel);
            if (moench.HealTarget != null || moench.State != UnitState.Moving)
                verstoesse.Add($"{wer}: ein Laufbefehl beendet das Heilen nicht ({Lage(moench)})");
            w.LaufeBis(() => moench.State == UnitState.Idle, 40f);
            if (Kacheln(moench, p3) > HealRules.SEARCH_TILES + 0.5f)
            {
                int h3 = p3.Health;
                w.LaufeBis(() => false, 3f);
                if (p3.Health != h3)
                    verstoesse.Add($"{wer}: nach dem Laufbefehl {Kacheln(moench, p3):0.0} Kacheln weg wird weiter geheilt ({h3} -> {p3.Health})");
            }

            // 7. Speichern und Laden mitten im Heilen: Auftrag und Zustand bleiben
            w.Waehle(new List<Unit> { moench });
            KlickAuf(p3);
            w.LaufeBis(() => moench.State == UnitState.Healing, 40f);
            if (moench.State != UnitState.Healing || moench.HealTarget != p3)
                verstoesse.Add($"{wer}: vor dem Speichern heilt der Mönch den Bogenschützen nicht ({Lage(moench)}, Abstand {Kacheln(moench, p3):0.0})");
            else
            {
                var stand = (SaveGame)w.Call("CaptureSave");
                var geladen = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize(stand)));
                var m2 = geladen.Map.Units.FirstOrDefault(u => u.Id == moench.Id);
                var p3b = geladen.Map.Units.FirstOrDefault(u => u.Id == p3.Id);
                if (m2 == null || p3b == null)
                    verstoesse.Add($"{wer}: nach dem Laden fehlt der Mönch oder der Bogenschütze");
                else if (m2.Type != UnitType.Monk || m2.HealTarget != p3b || m2.State != UnitState.Healing)
                    verstoesse.Add($"{wer}: geladen {m2.Type} {Lage(m2)}, erwartet Healing mit dem Bogenschützen");
                else
                {
                    int h = p3b.Health;
                    geladen.LaufeBis(() => false, 4f);
                    if (p3b.Health <= h)
                        verstoesse.Add($"{wer}: geladen heilt der Mönch nicht weiter ({h} -> {p3b.Health})");
                    else
                        notiz.Add("Laden ok");
                }
            }

            // 8. Der Mönch kämpft nicht - weder von selbst noch auf Klick
            var gegner = Neu(UnitType.Militia, 1, w.FreieKachel(moench, 1));
            w.LaufeBis(() => false, 2f);
            w.Waehle(new List<Unit> { moench });
            KlickAuf(gegner);
            w.LaufeBis(() => false, 1f);
            if (moench.UnitTarget != null || moench.State == UnitState.Attacking)
                verstoesse.Add($"{wer}: der Mönch greift an (Ziel {moench.UnitTarget?.Type}, Zustand {moench.State})");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}");
    }
}
