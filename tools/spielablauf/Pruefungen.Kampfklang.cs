using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;

static partial class Pruefungen
{
    // Kampfklang: jeder Treffer klingt - der Bogen beim Schützen, Hieb (treffer) und Klinge
    // (schwert, zwei bewaffnete Nahkämpfer) beim Getroffenen, der Schlag an der Wand (gebaeude)
    // beim Angreifer; wer stirbt, fällt hörbar (tod), ein zerstörtes Gebäude stürzt ein (einsturz).
    internal static void Kampfklang(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Kampfklang";
        int vorher = verstoesse.Count;

        // Welches Geräusch ein Treffer macht (UnitHitSound)
        {
            var w0 = new Welt();
            var p = w0.FreieKachel(w0.Dorfbewohner().First(), 4);
            Unit Neu0(UnitType typ, int besitzer) => w0.Map.AddUnit(typ, (int)p.X, (int)p.Y, besitzer);
            var miliz = Neu0(UnitType.Militia, 0);
            var gegner = Neu0(UnitType.Militia, 1);
            var schuetze = Neu0(UnitType.Archer, 0);
            var gegnerSchuetze = Neu0(UnitType.Archer, 1);
            var dorf = Neu0(UnitType.Villager, 1);
            var spaeher = Neu0(UnitType.Scout, 1);
            void ErwarteHieb(string fall, Unit a, Unit z, string soll)
            {
                var ist = (string)Statisch("UnitHitSound", a, z);
                if (ist != soll)
                    verstoesse.Add($"{wer}: {fall} klingt nach {ist ?? "nichts"}, erwartet {soll}");
            }
            ErwarteHieb("Miliz gegen Dorfbewohner", miliz, dorf, "treffer");
            ErwarteHieb("Dorfbewohner gegen Miliz", dorf, miliz, "treffer");
            ErwarteHieb("Miliz gegen Miliz", miliz, gegner, "schwert");
            ErwarteHieb("Miliz gegen Späher", miliz, spaeher, "schwert");
            ErwarteHieb("Miliz gegen Bogenschütze", miliz, gegnerSchuetze, "treffer");
            ErwarteHieb("Bogenschütze gegen Miliz", schuetze, gegner, "bogen");
            ErwarteHieb("Bogenschütze gegen Dorfbewohner", schuetze, dorf, "bogen");
        }

        // Ein Zweikampf bis zum Tod von opfer: jeder Treffer - Lebenspunkte sinken - klingt genau
        // einmal nach erwartet, beim Getroffenen (beim Bogen: beim Schützen); opfer fällt einmal
        // hörbar, an seinem Sterbeort. Andere Geräusche als erwartet und tod darf es nicht geben.
        void Zweikampf(string fall, UnitType angreiferTyp, UnitType opferTyp, float abstand, string erwartet)
        {
            var w = new Welt();
            // Ohne Sicht von Spieler 1: mit ihr flöhe sein Dorfbewohner (B1), und die gleich schnelle Miliz holte
            // ihn nie ein - hier geht es nur um die Klänge eines Zweikampfs bis zum Tod
            w.SichtSpieler1 = false;
            var log = new List<(string Name, Vector2 Position)>();
            w.Set("SoundLog", log);
            var platz = w.FreieKachel(w.Dorfbewohner().First(), 4);
            var angreifer = NeueEinheit(w, angreiferTyp, 0, platz);
            var opfer = NeueEinheit(w, opferTyp, 1, platz);
            opfer.Position = angreifer.Position - new Vector2(abstand, 0);
            w.Call("AttackUnit", new List<Unit> { angreifer }, opfer);

            int treffer = 0, gesehen = 0, abseits = 0;
            int lpA = angreifer.Health, lpO = opfer.Health;
            var sterbeort = opfer.Position;
            w.LaufeBis(() =>
            {
                bool aGetroffen = angreifer.Health < lpA, oGetroffen = opfer.Health < lpO;
                treffer += (aGetroffen ? 1 : 0) + (oGetroffen ? 1 : 0);
                foreach (var e in log.Skip(gesehen).Where(e => e.Name != "tod"))
                {
                    // Der Bogen erklingt beim Schützen, Hieb und Klinge beim Getroffenen
                    bool passt = e.Name == "bogen"
                        ? Vector2.Distance(e.Position, angreifer.Position) < 2f
                        : (aGetroffen && Vector2.Distance(e.Position, angreifer.Position) < 2f)
                          || (oGetroffen && Vector2.Distance(e.Position, opfer.Position) < 2f);
                    if (!passt)
                        abseits++;
                }
                gesehen = log.Count;
                lpA = angreifer.Health;
                lpO = opfer.Health;
                if (w.Map.Units.Contains(opfer))
                    sterbeort = opfer.Position;
                return !w.Map.Units.Contains(opfer) || !w.Map.Units.Contains(angreifer);
            }, 90f);

            if (w.Map.Units.Contains(opfer) && w.Map.Units.Contains(angreifer))
            {
                verstoesse.Add($"{wer}, {fall}: Testaufbau - nach 90 s ist keiner gefallen ({angreifer.State}, LP {opfer.Health}/{opfer.MaxHealth})");
                return;
            }
            int gehoert = log.Count(e => e.Name != "tod");
            if (treffer == 0)
                verstoesse.Add($"{wer}, {fall}: Testaufbau - kein Treffer beobachtet");
            if (gehoert != treffer)
                verstoesse.Add($"{wer}, {fall}: {treffer} Treffer, aber {gehoert} Treffergeräusche");
            var fremd = log.Select(e => e.Name).Where(n => n != "tod" && n != erwartet && !(erwartet == "bogen" && n == "treffer")).Distinct().ToList();
            if (fremd.Count > 0)
                verstoesse.Add($"{wer}, {fall}: zu hören ist {string.Join(", ", fremd)}, erwartet {erwartet}");
            if (log.Count(e => e.Name == erwartet) == 0)
                verstoesse.Add($"{wer}, {fall}: kein einziges Mal {erwartet} zu hören");
            if (abseits > 0)
                verstoesse.Add($"{wer}, {fall}: {abseits} Treffergeräusche nicht am richtigen Ort (Bogen beim Schützen, Hiebe beim Getroffenen)");
            var tod = log.Where(e => e.Name == "tod").ToList();
            if (tod.Count != 1)
                verstoesse.Add($"{wer}, {fall}: einer fällt - {tod.Count}-mal tod zu hören, erwartet einmal");
            else if (!w.Map.Units.Contains(opfer) && Vector2.Distance(tod[0].Position, sterbeort) > 2f)
                verstoesse.Add($"{wer}, {fall}: tod erklingt {Vector2.Distance(tod[0].Position, sterbeort):0} px vom Sterbeort");
        }
        Zweikampf("Miliz gegen Dorfbewohner", UnitType.Militia, UnitType.Villager, 20f, "treffer");
        Zweikampf("Miliz gegen Miliz", UnitType.Militia, UnitType.Militia, 20f, "schwert");
        // Der Dorfbewohner wehrt sich und schlägt den Schützen: dort klingt es nach treffer
        Zweikampf("Bogenschütze gegen Dorfbewohner", UnitType.Archer, UnitType.Villager, 3f * 32f, "bogen");

        // Ein Gebäude: der Schlag an der Wand beim Angreifer, beim Bogenschützen der Bogen; das
        // letzte stürzt hörbar ein, in der Mitte seiner Grundfläche
        void Wand(string fall, UnitType typ, bool bisZumEinsturz)
        {
            var w = new Welt();
            var log = new List<(string Name, Vector2 Position)>();
            w.Set("SoundLog", log);
            int T = w.Map.TileSize;
            var dorf0 = w.Dorfbewohner().First();
            var platz = w.Bauplatz(BuildingType.House, dorf0, 6);
            var haus = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 1, 2);
            var mitte = new Vector2((haus.X + haus.Width / 2f) * T, (haus.Y + haus.Height / 2f) * T);
            var angreifer = NeueEinheit(w, typ, 0, w.FreieKachel(dorf0, 2));
            if (bisZumEinsturz)
                haus.Health = Math.Min(haus.Health, 12);
            w.Call("AttackBuilding", new List<Unit> { angreifer }, haus);
            string erwartet = typ == UnitType.Archer ? "bogen" : "gebaeude";

            int schlaege = 0, gesehen = 0, abseits = 0, lp = haus.Health;
            float dauer = w.LaufeBis(() =>
            {
                if (haus.Health < lp)
                    schlaege++;
                foreach (var e in log.Skip(gesehen).Where(e => e.Name != "einsturz"))
                    if (Vector2.Distance(e.Position, angreifer.Position) > 2f)
                        abseits++;
                gesehen = log.Count;
                lp = haus.Health;
                return bisZumEinsturz ? !w.Map.Buildings.Contains(haus) : schlaege >= 3;
            }, 120f);

            if (schlaege == 0 || (bisZumEinsturz && w.Map.Buildings.Contains(haus)))
            {
                verstoesse.Add($"{wer}, {fall}: Testaufbau - nach {dauer:0} s {schlaege} Schläge, Haus {(w.Map.Buildings.Contains(haus) ? "steht" : "fiel")} ({angreifer.State})");
                return;
            }
            int gehoert = log.Count(e => e.Name == erwartet);
            if (gehoert != schlaege)
                verstoesse.Add($"{wer}, {fall}: {schlaege} Schläge ans Haus, aber {gehoert}-mal {erwartet}");
            var fremd = log.Select(e => e.Name).Where(n => n != erwartet && n != "einsturz").Distinct().ToList();
            if (fremd.Count > 0)
                verstoesse.Add($"{wer}, {fall}: zu hören ist {string.Join(", ", fremd)}, erwartet {erwartet}");
            if (abseits > 0)
                verstoesse.Add($"{wer}, {fall}: {abseits} Schläge erklingen nicht beim Angreifer");
            var einsturz = log.Where(e => e.Name == "einsturz").ToList();
            if (!bisZumEinsturz && einsturz.Count > 0)
                verstoesse.Add($"{wer}, {fall}: das Haus steht noch - trotzdem einsturz zu hören");
            if (bisZumEinsturz && einsturz.Count != 1)
                verstoesse.Add($"{wer}, {fall}: das Haus fällt - {einsturz.Count}-mal einsturz zu hören, erwartet einmal");
            else if (bisZumEinsturz && Vector2.Distance(einsturz[0].Position, mitte) > 2f)
                verstoesse.Add($"{wer}, {fall}: einsturz erklingt {Vector2.Distance(einsturz[0].Position, mitte):0} px von der Mitte des Hauses");
        }
        Wand("Miliz gegen Haus", UnitType.Militia, true);
        Wand("Bogenschütze gegen Haus", UnitType.Archer, false);

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Hieb, Klinge und Bogen je Treffer am richtigen Ort, Schlag an der Wand, je ein tod und einsturz");
    }
}
