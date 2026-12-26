using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Update;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

static partial class Pruefungen
{
    // Update (Nutzer 2026-10-18: „update system im spiel eingebaut und auch im menü
    // sichtbar … wird ein Update auf x.y.z version angeboten“; „es soll wirklich
    // automatisch runterladen und installieren ... vorher prüfen auf was für einem
    // Computer die software läuft“; 2026-10-20: „erstens ist es nicht wie die
    // anderen menüs und zweitens scheint das update nicht richtig zu funktionieren“
    // - die Zeile ragte über die Tafel, und das Update entpackte DesktopGL in einen
    // Unterordner der laufenden WindowsDX-Installation, die danach alt blieb).
    // Gruppe updatedienst (mitMenue false) prüft nur den UpdateService: der Start
    // lädt die Zip der laufenden Variante, prüft die SHA256, ersetzt die
    // Installation AN ORT UND STELLE (alte Dateien werden zu *.update-alt
    // umbenannt - auch die einer laufenden Exe, unter Windows ein echter Prozess),
    // startet die neue Exe aus demselben Ordner; ein Fehler mitten im Ersetzen
    // stellt die alte Installation wieder her; der nächste Start räumt die
    // Sicherungen weg. Gruppe update (mitMenue true) prüft dazu das Hauptmenü:
    // „Update“ ist ein gewöhnlicher Menüeintrag (gleiche Platte, nur mit Angebot
    // sichtbar, Maus und Tasten wie bei den anderen), darunter eine Versionszeile;
    // während des Updates sind „Neues Spiel“ und „Spiel laden“ gesperrt, danach
    // beendet sich die alte Version genau einmal. Netz, Download, Text-Hol, Start
    // und Ende sind Fake-Hooks (UpdateService.FetchJson/FetchText/DownloadFile/
    // StartApp/ExitApp), InstallDir zeigt auf einen Temp-Ordner; alles wird am
    // Ende wiederhergestellt.
    internal static void UpdateMenue(List<string> verstoesse, bool mitMenue)
    {
        string wer = mitMenue ? "Update" : "Updatedienst";
        int vorher = verstoesse.Count;
        var typ = typeof(MainMenuScreen);
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        MethodInfo Methode(string name) => typ.GetMethod(name, F)
            ?? throw new InvalidOperationException($"Methode MainMenuScreen.{name} nicht gefunden - umbenannt?");
        var feld = typ.GetField("updater", F)
            ?? throw new InvalidOperationException("Feld MainMenuScreen.updater nicht gefunden - umbenannt?");
        var auswahl = typ.GetField("selectedIndex", F)
            ?? throw new InvalidOperationException("Feld MainMenuScreen.selectedIndex nicht gefunden");
        UpdateService Neu(out MainMenuScreen paar)
        {
            var m = new MainMenuScreen();
            paar = m;
            return (UpdateService)feld.GetValue(m);
        }
        MouseState Maus(Point p, bool gedrueckt) => new MouseState(p.X, p.Y, 0,
            gedrueckt ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released,
            ButtonState.Released, ButtonState.Released, ButtonState.Released);
        Rectangle Platte(int i, int bw, int bh) => (Rectangle)Methode("EntryRect").Invoke(null, new object[] { i, bw, bh });
        Rectangle Zeile(int letzter, int bw, int bh) => (Rectangle)Methode("VersionRect").Invoke(null, new object[] { letzter, bw, bh });
        (int, bool) Klick(MainMenuScreen m, Point p) => ((int, bool))Methode("EvaluateMouse").Invoke(m,
            new object[] { Maus(p, false), Maus(p, true), 1920, 1080 });
        void Abgleich(MainMenuScreen m) => Methode("RefreshUpdateEntry").Invoke(m, null);
        bool Waehlbar(MainMenuScreen m, int i) => (bool)Methode("EntryEnabled").Invoke(m, new object[] { i });
        string Text(MainMenuScreen m, int i) => (string)Methode("EntryText").Invoke(m, new object[] { i });
        bool Sichtbar(MainMenuScreen m, int i) => (bool)Methode("EntryVisible").Invoke(m, new object[] { i });
        void Pfeil(MainMenuScreen m, int von) { auswahl.SetValue(m, von); Methode("MoveSelection").Invoke(m, new object[] { 1 }); }
        const int UPDATE = 9, BEENDEN = 8, EINSTELLUNGEN = 7;

        var up = Neu(out _);
        string aktuell = up.CurrentVersionText;
        bool windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        string exeName = UpdateService.AppHostName;

        var altFetch = UpdateService.FetchJson;
        var altOpen = UpdateService.OpenUrl;
        var altDl = UpdateService.DownloadFile;
        var altText = UpdateService.FetchText;
        var altApp = UpdateService.StartApp;
        var altExit = UpdateService.ExitApp;
        var altInstall = UpdateService.InstallDir;
        bool altDx = UpdateService.WindowsDX;

        string temp = Path.Combine(Path.GetTempPath(), $"aoe-update-{Guid.NewGuid():N}");
        string install = Path.Combine(temp, "install");
        System.Diagnostics.Process laeuft = null;

        try
        {
            // ---- Geometrie: „Update“ ist eine Platte wie die anderen, die Versionszeile liegt darunter
            if (mitMenue)
            {
                foreach (var (bw, bh) in new[] { (1280, 768), (2406, 1353), (4812, 2707) })
                {
                    var beenden = Platte(BEENDEN, bw, bh);
                    var platte = Platte(UPDATE, bw, bh);
                    if (platte.Width != beenden.Width || platte.Height != beenden.Height)
                        verstoesse.Add($"{wer} {bw}x{bh}: die Update-Platte ist {platte.Width}x{platte.Height}, die anderen {beenden.Width}x{beenden.Height}");
                    if (platte.Top < beenden.Bottom)
                        verstoesse.Add($"{wer} {bw}x{bh}: die Update-Platte überlappt „Beenden“ ({platte} vs {beenden})");
                    if (Math.Abs(platte.Center.X - bw / 2) > 1 || platte.Bottom > bh)
                        verstoesse.Add($"{wer} {bw}x{bh}: die Update-Platte ist nicht mittig oder ragt aus dem Fenster ({platte})");
                    foreach (int letzter in new[] { BEENDEN, UPDATE })
                    {
                        var zeile = Zeile(letzter, bw, bh);
                        var ueber = Platte(letzter, bw, bh);
                        if (zeile.Top < ueber.Bottom)
                            verstoesse.Add($"{wer} {bw}x{bh}: die Versionszeile überlappt Eintrag {letzter} ({zeile} vs {ueber})");
                        if (Math.Abs(zeile.Center.X - bw / 2) > 1 || zeile.Bottom > bh || zeile.Width > ueber.Width)
                            verstoesse.Add($"{wer} {bw}x{bh}: die Versionszeile ist nicht mittig, ragt aus dem Fenster oder ist breiter als eine Platte ({zeile})");
                    }
                }
            }

            // ---- Ohne Angebot: kein Eintrag „Update“ - weder zu sehen noch zu klicken noch per Pfeil
            UpdateService.FetchJson = _ => $"{{\"tag_name\":\"v{aktuell}\"}}";
            var upA = Neu(out var mA);
            upA.CheckLatest();
            if (upA.State != UpdateService.Status.UpToDate)
                verstoesse.Add($"{wer}: Neuestes == installiert ({aktuell}) → Status {upA.State}, erwartet UpToDate");
            if (upA.EntryText() != null || upA.CanStartUpdate)
                verstoesse.Add($"{wer}: ohne Angebot heißt der Update-Eintrag „{upA.EntryText()}“ (startbar {upA.CanStartUpdate}), erwartet keinen");
            if (upA.VersionLine() != $"Version {aktuell} – aktuell")
                verstoesse.Add($"{wer}: bei „aktuell“ heißt die Versionszeile „{upA.VersionLine()}“");
            if (mitMenue)
            {
                Abgleich(mA);
                if (Sichtbar(mA, UPDATE) || !Sichtbar(mA, BEENDEN))
                    verstoesse.Add($"{wer}: ohne Angebot wird der Update-Eintrag gezeichnet (oder „Beenden“ nicht)");
                if (Klick(mA, Platte(UPDATE, 1920, 1080).Center) != (0, false))
                    verstoesse.Add($"{wer}: ohne Angebot lässt sich der Platz des Update-Eintrags anklicken");
                Pfeil(mA, BEENDEN);
                if ((int)auswahl.GetValue(mA) != 0)
                    verstoesse.Add($"{wer}: ohne Angebot führt Pfeil nach unten von „Beenden“ auf {auswahl.GetValue(mA)} statt auf „Neues Spiel“");
            }

            // Älteres Release, offline, kaputte Antwort: kein Angebot, kein Absturz, Version bleibt lesbar
            UpdateService.FetchJson = _ => "{\"tag_name\":\"v0.0.1\"}";
            var upAlt = Neu(out _);
            upAlt.CheckLatest();
            if (upAlt.State != UpdateService.Status.UpToDate)
                verstoesse.Add($"{wer}: älteres Release v0.0.1 → Status {upAlt.State}, erwartet UpToDate");
            UpdateService.FetchJson = _ => throw new Exception("offline");
            var upOff = Neu(out _);
            upOff.CheckLatest();
            if (upOff.State != UpdateService.Status.Unavailable || upOff.VersionLine() != $"Version {aktuell} – Update-Prüfung nicht möglich")
                verstoesse.Add($"{wer}: offline → Status {upOff.State}, Zeile „{upOff.VersionLine()}“; erwartet Unavailable und „Version {aktuell} – Update-Prüfung nicht möglich“");
            UpdateService.FetchJson = _ => "{\"kaputt\":true}";
            var upK = Neu(out _);
            upK.CheckLatest();
            if (upK.State != UpdateService.Status.Unavailable)
                verstoesse.Add($"{wer}: Antwort ohne tag_name → Status {upK.State}, erwartet Unavailable");
            if (UpdateService.ParseLatestTag("{\"tag_name\":\"V1.2.3-rc.1\"}") != new Version(1, 2, 3))
                verstoesse.Add($"{wer}: ParseLatestTag liest „V1.2.3-rc.1“ falsch");
            if (new UpdateService().VersionLine() != $"Version {aktuell}")
                verstoesse.Add($"{wer}: vor der Prüfung heißt die Zeile „{new UpdateService().VersionLine()}“, erwartet „Version {aktuell}“");

            Directory.CreateDirectory(temp);
            // ---- Happy Path: Angebot → Start → Download → SHA256 → Ersetzen an Ort und Stelle → Neustart
            string asset = UpdateService.PlatformZip(new Version(9, 9, 9));
            if (asset is null)
            {
                verstoesse.Add($"{wer}: Testumgebung: diese Plattform liefert kein Release-Asset — Download-Prüfung übersprungen");
                return;
            }
            string rid = asset[(asset.LastIndexOf('_') + 1)..^4];
            byte[] zipBytes;
            using (var ms = new MemoryStream())
            {
                using (var za = new ZipArchive(ms, ZipArchiveMode.Create))
                {
                    void Eintrag(string pfad, string inhalt)
                    {
                        using var s = za.CreateEntry(pfad).Open();
                        var b = System.Text.Encoding.UTF8.GetBytes(inhalt);
                        s.Write(b, 0, b.Length);
                    }
                    Eintrag($"{rid}/{exeName}", "NEU-EXE");
                    Eintrag($"{rid}/AgeOfEvolutions.Core.dll", "NEU-DLL");
                    Eintrag($"{rid}/Content/a.xnb", "NEU-A");
                    Eintrag($"{rid}/Content/neu/b.xnb", "NEU-B");
                }
                zipBytes = ms.ToArray();
            }
            string zipSha;
            using (var sha = SHA256.Create())
                zipSha = Convert.ToHexString(sha.ComputeHash(zipBytes)).ToLowerInvariant();
            string json = $"{{\"tag_name\":\"v9.9.9\",\"assets\":[{{\"name\":\"{asset}\",\"browser_download_url\":\"https://gh.test/asset\"}},{{\"name\":\"SHA256SUMS_v9.9.9.md\",\"browser_download_url\":\"https://gh.test/sums\"}}]}}";
            string sums = $"# SHA256\r\n\r\n{zipSha}  {asset}\r\n";

            // Die laufende Installation: alte Dateien, eine Datei, die die neue Version nicht
            // mehr hat, ein Log - und unter Windows eine wirklich laufende Exe (ping als Stellvertreter)
            Directory.CreateDirectory(Path.Combine(install, "Content"));
            Directory.CreateDirectory(Path.Combine(install, "logs"));
            File.WriteAllText(Path.Combine(install, "AgeOfEvolutions.Core.dll"), "ALT-DLL");
            File.WriteAllText(Path.Combine(install, "Content", "a.xnb"), "ALT-A");
            File.WriteAllText(Path.Combine(install, "nur-alt.txt"), "NUR-ALT");
            File.WriteAllText(Path.Combine(install, "logs", "spiel.log"), "LOG");
            string altExe = Path.Combine(install, exeName);
            if (windows)
            {
                File.Copy(Path.Combine(Environment.SystemDirectory, "PING.EXE"), altExe);
                laeuft = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(altExe, "-n 120 127.0.0.1")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                });
                try { File.Delete(altExe); } catch { }
                if (!File.Exists(altExe))
                    verstoesse.Add($"{wer}: Testaufbau: die laufende Exe ließ sich löschen - die Sperre wirkt nicht");
            }
            else
                File.WriteAllText(altExe, "ALT-EXE");
            byte[] altExeBytes = windows ? File.ReadAllBytes(Path.Combine(Environment.SystemDirectory, "PING.EXE")) : System.Text.Encoding.UTF8.GetBytes("ALT-EXE");

