using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Angriff (K2): mit Dorfbewohnern ausgewählt wählt ein Linksklick auf ein erkundetes
    // fremdes Gebäude den Angriff. Sie laufen hin, schlagen alle 2 s zu, die Gebäudestärke
    // sinkt sichtbar, bei 0 ist das Gebäude weg und seine Kacheln sind wieder frei. Eigene
    // Gebäude greift man so nicht an, und ein neuer Befehl bricht den Angriff ab.
    internal static void Angriff(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Angriff";
        int vorher = verstoesse.Count;
        var w = new Welt();
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        var dorf = w.Dorfbewohner().ToList();
        int T = w.Map.TileSize;
        Vector2 Mitte(Building b) => new Vector2((b.X + b.Width / 2f) * T, (b.Y + b.Height / 2f) * T);
        var buildings = w.Map.Buildings;

        // Ein fremdes Haus in der Nähe, erkundet
        var platz = w.Bauplatz(BuildingType.House, dorf[0], 6);
        var haus = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 1, 2);
        w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
        if (!w.Map.IsTileExplored(haus.X, haus.Y, 0))
        {
            verstoesse.Add($"{wer}: Testaufbau - fremdes Haus nicht erkundet");
            return;
        }
        int voll = haus.Health;

        w.Waehle(dorf);
        w.Linksklick(Mitte(haus));
        if (dorf.Any(u => u.AttackTarget != haus))
            verstoesse.Add($"{wer}: Linksklick aufs fremde Haus - nicht alle greifen an ({string.Join(", ", dorf.Select(u => u.AttackTarget?.Type ?? "nichts"))})");

        w.LaufeBis(() => false, 20f);
        int nach20 = haus.Health;
        if (nach20 >= voll)
            verstoesse.Add($"{wer}: nach 20 s Stärke {nach20}/{voll} - sinkt nicht");
        if (dorf.Count(u => u.State == UnitState.Attacking) < dorf.Count)
            verstoesse.Add($"{wer}: nach 20 s greifen nur {dorf.Count(u => u.State == UnitState.Attacking)} von {dorf.Count} an");
        foreach (var u in dorf)
        {
            float dx = Math.Max(Math.Max(haus.X * T - u.Position.X, 0), u.Position.X - (haus.X + haus.Width) * T);
            float dy = Math.Max(Math.Max(haus.Y * T - u.Position.Y, 0), u.Position.Y - (haus.Y + haus.Height) * T);
            if (MathF.Sqrt(dx * dx + dy * dy) > 0.25f * T)
                verstoesse.Add($"{wer}: ein Angreifer steht {MathF.Sqrt(dx * dx + dy * dy):0} px vom Haus entfernt");
        }
        var status = (string)w.Call("BuildingStatus", haus);
        if (!status.Contains($"{haus.Health}/{voll} LP"))
            verstoesse.Add($"{wer}: Status '{status}' zeigt die gesunkene Stärke nicht");
        w.LaufeBis(() => false, 10f);
        if (haus.Health >= nach20 && buildings.Contains(haus))
            verstoesse.Add($"{wer}: Stärke sinkt nicht weiter ({nach20} -> {haus.Health})");

        float dauer = 30f + w.LaufeBis(() => !buildings.Contains(haus), 200f);
        if (buildings.Contains(haus))
            verstoesse.Add($"{wer}: Haus nach {dauer:0} s noch da ({haus.Health}/{voll})");
        else
        {
            for (int x = haus.X; x < haus.X + haus.Width; x++)
                for (int y = haus.Y; y < haus.Y + haus.Height; y++)
                    if (!w.Map.IsWalkable(x, y) || !string.IsNullOrEmpty(w.Map.GetTile(x, y).Building))
                        verstoesse.Add($"{wer}: Kachel {x},{y} nach der Zerstörung nicht frei");
            if (dorf.Any(u => u.AttackTarget != null || u.State != UnitState.Idle))
                verstoesse.Add($"{wer}: nach der Zerstörung nicht alle untätig ({string.Join(", ", dorf.Select(u => u.State))})");
        }

        // Ein eigenes Gebäude greift ein Linksklick nicht an
        var eigen = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 0, 2);
        int eigenVoll = eigen.Health;
        w.Waehle(dorf);
        w.Linksklick(Mitte(eigen));
        w.LaufeBis(() => false, 10f);
        if (dorf.Any(u => u.AttackTarget != null) || eigen.Health < eigenVoll)
            verstoesse.Add($"{wer}: Linksklick aufs eigene Haus greift es an");

        // Ein neuer Befehl bricht den Angriff ab
        var zweites = w.Map.AddBuilding((int)platz.X + 3, (int)platz.Y, "Haus", 1, 2);
        w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
        if (w.Map.CanPlaceBuilding(zweites.X, zweites.Y, 1) || !buildings.Contains(zweites))
            verstoesse.Add($"{wer}: Testaufbau - zweites Haus nicht gesetzt");
        w.Waehle(dorf);
        w.Linksklick(Mitte(zweites));
        w.LaufeBis(() => false, 3f);
        w.Linksklick(w.Map.GridToWorld(w.FreieKachel(dorf[0], 6)));
        if (dorf.Any(u => u.AttackTarget != null))
            verstoesse.Add($"{wer}: ein Laufbefehl bricht den Angriff nicht ab");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Stärke {voll} -> {nach20} nach 20 s, Haus nach {dauer:0} s zerstört, Kacheln frei; eigenes Haus unberührt, neuer Befehl bricht ab");
    }

    // Kampfbild (K7, Nutzer 2026-10-11: "wieso wippt der Soldat, wenn er einen gegnerischen
    // Dorfbewohner angreift, anstatt wie bei einem Gebäude die Waffe zu schwingen"): wer eine
    // Einheit angreift, schlägt zu wie gegen ein Gebäude (IsStriking) und blickt zu ihr.
    internal static void Kampfbild(List<string> verstoesse)
    {
        const string wer = "Kampfbild";
        int vorher = verstoesse.Count;
        var w = new Welt();
        var dorf = w.Dorfbewohner().ToList();
        bool Schlaegt(Unit u) => (bool)w.Call("IsStriking", u);
        bool Links(Unit u)
        {
            var m = ((System.Collections.IDictionary)w.Get("_unitMotion"))[u]!;
            return (bool)m.GetType().GetField("FacingLeft")!.GetValue(m)!;
        }
        void Bewegung()
        {
            for (int i = 0; i < 30; i++)
                w.Call("UpdateUnitMotion", 1f / 60f);
        }

        // Eine Miliz und, 20 Pixel links von ihr, ein gegnerischer Dorfbewohner
        var platz = w.FreieKachel(dorf[0], 4);
        var miliz = w.Map.AddUnit(UnitType.Militia, (int)platz.X, (int)platz.Y, 0);
        w.P1.AddUnit(miliz);
        var opfer = w.Map.AddUnit(UnitType.Villager, (int)platz.X, (int)platz.Y, 1);
        w.P2.AddUnit(opfer);
        opfer.Position = miliz.Position - new Vector2(20, 0);

        w.Call("AttackUnit", new List<Unit> { miliz }, opfer);
        w.LaufeBis(() => miliz.State == UnitState.Attacking, 5f);
        if (miliz.State != UnitState.Attacking)
        {
            verstoesse.Add($"{wer}: Testaufbau - die Miliz greift den Dorfbewohner nicht an ({miliz.State})");
            return;
        }
        if (!Schlaegt(miliz))
            verstoesse.Add($"{wer}: die Miliz greift einen Dorfbewohner an - IsStriking ist false, sie wippt statt zuzuschlagen");

        // Blick zum Gegner: erst steht er links, dann rechts von ihr
        opfer.Position = miliz.Position - new Vector2(20, 0);
        miliz.Path.Clear();
        Bewegung();
        if (!Links(miliz))
            verstoesse.Add($"{wer}: der angegriffene Dorfbewohner steht links - die Miliz blickt nach rechts");
        opfer.Position = miliz.Position + new Vector2(20, 0);
        Bewegung();
        if (Links(miliz))
            verstoesse.Add($"{wer}: der angegriffene Dorfbewohner steht rechts - die Miliz blickt nach links");

        // Gegen ein Gebäude wie bisher; untätig oder mit totem Ziel nicht
        var fremd = w.Map.Buildings.First(b => b.OwnerId == 1);
        miliz.UnitTarget = null;
        miliz.AttackTarget = fremd;
        if (!Schlaegt(miliz))
            verstoesse.Add($"{wer}: die Miliz greift ein Gebäude an - IsStriking ist false");
        miliz.AttackTarget = null;
        miliz.UnitTarget = opfer;
        miliz.State = UnitState.Idle;
        if (Schlaegt(miliz))
            verstoesse.Add($"{wer}: eine untätige Miliz mit Ziel - IsStriking ist true");
        miliz.State = UnitState.Attacking;
        opfer.State = UnitState.Dead;
        if (Schlaegt(miliz))
            verstoesse.Add($"{wer}: die Miliz greift einen toten Dorfbewohner an - IsStriking ist true");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Schlagbilder gegen Einheit und Gebäude, nicht untätig oder gegen Tote; Blick zum Gegner links und rechts");
    }
}
