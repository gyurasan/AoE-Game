using AgeOfEvolutions.Core.Data;
using Resource = AoE.Core.Entities.Resource;

static partial class Pruefungen
{
    // Eines der Schafe auf der Karte: Dorfbewohner befehligt es zu ernten. Während
    // er läuft und sammelt, ist das Schaf reserviert, die Wanderung lässt es in
    // Ruhe. Läuft die Karte trotzdem weiter (andere Schafe), wird die Reservierung
    // aufheben und das Schaf bleibt wo es steht, bis er fertig ist.
    internal static void SchafReservierung(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, Schaf-Reservierung";
        // Ein Schaf auf der Karte finden
        int schafX = -1, schafY = -1;
        for (int tx = 0; tx < w.Map.Width && schafX < 0; tx++)
            for (int ty = 0; ty < w.Map.Height && schafX < 0; ty++)
                if (w.Map.GetTile(tx, ty)?.Food == FoodSource.Sheep)
                    { schafX = tx; schafY = ty; }
        if (schafX < 0)
        {
            verstoesse.Add($"{wer}: kein Schaf auf der Karte gefunden");
            return;
        }
        var v = w.Dorfbewohner().First();
        int vor = w.Map.GetTile(schafX, schafY)!.ResourceAmount;
        // Sammelauftrag anlegen, als hätte der Dörfler das Schaf bereits erreicht
        var job = new AoE.Core.Economy.GatherJob(0, Resource.Food,
            new AoE.Core.Entities.Position(schafX, schafY));
        v.State = AoE.Core.Entities.UnitState.Gathering;
        v.Job = job;
        // 2 s laufen lassen: das Schaf muss reserviert sein und stehen bleiben
        // (andere frei laufende Schafe dürfen wandern, dieses nicht)
        w.LaufeBis(() => false, 2f);
        bool reserviert = w.Map.IsClaimed(schafX, schafY);
        bool schafAmPlatz = w.Map.GetTile(schafX, schafY)?.Food == FoodSource.Sheep;
        // Der Dörfler sammelt weiterhin an derselben Kachel
        if (!reserviert)
        {
            verstoesse.Add($"{wer}: Schaf nicht reserviert, während der Dörfler es erntet (Phase={v.Job?.Phase})");
            return;
        }
        if (!schafAmPlatz)
        {
            verstoesse.Add($"{wer}: reserviertes Schaf ist zwischenzeitlich gewandert");
            return;
        }
        Console.WriteLine($"  ok  {wer}: während der Ernte reserviert (vor={vor}, Schaf am Platz)");
    }

    // Die freierlaufenden Schafe wandern: im Zeitraum von 60 s muss mindestens
    // eines die Kachel wechseln. Reservierte Schafe (ein Dörfler erntet sie gerade)
    // bleiben an Ort und Stelle.
    internal static void SchafWanderung(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, Schaf-Wanderung";
        // Schafe vor der Wanderung aufnehmen
        var schafe = new HashSet<(int x, int y)>();
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
                if (w.Map.GetTile(x, y)?.Food == FoodSource.Sheep)
                    schafe.Add((x, y));
        if (schafe.Count == 0)
        {
            verstoesse.Add($"{wer}: keine Schafe auf der Karte");
            return;
        }
        int vor = schafe.Count;
        // 60 s laufen lassen (mit Reservierungssynchronisation, ohne aktive Ernter)
        w.LaufeBis(() => false, 60f);
        var nach = new HashSet<(int x, int y)>();
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
                if (w.Map.GetTile(x, y)?.Food == FoodSource.Sheep)
                    nach.Add((x, y));
        // Mindestens eines muss gewandert sein — sonst war die Wanderung leer
        if (schafe.SetEquals(nach))
            verstoesse.Add($"{wer}: nach 60 s kein Schaf gewandert (alle {vor} an ihrem Startplatz)");
        else
            Console.WriteLine($"  ok  {wer}: {schafe.Count} → {nach.Count} Schafe auf der Karte, mindestens eines gewandert");
    }