            var gestartet = new List<(string Exe, string Dir)>();
            int exits = 0;
            var freigabe = new System.Threading.ManualResetEventSlim(false);
            UpdateService.InstallDir = install;
            UpdateService.FetchJson = url => url == UpdateService.LatestApiUrl ? json : throw new Exception($"API-URL abgefragt: {url}");
            UpdateService.FetchText = url => url == "https://gh.test/sums" ? sums : throw new Exception($"FetchText-URL abgefragt: {url}");
            UpdateService.DownloadFile = (url, ziel, prog) =>
            {
                if (url != "https://gh.test/asset")
                    throw new Exception($"Download-URL abgefragt: {url}");
                prog?.Invoke(50, 100);
                freigabe.Wait(TimeSpan.FromSeconds(20));
                File.WriteAllBytes(ziel, zipBytes);
                prog?.Invoke(zipBytes.Length, zipBytes.Length);
                return zipBytes.Length;
            };
            UpdateService.StartApp = (exe, dir) => gestartet.Add((exe, dir));
            UpdateService.ExitApp = () => exits++;
            string geoeffnet = null;
            UpdateService.OpenUrl = url => geoeffnet = url;

            var upH = Neu(out var mH);
            upH.CheckLatest();
            if (upH.State != UpdateService.Status.UpdateAvailable || !upH.CanStartUpdate)
                verstoesse.Add($"{wer}: bei neuerem Release v9.9.9 ist der Status {upH.State} (startbar {upH.CanStartUpdate}), erwartet UpdateAvailable");
            if (upH.EntryText() != "Update auf v9.9.9")
                verstoesse.Add($"{wer}: der Update-Eintrag heißt „{upH.EntryText()}“, erwartet „Update auf v9.9.9“");
            if (upH.VersionLine() != $"Version {aktuell} – v9.9.9 ist verfügbar")
                verstoesse.Add($"{wer}: die Versionszeile beim Angebot heißt „{upH.VersionLine()}“, erwartet „Version {aktuell} – v9.9.9 ist verfügbar“");
            if (mitMenue)
            {
                Abgleich(mH);
                if (!Sichtbar(mH, UPDATE) || Text(mH, UPDATE) != "Update auf v9.9.9")
                    verstoesse.Add($"{wer}: mit Angebot fehlt der Update-Eintrag „Update auf v9.9.9“ (sichtbar {Sichtbar(mH, UPDATE)}, Text „{Text(mH, UPDATE)}“)");
                Pfeil(mH, BEENDEN);
                if ((int)auswahl.GetValue(mH) != UPDATE)
                    verstoesse.Add($"{wer}: mit Angebot führt Pfeil nach unten von „Beenden“ auf {auswahl.GetValue(mH)} statt auf „Update“");
                if (Klick(mH, Platte(UPDATE, 1920, 1080).Center) != (UPDATE, true))
                    verstoesse.Add($"{wer}: ein Klick auf den Update-Eintrag startet ihn nicht");
                auswahl.SetValue(mH, UPDATE);
                Methode("HandleMenuSelect").Invoke(mH, null);
            }
            else if (!upH.BeginUpdate())
                verstoesse.Add($"{wer}: BeginUpdate meldet false, obwohl ein Angebot vorliegt");
            for (int i = 0; i < 200 && upH.ProgressDone == 0; i++)
                System.Threading.Thread.Sleep(10);

