using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe kloster_spielstand (F16): gespeichert und geladen stehen Bekehrung (Ziel, vergangene und nötige
/// Sekunden, selbst gewählt), Erholung und die Reliquien wieder da - am Boden, unterwegs zum Holen, beim
/// Träger, beim Träger an Bord, im Kloster -, und es geht nahtlos weiter. Ein Stand von vor den Reliquien
/// lädt ohne sie, ein beschädigter Index stürzt nicht ab.
/// </summary>
static class KlosterSpielstand
{
    static Welt Laden(KlosterFeld f, Action<SaveGame> aendern = null)
    {
        var stand = SaveGameStore.Deserialize(SaveGameStore.Serialize((SaveGame)f.W.Call("CaptureSave")));
        aendern?.Invoke(stand);
        return new Welt(stand);
    }

    static Unit Gleiche(Welt w, Unit u)
        => w.Map.Units.Concat(w.Map.Units.Where(s => s.IsShip).SelectMany(s => s.Passengers)).First(x => x.Id == u.Id);

    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Klosterspielstand";
        int vorher = verstoesse.Count;
        TileMap.TestNoFog = true;
        try
        {
            Bekehrung(wer, verstoesse);
            ReliquienLage(wer, verstoesse);
            AlterStand(wer, verstoesse);
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Bekehrung, Erholung und Reliquien überstehen das Laden, alte Stände laden");
    }

    static void Bekehrung(string wer, List<string> verstoesse)
    {
        foreach (bool vonSelbst in new[] { true, false })
        {
            var f = new KlosterFeld();
            var moench = f.Neu(UnitType.Monk, 0, 0, 0);
            var ziel = f.Neu(vonSelbst ? UnitType.Archer : UnitType.Villager, 1, 6, 0);
            ziel.Core.Stats.VisionRange = 0;
            if (vonSelbst)
                f.W.LaufeBis(() => moench.ConvertTarget == ziel, 2f);
            else
                f.W.Call("ConvertUnits", new List<Unit> { moench }, ziel);
            moench.ConvertNeed = 6f;
            f.Warte(2f);
            var ruhend = f.Neu(UnitType.Monk, 0, -10, 4);
            ruhend.RestTimer = 17.5f;

            var w = Laden(f);
            var m2 = Gleiche(w, moench);
            var z2 = Gleiche(w, ziel);
            if (m2.ConvertTarget != z2 || m2.State != UnitState.Converting || m2.AutoTarget != vonSelbst
                || m2.ConvertTime != moench.ConvertTime || m2.ConvertNeed != 6f)
                verstoesse.Add($"{wer}: geladen {m2.State}, Ziel {m2.ConvertTarget?.Type.ToString() ?? "-"}, "
                               + $"{m2.ConvertTime:0.00}/{m2.ConvertNeed:0.00} s, selbst gewählt {m2.AutoTarget} - "
                               + $"gespeichert {moench.ConvertTime:0.00}/6 s, {vonSelbst}");
            if (Gleiche(w, ruhend).RestTimer != 17.5f)
                verstoesse.Add($"{wer}: die Erholung ist geladen {Gleiche(w, ruhend).RestTimer:0.0} s, gespeichert 17,5");
            float rest = w.LaufeBis(() => z2.OwnerId == 0, 10f);
            if (z2.OwnerId != 0 || rest < 3.5f || rest > 4.5f)
                verstoesse.Add($"{wer}: geladen dauerte der Rest der Bekehrung {rest:0.0} s, erwartet 4");
        }
    }

    static void ReliquienLage(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        var kloster = f.Kloster(0, -14, -2);
        var boden = f.Reliquie(12, 9);
        var imHaus = f.Reliquie(0, 0);
        imHaus.Home = kloster;
        var traeger = f.Neu(UnitType.Monk, 0, 5, 5);
        var getragen = f.Reliquie(0, 0);
        getragen.Carrier = traeger;
        traeger.Relic = getragen;
        var holer = f.Neu(UnitType.Monk, 0, 4, 9);
        f.W.Call("FetchRelic", new List<Unit> { holer }, boden);
        var schiff = f.Neu(UnitType.TransportShip, 1, 0, 14);
        var anBord = new Unit(UnitType.Monk, 1) { Position = schiff.Position, RestTimer = 9f };
        f.W.P2.AddUnit(anBord);
        schiff.Passengers.Add(anBord);
        var mitSchiff = f.Reliquie(0, 0);
        mitSchiff.Carrier = anBord;
        anBord.Relic = mitSchiff;

        var w = Laden(f);
        var r = w.Map.Relics;
        var (t2, h2, b2) = (Gleiche(w, traeger), Gleiche(w, holer), Gleiche(w, anBord));
        if (r.Count != 4)
        {
            verstoesse.Add($"{wer}: geladen {r.Count} Reliquien, gespeichert 4");
            return;
        }
        if (!r[0].OnGround || (r[0].X, r[0].Y) != (boden.X, boden.Y))
            verstoesse.Add($"{wer}: die Reliquie am Boden lag bei ({boden.X},{boden.Y}), geladen ({r[0].X},{r[0].Y})");
        if (r[1].Home != w.Map.Buildings.Single() || r[1].Carrier != null)
            verstoesse.Add($"{wer}: die Reliquie im Kloster steht geladen nicht dort");
        if (r[2].Carrier != t2 || t2.Relic != r[2])
            verstoesse.Add($"{wer}: der Träger hat seine Reliquie nach dem Laden nicht mehr");
        if (r[3].Carrier != b2 || b2.Relic != r[3] || b2.RestTimer != 9f || w.Map.Units.Contains(b2))
            verstoesse.Add($"{wer}: der Träger an Bord hat seine Reliquie oder Erholung nach dem Laden nicht mehr");
        if (h2.RelicGoal != r[0] || h2.State != UnitState.Moving)
            verstoesse.Add($"{wer}: der Mönch geht die Reliquie nach dem Laden nicht weiter holen ({h2.State})");
        w.LaufeBis(() => r.Count(x => x.Home == w.Map.Buildings[0]) == 3, 60f);
        int n = r.Count(x => x.Home == w.Map.Buildings[0]);
        if (n != 3)
            verstoesse.Add($"{wer}: nach dem Laden kamen {n} Reliquien ins Kloster, erwartet 3");
        int gold = w.P1.Resources[Resource.Gold];
        w.LaufeBis(() => false, 10f);
        if (w.P1.Resources[Resource.Gold] - gold is < 14 or > 16)
            verstoesse.Add($"{wer}: drei Reliquien brachten nach dem Laden in 10 s {w.P1.Resources[Resource.Gold] - gold} Gold, erwartet 15");
    }

    static void AlterStand(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        var kloster = f.Kloster(0, -14, -2);
        var moench = f.Neu(UnitType.Monk, 0, 0, 0);
        f.Reliquie(3, 3);
        var alt = Laden(f, s => s.Relics = null);
        if (alt.Map.Relics.Count != 0)
            verstoesse.Add($"{wer}: ein Stand ohne Reliquien lädt {alt.Map.Relics.Count}");
        alt.LaufeBis(() => false, 1f);

        // Beschädigte Werte: keine Ausnahme, die Reliquie liegt dann am Boden der Karte
        var kaputt = Laden(f, s =>
        {
            s.Relics[0].X = 9999;
            s.Relics[0].Carrier = 77;
            s.Relics[0].Home = -3;
            foreach (var u in s.Units)
            {
                u.ConvertTarget = 55;
                u.ConvertTime = 3f;
                u.RelicGoal = 12;
            }
        });
        var r = kaputt.Map.Relics.Single();
        var m2 = Gleiche(kaputt, moench);
        if (!r.OnGround || r.X != kaputt.Map.Width - 1 || m2.ConvertTarget != null || m2.ConvertTime != 0f || m2.RelicGoal != null)
            verstoesse.Add($"{wer}: beschädigte Verweise laden falsch (Reliquie ({r.X},{r.Y}), Ziel {m2.ConvertTarget?.Type})");
        kaputt.LaufeBis(() => false, 1f);
        if (kloster.OwnerId != 0)
            verstoesse.Add($"{wer}: das Kloster wechselte den Besitzer");
    }
}
