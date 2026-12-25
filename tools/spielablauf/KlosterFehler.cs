using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Die Fehler aus dem Code-Review der F16-Commits (2026-12-20), je Fehler eine Gruppe:
/// bekehren_weg (der Platz 8 Kacheln vor dem Ziel ist versperrt - der Mönch geht trotzdem hin; ebenso der Platz
/// zwei Kacheln vor einem Verwundeten beim Heilen), traeger_weg
/// (der nächste Platz am Kloster ist eingeschlossen - der Träger nimmt einen anderen, sonst ein anderes
/// Kloster), reliquie_fall (eine Reliquie fällt nie auf ein Landstück, das niemand erreicht),
/// flucht_bekehrt (vor einem Bekehrten, der jetzt dazugehört, flieht niemand mehr).
/// Alles auf dem leeren Feld (KlosterFeld), Hindernisse setzt jeder Ablauf selbst.
/// </summary>
static class KlosterFehler
{
    static void Lauf(string wer, List<string> verstoesse, string gut, params Action<string, List<string>>[] teile)
    {
        int vorher = verstoesse.Count;
        TileMap.TestNoFog = true;
        try
        {
            foreach (var teil in teile)
                teil(wer, verstoesse);
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {gut}");
    }

    public static void BekehrenWeg(int karte, List<string> verstoesse)
        => Lauf($"Karte {karte}, Bekehrungsweg", verstoesse, "versperrter Platz, breites Hindernis, Verfolgung, kein Weg, auch beim Heilen",
                VersperrterPlatz, Verfolgung, KeinWeg, HeilenVersperrt);

    public static void TraegerWeg(int karte, List<string> verstoesse)
        => Lauf($"Karte {karte}, Trägerweg", verstoesse, "anderer Platz, anderes Kloster, wartet und geht dann",
                EingeschlossenerPlatz, ZweitesKloster, WartetAufWeg);

    public static void ReliquieFall(int karte, List<string> verstoesse)
        => Lauf($"Karte {karte}, Reliquienfall", verstoesse, "nicht auf der Mini-Insel, sonst gleich nebenan",
                MiniInsel, GleichNebenan, NurMiniInsel);

    public static void FluchtBekehrt(int karte, List<string> verstoesse)
        => Lauf($"Karte {karte}, Flucht vor Bekehrten", verstoesse, "Arbeit geht weiter, vor Feinden flieht er weiter",
                BekehrterAngreifer);

    // --- Hindernisse ----------------------------------------------------------------------

    static void Sperren(KlosterFeld f, IEnumerable<(int dx, int dy)> kacheln)
    {
        foreach (var (dx, dy) in kacheln)
        {
            var t = f.Map.GetTile(f.MX + dx, f.MY + dy);
            t.Walkable = false;
            t.Buildable = false;
        }
        f.Map.InvalidateNavigation();
    }

    static void Oeffnen(KlosterFeld f, IEnumerable<(int dx, int dy)> kacheln)
    {
        foreach (var (dx, dy) in kacheln)
        {
            var t = f.Map.GetTile(f.MX + dx, f.MY + dy);
            t.Walkable = true;
            t.Buildable = true;
        }
        f.Map.InvalidateNavigation();
    }

    static IEnumerable<(int, int)> Feld(int x0, int y0, int x1, int y1)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                yield return (x, y);
    }

    // Der Rand des Rechtecks, eine Kachel breit
    static IEnumerable<(int, int)> Ring(int x0, int y0, int x1, int y1)
        => Feld(x0, y0, x1, y1).Where(k => k.Item1 == x0 || k.Item1 == x1 || k.Item2 == y0 || k.Item2 == y1);

    static string Lage(Unit m) => $"Zustand {m.State}, bekehrt {m.ConvertTarget?.Type.ToString() ?? "-"}, "
                                  + $"trägt {(m.Relic != null ? "ja" : "nein")}, Weg {m.Path.Count}";

    static string Lage(Relic r) => r.Home != null ? $"im Kloster bei ({r.Home.X},{r.Home.Y})"
        : r.Carrier != null ? "getragen" : $"am Boden ({r.X},{r.Y})";

    // --- bekehren_weg ---------------------------------------------------------------------

