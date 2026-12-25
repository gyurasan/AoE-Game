using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe zweites_zentrum (Nutzer 2026-12-25): ab der Ritterzeit lässt sich ein weiteres Stadtzentrum bauen.
/// Es gibt Plätze, bildet Dorfbewohner aus, auch während das erste aufsteigt, und hält das Spiel offen, wenn das
/// erste fällt. Abreißen lässt sich ein Stadtzentrum nur, solange ein anderes fertig ist.
/// </summary>
static class ZweitesZentrum
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, zweites Stadtzentrum";
        int vorher = verstoesse.Count;
        void Soll(bool ok, string text) { if (!ok) verstoesse.Add($"{wer}: {text}"); }
        bool alt = TileMap.TestNoFog;
        TileMap.TestNoFog = true;
        try
        {
            // Dunkle Zeit: noch nicht
            var dunkel = new Welt();
            foreach (var r in new[] { Resource.Wood, Resource.Stone })
                dunkel.P1.Resources.Add(r, 1000);
            var leute = dunkel.Dorfbewohner().ToList();
            var ort = dunkel.Bauplatz(BuildingType.Castle, leute[0], 10);
            Soll(!(bool)dunkel.Call("PlaceBuildingFor", 0, BuildingType.TownCenter, ort, leute), "in der Dunklen Zeit schon gebaut");

            // Ritterzeit: setzen und bezahlen
            var f = new KlosterFeld();
            var w = f.W;
            int seite = BuildingRules.SizeOf(BuildingType.TownCenter);
            var erstes = f.Map.AddBuilding(f.MX - 12, f.MY - 2, "Stadtzentrum", 0, seite);
            var bauern = Enumerable.Range(0, 4).Select(i => f.Neu(UnitType.Villager, 0, i, 6)).ToList();
            int Regel() => NiederlageNachschub.Verlierer(w, f.Map.Units, w.P1.Ages.Current);
            int holz = w.P1.Resources[Resource.Wood], stein = w.P1.Resources[Resource.Stone];
            w.Waehle(bauern);
            w.Call("PlaceBuilding", BuildingType.TownCenter, new Vector2(f.MX, f.MY));
            var zweites = f.Map.Buildings.FirstOrDefault(b => b != erstes && b.Core.BuildingType == BuildingType.TownCenter);
            if (zweites == null)
            {
                verstoesse.Add($"{wer}: in der Ritterzeit nicht gesetzt");
                return;
            }
            Soll(holz - w.P1.Resources[Resource.Wood] == 275 && stein - w.P1.Resources[Resource.Stone] == 100, "kostet nicht 275 Holz und 100 Stein");
            Soll(!zweites.IsComplete, "steht sofort fertig da");
            Soll(w.Call("TownCenterOf", 0) == erstes, "die Baustelle gilt als Hauptzentrum");
            Soll(!(bool)w.Call("DemolishBuilding", 0, erstes), "das einzige fertige Stadtzentrum ließ sich abreißen");

            w.LaufeBis(() => zweites.IsComplete, 400);
            Soll(zweites.IsComplete, "wird nicht fertig");
            w.Call("UpdatePopulationLimits");
            Soll(w.P1.PopulationLimit == 10, $"Bevölkerungsgrenze {w.P1.PopulationLimit} statt 10");

            // Das erste steigt auf, das zweite bildet weiter aus
            Soll(w.P1.Ages.TryStart(w.P1.Resources), "Aufbau falsch - kein Aufstieg");
            w.Call("Train", erstes, UnitType.Villager);
            w.Call("Train", zweites, UnitType.Villager);
            Soll(erstes.Training.Count == 1 && zweites.Training.Count == 1, "beide Zentren nehmen keinen Dorfbewohner an");
            w.LaufeBis(() => false, 30);
            Soll(w.P1.Ages.IsResearching, "Aufbau falsch - der Aufstieg ist schon vorbei");
            Soll(erstes.Training.Count == 1, "das aufsteigende Zentrum bildet aus");
            Soll(zweites.Training.Count == 0, "das zweite Zentrum wartet auf den Aufstieg des ersten");
            Soll(((string)w.Call("BuildingStatus", erstes)).Contains("Aufstieg"), "die Leiste nennt den Aufstieg nicht");
            Soll(!((string)w.Call("BuildingStatus", zweites)).Contains("Aufstieg"), "die Leiste nennt den Aufstieg beim zweiten Zentrum");

            // Eins von zweien darf weg, das letzte nicht
            Soll(((string)w.Call("BuildingStatus", erstes)).Contains("abreißen"), "die Leiste nennt das Abreißen nicht");
            Soll((bool)w.Call("DemolishBuilding", 0, erstes), "eins von zwei fertigen Zentren lässt sich nicht abreißen");
            Soll(w.Call("TownCenterOf", 0) == zweites, "nach dem Abriss ist das zweite nicht das Hauptzentrum");
            Soll(Regel() == -1, "mit dem zweiten Zentrum gilt das Spiel als verloren");
            Soll(!(bool)w.Call("DemolishBuilding", 0, zweites), "das letzte Stadtzentrum ließ sich abreißen");
            w.Call("DestroyBuilding", zweites);
            Soll(Regel() == 0, "ohne Stadtzentrum geht das Spiel weiter");
        }
        finally
        {
            TileMap.TestNoFog = alt;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: ab der Ritterzeit, Plätze, Ausbildung während des Aufstiegs, Abriss, Niederlage erst ohne beide");
    }
}
