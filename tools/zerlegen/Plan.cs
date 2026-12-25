using System.Text.Json;

/// <summary>Ein Teil laut Plan. Art: methode, lokal, konstruktor, feld, eigenschaft, typ oder typ:… . Name: siehe <see cref="Teil.Name"/>.</summary>
record PlanTeil(string Art, string Name);

record PlanDatei(string Datei, List<PlanTeil> Teile);

/// <summary>Eine Quelldatei mit ihren Zieldateien. Art: "partial", "lokale Funktionen in Klasse" oder "je Typ"; Klasse ist dann null.</summary>
record PlanQuelle(int Schritt, string Quelle, string Klasse, string Art, List<PlanDatei> Dateien);

/// <summary>Etwas passt nicht zusammen. Das Werkzeug meldet den Text und schreibt nichts.</summary>
class ZerlegeFehler(string text) : Exception(text);

static class Plan
{
    /// <summary>
    /// Liest plan.json: {"quellen":[{"schritt":1,"quelle":"…","klasse":"…" oder null,"art":"…","dateien":[{"datei":"…",
    /// "inhalt":"…","teile":[{"art":"…","teil":"…"}]}]}]}. "teil" wird PlanTeil.Name, "inhalt" bleibt weg. Mit schritt nur
    /// dessen Quellen; gibt es keine, ein ZerlegeFehler.
    /// </summary>
    public static List<PlanQuelle> Lies(string pfad, int? schritt)
    {
        using JsonDocument dokument = JsonDocument.Parse(File.ReadAllText(pfad));
        List<PlanQuelle> quellen = new();
        foreach (JsonElement element in dokument.RootElement.GetProperty("quellen").EnumerateArray())
        {
            int quellenSchritt = element.GetProperty("schritt").GetInt32();
            if (schritt.HasValue && quellenSchritt != schritt.Value)
            {
                continue;
            }

            List<PlanDatei> dateien = new();
            foreach (JsonElement datei in element.GetProperty("dateien").EnumerateArray())
            {
                List<PlanTeil> teile = new();
                foreach (JsonElement teil in datei.GetProperty("teile").EnumerateArray())
                {
                    teile.Add(new PlanTeil(
                        teil.GetProperty("art").GetString()!,
                        teil.GetProperty("teil").GetString()!));
                }

                dateien.Add(new PlanDatei(datei.GetProperty("datei").GetString()!, teile));
            }

            JsonElement klasse = element.GetProperty("klasse");
            string? klasseName = klasse.ValueKind == JsonValueKind.Null ? null : klasse.GetString();
            quellen.Add(new PlanQuelle(
                quellenSchritt,
                element.GetProperty("quelle").GetString()!,
                klasseName!,
                element.GetProperty("art").GetString()!,
                dateien));
        }

        if (quellen.Count == 0)
        {
            throw new ZerlegeFehler("Der Plan enthält keine passenden Quellen.");
        }

        return quellen;
    }
}