            // Während des Downloads: Fortschritt im Eintrag, nicht erneut startbar
            if (!upH.UpdateActive || upH.UpdatePhase != UpdateService.Phase.Downloading)
                verstoesse.Add($"{wer}: nach dem Start läuft kein Download (Phase {upH.UpdatePhase})");
            if (upH.EntryText() != "Lade v9.9.9 … 50 %")
                verstoesse.Add($"{wer}: während des Downloads heißt der Eintrag „{upH.EntryText()}“, erwartet „Lade v9.9.9 … 50 %“");
            if (upH.CanStartUpdate || upH.VersionLine() != $"Version {aktuell} – Update läuft, bitte warten")
                verstoesse.Add($"{wer}: während des Downloads ist das Update startbar ({upH.CanStartUpdate}) oder die Zeile heißt „{upH.VersionLine()}“");
            if (mitMenue)
            {
                // „Neues Spiel“ und „Spiel laden“ gesperrt, Pfeile überspringen sie
                Abgleich(mH);
                if (Text(mH, UPDATE) != "Lade v9.9.9 … 50 %")
                    verstoesse.Add($"{wer}: während des Downloads zeigt der Menüeintrag „{Text(mH, UPDATE)}“");
                if (Waehlbar(mH, UPDATE) || Waehlbar(mH, 0) || !Sichtbar(mH, UPDATE))
                    verstoesse.Add($"{wer}: während des Downloads sind „Update“ ({Waehlbar(mH, UPDATE)}) oder „Neues Spiel“ ({Waehlbar(mH, 0)}) wählbar oder „Update“ unsichtbar");
                if (!Waehlbar(mH, EINSTELLUNGEN) || !Waehlbar(mH, BEENDEN))
                    verstoesse.Add($"{wer}: während des Downloads sind „Einstellungen“ oder „Beenden“ gesperrt");
                Pfeil(mH, BEENDEN);
                if ((int)auswahl.GetValue(mH) != 1)
                    verstoesse.Add($"{wer}: während des Downloads führt Pfeil nach unten von „Beenden“ auf {auswahl.GetValue(mH)} statt über die gesperrten Einträge auf „Karte“");
                if ((bool)Methode("ExitAfterUpdate").Invoke(mH, null) || exits != 0)
                    verstoesse.Add($"{wer}: die alte Version beendet sich schon vor dem Abschluss des Updates");
            }
            if (upH.BeginUpdate() != true || gestartet.Count != 0)
                verstoesse.Add($"{wer}: ein zweiter Start während des Downloads verhält sich falsch");
            freigabe.Set();
            for (int i = 0; i < 800 && upH.UpdateActive; i++)
                System.Threading.Thread.Sleep(25);

