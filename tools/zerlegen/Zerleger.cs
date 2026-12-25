using System.Text.RegularExpressions;

/// <summary>Verteilt die Teile einer Quelldatei auf Zieldateien. Ändert keine Codezeile und fasst keine Datei an.</summary>
static class Zerleger
{
    /// <summary>Ergebnis: Dateiname -> neuer Inhalt; null heißt, die Datei wird gelöscht.</summary>
    public static Dictionary<string, string> Zerlege(PlanQuelle plan, Quelltext quelle, string name, List<string> hinweise)
    {
        if (plan.Art == "je Typ") return JeTyp(plan, quelle, name);
        var ergebnis = new Dictionary<string, string>();
        var verschoben = new List<Teil>();
        var bekannteNamen = new HashSet<string>();
        foreach (var datei in plan.Dateien)
            foreach (var teil in datei.Teile)
                bekannteNamen.Add(teil.Name);

        foreach (var datei in plan.Dateien)
        {
            var teile = FindeTeile(datei, plan, quelle);
            if (datei.Datei == name) continue; // Der Rest bleibt in der Quelle; FindeTeile hat ihn geprüft.
            verschoben.AddRange(teile);
            ergebnis[datei.Datei] = NeueDatei(datei, teile, plan, quelle);
        }
        foreach (var teil in quelle.Teile)
            if (IstKandidat(teil, plan) && !bekannteNamen.Contains(teil.Name))
                hinweise.Add($"{plan.Quelle}: {teil.Name} steht nicht im Plan und bleibt");
        ergebnis[name] = Restdatei(plan, quelle, verschoben);
        return ergebnis;
    }

    static List<Teil> FindeTeile(PlanDatei datei, PlanQuelle plan, Quelltext quelle)
    {
        var kandidaten = Kandidaten(datei, plan, quelle);
        var ergebnis = new List<Teil>();
        foreach (var geplant in datei.Teile)
        {
            Teil treffer = null;
            foreach (var kandidat in kandidaten)
                if (kandidat.Name == geplant.Name) { treffer = kandidat; break; }
            if (treffer == null) throw new ZerlegeFehler($"{datei.Datei}: {geplant.Name} fehlt in der Quelle");
            ergebnis.Add(treffer);
        }
        ergebnis.Sort((a, b) => a.Von.CompareTo(b.Von));
        return ergebnis;
    }

    static List<Teil> Kandidaten(PlanDatei datei, PlanQuelle plan, Quelltext quelle)
    {
        var ergebnis = new List<Teil>();
        foreach (var teil in quelle.Teile)
        {
            if (IstTypdatei(datei) || plan.Art == "je Typ")
            {
                if (teil.Typ == "" && teil.Art == "typ") ergebnis.Add(teil);
            }
            else if (plan.Art == "partial" && teil.Typ == plan.Klasse) ergebnis.Add(teil);
            else if (plan.Art == "lokale Funktionen in Klasse" && teil.Typ == "" && teil.Art == "lokal") ergebnis.Add(teil);
        }
        return ergebnis;
    }

    static bool IstTypdatei(PlanDatei datei)
    {
        foreach (var teil in datei.Teile)
            if (!teil.Art.StartsWith("typ") || teil.Name.Contains(".")) return false;
        return true;
    }

    static bool IstKandidat(Teil teil, PlanQuelle plan)
    {
        if (plan.Art == "partial") return teil.Typ == plan.Klasse;
        if (plan.Art == "lokale Funktionen in Klasse") return teil.Typ == "" && teil.Art == "lokal";
        return false;
    }

    static string NeueDatei(PlanDatei datei, List<Teil> teile, PlanQuelle plan, Quelltext quelle)
    {
        bool typdatei = IstTypdatei(datei);
        var texte = new List<string>();
        foreach (var teil in teile)
        {
            string text = quelle.Text(teil);
            if (!typdatei && plan.Art == "lokale Funktionen in Klasse") text = LokaleText(text);
            texte.Add(text);
        }
        if (typdatei) return Fertig(Kopf(quelle) + string.Join("\n\n", texte));

        string klassenzeile;
        if (plan.Art == "partial")
        {
            string modifizierer = Modifizierer(quelle, plan.Klasse);
            if (!HatPartial(modifizierer)) modifizierer += " partial";
            klassenzeile = $"{modifizierer} class {plan.Klasse}";
        }
        else klassenzeile = $"static partial class {plan.Klasse}";
        string rumpf = klassenzeile + "\n{\n";
        if (texte.Count > 0) rumpf += string.Join("\n\n", texte) + "\n";
        return Fertig(Kopf(quelle) + rumpf + "}");
    }

