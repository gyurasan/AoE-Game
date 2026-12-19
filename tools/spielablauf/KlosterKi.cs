using AgeOfEvolutions.Core.AI;
using AgeOfEvolutions.Core.Data;
using AoE.Core.Ai;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe kloster_ki (F16): der Computergegner mit seinen Mönchen im echten Spielbildschirm - die Brücke
/// bildet Mönche aus und zählt sie nicht als Soldaten, seine Mönche holen alle erreichbaren Reliquien ins
/// Kloster, begleiten danach die Armee, bekehren dort Feinde und heilen; ein bekehrender Mönch gilt als
/// Angreifer.
/// </summary>
static class KlosterKi
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Kloster-KI";
        int vorher = verstoesse.Count;
        TileMap.TestNoFog = true;
        try
        {
            Bruecke(wer, verstoesse);
            ReliquienUndGeleit(wer, verstoesse);
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Brücke, Reliquien, Geleit, Bekehren, Heilen");
    }

    static void Bruecke(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        f.Map.AddBuilding(f.MX - 14, f.MY + 8, "Stadtzentrum", 1);
        for (int i = 0; i < 3; i++)
            f.Map.AddBuilding(f.MX - 8 + 3 * i, f.MY + 10, "Haus", 1, 2);
        f.Kloster(1, -4, -2);
        f.W.Call("UpdatePopulationLimits");
        var ki = f.W.KiBruecke(1);
        ((IWorldActions)ki).TrainSoldier(BuildingType.Monastery, UnitKind.Monk);
        if (ki.QueuedSoldiers(UnitKind.Monk) != 1 || ki.QueuedSoldiers(UnitKind.Militia) != 0)
            verstoesse.Add($"{wer}: eingereiht {ki.QueuedSoldiers(UnitKind.Monk)} Mönche und {ki.QueuedSoldiers(UnitKind.Militia)} Milizen, erwartet 1 und 0");
        f.W.LaufeBis(() => f.Map.Units.Any(u => u.Type == UnitType.Monk), 60f);
        if (ki.Monks.Count != 1 || ki.Units.Count != 0 || ki.UnitsWithMonks.Count != 1)
            verstoesse.Add($"{wer}: die Brücke zeigt {ki.Monks.Count} Mönche, {ki.Units.Count} Einheiten, mit Mönchen {ki.UnitsWithMonks.Count} - erwartet 1, 0, 1");
        if (ki.Monks.Count == 0)
            return;

        // Ein gegnerischer Mönch, der eine Einheit bekehrt, gilt als Angreifer
        var opfer = f.Neu(UnitType.Villager, 1, 5, 5);
        var feind = f.Neu(UnitType.Monk, 0, 9, 5);
        var vorher = ki.VisibleEnemies().Single();
        f.W.Call("ConvertUnits", new List<Unit> { feind }, opfer);
        var nachher = ki.VisibleEnemies().Single();
        if (vorher.IsAttackingUs || !nachher.IsAttackingUs || nachher.Kind != UnitKind.Monk)
            verstoesse.Add($"{wer}: der bekehrende Mönch erscheint als {nachher.Kind}, greift an: {vorher.IsAttackingUs} -> {nachher.IsAttackingUs}");
    }

    static void ReliquienUndGeleit(string wer, List<string> verstoesse)
    {
        var f = new KlosterFeld();
        f.Map.AddBuilding(f.MX - 24, f.MY - 2, "Stadtzentrum", 1);
        var kloster = f.Kloster(1, -18, 4);
        var moenche = new[] { f.Neu(UnitType.Monk, 1, -16, 0), f.Neu(UnitType.Monk, 1, -15, 2) };
        foreach (var (x, y) in new[] { (-8, 8), (-6, -9), (4, 0) })
            f.Reliquie(x, y);
        var ki = f.W.KiBruecke(1);
        var fuehrung = new MonkCommander(AiProfile.Standard);
        var ctx = new AiContext();
        double naechster = 0, zeit = 0;

        float Laufe(Func<bool> fertig, float sekunden) => f.W.LaufeBis(() =>
        {
            zeit += 1.0 / 60;
            if (zeit >= naechster)
            {
                naechster = zeit + 0.5;
                ctx.Time = zeit;
                fuehrung.Tick(ki, ki, ctx);
            }
            return fertig();
        }, sekunden);

        float dauer = Laufe(() => f.Map.Relics.All(r => r.Home == kloster), 150f);
        int n = f.Map.Relics.Count(r => r.Home == kloster);
        if (n != 3)
        {
            verstoesse.Add($"{wer}: nach {dauer:0} s stehen {n} von 3 Reliquien im Kloster");
            return;
        }

        // Die Armee steht weit draußen: die Mönche rücken nach und bleiben hinter ihr
        var armee = Enumerable.Range(0, 4).Select(i => f.Neu(UnitType.Militia, 1, 12, -3 + 2 * i)).ToArray();
        Laufe(() => moenche.All(m => m.State == UnitState.Idle && f.Kacheln(m, armee[1]) < 8f), 60f);
        foreach (var m in moenche)
            if (f.Kacheln(m, armee[1]) > 9f || f.Map.WorldToGrid(m.Position).X > f.MX + 11)
                verstoesse.Add($"{wer}: ein Mönch steht {f.Kacheln(m, armee[1]):0.0} Kacheln von der Armee statt dahinter ({m.State})");

        // Dort heilt er Verwundete und bekehrt einen Feind von selbst
        armee[0].Health = 12;
        Laufe(() => armee[0].Health > 20, 25f);
        if (armee[0].Health <= 20)
            verstoesse.Add($"{wer}: der Mönch bei der Armee heilt die Verwundete nicht ({armee[0].Health} LP)");
        foreach (var a in armee)
            a.Health = a.MaxHealth;
        var ritter = f.Neu(UnitType.Cavalry, 0, 13, 0);
        Laufe(() =>
        {
            foreach (var u in f.Map.Units)
                u.Health = u.MaxHealth;
            return ritter.OwnerId == 1;
        }, 25f);
        if (ritter.OwnerId != 1)
            verstoesse.Add($"{wer}: die Mönche bei der Armee bekehren den angreifenden Ritter nicht ({string.Join(", ", moenche.Select(m => m.State))})");
    }
}
