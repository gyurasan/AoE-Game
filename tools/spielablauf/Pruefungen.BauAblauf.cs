using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using CorePosition = AoE.Core.Entities.Position;
using GatherJob = AoE.Core.Economy.GatherJob;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Ein Haus mit n Bauarbeitern: wird fertig, die Grenze steigt um 5, danach sind
    // die Erbauer untätig. Rückgabe: Bauzeit in Sekunden, 0 bei Verstoß.
    internal static float Haus(int karte, int n, List<string> verstoesse)
    {
        var w = new Welt();
        var arbeiter = w.Dorfbewohner().Take(n).ToList();
        w.Waehle(arbeiter);
        var platz = w.Bauplatz(BuildingType.House, arbeiter[0], 3);
        int grenze = w.P1.PopulationLimit;
        w.Call("PlaceBuilding", BuildingType.House, platz);
        var haus = w.Map.Buildings.Last();

        float t = w.LaufeBis(() => haus.IsComplete, 60f);
        string wer = $"Karte {karte}, Haus mit {n}";
        if (!haus.IsComplete)
        {
            verstoesse.Add($"{wer}: nach 60 s nicht fertig ({haus.Construction.Progress * 100:0} %)");
            return 0;
        }
        w.LaufeBis(() => false, 0.5f);
        if (w.P1.PopulationLimit != grenze + 5)
            verstoesse.Add($"{wer}: Grenze {w.P1.PopulationLimit} statt {grenze + 5}");
        if (arbeiter.Any(u => u.State != UnitState.Idle || u.BuildSite != null))
            verstoesse.Add($"{wer}: Erbauer danach nicht untätig ({string.Join(", ", arbeiter.Select(u => u.State))})");
        Console.WriteLine($"  ok  {wer}: fertig nach {t:0.0} s");
        return t;
    }

    // Ein Holzfällerlager am Wald: wird fertig, danach sammeln alle Erbauer Holz.
    internal static void Lager(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        var arbeiter = w.Dorfbewohner().ToList();
        w.Waehle(arbeiter);
        var platz = w.Bauplatz(BuildingType.LumberCamp, arbeiter[0], 3, waldImUmkreis: 5);
        w.Call("PlaceBuilding", BuildingType.LumberCamp, platz);
        var lager = w.Map.Buildings.Last();

        w.LaufeBis(() => lager.IsComplete, 60f);
        w.LaufeBis(() => false, 0.5f);
        string wer = $"Karte {karte}, Holzfällerlager";
        if (!lager.IsComplete)
            verstoesse.Add($"{wer}: nach 60 s nicht fertig");
        else if (arbeiter.Any(u => u.Job?.Resource != Resource.Wood))
            verstoesse.Add($"{wer}: nicht alle Erbauer sammeln danach Holz ({string.Join(", ", arbeiter.Select(u => u.Job?.Resource.ToString() ?? u.State.ToString()))})");
        else
            Console.WriteLine($"  ok  {wer}: fertig, alle {arbeiter.Count} sammeln Holz");
    }

    // Arbeitsstandpunkt (2026-11-07): wer arbeitet, steht bei dem, woran er arbeitet —
    // Baum, Beeren und Stein höchstens eine halbe Kachel von der Kachelmitte entfernt
    // (früher volle eine), am Gebäude höchstens eine viertel Kachel von der Wand (früher
    // halbe). Der Punkt bleibt auf einer begehbaren Kachel: Wald, Steinbruch, Goldberg
    // und Beerenbusch sind begehbar, Wasser und Gebäude nicht — dort bleibt der alte
    // Abstand (Kachelmitte der Nachbar- bzw. Ringkachel), damit der Auftrag erreichbar bleibt.
    internal static void Standort(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Arbeitsstandpunkt";
        int vorher = verstoesse.Count;
        float ts = 32f;   // Welt-Karte (TileMap-Konstruktor)

        void Quelle(string fall, Resource rohstoff, FoodSource? art)
        {
            var w = new Welt();
            var dorf = w.Dorfbewohner().First();
            // Eine Quelle in der Nähe des Dorfbewohners (höchstens 10 Kacheln),
            // sonst ist der Hinlauf länger als der Ablauf läuft.
            var startZelle = w.Map.WorldToGrid(dorf.Position);
            Tile k = null;
            for (int x = 0; x < w.Map.Width && k == null; x++)
                for (int y = 0; y < w.Map.Height && k == null; y++)
                {
                    var t = w.Map.GetTile(x, y);
                    if (t is { } t2 && t2.ResourceAmount > 0
                        && t2.ResourceType == rohstoff
                        && (art == null || t2.Food == art)
                        && Math.Abs(x - startZelle.X) + Math.Abs(y - startZelle.Y) <= 10)
                        k = t;
                }
            if (k == null)
            {
                Console.WriteLine($"  --  {wer}: keine {fall} in 10 Kacheln - Fall übersprungen");
                return;
            }

            // Der Dorfbewohner startet 3 Kacheln entfernt, wie ein Klick den Auftrag
            // gibt, und läuft an — die Arbeit beginnt, sobald er ankommt.
            var start = w.FreieKachel(dorf, 3);
            dorf.Position = start * ts + new Vector2(ts / 2, ts / 2);
            dorf.Job = new GatherJob(0, rohstoff, new CorePosition((int)k.X, (int)k.Y));
            w.Call("FollowJob", dorf);
            w.LaufeBis(() => dorf.State == UnitState.Gathering, 20f);
            if (dorf.State != UnitState.Gathering)
            {
                verstoesse.Add($"{wer}: {fall} - beginnt in 20 s nicht mit der Arbeit ({dorf.State}, {dorf.Job?.Phase})");
                return;
            }

            var mitte = new Vector2(k.X * ts + ts / 2, k.Y * ts + ts / 2);
            float dist = Vector2.Distance(dorf.Position, mitte) / ts;
            // Seitliche Standzelle: halbe Kachel (0.50), diagonale: 0.25 * Wurzel 2 ~ 0.71.
            // Der Test kann die Diagonale nicht verlässlich erkennen (der Standpunkt liegt
            // auf dem Kachelrand), daher ein gemeinsames Fenster:
            if (dist > 0.78f)
                verstoesse.Add($"{wer}: {fall} - steht {dist:0.00} Kacheln entfernt (Target {dorf.TargetPosition}, Pos {dorf.Position}, Mitte {mitte}) - soll bei höchstens einer halben Kachel ankommen");
            else if (dist < 0.40f)
                verstoesse.Add($"{wer}: {fall} - steht nur {dist:0.00} Kacheln entfernt - soll etwa eine halbe Kachel Abstand halten");
            else
                Console.WriteLine($"  ok  {wer}: {fall} - arbeitet in {dist:0.00} Kacheln Abstand an der {fall} (halbe Kachel seitlich, ~0.71 diagonal)");
        }

        Quelle("Beere", Resource.Food, FoodSource.Berries);
        Quelle("Baum", Resource.Wood, null);
        Quelle("Stein", Resource.Stone, null);

        // Am Gebäude: eine viertel Kachel von der Wand, nicht die frühere halbe.
        {
            var w = new Welt();
            var arbeiter = w.Dorfbewohner().First();
            w.Waehle(new List<Unit> { arbeiter });
            var platz = w.Bauplatz(BuildingType.House, arbeiter, 3);
            w.Call("PlaceBuilding", BuildingType.House, platz);
            var haus = w.Map.Buildings.Last();
            w.LaufeBis(() => arbeiter.State == UnitState.Building, 20f);
            if (arbeiter.State != UnitState.Building)
            {
                verstoesse.Add($"{wer}: Haus - arbeitet in 20 s noch nicht ({arbeiter.State}, Baustelle {haus?.IsComplete})");
                return;
            }
            // Abstand zum Grundflächen-Rechteck, in Kacheln (Eckstandzelle: 0.25 * Wurzel 2)
            float px = arbeiter.Position.X / ts, py = arbeiter.Position.Y / ts;
            float dx = MathF.Max(MathF.Max(haus.X - px, 0f), px - (haus.X + haus.Width));
            float dy = MathF.Max(MathF.Max(haus.Y - py, 0f), py - (haus.Y + haus.Height));
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist > 0.41f)
                verstoesse.Add($"{wer}: Haus - steht {dist:0.00} Kacheln von der Wand entfernt - soll bei höchstens einer viertel Kachel ankommen");
            else if (dist < 0.15f)
                verstoesse.Add($"{wer}: Haus - steht nur {dist:0.00} Kacheln von der Wand entfernt - soll etwa eine viertel Kachel Abstand halten");
            else
                Console.WriteLine($"  ok  {wer}: Haus - arbeitet in {dist:0.00} Kacheln Abstand an der Wand");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: alle Abstände stimmen");
    }

    // C5d: Haus A angefangen, dann wird derselbe Dorfbewohner an Haus B gesetzt. Ist B
    // fertig, baut er A von selbst zu Ende.
    internal static void Weiterbauen(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        var v = w.Dorfbewohner().First();
        w.Waehle(new List<Unit> { v });
        var platzA = w.Bauplatz(BuildingType.House, v, 3);
        w.Call("PlaceBuilding", BuildingType.House, platzA);
        var a = w.Map.Buildings.Last();
        w.LaufeBis(() => a.Construction.Progress > 0.3f, 30f);

        var platzB = w.Bauplatz(BuildingType.House, v, 5, nahAn: platzA, hoechstens: 7);
        w.Call("PlaceBuilding", BuildingType.House, platzB);
        var b = w.Map.Buildings.Last();
        string wer = $"Karte {karte}, Weiterbauen";
        if (v.BuildSite != b)
        {
            verstoesse.Add($"{wer}: der Dorfbewohner wechselt nicht zur neuen Baustelle");
            return;
        }
        float stand = a.Construction.Progress;
        w.LaufeBis(() => b.IsComplete, 60f);
        if (!b.IsComplete)
        {
            verstoesse.Add($"{wer}: Haus B nach 60 s nicht fertig");
            return;
        }
        float t = w.LaufeBis(() => a.IsComplete, 60f);
        if (!a.IsComplete)
            verstoesse.Add($"{wer}: liegengebliebenes Haus A bleibt bei {a.Construction.Progress * 100:0} % stehen ({v.State})");
        else
            Console.WriteLine($"  ok  {wer}: A lag bei {stand * 100:0} %, nach B {t:0.0} s später fertig");
    }
}
