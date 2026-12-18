using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Settings;
using AoE.Core.Economy;
using AoE.Core.World;
using Xunit;
using Season = AoE.Core.World.Season;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AoE.Tests;

/// <summary>
/// Sprachwahl Deutsch / Englisch (Nutzer 2026-12-13: „Im Hauptfenster sollte die Sprache auswählbar
/// angezeigt werden. Deutsch (default) und Englisch“). Der Spielcode bleibt deutsch; übersetzt wird
/// bei der Anzeige über Lang.T, Lang.F und Lang.N. Diese Prüfung liest den Quelltext des Spiels:
/// - jeder feste Text in Lang.T("…"), Lang.F("…") und Lang.N("…") hat eine englische Übersetzung,
///   ebenso jede deutsche Text-Konstante (const string … = "…"), die über Lang.T angezeigt wird;
/// - kein deutsch aussehender Text steht ohne Lang im Spielcode - außer Bildpfaden, Protokollzeilen,
///   Ausnahmen für Programmierfehler, Namen, die zugleich Kennungen sind (übersetzt beim Zeichnen),
///   und den Dateien, die keine Oberfläche zeigen (FREIE_DATEIEN);
/// - jeder Name, den das Spiel anzeigt (Gebäude, Einheiten, Forschungen, Zeitalter, Jahreszeiten,
///   Rohstoffe, Karten, Einstellungen), hat eine Übersetzung;
/// - Übersetzungen haben dieselben Platzhalter wie das Deutsche und keine deutschen Buchstaben.
/// Die Tests stellen Lang.Current nicht um: andere Tests laufen parallel und erwarten Deutsch.
/// </summary>
public class LangTests
{
    // Dateien ohne Oberfläche: Protokolle der KI und der Musik, Namentabellen (übersetzt beim
    // Zeichnen, geprüft in Namen_Haben_Eine_Uebersetzung), der Volksbonus wird nicht angezeigt
    private static readonly string[] FREIE_DATEIEN =
    {
        "AI/", "Audio/", "Diagnostics/", "Localization/",
        "Data/CoreUnits.cs", "Data/CoreBuildings.cs", "Data/MapSettings.cs", "Data/Player.cs",
    };

    // Sieht nach deutschem Anzeigetext aus: Umlaut, ß oder ein deutsches Wort der Oberfläche
    private static readonly Regex DEUTSCH = new(
        @"[äöüÄÖÜß]|\b(der|die|das|und|nicht|ist|ein|eine|einen|wird|auf|für|mit|von|zum|zur|im|den|dem|des|bei|nur|noch|erst|kein|keine|hier|oder|wählen|starten|zurück|Einheiten|Spiel|Spielstand|Karte|Gebäude|Rohstoffe|Nahrung|Holz|Stein|Bev|braucht|erreicht|zerstört|besiegt|erforscht|setzen|Abbrechen|Linksklick|Rechtsklick|Klick|Taste|Warteschlange|bildet|forscht|baut|Bau|Reparatur|Traglast|ausgewählt|untätig|Untätig|Einstellungen|Beenden|Neues|Fenster|Vollbild|Anzeige|Lautstärke|Musik|Startkapital|Sammeln|Produktion|Jahreszeiten|Zurück|Ja|Nein|Lädt|Fortsetzen|Sprache|Zeitalter|Aufstieg|Frühling|Sommer|Herbst|Frost)\b");

    private static readonly Regex PLATZHALTER = new(@"\{(\d+)(?:[:,][^}]*)?\}");