            if (upH.UpdatePhase != UpdateService.Phase.Done)
                verstoesse.Add($"{wer}: der Ablauf endet in {upH.UpdatePhase} ({upH.UpdatePhaseMessage}), erwartet Done");
            string Lies(params string[] teile)
            {
                string p = Path.Combine(new[] { install }.Concat(teile).ToArray());
                return File.Exists(p) ? File.ReadAllText(p) : "—";
            }
            if (Lies(exeName) != "NEU-EXE" || Lies("AgeOfEvolutions.Core.dll") != "NEU-DLL"
                || Lies("Content", "a.xnb") != "NEU-A" || Lies("Content", "neu", "b.xnb") != "NEU-B")
                verstoesse.Add($"{wer}: die Installation ist nicht ersetzt (Exe „{Lies(exeName)}“, Core „{Lies("AgeOfEvolutions.Core.dll")}“, a.xnb „{Lies("Content", "a.xnb")}“, neu/b.xnb „{Lies("Content", "neu", "b.xnb")}“)");
            if (Lies("nur-alt.txt") != "NUR-ALT" || Lies("logs", "spiel.log") != "LOG")
                verstoesse.Add($"{wer}: Dateien, die die neue Version nicht mitbringt, wurden verändert oder gelöscht");
            string sicherung = altExe + UpdateService.OldSuffix;
            if (!File.Exists(sicherung) || !File.ReadAllBytes(sicherung).SequenceEqual(altExeBytes))
                verstoesse.Add($"{wer}: die alte Exe liegt nicht als {Path.GetFileName(sicherung)} neben der neuen");
            if (Directory.Exists(Path.Combine(install, rid)) || Directory.GetDirectories(install, "AoE_Evolutions_v*").Length > 0)
                verstoesse.Add($"{wer}: die neue Version liegt wieder in einem Unterordner statt an Ort und Stelle");
            string werk = Path.Combine(install, "update");
            if (Directory.Exists(werk) && Directory.GetFiles(werk, "*", SearchOption.AllDirectories).Length > 0)
                verstoesse.Add($"{wer}: im Arbeitsordner update/ liegen nach dem Update noch Dateien");
            if (gestartet.Count != 1 || gestartet[0].Exe != altExe || gestartet[0].Dir.TrimEnd(Path.DirectorySeparatorChar) != install)
                verstoesse.Add($"{wer}: gestartet wurde {string.Join(", ", gestartet)}, erwartet genau einmal {altExe} in {install}");
            if (upH.InstalledExe != altExe)
                verstoesse.Add($"{wer}: InstalledExe ist {upH.InstalledExe ?? "—"}, erwartet {altExe}");
            if (upH.EntryText() != "Starte v9.9.9 …" || upH.VersionLine() != $"Version {aktuell} – v9.9.9 startet, diese Version schließt sich")
                verstoesse.Add($"{wer}: nach Done heißen Eintrag und Zeile „{upH.EntryText()}“ / „{upH.VersionLine()}“");
            if (upH.CanStartUpdate)
                verstoesse.Add($"{wer}: nach Done lässt sich das Update erneut starten");
            if (mitMenue)
            {
                Abgleich(mH);
                if (Waehlbar(mH, 0) || Waehlbar(mH, UPDATE))
                    verstoesse.Add($"{wer}: nach Done sind „Neues Spiel“ oder „Update“ noch wählbar");
                bool erst = (bool)Methode("ExitAfterUpdate").Invoke(mH, null);
                bool zweit = (bool)Methode("ExitAfterUpdate").Invoke(mH, null);
                if (!erst || zweit || exits != 1)
                    verstoesse.Add($"{wer}: nach Done beendet sich die alte Version nicht genau einmal (ExitApp-Aufrufe {exits})");
            }