    static void VersperrterPlatz(string wer, List<string> verstoesse)
    {
        // Ein Baum genau auf dem Platz 8 Kacheln vor dem Ziel, dann ein Block, der auch die nächsten
        // Versuche näher am Ziel versperrt
        foreach (var (name, sperre) in new[]
                 {
                     ("ein Baum", Feld(7, 0, 7, 0)),
                     ("ein breiter Block", Feld(6, -2, 13, 2)),
                 })
        {
            var f = new KlosterFeld();
            var moench = f.Neu(UnitType.Monk, 0, 0, 0);
            var ziel = f.Neu(UnitType.Villager, 1, 15, 0);
            Sperren(f, sperre);
            f.W.Waehle(new List<Unit> { moench });
            f.Klick(ziel);
            if (moench.ConvertTarget != ziel || moench.State != UnitState.Moving)
            {
                verstoesse.Add($"{wer}: {name} 8 Kacheln vor dem Ziel - der Mönch bleibt stehen ({Lage(moench)})");
                continue;
            }
            f.W.LaufeBis(() => ziel.OwnerId == 0, 60f);
            if (ziel.OwnerId != 0)
                verstoesse.Add($"{wer}: {name} vor dem Ziel - nach 60 s nicht bekehrt ({Lage(moench)}, Abstand {f.Kacheln(moench, ziel):0.0})");
        }
    }

    static void HeilenVersperrt(string wer, List<string> verstoesse)
    {
        // Der Standplatz zwei Kacheln vor dem Verwundeten ist versperrt: einmal beim Befehl, einmal beim Nachlaufen
        foreach (bool nachlaufen in new[] { false, true })
        {
            string wann = nachlaufen ? "beim Nachlaufen" : "beim Befehl";
            var f = new KlosterFeld();
            var moench = f.Neu(UnitType.Monk, 0, 0, 0);
            var patient = f.Neu(UnitType.Militia, 0, nachlaufen ? 2 : 12, 0);
            patient.Health = 5;
            Sperren(f, Feld(10, -1, 10, 1));
            int geschickt = (int)f.W.Call("HealUnit", new List<Unit> { moench }, patient);
            if (geschickt != 1)
            {
                verstoesse.Add($"{wer}: Heilen {wann} - der Mönch nimmt den Auftrag nicht an ({Lage(moench)})");
                continue;
            }
            if (nachlaufen)
            {
                patient.Position = f.Mitte(f.MX + 12, f.MY);
                f.Warte(0.1f);
                if (moench.HealTarget != patient)
                    verstoesse.Add($"{wer}: Heilen {wann} - der Mönch gibt auf ({Lage(moench)})");
            }
            int vorher = patient.Health;
            f.W.LaufeBis(() => patient.Health > vorher, 40f);
            if (patient.Health <= vorher)
                verstoesse.Add($"{wer}: Heilen {wann} - nach 40 s nicht geheilt ({Lage(moench)}, Abstand {f.Kacheln(moench, patient):0.0})");
        }
    }

    static void Verfolgung(string wer, List<string> verstoesse)
    {
        // Das Ziel läuft weg, während der Mönch bekehrt; der neue Platz ist versperrt
        var f = new KlosterFeld();
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        var ziel = f.Neu(UnitType.Villager, 1, 8, 0);
        Sperren(f, Feld(5, -2, 9, -1).Concat(Feld(5, 1, 9, 2)).Concat(Feld(4, -1, 4, 1)));
        f.W.Waehle(new List<Unit> { moench });
        f.Klick(ziel);
        moench.ConvertNeed = 30f;   // er ist noch nicht fertig, wenn das Ziel geht
        f.W.LaufeBis(() => moench.State == UnitState.Converting, 10f);
        // Es steht plötzlich weiter weg: der Platz 8 Kacheln davor ist Kachel 4 - versperrt
        ziel.Position = f.Mitte(f.MX + 12, f.MY);
        f.W.LaufeBis(() => moench.State != UnitState.Converting, 2f);
        if (moench.ConvertTarget != ziel || moench.State != UnitState.Moving)
        {
            verstoesse.Add($"{wer}: das Ziel läuft weg, der Platz davor ist versperrt - der Mönch gibt auf ({Lage(moench)})");
            return;
        }
        f.W.LaufeBis(() => ziel.OwnerId == 0, 90f);
        if (ziel.OwnerId != 0)
            verstoesse.Add($"{wer}: das weggelaufene Ziel ist nach 90 s nicht bekehrt ({Lage(moench)})");
    }

    static void KeinWeg(string wer, List<string> verstoesse)
    {
        // Ganz eingeschlossen, auch die Reichweite von außen genügt nicht: kein Auftrag, kein Absturz
        var f = new KlosterFeld();
        var moench = f.Neu(UnitType.Monk, 0, -6, 0);
        var ziel = f.Neu(UnitType.Villager, 1, 12, 0);
        Sperren(f, Ring(1, -11, 23, 11));
        f.W.Waehle(new List<Unit> { moench });
        f.Klick(ziel);
        if (moench.ConvertTarget != null || moench.State != UnitState.Idle)
            verstoesse.Add($"{wer}: ohne jeden Weg zum Ziel nimmt der Mönch den Auftrag an ({Lage(moench)})");
    }

    // --- traeger_weg ----------------------------------------------------------------------