    private static string SpielOrdner()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "AgeOfEvolutions", "AgeOfEvolutions.Core")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "AgeOfEvolutions", "AgeOfEvolutions.Core");
    }

    private sealed record Fund(string Datei, int Zeile, string Text, bool Interpoliert, string Davor, string ZeileText);

    [Fact]
    public void Jeder_Text_Im_Spiel_Hat_Eine_Uebersetzung_Oder_Ist_Keine_Anzeige()
    {
        string root = SpielOrdner();
        var fehler = new List<string>();
        int gelesen = 0;
        foreach (var pfad in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(root, pfad).Replace('\\', '/');
            if (rel.Contains("/bin/") || rel.Contains("/obj/") || rel.StartsWith("bin/") || rel.StartsWith("obj/"))
                continue;
            string quelle = File.ReadAllText(pfad);
            string[] zeilen = quelle.Split('\n');
            bool frei = FREIE_DATEIEN.Any(f => rel.StartsWith(f, StringComparison.Ordinal));
            foreach (var f in Zeichenketten(rel, quelle, zeilen))
            {
                gelesen++;
                string davor = f.Davor.TrimEnd();
                bool inLang = davor.EndsWith("Lang.T(") || davor.EndsWith("Lang.F(") || davor.EndsWith("Lang.N(");
                if (inLang)
                {
                    if (f.Interpoliert)
                        fehler.Add($"{rel}:{f.Zeile}: Lang mit $\"…\" - fester Text mit {{0}} nötig: {f.Text}");
                    else if (!Lang.EnglishTexts.ContainsKey(f.Text))
                        fehler.Add($"{rel}:{f.Zeile}: keine Übersetzung für „{f.Text}“");
                    continue;
                }
                if (!DEUTSCH.IsMatch(f.Text))
                    continue;
                if (Regex.IsMatch(davor, @"const string \w+ =$"))
                {
                    if (!Lang.EnglishTexts.ContainsKey(f.Text))
                        fehler.Add($"{rel}:{f.Zeile}: Konstante ohne Übersetzung: „{f.Text}“");
                    continue;
                }
                if (frei || Erlaubt(f))
                    continue;
                fehler.Add($"{rel}:{f.Zeile}: deutscher Text ohne Lang: „{f.Text}“");
            }
        }
        Assert.True(gelesen > 500, $"nur {gelesen} Zeichenketten gelesen - stimmt der Ordner {root}?");
        Assert.True(fehler.Count == 0, string.Join("\n", fehler));
    }

    /// <summary>Kein Anzeigetext: Bildpfad, Protokoll, Programmierfehler oder ein Name, der Kennung ist.</summary>
    private static bool Erlaubt(Fund f)
    {
        if (f.Text.Contains('/') && !f.Text.Contains(' '))
            return true;   // Bildpfad wie „Einheiten/spaeher“
        if (Regex.IsMatch(f.ZeileText, @"Console\.Write|GameLog\.|Debug\.Write|Trace\.|throw new|nameof\("))
            return true;   // Protokoll oder Ausnahme für Programmierfehler
        if (!f.Text.Contains(' ') && Lang.EnglishTexts.ContainsKey(f.Text))
            return true;   // ein Name wie „Mühle“: Kennung, angezeigt über Lang.T
        if (Enum.GetValues<Tech>().Any(t => TechRules.NameOf(t) == f.Text) && Lang.EnglishTexts.ContainsKey(f.Text))
            return true;   // ebenso eine Forschung aus zwei Wörtern wie „Schwerer Armbrustschütze“ (NameIcons)
        return false;
    }

    // --- ein kleiner C#-Lexer: Kommentare, Zeichen, "…", @"…", $"…" mit Löchern, """…""" ----------

    private static IEnumerable<Fund> Zeichenketten(string datei, string s, string[] zeilen)
    {
        var funde = new List<Fund>();
        int i = 0;
        while (i < s.Length)
        {
            char c = s[i];
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '/') { i = Zeilenende(s, i); continue; }
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '*') { i = s.IndexOf("*/", i + 2, StringComparison.Ordinal) + 2; continue; }
            if (c == '\'') { i = ZeichenEnde(s, i); continue; }
            if (IstZeichenkette(s, i))
            {
                i = Lies(datei, s, zeilen, i, funde);
                continue;
            }
            i++;
        }
        return funde;
    }

    private static int Zeilenende(string s, int i)
    {
        int e = s.IndexOf('\n', i);
        return e < 0 ? s.Length : e;
    }

    private static int ZeichenEnde(string s, int i)
    {
        int j = i + 1;
        while (j < s.Length && s[j] != '\'')
            j += s[j] == '\\' ? 2 : 1;
        return j + 1;
    }

    private static bool IstZeichenkette(string s, int i)
    {
        int j = i;
        while (j < s.Length && (s[j] == '$' || s[j] == '@') && j - i < 3) j++;
        return j < s.Length && s[j] == '"' && (j == i || s[i] == '$' || s[i] == '@');
    }

    /// <summary>Liest die Zeichenkette ab <paramref name="start"/> und alle in ihren Löchern; gibt das Ende zurück.</summary>
    private static int Lies(string datei, string s, string[] zeilen, int start, List<Fund> funde)
    {
        int j = start;
        bool interp = false, verb = false;
        while (s[j] == '$' || s[j] == '@')
        {
            if (s[j] == '$') interp = true; else verb = true;
            j++;
        }
        int zeile = 1 + s.Take(start).Count(ch => ch == '\n');
        int zeilenStart = s.LastIndexOf('\n', Math.Max(0, start - 1)) + 1;
        string davor = s.Substring(zeilenStart, start - zeilenStart);
        // die Zeile davor mit: eine Ausnahme wie throw new …(\n "Text") beginnt dort
        string zeileText = (zeile >= 2 ? zeilen[zeile - 2] : "") + "\n" + zeilen[zeile - 1];
        if (string.CompareOrdinal(s, j, "\"\"\"", 0, 3) == 0)
        {
            int e = s.IndexOf("\"\"\"", j + 3, StringComparison.Ordinal);
            funde.Add(new Fund(datei, zeile, s.Substring(j + 3, e - j - 3), interp, davor, zeileText));
            return e + 3;
        }
        j++;
        var text = new StringBuilder();
        while (true)
        {
            char c = s[j];
            if (interp && c == '{')
            {
                if (s[j + 1] == '{') { text.Append('{'); j += 2; continue; }
                int tiefe = 1;
                j++;
                text.Append("{…}");
                while (tiefe > 0)
                {
                    char d = s[j];
                    if (IstZeichenkette(s, j)) { j = Lies(datei, s, zeilen, j, funde); continue; }
                    if (d == '\'') { j = ZeichenEnde(s, j); continue; }
                    if (d == '{') tiefe++;
                    else if (d == '}') tiefe--;
                    j++;
                }
                continue;
            }
            if (interp && c == '}' && s[j + 1] == '}') { text.Append('}'); j += 2; continue; }
            if (verb)
            {
                if (c == '"')
                {
                    if (j + 1 < s.Length && s[j + 1] == '"') { text.Append('"'); j += 2; continue; }
                    break;
                }
                text.Append(c);
                j++;
                continue;
            }
            if (c == '\\')
            {
                text.Append(s[j + 1] switch { 'n' => '\n', 't' => '\t', '"' => '"', '\\' => '\\', var x => x });
                j += 2;
                continue;
            }
            if (c == '"') break;
            text.Append(c);
            j++;
        }
        funde.Add(new Fund(datei, zeile, text.ToString(), interp, davor, zeileText));
        return j + 1;
    }

    // --- Namen ------------------------------------------------------------------------------

    private static IEnumerable<string> AngezeigteNamen()
    {
        foreach (var t in Enum.GetValues<UnitType>()) yield return CoreUnits.GermanName(t);
        foreach (var t in Enum.GetValues<Tech>()) { yield return TechRules.NameOf(t); yield return TechRules.EffectOf(t); }
        foreach (var a in Enum.GetValues<Age>()) yield return AgeRules.NameOf(a);
        foreach (var s in Enum.GetValues<Season>()) yield return SeasonRules.Name(s);
        foreach (var m in new[] { MapSize.Standard, MapSize.Continent, MapSize.World }) yield return MapSizes.Name(m);
        foreach (var m in Enum.GetValues<MapStyle>()) yield return MapStyles.Name(m);
        foreach (var n in GameplayOptions.AiNames) yield return n;
        foreach (var n in GameplayOptions.CapitalNames) yield return n;
        foreach (var n in new[] { "Nahrung", "Holz", "Gold", "Stein" })
        {
            yield return n;
            yield return n + " kaufen";
            yield return n + " verkaufen";
        }
        foreach (var n in new[] { "Stadtzentrum", "Zeitalter", "Untätig", "Angriff", "Verteidigung" }) yield return n;
        // Die Gebäudenamen der Bautasten - zugleich die Gebäudetypen der Karte
        var feld = typeof(RTSGameplayScreen).GetField("BuildMenu", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(feld);
        foreach (var eintrag in (Array)feld!.GetValue(null)!)
            yield return (string)eintrag.GetType().GetField("Item3")!.GetValue(eintrag)!;
    }

    [Fact]
    public void Namen_Haben_Eine_Uebersetzung()
    {
        var fehlt = AngezeigteNamen().Distinct().Where(n => !Lang.EnglishTexts.ContainsKey(n)).ToList();
        Assert.True(fehlt.Count == 0, "ohne Übersetzung: " + string.Join(", ", fehlt));
    }

    [Fact]
    public void Uebersetzungen_Haben_Dieselben_Platzhalter_Und_Keine_Deutschen_Buchstaben()
    {
        var fehler = new List<string>();
        foreach (var (de, en) in Lang.EnglishTexts)
        {
            var a = PLATZHALTER.Matches(de).Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x);
            var b = PLATZHALTER.Matches(en).Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x);
            if (!a.SequenceEqual(b))
                fehler.Add($"Platzhalter: „{de}“ → „{en}“");
            if (Regex.IsMatch(en, "[äöüÄÖÜß]"))
                fehler.Add($"deutsche Buchstaben: „{en}“");
            if (string.IsNullOrWhiteSpace(en))
                fehler.Add($"leer: „{de}“");
            // string.Format darf mit den Platzhaltern nicht scheitern
            try { string.Format(en, "a", "b", "c", "d"); }
            catch (FormatException) { fehler.Add($"Format: „{en}“"); }
        }
        Assert.True(fehler.Count == 0, string.Join("\n", fehler));
    }

    [Fact]
    public void Deutsch_Ist_Der_Standard_Und_Gibt_Den_Text_Unveraendert_Zurueck()
    {
        Assert.Equal(UiLanguage.Deutsch, (UiLanguage)new AgeOfEvolutionsSettings().UiLanguage);
        Assert.Equal(UiLanguage.Deutsch, Lang.Current);
        Assert.Equal("Haus", Lang.T("Haus"));
        Assert.Equal("Bev. 4/25", Lang.F("Bev. {0}/{1}", 4, 25));
        Assert.Equal("Sprache: Deutsch", Lang.MenuEntry);
        Assert.Null(Lang.T(null!));
    }

    [Theory]
    [InlineData("Haus", "House")]
    [InlineData("Dunkle Zeit", "Dark Age")]
    [InlineData("Herbst", "Autumn")]
    [InlineData("Einstellungen", "Settings")]
    public void Englische_Stichproben(string de, string en)
    {
        Assert.Equal(en, Lang.EnglishTexts[de]);
    }
}