            // Nächster Start: die alte Exe läuft noch → Sicherung bleibt; danach ist alles weg
            if (laeuft is not null)
            {
                if (UpdateService.CleanupAfterUpdate(install, 1, 0) == 0)
                    verstoesse.Add($"{wer}: CleanupAfterUpdate meldet 0 Reste, obwohl die alte Exe noch läuft");
                laeuft.Kill();
                laeuft.WaitForExit(5000);
            }
            File.WriteAllText(Path.Combine(install, "Content", "x.xnb" + UpdateService.OldSuffix + "3"), "rest");
            int rest = UpdateService.CleanupAfterUpdate(install, 10, 100);
            if (rest != 0 || Directory.GetFiles(install, "*" + UpdateService.OldSuffix + "*", SearchOption.AllDirectories).Length > 0)
                verstoesse.Add($"{wer}: nach dem Aufräumen liegen noch Sicherungen in der Installation (gemeldet {rest})");
            if (Directory.Exists(werk))
                verstoesse.Add($"{wer}: nach dem Aufräumen gibt es den Arbeitsordner update/ noch");
            if (Lies(exeName) != "NEU-EXE" || Lies("nur-alt.txt") != "NUR-ALT")
                verstoesse.Add($"{wer}: das Aufräumen hat Dateien der Installation gelöscht");

