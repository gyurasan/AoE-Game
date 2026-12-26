using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Simulation;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using CorePosition = AoE.Core.Entities.Position;
using GatherJob = AoE.Core.Economy.GatherJob;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Blick (J1, J2): die Figuren zeigen sich nur von der Seite. Sie blicken zur Seite,
    // in die sie gehen - fast senkrecht zur Seite ihres Ziels -, und bei der Arbeit zu
    // dem, woran sie arbeiten. Dafür stellen sich Dorfbewohner neben Quelle und Baustelle
    // bevorzugt seitlich statt darüber oder darunter, und Schafe und Wild machen kaum
    // rein senkrechte Schritte. Entstanden am 2026-10-05: der Nutzer sah Figuren, die nicht
    // in Laufrichtung blickten; eine Messung fand Dorfbewohner, die genau über ihrem Baum
    // standen und mit der Axt zur Seite ins Leere schlugen.
    internal static void Blick(List<string> verstoesse)
    {
        const string wer = "Blick";
        int vorher = verstoesse.Count;
        void Soll(bool ok, string was)
        {
            if (!ok) verstoesse.Add($"{wer}: {was}");
        }

        // Die Regel selbst
        Soll(Gait.FacingLeft(new Vector2(-1f, 0.2f), Vector2.Zero, false), "nach links gehend blickt sie nicht nach links");
        Soll(!Gait.FacingLeft(new Vector2(1f, -0.5f), new Vector2(-50f, 0f), true), "nach rechts gehend blickt sie zum Ziel statt in Laufrichtung");
        Soll(Gait.FacingLeft(new Vector2(0.1f, 1f), new Vector2(-40f, 200f), false), "fast senkrecht gehend blickt sie nicht zur Seite ihres Ziels (links)");
        Soll(!Gait.FacingLeft(new Vector2(-0.1f, -1f), new Vector2(40f, -200f), true), "fast senkrecht gehend blickt sie nicht zur Seite ihres Ziels (rechts)");
        Soll(Gait.FacingLeft(new Vector2(0f, 1f), new Vector2(5f, 100f), true) && !Gait.FacingLeft(new Vector2(0f, 1f), new Vector2(5f, 100f), false),
             "liegt das Ziel genau darunter, ändert sich die Blickrichtung");
        Soll(Gait.FacingLeft(Vector2.Zero, new Vector2(-20f, 0f), false), "im Stand blickt sie nicht zu ihrer Arbeit links");
        Soll(Gait.FacingLeft(Vector2.Zero, Vector2.Zero, true) && !Gait.FacingLeft(Vector2.Zero, Vector2.Zero, false),
             "ohne Bewegung und Ziel ändert sich die Blickrichtung");

        bool Links(Welt w, Unit u)
        {
            var m = ((System.Collections.IDictionary)w.Get("_unitMotion"))[u]!;
            return (bool)m.GetType().GetField("FacingLeft")!.GetValue(m)!;
        }

        // Gehen in alle Richtungen
        {
            var w = new Welt();
            var v = w.Dorfbewohner().First();
            w.Waehle(new List<Unit> { v });
            int seitlich = 0, seitlichFalsch = 0, senkrecht = 0, senkrechtRichtig = 0;
            var rng = new Random(11);
            for (int lauf = 0; lauf < 16; lauf++)
            {
                var hier = w.Map.WorldToGrid(v.Position);
                float winkel = lauf * MathF.Tau / 16f + (float)rng.NextDouble() * 0.3f;
                var wunsch = hier + new Vector2(MathF.Cos(winkel), MathF.Sin(winkel)) * (5 + rng.Next(6));
                var ziel = Enumerable.Range(0, w.Map.Width).SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
                    .Where(c => w.Map.IsWalkable((int)c.X, (int)c.Y) && w.Map.GetTile((int)c.X, (int)c.Y).ResourceType == null)
                    .OrderBy(c => Vector2.Distance(c, wunsch)).First();
                var endpunkt = w.Map.GridToWorld(ziel);
                w.Linksklick(endpunkt);
                var zuletzt = v.Position;
                w.LaufeBis(() =>
                {
                    w.Call("UpdateUnitMotion", 1f / 60f);
                    var d = v.Position - zuletzt;
                    zuletzt = v.Position;
                    if (d.Length() < 0.01f) return v.State == UnitState.Idle;
                    bool links = Links(w, v);
                    if (MathF.Abs(d.X) > 0.3f * d.Length())
                    {
                        seitlich++;
                        if ((d.X < 0) != links) seitlichFalsch++;
                    }
                    else if (MathF.Abs(endpunkt.X - v.Position.X) > 8f)
                    {
                        senkrecht++;
                        if ((endpunkt.X < v.Position.X) == links) senkrechtRichtig++;
                    }
                    return v.State == UnitState.Idle;
                }, 60);
            }
            Soll(seitlich > 100 && seitlichFalsch == 0, $"seitwärts gehend {seitlichFalsch} von {seitlich} Bildern mit falscher Blickrichtung");
            Soll(senkrecht == 0 || senkrechtRichtig >= 0.95f * senkrecht,
                 $"fast senkrecht gehend blickt er nur in {senkrechtRichtig} von {senkrecht} Bildern zur Seite seines Ziels");
            if (verstoesse.Count == vorher)
                Console.WriteLine($"  ok  {wer}: Gehen - seitwärts {seitlich} Bilder richtig, fast senkrecht {senkrechtRichtig} von {senkrecht} zur Seite des Ziels");
        }

        // Arbeit an Holz, Stein und Gold: seitlich neben der Quelle, Blick zu ihr
        int arbeiten = 0, darueber = 0;
        for (int karte = 1; karte <= 3; karte++)
        {
            foreach (var res in new[] { Resource.Wood, Resource.Stone, Resource.Gold })
            {
                var w = new Welt();
                var v = w.Dorfbewohner().First();
                var start = w.Map.WorldToGrid(v.Position);
                var quellen = Enumerable.Range(0, w.Map.Width).SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => (x, y)))
                    .Where(p => w.Map.GetTile(p.x, p.y) is { } t && t.ResourceType == res && t.ResourceAmount > 0)
                    .OrderBy(p => Vector2.Distance(new Vector2(p.x, p.y), start)).ToList();
                if (quellen.Count == 0) continue;
                var q = quellen[0];
                // Direkt als Auftrag: ein Klick sammelt nur an schon erkundeten Kacheln
                v.Job = new GatherJob(0, res, new CorePosition(q.x, q.y));
                w.Call("FollowJob", v);
                w.LaufeBis(() => { w.Call("UpdateUnitMotion", 1f / 60f); return v.Job?.Phase == AoE.Core.Economy.GatherPhase.Gathering; }, 60);
                if (v.Job?.Phase != AoE.Core.Economy.GatherPhase.Gathering) continue;
                for (int i = 0; i < 30; i++) w.Call("UpdateUnitMotion", 1f / 60f);
                var quelle = v.Job.Source;
                bool seiteFrei = w.Map.IsWalkable(quelle.X - 1, quelle.Y) || w.Map.IsWalkable(quelle.X + 1, quelle.Y)
                                 || Enumerable.Range(-1, 3).Any(dy => w.Map.IsWalkable(quelle.X - 1, quelle.Y + dy) || w.Map.IsWalkable(quelle.X + 1, quelle.Y + dy));
                arbeiten++;
                // Seitliche Position: maßgeblich ist der waagrechte Weltpixelabstand zur
                // Kachelmitte der Quelle, nicht die Kachel, die WorldToGrid meldet.
                if (MathF.Abs(v.Position.X - (quelle.X * 32 + 16)) < 8f)
                {
                    darueber++;
                    Soll(!seiteFrei, $"{res}: steht genau über/unter der Quelle ({quelle.X},{quelle.Y}), obwohl daneben Platz ist");
                }
                else
                {
                    float qx = quelle.X * 32 + 16;
                    Soll((qx < v.Position.X) == Links(w, v), $"{res}: arbeitet an ({quelle.X},{quelle.Y}) und blickt von ihr weg");
                }
            }
        }
        Soll(arbeiten >= 6, $"nur {arbeiten} Sammelaufträge kamen zustande");

        // Am Bau: Blick zur Baustelle
        {
            var w = new Welt();
            var v = w.Dorfbewohner().First();
            var platz = w.Bauplatz(BuildingType.House, v, 6);
            w.Waehle(new List<Unit> { v });
            w.Call("PlaceBuilding", BuildingType.House, platz);
            w.LaufeBis(() => { w.Call("UpdateUnitMotion", 1f / 60f); return v.State == UnitState.Building; }, 60);
            for (int i = 0; i < 30; i++) w.Call("UpdateUnitMotion", 1f / 60f);
            if (v.State == UnitState.Building && v.BuildSite is { } site)
            {
                float mitte = (site.X + site.Width / 2f) * 32f;
                if (MathF.Abs(mitte - v.Position.X) > 8f)
                    Soll((mitte < v.Position.X) == Links(w, v), "baut und blickt von der Baustelle weg");
                Soll(WorldToGridX(w, v) < site.X || WorldToGridX(w, v) >= site.X + site.Width,
                     "steht über oder unter der Baustelle, obwohl ihre Seiten frei sind");
            }
            else
                Soll(false, "der Bauauftrag kam nicht zustande");
        }

        // Schafe und Wild: kaum rein senkrechte Schritte, Blick in Schrittrichtung
        {
            var w = new Welt();
            int schritte = 0, senkrecht = 0, falsch = 0;
            var lage = new Dictionary<WildAnimal, (int x, int y)>();
            w.LaufeBis(() =>
            {
                for (int x = 0; x < w.Map.Width; x++)
                    for (int y = 0; y < w.Map.Height; y++)
                    {
                        var tile = w.Map.GetTile(x, y);
                        var tier = tile?.Animal;
                        if (tier == null || tier.Slaughtered) continue;
                        if (lage.TryGetValue(tier, out var alt) && alt != (x, y))
                        {
                            schritte++;
                            int dx = x - alt.x;
                            if (dx == 0) senkrecht++;
                            else if ((dx < 0) != tier.FacingLeft) falsch++;
                        }
                        lage[tier] = (x, y);
                    }
                return false;
            }, 90);
            Soll(schritte >= 30, $"in 90 s nur {schritte} Tierschritte");
            Soll(falsch == 0, $"{falsch} von {schritte} Tierschritten mit falscher Blickrichtung");
            Soll(senkrecht <= 0.1f * schritte, $"{senkrecht} von {schritte} Tierschritten rein senkrecht - dabei zeigt das Tier die Seite");
            if (falsch == 0)
                Console.WriteLine($"  ok  {wer}: Tiere - {schritte} Schritte, {senkrecht} rein senkrecht, alle in Blickrichtung");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Arbeit ({arbeiten} Aufträge, {darueber} genau über/unter der Quelle, wo seitlich kein Platz war), Bau - Blick zur Arbeit");
    }

    internal static int WorldToGridX(Welt w, Unit u) => (int)w.Map.WorldToGrid(u.Position).X;
}
