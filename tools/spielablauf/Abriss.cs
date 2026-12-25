using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe abriss (Bugliste 2026-12-20, Nutzer: „die angefangene Arbeit eines Dorfbewohners … nicht wieder
/// löschen“): ein ausgewähltes eigenes Gebäude verschwindet mit Entf oder der Rücktaste
/// (RTSGameplayScreen.DemolishBuilding). Ein fertiges Gebäude erstattet die Hälfte seiner Kosten (Nutzer
/// 2026-12-25), eine Baustelle den nicht verbauten Teil ganz und den verbauten halb; laufende Ausbildung
/// kommt voll zurück. Stadtzentrum und fremde Gebäude bleiben stehen. Die
/// Leiste nennt die Taste.
/// </summary>
static class Abriss
{
    const int Bw = 2406, Bh = 1353;
    static readonly Resource[] Vier = { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone };

    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Abriss";
        int vorher = verstoesse.Count;
        var notiz = new List<string>();
        var w = new Welt();
        w.Set("screenBounds", new Rectangle(0, 0, Bw, Bh));
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        foreach (var r in Vier)
            w.P1.Resources.Add(r, 3000);
        var dorf = w.Dorfbewohner().ToList();
        var bauer = dorf[0];

        int[] Stand() => Vier.Select(r => w.P1.Resources[r]).ToArray();
        string Text(int[] s) => string.Join("/", s);
        bool Weg(Building b) => !w.Map.Buildings.Contains(b);
        bool Reisse(int owner, Building b) => (bool)w.Call("DemolishBuilding", owner, b);
        Building Setze(BuildingType typ, float abstand, List<Unit> bauer)
        {
            var c = w.Bauplatz(typ, dorf[0], abstand);
            if (!(bool)w.Call("PlaceBuildingFor", 0, typ, c, bauer))
                throw new InvalidOperationException($"{typ} ließ sich bei {c} nicht setzen");
            return w.Map.Buildings.First(b => b.X == (int)c.X && b.Y == (int)c.Y && b.OwnerId == 0);
        }
        int[] Kosten(BuildingType typ, float anteil)
        {
            var k = BuildingRules.CostOf(typ);
            return Vier.Select(r => k.TryGetValue(r, out int n) ? (int)(n * anteil) : 0).ToArray();
        }
        var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
        void Taste(Keys k)
        {
            var maus = new MouseState(Bw / 2, Bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                      ButtonState.Released, ButtonState.Released, ButtonState.Released);
            w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
            w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
        }

        // 1) Eine Baustelle, an der noch nichts gebaut ist: alles kommt zurück, der Bauer ist frei
        var r0 = Stand();
        var site = Setze(BuildingType.Barracks, 8, new List<Unit> { bauer });
        if (!Reisse(0, site))
            verstoesse.Add($"{wer}: eigene Baustelle (Kaserne, 0 %) - DemolishBuilding liefert false");
        if (!Weg(site))
            verstoesse.Add($"{wer}: die abgerissene Baustelle steht noch auf der Karte");
        if (!Stand().SequenceEqual(r0))
            verstoesse.Add($"{wer}: Baustelle bei 0 % - Rohstoffe {Text(Stand())}, erwartet wie vorher {Text(r0)}");
        if (bauer.BuildSite != null || bauer.State != UnitState.Idle)
            verstoesse.Add($"{wer}: der Bauer baut noch (BuildSite {bauer.BuildSite?.Type ?? "-"}, Zustand {bauer.State})");
        else
            notiz.Add("Baustelle 0 % voll erstattet");

        // 2) Halb gebaut: der nicht verbaute Teil kommt ganz zurück, der verbaute zur Hälfte
        site = Setze(BuildingType.Barracks, 8, new List<Unit> { bauer });
        w.LaufeBis(() => site.Construction.Progress >= 0.4f, 300);
        float p = site.Construction.Progress;
        if (p <= 0 || p >= 1)
            verstoesse.Add($"{wer}: Aufbau falsch - die Kaserne kam nicht auf halben Bau ({p:P0})");
        else
        {
            var vor = Stand();
            Reisse(0, site);
            var soll = vor.Zip(Kosten(BuildingType.Barracks, 1f - 0.5f * p), (a, b) => a + b).ToArray();
            if (!Weg(site) || !Stand().SequenceEqual(soll))
                verstoesse.Add($"{wer}: Baustelle bei {p:P0} - Rohstoffe {Text(Stand())}, erwartet {Text(soll)} (Kosten × (1 - Fortschritt / 2), abgerundet); weg: {Weg(site)}");
            else
                notiz.Add($"bei {p:P0} {Text(Kosten(BuildingType.Barracks, 1f - 0.5f * p))} zurück");
        }

        // 3) Fertiges Gebäude mit laufender Ausbildung: der Bau kommt halb zurück, die Miliz voll
        var kaserne = Setze(BuildingType.Barracks, 10, dorf);
        w.LaufeBis(() => kaserne.IsComplete, 400);
        if (!kaserne.IsComplete)
            verstoesse.Add($"{wer}: Aufbau falsch - die Kaserne wurde nicht fertig");
        else
        {
            var vorAusbildung = Stand();
            bool bildet = (bool)w.Call("Train", kaserne, UnitType.Militia);
            if (!bildet || kaserne.Training.Count == 0)
                verstoesse.Add($"{wer}: Aufbau falsch - die Kaserne bildet keine Miliz aus");
            Reisse(0, kaserne);
            var sollFertig = vorAusbildung.Zip(Kosten(BuildingType.Barracks, 0.5f), (a, b) => a + b).ToArray();
            if (!Weg(kaserne) || !Stand().SequenceEqual(sollFertig))
                verstoesse.Add($"{wer}: fertige Kaserne mit Miliz in Ausbildung - Rohstoffe {Text(Stand())}, erwartet {Text(sollFertig)} (Bau halb erstattet, Ausbildung voll); weg: {Weg(kaserne)}");
            else
                notiz.Add("fertige Kaserne: Ausbildung voll, Bau halb zurück");
        }

        // 4) Stadtzentrum und fremde Gebäude bleiben
        var tc = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
        if (Reisse(0, tc) || Weg(tc))
            verstoesse.Add($"{wer}: das eigene Stadtzentrum ließ sich abreißen");
        var fremd = w.Map.Buildings.First(b => b.OwnerId == 1);
        if (Reisse(0, fremd) || Weg(fremd))
            verstoesse.Add($"{wer}: ein Gebäude des Gegners ({fremd.Type}) ließ sich vom Spieler abreißen");

        // 5) Die Tasten: Entf und die Rücktaste (Mac: „delete“) reißen das ausgewählte Haus ab
        foreach (var k in new[] { Keys.Delete, Keys.Back })
        {
            var haus = Setze(BuildingType.House, 6, new List<Unit>());
            w.Set("selectedBuilding", haus);
            string status = (string)w.Call("BuildingStatus", haus);
            if (k == Keys.Delete && !status.Contains("abreißen"))
                verstoesse.Add($"{wer}: die Leiste nennt die Taste nicht - „{status}“, erwartet „… abreißen“");
            Taste(k);
            if (!Weg(haus))
                verstoesse.Add($"{wer}: Taste {k} mit ausgewähltem Haus - es steht noch");
            else
                notiz.Add($"{k} reißt ab");
        }
        w.Set("selectedBuilding", tc);
        if (((string)w.Call("BuildingStatus", tc)).Contains("abreißen"))
            verstoesse.Add($"{wer}: beim Stadtzentrum nennt die Leiste „abreißen“, es lässt sich aber nicht abreißen");
        Taste(Keys.Delete);
        if (Weg(tc))
            verstoesse.Add($"{wer}: Entf hat das ausgewählte Stadtzentrum abgerissen");

        // 6) Die Taste in der Leiste (Nutzer 2026-12-21: „wenn ein Dorfbewohner ein gebäude anfäng und nicht
        //    fertig stellt, muss es auch wieder abgerissen werden können“): „Abriss“ bei der ausgewählten
        //    Baustelle, ein Klick reißt ab wie Entf; beim Stadtzentrum gibt es die Taste nicht
        object Knopf(string name) => ((System.Collections.IEnumerable)w.Get("_buttons")).Cast<object>()
            .FirstOrDefault(b => (string)b.GetType().GetField("Name").GetValue(b) == name);
        var r6 = Stand();
        var baustelle = Setze(BuildingType.House, 6, new List<Unit>());
        w.Set("selectedBuilding", baustelle);
        w.Call("LayoutButtons");
        var abriss = Knopf("Abriss");
        if (abriss is null)
            verstoesse.Add($"{wer}: mit ausgewählter Baustelle fehlt die Taste „Abriss“ in der Leiste");
        else
        {
            ((Action)abriss.GetType().GetField("Action").GetValue(abriss))();
            if (!Weg(baustelle) || !Stand().SequenceEqual(r6))
                verstoesse.Add($"{wer}: Taste „Abriss“ bei der Baustelle - weg: {Weg(baustelle)}, Rohstoffe {Text(Stand())}, erwartet {Text(r6)}");
            else
                notiz.Add("Taste Abriss reißt die Baustelle ab");
        }
        w.Set("selectedBuilding", tc);
        w.Call("LayoutButtons");
        if (Knopf("Abriss") is not null)
            verstoesse.Add($"{wer}: beim Stadtzentrum zeigt die Leiste die Taste „Abriss“");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}");
    }
}
