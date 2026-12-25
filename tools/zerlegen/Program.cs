// Zerlegt große C#-Dateien nach einem Plan in kleinere, ohne eine Codezeile zu ändern.
//
//   dotnet run --project tools/zerlegen -- <plan.json> --wurzel <ordner> [--schritt N]
//   dotnet run --project tools/zerlegen -- --liste <datei.cs>       zeigt die Teile einer Datei
//
// Plan und Abnahme: tools/ollama-agent/vorbereitet/refactoring. Ende 0 bei Erfolg, sonst 1, dann ist nichts geschrieben.
using System.Text;
using System.Text.Json;

try
{
    if (args.Length > 0 && args[0] == "--liste")
    {
        Quelltext quelle = Quelltext.Lies(args[1]);
        foreach (Teil teil in quelle.Teile)
        {
            Console.WriteLine($"{teil.Von}\t{teil.Bis}\t{teil.Typ}\t{teil.Art}\t{teil.Name}");
        }

        return 0;
    }

    string? wurzel = null;
    int? schritt = null;
    for (int i = 1; i < args.Length; i++)
    {
        if (args[i] == "--wurzel" && i + 1 < args.Length)
        {
            wurzel = args[++i];
        }
        else if (args[i] == "--schritt" && i + 1 < args.Length)
        {
            schritt = int.Parse(args[++i]);
        }
    }

    if (wurzel == null)
    {
        Console.Error.WriteLine("Aufruf: dotnet run --project tools/zerlegen -- <plan.json> --wurzel <ordner> [--schritt N]");
        return 1;
    }

    List<PlanQuelle> quellen = Plan.Lies(args[0], schritt);
    List<string> hinweise = new();
    Dictionary<string, string> ergebnisse = new();
    Dictionary<PlanQuelle, (int dateien, int zeilen)> statistik = new();

    foreach (PlanQuelle q in quellen)
    {
        string quellPfad = Path.Combine(wurzel, q.Quelle);
        Quelltext quelltext = Quelltext.Lies(quellPfad);
        Dictionary<string, string> teile = Zerleger.Zerlege(q, quelltext, Path.GetFileName(quellPfad), hinweise);
        int größte = 0;
        foreach (KeyValuePair<string, string> ergebnis in teile)
        {
            string zielPfad = Path.Combine(Path.GetDirectoryName(quellPfad), ergebnis.Key);
            if (ergebnisse.ContainsKey(zielPfad)
                || (File.Exists(zielPfad) && !string.Equals(zielPfad, quellPfad, StringComparison.Ordinal)))
            {
                throw new ZerlegeFehler($"Die Zieldatei {zielPfad} existiert schon.");
            }

            ergebnisse.Add(zielPfad, ergebnis.Value);
            if (ergebnis.Value != null)
            {
                größte = Math.Max(größte, ergebnis.Value.Split('\n').Length - 1);
            }
        }

        statistik[q] = (teile.Count, größte);
    }

    List<string> geschriebeneDateien = new();
    foreach (KeyValuePair<string, string> ergebnis in ergebnisse)
    {
        if (ergebnis.Value == null)
        {
            File.Delete(ergebnis.Key);
        }
        else
        {
            File.WriteAllText(ergebnis.Key, ergebnis.Value, new UTF8Encoding(false));
            geschriebeneDateien.Add(Path.GetRelativePath(wurzel, ergebnis.Key).Replace('\\', '/'));
        }
    }

    Putzer.Putze(wurzel, geschriebeneDateien);

    foreach (string hinweis in hinweise)
    {
        Console.WriteLine(hinweis);
    }

    foreach (PlanQuelle q in quellen)
    {
        (int dateien, int zeilen) = statistik[q];
        Console.WriteLine($"{q.Quelle}\t{dateien}\t{zeilen}");
    }

    return 0;
}
catch (Exception e) when (e is ZerlegeFehler or IOException or JsonException)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}