            // ---- Falsche Prüfsumme: Abbruch, Installation unverändert, erneut versuchbar
            sums = $"deadbeef  {asset}";
            var upS = Neu(out var mS);
            upS.CheckLatest();
            string vorExe = Lies(exeName);
            upS.BeginUpdate();
            for (int i = 0; i < 800 && upS.UpdateActive; i++)
                System.Threading.Thread.Sleep(25);
            if (upS.UpdatePhase != UpdateService.Phase.Failed || !(upS.UpdatePhaseMessage ?? "").Contains("SHA256"))
                verstoesse.Add($"{wer}: bei falscher SHA256 ist die Phase {upS.UpdatePhase} ({upS.UpdatePhaseMessage}), erwartet Failed mit SHA256");
            if (Lies(exeName) != vorExe || Directory.GetFiles(install, "*" + UpdateService.OldSuffix + "*", SearchOption.AllDirectories).Length > 0)
                verstoesse.Add($"{wer}: bei falscher SHA256 wurde die Installation trotzdem angefasst");
            if (upS.EntryText() != "Update erneut versuchen" || !upS.CanStartUpdate)
                verstoesse.Add($"{wer}: nach dem Fehler heißt der Eintrag „{upS.EntryText()}“ (startbar {upS.CanStartUpdate}), erwartet „Update erneut versuchen“");
            if (upS.VersionLine() != $"Version {aktuell} – Update fehlgeschlagen: {upS.UpdatePhaseMessage}")
                verstoesse.Add($"{wer}: nach dem Fehler heißt die Versionszeile „{upS.VersionLine()}“");
            if (mitMenue)
            {
                Abgleich(mS);
                if (Text(mS, UPDATE) != "Update erneut versuchen" || !Waehlbar(mS, UPDATE) || !Waehlbar(mS, 0))
                    verstoesse.Add($"{wer}: nach dem Fehler ist „Update erneut versuchen“ ({Waehlbar(mS, UPDATE)}) oder „Neues Spiel“ ({Waehlbar(mS, 0)}) nicht wählbar");
            }

