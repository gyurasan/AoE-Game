using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using HealRules = AoE.Core.Combat.HealRules;
using MonkRules = AoE.Core.Combat.MonkRules;
using Tech = AoE.Core.Economy.Tech;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe bekehren (F16): ein untätiger Mönch bekehrt einen feindlichen Soldaten in Reichweite von selbst,
/// danach erholt er sich 30 s; Dorfbewohner nur auf Befehl, dann läuft er hin; die Bekehrte gehört mit
/// Bevölkerung, Forschungsstand und ohne Auftrag dem neuen Besitzer, ihre Gegner lassen von ihr ab;
/// Geräte, Gebäude und Mönche nicht; mit Glaube dauert es das Anderthalbfache; gemischte Auswahl: Soldaten
/// greifen an, Mönche bekehren; ein Laufbefehl beendet es; der gegnerische Mönch kann dasselbe, und
/// eigene Soldaten in der Nähe greifen ihn an.
/// </summary>
static class Bekehren
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Bekehren";
        int vorher = verstoesse.Count;
        var notiz = new List<string>();
        TileMap.TestNoFog = true;
        try
        {
            VonSelbst(wer, verstoesse, notiz);
            AufBefehl(wer, verstoesse, notiz);
            Forschungsstand(wer, verstoesse);
            NichtBekehrbar(wer, verstoesse);
            Gemischt(wer, verstoesse);
            Verfolgung(wer, verstoesse);
            Gegner(wer, verstoesse, notiz);
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}");
    }

    static string Lage(Unit m) => $"Zustand {m.State}, Ziel {m.ConvertTarget?.Type.ToString() ?? "-"}, "
                                  + $"{m.ConvertTime:0.0}/{m.ConvertNeed:0.0} s, Erholung {m.RestTimer:0.0}";

    // Gehört die Einheit ganz dem Besitzer: Kern, Spielerliste, Bevölkerung?
    static void GehoertZu(string wer, KlosterFeld f, Unit u, int besitzer, List<string> verstoesse)
    {
        var (neu, alt) = (f.Spieler(besitzer), f.Spieler(1 - besitzer));
        if (u.OwnerId != besitzer || u.Core.OwnerId != besitzer)
            verstoesse.Add($"{wer}: {u.Type} gehört Spieler {u.OwnerId}, ihr Kern {u.Core.OwnerId}, erwartet {besitzer}");
        if (!neu.Units.Contains(u) || alt.Units.Contains(u))
            verstoesse.Add($"{wer}: {u.Type} steht in der falschen Spielerliste");
        foreach (var p in new[] { neu, alt })
        {
            int soll = f.Map.Units.Where(x => x.OwnerId == p.Id).Sum(x => CoreUnits.PopulationSlots(x.Type));
            if (p.PopulationCount != soll)
                verstoesse.Add($"{wer}: Bevölkerung von Spieler {p.Id} ist {p.PopulationCount}, auf der Karte stehen {soll}");
        }
    }

    static void VonSelbst(string wer, List<string> verstoesse, List<string> notiz)
    {
        var f = new KlosterFeld();
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        var baeuerin = f.Neu(UnitType.Villager, 1, 0, 5);
        f.Warte(3f);
        if (moench.ConvertTarget != null)
            verstoesse.Add($"{wer}: der Mönch bekehrt eine vorbeigehende Dorfbewohnerin von selbst ({Lage(moench)})");
        f.Weg(baeuerin);

        var weit = f.Neu(UnitType.Archer, 1, 11, 0);
        weit.Core.Stats.VisionRange = 0;
        f.Warte(2f);
        if (moench.ConvertTarget != null)
            verstoesse.Add($"{wer}: der Mönch bekehrt von selbst {f.Kacheln(moench, weit):0.0} Kacheln weit, Reichweite {MonkRules.CONVERT_RANGE_TILES}");
        f.Weg(weit);

        // Zwei Mönche und zwei Feinde: jeder nimmt seinen eigenen
        var g = new KlosterFeld();
        var paar = new[] { g.Neu(UnitType.Monk, 0, 0, 0), g.Neu(UnitType.Monk, 0, 0, 1) };
        foreach (int x in new[] { 6, 8 })
            g.Neu(UnitType.Archer, 1, x, 0).Core.Stats.VisionRange = 0;
        g.W.LaufeBis(() => paar.All(m => m.ConvertTarget != null), 2f);
        if (paar.Any(m => m.ConvertTarget == null) || paar[0].ConvertTarget == paar[1].ConvertTarget)
            verstoesse.Add($"{wer}: zwei Mönche, zwei Feinde - sie bekehren nicht je einen ({Lage(paar[0])} / {Lage(paar[1])})");

        var miliz = f.Neu(UnitType.Militia, 1, 7, 0);
        miliz.Health = 17;
        f.W.LaufeBis(() => moench.ConvertTarget == miliz, 2f);
        if (moench.ConvertTarget != miliz || moench.State != UnitState.Converting)
        {
            verstoesse.Add($"{wer}: eine feindliche Miliz 7 Kacheln weg - der untätige Mönch bekehrt sie nicht ({Lage(moench)})");
            return;
        }
        if (moench.ConvertNeed < MonkRules.CONVERT_MIN_SECONDS || moench.ConvertNeed > MonkRules.CONVERT_MAX_SECONDS)
            verstoesse.Add($"{wer}: die Bekehrung soll {moench.ConvertNeed:0.0} s dauern, erwartet 4 bis 10");
        float braucht = moench.ConvertNeed;
        float dauer = f.W.LaufeBis(() => { moench.Health = moench.MaxHealth; return miliz.OwnerId == 0; }, 12f);
        if (miliz.OwnerId != 0)
        {
            verstoesse.Add($"{wer}: nach {dauer:0.0} s noch nicht bekehrt ({Lage(moench)})");
            return;
        }
        if (Math.Abs(dauer - braucht) > 0.6f)
            verstoesse.Add($"{wer}: bekehrt nach {dauer:0.0} s, gewürfelt waren {braucht:0.0}");
        GehoertZu(wer, f, miliz, 0, verstoesse);
        if (miliz.Health != 17)
            verstoesse.Add($"{wer}: die Bekehrte hat {miliz.Health} Lebenspunkte, vorher 17");
        if (miliz.UnitTarget != null || miliz.Path.Count > 0 || miliz.State != UnitState.Idle)
            verstoesse.Add($"{wer}: die Bekehrte steht nicht untätig (Zustand {miliz.State}, Ziel {miliz.UnitTarget?.Type})");
        if (moench.ConvertTarget != null || moench.State != UnitState.Idle || moench.RestTimer < MonkRules.REST_SECONDS - 0.1f)
            verstoesse.Add($"{wer}: nach der Bekehrung erholt sich der Mönch nicht ({Lage(moench)})");
        notiz.Add($"von selbst in {dauer:0.0} s");

        // Erholung: 30 s lang bekehrt er niemanden, dann den Nächsten. Heilen darf er.
        f.Weg(miliz);
        var zweite = f.Neu(UnitType.Archer, 1, 6, 0);
        zweite.Core.Stats.VisionRange = 0;   // der Schütze schießt nicht von selbst
        float pause = f.W.LaufeBis(() => moench.ConvertTarget != null, 40f);
        if (pause < MonkRules.REST_SECONDS - 1f || pause > MonkRules.REST_SECONDS + 1.5f)
            verstoesse.Add($"{wer}: die nächste Bekehrung begann nach {pause:0.0} s, erwartet rund {MonkRules.REST_SECONDS:0}");
    }

    static void AufBefehl(string wer, List<string> verstoesse, List<string> notiz)
    {
        var f = new KlosterFeld();
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        var bauer = f.Neu(UnitType.Villager, 1, 14, 0);
        f.W.Waehle(new List<Unit> { moench });
        f.Klick(bauer);
        if (moench.ConvertTarget != bauer || moench.State != UnitState.Moving)
        {
            verstoesse.Add($"{wer}: Linksklick auf einen Dorfbewohner 14 Kacheln weg - kein Bekehrungsauftrag ({Lage(moench)})");
            return;
        }
        f.W.LaufeBis(() => moench.State == UnitState.Converting, 20f);
        float abstand = f.Kacheln(moench, bauer);
        if (moench.State != UnitState.Converting || abstand > MonkRules.CONVERT_RANGE_TILES + 0.01f || abstand < 6f)
            verstoesse.Add($"{wer}: der Mönch bekehrt aus {abstand:0.0} Kacheln, erwartet 6 bis 9 ({Lage(moench)})");
        // Noch einmal klicken setzt den Fortschritt nicht zurück
        f.Warte(1f);
        float fortschritt = moench.ConvertTime;
        f.Klick(bauer);
        if (moench.ConvertTime < fortschritt || fortschritt < 0.9f)
            verstoesse.Add($"{wer}: noch einmal klicken setzt die Bekehrung zurück ({fortschritt:0.0} -> {moench.ConvertTime:0.0})");
        f.W.LaufeBis(() => bauer.OwnerId == 0, 12f);
        GehoertZu(wer, f, bauer, 0, verstoesse);
        if (f.W.Auswahl().Count != 1 || f.W.Auswahl()[0] != moench)
            verstoesse.Add($"{wer}: die Auswahl wechselte beim Bekehren");
        if (f.Meldung is null || !f.Meldung.Contains("bekehrt"))
            verstoesse.Add($"{wer}: die Leiste meldet „{f.Meldung}“ statt der Bekehrung");
        notiz.Add($"auf Befehl aus {abstand:0.0} Kacheln");

        // Ein Laufbefehl beendet die Bekehrung
        moench.RestTimer = 0f;
        var zweiter = f.Neu(UnitType.Villager, 1, 5, 6);
        f.W.Waehle(new List<Unit> { moench });
        f.Klick(zweiter);
        f.Warte(1f);
        f.W.Call("IssueCommand", 0, new List<Unit> { moench }, new Vector2(f.MX - 8, f.MY));
        if (moench.ConvertTarget != null || moench.State != UnitState.Moving)
            verstoesse.Add($"{wer}: ein Laufbefehl beendet die Bekehrung nicht ({Lage(moench)})");
        f.Warte(8f);
        if (zweiter.OwnerId != 1)
            verstoesse.Add($"{wer}: nach dem Laufbefehl wurde trotzdem bekehrt");

        // Wer sich noch erholt, nimmt den Befehl an und wartet
        moench.RestTimer = 5f;
        f.Klick(zweiter);
        f.W.LaufeBis(() => moench.State == UnitState.Converting, 20f);
        moench.RestTimer = 3f;
        f.Warte(2.5f);
        if (moench.ConvertTime > 0f || moench.ConvertTarget != zweiter)
            verstoesse.Add($"{wer}: der Mönch bekehrt, bevor er sich erholt hat ({Lage(moench)})");
        f.Warte(1f);
        if (moench.ConvertTime <= 0f)
            verstoesse.Add($"{wer}: der erholte Mönch fängt nicht an ({Lage(moench)})");
    }

    // Es gilt der Forschungsstand des neuen Besitzers; Glaube beim Ziel dauert das Anderthalbfache
    static void Forschungsstand(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        f.Erforscht(0, Tech.Forging);
        f.Erforscht(1, Tech.ScaleMailArmor, Tech.Faith);
        var eigene = f.Neu(UnitType.Militia, 0, -12, -12);
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        var miliz = f.Neu(UnitType.Militia, 1, 6, 0);
        f.W.Call("ConvertUnits", new List<Unit> { moench }, miliz);
        if (moench.ConvertNeed < 1.5f * MonkRules.CONVERT_MIN_SECONDS || moench.ConvertNeed > 1.5f * MonkRules.CONVERT_MAX_SECONDS)
            verstoesse.Add($"{wer}: gegen Glaube soll die Bekehrung {moench.ConvertNeed:0.0} s dauern, erwartet 6 bis 15");
        var zeiten = new List<float>();
        for (int i = 0; i < 60; i++)
        {
            moench.ConvertTarget = null;
            f.W.Call("ConvertUnits", new List<Unit> { moench }, miliz);
            zeiten.Add(moench.ConvertNeed);
        }
        if (zeiten.Max() - zeiten.Min() < 4f || zeiten.Max() > 15.01f || zeiten.Min() < 5.99f)
            verstoesse.Add($"{wer}: 60 Würfe gegen Glaube liegen zwischen {zeiten.Min():0.0} und {zeiten.Max():0.0} s, erwartet 6 bis 15 gestreut");
        f.W.Call("ChangeOwner", miliz, 0);
        GehoertZu(wer, f, miliz, 0, verstoesse);
        if (miliz.AttackPower != eigene.AttackPower || miliz.Armor != eigene.Armor || miliz.MaxHealth != eigene.MaxHealth)
            verstoesse.Add($"{wer}: die Bekehrte hat Angriff {miliz.AttackPower}, Rüstung {miliz.Armor}, {miliz.MaxHealth} LP - "
                           + $"eine eigene Miliz {eigene.AttackPower}, {eigene.Armor}, {eigene.MaxHealth}");
    }

    static void NichtBekehrbar(string wer, List<string> verstoesse)
    {
        foreach (var typ in new[] { UnitType.Ram, UnitType.Catapult, UnitType.Monk })
        {
            var f = new KlosterFeld();
            var moench = f.Neu(UnitType.Monk, 0, 0, 0);
            var ziel = f.Neu(typ, 1, 6, 0);
            if (typ == UnitType.Monk)
                ziel.RestTimer = 100f;
            f.W.Waehle(new List<Unit> { moench });
            f.Klick(ziel);
            if (moench.ConvertTarget != null)
                verstoesse.Add($"{wer}: Klick mit dem Mönch auf {typ} gibt einen Bekehrungsauftrag");
            if (f.Meldung is null || !f.Meldung.Contains("Mönche bekehren keine"))
                verstoesse.Add($"{wer}: Klick mit dem Mönch auf {typ} meldet „{f.Meldung}“");
            f.Warte(2f);
            if (moench.ConvertTarget != null || ziel.OwnerId != 1)
                verstoesse.Add($"{wer}: der Mönch bekehrt {typ} von selbst");
        }
        // Wer eine Reliquie trägt, bekehrt und heilt nicht
        var g = new KlosterFeld();
        var traeger = g.Neu(UnitType.Monk, 0, 0, 0);
        var r = g.Reliquie(0, 0);
        r.Carrier = traeger;
        traeger.Relic = r;
        var feind = g.Neu(UnitType.Archer, 1, 6, 0);
        feind.Core.Stats.VisionRange = 0;
        var wunde = g.Neu(UnitType.Villager, 0, 2, 2);
        wunde.Health = 5;
        g.W.Waehle(new List<Unit> { traeger });
        g.Klick(feind);
        g.Klick(wunde);
        g.Warte(2f);
        if (traeger.ConvertTarget != null || traeger.HealTarget != null || wunde.Health != 5)
            verstoesse.Add($"{wer}: ein Mönch mit Reliquie bekehrt oder heilt ({Lage(traeger)}, Patientin {wunde.Health} LP)");
    }

    // Soldaten der Auswahl greifen an, der Mönch bekehrt; danach lassen sie von der Bekehrten ab
    static void Gemischt(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        var miliz = f.Neu(UnitType.Militia, 0, 1, 1);
        var ziel = f.Neu(UnitType.Cavalry, 1, 7, 0);
        f.W.Waehle(new List<Unit> { moench, miliz });
        f.Klick(ziel);
        if (miliz.UnitTarget != ziel || moench.ConvertTarget != ziel)
            verstoesse.Add($"{wer}: gemischte Auswahl - Miliz auf {miliz.UnitTarget?.Type.ToString() ?? "-"}, Mönch auf {moench.ConvertTarget?.Type.ToString() ?? "-"}");
        f.W.LaufeBis(() =>
        {
            foreach (var u in new[] { moench, miliz, ziel })
                u.Health = u.MaxHealth;
            return ziel.OwnerId == 0;
        }, 14f);
        GehoertZu(wer, f, ziel, 0, verstoesse);
        if (miliz.UnitTarget == ziel)
            verstoesse.Add($"{wer}: die Miliz greift den Bekehrten weiter an");
        int hp = ziel.Health;
        f.Warte(3f);
        if (ziel.Health < hp || ziel.UnitTarget != null)
            verstoesse.Add($"{wer}: nach der Bekehrung wird weiter gekämpft (Ritter {hp} -> {ziel.Health} LP, Ziel {ziel.UnitTarget?.Type})");
    }

    // Von selbst gewählt: läuft das Ziel weg, gibt er auf; auf Befehl läuft er nach
    static void Verfolgung(string wer, List<string> verstoesse)
    {
        foreach (bool befohlen in new[] { false, true })
        {
            var f = new KlosterFeld();
            var moench = f.Neu(UnitType.Monk, 0, 0, 0);
            var ziel = f.Neu(UnitType.Scout, 1, 6, 0);
            ziel.Core.Stats.VisionRange = 0;
            if (befohlen)
            {
                f.W.Waehle(new List<Unit> { moench });
                f.Klick(ziel);
            }
            else
                f.W.LaufeBis(() => moench.ConvertTarget == ziel, 2f);
            moench.ConvertNeed = 60f;
            var start = moench.Position;
            f.W.Call("IssueCommand", 1, new List<Unit> { ziel }, new Vector2(f.MX + 16, f.MY));
            f.Warte(12f);
            float gelaufen = Vector2.Distance(start, moench.Position) / f.T;
            if (!befohlen && (moench.ConvertTarget != null || gelaufen > 0.5f))
                verstoesse.Add($"{wer}: von selbst gewähltes Ziel lief weg - der Mönch läuft {gelaufen:0.0} Kacheln nach ({Lage(moench)})");
            if (befohlen && (moench.ConvertTarget != ziel || gelaufen < 4f || moench.State != UnitState.Converting))
                verstoesse.Add($"{wer}: befohlenes Ziel lief weg - der Mönch folgt nicht ({gelaufen:0.0} Kacheln, {Lage(moench)})");
        }
    }

    // Der gegnerische Mönch bekehrt eine eigene Einheit; Soldaten in der Nähe greifen ihn an
    static void Gegner(string wer, List<string> verstoesse, List<string> notiz)
    {
        var f = new KlosterFeld();
        var moench = f.Neu(UnitType.Monk, 1, 0, 0);
        var opfer = f.Neu(UnitType.Militia, 0, 7, 0);
        f.W.Waehle(new List<Unit> { opfer });
        var treffer = (double[])f.W.Get("_lastDamage");
        treffer[0] = -77.0;
        f.W.LaufeBis(() => moench.State == UnitState.Converting, 2f);
        f.Warte(0.1f);
        if (treffer[0] == -77.0)
            verstoesse.Add($"{wer}: die Bekehrung einer eigenen Einheit meldet keinen Angriff");
        if (moench.ConvertTarget != opfer)
            verstoesse.Add($"{wer}: der gegnerische Mönch bekehrt die Miliz nicht ({Lage(moench)})");
        f.W.LaufeBis(() => opfer.UnitTarget == moench, 2f);
        if (opfer.UnitTarget != moench)
            verstoesse.Add($"{wer}: die untätige Miliz lässt sich bekehren, ohne den Mönch anzugreifen");
        f.W.LaufeBis(() => { moench.Health = moench.MaxHealth; return opfer.OwnerId == 1; }, 12f);
        GehoertZu(wer, f, opfer, 1, verstoesse);
        if (f.W.Auswahl().Contains(opfer) || opfer.IsSelected)
            verstoesse.Add($"{wer}: die übergelaufene Miliz ist noch ausgewählt");
        if (f.Meldung is null || !f.Meldung.Contains("läuft zum Gegner über"))
            verstoesse.Add($"{wer}: die Leiste meldet „{f.Meldung}“ statt des Überlaufens");
        notiz.Add("Gegner bekehrt auch");
    }
}