    static Relic InDieHand(KlosterFeld f, Unit moench)
    {
        var r = f.Reliquie(0, 0);
        r.Carrier = moench;
        moench.Relic = r;
        return r;
    }

    static void EingeschlossenerPlatz(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        var kloster = f.Kloster(0, 10, -1);
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        // Die Kachel (9, 0) am Kloster ist frei, aber ringsum zu; alle anderen Plätze sind erreichbar
        Sperren(f, new[] { (8, -1), (8, 0), (8, 1), (9, -1), (9, 1) });
        var r = InDieHand(f, moench);
        f.W.LaufeBis(() => r.Home != null, 60f);
        if (r.Home != kloster)
            verstoesse.Add($"{wer}: der nächste Platz am Kloster ist eingeschlossen - der Träger kommt nicht an ({Lage(moench)}, {Lage(r)})");
        else if (moench.Relic != null || r.Carrier != null)
            verstoesse.Add($"{wer}: im Kloster, aber der Mönch trägt sie noch ({Lage(moench)})");
    }

    static void ZweitesKloster(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        var nah = f.Kloster(0, 8, -1);
        var fern = f.Kloster(0, -18, -1);
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        Sperren(f, Ring(nah.X - f.MX - 2, nah.Y - f.MY - 2, nah.X - f.MX + nah.Width + 1, nah.Y - f.MY + nah.Height + 1));
        var r = InDieHand(f, moench);
        f.W.LaufeBis(() => r.Home != null, 60f);
        if (r.Home != fern)
            verstoesse.Add($"{wer}: das nähere Kloster ist ganz eingeschlossen - die Reliquie kommt nicht ins andere ({Lage(moench)}, {Lage(r)})");
    }

    static void WartetAufWeg(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        var kloster = f.Kloster(0, 8, -1);
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        var zaun = Ring(kloster.X - f.MX - 2, kloster.Y - f.MY - 2, kloster.X - f.MX + kloster.Width + 1,
                        kloster.Y - f.MY + kloster.Height + 1).ToList();
        Sperren(f, zaun);
        var r = InDieHand(f, moench);
        f.Warte(5f);
        if (moench.Relic != r || r.Home != null || moench.State != UnitState.Idle)
            verstoesse.Add($"{wer}: ohne Weg zum Kloster wartet der Träger nicht ({Lage(moench)}, {Lage(r)})");
        Oeffnen(f, zaun);
        f.W.LaufeBis(() => r.Home != null, 40f);
        if (r.Home != kloster)
            verstoesse.Add($"{wer}: der Weg ist wieder frei, der Träger geht nicht heim ({Lage(moench)}, {Lage(r)})");
    }

    // --- reliquie_fall --------------------------------------------------------------------

    // Wasser über das Rechteck, ausgenommen das Inselchen
    static void Meer(KlosterFeld f, int halb, IEnumerable<(int, int)> insel)
    {
        var land = insel.ToHashSet();
        foreach (var (dx, dy) in Feld(-halb, -halb, halb, halb))
        {
            if (land.Contains((dx, dy)))
                continue;
            var t = f.Map.GetTile(f.MX + dx, f.MY + dy);
            t.Type = TileType.Water;
            t.Walkable = false;
            t.Buildable = false;
        }
        f.Map.InvalidateRegions();
        f.Map.InvalidateNavigation();
    }

    static void MiniInsel(string wer, List<string> verstoesse)
    {
        // Ein Schiff sinkt neben einer Insel von vier Kacheln, das nächste richtige Ufer ist weiter weg
        var f = new KlosterFeld();
        Meer(f, 12, Feld(0, 0, 1, 1));
        var r = new Relic { X = f.MX, Y = f.MY };
        f.Map.Relics.Add(r);
        var traeger = new Unit[] { null };
        f.Map.DropRelic(r, f.Mitte(f.MX + 4, f.MY));
        int land = f.Map.WalkReach(new Point(r.X, r.Y), int.MaxValue).Count;
        if (!f.Map.IsWalkable(r.X, r.Y) || land < TileMap.RELIC_MIN_LAND)
            verstoesse.Add($"{wer}: die Reliquie liegt auf einem Landstück von {land} Kacheln ({Lage(r)}) - dort holt sie niemand");
        else if (Math.Max(Math.Abs(r.X - f.MX - 4), Math.Abs(r.Y - f.MY)) > 13)
            verstoesse.Add($"{wer}: die Reliquie liegt nicht am nächsten Ufer ({Lage(r)})");

        // Wer selbst auf der Insel stand, kam dort auch hin: sie bleibt an Ort und Stelle liegen
        var g = new KlosterFeld();
        Meer(g, 12, Feld(0, 0, 1, 1));
        var moench = g.Neu(UnitType.Monk, 0, 1, 0);
        var r2 = InDieHand(g, moench);
        g.W.Call("DestroyUnit", moench);
        if (!r2.OnGround || r2.X != g.MX + 1 || r2.Y != g.MY)
            verstoesse.Add($"{wer}: der Träger stirbt auf der Insel bei ({g.MX + 1},{g.MY}) - Reliquie {Lage(r2)}");
    }

