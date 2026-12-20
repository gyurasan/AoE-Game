using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using CorePosition = AoE.Core.Entities.Position;
using GatherJob = AoE.Core.Economy.GatherJob;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Herde (C7t): jedes freie Tier wandert in seinem eigenen Takt - in 60 s zieht
    // mindestens die Hälfte der Schafe und der Rehe weiter, nicht immer dasselbe.
    // Dabei bleibt jedes Tier dasselbe Objekt mit demselben Aussehen, und keines
    // geht verloren oder verdoppelt sich.
    internal static void HerdeZieht(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, Herde zieht";
        int vorher = verstoesse.Count;
        Dictionary<WildAnimal, (int x, int y, int look)> Bestand(FoodSource art)
        {
            var bestand = new Dictionary<WildAnimal, (int x, int y, int look)>();
            for (int x = 0; x < w.Map.Width; x++)
                for (int y = 0; y < w.Map.Height; y++)
                {
                    var t = w.Map.GetTile(x, y)!;
                    if (t.Food != art) continue;
                    if (t.Animal == null)
                        verstoesse.Add($"{wer}: {art} auf ({x}, {y}) hat kein WildAnimal");
                    else if (!bestand.TryAdd(t.Animal, (x, y, t.Animal.Look)))
                        verstoesse.Add($"{wer}: dasselbe Tier steht auf zwei Kacheln");
                }
            return bestand;
        }
        var schafe = Bestand(FoodSource.Sheep);
        var rehe = Bestand(FoodSource.Deer);
        var kaninchen = Bestand(FoodSource.Rabbit);
        var wildschweine = Bestand(FoodSource.Boar);
        w.LaufeBis(() => false, 60f);
        foreach (var (art, quelle, vor) in new[] { ("Schafe", FoodSource.Sheep, schafe), ("Rehe", FoodSource.Deer, rehe),
                                                   ("Kaninchen", FoodSource.Rabbit, kaninchen), ("Wildschweine", FoodSource.Boar, wildschweine) })
        {
            if (vor.Count == 0)
            {
                verstoesse.Add($"{wer}: keine {art} auf der Karte");
                continue;
            }
            var nach = Bestand(quelle);
            if (nach.Count != vor.Count || nach.Keys.Any(k => !vor.ContainsKey(k)))
                verstoesse.Add($"{wer}: {art}: {vor.Count} vorher, {nach.Count} nachher - Tiere verloren oder neu entstanden");
            int gezogen = vor.Count(kv => nach.TryGetValue(kv.Key, out var n) && (n.x, n.y) != (kv.Value.x, kv.Value.y));
            if (gezogen * 2 < vor.Count)
                verstoesse.Add($"{wer}: {art}: nur {gezogen} von {vor.Count} in 60 s weitergezogen - nicht jedes Tier hat seinen Takt");
            if (vor.Any(kv => nach.TryGetValue(kv.Key, out var n) && n.look != kv.Value.look))
                verstoesse.Add($"{wer}: {art}: ein Tier hat beim Wandern sein Aussehen gewechselt");
            if (verstoesse.Count == vorher)
                Console.WriteLine($"  ok  {wer}: {gezogen} von {vor.Count} {art} weitergezogen, jedes bleibt dasselbe Tier");
        }
    }

    // Tierschritt (C7t): ein Schritt dauert TileMap.WILD_STEP_SECONDS. Direkt danach
    // zeigt das Tier zurück auf die Nachbarkachel, von der es kam, und blickt in
    // Schrittrichtung; nach der halben Schrittdauer ist es halb angekommen, und
    // solange es läuft, beginnt es keinen neuen Schritt.
    internal static void TierSchritt(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, Tierschritt";
        int vorher = verstoesse.Count;
        const float schritt = TileMap.WILD_STEP_SECONDS;
        (Tile Kachel, WildAnimal Tier)? Frisch()
        {
            for (int x = 0; x < w.Map.Width; x++)
                for (int y = 0; y < w.Map.Height; y++)
                {
                    var t = w.Map.GetTile(x, y)!;
                    if (t.Animal != null && t.Food.IsWild() && t.Animal.Glide > schritt - 0.02f)
                        return (t, t.Animal);
                }
            return null;
        }
        w.LaufeBis(() => Frisch() != null, 10f);
        var frisch = Frisch();
        if (frisch == null)
        {
            verstoesse.Add($"{wer}: in 10 s hat kein Tier einen Schritt begonnen");
            return;
        }
        var (kachel, tier) = frisch.Value;
        int vonX = tier.FromX, vonY = tier.FromY;
        int radius = Math.Max(MapSettings.Default.SheepWanderRadius, MapSettings.Default.DeerWanderRadius);
        if ((vonX, vonY) == (0, 0) || Math.Abs(vonX) > radius || Math.Abs(vonY) > radius)
            verstoesse.Add($"{wer}: das Tier auf ({kachel.X}, {kachel.Y}) kam angeblich von ({vonX}, {vonY}) - kein Nachbar im Wanderradius");
        var alt = w.Map.GetTile(kachel.X + vonX, kachel.Y + vonY);
        if (alt == null || alt.Animal == tier)
            verstoesse.Add($"{wer}: die alte Kachel ({kachel.X + vonX}, {kachel.Y + vonY}) fehlt oder trägt das Tier noch");
        if (vonX != 0 && tier.FacingLeft != (vonX > 0))
            verstoesse.Add($"{wer}: Schritt um ({-vonX}, {-vonY}), aber das Tier blickt nach {(tier.FacingLeft ? "links" : "rechts")}");

        w.LaufeBis(() => false, schritt / 2f);
        if (kachel.Animal != tier)
            verstoesse.Add($"{wer}: das Tier hat mitten im Schritt einen neuen begonnen");
        else if (Math.Abs(tier.Glide - schritt / 2f) > 0.05f)
            verstoesse.Add($"{wer}: nach der halben Schrittdauer läuft der Schritt noch {tier.Glide:0.00} s statt {schritt / 2f:0.00} s");
        w.LaufeBis(() => false, schritt / 2f + 0.05f);
        if (kachel.Animal == tier && tier.Glide > 0f)
            verstoesse.Add($"{wer}: nach {schritt:0.0} s ist der Schritt nicht zu Ende (noch {tier.Glide:0.00} s)");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Schritt um ({-vonX}, {-vonY}) in {schritt:0.0} s, das Tier blickt in Laufrichtung");
    }

    // Schlachten (C7s): sobald ein Dorfbewohner an einem Schaf bzw. Reh sammelt, ist
    // es geschlachtet - es bleibt liegen, auch wenn er abgezogen wird, und wandert
    // nie mehr weiter. Ein Tier, an dem noch niemand sammelt, ist nicht geschlachtet.
    internal static void Schlachten(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Schlachten";
        int vorher = verstoesse.Count;
        foreach (var (art, name) in new[] { (FoodSource.Sheep, "Schaf"), (FoodSource.Deer, "Reh"),
                                            (FoodSource.Rabbit, "Kaninchen"), (FoodSource.Boar, "Wildschwein") })
        {
            var w = new Welt();
            Tile kachel = null;
            for (int x = 0; x < w.Map.Width && kachel == null; x++)
                for (int y = 0; y < w.Map.Height && kachel == null; y++)
                    if (w.Map.GetTile(x, y) is { Animal: not null } t && t.Food == art)
                        kachel = t;
            if (kachel == null)
            {
                Console.WriteLine($"  --  {wer}: kein {name} auf dieser Karte, übersprungen");
                continue;
            }
            var tier = kachel.Animal;
            if (tier.Slaughtered)
                verstoesse.Add($"{wer}: ein {name}, an dem niemand sammelt, ist schon geschlachtet");
            var v = w.Dorfbewohner().First();
            v.Position = w.Map.GridToWorld(new Vector2(kachel.X, kachel.Y));
            v.Job = new GatherJob(0, Resource.Food, new CorePosition(kachel.X, kachel.Y));
            w.Call("FollowJob", v);
            if (art.MustBeKilled())
            {
                // F11: lebende Rehe und Wildschweine erntet niemand - der Auftrag verfällt,
                // oder das fliehende Tier trägt die Quelle selbst davon. Geschlachtet wird
                // hier keines, das erledigen erst Angriffe (jagd).
                w.LaufeBis(() => v.Job == null || w.Map.GetTile(kachel.X, kachel.Y).Animal != tier, 20f);
                if (v.Job != null && w.Map.GetTile(kachel.X, kachel.Y).Animal == tier)
                    verstoesse.Add($"{wer}: ein Sammelauftrag aufs lebende {name} verfällt nicht (Phase {v.Job.Phase})");
                if (tier.Slaughtered)
                    verstoesse.Add($"{wer}: das lebende {name} wurde geschlachtet, obwohl niemand es erlegt hat");
                continue;
            }
            w.LaufeBis(() => v.Job?.Phase == AoE.Core.Economy.GatherPhase.Gathering, 20f);
            w.LaufeBis(() => false, 0.5f);
            if (v.Job?.Phase != AoE.Core.Economy.GatherPhase.Gathering && !tier.Slaughtered)
            {
                verstoesse.Add($"{wer}: Voraussetzung fehlt - der Dorfbewohner sammelt nicht am {name} (Phase {v.Job?.Phase})");
                continue;
            }
            if (!tier.Slaughtered)
            {
                verstoesse.Add($"{wer}: der Dorfbewohner sammelt am {name}, es ist aber nicht geschlachtet");
                continue;
            }
            // Dorfbewohner abziehen: das Fleisch bleibt liegen
            v.Job = null;
            v.State = UnitState.Idle;
            w.LaufeBis(() => false, 30f);
            if (kachel.Animal != tier || kachel.Food != art)
                verstoesse.Add($"{wer}: das geschlachtete {name} ist weitergewandert, nachdem der Dorfbewohner abgezogen wurde");
            else if (!tier.Slaughtered || tier.Glide > 0f)
                verstoesse.Add($"{wer}: das {name} läuft nach dem Abziehen wieder (geschlachtet={tier.Slaughtered}, Schritt {tier.Glide:0.00} s)");
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: geschlachtet, sobald gesammelt wird; das Fleisch bleibt liegen, auch ohne Dorfbewohner");
    }
}
