using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using HealRules = AoE.Core.Combat.HealRules;
using RelicRules = AoE.Core.Economy.RelicRules;
using Resource = AoE.Core.Entities.Resource;
using Tech = AoE.Core.Economy.Tech;
using TechRules = AoE.Core.Economy.TechRules;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe reliquien (F16): Linksklick mit ausgewähltem Mönch auf eine Reliquie - der nächste freie Mönch
/// holt sie und trägt sie von selbst ins nächste eigene Kloster, dort bringt jede 30 Gold je Minute; ohne
/// Kloster wartet er und geht los, sobald eines fertig ist; stirbt der Träger oder fällt das Kloster, liegt
/// sie am Boden und der Gegner kann sie holen; auf einer Reliquie steht kein Gebäude. Dazu die drei
/// Forschungen des Klosters mit den Tasten W, E, R und die Wirkung der Heilkunde.
/// </summary>
static class Reliquien
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Reliquien";
        int vorher = verstoesse.Count;
        var notiz = new List<string>();
        TileMap.TestNoFog = true;
        try
        {
            HolenUndGold(wer, verstoesse, notiz);
            OhneKloster(wer, verstoesse);
            Verlieren(wer, verstoesse, notiz);
            Befehle(wer, verstoesse);
            Forschungen(wer, verstoesse, notiz);
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}");
    }

    static string Lage(Unit m) => $"Zustand {m.State}, trägt {(m.Relic != null ? "ja" : "nein")}, holt {(m.RelicGoal != null ? "ja" : "nein")}, Weg {m.Path.Count}";

    static string Lage(Relic r) => r.Home != null ? "im Kloster" : r.Carrier != null ? "getragen" : $"am Boden ({r.X},{r.Y})";

    static void HolenUndGold(string wer, List<string> verstoesse, List<string> notiz)
    {
        var f = new KlosterFeld();
        var kloster = f.Kloster(0, -10, -2);
        var nah = f.Neu(UnitType.Monk, 0, 0, 0);
        var fern = f.Neu(UnitType.Monk, 0, -3, 3);
        var miliz = f.Neu(UnitType.Militia, 0, 0, 3);
        var r = f.Reliquie(7, 1);
        f.W.Waehle(new List<Unit> { fern, miliz, nah });
        f.Klick(r.X, r.Y);
        if (nah.RelicGoal != r || fern.RelicGoal != null)
        {
            verstoesse.Add($"{wer}: Klick auf die Reliquie - der nähere Mönch geht nicht allein ({Lage(nah)} / {Lage(fern)})");
            return;
        }
        if (miliz.State != UnitState.Moving)
            verstoesse.Add($"{wer}: die Miliz der Auswahl läuft nicht mit zur Reliquie (Zustand {miliz.State})");
        f.W.LaufeBis(() => nah.Relic == r, 30f);
        if (nah.Relic != r || r.Carrier != nah || r.OnGround)
        {
            verstoesse.Add($"{wer}: die Reliquie wurde nicht aufgehoben ({Lage(nah)}, {Lage(r)})");
            return;
        }
        if (nah.State != UnitState.Moving)
            verstoesse.Add($"{wer}: mit der Reliquie geht der Mönch nicht von selbst heim ({Lage(nah)})");
        float weg = f.W.LaufeBis(() => r.Home != null, 60f);
        if (r.Home != kloster || r.Carrier != null || nah.Relic != null)
        {
            verstoesse.Add($"{wer}: nach {weg:0} s nicht im Kloster ({Lage(nah)}, {Lage(r)})");
            return;
        }
        if (f.Meldung is null || !f.Meldung.Contains("30 Gold je Minute"))
            verstoesse.Add($"{wer}: die Leiste meldet „{f.Meldung}“ statt 30 Gold je Minute");
        int gold = f.W.P1.Resources[Resource.Gold], rot = f.W.P2.Resources[Resource.Gold];
        f.Warte(60f);
        int plus = f.W.P1.Resources[Resource.Gold] - gold;
        if (plus < 29 || plus > 31)
            verstoesse.Add($"{wer}: eine Reliquie brachte in 60 s {plus} Gold, erwartet 30");
        if (f.W.P2.Resources[Resource.Gold] != rot)
            verstoesse.Add($"{wer}: der Gegner bekam Gold aus dem blauen Kloster");
        notiz.Add($"+{plus} Gold je Minute");

        // Eine zweite verdoppelt es
        var r2 = f.Reliquie(-2, 4);
        f.W.Waehle(new List<Unit> { fern });
        f.Klick(r2.X, r2.Y);
        f.W.LaufeBis(() => r2.Home != null, 60f);
        gold = f.W.P1.Resources[Resource.Gold];
        f.Warte(30f);
        plus = f.W.P1.Resources[Resource.Gold] - gold;
        if ((int)f.W.Call("RelicsIn", kloster) != 2 || plus < 29 || plus > 31)
            verstoesse.Add($"{wer}: zwei Reliquien brachten in 30 s {plus} Gold, erwartet 30 ({Lage(r2)})");
    }

    static void OhneKloster(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        f.Kloster(1, 6, -8);   // nur der Gegner hat eines
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        var r = f.Reliquie(3, 0);
        f.W.Waehle(new List<Unit> { moench });
        f.Klick(r.X, r.Y);
        f.W.LaufeBis(() => moench.Relic == r, 20f);
        var stand = moench.Position;
        f.Warte(5f);
        if (moench.Relic != r || moench.State != UnitState.Idle || Vector2.Distance(stand, moench.Position) > f.T)
            verstoesse.Add($"{wer}: ohne eigenes Kloster wartet der Träger nicht ({Lage(moench)})");
        // Auch am gegnerischen Kloster gibt er sie nicht ab
        f.W.Call("IssueCommand", 0, new List<Unit> { moench }, new Vector2(f.MX + 5, f.MY - 7));
        f.W.LaufeBis(() => moench.State == UnitState.Idle, 30f);
        f.Warte(2f);
        if (moench.Relic != r || r.Home != null)
            verstoesse.Add($"{wer}: der Träger gab die Reliquie am gegnerischen Kloster ab ({Lage(r)})");
        var kloster = f.Kloster(0, -10, -2);
        f.W.LaufeBis(() => r.Home != null, 40f);
        if (r.Home != kloster)
            verstoesse.Add($"{wer}: das neue Kloster steht, der Träger bringt die Reliquie nicht hin ({Lage(moench)}, {Lage(r)})");
    }

    static void Verlieren(string wer, List<string> verstoesse, List<string> notiz)
    {
        var f = new KlosterFeld();
        var kloster = f.Kloster(0, -14, -2);
        var rot = f.Kloster(1, 10, -2);
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        var r = f.Reliquie(4, 0);
        f.W.Waehle(new List<Unit> { moench });
        f.Klick(r.X, r.Y);
        f.W.LaufeBis(() => moench.Relic == r, 20f);
        f.Warte(1f);
        var ort = f.Map.WorldToGrid(moench.Position);
        f.W.Call("DestroyUnit", moench);
        if (!r.OnGround || r.X != (int)ort.X || r.Y != (int)ort.Y)
            verstoesse.Add($"{wer}: der Träger stirbt bei ({ort.X},{ort.Y}) - Reliquie {Lage(r)}");
        if (moench.Relic != null)
            verstoesse.Add($"{wer}: der gestorbene Träger hält die Reliquie noch");

        // Der Gegner holt sie: sein Mönch bekommt denselben Befehl wie von der KI-Brücke
        var feind = f.Neu(UnitType.Monk, 1, 6, 4);
        f.W.Call("IssueCommand", 1, new List<Unit> { feind }, new Vector2(r.X, r.Y));
        f.W.LaufeBis(() => r.Home != null, 60f);
        if (r.Home != rot)
            verstoesse.Add($"{wer}: der Gegner bringt die Reliquie nicht heim ({Lage(feind)}, {Lage(r)})");
        int gold = f.W.P2.Resources[Resource.Gold];
        f.Warte(20f);
        int plus = f.W.P2.Resources[Resource.Gold] - gold;
        if (plus < 9 || plus > 11)
            verstoesse.Add($"{wer}: die Reliquie brachte dem Gegner in 20 s {plus} Gold, erwartet 10");

        // Das Kloster fällt: sie liegt in den Trümmern
        f.W.Call("DestroyBuilding", rot);
        if (!r.OnGround || r.X < rot.X - 1 || r.X > rot.X + rot.Width || r.Y < rot.Y - 1 || r.Y > rot.Y + rot.Height)
            verstoesse.Add($"{wer}: das Kloster bei ({rot.X},{rot.Y}) fällt - Reliquie {Lage(r)}");
        gold = f.W.P2.Resources[Resource.Gold];
        f.Warte(10f);
        if (f.W.P2.Resources[Resource.Gold] != gold)
            verstoesse.Add($"{wer}: nach dem Fall des Klosters kommt weiter Gold");

        // Ein bekehrender Träger gibt es nicht, aber ein Überläufer nimmt seine Reliquie mit
        if (kloster.OwnerId != 0)
            verstoesse.Add($"{wer}: das blaue Kloster wechselte den Besitzer");
        notiz.Add("Sturz und Fall ok");
    }

    static void Befehle(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        var kloster = f.Kloster(0, -14, -2);
        var zweites = f.Kloster(0, 10, -2);
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        var miliz = f.Neu(UnitType.Militia, 0, 1, 1);
        var r = f.Reliquie(0, 6);

        // Soldaten holen keine
        f.W.Waehle(new List<Unit> { miliz });
        f.Klick(r.X, r.Y);
        f.W.LaufeBis(() => miliz.State == UnitState.Idle, 20f);
        if (!r.OnGround || miliz.Relic != null)
            verstoesse.Add($"{wer}: eine Miliz hob die Reliquie auf");
        f.Weg(miliz);

        // Auf der Reliquie steht kein Gebäude
        if ((bool)f.W.Call("CanPlace", BuildingType.House, new Vector2(r.X, r.Y)))
            verstoesse.Add($"{wer}: auf der Reliquie lässt sich ein Haus bauen");

        // Unterwegs umentschieden: der neue Befehl gilt
        f.W.Waehle(new List<Unit> { moench });
        f.Klick(r.X, r.Y);
        f.Warte(0.5f);
        f.Klick(f.MX, f.MY - 6);
        if (moench.RelicGoal != null)
            verstoesse.Add($"{wer}: nach einem Laufbefehl will der Mönch die Reliquie weiter holen");
        f.W.LaufeBis(() => moench.State == UnitState.Idle, 20f);
        if (!r.OnGround)
            verstoesse.Add($"{wer}: nach einem Laufbefehl holte der Mönch die Reliquie trotzdem");

        // Der Träger geht in das Kloster, das man anklickt - auch wenn es nicht das nächste ist
        f.Klick(r.X, r.Y);
        f.W.LaufeBis(() => moench.Relic == r, 30f);
        float a = Vector2.Distance(moench.Position, f.Mitte(kloster.X + 1, kloster.Y + 1));
        float b = Vector2.Distance(moench.Position, f.Mitte(zweites.X + 1, zweites.Y + 1));
        var weiter = a > b ? kloster : zweites;
        f.W.Call("IssueCommand", 0, new List<Unit> { moench }, new Vector2(weiter.X + 1, weiter.Y + 1));
        f.W.LaufeBis(() => r.Home != null, 60f);
        if (r.Home != weiter)
            verstoesse.Add($"{wer}: der Träger brachte die Reliquie nicht ins angeklickte Kloster ({Lage(moench)}, {Lage(r)})");

        // Zu spät: ein anderer war schneller
        var r2 = f.Reliquie(6, 6);
        f.Klick(r2.X, r2.Y);
        f.Warte(0.5f);
        var anderer = f.Neu(UnitType.Monk, 1, 6, 7);
        r2.Carrier = anderer;
        anderer.Relic = r2;
        anderer.RestTimer = 100f;
        f.W.LaufeBis(() => moench.RelicGoal == null, 30f);
        if (moench.Relic != null || anderer.Relic != r2 || moench.RelicGoal != null)
            verstoesse.Add($"{wer}: der Zweite am Platz bekam die Reliquie, die schon getragen wird ({Lage(moench)})");

        // Sie wurde geholt und liegt jetzt anderswo: am alten Platz gibt es nichts aufzuheben
        var r3 = f.Reliquie(-6, 8);
        f.Klick(r3.X, r3.Y);
        f.Warte(0.5f);
        bool unterwegs = moench.RelicGoal == r3;
        r3.X += 12;
        f.W.LaufeBis(() => moench.RelicGoal == null, 30f);
        if (!unterwegs || moench.Relic != null || !r3.OnGround)
            verstoesse.Add($"{wer}: der Mönch hob die Reliquie auf, obwohl sie 12 Kacheln weiter liegt ({Lage(moench)}, {Lage(r3)})");
    }

    static void Forschungen(string wer, List<string> verstoesse, List<string> notiz)
    {
        var f = new KlosterFeld();
        var kloster = f.Kloster(0, -4, -2);
        f.W.Call("SelectBuilding", kloster);
        var moench = f.Neu(UnitType.Monk, 0, 4, 4);
        int lp = moench.MaxHealth;
        foreach (var (tech, taste) in new[] { (Tech.Faith, Keys.W), (Tech.HerbalMedicine, Keys.E), (Tech.Sanctity, Keys.R) })
        {
            string name = TechRules.NameOf(tech);
            var tasten = f.Tasten();
            if (!tasten.Any(t => t.Label == taste.ToString() && t.Name == name))
                verstoesse.Add($"{wer}: Taste {taste} für {name} fehlt im Kloster [{string.Join(" ", tasten.Select(t => t.Label + ":" + t.Name))}]");
            int gold = f.W.P1.Resources[Resource.Gold], nahrung = f.W.P1.Resources[Resource.Food];
            f.Taste(taste);
            var kosten = TechRules.CostOf(tech);
            int sollGold = kosten.GetValueOrDefault(Resource.Gold), sollNahrung = kosten.GetValueOrDefault(Resource.Food);
            int wiegold = gold - f.W.P1.Resources[Resource.Gold], wienahrung = nahrung - f.W.P1.Resources[Resource.Food];
            if (wiegold != sollGold || wienahrung != sollNahrung)
                verstoesse.Add($"{wer}: {name} kostete {wienahrung} Nahrung und {wiegold} Gold, erwartet {sollNahrung} und {sollGold}");
            float dauer = f.W.LaufeBis(() => f.W.P1.Techs.IsResearched(tech), 80f);
            if (!f.W.P1.Techs.IsResearched(tech))
                verstoesse.Add($"{wer}: {name} nach {dauer:0} s nicht erforscht");
        }
        if (moench.MaxHealth != lp + 15)
            verstoesse.Add($"{wer}: mit Heiligkeit hat der Mönch {moench.MaxHealth} Lebenspunkte, vorher {lp}, erwartet +15");

        // Heilkunde: doppelt so schnell
        var wunde = f.Neu(UnitType.Cavalry, 0, 5, 5);
        wunde.Health = 5;
        f.W.LaufeBis(() => moench.State == UnitState.Healing, 5f);
        int start = wunde.Health;
        f.Warte(5f);
        float soll = 2f * HealRules.HP_PER_SECOND * 5f;
        if (Math.Abs(wunde.Health - start - soll) > 1.5f)
            verstoesse.Add($"{wer}: mit Heilkunde in 5 s +{wunde.Health - start} Lebenspunkte, erwartet {soll:0}");
        notiz.Add("Forschungen W E R");
    }
}
