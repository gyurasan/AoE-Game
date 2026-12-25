using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Verteidigung (K6, Nutzer 2026-10-11: "Zudem sollten Soldaten jemanden, der das Dorfzentrum
    // angreift, automatisch angreifen"): greift ein Gegner ein Stadtzentrum an, greifen ihn die
    // untätigen Soldaten seines Besitzers in der Nähe von selbst an - auf beiden Seiten.
    // Dorfbewohner nicht, Soldaten weit draußen nicht, und wer gerade einen Befehl ausführt,
    // bleibt dabei.
    internal static void Verteidigung(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Verteidigung";
        int vorher = verstoesse.Count;
        var w = new Welt();
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        var dorf = w.Dorfbewohner().ToList();
        int T = w.Map.TileSize;

        bool Frei(int x, int y) => w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
            && string.IsNullOrEmpty(t.Building) && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y));
        Unit Neu(UnitType typ, int besitzer, Vector2 kachel)
        {
            var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
            (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
            return u;
        }
        Vector2 Mitte(Building b) => new Vector2((b.X + b.Width / 2f) * T, (b.Y + b.Height / 2f) * T);
        // Eine freie Kachel, deren Mitte etwa abstand Kacheln von der Mitte des Gebäudes liegt
        Vector2 Kachel(Building b, float abstand) => Enumerable.Range(0, w.Map.Width)
            .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
            .Where(c => Frei((int)c.X, (int)c.Y))
            .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), Mitte(b)) / T - abstand))
            .First();
        string Ziel(Unit u, Unit feind) => u.UnitTarget == feind ? "Angreifer" : u.UnitTarget == null ? $"nichts ({u.State})" : "anderes";

        var tc = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
        var wachen = new List<Unit> { Neu(UnitType.Militia, 0, Kachel(tc, 5)), Neu(UnitType.Militia, 0, Kachel(tc, 5)),
                                      Neu(UnitType.Archer, 0, Kachel(tc, 6)) };
        var laeufer = Neu(UnitType.Militia, 0, Kachel(tc, 5));
        var fern = Neu(UnitType.Militia, 0, Kachel(tc, 24));
        var feind = Neu(UnitType.Militia, 1, Kachel(tc, 4));
        // Die Dorfbewohner stehen untätig herum - verteidigen sollen sie trotzdem nicht
        foreach (var d in dorf)
        {
            d.Job = null;
            d.BuildSite = null;
            d.Path.Clear();
            d.State = UnitState.Idle;
        }

        w.Call("AttackBuilding", new List<Unit> { feind }, tc);
        // Verteidigt wird erst, wenn der Gegner zuschlägt - nicht schon, während er anrückt;
        // sonst liefen die Wachen jedem entgegen, der irgendwo aufs Stadtzentrum zuhält.
        // Ausnahme Sichtkontakt (2026-11-01): wem er in die Sichtweite kam, der greift ihn an.
        var gesehen = new HashSet<Unit>();
        bool zuFrueh = false;
        w.LaufeBis(() =>
        {
            foreach (var u in wachen)
                if (Vector2.Distance(u.Position, feind.Position) <= (u.Core.Stats.VisionRange + 0.5f) * T)
                    gesehen.Add(u);
            if (feind.State != UnitState.Attacking && wachen.Any(u => u.UnitTarget == feind && !gesehen.Contains(u)))
                zuFrueh = true;
            return feind.State == UnitState.Attacking;
        }, 40f);
        if (feind.State != UnitState.Attacking)
        {
            verstoesse.Add($"{wer}: Testaufbau - der Gegner kommt nicht ans Stadtzentrum ({feind.State})");
            return;
        }
        if (zuFrueh)
            verstoesse.Add($"{wer}: Wachen, die ihn nie in Sichtweite hatten, greifen an, während der Gegner noch zum Stadtzentrum läuft - erst, wenn er zuschlägt");

        // Ein Soldat mit Laufbefehl bleibt dabei
        w.Waehle(new List<Unit> { laeufer });
        w.Linksklick(w.Map.GridToWorld(Kachel(tc, 14)));
        if (laeufer.State != UnitState.Moving)
            verstoesse.Add($"{wer}: Testaufbau - der Läufer läuft nicht ({laeufer.State})");

        float zeit = w.LaufeBis(() => wachen.All(u => u.UnitTarget == feind), 3f);
        if (!wachen.All(u => u.UnitTarget == feind))
            verstoesse.Add($"{wer}: {zeit:0.0} s nach Beginn des Angriffs aufs Stadtzentrum - untätige Soldaten 5 bis 6 Kacheln davon: {string.Join(", ", wachen.Select(u => Ziel(u, feind)))}; erwartet alle den Angreifer");
        if (laeufer.UnitTarget != null)
            verstoesse.Add($"{wer}: ein Soldat mit Laufbefehl lässt ihn für die Verteidigung fallen");
        if (fern.UnitTarget != null)
            verstoesse.Add($"{wer}: ein Soldat 24 Kacheln vom Stadtzentrum kommt zur Verteidigung");
        if (dorf.Any(d => d.UnitTarget != null))
            verstoesse.Add($"{wer}: {dorf.Count(d => d.UnitTarget != null)} Dorfbewohner verteidigen - nur Soldaten sollen es");

        float kampf = w.LaufeBis(() => !w.Map.Units.Contains(feind), 60f);
        if (w.Map.Units.Contains(feind))
            verstoesse.Add($"{wer}: der Angreifer steht nach {kampf:0} s Verteidigung noch ({feind.Health}/{feind.MaxHealth} LP)");
        if (!w.Map.Buildings.Contains(tc))
            verstoesse.Add($"{wer}: das Stadtzentrum ist gefallen");

        // Zwei Angreifer von zwei Seiten: jeder Verteidiger nimmt den, der ihm am nächsten steht
        Vector2 Naechste(Vector2 wunsch) => Enumerable.Range(0, w.Map.Width)
            .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
            .Where(c => Frei((int)c.X, (int)c.Y))
            .OrderBy(c => Vector2.Distance(c, wunsch))
            .First();
        var feindA = Neu(UnitType.Militia, 1, Naechste(new Vector2(tc.X + tc.Width + 2, tc.Y + 1)));
        var feindB = Neu(UnitType.Militia, 1, Naechste(new Vector2(tc.X + 1, tc.Y + tc.Height + 2)));
        w.Call("AttackBuilding", new List<Unit> { feindA, feindB }, tc);
        w.LaufeBis(() => feindA.State == UnitState.Attacking && feindB.State == UnitState.Attacking, 40f);
        if (feindA.State != UnitState.Attacking || feindB.State != UnitState.Attacking)
            verstoesse.Add($"{wer}: Testaufbau - die zwei Gegner kommen nicht ans Stadtzentrum ({feindA.State}, {feindB.State})");
        else if (Vector2.Distance(feindA.Position, feindB.Position) < 2 * T)
            verstoesse.Add($"{wer}: Testaufbau - die zwei Gegner stehen nur {Vector2.Distance(feindA.Position, feindB.Position):0} px auseinander");
        else
        {
            // Je eine frische Wache dicht neben jedem Angreifer
            var wacheA = Neu(UnitType.Militia, 0, w.Map.WorldToGrid(feindA.Position));
            wacheA.Position = feindA.Position + new Vector2(3, 0);
            var wacheB = Neu(UnitType.Militia, 0, w.Map.WorldToGrid(feindB.Position));
            wacheB.Position = feindB.Position + new Vector2(3, 0);
            w.LaufeBis(() => wacheA.UnitTarget != null && wacheB.UnitTarget != null, 2f);
            string Wer(Unit u) => u.UnitTarget == feindA ? "A" : u.UnitTarget == feindB ? "B" : "nichts";
            if (wacheA.UnitTarget != feindA || wacheB.UnitTarget != feindB)
                verstoesse.Add($"{wer}: zwei Angreifer A und B, je eine Wache daneben - die Wache bei A nimmt {Wer(wacheA)}, die bei B {Wer(wacheB)}; erwartet jede den ihr nächsten");
        }

        // Auf der Gegenseite gilt dasselbe
        var tc2 = w.Map.Buildings.First(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.TownCenter);
        var wache2 = Neu(UnitType.Militia, 1, Kachel(tc2, 5));
        var angreifer = Neu(UnitType.Militia, 0, Kachel(tc2, 4));
        w.Call("AttackBuilding", new List<Unit> { angreifer }, tc2);
        w.LaufeBis(() => angreifer.State == UnitState.Attacking, 40f);
        if (angreifer.State != UnitState.Attacking)
            verstoesse.Add($"{wer}: Testaufbau - der eigene Angreifer kommt nicht ans gegnerische Stadtzentrum ({angreifer.State})");
        else
        {
            w.LaufeBis(() => wache2.UnitTarget == angreifer, 3f);
            if (wache2.UnitTarget != angreifer)
                verstoesse.Add($"{wer}: ein untätiger Soldat des Gegners verteidigt sein Stadtzentrum nicht ({Ziel(wache2, angreifer)})");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: drei Wachen greifen nach {zeit:0.0} s an, Läufer, ferner Soldat und Dorfbewohner nicht; Angreifer nach {kampf:0.0} s besiegt; der Gegner verteidigt ebenso");
    }
}
