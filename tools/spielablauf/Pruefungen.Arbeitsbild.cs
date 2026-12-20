using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using CorePosition = AoE.Core.Entities.Position;
using GatherJob = AoE.Core.Economy.GatherJob;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Arbeitsbewegung (AR1; Nutzer 2026-11-27: „die Dorfbewohner ihre Arme sich nicht bewegen sondern
    // nur das werkzeug“): ein arbeitender Dorfbewohner zeigt die Bilderfolge seiner Arbeit
    // (RTSGameplayScreen.Arbeit, Bilder aus tools/bilder/arbeit.py, seit 2026-12-06 von arbeit_malen.py neu
    // gemalt). Geprüft wird, welche Arbeit zu welchem Zustand und Auftrag gehört (WorkKind, WorkFor), und
    // welches Bild zu welcher Zeit (WorkFrame): Bild 0 genau ab dem Aufschlag, an dem StrikeLanded das
    // Werkzeug klingen lässt, danach alle Bilder der Reihe nach, gleich lang - für die 12 Puppenbilder und
    // die 6 neu gemalten, die nebeneinander laufen, bis alle Arbeiten neu gemalt sind.
    internal static void Arbeitsbild(List<string> verstoesse)
    {
        const string wer = "Arbeitsbild";
        int vorher = verstoesse.Count;
        int Konstante(string name) => (int)(typeof(RTSGameplayScreen).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)
            ?? throw new InvalidOperationException($"Konstante RTSGameplayScreen.{name} nicht gefunden - umbenannt?"));
        if (Konstante("WORK_FRAMES_MAX") != 12)
            verstoesse.Add($"{wer}: WORK_FRAMES_MAX ist nicht 12 (arbeit.json \"bilder\" der Puppe) - längere Folgen würden abgeschnitten");
        if (Konstante("WORK_FRAMES_MIN") != 2)
            verstoesse.Add($"{wer}: WORK_FRAMES_MIN ist nicht 2");

        // Zuordnung: Zustand, gesammelter Rohstoff und Nahrungsquelle -> Arbeit
        string Art(UnitState zustand, Resource? rohstoff, FoodSource quelle)
            => Statisch("WorkKind", zustand, rohstoff, quelle)?.ToString() ?? "keine";
        var faelle = new (UnitState, Resource?, FoodSource, string)[]
        {
            (UnitState.Building, null, FoodSource.None, "Build"),
            (UnitState.Building, Resource.Wood, FoodSource.None, "Build"),        // am Bau zählt der Bau
            (UnitState.Attacking, null, FoodSource.None, "Wood"),                 // er schlägt mit der Axt zu
            (UnitState.Gathering, Resource.Wood, FoodSource.None, "Wood"),
            (UnitState.Gathering, Resource.Stone, FoodSource.None, "Mine"),
            (UnitState.Gathering, Resource.Gold, FoodSource.None, "Mine"),
            (UnitState.Gathering, Resource.Food, FoodSource.Farm, "Harvest"),
            (UnitState.Gathering, Resource.Food, FoodSource.Berries, "Pick"),
            (UnitState.Gathering, Resource.Food, FoodSource.Fish, "Fish"),
            (UnitState.Gathering, Resource.Food, FoodSource.Sheep, "Butcher"),
            (UnitState.Gathering, Resource.Food, FoodSource.Deer, "Butcher"),
            (UnitState.Gathering, Resource.Food, FoodSource.Boar, "Butcher"),
            (UnitState.Gathering, Resource.Food, FoodSource.Rabbit, "Butcher"),
            (UnitState.Gathering, Resource.Food, FoodSource.None, "keine"),       // Quelle schon leer
            (UnitState.Gathering, null, FoodSource.Farm, "keine"),                // sammelt nicht
            (UnitState.Idle, null, FoodSource.None, "keine"),
        };
        foreach (var (zustand, rohstoff, quelle, soll) in faelle)
            if (Art(zustand, rohstoff, quelle) is var ist && ist != soll)
                verstoesse.Add($"{wer}: WorkKind({zustand}, {rohstoff?.ToString() ?? "null"}, {quelle}) = {ist}, erwartet {soll}");

        // WorkFor am lebenden Dorfbewohner: nur in der Sammelphase, Quelle von der Kachel des Auftrags
        var w = new Welt();
        var dorf = w.Dorfbewohner().First();
        string Fuer(Unit u) => w.Call("WorkFor", u)?.ToString() ?? "keine";
        var phase = typeof(GatherJob).GetProperty("Phase")!;
        dorf.State = UnitState.Building;
        dorf.Job = null;
        if (Fuer(dorf) != "Build")
            verstoesse.Add($"{wer}: WorkFor am Bau = {Fuer(dorf)}, erwartet Build");
        dorf.State = UnitState.Gathering;
        var beere = Enumerable.Range(0, w.Map.Width).SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => (x, y)))
            .FirstOrDefault(p => w.Map.GetTile(p.x, p.y)?.Food == FoodSource.Berries);
        dorf.Job = new GatherJob(0, Resource.Food, new CorePosition(beere.x, beere.y));
        if (Fuer(dorf) != "keine")
            verstoesse.Add($"{wer}: WorkFor auf dem Weg zur Quelle = {Fuer(dorf)}, erwartet keine (erst in der Sammelphase)");
        phase.SetValue(dorf.Job, AoE.Core.Economy.GatherPhase.Gathering);
        if (w.Map.GetTile(beere.x, beere.y)?.Food == FoodSource.Berries && Fuer(dorf) != "Pick")
            verstoesse.Add($"{wer}: WorkFor an Beeren ({beere.x}, {beere.y}) = {Fuer(dorf)}, erwartet Pick");
        var soldat = NeueEinheit(w, UnitType.Militia, 0, w.FreieKachel(dorf, 4));
        soldat.State = UnitState.Attacking;
        if (Fuer(soldat) != "keine")
            verstoesse.Add($"{wer}: WorkFor einer Miliz = {Fuer(soldat)}, erwartet keine (nur Dorfbewohner arbeiten)");

        // Das Bild zur Zeit: Bruchteil des Takts mal N, abgerundet - für 12 Puppenbilder und 6 neu gemalte
        var sollwerte = new Dictionary<int, (float t, float rate, int soll)[]>
        {
            [12] = new[] { (0f, 1f, 0), (0.5f, 1f, 6), (0.999f, 1f, 11), (2.04f, 1f, 0),
                           (1.25f, 0.4f, 6), (-0.25f, 1f, 9), (3.2f, 1.6f, 1) },
            [6] = new[] { (0f, 1f, 0), (0.5f, 1f, 3), (0.999f, 1f, 5), (2.04f, 1f, 0),
                          (1.25f, 0.4f, 3), (-0.25f, 1f, 4), (3.2f, 1.6f, 0) },
        };
        foreach (var (N, faelleN) in sollwerte)
        {
            int Bild(float t, float rate) => (int)Statisch("WorkFrame", t, rate, N);
            foreach (var (t, rate, soll) in faelleN)
                if (Bild(t, rate) != soll)
                    verstoesse.Add($"{wer}: WorkFrame({t}, {rate}, {N}) = {Bild(t, rate)}, erwartet {soll}");
            // Im Spieltakt (60 Bilder je Sekunde): wo StrikeLanded klingt, steht Bild 0; über 10 s laufen
            // die Bilder der Reihe nach durch. Gleich lang: fein abgetastet (6000 je Sekunde), sonst
            // schwankt die Zahl je Bild mit dem Raster der 60 Spielbilder (bei 1,6 Schlägen 3 oder 4)
            const float DT = 1f / 60f;
            foreach (var rate in new[] { 0.4f, 0.9f, 1f, 1.3f, 1.6f })
            {
                int zuvor = -1, spruenge = 0, schlaege = 0, ohneNull = 0;
                var zahl = new int[N];
                for (int i = 1; i <= 60000; i++)
                    zahl[Bild(0.37f + i / 6000f, rate)]++;
                for (int i = 1; i <= 600; i++)
                {
                    float t = 0.37f + i * DT;
                    int b = Bild(t, rate);
                    if ((bool)Statisch("StrikeLanded", t, DT, rate))
                    {
                        schlaege++;
                        if (b != 0) ohneNull++;
                    }
                    // ein Schritt weiter oder gleich - nie zurück, nie zwei auf einmal
                    if (zuvor >= 0 && b != zuvor && b != (zuvor + 1) % N)
                        spruenge++;
                    zuvor = b;
                }
                if (ohneNull > 0)
                    verstoesse.Add($"{wer}: bei {rate} Schlägen je Sekunde zeigt der Aufschlag {ohneNull} von {schlaege} Mal nicht Bild 0");
                if (spruenge > 0)
                    verstoesse.Add($"{wer}: bei {rate} Schlägen je Sekunde springen die Bilder {spruenge} Mal (rückwärts oder über ein Bild)");
                // je Takt steht jedes Bild 6000 / (rate * N) Abtastungen; ein angebrochener Takt darf fehlen
                if (zahl.Max() - zahl.Min() > 6000f / (rate * N) + 2)
                    verstoesse.Add($"{wer}: bei {rate} Schlägen je Sekunde ungleich lange Bilder ({string.Join(",", zahl)}, {N} Bilder)");
            }
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: 7 Arbeiten richtig zugeordnet, Bild 0 beim Aufschlag, 12 und 6 Bilder der Reihe nach");
    }
}
