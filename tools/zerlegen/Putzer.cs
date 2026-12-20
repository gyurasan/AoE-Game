using System.Diagnostics;

/// <summary>Entfernt überflüssige using-Zeilen aus den neuen Dateien (dotnet format, IDE0005).</summary>
static class Putzer
{
    static readonly string[] Projekte =
    {
        "src/AoE.Core/AoE.Core.csproj", "AgeOfEvolutions/AgeOfEvolutions.Core/AgeOfEvolutions.Core.csproj", "tools/spielablauf/Spielablauf.csproj",
    };

    /// <summary>
    /// dateien: Pfade relativ zu wurzel, mit "/". Legt wurzel/.globalconfig an, ruft für jedes betroffene Projekt dotnet auf
    /// und löscht .globalconfig immer wieder, auch nach einem Fehler.
    /// </summary>
    public static void Putze(string wurzel, List<string> dateien)
    {
        string globalconfig = Path.Combine(wurzel, ".globalconfig");
        try
        {
            File.WriteAllText(globalconfig, "is_global = true\ndotnet_diagnostic.IDE0005.severity = warning\n");
            foreach (string projekt in Projekte)
            {
                string ordner = projekt.Substring(0, projekt.LastIndexOf('/') + 1);
                List<string> projektDateien = new();
                foreach (string datei in dateien)
                {
                    if (datei.StartsWith(ordner, StringComparison.Ordinal))
                    {
                        projektDateien.Add(datei);
                    }
                }

                if (projektDateien.Count == 0)
                {
                    continue;
                }

                Rufe(wurzel, "restore", projekt);
                List<string> argumente = new()
                {
                    "format", "style", projekt, "--diagnostics", "IDE0005", "--severity", "warn", "--no-restore", "--include",
                };
                argumente.AddRange(projektDateien);
                Rufe(wurzel, argumente.ToArray());
            }
        }
        finally
        {
            File.Delete(globalconfig);
        }
    }

    static void Rufe(string wurzel, params string[] argumente)
    {
        ProcessStartInfo info = new()
        {
            FileName = "dotnet",
            WorkingDirectory = wurzel,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (string argument in argumente)
        {
            info.ArgumentList.Add(argument);
        }

        using Process prozess = Process.Start(info) ?? throw new ZerlegeFehler("dotnet konnte nicht gestartet werden.");
        var stdout = prozess.StandardOutput.ReadToEndAsync();
        var stderr = prozess.StandardError.ReadToEndAsync();
        prozess.WaitForExit();
        Task.WaitAll(stdout, stderr);

        if (prozess.ExitCode != 0)
        {
            string befehl = "dotnet " + string.Join(" ", info.ArgumentList);
            throw new ZerlegeFehler($"{befehl} endete mit Code {prozess.ExitCode}.\n{stdout.Result}{stderr.Result}");
        }
    }
}
