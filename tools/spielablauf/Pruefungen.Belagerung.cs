using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;

static partial class Pruefungen
{
    // Belagerungswaffen im Bild (F15, Nutzer 2026-11-08: „die Belagerungs Waffen werden noch nicht
    // Dargestellt im game“): Katapult und Tribok werfen Steine (Arrow.Stone 1 und 2) aus Becher und
    // Schlinge, die genau beim Treffer landen; das Wurfbild (SiegeAttackFrame) springt beim Loslassen
    // von 3 auf 4, der Rammbock zeigt beim Treffer Bild 5; die Trefferfläche ist so groß wie das Bild.
    //
    // VERTRAG: typ = typeof(RTSGameplayScreen); statische Methoden per typ.GetMethod(name,
    // BindingFlags.NonPublic | BindingFlags.Static) und .Invoke(null, ...), Instanzmethoden per w.Call.
    // wer = $"Karte {karte}, Belagerung"; vorher = verstoesse.Count.
    // 1. Werte: StoneOf(UnitType) gibt Ram 0, Catapult 1, Trebuchet 2, Archer 0. IsSiegeType(UnitType)
    //    ist true für Ram, Catapult, Trebuchet und false für Archer und Villager. StoneFlight(float)
    //    gibt für 0f 0.45f, für 200f 1.0f, für 1000f 1.3f (Toleranz 0.001). Jede Abweichung ein Verstoß
    //    mit Methode, Eingabe, Ist und Soll.
    // 2. Trefferfläche: w = new Welt(); platz = w.FreieKachel(w.Dorfbewohner().First(), 4). Für
    //    (UnitType.Ram, 44f), (UnitType.Catapult, 44f), (UnitType.Trebuchet, 72f): u = NeueEinheit(w,
    //    typ, 0, platz); r = (Rectangle)UnitWorldRect.Invoke(null, new object[] { u }). Verstoß, wenn
    //    |r.Width - breite| > 1 oder |r.Bottom - u.Position.Y| > 1 oder |r.Center.X - u.Position.X| > 1
    //    oder r.Height < 30. Dazu ein Archer an platz: Verstoß, wenn sein r.Width >= 30.
    // 3. Katapult auf ein Haus: w = new Welt(); pfeile = (System.Collections.IList)w.Get("_arrows");
    //    platz = w.FreieKachel(w.Dorfbewohner().First(), 6); haus = w.Map.AddBuilding((int)platz.X,
    //    (int)platz.Y, "Haus", 1, 2); kat = NeueEinheit(w, UnitType.Catapult, 0, new Vector2(platz.X - 4,
    //    platz.Y + 1)) - links vom Haus; ist dort kein Platz (platz.X - abstand < 1, das Haus steht am
    //    linken Kartenrand), rechts davon: new Vector2(platz.X + 1 + abstand, platz.Y + 1) (abstand 4
    //    beim Katapult, 6 beim Tribok, 1 beim Rammbock); w.Call("AttackBuilding", new List<Unit> { kat }, haus); mitte = new Vector2(
    //    (haus.X + 1f) * 32f, (haus.Y + 1f) * 32f - 32f * 0.4f). w.LaufeBis(..., 40f), Abbruch bei 3
    //    Treffern; je Aufruf (Zähler tick, int voriges = -1):
    //    - bild = (int)w.Call("SiegeAttackFrame", kat); ist (bool)w.Call("IsStriking", kat), kommt bild
    //      in das HashSet<int> gesehen;
    //    - jeder neue Eintrag a in pfeile (HashSet<object> bekannt): (int)Feldwert(a, "Stone") muss 1
    //      sein; von = (Vector2)Feldwert(a, "From") mit von.Y <= kat.Position.Y - 30 und
    //      |von.X - kat.Position.X| <= 30; (Vector2)Feldwert(a, "To") höchstens 1 px von mitte; bild == 4
    //      und voriges == 3. Jede verletzte Bedingung ein Verstoß, je Bedingung höchstens einer;
    //    - jeder bekannte Eintrag, der nicht mehr in pfeile steht: tick in landungen (und aus der
    //      Beobachtung nehmen); sinkt haus.Health gegenüber dem vorigen Aufruf: tick in treffer;
    //    - am Ende des Aufrufs voriges = bild.
    //    Danach: weniger als 2 Treffer → Verstoß „Testaufbau“; jeder Treffer braucht eine Landung mit
    //    |Landung - Treffer| <= 1, sonst ein Verstoß; fehlt in gesehen eines der Bilder 0 bis 7: ein
    //    Verstoß mit den fehlenden.
    // 4. Tribok auf ein Haus: wie 3, eigene Welt, UnitType.Trebuchet an new Vector2(platz.X - 6,
    //    platz.Y + 1), Abbruch beim ersten Treffer (er reißt das Haus mit einem Wurf ein). Jeder Stein
    //    mit Stone == 2 und von.Y <= tri.Position.Y - 40, sonst ein Verstoß. Kein Stein → Verstoß;
    //    kein Treffer → „Testaufbau“ (EIN Treffer genügt). Jeder Treffer braucht eine Landung wie in 3.
    //    Wurfbild 4/3 und die Bilder 0 bis 7 prüft der Tribok NICHT.
    // 5. Rammbock auf ein Haus: wie 3, eigene Welt, UnitType.Ram an new Vector2(platz.X - 1, platz.Y + 1),
    //    Abbruch bei 3 Treffern. Je Aufruf bild = SiegeAttackFrame(ram), bei IsStriking in gesehen;
    //    sinkt haus.Health in diesem Aufruf, muss bild 5 sein (sonst ein Verstoß, höchstens einer);
    //    pfeile.Count muss immer 0 sein (sonst ein Verstoß). Weniger als 2 Treffer → „Testaufbau“;
    //    fehlt in gesehen eines der Bilder 0 bis 7: ein Verstoß. Der Rammbock wirft nichts - die
    //    Prüfung „jeder Treffer braucht eine Landung“ aus 3 gilt für ihn NICHT.
    // 6. Ist verstoesse.Count == vorher: Console.WriteLine($"  ok  {wer}: ...") mit Zahl der Steine und
    //    Treffer je Gerät.
    internal static void Belagerung(int karte, List<string> verstoesse)
    {
        var wer = $"Karte {karte}, Belagerung";
        var vorher = verstoesse.Count;
        var typ = typeof(RTSGameplayScreen);
        var bf = BindingFlags.NonPublic | BindingFlags.Static;
        var stoneOf = typ.GetMethod("StoneOf", bf);
        var isSiege = typ.GetMethod("IsSiegeType", bf);
        var stoneFlight = typ.GetMethod("StoneFlight", bf);
        var unitWorldRect = typ.GetMethod("UnitWorldRect", bf);

        // 1. Werte
        var steinSoll = new (UnitType t, int s)[]
        {
            (UnitType.Ram, 0), (UnitType.Catapult, 1), (UnitType.Trebuchet, 2), (UnitType.Archer, 0)
        };
        foreach (var (t, s) in steinSoll)
        {
            var ist = (int)stoneOf.Invoke(null, new object[] { t });
            if (ist != s)
                verstoesse.Add($"{wer}: StoneOf({t}) = {ist}, soll {s}");
        }
        var siegeSoll = new (UnitType t, bool s)[]
        {
            (UnitType.Ram, true), (UnitType.Catapult, true), (UnitType.Trebuchet, true),
            (UnitType.Archer, false), (UnitType.Villager, false)
        };
        foreach (var (t, s) in siegeSoll)
        {
            var ist = (bool)isSiege.Invoke(null, new object[] { t });
            if (ist != s)
                verstoesse.Add($"{wer}: IsSiegeType({t}) = {ist}, soll {s}");
        }
        var flightSoll = new (float e, float s)[] { (0f, 0.45f), (200f, 1.0f), (1000f, 1.3f) };
        foreach (var (e, s) in flightSoll)
        {
            var ist = (float)stoneFlight.Invoke(null, new object[] { e });
            if (Math.Abs(ist - s) > 0.001f)
                verstoesse.Add($"{wer}: StoneFlight({e}) = {ist}, soll {s}");
        }

        // 2. Trefferfläche
        {
            var w = new Welt();
            var platz = w.FreieKachel(w.Dorfbewohner().First(), 4);
            var flaechen = new (UnitType t, float breite)[]
            {
                (UnitType.Ram, 44f), (UnitType.Catapult, 44f), (UnitType.Trebuchet, 72f)
            };
            foreach (var (t, breite) in flaechen)
            {
                var u = NeueEinheit(w, t, 0, platz);
                var r = (Rectangle)unitWorldRect.Invoke(null, new object[] { u });
                if (Math.Abs(r.Width - breite) > 1)
                    verstoesse.Add($"{wer}: Trefferfläche {t}: Breite {r.Width}, soll {breite}");
                if (Math.Abs(r.Bottom - u.Position.Y) > 1)
                    verstoesse.Add($"{wer}: Trefferfläche {t}: Bottom {r.Bottom}, soll {u.Position.Y}");
                if (Math.Abs(r.Center.X - u.Position.X) > 1)
                    verstoesse.Add($"{wer}: Trefferfläche {t}: Center.X {r.Center.X}, soll {u.Position.X}");
                if (r.Height < 30)
                    verstoesse.Add($"{wer}: Trefferfläche {t}: Höhe {r.Height} < 30");
            }
            var archer = NeueEinheit(w, UnitType.Archer, 0, platz);
            var ra = (Rectangle)unitWorldRect.Invoke(null, new object[] { archer });
            if (ra.Width >= 30)
                verstoesse.Add($"{wer}: Trefferfläche Archer: Breite {ra.Width} >= 30");
        }

        // 3-5. Geräte auf ein Haus
        (int Steine, int Treffer) AufsHaus(UnitType geraet, float abstand, int stein, float hoehe, int bisTreffer)
        {
            var w = new Welt();
            var pfeile = (System.Collections.IList)w.Get("_arrows");
            var platz = w.FreieKachel(w.Dorfbewohner().First(), 6);
            var haus = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 1, 2);
            var xGer = platz.X - abstand < 1f ? platz.X + 1 + abstand : platz.X - abstand;
            var u = NeueEinheit(w, geraet, 0, new Vector2(xGer, platz.Y + 1));
            w.Call("AttackBuilding", new List<Unit> { u }, haus);
            var mitte = new Vector2((haus.X + 1f) * 32f, (haus.Y + 1f) * 32f - 32f * 0.4f);
            var gesehen = new HashSet<int>();
            var bekannt = new HashSet<object>();
            var unterwegs = new List<object>();
            var landungen = new List<int>();
            var treffer = new List<int>();
            var steine = 0;
            var steinFehler = false;
            var loslassFehler = false;
            var ramFehler = false;
            var pfeileFehler = false;
            var tick = 0;
            var voriges = -1;
            var lp = haus.Health;
            w.LaufeBis(() =>
            {
                tick++;
                var bild = (int)w.Call("SiegeAttackFrame", u);
                if ((bool)w.Call("IsStriking", u))
                    gesehen.Add(bild);
                foreach (var a in pfeile.Cast<object>().Where(bekannt.Add))
                {
                    unterwegs.Add(a);
                    steine++;
                    if (stein > 0)
                    {
                        var s = (int)Feldwert(a, "Stone");
                        if (s != stein)
                        {
                            if (!steinFehler)
                            {
                                steinFehler = true;
                                verstoesse.Add($"{wer}: {geraet}: Stein {s}, soll {stein}");
                            }
                        }
                        var von = (Vector2)Feldwert(a, "From");
                        if (von.Y > u.Position.Y - hoehe || Math.Abs(von.X - u.Position.X) > 30)
                        {
                            if (!steinFehler)
                            {
                                steinFehler = true;
                                verstoesse.Add($"{wer}: {geraet}: Start {von}, soll Y <= {u.Position.Y - hoehe} und |X-Diff| <= 30");
                            }
                        }
                        var zu = (Vector2)Feldwert(a, "To");
                        if (Math.Abs(zu.X - mitte.X) > 1f || Math.Abs(zu.Y - mitte.Y) > 1f)
                        {
                            if (!steinFehler)
                            {
                                steinFehler = true;
                                verstoesse.Add($"{wer}: {geraet}: Ziel {zu}, soll {mitte}");
                            }
                        }
                        if (geraet == UnitType.Catapult && (bild != 4 || voriges != 3))
                        {
                            if (!loslassFehler)
                            {
                                loslassFehler = true;
                                verstoesse.Add($"{wer}: Katapult: Bild {bild} (voriges {voriges}) beim Loslassen, soll 4 nach 3");
                            }
                        }
                    }
                }
                foreach (var a in unterwegs.ToList())
                {
                    if (!pfeile.Contains(a))
                    {
                        unterwegs.Remove(a);
                        landungen.Add(tick);
                    }
                }
                if (haus.Health < lp)
                {
                    treffer.Add(tick);
                    if (stein == 0 && bild != 5)
                    {
                        if (!ramFehler)
                        {
                            ramFehler = true;
                            verstoesse.Add($"{wer}: Rammbock: Bild {bild} beim Treffer, soll 5");
                        }
                    }
                    lp = haus.Health;
                }
                if (stein == 0 && pfeile.Count != 0)
                {
                    if (!pfeileFehler)
                    {
                        pfeileFehler = true;
                        verstoesse.Add($"{wer}: Rammbock: {pfeile.Count} Steine, soll 0");
                    }
                }
                voriges = bild;
                return treffer.Count >= bisTreffer;
            }, 40f);
            var minTreffer = geraet == UnitType.Trebuchet ? 1 : 2;
            if (treffer.Count < minTreffer)
                verstoesse.Add($"{wer}: {geraet}: Testaufbau, nur {treffer.Count} Treffer");
            if (stein > 0)
            {
                foreach (var t in treffer)
                {
                    if (!landungen.Any(l => Math.Abs(l - t) <= 1))
                    {
                        verstoesse.Add($"{wer}: {geraet}: Treffer bei Tick {t} ohne Landung (Landungen: {string.Join(", ", landungen)})");
                        break;
                    }
                }
            }
            if (geraet == UnitType.Catapult || geraet == UnitType.Ram)
            {
                var fehlend = new List<int>();
                for (var i = 0; i <= 7; i++)
                    if (!gesehen.Contains(i))
                        fehlend.Add(i);
                if (fehlend.Count > 0)
                    verstoesse.Add($"{wer}: {geraet}: fehlende Bilder {string.Join(", ", fehlend)}");
            }
            return (steine, treffer.Count);
        }

        var kat = AufsHaus(UnitType.Catapult, 4f, 1, 30f, 3);
        var tri = AufsHaus(UnitType.Trebuchet, 6f, 2, 40f, 1);
        var ram = AufsHaus(UnitType.Ram, 1f, 0, 0f, 3);
        if (tri.Steine == 0)
            verstoesse.Add($"{wer}: Tribok: kein Stein geworfen");
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Katapult {kat.Steine} Steine / {kat.Treffer} Treffer, Tribok {tri.Steine} Steine / {tri.Treffer} Treffer, Rammbock {ram.Steine} Steine / {ram.Treffer} Treffer");
    }
}
