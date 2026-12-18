using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using UnitState = AoE.Core.Entities.UnitState;

/// <summary>
/// Gruppe „kampfbefehl" (2026-12-18, gefunden beim Spielen über die Schnittstelle):
/// - Ein fliehender Dorfbewohner stirbt auch wirklich. Vorher setzte die Flucht den Toten im selben Bild wieder auf
///   „läuft": er rannte mit 0 Lebenspunkten ewig weiter.
/// - Derselbe Angriffsbefehl noch einmal (ungeduldiges Klicken) bricht den Schlag nicht ab. Vorher begann jeder Befehl
///   den Schlagtakt von vorn, und der Gegner verlor keinen Lebenspunkt.
/// </summary>
static class Kampfbefehl
{
    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Kampfbefehl"; int vorher = verstoesse.Count;
        TileMap.TestNoFog = true;
        try
        {
            // --- Untote: der Angreifer steht in der Liste vor dem Dorfbewohner ---
            var w = new Welt(); var m = w.Map; var dorf = w.Dorfbewohner().First();
            Unit Neu(UnitType t, int owner, int abstand) { var c = w.FreieKachel(dorf, abstand); var u = m.AddUnit(t, (int)c.X, (int)c.Y, owner); (owner == 0 ? w.P1 : w.P2).AddUnit(u); return u; }
            var jaeger = new List<Unit> { Neu(UnitType.Cavalry, 0, 5), Neu(UnitType.Cavalry, 0, 6), Neu(UnitType.Archer, 0, 6) };
            var opfer = new List<Unit>(); int untot = 0, tot = 0;
            for (int i = 0; i < 4; i++)
            {
                var v = Neu(UnitType.Villager, 1, 7); opfer.Add(v);
                w.Call("AttackUnit", jaeger, v);
                w.LaufeBis(() => { if (m.Units.Contains(v) && v.Health <= 0) untot++; return !m.Units.Contains(v); }, 45f);
                if (!m.Units.Contains(v)) tot++;
            }
            if (untot > 0) verstoesse.Add($"{wer}: {untot} Bilder lang läuft ein Dorfbewohner mit 0 Lebenspunkten herum");
            if (tot == 0) verstoesse.Add($"{wer}: keiner von {opfer.Count} Dorfbewohnern gefallen - die Prüfung sagt nichts");

            // --- derselbe Befehl alle 0,3 s: gegen eine Einheit und gegen ein Gebäude ---
            w = new Welt(); m = w.Map; dorf = w.Dorfbewohner().First();
            float Schaden(bool oft, bool haus)
            {
                var mann = Neu(UnitType.Militia, 0, 4); Unit ziel = null; Building geb = null;
                if (haus) { var p = w.Bauplatz(BuildingType.House, dorf, 8); geb = m.AddBuilding((int)p.X, (int)p.Y, "Haus", 1, BuildingRules.SizeOf(BuildingType.House)); }
                else { ziel = Neu(UnitType.Cavalry, 1, 5); ziel.State = UnitState.Idle; }
                int Lp() => haus ? geb.Health : ziel.Health;
                void Befehl() { if (haus) w.Call("AttackBuilding", new List<Unit> { mann }, geb); else w.Call("AttackUnit", new List<Unit> { mann }, ziel); }
                int anfang = Lp(); Befehl();
                w.LaufeBis(() => mann.State == UnitState.Attacking, 20f);
                for (int i = 0; i < 40; i++) { mann.Health = mann.MaxHealth; if (oft) Befehl(); w.LaufeBis(() => false, 0.3f); }
                float d = anfang - Lp();
                foreach (var u in new[] { mann, ziel }.Where(u => u != null)) { m.Units.Remove(u); w.P1.RemoveUnit(u); w.P2.RemoveUnit(u); }
                if (geb != null) m.Buildings.Remove(geb);
                return d;
            }
            foreach (bool haus in new[] { false, true })
            {
                float einmal = Schaden(false, haus), oft = Schaden(true, haus); string was = haus ? "ein Haus" : "einen Ritter";
                if (einmal <= 0) verstoesse.Add($"{wer}: ein Befehl gegen {was} macht keinen Schaden - die Prüfung sagt nichts");
                else if (oft < einmal * 0.7f) verstoesse.Add($"{wer}: gegen {was} {oft} Schaden in 12 s bei wiederholtem Befehl, {einmal} bei einem einzigen");
                else if (verstoesse.Count == vorher) Console.WriteLine($"  ok  {wer}: gegen {was} {einmal} Schaden mit einem Befehl, {oft} mit 40 Befehlen; {tot} fliehende Dorfbewohner gefallen, keiner untot");
            }
        }
        finally { TileMap.TestNoFog = false; }
    }
}
