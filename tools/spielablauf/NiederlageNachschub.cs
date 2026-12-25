using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe niederlage_nachschub (Bugliste 2026-12-19 Punkt 3 und 13, Code-Review 2026-12-20): ohne Einheiten
/// ist nur verloren, wer keine Dorfbewohner mehr bekommt. Soldaten zählen nicht (Nutzer 2026-12-25). Weiter
/// geht es, solange ein Dorfbewohner oder Fischerboot ausgebildet wird oder bezahlbar ist, ein Fischerboot
/// mit Hafen lebt oder Markt und Reliquie Gold für Nahrung bringen. Ohne Stadtzentrum ist trotzdem verloren.
/// </summary>
static class NiederlageNachschub
{
    static readonly MethodInfo Regel = typeof(RTSGameplayScreen).GetMethod("DefeatRule",
        BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException("Methode DefeatRule nicht gefunden - umbenannt?");

    // Die Argumente nach ihrem Typ: so sagt die Prüfung auf einem alten Stand, WAS falsch ist, statt an der
    // Zahl der Parameter zu scheitern
    // (auch die Gruppe niederlage in Program.cs ruft die Regel hierüber auf)
    internal static int Verlierer(Welt w, IEnumerable<Unit> units, Age age)
        => (int)Regel.Invoke(null, Regel.GetParameters().Select(p => Wert(w, units, age, p)).ToArray());

    static int Verlierer(KlosterFeld f, Age age) => Verlierer(f.W, f.Map.Units, age);

    static object Wert(Welt w, IEnumerable<Unit> units, Age age, ParameterInfo p)
        => p.ParameterType == typeof(IEnumerable<Unit>) ? units
         : p.ParameterType == typeof(IEnumerable<Building>) ? w.Map.Buildings
         : p.ParameterType == typeof(int) ? 0
         : p.ParameterType == typeof(ResourcePool) ? w.P1.Resources
         : p.ParameterType == typeof(MarketPrices) ? w.Map.Market
         : p.ParameterType == typeof(Age) ? age
         : p.ParameterType == typeof(IEnumerable<Relic>) ? w.Map.Relics
         : throw new InvalidOperationException($"DefeatRule: unbekannter Parameter {p.ParameterType.Name} {p.Name}");

    // Ein leeres Feld: nur das Stadtzentrum von Blau, keine Einheit, genau diese Vorräte
    static KlosterFeld Feld(int nahrung = 0, int holz = 0, int gold = 0, int stein = 0)
    {
        var f = new KlosterFeld();
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            f.W.P1.Resources.Remove(r, f.W.P1.Resources[r]);
        f.W.P1.Resources.Add(Resource.Food, nahrung);
        f.W.P1.Resources.Add(Resource.Wood, holz);
        f.W.P1.Resources.Add(Resource.Gold, gold);
        f.W.P1.Resources.Add(Resource.Stone, stein);
        Bau(f, "Stadtzentrum", BuildingType.TownCenter, -20, -20);
        return f;
    }

    static Building Bau(KlosterFeld f, string name, BuildingType typ, int dx, int dy, int besitzer = 0)
        => f.Map.AddBuilding(f.MX + dx, f.MY + dy, name, besitzer, BuildingRules.SizeOf(typ));

    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Nachschub";
        int vorher = verstoesse.Count;

        void Soll(bool verloren, KlosterFeld f, string fall, Age age = Age.Castle)
        {
            int v = Verlierer(f, age);
            if ((v == 0) != verloren || v is not (0 or -1))
                verstoesse.Add($"{wer}: {fall} - {(verloren ? "gilt nicht als verloren" : "gilt als verloren")} (Ergebnis {v})");
        }

        // Die alte Regel gilt weiter
        Soll(true, Feld(), "nur ein Stadtzentrum, leere Lager");
        Soll(false, Feld(nahrung: 25), "25 Nahrung für einen Dorfbewohner");
        Soll(true, Feld(nahrung: 24, holz: 5000, stein: 5000), "24 Nahrung, Holz und Stein, aber kein Markt");

        // Soldaten helfen nicht, ein Fischerboot mit Hafen schon: es bringt Nahrung
        var soldat = Feld();
        soldat.Neu(UnitType.Militia, 0, 5, 5);
        Soll(true, soldat, "nur noch ein Soldat, leere Lager");
        var boot = Feld();
        boot.Neu(UnitType.FishingBoat, 0, 5, 5);
        Soll(true, boot, "ein Fischerboot ohne Hafen");
        Bau(boot, "Hafen", BuildingType.Dock, 8, 8);
        Soll(false, boot, "ein Fischerboot mit Hafen");
        var hafen = Feld(holz: 75);
        Bau(hafen, "Hafen", BuildingType.Dock, 8, 8);
        Soll(false, hafen, "Hafen und 75 Holz reichen für ein Fischerboot");
        var baustelle = Feld(nahrung: 500);
        baustelle.Map.Buildings.Single().Construction = new Construction(600f);
        Soll(true, baustelle, "das einzige Stadtzentrum ist eine Baustelle, niemand baut sie fertig");
        baustelle.Neu(UnitType.Villager, 0, 5, 5);
        Soll(false, baustelle, "ein Dorfbewohner kann die Baustelle fertig bauen");

        // 1. Laufende Ausbildung: die Kosten sind schon bezahlt
        var f1 = Feld(nahrung: 25);
        var zentrum = f1.Map.Buildings.Single();
        if (!zentrum.Training.Enqueue(UnitType.Villager, new Dictionary<Resource, int> { [Resource.Food] = 25 }, 25f, f1.W.P1.Resources))
            throw new InvalidOperationException("Dorfbewohner ließ sich nicht einreihen");
        Soll(false, f1, "der letzte Dorfbewohner ist bezahlt und wird ausgebildet");
        Bau(f1, "Stadtzentrum", BuildingType.TownCenter, 16, 16, 1);
        f1.Neu(UnitType.Militia, 1, 12, 12);
        f1.W.Call("CheckDefeat");
        if ((bool)f1.W.Get("_gameOverShown"))
            verstoesse.Add($"{wer}: CheckDefeat beendet die Partie, während ein Dorfbewohner ausgebildet wird");

        var f2 = Feld(nahrung: 60, gold: 20);
        var kaserne = Bau(f2, "Kaserne", BuildingType.Barracks, 0, 0);
        kaserne.Training.Enqueue(UnitType.Militia, new Dictionary<Resource, int> { [Resource.Food] = 60, [Resource.Gold] = 20 }, 21f, f2.W.P1.Resources);
        Soll(true, f2, "nur eine Miliz wird gerade ausgebildet");

        // Was der Gegner ausbildet, hilft nicht
        var f3 = Feld();
        var fremd = Bau(f3, "Kaserne", BuildingType.Barracks, 0, 0, 1);
        fremd.Training.Enqueue(UnitType.Militia, new Dictionary<Resource, int> { [Resource.Food] = 60, [Resource.Gold] = 20 }, 21f, f3.W.P2.Resources);
        Soll(true, f3, "nur der Gegner bildet aus");

        // 2. Ein Gebäude, das nur Soldaten oder Mönche bezahlen kann, hilft nicht
        var schiessstand = Feld(nahrung: 10, holz: 500, gold: 500);
        var stand = Bau(schiessstand, "Schießstand", BuildingType.ArcheryRange, 0, 0);
        Soll(true, schiessstand, "Schießstand, 500 Holz und 500 Gold reichen nur für Bogenschützen");
        Soll(true, schiessstand, "in der Dunklen Zeit bildet der Schießstand noch nichts aus", Age.Dark);
        stand.Construction = new Construction(600f);
        Soll(true, schiessstand, "der Schießstand ist erst eine Baustelle");
        var ohneGold = Feld(nahrung: 10, holz: 500);
        Bau(ohneGold, "Schießstand", BuildingType.ArcheryRange, 0, 0);
        Soll(true, ohneGold, "Schießstand ohne Gold und mit 10 Nahrung");
        var fremderStand = Feld(nahrung: 10, holz: 500, gold: 500);
        Bau(fremderStand, "Schießstand", BuildingType.ArcheryRange, 0, 0, 1);
        Soll(true, fremderStand, "der Schießstand gehört dem Gegner");
        var kloster = Feld(gold: 100);
        kloster.Kloster(0, 0, 0);
        Soll(true, kloster, "Kloster und 100 Gold reichen nur für einen Mönch");

        // 3. Markt und Reliquie im eigenen Kloster: das Gold für Nahrung kommt
        var reliquie = Feld(gold: 10);
        var heim = reliquie.Kloster(0, 0, 0);
        var r = reliquie.Reliquie(0, 0);
        r.Home = heim;
        Soll(true, reliquie, "Reliquie im Kloster, aber kein Markt und 10 Gold");
        var markt = Bau(reliquie, "Markt", BuildingType.Market, 8, 8);
        Soll(false, reliquie, "Markt und eine Reliquie im Kloster");
        markt.Construction = new Construction(600f);
        Soll(true, reliquie, "der Markt ist erst eine Baustelle, die Reliquie liegt im Kloster");
        markt.Construction = null;
        r.Home = null;
        Soll(true, reliquie, "Markt, aber die Reliquie liegt am Boden");
        r.Home = reliquie.Kloster(1, 12, 0);
        Soll(true, reliquie, "Markt, aber die Reliquie liegt beim Gegner");

        // Ohne Stadtzentrum hilft alles nichts
        var ohne = Feld(nahrung: 1000, holz: 1000, gold: 1000);
        Bau(ohne, "Kaserne", BuildingType.Barracks, 0, 0)
            .Training.Enqueue(UnitType.Militia, new Dictionary<Resource, int> { [Resource.Food] = 60, [Resource.Gold] = 20 }, 21f, ohne.W.P1.Resources);
        ohne.Map.RemoveBuilding(ohne.Map.Buildings.First(b => b.Core.BuildingType == BuildingType.TownCenter));
        Soll(true, ohne, "kein Stadtzentrum mehr, die Kaserne bildet aus");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Dorfbewohner in Ausbildung oder bezahlbar, Fischerboot, Markt mit Reliquie - sonst verloren, auch mit Soldaten");
    }
}
