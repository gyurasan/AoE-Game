using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using AoE.Core.Ai;
using AoE.Core.Combat;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using BuildingType = AoE.Core.Entities.BuildingType;
using Longbowman = AoE.Core.Entities.Longbowman;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppen burg und universitaet (F17). Burg: Q Langbogenschütze ab der Ritterzeit, W Tribok und E Wehrpflicht
/// ab der Imperialzeit; der Tribok kommt nur noch von dort, nicht mehr aus der Werkstatt. Mit der Wehrpflicht
/// dauert die Ausbildung von Soldaten ein Viertel kürzer, sonst nichts. Universität: Q Maurerkunst, danach
/// Baukunst, W Tretkran, E Chemie, R Belagerungsingenieure, und jede wirkt im Spiel.
/// </summary>
static class BurgUni
{
    static Building Bau(KlosterFeld f, string name, BuildingType typ, int dx, int dy, int besitzer = 0)
        => f.Map.AddBuilding(f.MX + dx, f.MY + dy, name, besitzer, BuildingRules.SizeOf(typ));

    // Feld in der Ritterzeit, mit Stadtzentrum und Häusern für die Bevölkerung
    static KlosterFeld Feld(bool imperial = false)
    {
        var f = new KlosterFeld();
        Bau(f, "Stadtzentrum", BuildingType.TownCenter, -20, -20);
        for (int i = 0; i < 5; i++)
            Bau(f, "Haus", BuildingType.House, -20 + i * 3, -14);
        if (imperial)
            Imperial(f);
        return f;
    }

    static void Imperial(KlosterFeld f)
    {
        while (f.W.P1.Ages.Current < Age.Imperial)
        {
            f.W.P1.Ages.TryStart(f.W.P1.Resources);
            f.W.P1.Ages.Update(1000f);
        }
    }

    static string Leiste(KlosterFeld f, Building b)
    {
        f.W.Call("SelectBuilding", b);
        return string.Join(" ", f.Tasten().Where(t => t.Label is "Q" or "W" or "E" or "R").Select(t => t.Label + ":" + t.Name));
    }

