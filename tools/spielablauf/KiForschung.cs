using AgeOfEvolutions.Core.AI;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Age = AoE.Core.Economy.Age;
using AiContext = AoE.Core.Ai.AiContext;
using AiProfile = AoE.Core.Ai.AiProfile;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using EconomyAi = AoE.Core.Ai.EconomyAi;
using Resource = AoE.Core.Entities.Resource;
using Tech = AoE.Core.Economy.Tech;
using TechRules = AoE.Core.Economy.TechRules;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe kiforschung (Nutzer 2026-12-18: „alles in Punkt 1“ - der Computergegner forscht): die Brücke
/// sagt, was Spieler 2 gerade erforschen kann (fertiges, freies Gebäude, Zeitalter, Vorgänger) und wie
/// vielen seiner Einheiten es hilft, und gibt die Forschung in Auftrag - bezahlt aus seinem Vorrat, im
/// Gebäude mit der kürzeren Warteschlange, ohne Meldung in der Leiste. Fertig, sind seine Milizen Krieger,
/// die des Spielers bleiben Milizen. Danach spielt die eingebaute KI ein paar Minuten in einem reichen
/// Dorf und erforscht von selbst Wirtschaft und Aufstiegslinien.
/// </summary>
static class KiForschung
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, KI-Forschung";
        int vorher = verstoesse.Count;
        var notiz = new List<string>();
        TileMap.TestNoFog = true;
        try
        {
            Bruecke(wer, verstoesse, notiz);
            Spiel(wer, verstoesse, notiz);
            if (verstoesse.Count == vorher)
                Console.WriteLine($"  ok  {wer}: {string.Join("; ", notiz)}");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }

    static Unit Neu(Welt w, UnitType typ, int besitzer, Unit bei)
    {
        var c = w.FreieKachel(bei, 4);
        var u = w.Map.AddUnit(typ, (int)c.X, (int)c.Y, besitzer);
        (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
        return u;
    }

    static Building Setze(Welt w, BuildingType typ, string name, Unit dorf, float abstand)
    {
        var p = w.Bauplatz(typ, dorf, abstand);
        return w.Map.AddBuilding((int)p.X, (int)p.Y, name, 1, BuildingRules.SizeOf(typ));
    }

    static void Aufstieg(Welt w, Age ziel)
    {
        while (w.P2.Ages.Current < ziel)
        {
            w.P2.Ages.TryStart(w.P2.Resources);
            w.P2.Ages.Update(1000f);
        }
    }

    static Welt ReicheWelt()
    {
        var w = new Welt();
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            w.P2.Resources.Add(r, 20000);
        return w;
    }

    static void Bruecke(string wer, List<string> verstoesse, List<string> notiz)
    {
        var w = ReicheWelt();
        var ki = w.KiBruecke(1);
        var dorf = w.Map.Units.First(u => u.OwnerId == 1);
        void Kann(Tech tech, bool soll, string lage)
        {
            if (ki.CanResearch(tech) != soll)
                verstoesse.Add($"{wer}: {lage} - CanResearch({tech}) {!soll}, erwartet {soll}");
        }

        // Dunkle Zeit: nur der Webstuhl im Stadtzentrum
        Kann(Tech.Loom, true, "Dunkle Zeit");
        Kann(Tech.ManAtArms, false, "Dunkle Zeit");
        Aufstieg(w, Age.Feudal);
        Kann(Tech.ManAtArms, false, "Feudalzeit ohne Kaserne");
        var kaserne = Setze(w, BuildingType.Barracks, "Kaserne", dorf, 6);
        var zweite = Setze(w, BuildingType.Barracks, "Kaserne", dorf, 12);
        Kann(Tech.ManAtArms, true, "Feudalzeit mit Kaserne");
        Kann(Tech.Swordsman, false, "ohne den Krieger");
        Kann(Tech.Forging, false, "ohne Schmiede");

        // wem es hilft: lebende eigene Einheiten, nicht die des Spielers
        var milizen = Enumerable.Range(0, 3).Select(_ => Neu(w, UnitType.Militia, 1, dorf)).ToList();
        var schuetze = Neu(w, UnitType.Archer, 1, dorf);
        var spieler = Neu(w, UnitType.Militia, 0, w.Dorfbewohner().First());
        foreach (var (tech, soll) in new[] { (Tech.ManAtArms, 3), (Tech.Forging, 3), (Tech.Fletching, 1), (Tech.Pikeman, 0), (Tech.GoldMining, 0) })
            if (ki.SoldiersImprovedBy(tech) != soll)
                verstoesse.Add($"{wer}: SoldiersImprovedBy({tech}) {ki.SoldiersImprovedBy(tech)}, erwartet {soll}");

        // Auftrag: in der Kaserne mit der kürzeren Warteschlange, bezahlt von Spieler 2, ohne Meldung
        ki.TrainSoldier(BuildingType.Barracks, AoE.Core.Ai.UnitKind.Militia);
        var (voll, leer) = kaserne.Training.Count > 0 ? (kaserne, zweite) : (zweite, kaserne);
        int nahrung = w.P2.Resources[Resource.Food], gold = w.P2.Resources[Resource.Gold], gold1 = w.P1.Resources[Resource.Gold];
        w.Set("hudMessage", null);
        ki.Research(Tech.ManAtArms);
        if (leer.Research.Current != Tech.ManAtArms || voll.Research.IsBusy)
            verstoesse.Add($"{wer}: Krieger - es forscht die Kaserne mit {(voll.Research.IsBusy ? voll : leer).Training.Count} Wartenden, erwartet die leere");
        if ((w.P2.Resources[Resource.Food], w.P2.Resources[Resource.Gold], w.P1.Resources[Resource.Gold]) != (nahrung - 100, gold - 40, gold1))
            verstoesse.Add($"{wer}: Krieger kostet Spieler 2 {nahrung - w.P2.Resources[Resource.Food]} Nahrung und {gold - w.P2.Resources[Resource.Gold]} Gold, erwartet 100 und 40");
        if (w.Get("hudMessage") != null)
            verstoesse.Add($"{wer}: die Forschung der KI meldet sich beim Spieler: '{w.Get("hudMessage")}'");
        Kann(Tech.ManAtArms, false, "läuft schon");
        ki.Research(Tech.ManAtArms);
        if (w.P2.Resources[Resource.Food] != nahrung - 100)
            verstoesse.Add($"{wer}: ein zweiter Auftrag für die laufende Forschung kostet noch einmal");

        // fertig: die Milizen von Spieler 2 sind Krieger (wer inzwischen gefallen ist, zählt nicht), die des Spielers nicht
        float dauer = w.LaufeBis(() => w.P2.Techs.IsResearched(Tech.ManAtArms), 60f);
        if (dauer > 45f || milizen.Any(m => w.Map.Units.Contains(m) && m.MaxHealth != 45) || spieler.MaxHealth != 40 || schuetze.MaxHealth != 30)
            verstoesse.Add($"{wer}: Krieger nach {dauer:0} s, LP {string.Join("/", milizen.Select(m => m.MaxHealth))}, Schütze {schuetze.MaxHealth}, Miliz des Spielers {spieler.MaxHealth}");
        if ((string)w.Call("UnitName", UnitType.Militia, 1) != "Krieger" || (string)w.Call("UnitName", UnitType.Militia, 0) != "Miliz")
            verstoesse.Add($"{wer}: die Miliz der KI heißt '{w.Call("UnitName", UnitType.Militia, 1)}', die des Spielers '{w.Call("UnitName", UnitType.Militia, 0)}'");
        Kann(Tech.ManAtArms, false, "schon erforscht");

        // ein Gebäude, das forscht, nimmt keine zweite Forschung an
        Setze(w, BuildingType.Blacksmith, "Schmiede", dorf, 9);
        Kann(Tech.Fletching, true, "freie Schmiede");
        ki.Research(Tech.Forging);
        Kann(Tech.Fletching, false, "die einzige Schmiede forscht");

        // Stadtzentrum: Webstuhl und Aufstieg schließen sich aus
        ki.Research(Tech.Loom);
        ki.AdvanceAge();
        if (!w.P2.Techs.IsPending(Tech.Loom) || ki.AgeTarget != null)
            verstoesse.Add($"{wer}: Aufstieg, während das Stadtzentrum den Webstuhl erforscht - Ziel {ki.AgeTarget}");
        w.LaufeBis(() => w.P2.Techs.IsResearched(Tech.Loom), 40f);
        ki.AdvanceAge();
        if (ki.AgeTarget != Age.Castle)
            verstoesse.Add($"{wer}: nach dem Webstuhl beginnt der Aufstieg nicht");
        notiz.Add($"Krieger {dauer:0} s in der freien Kaserne, 3 Milizen betroffen, Spieler unberührt");

        // während des Aufstiegs forscht das Stadtzentrum nicht
        var w2 = ReicheWelt();
        var ki2 = w2.KiBruecke(1);
        ki2.AdvanceAge();
        if (ki2.AgeTarget != Age.Feudal || ki2.CanResearch(Tech.Loom))
            verstoesse.Add($"{wer}: während des Aufstiegs ist der Webstuhl {(ki2.CanResearch(Tech.Loom) ? "möglich" : "gesperrt")}, Ziel {ki2.AgeTarget}");
    }

    static void Spiel(string wer, List<string> verstoesse, List<string> notiz)
    {
        // ein reiches Dorf in der Ritterzeit mit sechs Milizen und sechs Bogenschützen
        var w = ReicheWelt();
        Aufstieg(w, Age.Castle);
        var dorf = w.Map.Units.First(u => u.OwnerId == 1);
        foreach (var (typ, name, abstand) in new[]
                 {
                     (BuildingType.Barracks, "Kaserne", 6f), (BuildingType.ArcheryRange, "Schießstand", 8f),
                     (BuildingType.LumberCamp, "Holzfällerlager", 10f), (BuildingType.Mill, "Mühle", 11f),
                     (BuildingType.MiningCamp, "Bergbaulager", 12f), (BuildingType.Market, "Markt", 13f),
                 })
            Setze(w, typ, name, dorf, abstand);
        for (int i = 0; i < 6; i++)
        {
            Neu(w, UnitType.Militia, 1, dorf);
            Neu(w, UnitType.Archer, 1, dorf);
        }
        w.Call("UpdatePopulationLimits");
        var bruecke = w.KiBruecke(1);
        var ki = new EconomyAi(AiProfile.Defense);
        var ctx = new AiContext(1);
        for (float t = 0; t < 600f; t += 0.5f)
        {
            ki.Tick(bruecke, bruecke, 0.5f, ctx);
            w.LaufeBis(() => false, 0.5f);
        }
        var da = Enum.GetValues<Tech>().Where(t => w.P2.Techs.IsResearched(t)).ToList();
        var soll = new[] { Tech.GoldMining, Tech.HorseCollar, Tech.DoubleBitAxe, Tech.Loom, Tech.ManAtArms, Tech.Swordsman, Tech.Crossbowman, Tech.Forging, Tech.Fletching, Tech.ScaleMailArmor };
        var fehlt = soll.Where(t => !da.Contains(t)).ToList();
        if (fehlt.Count > 0)
            verstoesse.Add($"{wer}: nach 10 min fehlt {string.Join(", ", fehlt)}; erforscht {string.Join(", ", da)}");
        if (Enum.GetValues<Tech>().Any(t => w.P1.Techs.IsResearched(t)))
            verstoesse.Add($"{wer}: die Forschung der KI kommt beim Spieler an");
        notiz.Add($"nach 10 min {da.Count} Forschungen: {string.Join(", ", da.Select(TechRules.NameOf))}");
    }
}