            // ---- Plattform-Zip fehlt im Release: sauberer Abbruch
            json = "{\"tag_name\":\"v9.9.9\",\"assets\":[]}";
            var upO = Neu(out _);
            upO.CheckLatest();
            upO.BeginUpdate();
            for (int i = 0; i < 800 && upO.UpdateActive; i++)
                System.Threading.Thread.Sleep(25);
            if (upO.UpdatePhase != UpdateService.Phase.Failed || !(upO.UpdatePhaseMessage ?? "").Contains("fehlt im Release"))
                verstoesse.Add($"{wer}: ohne Plattform-Zip im Release ist die Phase {upO.UpdatePhase} ({upO.UpdatePhaseMessage}), erwartet Failed „… fehlt im Release“");

            // ---- Schreibgeschützter Spielordner: Browser statt Selbst-Ersetzen
            UpdateService.InstallDir = Path.Combine(temp, "gibt-es-nicht");
            var upW = Neu(out _);
            upW.CheckLatest();
            geoeffnet = null;
            bool begonnen = upW.BeginUpdate();
            if (begonnen || upW.UpdateActive || geoeffnet != UpdateService.UpdateUrl(new Version(9, 9, 9)))
                verstoesse.Add($"{wer}: ohne Schreibrecht beginnt das Update ({begonnen}) oder öffnet {geoeffnet ?? "—"} statt der Download-Seite");
            if (upW.UpdatePhase != UpdateService.Phase.Idle || string.IsNullOrEmpty(upW.UpdatePhaseMessage)
                || upW.VersionLine() != $"Version {aktuell} – {upW.UpdatePhaseMessage}")
                verstoesse.Add($"{wer}: ohne Schreibrecht nennt die Zeile den Grund nicht („{upW.VersionLine()}“, Phase {upW.UpdatePhase})");
            if (Directory.Exists(UpdateService.InstallDir))
                verstoesse.Add($"{wer}: ohne Schreibrecht wurde der Spielordner trotzdem angelegt");

            // ---- Einträge passen auf die Platte: höchstens 24 Zeichen in jeder Phase
            foreach (var t in new[] { upH.EntryText(), upS.EntryText(), "Update auf v9.9.9" })
                if (t is null || t.Length > 24)
                    verstoesse.Add($"{wer}: der Update-Eintrag „{t}“ ist zu lang für eine Platte (höchstens 24 Zeichen)");
        }
        finally
        {
            UpdateService.FetchJson = altFetch;
            UpdateService.OpenUrl = altOpen;
            UpdateService.DownloadFile = altDl;
            UpdateService.FetchText = altText;
            UpdateService.StartApp = altApp;
            UpdateService.ExitApp = altExit;
            UpdateService.InstallDir = altInstall;
            UpdateService.WindowsDX = altDx;
            try { if (laeuft is not null && !laeuft.HasExited) { laeuft.Kill(); laeuft.WaitForExit(5000); } } catch { }
            try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { }
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine(mitMenue
                ? $"  ok  {wer}: Eintrag wie die anderen, nur mit Angebot; während des Updates Spielstart gesperrt; danach beendet sich die alte Version genau einmal"
                : $"  ok  {wer}: lädt die Zip der laufenden Variante, prüft SHA256, ersetzt die Installation an Ort und Stelle (auch bei laufender Exe), startet neu; Rücksicherung bei Fehlern; Aufräumen beim nächsten Start");
    }
}