    static Dictionary<Resource, int> Vorrat(KlosterFeld f)
        => new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone }.ToDictionary(r => r, r => f.W.P1.Resources[r]);

    static string Bezahlt(KlosterFeld f, Dictionary<Resource, int> vorher)
        => string.Join(" ", vorher.Where(v => v.Value != f.W.P1.Resources[v.Key]).Select(v => $"{v.Key}{v.Value - f.W.P1.Resources[v.Key]}"));

    static int Anzahl(KlosterFeld f, UnitType t) => f.Map.Units.Count(u => u.OwnerId == 0 && u.Type == t);

    // Drückt die Taste am Gebäude und misst, wie lange die Ausbildung dauert (-1: keine Einheit)
    static float Dauer(KlosterFeld f, Building b, Keys taste, UnitType typ, float hoechstens)
    {
        f.W.Call("SelectBuilding", b);
        int vorher = Anzahl(f, typ);
        f.Taste(taste);
        float t = f.W.LaufeBis(() => Anzahl(f, typ) > vorher, hoechstens);
        return Anzahl(f, typ) > vorher ? t : -1f;
    }

    static void MitGruppe(string wer, List<string> verstoesse, string gut, params Action<Action<bool, string>>[] teile)
    {
        int vorher = verstoesse.Count;
        TileMap.TestNoFog = true;
        try
        {
            foreach (var teil in teile)
                teil((ok, text) => { if (!ok) verstoesse.Add($"{wer}: {text}"); });
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {gut}");
    }

    // ------------------------------------------------------------------ Burg

    public static void Burg(int karte, List<string> verstoesse)
        => MitGruppe($"Karte {karte}, Burg", verstoesse,
                     "Langbogenschütze, Tribok nur dort, Wehrpflicht; Schuss, Spielstand und Computergegner",
                     Leisten, Ausbildung, Wehrpflicht, Schuss, Spielstand, Computergegner);

    static void Leisten(Action<bool, string> soll)
    {
        var f = Feld();
        var burg = Bau(f, "Burg", BuildingType.Castle, 0, 0);
        var werkstatt = Bau(f, "Belagerungswerkstatt", BuildingType.SiegeWorkshop, 8, 0);
        string l = Leiste(f, burg);
        soll(l == "Q:Langbogenschütze", $"Burg in der Ritterzeit zeigt [{l}], erwartet Q:Langbogenschütze");
        Imperial(f);
        l = Leiste(f, burg);
        soll(l == "Q:Langbogenschütze W:Tribok E:Wehrpflicht",
             $"Burg in der Imperialzeit zeigt [{l}], erwartet Q:Langbogenschütze W:Tribok E:Wehrpflicht");
        l = Leiste(f, werkstatt);
        soll(l == "Q:Rammbock W:Katapult", $"Werkstatt in der Imperialzeit zeigt [{l}], erwartet Q:Rammbock W:Katapult");
        var v = Vorrat(f);
        f.W.Call("SelectBuilding", werkstatt);
        f.Taste(Keys.E);
        soll(werkstatt.Training.Count == 0 && Bezahlt(f, v) == "", $"E in der Werkstatt reiht {werkstatt.Training.Count} ein, bezahlt [{Bezahlt(f, v)}]");
    }

    static void Ausbildung(Action<bool, string> soll)
    {
        var f = Feld();
        var burg = Bau(f, "Burg", BuildingType.Castle, 0, 0);
        f.W.Call("SelectBuilding", burg);
        var v = Vorrat(f);
        f.Taste(Keys.W);
        soll(burg.Training.Count == 0 && Bezahlt(f, v) == "", "W in der Ritterzeit bildet schon einen Tribok aus");
        float t = Dauer(f, burg, Keys.Q, UnitType.Longbowman, 25f);
        soll(Bezahlt(f, v) == "Wood35 Gold40", $"ein Langbogenschütze kostet [{Bezahlt(f, v)}], erwartet Wood35 Gold40");
        soll(Math.Abs(t - 18f) < 1.5f, $"ein Langbogenschütze nach {t:0.0} s, erwartet 18");
        var l = f.Map.Units.FirstOrDefault(u => u.Type == UnitType.Longbowman);
        if (l != null)
            soll(l.Core is Longbowman && l.MaxHealth == 35 && l.Core.Stats.Range == 6,
                 $"er ist im Kern {l.Core.GetType().Name} mit {l.MaxHealth} LP, Reichweite {l.Core.Stats.Range}, erwartet Longbowman 35/6");
        Imperial(f);
        v = Vorrat(f);
        t = Dauer(f, burg, Keys.W, UnitType.Trebuchet, 57f);
        soll(Math.Abs(t - 50f) < 1.5f && Bezahlt(f, v) == "Wood200 Gold200", $"Tribok mit W nach {t:0.0} s, bezahlt [{Bezahlt(f, v)}]");
    }

    static void Wehrpflicht(Action<bool, string> soll)
    {
        var f = Feld(imperial: true);
        var burg = Bau(f, "Burg", BuildingType.Castle, 0, 0);
        var kaserne = Bau(f, "Kaserne", BuildingType.Barracks, 8, 0);
        var werkstatt = Bau(f, "Belagerungswerkstatt", BuildingType.SiegeWorkshop, 8, 8);
        f.W.Call("SelectBuilding", burg);
        var v = Vorrat(f);
        f.Taste(Keys.E);
        soll(burg.Research.Current == Tech.Conscription && Bezahlt(f, v) == "Food150 Gold150",
             $"E in der Burg erforscht {burg.Research.Current?.ToString() ?? "nichts"}, bezahlt [{Bezahlt(f, v)}]");
        float t = f.W.LaufeBis(() => f.W.P1.Techs.IsResearched(Tech.Conscription), 65f);
        soll(Math.Abs(t - 60f) < 1.5f && f.W.P1.Techs.IsResearched(Tech.Conscription), $"die Wehrpflicht dauert {t:0.0} s, erwartet 60");
        if (!f.W.P1.Techs.IsResearched(Tech.Conscription))
            f.Erforscht(0, Tech.Conscription);
        foreach (var (b, taste, typ, sekunden) in new[]
                 {
                     (kaserne, Keys.Q, UnitType.Militia, 21f / 1.33f), (burg, Keys.Q, UnitType.Longbowman, 18f / 1.33f),
                     (werkstatt, Keys.Q, UnitType.Ram, 36f),
                 })
        {
            float d = Dauer(f, b, taste, typ, sekunden * 1.5f);
            soll(Math.Abs(d - sekunden) < 1.2f, $"mit Wehrpflicht kommt {typ} nach {d:0.0} s, erwartet {sekunden:0.0}");
        }
        // Die Taste nennt die wirkliche Dauer
        f.W.Call("SelectBuilding", kaserne);
        f.Tasten();
        var knopf = ((System.Collections.IEnumerable)f.W.Get("_buttons")).Cast<object>()
            .First(b => (string)b.GetType().GetField("Name").GetValue(b) is "Miliz");
        var texte = knopf.GetType().GetFields().Where(x => x.FieldType == typeof(string)).Select(x => (string)x.GetValue(knopf)).ToList();
        soll(texte.Any(x => x != null && x.Contains(", 16 s")), $"die Taste Miliz nennt [{string.Join(" | ", texte)}], erwartet 16 s");
    }

    static void Schuss(Action<bool, string> soll)
    {
        var f = Feld();
        var schuetze = f.Neu(UnitType.Longbowman, 0, 0, 0);
        var ziel = f.Neu(UnitType.Villager, 1, 6, 0);
        var start = schuetze.Position;
        f.W.Call("AttackUnit", new List<Unit> { schuetze }, ziel);
        bool pfeil = false;
        f.W.LaufeBis(() =>
        {
            pfeil |= ((System.Collections.ICollection)f.W.Get("_arrows")).Count > 0;
            return ziel.Health < ziel.MaxHealth;
        }, 8f);
        soll(ziel.Health < ziel.MaxHealth && Vector2.Distance(schuetze.Position, start) < 0.5f * f.T,
             $"aus 6 Kacheln: Ziel {ziel.Health}/{ziel.MaxHealth} LP, er ging {Vector2.Distance(schuetze.Position, start) / f.T:0.0} Kacheln");
        soll(pfeil, "kein Pfeil zu sehen");
        soll((string)f.W.Call("UnitName", UnitType.Longbowman, 0) == "Langbogenschütze", "falscher Name in der Leiste");
        soll(Bilder(f).Contains("Longbowman:Einheiten/langbogenschuetze"), "der Langbogenschütze hat kein Bild in SoldierSprites");
    }

    static List<string> Bilder(KlosterFeld f)
        => ((System.Collections.IEnumerable)Welt.Konstante("SoldierSprites")).Cast<(UnitType Unit, string Asset, float Scale)>()
            .Select(s => $"{s.Unit}:{s.Asset}").ToList();

    static void Spielstand(Action<bool, string> soll)
    {
        var f = Feld(imperial: true);
        f.Erforscht(0, Tech.Chemistry);
        var l = f.Neu(UnitType.Longbowman, 0, 0, 0);
        l.Health = 20;
        var burg = Bau(f, "Burg", BuildingType.Castle, 4, 4);
        f.W.Call("SelectBuilding", burg);
        f.Taste(Keys.Q);
        f.Taste(Keys.E);
        var w = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize((SaveGame)f.W.Call("CaptureSave"))));
        var l2 = w.Map.Units.FirstOrDefault(u => u.Id == l.Id);
        soll(l2 is { Type: UnitType.Longbowman, Core: Longbowman, Health: 20 } && l2.Core.Stats.BaseAttack == 7,
             $"geladen: {l2?.Type} {l2?.Core.GetType().Name}, {l2?.Health} LP, Angriff {l2?.Core.Stats.BaseAttack}, erwartet 20 LP, Angriff 7");
        var b2 = w.Map.Buildings.First(b => b.Core.BuildingType == BuildingType.Castle);
        soll(b2.Training.Units.SequenceEqual(burg.Training.Units) && b2.Training.Count == 1 && b2.Research.Current == burg.Research.Current,
             $"geladen bildet die Burg {b2.Training.Count} aus und erforscht {b2.Research.Current}, gespeichert {burg.Training.Count}, {burg.Research.Current}");
    }

    static void Computergegner(Action<bool, string> soll)
    {
        var f = Feld();
        Bau(f, "Stadtzentrum", BuildingType.TownCenter, 16, 16, 1);
        Bau(f, "Haus", BuildingType.House, 12, 16, 1);
        var burg = Bau(f, "Burg", BuildingType.Castle, 4, 16, 1);
        var stand = Bau(f, "Schießstand", BuildingType.ArcheryRange, 4, 8, 1);
        f.Warte(0.2f);
        var ki = f.W.KiBruecke(1);
        ki.TrainSoldier(BuildingType.Castle, UnitKind.Archer);
        soll(burg.Training.Units.SequenceEqual(new[] { UnitType.Longbowman }),
             $"die Burg des Computergegners bildet [{string.Join(" ", burg.Training.Units)}] aus, erwartet Longbowman");
        ki.TrainSoldier(BuildingType.ArcheryRange, UnitKind.Archer);
        soll(stand.Training.Units.SequenceEqual(new[] { UnitType.Archer }), $"sein Schießstand bildet [{string.Join(" ", stand.Training.Units)}] aus");
        soll(ki.QueuedSoldiers(UnitKind.Archer) == 2, $"er zählt {ki.QueuedSoldiers(UnitKind.Archer)} eingereihte Schützen, erwartet 2");
        f.Neu(UnitType.Longbowman, 1, 10, 10);
        soll(ki.Units.Count(u => u.Kind == UnitKind.Archer) == 1, "er zählt den Langbogenschützen nicht als Schützen");
    }

    // ------------------------------------------------------------------ Universität

    public static void Universitaet(int karte, List<string> verstoesse)
        => MitGruppe($"Karte {karte}, Universität", verstoesse,
                     "Tasten, Baukunst nach Maurerkunst, Tretkran, Chemie und Belagerungsingenieure wirken",
                     UniLeiste, Tretkran, ChemieUndIngenieure);

    static void UniLeiste(Action<bool, string> soll)
    {
        var f = Feld();
        var uni = Bau(f, "Universität", BuildingType.University, 0, 0);
        string l = Leiste(f, uni);
        soll(l == "Q:Maurerkunst W:Tretkran", $"in der Ritterzeit zeigt sie [{l}], erwartet Q:Maurerkunst W:Tretkran");
        Imperial(f);
        l = Leiste(f, uni);
        soll(l == "Q:Maurerkunst W:Tretkran E:Chemie R:Belagerungsingenieure", $"in der Imperialzeit zeigt sie [{l}]");
        f.Erforscht(0, Tech.Masonry);
        l = Leiste(f, uni);
        soll(l == "Q:Baukunst W:Tretkran E:Chemie R:Belagerungsingenieure", $"nach der Maurerkunst zeigt sie [{l}], erwartet Q:Baukunst");
        foreach (var (taste, tech) in new[] { (Keys.Q, Tech.Architecture), (Keys.W, Tech.TreadmillCrane), (Keys.E, Tech.Chemistry), (Keys.R, Tech.SiegeEngineers) })
        {
            f.W.Call("SelectBuilding", uni);
            f.Taste(taste);
            soll(uni.Research.Current == tech, $"{taste} erforscht {uni.Research.Current?.ToString() ?? "nichts"}, erwartet {tech}");
            f.W.LaufeBis(() => !uni.Research.IsBusy, 110f);
            soll(f.W.P1.Techs.IsResearched(tech), $"{tech} ist nach 110 s nicht erforscht");
        }
    }

    static void Tretkran(Action<bool, string> soll)
    {
        foreach (bool kran in new[] { false, true })
        {
            var f = Feld();
            if (kran)
                f.Erforscht(0, Tech.TreadmillCrane);
            var haus = Bau(f, "Haus", BuildingType.House, 0, 0);
            haus.Construction = new Construction(24f);
            var arbeiter = f.Neu(UnitType.Villager, 0, -1, 0);
            arbeiter.BuildSite = haus;
            arbeiter.State = UnitState.Building;
            float t = f.W.LaufeBis(() => haus.IsComplete, 40f);
            float erwartet = kran ? 20f : 24f;
            soll(haus.IsComplete && Math.Abs(t - erwartet) < 1f, $"{(kran ? "mit" : "ohne")} Tretkran ist das Haus nach {t:0.0} s fertig, erwartet {erwartet:0}");
        }
    }

    static void ChemieUndIngenieure(Action<bool, string> soll)
    {
        var f = Feld(imperial: true);
        var uni = Bau(f, "Universität", BuildingType.University, 0, 0);
        var turm = Bau(f, "Wachturm", BuildingType.Tower, 8, 0);
        var schuetze = f.Neu(UnitType.Archer, 0, 12, 0);
        var tribok = f.Neu(UnitType.Trebuchet, 0, 12, 4);
        var (turmVor, schuetzeVor, weiteVor) = (turm.Core.Stats.BaseAttack, schuetze.Core.Stats.BaseAttack, tribok.Core.Stats.Range);
        f.W.Call("SelectBuilding", uni);
        f.Taste(Keys.E);
        f.W.LaufeBis(() => f.W.P1.Techs.IsResearched(Tech.Chemistry), 110f);
        f.W.Call("SelectBuilding", uni);
        f.Taste(Keys.R);
        f.W.LaufeBis(() => f.W.P1.Techs.IsResearched(Tech.SiegeEngineers), 55f);
        soll(turm.Core.Stats.BaseAttack == turmVor + 2, $"der Wachturm trifft mit {turm.Core.Stats.BaseAttack}, vorher {turmVor}, erwartet 2 mehr");
        soll(schuetze.Core.Stats.BaseAttack == schuetzeVor + 1, $"der Bogenschütze trifft mit {schuetze.Core.Stats.BaseAttack}, vorher {schuetzeVor}, erwartet 1 mehr");
        soll(tribok.Core.Stats.Range == weiteVor + 1, $"der Tribok schießt {tribok.Core.Stats.Range} weit, vorher {weiteVor}, erwartet 1 mehr");
    }
}