    static void GleichNebenan(string wer, List<string> verstoesse)
    {
        // Auf festem Land fällt sie, wo der Träger stand; liegt dort schon eine, daneben
        var f = new KlosterFeld();
        var eins = new Relic { X = 0, Y = 0 };
        var zwei = new Relic { X = 1, Y = 0 };
        f.Map.Relics.Add(eins);
        f.Map.Relics.Add(zwei);
        var ort = f.Mitte(f.MX + 3, f.MY + 2);
        f.Map.DropRelic(eins, ort);
        f.Map.DropRelic(zwei, ort);
        if (eins.X != f.MX + 3 || eins.Y != f.MY + 2)
            verstoesse.Add($"{wer}: auf freiem Feld fiel sie nicht an Ort und Stelle ({Lage(eins)}, erwartet ({f.MX + 3},{f.MY + 2}))");
        if (Math.Abs(zwei.X - eins.X) + Math.Abs(zwei.Y - eins.Y) != 1)
            verstoesse.Add($"{wer}: die zweite liegt nicht gleich neben der ersten ({Lage(eins)}, {Lage(zwei)})");

        // Ein Dorf hinter Mauern ist kein Inselchen: sie springt nicht nach draußen
        var g = new KlosterFeld();
        Sperren(g, Ring(-5, -5, 5, 5));
        var r = new Relic { X = 0, Y = 0 };
        g.Map.Relics.Add(r);
        g.Map.Relics.Add(new Relic { X = g.MX + 4, Y = g.MY });
        g.Map.DropRelic(r, g.Mitte(g.MX + 4, g.MY));
        if (Math.Abs(r.X - g.MX) > 4 || Math.Abs(r.Y - g.MY) > 4)
            verstoesse.Add($"{wer}: innerhalb der Mauer verloren, liegt sie außerhalb ({Lage(r)})");
    }

    static void NurMiniInsel(string wer, List<string> verstoesse)
    {
        // Gibt es nirgends ein größeres Landstück, gilt der nächste freie Platz - sie verschwindet nicht
        var f = new KlosterFeld();
        for (int x = 0; x < f.Map.Width; x++)
            for (int y = 0; y < f.Map.Height; y++)
            {
                if (x >= f.MX && x <= f.MX + 1 && y >= f.MY && y <= f.MY + 1)
                    continue;
                var t = f.Map.GetTile(x, y);
                t.Type = TileType.Water;
                t.Walkable = false;
                t.Buildable = false;
            }
        f.Map.InvalidateRegions();
        f.Map.InvalidateNavigation();
        var r = new Relic { X = 0, Y = 0 };
        f.Map.Relics.Add(r);
        f.Map.DropRelic(r, f.Mitte(f.MX + 4, f.MY));
        if (!f.Map.IsWalkable(r.X, r.Y) || !r.OnGround)
            verstoesse.Add($"{wer}: ohne größeres Landstück liegt sie im Wasser ({Lage(r)})");
    }

    // --- flucht_bekehrt -------------------------------------------------------------------

    static void BekehrterAngreifer(string wer, List<string> verstoesse)
    {
        foreach (bool bekehrt in new[] { true, false })
        {
            // Ein Dorfbewohner im engen Hof, die Miliz steht eine Kachel daneben - weg kann er nicht
            var f = new KlosterFeld();
            Sperren(f, Ring(-1, -1, 2, 1));
            var bauer = f.Neu(UnitType.Villager, 0, 0, 0);
            var miliz = f.Neu(UnitType.Militia, 1, 1, 0);
            miliz.Core.Stats.VisionRange = 0;      // sie schlägt hier nicht von selbst zu
            f.W.Call("StartFlee", bauer, miliz);
            f.Warte(0.2f);
            if (!(bool)f.W.Call("IsFleeing", bauer))
            {
                verstoesse.Add($"{wer}: der Dorfbewohner flieht nicht vor der feindlichen Miliz nebenan - Szenario taugt nicht");
                continue;
            }
            if (bekehrt)
                f.W.Call("ChangeOwner", miliz, 0);
            else
                miliz.UnitTarget = null;
            f.Warte(1f);
            bool flieht = (bool)f.W.Call("IsFleeing", bauer);
            if (bekehrt && flieht)
                verstoesse.Add($"{wer}: die Miliz gehört jetzt dazu, der Dorfbewohner flieht weiter vor ihr");
            if (!bekehrt && !flieht)
                verstoesse.Add($"{wer}: vor einer feindlichen Miliz nebenan flieht der Dorfbewohner nicht mehr");
        }
    }
}
