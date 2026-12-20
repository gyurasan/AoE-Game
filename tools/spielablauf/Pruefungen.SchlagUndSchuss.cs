using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Schlag (C4n): die Schlagbilder folgen dem Schlagtakt AttackTimer - nach dem Treffer
    // durchziehen und zurücknehmen, dann bereit, ausholen, über den Kopf, und das Trefferbild
    // steht genau dann, wenn die Stärke sinkt (AttackTimer erreicht RELOAD_SECONDS).
    internal static void Schlag(List<string> verstoesse)
    {
        const string wer = "Schlag";
        int vorher = verstoesse.Count;
        var w = new Welt();
        float takt = AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS;
        int Bild(float t) => (int)w.Call("AttackPhase", t);
        var folge = new List<int>();
        for (float t = 0f; t < takt; t += takt / 400f)
        {
            int b = Bild(t);
            if (b < 0 || b > 7) { verstoesse.Add($"{wer}: AttackPhase({t:0.000}) = {b} liegt nicht zwischen 0 und 7"); break; }
            if (folge.Count == 0 || folge[^1] != b) folge.Add(b);
        }
        var soll = new List<int> { 6, 7, 0, 1, 2, 3, 4, 5 };
        if (!folge.SequenceEqual(soll))
            verstoesse.Add($"{wer}: Schlagbilder über einen Takt {string.Join(",", folge)} statt {string.Join(",", soll)}");
        if (Bild(takt * 0.999f) != 5)
            verstoesse.Add($"{wer}: kurz vor dem Treffer Bild {Bild(takt * 0.999f)} statt 5 (Hieb)");
        if (Bild(takt * 0.01f) != 6)
            verstoesse.Add($"{wer}: direkt nach dem Treffer Bild {Bild(takt * 0.01f)} statt 6 (durchziehen)");
        if (Bild(takt) != 5 || Bild(takt * 3f) != 5)
            verstoesse.Add($"{wer}: über dem Takt Bild {Bild(takt)} statt 5 - der Anteil ist nicht begrenzt");
        if (Bild(takt * 0.4f) != 0)
            verstoesse.Add($"{wer}: mitten im Takt Bild {Bild(takt * 0.4f)} statt 0 (bereit)");
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(",", folge)} je Takt, Hieb genau beim Treffer");
    }

    // Bogenschuss (2026-11-27, Bildprüfung „Bogenschütze ohne Schussphasen“): die acht Schussbilder
    // (bereit, ziehen, voll, los, zurück) folgen dem Schlagtakt wie die Schlagbilder, aber um die
    // Flugzeit des Pfeils vorgezogen - „los“ (6) kommt genau, wenn MaybeLaunchArrow den Pfeil
    // loslässt, davor steht „voll“ (5). Der Pfeil startet am Bogen (ARROW_ORIGIN 9/-19), auf der
    // Seite des Ziels. Je Karte ein Schütze gegen eine Miliz rechts, links und weit weg (die
    // Flugzeit ist bei ARROW_MAX_FLIGHT gedeckelt).
    internal static void Schuss(int karte, List<string> verstoesse)
    {
        var wer = $"Karte {karte}, Schuss";
        int vorher = verstoesse.Count;
        const BindingFlags S = BindingFlags.NonPublic | BindingFlags.Static;
        var typ = typeof(RTSGameplayScreen);
        var herkunft = typ.GetMethod("ArrowOrigin", S);
        var flugzeit = typ.GetMethod("ArrowFlight", S);
        if (herkunft is null || flugzeit is null)
        {
            verstoesse.Add($"{wer}: ArrowOrigin oder ArrowFlight fehlt");
            return;
        }
        float takt = AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS;
        var w = new Welt();
        var pfeile = (System.Collections.IList)w.Get("_arrows");
        var platz = w.FreieKachel(w.Dorfbewohner().First(), 4);
        var schuetze = NeueEinheit(w, UnitType.Archer, 0, platz);
        var gegner = NeueEinheit(w, UnitType.Militia, 1, platz);
        var notiz = new List<string>();
        foreach (var (kacheln, seite) in new[] { (3f, "rechts"), (-4f, "links"), (14f, "weit rechts") })
        {
            gegner.Position = schuetze.Position + new Vector2(kacheln * 32f, 0f);
            schuetze.UnitTarget = gegner;
            schuetze.AttackTarget = null;
            schuetze.State = UnitState.Attacking;
            var ziel = gegner.Position + new Vector2(0, -10);      // ArrowTarget: auf die Brust
            var soll = schuetze.Position + new Vector2(kacheln < 0 ? -9f : 9f, -19f);
            var von = (Vector2)herkunft.Invoke(null, new object[] { schuetze, ziel });
            if (Vector2.Distance(von, soll) > 0.01f)
                verstoesse.Add($"{wer}, Ziel {seite}: ArrowOrigin {von}, erwartet {soll} (am Bogen, zur Seite des Ziels)");
            float vorlauf = (float)flugzeit.Invoke(null, new object[] { Vector2.Distance(soll, ziel) });
            float abschuss = takt - vorlauf;
            int Bild(float t)
            {
                schuetze.AttackTimer = t;
                return (int)w.Call("ShotPhase", schuetze);
            }
            // Über einen ganzen Takt ab dem Abschuss: los, zurück, bereit, viermal ziehen bis voll
            var folge = new List<int>();
            for (int i = 0; i < 400; i++)
            {
                float t = (abschuss + 0.0005f + i * takt / 400f) % takt;
                int b = Bild(t);
                if (b < 0 || b > 7) { verstoesse.Add($"{wer}, Ziel {seite}: ShotPhase bei {t:0.000} s = {b}"); break; }
                if (folge.Count == 0 || folge[^1] != b) folge.Add(b);
            }
            var sollFolge = new List<int> { 6, 7, 0, 1, 2, 3, 4, 5 };
            if (!folge.SequenceEqual(sollFolge))
                verstoesse.Add($"{wer}, Ziel {seite}: Schussbilder ab dem Abschuss {string.Join(",", folge)} statt {string.Join(",", sollFolge)}");
            if (Bild(abschuss - 0.002f) != 5 || Bild(abschuss + 0.002f) != 6)
                verstoesse.Add($"{wer}, Ziel {seite}: um den Abschuss ({abschuss:0.000} s) Bild {Bild(abschuss - 0.002f)} -> {Bild(abschuss + 0.002f)} statt 5 -> 6");
            // Beim Treffer (Takt neu bei 0) ist der Pfeil schon unterwegs: nicht mehr „voll“
            if (vorlauf > 0.2f && Bild(0.001f) == 5)
                verstoesse.Add($"{wer}, Ziel {seite}: beim Treffer noch Bild 5 (voll), der Pfeil flog vor {vorlauf:0.00} s los");
            // Der Pfeil startet, wo ArrowOrigin sagt
            pfeile.Clear();
            schuetze.AttackTimer = abschuss + 0.001f;
            w.Call("MaybeLaunchArrow", schuetze, abschuss - 0.01f);
            if (pfeile.Count != 1)
                verstoesse.Add($"{wer}, Ziel {seite}: {pfeile.Count} Pfeile beim Abschuss statt 1");
            else if (Vector2.Distance((Vector2)Feldwert(pfeile[0], "From"), soll) > 0.01f)
                verstoesse.Add($"{wer}, Ziel {seite}: der Pfeil startet bei {Feldwert(pfeile[0], "From")}, erwartet {soll} (am Bogen)");
            notiz.Add($"{seite} Vorlauf {vorlauf:0.00} s");
        }
        pfeile.Clear();
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: 6,7,0,1,2,3,4,5 ab dem Abschuss, Pfeil am Bogen ({string.Join(", ", notiz)})");
    }

    // Bewegung der Figuren (C6v): UpdateUnitMotion erkennt, ob eine Einheit läuft
    // und wohin sie blickt; nach kurzem Stillstand gilt sie wieder als stehend und
    // behält ihre Blickrichtung. DrawVillager wählt danach Gehen, Arbeiten oder Stehen.
    internal static void Animation(List<string> verstoesse)
    {
        const string wer = "Animation";
        const float bild = 1f / 60f;
        var w = new Welt();
        int vorher = verstoesse.Count;
        var dorf = w.Dorfbewohner().First();
        var start = dorf.Position;

        object Bewegung() => ((System.Collections.IDictionary)w.Get("_unitMotion"))[dorf]
            ?? throw new InvalidOperationException("keine Bewegung zum Dorfbewohner gemerkt");
        float LaeuftNoch() => (float)Bewegung().GetType().GetField("MovingFor").GetValue(Bewegung());
        bool Links() => (bool)Bewegung().GetType().GetField("FacingLeft").GetValue(Bewegung());

        w.Call("UpdateUnitMotion", bild);              // erster Aufruf merkt die Ausgangslage
        dorf.Position = start + new Vector2(-2, 0);
        w.Call("UpdateUnitMotion", bild);
        if (LaeuftNoch() <= 0f)
            verstoesse.Add($"{wer}: nach einem Schritt gilt der Dorfbewohner nicht als laufend");
        if (!Links())
            verstoesse.Add($"{wer}: nach einem Schritt nach links blickt er nicht nach links");

        dorf.Position = start + new Vector2(1, 0);
        w.Call("UpdateUnitMotion", bild);
        if (Links())
            verstoesse.Add($"{wer}: nach einem Schritt nach rechts blickt er noch nach links");

        for (int i = 0; i < 20; i++)                    // 1/3 Sekunde Stillstand
            w.Call("UpdateUnitMotion", bild);
        if (LaeuftNoch() > 0f)
            verstoesse.Add($"{wer}: nach einer Drittelsekunde Stillstand gilt er noch als laufend");
        if (Links())
            verstoesse.Add($"{wer}: im Stand hat er die Blickrichtung gewechselt");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: läuft, blickt in Laufrichtung, steht nach kurzem Stillstand und behält die Richtung");
    }
}