    // F11: Ein Reh lässt sich lebend nicht ernten. Ein Sammelauftrag auf ein lebendes
    // Reh (etwa aus einem alten Spielstand) verfällt - das Reh bleibt frei und flieht
    // weiter. Erst das Aas wird wie previously reserviert und bleibt am Platz.
    internal static void RehReservierung(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, Reh-Reservierung";
        int rehX = -1, rehY = -1;
        for (int tx = 0; tx < w.Map.Width && rehX < 0; tx++)
            for (int ty = 0; ty < w.Map.Height && rehX < 0; ty++)
                if (w.Map.GetTile(tx, ty)?.Food == FoodSource.Deer)
                    { rehX = tx; rehY = ty; }
        if (rehX < 0)
        {
            verstoesse.Add($"{wer}: kein Reh auf der Karte gefunden");
            return;
        }
        var v = w.Dorfbewohner().First();
        v.Job = new AoE.Core.Economy.GatherJob(0, Resource.Food,
            new AoE.Core.Entities.Position(rehX, rehY));
        v.State = AoE.Core.Entities.UnitState.Gathering;
        w.LaufeBis(() => false, 2f);
        if (v.Job != null)
            verstoesse.Add($"{wer}: Sammelauftrag auf das lebende Reh wurde nicht verworfen (Phase={v.Job.Phase})");
        if (w.Map.IsClaimed(rehX, rehY))
            verstoesse.Add($"{wer}: lebendes Reh ist reserviert, obwohl es erst erlegt werden muss");
        // Erst Angriffe erlegen es - hier direkt über die Karte, der Jagdklick selbst
        // läuft in der Gruppe jagd. Das Reh ist in der Zwischenzeit weitergewandert:
        // der Sammelplatz ist seine jetzige Kachel. Danach ist das Aas erntbar und
        // bleibt reserviert liegen.
        rehX = -1;
        for (int tx = 0; tx < w.Map.Width && rehX < 0; tx++)
            for (int ty = 0; ty < w.Map.Height && rehX < 0; ty++)
                if (w.Map.GetTile(tx, ty)?.Food == FoodSource.Deer
                    && w.Map.GetTile(tx, ty)!.Animal is not { Slaughtered: true })
                    { rehX = tx; rehY = ty; }
        if (rehX < 0)
        {
            verstoesse.Add($"{wer}: nach dem verfallenen Auftrag ist kein Reh mehr auf der Karte");
            return;
        }
        if (!w.Map.DamageAnimal(rehX, rehY, 9999))
        {
            verstoesse.Add($"{wer}: DamageAnimal erlegt das Reh nicht");
            return;
        }
        int vor = w.Map.GetTile(rehX, rehY)!.ResourceAmount;
        v.Job = new AoE.Core.Economy.GatherJob(0, Resource.Food,
            new AoE.Core.Entities.Position(rehX, rehY));
        v.State = AoE.Core.Entities.UnitState.Gathering;
        w.LaufeBis(() => false, 2f);
        if (!w.Map.IsClaimed(rehX, rehY))
            verstoesse.Add($"{wer}: Aas nicht reserviert, während der Dörfler es sammelt (Phase={v.Job?.Phase})");
        if (w.Map.GetTile(rehX, rehY)?.Food != FoodSource.Deer)
            verstoesse.Add($"{wer}: reserviertes Aas ist gewandert");
        if (w.Map.GetTile(rehX, rehY)!.Animal is not { Slaughtered: true })
            verstoesse.Add($"{wer}: Aas nicht mehr als Fleisch markiert");
        if (vor <= 0)
            verstoesse.Add($"{wer}: erlegtes Reh trägt keine Nahrung");
        else if (!verstoesse.Any(s => s.StartsWith(wer)))
            Console.WriteLine($"  ok  {wer}: lebendes Reh verschont den Auftrag, Aas reserviert (vor={vor})");
    }

    // Wie SchafWanderung, aber für die Rehe.
    internal static void RehWanderung(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, Reh-Wanderung";
        var rehe = new HashSet<(int x, int y)>();
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
                if (w.Map.GetTile(x, y)?.Food == FoodSource.Deer)
                    rehe.Add((x, y));
        if (rehe.Count == 0)
        {
            verstoesse.Add($"{wer}: keine Rehe auf der Karte");
            return;
        }
        int vor = rehe.Count;
        w.LaufeBis(() => false, 60f);
        var nach = new HashSet<(int x, int y)>();
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
                if (w.Map.GetTile(x, y)?.Food == FoodSource.Deer)
                    nach.Add((x, y));
        if (rehe.SetEquals(nach))
            verstoesse.Add($"{wer}: nach 60 s kein Reh gewandert (alle {vor} an ihrem Startplatz)");
        else
            Console.WriteLine($"  ok  {wer}: {rehe.Count} → {nach.Count} Rehe auf der Karte, mindestens eines gewandert");
    }
}
