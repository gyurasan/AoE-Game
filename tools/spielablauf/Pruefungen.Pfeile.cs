using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using Tech = AoE.Core.Economy.Tech;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Pfeile (A3): ein Bogenschütze lässt jeden Pfeil so los, dass er genau beim Treffer ankommt;
    // Nahkämpfer schießen keine Pfeile
    internal static void Pfeile(int karte, List<string> verstoesse)
    {
        var wer = $"Karte {karte}, Pfeile";
        int vorher = verstoesse.Count;
        var typ = typeof(RTSGameplayScreen);
        var flug = typ.GetMethod("ArrowFlight", BindingFlags.NonPublic | BindingFlags.Static);
        foreach (var (d, soll) in new[] { (0f, 0.15f), (26f, 0.15f), (130f, 0.5f), (156f, 0.6f), (2000f, 0.6f) })
        {
            float ist = (float)flug.Invoke(null, new object[] { d });
            if (Math.Abs(ist - soll) > 0.001f)
                verstoesse.Add($"{wer}: Flugzeit über {d} px {ist:0.000} s, erwartet {soll:0.000}");
        }
        // Die Flugbahn: von From nach To im Bogen, auf halber Strecke ARROW_ARC · Strecke über der Linie
        var pfeilTyp = typ.GetNestedType("Arrow", BindingFlags.NonPublic);
        var probe = Activator.CreateInstance(pfeilTyp, true);
        pfeilTyp.GetField("From").SetValue(probe, new Vector2(100f, 200f));
        pfeilTyp.GetField("To").SetValue(probe, new Vector2(200f, 200f));
        pfeilTyp.GetField("Flight").SetValue(probe, 0.4f);
        var bahn = typ.GetMethod("ArrowAt", BindingFlags.NonPublic | BindingFlags.Static);
        (Vector2 P, float Winkel) wo(float t)
        {
            var args = new object[] { probe, t, 0f };
            var p = (Vector2)bahn.Invoke(null, args);
            return (p, (float)args[2]);
        }
        var (start, w0) = wo(0f);
        var (mitte, wm) = wo(0.2f);
        var (ende, we) = wo(0.4f);
        var (danach, _) = wo(1f);
        if (Vector2.Distance(start, new Vector2(100f, 200f)) > 0.01f || Vector2.Distance(ende, new Vector2(200f, 200f)) > 0.01f
            || Vector2.Distance(danach, ende) > 0.01f)
            verstoesse.Add($"{wer}: Flugbahn beginnt bei {start}, endet bei {ende} (danach {danach}), erwartet (100, 200) und (200, 200)");
        if (Vector2.Distance(mitte, new Vector2(150f, 200f - 22f)) > 0.01f)
            verstoesse.Add($"{wer}: auf halber Strecke bei {mitte}, erwartet (150, 178) - 22 px über der Linie");
        if (!(w0 < -0.5f && Math.Abs(wm) < 0.01f && we > 0.5f))
            verstoesse.Add($"{wer}: der Pfeil zeigt erst {w0:0.00}, oben {wm:0.00}, am Ende {we:0.00} - erwartet steigend, waagrecht, fallend");

        // Zweikampf: Bogenschütze gegen Miliz auf drei Kacheln
        var w = new Welt();
        var pfeile = (System.Collections.IList)w.Get("_arrows");
        var platz = w.FreieKachel(w.Dorfbewohner().First(), 4);
        var schuetze = NeueEinheit(w, UnitType.Archer, 0, platz);
        var gegner = NeueEinheit(w, UnitType.Militia, 1, platz);
        gegner.Position = schuetze.Position - new Vector2(3f * 32f, 0f);
        w.Call("AttackUnit", new List<Unit> { schuetze }, gegner);
        var unterwegs = new Dictionary<object, int>();
        var landungen = new List<int>();
        var treffer = new List<int>();
        int bild = 0, lp = gegner.Health, abseits = 0, losgelassen = 0;
        w.LaufeBis(() =>
        {
            bild++;
            foreach (var a in pfeile.Cast<object>().Where(a => !unterwegs.ContainsKey(a)).ToList())
            {
                unterwegs[a] = bild;
                losgelassen++;
                var von = (Vector2)Feldwert(a, "From");
                var nach = (Vector2)Feldwert(a, "To");
                // der Pfeil startet am Bogen (ArrowOrigin 9/-19, gut 21 px von den Füßen), landet auf der Brust
                if (Vector2.Distance(von, schuetze.Position) > 24f || Vector2.Distance(nach, gegner.Position) > 16f)
                    abseits++;
            }
            foreach (var a in unterwegs.Keys.Where(a => !pfeile.Contains(a)).ToList())
            {
                landungen.Add(bild);
                unterwegs.Remove(a);
            }
            if (gegner.Health < lp)
                treffer.Add(bild);
            lp = gegner.Health;
            return gegner.State == UnitState.Dead || !w.Map.Units.Contains(gegner) || treffer.Count >= 4;
        }, 40f);
        if (treffer.Count < 2)
            verstoesse.Add($"{wer}: Testaufbau - nur {treffer.Count} Treffer in 40 s");
        if (losgelassen < treffer.Count)
            verstoesse.Add($"{wer}: {treffer.Count} Treffer, aber nur {losgelassen} Pfeile");
        foreach (var t in treffer)
            if (!landungen.Any(l => Math.Abs(l - t) <= 1))
            {
                verstoesse.Add($"{wer}: Treffer in Bild {t} ohne Pfeil, der dort landet (Landungen {string.Join(", ", landungen)})");
                break;
            }
        if (abseits > 0)
            verstoesse.Add($"{wer}: {abseits} Pfeile nicht vom Schützen zum Gegner");

        // Ein Nahkämpfer schießt nicht
        var w2 = new Welt();
        var pfeile2 = (System.Collections.IList)w2.Get("_arrows");
        var platz2 = w2.FreieKachel(w2.Dorfbewohner().First(), 4);
        var miliz = NeueEinheit(w2, UnitType.Militia, 0, platz2);
        var opfer = NeueEinheit(w2, UnitType.Villager, 1, platz2);
        opfer.Position = miliz.Position - new Vector2(32f, 0f);
        w2.Call("AttackUnit", new List<Unit> { miliz }, opfer);
        int nahPfeile = 0;
        w2.LaufeBis(() => { nahPfeile = Math.Max(nahPfeile, pfeile2.Count); return opfer.Health < opfer.MaxHealth / 2; }, 20f);
        if (nahPfeile > 0)
            verstoesse.Add($"{wer}: eine Miliz hat {nahPfeile} Pfeile geschossen");

        // Befiederte Pfeile (A4, Nutzer 2026-10-20: „nach der Weiterentwicklung müssen sie ja etwas
        // anders aussehen“): nach der Forschung fliegt der längere, befiederte Pfeil - aber nur bei
        // dem Spieler, der sie erforscht hat
        var laenge = typ.GetMethod("ArrowLength", BindingFlags.NonPublic | BindingFlags.Static);
        if (laenge is null)
            verstoesse.Add($"{wer}: ArrowLength fehlt");
        else if (!((float)laenge.Invoke(null, new object[] { true }) > (float)laenge.Invoke(null, new object[] { false })))
            verstoesse.Add($"{wer}: der befiederte Pfeil ist nicht länger als der einfache");
        foreach (var (forscher, besitzer, soll) in new[] { (-1, 0, false), (0, 0, true), (1, 1, true), (1, 0, false), (0, 1, false) })
        {
            var wb = new Welt();
            if (forscher >= 0)
            {
                var spieler = (AgeOfEvolutions.Core.Data.Player)wb.Get(forscher == 0 ? "player1" : "player2");
                spieler.Techs.Begin(Tech.Fletching);
                spieler.Techs.Complete(Tech.Fletching);
            }
            var pfeileB = (System.Collections.IList)wb.Get("_arrows");
            var platzB = wb.FreieKachel(wb.Dorfbewohner().First(), 4);
            var schuetzeB = NeueEinheit(wb, UnitType.Archer, besitzer, platzB);
            var zielB = NeueEinheit(wb, UnitType.Militia, 1 - besitzer, platzB);
            zielB.Position = schuetzeB.Position - new Vector2(3f * 32f, 0f);
            wb.Call("AttackUnit", new List<Unit> { schuetzeB }, zielB);
            var befiedert = new List<bool>();
            var gesehenB = new HashSet<object>();
            wb.LaufeBis(() =>
            {
                foreach (var a in pfeileB.Cast<object>().Where(gesehenB.Add))
                    befiedert.Add((bool)Feldwert(a, "Fletched"));
                return befiedert.Count >= 2;
            }, 20f);
            string fall = forscher < 0 ? "ohne Forschung" : $"Spieler {forscher} hat „Befiederte Pfeile“";
            if (befiedert.Count == 0)
                verstoesse.Add($"{wer}: Testaufbau - {fall}, Schütze von Spieler {besitzer}: kein Pfeil in 20 s");
            else if (befiedert.Any(f => f != soll))
                verstoesse.Add($"{wer}: {fall}, Schütze von Spieler {besitzer}: Pfeile befiedert {string.Join(", ", befiedert)}, erwartet {soll}");
        }

        // Auf ein Gebäude: der Pfeil fliegt in seine Mitte und landet beim Treffer
        var w3 = new Welt();
        var pfeile3 = (System.Collections.IList)w3.Get("_arrows");
        var platz3 = w3.FreieKachel(w3.Dorfbewohner().First(), 6);
        var haus = w3.Map.AddBuilding((int)platz3.X, (int)platz3.Y, "Haus", 1, 2);
        var schuetze3 = NeueEinheit(w3, UnitType.Archer, 0, new Vector2(platz3.X - 3, platz3.Y + 1));
        w3.Call("AttackBuilding", new List<Unit> { schuetze3 }, haus);
        var mitteHaus = new Vector2((haus.X + 1f) * 32f, (haus.Y + 1f) * 32f - 32f * 0.4f);
        int gebaeudePfeile = 0, falschesZiel = 0, lpHaus = haus.Health;
        var gesehen = new HashSet<object>();
        w3.LaufeBis(() =>
        {
            foreach (var a in pfeile3.Cast<object>().Where(gesehen.Add))
            {
                gebaeudePfeile++;
                if (Vector2.Distance((Vector2)Feldwert(a, "To"), mitteHaus) > 1f)
                    falschesZiel++;
            }
            return gebaeudePfeile >= 2 && haus.Health < lpHaus;
        }, 30f);
        if (gebaeudePfeile == 0)
            verstoesse.Add($"{wer}: auf das Haus flog kein Pfeil ({schuetze3.State})");
        if (falschesZiel > 0)
            verstoesse.Add($"{wer}: {falschesZiel} Pfeile nicht auf die Mitte des Hauses");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Flugzeit und Bahn, {losgelassen} Pfeile im Zweikampf landen mit den {treffer.Count} Treffern, "
                              + $"Miliz ohne Pfeile, {gebaeudePfeile} Pfeile aufs Haus");
    }
}
