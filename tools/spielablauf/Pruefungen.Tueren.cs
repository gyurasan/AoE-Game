using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using AgeProgress = AoE.Core.Economy.AgeProgress;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

static partial class Pruefungen
{
    // Türen (T1): wer abliefert, steht direkt vor der Tür der Abgabestelle - an der
    // Unterkante der Grundfläche, in der Spalte der Tür (DoorFraction, am Bild gemessen),
    // nicht irgendwo im Ring ums Gebäude oder eine Kachel daneben. Ist die Türkachel
    // verstellt, steht er so nah an der Tür wie möglich, mit den Füßen am Gebäude.
    internal static void Tueren(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Türen";
        int vorher = verstoesse.Count;
        const int T = 32;
        var notiz = new List<string>();

        static bool Nimmt(Building g, Resource r) => g.Core.DropOffType switch
        {
            AoE.Core.Entities.ResourceDropOff.TownCenter => true,
            AoE.Core.Entities.ResourceDropOff.Mill => r == Resource.Food,
            AoE.Core.Entities.ResourceDropOff.LumberCamp => r == Resource.Wood,
            AoE.Core.Entities.ResourceDropOff.MiningCamp => r is Resource.Gold or Resource.Stone,
            _ => false,
        };

        static float Abstand(Vector2 p, Building g)
        {
            float dx = Math.Max(Math.Max(g.X * T - p.X, 0), p.X - (g.X + g.Width) * T);
            float dy = Math.Max(Math.Max(g.Y * T - p.Y, 0), p.Y - (g.Y + g.Height) * T);
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        // Wo der Dorfbewohner beim Abliefern steht (sein Ort in dem Bild, in dem die
        // Traglast gutgeschrieben wird) und an welchem Gebäude
        (Vector2 Ort, Building Ziel)? Abgabe(Welt w, Unit u, Resource r, float sekunden)
        {
            int traglast = 0;
            Vector2? ort = null;
            w.LaufeBis(() =>
            {
                int jetzt = u.Job?.Carrying ?? 0;
                if (traglast > 0 && jetzt == 0 && u.Job != null)
                    ort = u.Position;
                traglast = jetzt;
                return ort != null;
            }, sekunden);
            if (ort == null)
                return null;
            var ziel = w.Map.Buildings.Where(g => g.OwnerId == 0 && g.IsComplete && Nimmt(g, r))
                .OrderBy(g => Abstand(ort.Value, g)).First();
            return (ort.Value, ziel);
        }

        void Pruefe(Welt w, string fall, (Vector2 Ort, Building Ziel)? ergebnis, string erwartet)
        {
            if (ergebnis is not { } e)
            {
                verstoesse.Add($"{wer}, {fall}: keine Abgabe beobachtet");
                return;
            }
            var b = e.Ziel;
            if (b.Type != erwartet)
                verstoesse.Add($"{wer}, {fall}: abgeliefert an {b.Type}, erwartet {erwartet}");
            float anteil = (float)w.Call("DoorFraction", b);
            float tuerX = (b.X + anteil * b.Width) * T, kante = (b.Y + b.Height) * T;
            int spalte = Math.Clamp((int)(tuerX / T), b.X, b.X + b.Width - 1);
            if (w.Map.IsWalkable(spalte, b.Y + b.Height))
            {
                if (Math.Abs(e.Ort.X - tuerX) > 0.3f * T)
                    verstoesse.Add($"{wer}, {fall}: steht {e.Ort.X - tuerX:+0;-0} px neben der Tür von {b.Type} (Tür bei x {tuerX:0}, er bei {e.Ort.X:0})");
                if (e.Ort.Y < kante || e.Ort.Y > kante + 0.2f * T)
                    verstoesse.Add($"{wer}, {fall}: steht nicht an der Unterkante von {b.Type} (Kante y {kante:0}, er bei {e.Ort.Y:0})");
            }
            else
            {
                // Ersatz: die begehbare Ringkachel, deren Mitte der Tür am nächsten liegt
                var tuer = new Vector2(tuerX, kante);
                var ersatz = Enumerable.Range(b.X - 1, b.Width + 2)
                    .SelectMany(x => Enumerable.Range(b.Y - 1, b.Height + 2).Select(y => (x, y)))
                    .Where(c => (c.x == b.X - 1 || c.x == b.X + b.Width || c.y == b.Y - 1 || c.y == b.Y + b.Height)
                                && w.Map.IsWalkable(c.x, c.y))
                    .OrderBy(c => Vector2.Distance(w.Map.GridToWorld(new Vector2(c.x, c.y)), tuer))
                    .First();
                if (w.Map.WorldToGrid(e.Ort) != new Vector2(ersatz.x, ersatz.y))
                    verstoesse.Add($"{wer}, {fall}: Türkachel verstellt - steht in Kachel {w.Map.WorldToGrid(e.Ort)}, die der Tür nächste freie ist ({ersatz.x}, {ersatz.y})");
                if (Abstand(e.Ort, b) > 0.2f * T)
                    verstoesse.Add($"{wer}, {fall}: Türkachel verstellt, aber {Abstand(e.Ort, b):0} px vom Gebäude entfernt");
            }
            notiz.Add($"{fall} {e.Ort.X - tuerX:+0;-0}/{e.Ort.Y - kante:0} px");
        }

        // Ein Dorfbewohner holt Holz vom nächsten Wald und bringt es zurück
        Unit Holzholer(Welt w)
        {
            var u = w.Dorfbewohner().First();
            var start = w.Map.WorldToGrid(u.Position);
            Vector2? baum = null;
            float best = float.MaxValue;
            for (int x = 0; x < w.Map.Width; x++)
                for (int y = 0; y < w.Map.Height; y++)
                {
                    var t = w.Map.GetTile(x, y);
                    if (t?.ResourceType != Resource.Wood || t.ResourceAmount <= 0)
                        continue;
                    float d = Vector2.Distance(start, new Vector2(x, y));
                    if (d < best && Enumerable.Range(-1, 3).Any(dx => w.Map.IsWalkable(x + dx, y)))
                    {
                        best = d;
                        baum = new Vector2(x, y);
                    }
                }
            w.Waehle(new List<Unit> { u });
            w.Linksklick(w.Map.GridToWorld(baum ?? throw new InvalidOperationException("kein Wald")));
            return u;
        }

        TileMap.TestNoFog = true;
        try
        {
            // Stadtzentrum, Dunkle Zeit
            var w = new Welt();
            var u = Holzholer(w);
            Pruefe(w, "Stadtzentrum", Abgabe(w, u, Resource.Wood, 120f), "Stadtzentrum");

            // Stadtzentrum, Imperialzeit - dort liegt die Tür woanders
            w = new Welt();
            var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
                ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
            foreach (var r in new[] { Resource.Food, Resource.Gold, Resource.Wood, Resource.Stone })
                w.P1.Resources.Add(r, 20000);
            for (int i = 0; i < 3; i++)
            {
                ages.TryStart(w.P1.Resources);
                ages.Update(1000f);
            }
            u = Holzholer(w);
            Pruefe(w, "Stadtzentrum Imperialzeit", Abgabe(w, u, Resource.Wood, 120f), "Stadtzentrum");

            // Türkachel verstellt: so nah an der Tür wie möglich, am Gebäude
            w = new Welt();
            var tc = w.Map.Buildings.First(g => g.OwnerId == 0 && g.Type == "Stadtzentrum");
            float f = (float)w.Call("DoorFraction", tc);
            int sp = Math.Clamp((int)(tc.X + f * tc.Width), tc.X, tc.X + tc.Width - 1);
            if (w.Map.IsWalkable(sp, tc.Y + tc.Height))
                w.Map.AddBuilding(sp, tc.Y + tc.Height, "Haus", 0, 1);
            u = Holzholer(w);
            Pruefe(w, "Tür verstellt", Abgabe(w, u, Resource.Wood, 120f), "Stadtzentrum");

            // Eingesperrt: wer die Abgabestelle nicht erreichen kann, liefert nicht ab -
            // der Auftrag endet, die Traglast bleibt
            w = new Welt();
            u = Holzholer(w);
            w.LaufeBis(() => u.Job?.Phase == AoE.Core.Economy.GatherPhase.ToDropOff, 120f);
            var zelle = w.Map.WorldToGrid(u.Position);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if ((dx != 0 || dy != 0) && w.Map.IsWalkable((int)zelle.X + dx, (int)zelle.Y + dy))
                        w.Map.AddBuilding((int)zelle.X + dx, (int)zelle.Y + dy, "Haus", 0, 1);
            int holzVorher = w.P1.Resources[Resource.Wood];
            int last = u.Job?.Carrying ?? 0;
            w.Call("FollowJob", u);
            w.LaufeBis(() => false, 10f);
            if (last == 0)
                verstoesse.Add($"{wer}, eingesperrt: Dorfbewohner trug nichts");
            else if (w.P1.Resources[Resource.Wood] != holzVorher)
                verstoesse.Add($"{wer}, eingesperrt: lieferte {w.P1.Resources[Resource.Wood] - holzVorher} Holz ab, obwohl die Abgabestelle nicht erreichbar ist");

            // Holzfällerlager: die Erbauer sammeln danach Holz und liefern dort ab
            w = new Welt();
            var arbeiter = w.Dorfbewohner().ToList();
            w.Waehle(arbeiter);
            var platz = w.Bauplatz(BuildingType.LumberCamp, arbeiter[0], 3, waldImUmkreis: 5);
            w.Call("PlaceBuilding", BuildingType.LumberCamp, platz);
            var lager = w.Map.Buildings.Last();
            w.LaufeBis(() => lager.IsComplete, 60f);
            if (!lager.IsComplete)
                verstoesse.Add($"{wer}: Holzfällerlager nach 60 s nicht fertig");
            else
            {
                // Die Karten sind jedes Mal neu: liegt der Baum näher am Stadtzentrum, liefert
                // der Dorfbewohner zu Recht dort ab. Jede Abgabe prüft die Tür ihres Gebäudes;
                // das Lager kommt dran, sobald er es anläuft
                bool amLager = false;
                for (int i = 0; i < 4 && !amLager; i++)
                {
                    var abgabe = Abgabe(w, arbeiter[0], Resource.Wood, 120f);
                    amLager = abgabe?.Ziel == lager;
                    Pruefe(w, amLager ? "Holzfällerlager" : $"Abgabe {i + 1} am Stadtzentrum", abgabe,
                           amLager ? "Holzfällerlager" : "Stadtzentrum");
                }
                if (!amLager)
                    Console.WriteLine($"  --  {wer}: in vier Abgaben nie am Holzfällerlager - der Wald liegt näher am Stadtzentrum");
            }
        }
        finally
        {
            TileMap.TestNoFog = false;
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: abgeliefert direkt vor der Tür ({string.Join(", ", notiz)})");
    }
}
