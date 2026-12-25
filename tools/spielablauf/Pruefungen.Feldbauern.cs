using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Feldbauern (Nutzer 2026-11-01: "Felder können aktuell von fast unbegrenzter Anzahl an
    // dorfbewohner bearbeitet werden. Eigentlich sollte nur so viele Dorfbewohner wie Anzahl
    // Kacheln das Feld darstellen bearbeitet werden können"): je Feldkachel arbeitet ein Bauer.
    // Zwölf auf ein 3×3-Feld geschickt: neun bekommen je eine eigene Kachel, drei keinen Auftrag
    // und eine Meldung; beim Ernten teilen sich nie zwei eine Kachel; wer seine Kachel abgeerntet
    // hat, geht auf eine freie; ein neues Feld mit zehn Erbauern und eine fertige Mühle neben
    // einem Feld verteilen ebenso; die Quellensuche (auch die der KI) überspringt belegte Kacheln.
    internal static void Feldbauern(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Feldbauern";
        int vorher = verstoesse.Count;
        Welt w = null;
        List<Unit> dorf = null;

        void Aufbau()
        {
            w = new Welt();
            dorf = w.Dorfbewohner().ToList();
            foreach (var d in dorf)
            {
                d.Job = null;
                d.BuildSite = null;
                d.Path.Clear();
                d.State = UnitState.Idle;
            }
        }
        // So viele untätige Dorfbewohner, aufgefüllt mit neuen beim Dorf
        List<Unit> Bauern(int anzahl)
        {
            while (dorf.Count < anzahl)
            {
                var c = w.FreieKachel(dorf[0], 3);
                var u = w.Map.AddUnit(UnitType.Villager, (int)c.X, (int)c.Y, 0);
                w.P1.AddUnit(u);
                dorf.Add(u);
            }
            return dorf.Take(anzahl).ToList();
        }
        bool ImFeld(Unit u, Vector2 feld) => u.Job is { } j && j.Phase != AoE.Core.Economy.GatherPhase.Done
            && j.Source.X >= feld.X && j.Source.X < feld.X + 3 && j.Source.Y >= feld.Y && j.Source.Y < feld.Y + 3;
        int Kacheln(IEnumerable<Unit> bauern) => bauern.Select(u => (u.Job.Source.X, u.Job.Source.Y)).Distinct().Count();
        // Eine Feldkachel mit zwei laufenden Nahrungsaufträgen, oder null
        string Doppelt() => w.Map.Units
            .Where(u => u.Job is { } j && j.Phase != AoE.Core.Economy.GatherPhase.Done && j.Resource == Resource.Food
                        && w.Map.GetTile(j.Source.X, j.Source.Y) is { Farm: true })
            .GroupBy(u => (u.Job.Source.X, u.Job.Source.Y))
            .Where(g => g.Count() > 1)
            .Select(g => $"({g.Key.X},{g.Key.Y}) mit {g.Count()}")
            .FirstOrDefault();
        string Meldung() => w.Get("hudMessage") as string ?? "";

        // Ohne Nebel - im erkundeten Startgebiet ist kaum Platz für 3×3-Felder
        TileMap.TestNoFog = true;
        try
        {
        // 1. Zwölf Dorfbewohner werden auf die Mitte eines 3×3-Felds geschickt
        Aufbau();
        var feld = w.Bauplatz(BuildingType.Farm, dorf[0], 5);
        w.Map.PlantCrop((int)feld.X, (int)feld.Y, 3);
        var mitte = feld + new Vector2(1, 1);
        var zwoelf = Bauern(12);
        w.Set("hudMessage", null);
        w.Waehle(zwoelf);
        w.Call("IssueCommand", mitte);
        var imFeld = zwoelf.Where(u => ImFeld(u, feld)).ToList();
        var ohne = zwoelf.Where(u => !ImFeld(u, feld)).ToList();
        if (imFeld.Count != 9 || Kacheln(imFeld) != 9)
            verstoesse.Add($"{wer}: zwölf Dorfbewohner aufs 3×3-Feld geschickt - {imFeld.Count} bearbeiten es, auf {(imFeld.Count > 0 ? Kacheln(imFeld) : 0)} Kacheln; erwartet neun auf neun Kacheln");
        if (ohne.Any(u => u.Job != null))
            verstoesse.Add($"{wer}: die überzähligen Dorfbewohner haben trotzdem einen Sammelauftrag ({ohne.Count(u => u.Job != null)} von {ohne.Count})");
        if (!Meldung().Contains("voll"))
            verstoesse.Add($"{wer}: für die überzähligen Dorfbewohner keine Meldung (Leiste: '{Meldung()}')");
        if (!imFeld.Any(u => u.Job.Source.X == (int)mitte.X && u.Job.Source.Y == (int)mitte.Y))
            verstoesse.Add($"{wer}: die angeklickte Kachel bearbeitet keiner");

        // Die Quellensuche (Kachel leer, Mühle fertig, KI) findet auf dem vollen Feld nichts
        var gw = (TileMapGatherWorld)w.Get("gatherWorld");
        if (gw.FindNearestSource(new AoE.Core.Entities.Position((int)mitte.X, (int)mitte.Y), Resource.Food, 1) is { } quelle
            && w.Map.GetTile(quelle.X, quelle.Y) is { Farm: true })
            verstoesse.Add($"{wer}: die Quellensuche liefert auf dem vollen Feld die belegte Kachel ({quelle.X},{quelle.Y})");

        // Wer seine Kachel bearbeitet und noch einmal draufgeschickt wird, behält sie
        if (imFeld.Count > 0)
        {
            var einer = imFeld[0];
            var seine = einer.Job.Source;
            w.Waehle(new List<Unit> { einer });
            w.Call("IssueCommand", new Vector2(seine.X, seine.Y));
            if (einer.Job == null || einer.Job.Source.X != seine.X || einer.Job.Source.Y != seine.Y)
                verstoesse.Add($"{wer}: ein Bauer, noch einmal auf seine eigene Kachel geschickt, verliert sie ({(einer.Job == null ? "kein Auftrag" : $"jetzt ({einer.Job.Source.X},{einer.Job.Source.Y})")})");
        }

        // 60 s Ernte: nie zwei auf einer Kachel, und die Nahrung kommt an
        int nahrungVor = w.P1.Resources[Resource.Food];
        string doppelt = null;
        w.LaufeBis(() =>
        {
            doppelt ??= Doppelt();
            return false;
        }, 60f);
        if (doppelt != null)
            verstoesse.Add($"{wer}: beim Ernten arbeiten zwei auf derselben Feldkachel: {doppelt}");
        if (w.P1.Resources[Resource.Food] <= nahrungVor)
            verstoesse.Add($"{wer}: nach 60 s Ernte keine Nahrung abgeliefert ({nahrungVor} → {w.P1.Resources[Resource.Food]})");

        // 2. Wer seine Kachel abgeerntet hat, nimmt eine freie desselben Felds - keine belegte
        Aufbau();
        var feld2 = w.Bauplatz(BuildingType.Farm, dorf[0], 5);
        w.Map.PlantCrop((int)feld2.X, (int)feld2.Y, 3);
        var drei = Bauern(3);
        w.Waehle(drei);
        w.Call("IssueCommand", feld2 + new Vector2(1, 1));
        var a = drei[0];
        w.LaufeBis(() => a.State == UnitState.Gathering, 40f);
        if (a.State != UnitState.Gathering || !ImFeld(a, feld2))
            verstoesse.Add($"{wer}: Testaufbau - der Bauer erntet nicht ({a.State})");
        else
        {
            var alt = a.Job.Source;
            w.Map.GetTile(alt.X, alt.Y).ResourceAmount = 1;    // gleich abgeerntet
            doppelt = null;
            w.LaufeBis(() =>
            {
                doppelt ??= Doppelt();
                return a.Job == null || a.Job.Source.X != alt.X || a.Job.Source.Y != alt.Y;
            }, 15f);
            var andere = drei.Skip(1).Where(u => u.Job != null).Select(u => (u.Job.Source.X, u.Job.Source.Y)).ToList();
            if (a.Job == null || (a.Job.Source.X == alt.X && a.Job.Source.Y == alt.Y))
                verstoesse.Add($"{wer}: Kachel abgeerntet - der Bauer zieht nicht weiter ({a.State})");
            else if (!ImFeld(a, feld2))
                verstoesse.Add($"{wer}: Kachel abgeerntet - der Bauer verlässt das Feld, obwohl dort Kacheln frei sind (jetzt ({a.Job.Source.X},{a.Job.Source.Y}))");
            else if (andere.Contains((a.Job.Source.X, a.Job.Source.Y)))
                verstoesse.Add($"{wer}: Kachel abgeerntet - der Bauer geht auf die Kachel eines anderen ({a.Job.Source.X},{a.Job.Source.Y})");
            if (doppelt != null)
                verstoesse.Add($"{wer}: nach dem Abernten arbeiten zwei auf derselben Feldkachel: {doppelt}");
        }

        // 3. Ein neues Feld, angelegt mit zehn Erbauern: neun Kacheln, neun Bauern
        Aufbau();
        var zehn = Bauern(10);
        var feld3 = w.Bauplatz(BuildingType.Farm, dorf[0], 5);
        w.Set("hudMessage", null);
        if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Farm, feld3, zehn))
            verstoesse.Add($"{wer}: Testaufbau - das Feld bei ({feld3.X},{feld3.Y}) lässt sich nicht anlegen");
        else
        {
            var neun = zehn.Where(u => ImFeld(u, feld3)).ToList();
            if (neun.Count != 9 || Kacheln(neun) != 9)
                verstoesse.Add($"{wer}: neues Feld mit zehn Erbauern - {neun.Count} bearbeiten es, auf {(neun.Count > 0 ? Kacheln(neun) : 0)} Kacheln; erwartet neun auf neun");
            if (zehn.Count(u => u.Job != null) != 9)
                verstoesse.Add($"{wer}: neues Feld mit zehn Erbauern - {zehn.Count(u => u.Job != null)} haben einen Sammelauftrag, erwartet neun");
            if (!Meldung().Contains("voll"))
                verstoesse.Add($"{wer}: neues Feld mit zehn Erbauern - keine Meldung für den zehnten (Leiste: '{Meldung()}')");
        }

        // 4. Eine Mühle neben einem Feld wird fertig: ihre vier Erbauer ernten je eine eigene Kachel
        Aufbau();
        var vier = Bauern(4);
        var feld4 = w.Bauplatz(BuildingType.Farm, dorf[0], 5);
        w.Map.PlantCrop((int)feld4.X, (int)feld4.Y, 3);
        var muehlePlatz = w.Bauplatz(BuildingType.Mill, dorf[0], 5, nahAn: feld4 + new Vector2(1, 1), hoechstens: 3.5f);
        if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Mill, muehlePlatz, vier))
            verstoesse.Add($"{wer}: Testaufbau - die Mühle bei ({muehlePlatz.X},{muehlePlatz.Y}) lässt sich nicht setzen");
        else
        {
            var muehle = w.Map.Buildings.Last(b => b.Core.BuildingType == BuildingType.Mill);
            w.Call("FinishConstruction", muehle);
            var aufFeld = vier.Where(u => u.Job is { } j && w.Map.GetTile(j.Source.X, j.Source.Y) is { Farm: true }).ToList();
            if (aufFeld.Count == 0)
                Console.WriteLine($"  --  {wer}: nächste Nahrung der Mühle ist kein Feld (Beeren oder Tiere näher) - Fall übersprungen");
            else if (Kacheln(aufFeld) != aufFeld.Count)
                verstoesse.Add($"{wer}: Mühle fertig - {aufFeld.Count} Erbauer ernten auf nur {Kacheln(aufFeld)} Feldkacheln; erwartet je eine eigene");
        }

        }
        finally
        {
            TileMap.TestNoFog = false;
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: zwölf aufs Feld - neun auf neun Kacheln, drei ohne Auftrag mit Meldung; eigene Kachel bleibt; 60 s nie zwei auf einer Kachel; abgeerntet - freie Kachel desselben Felds; neues Feld mit zehn - neun Bauern; Mühle verteilt; Quellensuche überspringt Belegtes");
    }
}
