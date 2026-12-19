using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using BuildingType = AoE.Core.Entities.BuildingType;
using MonkRules = AoE.Core.Combat.MonkRules;
using Tech = AoE.Core.Economy.Tech;
using TechRules = AoE.Core.Economy.TechRules;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe kloster_bild (F16): was Spieler und Computergegner von Mönchen und Reliquien sehen. Reliquien am Boden
/// kennt man nur, wo man sie gesehen hat, und so lange, bis man nachsieht - im Nebel verrät nichts, dass sie
/// geholt wurde oder anderswo liegt; nach dem Laden gilt das Erkundete. Der Zeiger hebt eine Reliquie nur mit
/// einem freien Mönch in der Auswahl hervor; die Infozeile nennt Reliquien und Gold des Klosters und was der
/// Mönch tut; er segnet beim Heilen und Bekehren, nicht beim Warten. Jede Forschung hat ihr Symbol.
/// </summary>
static class KlosterBild
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Klosterbild";
        int vorher = verstoesse.Count;
        try
        {
            TileMap.TestNoFog = true;
            Nebel(wer, verstoesse);
            TileMap.TestNoFog = true;
            Zeiger(wer, verstoesse);
            Infozeile(wer, verstoesse);
            Segen(wer, verstoesse);
            Symbole(wer, verstoesse);
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Reliquien im Nebel, Zeiger, Infozeile, Segen");
    }

    static string Bekannt(TileMap map, int spieler) => string.Join(" ", map.KnownRelics(spieler).Select(p => $"({p.X},{p.Y})"));

    static void Nebel(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        TileMap.TestNoFog = false;
        var map = f.Map;
        // Der eigene Späher sieht die erste, die zweite liegt weit im Unbekannten
        var spaeher = f.Neu(UnitType.Scout, 0, 0, 0);
        var moench = f.Neu(UnitType.Monk, 0, -1, 0);
        var erste = f.Reliquie(3, 0);
        // (das weggeräumte Startdorf hatte schon einen Teil der Karte erkundet)
        var (fx, fy) = new[] { (25, 10), (-25, 10), (25, -10), (-25, -10) }
            .First(p => !map.IsTileExplored(f.MX + p.Item1, f.MY + p.Item2, 0) && !map.IsTileExplored(f.MX + p.Item1, f.MY + p.Item2, 1));
        var zweite = f.Reliquie(fx, fy);
        void Sehen()
        {
            map.UpdateFogOfWarForPlayer(0, map.Units);
            map.UpdateFogOfWarForPlayer(1, map.Units);
            f.Warte(0.1f);
        }
        Sehen();
        if (Bekannt(map, 0) != $"({erste.X},{erste.Y})" || Bekannt(map, 1) != "")
            verstoesse.Add($"{wer}: bekannt sind Spieler 0 [{Bekannt(map, 0)}] und dem Gegner [{Bekannt(map, 1)}], gesehen wurde nur von Spieler 0 ({erste.X},{erste.Y})");
        // In die unbekannte Ferne geklickt: er geht hin, weiß aber nichts von ihr
        f.W.Waehle(new List<Unit> { moench });
        f.Klick(zweite.X, zweite.Y);
        if (moench.RelicGoal != null)
            verstoesse.Add($"{wer}: ein Klick ins Unbekannte verrät die Reliquie");
        f.Weg(moench);

        // Der Computergegner kennt nur, was er gesehen hat
        var ki = f.W.KiBruecke(1);
        if (ki.KnownRelics.Count != 0)
            verstoesse.Add($"{wer}: der Computergegner kennt {ki.KnownRelics.Count} Reliquien, ohne eine gesehen zu haben");
        var kundschafter = f.Neu(UnitType.Scout, 1, fx, fy - 2);
        Sehen();
        if (ki.KnownRelics.Count != 1 || ki.KnownRelics[0].X != zweite.X)
            verstoesse.Add($"{wer}: der Späher des Computergegners sieht die Reliquie, die Brücke meldet {ki.KnownRelics.Count}");
        f.Weg(kundschafter);

        // Der Späher zieht ab; im Nebel holt der Gegner sie, und eine andere fällt auf erkundetes Land
        f.Weg(spaeher);
        Sehen();
        var dieb = f.Neu(UnitType.Monk, 1, 3, 0);
        erste.Carrier = dieb;
        dieb.Relic = erste;
        var gefallen = f.Reliquie(0, 2);
        Sehen();
        if (map.IsTileVisible(erste.X, erste.Y, 0) || !map.IsTileExplored(gefallen.X, gefallen.Y, 0))
            verstoesse.Add($"{wer}: Aufbau stimmt nicht - der Platz soll im Nebel und erkundet sein");
        if (Bekannt(map, 0) != $"({erste.X},{erste.Y})")
            verstoesse.Add($"{wer}: im Nebel kennt Spieler 0 jetzt [{Bekannt(map, 0)}], zuletzt gesehen hat er nur ({erste.X},{erste.Y})");

        // Geladen zählt, was auf erkundetem Land liegt
        var stand = SaveGameStore.Deserialize(SaveGameStore.Serialize((SaveGame)f.W.Call("CaptureSave")));
        if (Bekannt(new Welt(stand).Map, 0) != $"({gefallen.X},{gefallen.Y})")
            verstoesse.Add($"{wer}: geladen kennt Spieler 0 [{Bekannt(new Welt(stand).Map, 0)}], auf Erkundetem liegt ({gefallen.X},{gefallen.Y})");

        // Wieder hingesehen: dort liegt sie nicht mehr, dafür die andere
        f.Weg(dieb);
        erste.Carrier = null;
        erste.Home = f.Kloster(1, 20, -12);
        f.Neu(UnitType.Scout, 0, 1, 0);
        Sehen();
        if (Bekannt(map, 0) != $"({gefallen.X},{gefallen.Y})")
            verstoesse.Add($"{wer}: nach dem Nachsehen kennt Spieler 0 [{Bekannt(map, 0)}], erwartet nur ({gefallen.X},{gefallen.Y})");
    }

    static void Zeiger(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        var miliz = f.Neu(UnitType.Militia, 0, 0, 4);
        var r = f.Reliquie(5, 0);
        f.Warte(0.1f);
        string Hebt()
        {
            var h = f.W.Call("HoverUnder", f.Mitte(r.X, r.Y));
            object Feld(string n) => h.GetType().GetField(n).GetValue(h);
            return $"{Feld("Kind")} {Feld("X")},{Feld("Y")}";
        }
        f.W.Waehle(new List<Unit> { moench });
        if (Hebt() != $"Tile {r.X},{r.Y}")
            verstoesse.Add($"{wer}: mit einem Mönch hebt der Zeiger über der Reliquie „{Hebt()}“ hervor, erwartet Tile {r.X},{r.Y}");
        f.W.Waehle(new List<Unit> { miliz });
        if (!Hebt().StartsWith("None"))
            verstoesse.Add($"{wer}: mit einer Miliz hebt der Zeiger die Reliquie hervor");
        var getragen = f.Reliquie(0, 0);
        getragen.Carrier = moench;
        moench.Relic = getragen;
        f.W.Waehle(new List<Unit> { moench });
        if (!Hebt().StartsWith("None"))
            verstoesse.Add($"{wer}: mit einem Träger hebt der Zeiger die zweite Reliquie hervor");
    }

    static void Infozeile(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        var blau = f.Kloster(0, -10, -2);
        var rot = f.Kloster(1, 10, -2);
        string Text(Building b) => (string)f.W.Call("BuildingStatus", b);
        if (Text(blau).Contains("Reliquien"))
            verstoesse.Add($"{wer}: das leere Kloster meldet „{Text(blau)}“");
        foreach (var k in new[] { blau, blau, rot })
            f.Reliquie(0, 0).Home = k;
        if (!Text(blau).Contains("Reliquien: 2 (+60 Gold je Minute)"))
            verstoesse.Add($"{wer}: ein Kloster mit zwei Reliquien meldet „{Text(blau)}“");
        if (Text(rot).Contains("Reliquien"))
            verstoesse.Add($"{wer}: das gegnerische Kloster verrät seine Reliquien: „{Text(rot)}“");

        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        void Meldet(string erwartet)
        {
            var text = ((string)f.W.Call("MonkStatus", moench)).Trim();
            if (text != erwartet)
                verstoesse.Add($"{wer}: der Mönch meldet „{text}“, erwartet „{erwartet}“");
        }
        Meldet("");
        moench.RestTimer = 12.2f;
        Meldet("erholt sich: 13 s");
        moench.RestTimer = 0f;
        moench.ConvertTarget = f.Neu(UnitType.Archer, 1, 20, 12);
        Meldet("bekehrt: Bogenschütze");
        moench.ConvertTarget = null;
        moench.HealTarget = f.Neu(UnitType.Villager, 0, -20, 12);
        Meldet("heilt: Dorfbewohner");
        moench.HealTarget = null;
        moench.RelicGoal = f.Reliquie(5, 5);
        Meldet("holt eine Reliquie");
        moench.Relic = moench.RelicGoal;
        moench.RelicGoal = null;
        Meldet("trägt eine Reliquie");
    }

    // Ohne eigenes Symbol zeigte die Taste E im Kloster den Amboss der Schmiede: jede Forschung, die ein
    // Gebäude anbietet, braucht ihres - eingetragen, als Bild da und im Content
    static void Symbole(string wer, List<string> verstoesse)
    {
        var symbole = ((ValueTuple<string, string>[])Welt.Konstante("NameIcons")).ToDictionary(s => s.Item1, s => s.Item2);
        const string content = "AgeOfEvolutions/AgeOfEvolutions.Core/Content/";
        string mgcb = File.ReadAllText(content + "AgeOfEvolutions.mgcb");
        foreach (var name in ((ValueTuple<Tech, Keys>[])Welt.Konstante("Researches")).Select(t => TechRules.NameOf(t.Item1)))
            if (!symbole.TryGetValue(name, out var bild))
                verstoesse.Add($"{wer}: die Forschung {name} hat kein eigenes Symbol (NameIcons)");
            else if (!File.Exists(content + bild + ".png") || !mgcb.Contains($"/build:{bild}.png"))
                verstoesse.Add($"{wer}: das Symbol {bild} der Forschung {name} fehlt im Content");
    }

    static void Segen(string wer, List<string> verstoesse)
    {
        const BindingFlags S = BindingFlags.NonPublic | BindingFlags.Static;
        var segnet = typeof(RTSGameplayScreen).GetMethod("IsBlessing", S);
        var bild = typeof(RTSGameplayScreen).GetMethod("BlessFrame", S);
        bool Segnet(Unit u) => (bool)segnet.Invoke(null, new object[] { u });
        var f = new KlosterFeld();
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        if (Segnet(moench))
            verstoesse.Add($"{wer}: ein untätiger Mönch segnet");
        var ziel = f.Neu(UnitType.Villager, 1, 6, 0);
        f.W.Call("ConvertUnits", new List<Unit> { moench }, ziel);
        if (moench.State != UnitState.Converting || !Segnet(moench))
            verstoesse.Add($"{wer}: beim Bekehren segnet der Mönch nicht ({moench.State})");
        moench.RestTimer = 5f;
        if (Segnet(moench))
            verstoesse.Add($"{wer}: der Mönch segnet, solange er sich erholt");
        f.Weg(ziel);
        f.Neu(UnitType.Villager, 0, 2, 0).Health = 3;
        f.W.LaufeBis(() => moench.State == UnitState.Healing, 5f);
        if (moench.State != UnitState.Healing || !Segnet(moench))
            verstoesse.Add($"{wer}: beim Heilen segnet der Mönch nicht ({moench.State})");
        var bilder = Enumerable.Range(0, 200).Select(i => (int)bild.Invoke(null, new object[] { i * 0.02f, 8 })).ToList();
        if (!bilder.Distinct().OrderBy(b => b).SequenceEqual(Enumerable.Range(0, 8)) || bilder[0] != 0)
            verstoesse.Add($"{wer}: in vier Sekunden zeigt der Segen die Bilder {string.Join(" ", bilder.Distinct())}, erwartet 0 bis 7");
    }
}
