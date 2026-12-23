using System.IO.Compression;
using System.Runtime.InteropServices;
using AgeOfEvolutions.Core.Update;

static partial class Pruefungen
{
    // Update-Hilfen (Gruppe updatehilfen, Teil von updatedienst): die Bausteine des
    // Ersetzens an Ort und Stelle ohne Netz und ohne Menü - welche Zip die laufende
    // Variante lädt, ExtractZip (Top-Ordner bleibt, nichts entkommt dem Ziel),
    // StagedRoot, BackupName, ReplaceInstallation samt Rücksicherung und
    // CleanupAfterUpdate.
    internal static void UpdateHilfen(List<string> verstoesse)
    {
        const string wer = "Updatehilfen";
        int vorher = verstoesse.Count;
        bool windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        string exeName = UpdateService.AppHostName;
        bool altDx = UpdateService.WindowsDX;
        string temp = Path.Combine(Path.GetTempPath(), $"aoe-updatehilfen-{Guid.NewGuid():N}");
        try
        {
            // ---- Variante: Windows lädt die Zip der laufenden Variante (DX bleibt DX)
            if (windows && RuntimeInformation.ProcessArchitecture == Architecture.X64)
            {
                UpdateService.WindowsDX = true;
                if (UpdateService.PlatformZip(new Version(9, 9, 9)) != "AoE_Evolutions_v9.9.9_win-x64-windowsdx.zip")
                    verstoesse.Add($"{wer}: WindowsDX lädt {UpdateService.PlatformZip(new Version(9, 9, 9))}, erwartet die windowsdx-Zip");
                UpdateService.WindowsDX = false;
                if (UpdateService.PlatformZip(new Version(9, 9, 9)) != "AoE_Evolutions_v9.9.9_win-x64-desktopgl.zip")
                    verstoesse.Add($"{wer}: DesktopGL lädt {UpdateService.PlatformZip(new Version(9, 9, 9))}, erwartet die desktopgl-Zip");
                UpdateService.WindowsDX = true;
            }

            // ---- ExtractZip: Ordner der Zip bleiben erhalten, „../“-Einträge entkommen dem Ziel nicht
            Directory.CreateDirectory(temp);
            string zipPfad = Path.Combine(temp, "probe.zip");
            using (var za = ZipFile.Open(zipPfad, ZipArchiveMode.Create))
            {
                void Eintrag(string pfad, string inhalt)
                {
                    var e = za.CreateEntry(pfad);
                    e.LastWriteTime = new DateTimeOffset(2001, 2, 3, 4, 5, 6, TimeSpan.Zero);
                    using var s = e.Open();
                    var b = System.Text.Encoding.UTF8.GetBytes(inhalt);
                    s.Write(b, 0, b.Length);
                }
                Eintrag("rid/" + exeName, "EXE");
                Eintrag("rid/Content/a.xnb", "A");
                Eintrag("../entkommen.txt", "BÖSE");
            }
            string ziel = Path.Combine(temp, "ziel");
            UpdateService.ExtractZip(zipPfad, ziel);
            if (!File.Exists(Path.Combine(ziel, "rid", exeName)) || File.ReadAllText(Path.Combine(ziel, "rid", "Content", "a.xnb")) != "A")
                verstoesse.Add($"{wer}: ExtractZip legt die Dateien nicht unter rid/ und rid/Content/ ab");
            if (File.Exists(Path.Combine(temp, "entkommen.txt")))
                verstoesse.Add($"{wer}: ExtractZip schreibt einen „../“-Eintrag aus dem Ziel heraus");
            // ExtractToFile übernimmt Zeitstempel und (unter macOS/Linux) die Unix-Rechte aus der
            // Zip; eine Stream-Kopie verlöre das Ausführungsrecht des Apphosts - unter Windows
            // sieht man den Unterschied am Zeitstempel
            if (File.Exists(Path.Combine(ziel, "rid", exeName)) && File.GetLastWriteTime(Path.Combine(ziel, "rid", exeName)).Year != 2001)
                verstoesse.Add($"{wer}: ExtractZip übernimmt Zeitstempel/Rechte aus der Zip nicht (Stream-Kopie statt entry.ExtractToFile)");
            if (!OperatingSystem.IsWindows() && File.Exists(Path.Combine(ziel, "rid", exeName)))
            {
                // Unix: der Apphost muss ausführbar bleiben (hier: Rechte aus der Zip, 0755)
                using (var za2 = ZipFile.Open(zipPfad, ZipArchiveMode.Update))
                    za2.GetEntry("rid/" + exeName).ExternalAttributes = (0b111_101_101 | 0x8000) << 16;
                // Wie RunUpdate in einen leeren Ordner: über eine vorhandene Datei entpackt, behielte sie ihre alten Rechte
                Directory.Delete(ziel, true);
                UpdateService.ExtractZip(zipPfad, ziel);
                if ((File.GetUnixFileMode(Path.Combine(ziel, "rid", exeName)) & UnixFileMode.UserExecute) == 0)
                    verstoesse.Add($"{wer}: nach ExtractZip ist der Apphost nicht ausführbar");
            }
            UpdateService.ExtractZip(zipPfad, ziel);   // zweites Mal: vorhandene Dateien werden überschrieben, kein Fehler

            // ---- Hilfen: StagedRoot und BackupName
            string ent = Path.Combine(temp, "entpackt");
            Directory.CreateDirectory(Path.Combine(ent, "win-x64-windowsdx"));
            File.WriteAllText(Path.Combine(ent, "win-x64-windowsdx", exeName), "x");
            if (UpdateService.StagedRoot(ent) != Path.Combine(ent, "win-x64-windowsdx"))
                verstoesse.Add($"{wer}: StagedRoot findet den Top-Ordner der Zip nicht ({UpdateService.StagedRoot(ent)})");
            File.WriteAllText(Path.Combine(ent, "flach.txt"), "x");
            if (UpdateService.StagedRoot(ent) != ent)
                verstoesse.Add($"{wer}: StagedRoot steigt trotz Dateien auf oberster Ebene in den Unterordner");
            string probe = Path.Combine(temp, "probe.dll");
            File.WriteAllText(probe, "x");
            if (UpdateService.BackupName(probe) != probe + UpdateService.OldSuffix)
                verstoesse.Add($"{wer}: BackupName liefert {UpdateService.BackupName(probe)}, erwartet {probe + UpdateService.OldSuffix}");
            File.WriteAllText(probe + UpdateService.OldSuffix, "rest");
            if (UpdateService.BackupName(probe) != probe + UpdateService.OldSuffix || File.Exists(probe + UpdateService.OldSuffix))
                verstoesse.Add($"{wer}: BackupName räumt eine alte, freie Sicherung nicht weg");
            File.WriteAllText(probe + UpdateService.OldSuffix, "gesperrt");
            using (new FileStream(probe + UpdateService.OldSuffix, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                if (windows && UpdateService.BackupName(probe) != probe + UpdateService.OldSuffix + "1")
                    verstoesse.Add($"{wer}: BackupName weicht bei gesperrter Sicherung nicht auf …{UpdateService.OldSuffix}1 aus");
            }

            // ---- Rücksicherung: scheitert das Ersetzen mittendrin, bleibt die alte Installation
            string rInst = Path.Combine(temp, "r-install");
            string rNeu = Path.Combine(temp, "r-neu");
            Directory.CreateDirectory(rInst);
            Directory.CreateDirectory(Path.Combine(rNeu, "Content"));
            foreach (var n in new[] { "a.dll", "m.dll", "z.dll" })
            {
                File.WriteAllText(Path.Combine(rInst, n), "ALT-" + n);
                File.WriteAllText(Path.Combine(rNeu, n), "NEU-" + n);
            }
            File.WriteAllText(Path.Combine(rNeu, "Content", "c.xnb"), "NEU-c");
            if (windows)
            {
                bool geworfen = false;
                // m.dll ohne Lösch-Freigabe offen: Umbenennen scheitert (anders als bei einer laufenden Exe)
                using (new FileStream(Path.Combine(rInst, "m.dll"), FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    try { UpdateService.ReplaceInstallation(rNeu, rInst); }
                    catch { geworfen = true; }
                }
                if (!geworfen)
                    verstoesse.Add($"{wer}: ReplaceInstallation meldet keinen Fehler, obwohl m.dll nicht ersetzt werden konnte");
                foreach (var n in new[] { "a.dll", "m.dll", "z.dll" })
                {
                    string p = Path.Combine(rInst, n);
                    if (!File.Exists(p) || File.ReadAllText(p) != "ALT-" + n)
                        verstoesse.Add($"{wer}: nach dem gescheiterten Ersetzen ist {n} nicht wieder die alte Datei");
                    if (!File.Exists(Path.Combine(rNeu, n)))
                        verstoesse.Add($"{wer}: nach dem gescheiterten Ersetzen fehlt die neue {n} im Quellordner");
                }
                if (Directory.GetFiles(rInst, "*" + UpdateService.OldSuffix + "*", SearchOption.AllDirectories).Length > 0)
                    verstoesse.Add($"{wer}: nach dem gescheiterten Ersetzen liegen noch Sicherungen in der Installation");
            }
            // ... und ohne Sperre gelingt dasselbe Ersetzen: neue Dateien drin, Quellordner leer, Sicherungen da
            UpdateService.ReplaceInstallation(rNeu, rInst);
            foreach (var n in new[] { "a.dll", "m.dll", "z.dll" })
            {
                string p = Path.Combine(rInst, n);
                if (!File.Exists(p) || File.ReadAllText(p) != "NEU-" + n || !File.Exists(p + UpdateService.OldSuffix))
                    verstoesse.Add($"{wer}: ReplaceInstallation setzt {n} nicht ein oder legt keine Sicherung an");
            }
            if (!File.Exists(Path.Combine(rInst, "Content", "c.xnb")) || Directory.GetFiles(rNeu, "*", SearchOption.AllDirectories).Length > 0)
                verstoesse.Add($"{wer}: ReplaceInstallation übernimmt Unterordner nicht oder lässt Dateien im Quellordner");

            // ---- CleanupAfterUpdate: Sicherungen in allen Unterordnern und update/ weg, sonst nichts
            string cInst = Path.Combine(temp, "c-install");
            Directory.CreateDirectory(Path.Combine(cInst, "Content", "tief"));
            Directory.CreateDirectory(Path.Combine(cInst, "update", "neu"));
            File.WriteAllText(Path.Combine(cInst, "update", "neu", "rest.dll"), "x");
            File.WriteAllText(Path.Combine(cInst, "spiel.dll"), "bleibt");
            File.WriteAllText(Path.Combine(cInst, "spiel.dll" + UpdateService.OldSuffix), "weg");
            File.WriteAllText(Path.Combine(cInst, "Content", "tief", "b.xnb" + UpdateService.OldSuffix + "2"), "weg");
            int cRest = UpdateService.CleanupAfterUpdate(cInst, 3, 10);
            if (cRest != 0 || Directory.GetFiles(cInst, "*" + UpdateService.OldSuffix + "*", SearchOption.AllDirectories).Length > 0)
                verstoesse.Add($"{wer}: CleanupAfterUpdate lässt Sicherungen liegen (gemeldet {cRest})");
            if (Directory.Exists(Path.Combine(cInst, "update")))
                verstoesse.Add($"{wer}: CleanupAfterUpdate lässt den Arbeitsordner update/ liegen");
            if (!File.Exists(Path.Combine(cInst, "spiel.dll")) || !Directory.Exists(Path.Combine(cInst, "Content", "tief")))
                verstoesse.Add($"{wer}: CleanupAfterUpdate löscht Dateien oder Ordner der Installation");
            if (windows)
            {
                File.WriteAllText(Path.Combine(cInst, "x.dll" + UpdateService.OldSuffix), "gesperrt");
                using (new FileStream(Path.Combine(cInst, "x.dll" + UpdateService.OldSuffix), FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    if (UpdateService.CleanupAfterUpdate(cInst, 2, 10) != 1)
                        verstoesse.Add($"{wer}: CleanupAfterUpdate zählt eine gesperrte Sicherung nicht als Rest");
                }
            }
            if (UpdateService.CleanupAfterUpdate(Path.Combine(temp, "gibt-es-nicht"), 2, 10) != 0)
                verstoesse.Add($"{wer}: CleanupAfterUpdate meldet für einen fehlenden Ordner Reste");
        }
        finally
        {
            UpdateService.WindowsDX = altDx;
            try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { }
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Zip der laufenden Variante, ExtractZip, StagedRoot, BackupName, ReplaceInstallation mit Rücksicherung, CleanupAfterUpdate");
    }
}
