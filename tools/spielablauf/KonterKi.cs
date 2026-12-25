using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Age = AoE.Core.Economy.Age;
using AgeProgress = AoE.Core.Economy.AgeProgress;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitKind = AoE.Core.Ai.UnitKind;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe konterki (F2, Nutzer 2026-12-17 „ok, mach weiter“ - der Computergegner bildet
/// Speerkämpfer, Plänkler und Ritter aus): über die echte Brücke (AiBridge) reiht
/// TrainSoldier(Stall, Knight) einen Ritter ein, (Schießstand, Skirmisher) einen Plänkler,
/// (Kaserne, Spearman) einen Speerkämpfer; die Warteschlange zählt sie wie Reiter, Schützen und
/// Speere. Die eingebaute KI (Normal) sieht drei Ritter des Spielers und bildet in ihrer Kaserne
/// Speerkämpfer statt Milizen aus; ohne Reiter im Blick Milizen.
/// </summary>
static class KonterKi
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Konter-KI";
        int vorher = verstoesse.Count;
        var notiz = new List<string>();
        TileMap.TestNoFog = true;
        try
        {
            // 1. Die Brücke übersetzt die Ausbildungswünsche in die Spieltypen
            var (w, kaserne, stand, stall) = Aufbau();
            var bruecke = w.KiBruecke(1);
            foreach (var (gebaeude, wunsch, typ, art) in new[]
            {
                (stall, UnitKind.Knight, UnitType.Cavalry, UnitKind.Cavalry),
                (stand, UnitKind.Skirmisher, UnitType.Skirmisher, UnitKind.Archer),
                (kaserne, UnitKind.Spearman, UnitType.SpearMan, UnitKind.Spearman),
            })
            {
                bruecke.TrainSoldier(gebaeude.Core.BuildingType, wunsch);
                var reihe = gebaeude.Training.Units.ToList();
                if (reihe.Count != 1 || reihe[0] != typ)
                    verstoesse.Add($"{wer}: TrainSoldier({gebaeude.Core.BuildingType}, {wunsch}) reiht [{string.Join(" ", reihe)}] ein, erwartet {typ}");
                else if (bruecke.QueuedSoldiers(art) != 1)
                    verstoesse.Add($"{wer}: der eingereihte {typ} zählt in QueuedSoldiers({art}) {bruecke.QueuedSoldiers(art)}, erwartet 1");
                else
                    notiz.Add($"{wunsch} -> {typ}");
            }

            // 2. Die eingebaute KI sieht drei Ritter des Spielers: Speerkämpfer statt Milizen
            foreach (var (reiter, erwartet) in new[] { (true, UnitType.SpearMan), (false, UnitType.Militia) })
            {
                var (w2, kaserne2, _, _) = Aufbau();
                var p2 = w2.Map.Units.First(u => u.OwnerId == 1);
                var feind = reiter ? UnitType.Cavalry : UnitType.Militia;
                for (int i = 0; i < 3; i++)
                {
                    var ort = w2.FreieKachel(p2, 5 + i);
                    var u = w2.Map.AddUnit(feind, (int)ort.X, (int)ort.Y, 0);
                    w2.P1.AddUnit(u);
                }
                var ki = new AoE.Core.Ai.EconomyAi(AoE.Core.Ai.AiProfile.Standard);
                var br = w2.KiBruecke(1);
                ki.Tick(br, br, 0.5f, new AoE.Core.Ai.AiContext(1));
                var reihe = kaserne2.Training.Units.ToList();
                if (!reihe.Contains(erwartet) || reihe.Any(t => t != erwartet))
                    verstoesse.Add($"{wer}: die KI sieht drei {feind} - ihre Kaserne bildet [{string.Join(" ", reihe)}] aus, erwartet {erwartet}");
                else
                    notiz.Add($"gegen {feind}: {erwartet}");
            }

            if (verstoesse.Count == vorher)
                Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }

    /// <summary>
    /// Eine Welt, in der Spieler 2 (die KI) in der Ritterzeit steht, reich ist, vier Häuser und je
    /// eine fertige Kaserne, einen Schießstand und einen Stall neben seinem Dorf hat.
    /// </summary>
    static (Welt W, Building Kaserne, Building Stand, Building Stall) Aufbau()
    {
        var w = new Welt();
        var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P2)
            ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            w.P2.Resources.Add(r, 20000);
        for (int i = 0; i < 2; i++)
        {
            ages.TryStart(w.P2.Resources);
            ages.Update(1000f);
        }
        if (ages.Current != Age.Castle)
            throw new InvalidOperationException($"Aufbau: Spieler 2 im Zeitalter {ages.Current}, erwartet Castle");
        var dorf = w.Map.Units.First(u => u.OwnerId == 1);
        for (int i = 0; i < 4; i++)
        {
            var h = w.Bauplatz(BuildingType.House, dorf, 9 + i * 2);
            w.Map.AddBuilding((int)h.X, (int)h.Y, "Haus", 1, 2);
        }
        Building Setze(BuildingType typ, string name, float abstand)
        {
            var p = w.Bauplatz(typ, dorf, abstand);
            return w.Map.AddBuilding((int)p.X, (int)p.Y, name, 1, BuildingRules.SizeOf(typ));
        }
        var kaserne = Setze(BuildingType.Barracks, "Kaserne", 6);
        var stand = Setze(BuildingType.ArcheryRange, "Schießstand", 7);
        var stall = Setze(BuildingType.Stable, "Stall", 8);
        w.Call("UpdatePopulationLimits");
        return (w, kaserne, stand, stall);
    }
}
