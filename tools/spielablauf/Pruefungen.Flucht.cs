using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // B1 (Nutzer 2026-11-08: „Dorfbewohner hören auf zu Arbeiten nach einem Angriff.
    // Dorfbewohner sollten flüchten nicht angreifen da sie keine Krieger sind. Ist der
    // Angriff vorbei müssen sie wieder die Arbeit aufnehmen wo sie vorher dran waren und
    // das selbständig.“): ein von einer feindlichen Einheit getroffener Dorfbewohner flieht
    // statt sich zu wehren, merkt sich seine Baustelle, kehrt nach dem Angriff von selbst
    // zu ihr zurück — und ein neuer Befehl beendet die Flucht und die gemerkte Arbeit.
    internal static void Flucht(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Flucht";
        int vorher = verstoesse.Count;
        var w = new Welt();
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        int T = w.Map.TileSize;

        var frei = (int x, int y) => w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
            && string.IsNullOrEmpty(t.Building) && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y));
        var freie = () => Enumerable.Range(0, w.Map.Width)
            .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
            .Where(c => frei((int)c.X, (int)c.Y));
        var neu = (UnitType typ, Vector2 kachel) =>
        {
            var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, 0);
            u.TargetPosition = u.Position;
            u.State = UnitState.Idle;
            w.P1.AddUnit(u);
            return u;
        };
        var neuFoe = (UnitType typ, Vector2 kachel) =>
        {
            var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, 1);
            u.TargetPosition = u.Position;
            u.State = UnitState.Idle;
            w.P2.AddUnit(u);
            return u;
        };
        // wie im Spiel rechnet auch der Gegner seine Sicht von seiner Basis aus
        void lauf(Func<bool> bedingung, float sekunden)
            => w.LaufeBis(() => { w.Map.UpdateFogOfWarForPlayer(1, w.Map.Units); return bedingung(); }, sekunden);

        // CanPlace verlangt erkannte Kacheln (IsTileExplored) — im Freiraum liegt
        // Nebel, also aus (wie Anlegen und Jagd); danach wieder an
        TileMap.TestNoFog = true;
        try
        {
            // Freiraum weit von beiden Startdörfern, damit K6 und die Dorfsicht nicht mitmischen
            if (Freiraum(w, 12f) is not { } start)
            {
                Console.WriteLine($"      {wer}: kein Platz 12 Kacheln von den Startdörfern - übersprungen");
                return;   // keine Karte mit offenem Platz — überspringen
            }
            var dorf = neu(UnitType.Villager, freie()
                .OrderBy(c => Vector2.Distance(w.Map.GridToWorld(c), start)).First());

            // Eine Baustelle für den Dorfbewohner
            var hausPlatz = freie()
                .Where(c => Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) >= 2f * T && Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) <= 6f * T)
                .OrderBy(c => Vector2.Distance(w.Map.GridToWorld(c), dorf.Position))
                .Select(c => (Vector2?)c)
                .FirstOrDefault(c => c != null && (bool)w.Call("CanPlace", BuildingType.House, c.Value));
            if (hausPlatz == null)
            {
                Console.WriteLine($"      {wer}: kein Haus-Bauplatz 2–6 Kacheln frei - übersprungen");
                return;   // kein Bauplatz in der Nähe — überspringen
            }
            w.Waehle(new List<Unit> { dorf });
            w.Call("PlaceBuilding", BuildingType.House, hausPlatz.Value);
            var haus = w.Map.Buildings.Last(b => b.OwnerId == 0);
            lauf(() => dorf.State == UnitState.Building, 20f);
            if (dorf.State != UnitState.Building)
            {
                string hud = (string)w.Get("hudMessage") ?? "";
                bool gebaut = w.Map.Buildings.Any(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.House);
                Console.WriteLine($"      {wer}: [DIAG] kein Bau: dorf {dorf.State} @ {w.Map.WorldToGrid(dorf.Position)}, Haus vorhanden? {gebaut}, HUD „{hud}“");
                verstoesse.Add($"{wer}: der Dorfbewohner beginnt in 20 s nicht zu bauen ({dorf.State}) - Aufbau nicht möglich");
                return;
            }

            // Der Angreifer läuft aus 3 Kacheln auf den Bausoldaten zu
            var angreiferKachel = freie()
                .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) / T - 3))
                .Select(c => (Vector2?)c)
                .FirstOrDefault(c => c != null && w.Map.FindPath(w.Map.GridToWorld(c.Value), dorf.Position).Count > 0);
            if (angreiferKachel == null)
            {
                Console.WriteLine($"      {wer}: kein Angreifer-Platz mit Weg zum Bausoldaten - übersprungen");
                return;   // kein Anmarschweg — überspringen
            }
            var angreifer = neuFoe(UnitType.Militia, angreiferKachel.Value);
            w.Call("AttackUnit", new List<Unit> { angreifer }, dorf);
            if (angreifer.UnitTarget != dorf)
            {
                Console.WriteLine($"      {wer}: kein Anmarschweg für den Angreifer - übersprungen");
                return;   // kein Anmarschweg — überspringen
            }
            // Der Treffer und die Flucht müssen im selben Bild gemessen werden:
            // ist die Bedrohung vorbei, nimmt der Dorfbewohner die Arbeit von selbst
            // wieder auf (und das ist ja genau, was der Nutzer will)
            lauf(() => dorf.Health < dorf.MaxHealth && (bool)w.Call("IsFleeing", dorf), 30f);
            if (dorf.Health >= dorf.MaxHealth)
            {
                verstoesse.Add($"{wer}: der Dorfbewohner wird in 30 s nicht getroffen (Angreifer {angreifer.State} @ {w.Map.WorldToGrid(angreifer.Position)})");
                return;
            }
            if (!(bool)w.Call("IsFleeing", dorf))
            {
                string hud = (string)w.Get("hudMessage") ?? "";
                Console.WriteLine($"      {wer}: [DIAG] nach dem Treffer: dorf {dorf.State} @ {w.Map.WorldToGrid(dorf.Position)}, ResumeSite {(dorf.ResumeSite != null ? "gesetzt" : "leer")}, angreifer {angreifer.State} @ {w.Map.WorldToGrid(angreifer.Position)} (Ziel {angreifer.UnitTarget?.Name ?? "leer"}), HUD „{hud}“");
                verstoesse.Add($"{wer}: nach dem Treffer flieht der Dorfbewohner nicht ({dorf.State}, Ziel {dorf.UnitTarget?.Name})");
                return;
            }
            if (dorf.UnitTarget != null)
                verstoesse.Add($"{wer}: der fliehende Dorfbewohner wehrt sich ({dorf.UnitTarget?.Name}) - er ist kein Krieger");
            if (dorf.Job != null || dorf.BuildSite != null)
                verstoesse.Add($"{wer}: der fliehende Dorfbewohner hat noch einen Auftrag (Job {dorf.Job?.Resource}, Baustelle {haus.Construction.Progress:P0})");
            if (dorf.ResumeSite != haus)
                verstoesse.Add($"{wer}: die Arbeit ist nicht gemerkt (ResumeSite {(dorf.ResumeSite != null ? "gesetzt" : "leer")})");
            if (dorf.Path.Count > 0 && Vector2.Dot(dorf.TargetPosition - dorf.Position, dorf.Position - angreifer.Position) < 0f)
                verstoesse.Add($"{wer}: der Fluchtpunkt ({w.Map.WorldToGrid(dorf.TargetPosition)}) liegt nicht weg vom Angreifer ({w.Map.WorldToGrid(angreifer.Position)})");
            Console.WriteLine($"  ok  {wer}: der getroffene Dorfbewohner flieht statt zu kämpfen und merkt sich das Bau-Haus");

            // 2) Ist der Angreifer tot, geht die Arbeit von selbst weiter, wo sie stand
            //    (die Flucht hält, solange die Bedroht-Prüfung der Flucht-Logik sie hält)
            w.Call("DestroyUnit", angreifer);
            lauf(() => dorf.BuildSite == haus || dorf.Job != null, 30f);
            if (dorf.BuildSite != haus && dorf.Job == null)
                verstoesse.Add($"{wer}: nach dem Angriff kehrt der Dorfbewohner nicht von selbst zu seiner Arbeit zurück ({dorf.State})");
            else if ((bool)w.Call("IsFleeing", dorf))
                verstoesse.Add($"{wer}: der Flucht-Zustand bleibt nach der Rückkehr an die Arbeit hängen");
            else
                Console.WriteLine($"  ok  {wer}: ist der Angreifer tot, kehrt der Dorfbewohner von selbst zum Haus zurück ({dorf.State})");

            // 4) Zweiter Angriff: die Flucht beginnt wieder — und ein neuer Befehl beendet sie
            var angreifer2Kachel = freie()
                .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) / T - 3))
                .Select(c => (Vector2?)c)
                .FirstOrDefault(c => c != null && w.Map.FindPath(w.Map.GridToWorld(c.Value), dorf.Position).Count > 0);
            if (angreifer2Kachel == null)
            {
                Console.WriteLine($"      {wer}: kein zweiter Angreifer-Platz mit Weg - übersprungen");
                return;   // kein Anmarschweg — überspringen
            }
            var angreifer2 = neuFoe(UnitType.Militia, angreifer2Kachel.Value);
            w.Call("AttackUnit", new List<Unit> { angreifer2 }, dorf);
            if (angreifer2.UnitTarget == dorf)
            {
                int hpVorher = dorf.Health;   // vom ersten Angriff her unter Maximalwert
                lauf(() => dorf.Health < hpVorher && (bool)w.Call("IsFleeing", dorf), 30f);
                if (dorf.Health >= hpVorher)
                {
                    Console.WriteLine($"      {wer}: zweiter Angreifer trifft in 30 s nicht ({angreifer2.State} @ {w.Map.WorldToGrid(angreifer2.Position)}) - übersprungen");
                    return;   // Angreifer kam nicht heran — überspringen
                }
                if ((bool)w.Call("IsFleeing", dorf))
                {
                    var ziel = freie()
                        .Where(c => Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) >= 5f * T && Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) <= 9f * T)
                        .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) / T - 7))
                        .Select(c => (Vector2?)c)
                        .FirstOrDefault(c => c != null && w.Map.FindPath(dorf.Position, w.Map.GridToWorld(c.Value)).Count > 0);
                    if (ziel != null)
                    {
                        w.Call("IssueCommand", 0, new List<Unit> { dorf }, ziel.Value);
                        if ((bool)w.Call("IsFleeing", dorf))
                            verstoesse.Add($"{wer}: der neue Laufbefehl beendet die Flucht nicht ({dorf.State})");
                        if (dorf.BuildSite != null || dorf.ResumeSite != null)
                            verstoesse.Add($"{wer}: die gemerkte Arbeit überlebt den neuen Befehl (Baustelle {(dorf.BuildSite != null ? "gesetzt" : "leer")})");
                        else if (dorf.Path.Count > 0)
                            Console.WriteLine($"  ok  {wer}: ein neuer Befehl beendet die Flucht, der Dorfbewohner gehorcht ({dorf.State})");
                    }
                }
                else
                {
                    Console.WriteLine($"      {wer}: [DIAG] 2. Treffer: dorf {dorf.State} @ {w.Map.WorldToGrid(dorf.Position)} (HP {dorf.Health}/{dorf.MaxHealth}, BuildSite {(dorf.BuildSite != null ? "gesetzt" : "leer")}, ResumeSite {(dorf.ResumeSite != null ? "gesetzt" : "leer")}); angreifer2 {angreifer2.State} @ {w.Map.WorldToGrid(angreifer2.Position)} (Ziel {angreifer2.UnitTarget?.Name ?? "leer"})");
                    verstoesse.Add($"{wer}: beim zweiten Treffer flieht der Dorfbewohner nicht ({dorf.State})");
                }
            }
            w.Call("DestroyUnit", angreifer2);

            if (verstoesse.Count == vorher)
                Console.WriteLine($"  ok  {wer}: alles nach Nutzerwille (2026-11-08)");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }
}
