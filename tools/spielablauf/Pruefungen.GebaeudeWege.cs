using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Age = AoE.Core.Economy.Age;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using CoreVillager = AoE.Core.Entities.Villager;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Wege von Gebäuden (C16): ab der Feudalzeit führt von jedem fertigen Gebäude ein
    // Weg zum Wegenetz oder zum Stadtzentrum. In der Dunklen Zeit nicht; beim Aufstieg
    // bekommen die schon stehenden Gebäude ihren Weg, danach jedes neu fertige. Mauern
    // bleiben ohne Weg, und wer selbst noch in der Dunklen Zeit ist, bekommt keinen -
    // auch wenn der andere Spieler weiter ist. Gebaut wird ohne Laufweg (der Erbauer
    // steht schon an der Baustelle), damit kein Trampelpfad das Ergebnis verfälscht.
    internal static void GebaeudeWege(int karte, List<string> verstoesse)
    {
        var wer = $"Karte {karte}, Gebäudewege";
        int vorher = verstoesse.Count;
        var w = new Welt();
        var tc1 = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
        var tc2 = w.Map.Buildings.First(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.TownCenter);

        int wege()
        {
            int n = 0;
            for (int x = 0; x < w.Map.Width; x++)
                for (int y = 0; y < w.Map.Height; y++)
                    if (w.Map.GetTile(x, y).RoadLevel >= 1)
                        n++;
            return n;
        }

        bool imRing(Building g, int x, int y)
            => x >= g.X - 1 && x <= g.X + g.Width && y >= g.Y - 1 && y <= g.Y + g.Height
               && !(x >= g.X && x < g.X + g.Width && y >= g.Y && y < g.Y + g.Height);

        // Ob Wegkacheln (vier Nachbarn) vom Ring um von bis zum Ring um bis reichen
        bool kette(Building von, Building bis)
        {
            var offen = new Queue<(int X, int Y)>();
            var gesehen = new HashSet<(int, int)>();
            for (int x = von.X - 1; x <= von.X + von.Width; x++)
                for (int y = von.Y - 1; y <= von.Y + von.Height; y++)
                    if (imRing(von, x, y) && w.Map.GetTile(x, y) is { RoadLevel: >= 1 } && gesehen.Add((x, y)))
                        offen.Enqueue((x, y));
            while (offen.Count > 0)
            {
                var (x, y) = offen.Dequeue();
                if (imRing(bis, x, y))
                    return true;
                foreach (var n in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (w.Map.GetTile(n.Item1, n.Item2) is { RoadLevel: >= 1 } && gesehen.Add(n))
                        offen.Enqueue(n);
            }
            return false;
        }

        bool ringOhneWeg(Building g)
        {
            for (int x = g.X - 1; x <= g.X + g.Width; x++)
                for (int y = g.Y - 1; y <= g.Y + g.Height; y++)
                    if (imRing(g, x, y) && w.Map.GetTile(x, y) is { RoadLevel: >= 1 })
                        return false;
            return true;
        }

        // Wie viele Kacheln der kürzeste mögliche Weg eines Gebäudes auf (x, y) hat: von der Reihe
        // unter der Grundfläche über Kacheln, die einen Weg tragen dürfen, bis an das Stadtzentrum
        // tc - wie TileMap.ConnectBuilding (seit C16c ohne Höchstlänge); null, wenn es keinen gibt.
        // Ohne das wählte die Prüfung auf mancher Karte einen Platz hinter Wald oder Gold, an dem es
        // zu Recht keinen Weg gibt.
        int? weglaenge(Building tc, int x, int y, int groesse)
        {
            bool fuss(int fx, int fy) => fx >= x && fx < x + groesse && fy >= y && fy < y + groesse;
            var laenge = new Dictionary<(int, int), int>();
            var offen = new Queue<(int X, int Y)>();
            for (int fx = x; fx < x + groesse; fx++)
                if (w.Map.CanCarryRoad(fx, y + groesse))
                {
                    laenge[(fx, y + groesse)] = 1;
                    offen.Enqueue((fx, y + groesse));
                }
            while (offen.Count > 0)
            {
                var (cx, cy) = offen.Dequeue();
                if (imRing(tc, cx, cy))
                    return laenge[(cx, cy)];
                foreach (var n in new[] { (cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1) })
                    if (!laenge.ContainsKey(n) && !fuss(n.Item1, n.Item2) && w.Map.CanCarryRoad(n.Item1, n.Item2))
                    {
                        laenge[n] = laenge[(cx, cy)] + 1;
                        offen.Enqueue(n);
                    }
            }
            return null;
        }

        bool anschliessbar(Building tc, int x, int y, int groesse) => weglaenge(tc, x, y, groesse) != null;

        // Ein Bauplatz etwa abstand Kacheln von der Mitte des Stadtzentrums, auf und um
        // den noch kein Weg liegt, mit freier Kachel unter der Vorderseite und möglichem Anschluss
        Vector2? platz(Building tc, int groesse, float abstand)
        {
            var mitte = new Vector2(tc.X + tc.Width / 2f, tc.Y + tc.Height / 2f);
            Vector2? bester = null;
            float besterFehler = float.MaxValue;
            for (int x = 1; x + groesse < w.Map.Width - 1; x++)
                for (int y = 1; y + groesse < w.Map.Height - 1; y++)
                {
                    if (!w.Map.CanPlaceBuilding(x, y, groesse))
                        continue;
                    bool frei = w.Map.CanCarryRoad(x, y + groesse);
                    for (int bx = x - 1; frei && bx <= x + groesse; bx++)
                        for (int by = y - 1; frei && by <= y + groesse; by++)
                            frei = w.Map.GetTile(bx, by) is { RoadLevel: 0 }
                                   && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(bx, by));
                    if (!frei)
                        continue;
                    float fehler = Math.Abs(Vector2.Distance(new Vector2(x + groesse / 2f, y + groesse / 2f), mitte) - abstand);
                    if (fehler < besterFehler && anschliessbar(tc, x, y, groesse))
                    {
                        besterFehler = fehler;
                        bester = new Vector2(x, y);
                    }
                }
            return bester;
        }

        Building fertig(BuildingType typ, string name, int owner, Vector2 p, int groesse)
        {
            var b = w.Map.AddBuilding((int)p.X, (int)p.Y, name, owner, groesse);
            b.Construction = new AoE.Core.Economy.Construction(BuildingRules.BuildSecondsOf(typ));
            var bauer = w.Map.Units.First(u => u.OwnerId == owner && u.Core is CoreVillager && u.BuildSite == null);
            bauer.BuildSite = b;
            bauer.State = UnitState.Building;
            bauer.Path?.Clear();
            w.Call("UpdateConstruction", 10000f);
            if (!b.IsComplete)
                verstoesse.Add($"{wer}: {name} von Spieler {owner + 1} wurde im Test nicht fertig");
            return b;
        }

        void aufstieg(Player p, Age ziel)
        {
            foreach (var r in new[] { Resource.Wood, Resource.Stone, Resource.Gold, Resource.Food })
                p.Resources.Add(r, 20000);
            p.Ages.TryStart(p.Resources);
            w.Call("UpdateAges", 2000f);
            if (p.Ages.Current != ziel)
                verstoesse.Add($"{wer}: Aufstieg auf {ziel} im Test gescheitert (jetzt {p.Ages.Current})");
        }

        // 1) Dunkle Zeit: ein fertiges Haus bekommt keinen Weg
        if (platz(tc1, 2, 7) is not { } pA)
        {
            verstoesse.Add($"{wer}: kein Bauplatz für das erste Haus");
            return;
        }
        var hausA = fertig(BuildingType.House, "Haus", 0, pA, 2);
        if (wege() != 0)
            verstoesse.Add($"{wer}: Dunkle Zeit - nach dem Haus liegen {wege()} Wegkacheln, erwartet keine");

        // 2) Aufstieg auf die Feudalzeit: das Haus aus der Dunklen Zeit bekommt seinen Weg
        aufstieg(w.P1, Age.Feudal);
        if (verstoesse.Count > vorher)
            return;
        int nachAufstieg = wege();
        if (!kette(hausA, tc1))
            verstoesse.Add($"{wer}: nach dem Aufstieg führt vom Haus ({hausA.X},{hausA.Y}) kein Weg zum Stadtzentrum ({nachAufstieg} Wegkacheln)");
        // Noch lag kein Weg: die Wegkacheln sind der kürzeste Weg plus höchstens der Türweg (T16:
        // die Straße läuft noch unter dem Haus bis an die Tür, höchstens DOOR_ROAD_MAX Kacheln)
        if (weglaenge(tc1, hausA.X, hausA.Y, 2) is { } kuerzester
            && (nachAufstieg < kuerzester || nachAufstieg > kuerzester + (int)Welt.Konstante("DOOR_ROAD_MAX")))
            verstoesse.Add($"{wer}: nach dem Aufstieg {nachAufstieg} Wegkacheln, erwartet {kuerzester} bis {kuerzester + (int)Welt.Konstante("DOOR_ROAD_MAX")} (kürzester Weg + Türweg)");
        // T16: die Tür des Hauses ist an den Weg angeschlossen
        if (w.Call("DoorRoadOf", hausA) == null)
            verstoesse.Add($"{wer}: nach dem Aufstieg liegt an der Tür des Hauses kein Weg (T16)");

        // 3) Feudalzeit: ein neues Haus bekommt beim Fertigwerden seinen Weg
        if (platz(tc1, 2, 11) is not { } pB)
        {
            verstoesse.Add($"{wer}: kein Bauplatz für das zweite Haus");
            return;
        }
        var hausB = fertig(BuildingType.House, "Haus", 0, pB, 2);
        int nachB = wege();
        if (nachB <= nachAufstieg)
            verstoesse.Add($"{wer}: Feudalzeit - das neue Haus ({hausB.X},{hausB.Y}) hat keinen Weg bekommen");
        else if (!kette(hausB, tc1))
            verstoesse.Add($"{wer}: Feudalzeit - vom neuen Haus ({hausB.X},{hausB.Y}) führt kein Weg zum Stadtzentrum");

        // 3b) Auch ein Haus weit draußen bekommt seinen Weg bis ans Stadtzentrum (C16c - bis dahin
        //     endete die Suche nach 30 Kacheln)
        int weit = 0;
        if (platz(tc1, 2, 26) is { } pD)
        {
            var hausD = fertig(BuildingType.House, "Haus", 0, pD, 2);
            weit = wege() - nachB;
            if (!kette(hausD, tc1))
                verstoesse.Add($"{wer}: vom Haus weit draußen ({hausD.X},{hausD.Y}) führt kein Weg zum Stadtzentrum ({weit} neue Wegkacheln)");
        }
        int nachD = wege();

        // 4) Eine Mauer bekommt keinen Weg
        if (platz(tc1, 1, 9) is { } pM)
        {
            fertig(BuildingType.PalisadeWall, "Palisadenmauer", 0, pM, 1);
            if (wege() != nachD)
                verstoesse.Add($"{wer}: die Palisadenmauer hat {wege() - nachD} Wegkacheln bekommen, erwartet keine");
        }

        // 5) Der Gegner ist noch in der Dunklen Zeit: sein Haus bleibt ohne Weg ...
        if (platz(tc2, 2, 7) is not { } pC)
        {
            verstoesse.Add($"{wer}: kein Bauplatz für das Haus des Gegners");
            return;
        }
        int vorC = wege();
        var hausC = fertig(BuildingType.House, "Haus", 1, pC, 2);
        if (wege() != vorC || !ringOhneWeg(hausC))
            verstoesse.Add($"{wer}: Gegner in der Dunklen Zeit - sein Haus hat einen Weg bekommen ({wege() - vorC} Kacheln)");

        // ... bis er selbst in die Feudalzeit aufsteigt
        aufstieg(w.P2, Age.Feudal);
        if (verstoesse.Count == vorher && !kette(hausC, tc2))
            verstoesse.Add($"{wer}: nach dem Aufstieg des Gegners führt von seinem Haus kein Weg zu seinem Stadtzentrum");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Dunkle Zeit kein Weg, Aufstieg {nachAufstieg} Kacheln, neues Haus +{nachB - nachAufstieg}, "
                              + $"weit draußen +{weit}, Mauer ohne Weg, Gegner erst nach seinem Aufstieg");
    }
}
