using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using CorePosition = AoE.Core.Entities.Position;
using GatherJob = AoE.Core.Economy.GatherJob;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Arbeitsklang: ein arbeitender Dorfbewohner klingt genau dann, wenn sein Werkzeug in der
    // Animation aufschlägt (StrikeLanded im Takt von SwingAngle) - der Holzfäller mit der Axt, der
    // Bauarbeiter mit dem Hammer; welches Geräusch, hängt an Rohstoff und Quelle (WorkSoundFor).
    // Hörweite und Stereo-Lage rechnet SoundMix aus dem Bildausschnitt.
    internal static void Arbeitsklang(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Arbeitsklang";
        int vorher = verstoesse.Count;
        const float DT = 1f / 60f;
        var gathering = AoE.Core.Economy.GatherPhase.Gathering;
        float Rate(string werkzeug)
        {
            const BindingFlags S = BindingFlags.NonPublic | BindingFlags.Static;
            var typ = typeof(RTSGameplayScreen);
            var stile = (System.Collections.IDictionary)(typ.GetField("ToolStyles", S)?.GetValue(null)
                ?? throw new InvalidOperationException("Feld RTSGameplayScreen.ToolStyles nicht gefunden - umbenannt?"));
            var stil = stile[Enum.Parse(typ.GetNestedType("Tool", BindingFlags.NonPublic)!, werkzeug)]!;
            return (float)stil.GetType().GetProperty("Rate")!.GetValue(stil)!;
        }

        if (karte == 1)
        {
            // Der Aufschlag: dort, wo t * rate eine ganze Zahl erreicht
            bool Schlag(float t, float dt, float rate) => (bool)Statisch("StrikeLanded", t, dt, rate);
            if (!Schlag(2.01f, 0.02f, 1f))
                verstoesse.Add($"{wer}: StrikeLanded(2,01; 0,02; 1) ist false - zwischen 1,99 und 2,01 schlägt das Werkzeug auf");
            if (Schlag(2.5f, 0.02f, 1f))
                verstoesse.Add($"{wer}: StrikeLanded(2,5; 0,02; 1) ist true - mitten im Takt schlägt nichts auf");
            if (Schlag(2.01f, 0f, 1f))
                verstoesse.Add($"{wer}: StrikeLanded mit dt 0 ist true");
            if (!Schlag(0.63f, 0.02f, 1.6f))
                verstoesse.Add($"{wer}: StrikeLanded(0,63; 0,02; 1,6) ist false - bei 1,6 Schlägen je Sekunde trifft er bei 0,625 auf");
            foreach (var rate in new[] { 0.9f, 1f, 1.3f, 1.6f })
            {
                const float t0 = 0.37f;
                int zahl = Enumerable.Range(1, 600).Count(i => Schlag(t0 + i * DT, DT, rate));
                int soll = (int)MathF.Floor((t0 + 600 * DT) * rate) - (int)MathF.Floor(t0 * rate);
                if (Math.Abs(zahl - soll) > 1)
                    verstoesse.Add($"{wer}: in 10 s bei {rate} Schlägen je Sekunde {zahl} Aufschläge, erwartet {soll}");
            }

            // Hörweite und Lage: Ausschnitt 800 x 600 Weltpixel, Ausklingen über 256 px
            float breite = (float)(typeof(RTSGameplayScreen).GetField("SOUND_PAN_WIDTH", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)
                ?? throw new InvalidOperationException("Konstante RTSGameplayScreen.SOUND_PAN_WIDTH nicht gefunden - umbenannt?"));
            (float, float) Mix(float x, float y, float x0 = 0, float y0 = 0, float x1 = 800, float y1 = 600)
                => ((float, float))Statisch("SoundMix", new Vector2(x, y), new Vector2(x0, y0), new Vector2(x1, y1), 256f);
            void ErwarteMix(string fall, (float, float) ist, float lautstaerke, float lage)
            {
                if (Math.Abs(ist.Item1 - lautstaerke) > 0.01f || Math.Abs(ist.Item2 - lage) > 0.01f)
                    verstoesse.Add($"{wer}: SoundMix {fall}: Lautstärke {ist.Item1:0.00}, Lage {ist.Item2:0.00} - erwartet {lautstaerke:0.00}, {lage:0.00}");
            }
            ErwarteMix("in der Bildmitte", Mix(400, 300), 1f, 0f);
            ErwarteMix("am linken Rand", Mix(0, 300), 1f, -breite);
            ErwarteMix("am rechten Rand", Mix(800, 300), 1f, breite);
            ErwarteMix("halb rechts", Mix(600, 300), 1f, breite / 2f);
            ErwarteMix("128 px rechts neben dem Bild", Mix(928, 300), 0.5f, breite);
            ErwarteMix("128 px über dem Bild", Mix(400, -128), 0.5f, 0f);
            ErwarteMix("schräg vor der Ecke oben links (96 und 72 px)", Mix(-96, -72), 1f - 120f / 256f, -breite);
            ErwarteMix("weit rechts außerhalb", Mix(1100, 300), 0f, breite);
            ErwarteMix("bei einem Ausschnitt ohne Breite", Mix(100, 100, 100, 100, 100, 100), 1f, 0f);
        }

        // Ein Klick sammelt nur an erkundeten Kacheln, und zu Beginn ist kein Baum erkundet -
        // wie bei den Türen sieht dieser Ablauf die ganze Karte
        TileMap.TestNoFog = true;
        try
        {
            var w = new Welt();
            w.Set("cameraZoom", 1f);
            w.Set("cameraPosition", Vector2.Zero);
            var log = new List<(string Name, Vector2 Position)>();
            w.Set("SoundLog", log);
            int gesehen = 0;
            bool Laeuft(Unit u)
            {
                var bewegung = (System.Collections.IDictionary)w.Get("_unitMotion");
                if (!bewegung.Contains(u))
                    return false;
                var m = bewegung[u]!;
                return (float)m.GetType().GetField("MovingFor")!.GetValue(m)! > 0f;
            }
            // Ein Bild wie in Update: Spiellogik, Bewegung, dann die Werkzeugschläge
            void Bild(Action danach = null)
            {
                w.LaufeBis(() => false, DT);
                w.Call("UpdateUnitMotion", DT);
                w.Call("UpdateWorkSounds", DT);
                danach?.Invoke();
                gesehen = log.Count;
            }
            // Neue Geräusche dieses Bilds mit dem Namen name: Ort bei u und im Takt der Animation?
            int abseits = 0, ausDemTakt = 0;
            void PruefeSchlaege(string name, Unit u, float rate)
            {
                foreach (var e in log.Skip(gesehen).Where(e => e.Name == name))
                {
                    if (Vector2.Distance(e.Position, u.Position) > 1f)
                        abseits++;
                    float phase = ((float)w.Get("animationTime") + (u.GetHashCode() & 0xFF) / 40f) * rate % 1f;
                    if (phase > rate * DT + 0.001f)
                        ausDemTakt++;
                }
            }

            // Ein Holzfäller am nächsten Baum
            var holz = w.Dorfbewohner().First();
            var start = w.Map.WorldToGrid(holz.Position);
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
            w.Waehle(new List<Unit> { holz });
            w.Linksklick(w.Map.GridToWorld(baum ?? throw new InvalidOperationException("kein Wald")));
            for (int i = 0; i < 40 * 60 && holz.Job?.Phase != gathering; i++)
                Bild();
            if (holz.Job?.Phase != gathering)
            {
                verstoesse.Add($"{wer}: Testaufbau - der Holzfäller erreicht in 40 s keinen Baum ({holz.State})");
                return;
            }
            float axtRate = Rate("Axe");
            log.Clear();
            gesehen = 0;
            int hackt = 0;
            for (int i = 0; i < 6 * 60; i++)
                Bild(() =>
                {
                    if (holz.Job?.Phase == gathering && !Laeuft(holz))
                        hackt++;
                    PruefeSchlaege("axt", holz, axtRate);
                });
            int axt = log.Count(e => e.Name == "axt");
            if (hackt < 3 * 60)
                verstoesse.Add($"{wer}: Testaufbau - der Holzfäller hackt in 6 s nur {hackt / 60f:0.0} s");
            else if (Math.Abs(axt - hackt / 60f * axtRate) > 2f)
                verstoesse.Add($"{wer}: der Holzfäller hackt {hackt / 60f:0.0} s bei {axtRate} Schlägen je Sekunde - {axt} Axtschläge zu hören");
            if (log.Any(e => e.Name != "axt"))
                verstoesse.Add($"{wer}: außer dem Holzfäller arbeitet niemand - trotzdem zu hören: {string.Join(", ", log.Where(e => e.Name != "axt").Select(e => e.Name).Distinct())}");

            // Ein Bauarbeiter am Haus; der Holzfäller hört auf
            holz.Job = null;
            holz.Path.Clear();
            holz.State = UnitState.Idle;
            var bauer = w.Dorfbewohner().Skip(1).First();
            w.Waehle(new List<Unit> { bauer });
            var platz = w.Bauplatz(BuildingType.House, bauer, 3);
            w.Call("PlaceBuilding", BuildingType.House, platz);
            var haus = w.Map.Buildings.Last();
            float hammerRate = Rate("Hammer");
            log.Clear();
            gesehen = 0;
            int baut = 0;
            for (int i = 0; i < 90 * 60 && !haus.IsComplete; i++)
                Bild(() =>
                {
                    if (bauer.State == UnitState.Building && !Laeuft(bauer))
                        baut++;
                    PruefeSchlaege("hammer", bauer, hammerRate);
                });
            int hammer = log.Count(e => e.Name == "hammer");
            if (!haus.IsComplete || baut < 3 * 60)
                verstoesse.Add($"{wer}: Testaufbau - das Haus wird in 90 s nicht fertig oder er baut nur {baut / 60f:0.0} s");
            else if (Math.Abs(hammer - baut / 60f * hammerRate) > 2f)
                verstoesse.Add($"{wer}: der Bauarbeiter baut {baut / 60f:0.0} s bei {hammerRate} Schlägen je Sekunde - {hammer} Hammerschläge zu hören");
            if (log.Any(e => e.Name != "hammer"))
                verstoesse.Add($"{wer}: nur der Bauarbeiter arbeitet - trotzdem zu hören: {string.Join(", ", log.Where(e => e.Name != "hammer").Select(e => e.Name).Distinct())}");
            log.Clear();
            gesehen = 0;
            for (int i = 0; i < 3 * 60; i++)
                Bild();
            if (log.Count > 0)
                verstoesse.Add($"{wer}: das Haus ist fertig, niemand arbeitet - trotzdem zu hören: {string.Join(", ", log.Select(e => e.Name).Distinct())}");
            if (abseits > 0)
                verstoesse.Add($"{wer}: {abseits} Werkzeugschläge erklingen nicht am Platz des Arbeiters");
            if (ausDemTakt > 0)
                verstoesse.Add($"{wer}: {ausDemTakt} Werkzeugschläge nicht im Takt der Animation (Aufschlag am Ende des Takts, animationTime wie in DrawVillager)");

            // Welches Geräusch zu welcher Arbeit (WorkSoundFor)
            var dorf = w.Dorfbewohner().Last();
            var welt = (AoE.Core.Economy.IGatherWorld)w.Get("gatherWorld");
            void ErwarteKlang(Unit u, string arbeit, string soll)
            {
                var ist = (string)w.Call("WorkSoundFor", u);
                if (ist != soll)
                    verstoesse.Add($"{wer}: {arbeit} klingt {(ist == null ? "nicht" : $"nach {ist}")}, erwartet {soll ?? "Stille"}");
            }
            Tile Kachel(Func<Tile, bool> passt)
            {
                for (int x = 0; x < w.Map.Width; x++)
                    for (int y = 0; y < w.Map.Height; y++)
                        if (w.Map.GetTile(x, y) is { } k && k.ResourceAmount > 0 && passt(k))
                            return k;
                return null;
            }
            dorf.Job = null;
            dorf.State = UnitState.Idle;
            ErwarteKlang(dorf, "ein untätiger Dorfbewohner", null);
            dorf.State = UnitState.Building;
            ErwarteKlang(dorf, "ein Dorfbewohner am Bau", "hammer");
            dorf.State = UnitState.Gathering;
            w.Map.PlantCrop(1, 1, 3);
            foreach (var (fall, rohstoff, quelle, soll) in new (string, Resource, FoodSource?, string)[]
                     {
                         ("Holz", Resource.Wood, null, "axt"), ("Stein", Resource.Stone, null, "spitzhacke"),
                         ("Gold", Resource.Gold, null, "spitzhacke"), ("dem Feld", Resource.Food, FoodSource.Farm, "erde"),
                         ("dem Beerenbusch", Resource.Food, FoodSource.Berries, "rascheln"),
                         ("dem Fischgrund", Resource.Food, FoodSource.Fish, null),
                     })
            {
                var k = Kachel(t => quelle == null ? t.ResourceType == rohstoff : t.Food == quelle);
                if (k == null)
                    continue;   // nicht jede Karte hat Beeren oder Fische
                var job = new GatherJob(0, rohstoff, new CorePosition(k.X, k.Y));
                dorf.Job = job;
                ErwarteKlang(dorf, $"der Weg zu {fall}", null);
                job.Arrive(welt);
                if (job.Phase != gathering)
                {
                    verstoesse.Add($"{wer}: Testaufbau - an {fall} ({k.X},{k.Y}) beginnt die Sammelphase nicht ({job.Phase})");
                    continue;
                }
                ErwarteKlang(dorf, $"die Arbeit an {fall}", soll);
            }
            var miliz = NeueEinheit(w, UnitType.Militia, 0, w.FreieKachel(dorf, 3));
            miliz.State = UnitState.Building;
            ErwarteKlang(miliz, "eine Miliz im Zustand Building", null);

            if (verstoesse.Count == vorher)
                Console.WriteLine($"  ok  {wer}: {axt} Axtschläge in {hackt / 60f:0.0} s, {hammer} Hammerschläge in {baut / 60f:0.0} s, im Takt und am Platz; danach still; Geräusch je Arbeit stimmt");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }
}