    static string Modifizierer(Quelltext quelle, string klasse)
    {
        int index = Klassenzeile(quelle, klasse);
        if (index < 0) throw new ZerlegeFehler($"Klasse {klasse} nicht gefunden");
        string zeile = quelle.Zeilen[index];
        return zeile.Substring(0, zeile.IndexOf(" class ", StringComparison.Ordinal));
    }

    static int Klassenzeile(Quelltext quelle, string klasse)
    {
        string muster = $@"^(public|internal)[a-z ]* class {Regex.Escape(klasse)}\b";
        for (int i = 0; i < quelle.Zeilen.Length; i++)
            if (Regex.IsMatch(quelle.Zeilen[i], muster)) return i;
        return -1;
    }

    static bool HatPartial(string text) => Regex.IsMatch(text, @"\bpartial\b");

    static string Restdatei(PlanQuelle plan, Quelltext quelle, List<Teil> verschoben)
    {
        var entfernen = new HashSet<int>();
        foreach (var teil in verschoben)
            for (int i = teil.Von - 1; i < teil.Bis; i++) entfernen.Add(i);
        int klassenzeile = Klassenzeile(quelle, plan.Klasse);
        if (plan.Art == "partial" && klassenzeile < 0) throw new ZerlegeFehler($"Klasse {plan.Klasse} nicht gefunden");
        string modifizierer = klassenzeile < 0 ? "" : ModifiziererAusZeile(quelle.Zeilen[klassenzeile]);
        var zeilen = new List<string>();
        for (int i = 0; i < quelle.Zeilen.Length; i++)
        {
            if (entfernen.Contains(i)) continue;
            if (plan.Art == "lokale Funktionen in Klasse" && i == klassenzeile) continue;
            string zeile = quelle.Zeilen[i];
            if (plan.Art == "partial" && i == klassenzeile && !HatPartial(modifizierer))
                zeile = zeile.Replace(" class ", " partial class ");
            zeilen.Add(zeile);
        }
        if (plan.Art == "lokale Funktionen in Klasse")
        {
            int index = zeilen.FindLastIndex(z => z.StartsWith("using "));
            zeilen.Insert(index + 1, $"using static {plan.Klasse};");
        }
        return Fertig(string.Join("\n", zeilen));
    }

    static string ModifiziererAusZeile(string zeile) =>
        zeile.Substring(0, zeile.IndexOf(" class ", StringComparison.Ordinal));

    static Dictionary<string, string> JeTyp(PlanQuelle plan, Quelltext quelle, string name)
    {
        var bekannteNamen = new HashSet<string>();
        foreach (var datei in plan.Dateien)
            foreach (var teil in datei.Teile)
                bekannteNamen.Add(teil.Name);
        foreach (var teil in quelle.Teile)
            if (teil.Typ == "" && teil.Art == "typ" && !bekannteNamen.Contains(teil.Name))
                throw new ZerlegeFehler($"{plan.Quelle}: {teil.Name} steht nicht im Plan");

        var ergebnis = new Dictionary<string, string>();
        bool quelleVorhanden = false;
        foreach (var datei in plan.Dateien)
        {
            if (!IstTypdatei(datei)) throw new ZerlegeFehler($"{datei.Datei}: keine Typdatei");
            if (datei.Datei == name) quelleVorhanden = true;
            ergebnis[datei.Datei] = NeueDatei(datei, FindeTeile(datei, plan, quelle), plan, quelle);
        }
        if (!quelleVorhanden) ergebnis[name] = null!;
        return ergebnis;
    }

    static string Kopf(Quelltext quelle)
    {
        string kopf = quelle.Usings.Count == 0 ? "" : string.Join("\n", quelle.Usings) + "\n\n";
        return quelle.Namensraum == null ? kopf : kopf + quelle.Namensraum + "\n\n";
    }

    static string LokaleText(string text)
    {
        var treffer = Regex.Match(text, @"^( *)static", RegexOptions.Multiline);
        bool schonEingerueckt = treffer.Success && treffer.Groups[1].Value.Length > 0;
        if (treffer.Success)
        {
            string ersetzung = treffer.Groups[1].Value + "internal static";
            text = text.Substring(0, treffer.Index) + ersetzung + text.Substring(treffer.Index + treffer.Length);
        }
        if (schonEingerueckt) return text;
        var zeilen = text.Split('\n');
        for (int i = 0; i < zeilen.Length; i++)
            if (zeilen[i].Length > 0) zeilen[i] = "    " + zeilen[i];
        return string.Join("\n", zeilen);
    }

    static string Fertig(string text) => Regex.Replace(text, @"\n{3,}", "\n\n").TrimEnd('\n') + "\n";
}
