# Refactoring Teil 1 · große Dateien zerlegen

Stand 2026-12-20: **Das Werkzeug, Schritt 1 (`tools/spielablauf`) und Schritt 2 (`RTSGameplayScreen`) sind fertig, es folgt Schritt 3.**
Überblick und Gründe stehen in
[docs/Refactoring-Dateigroessen.md](../../../../docs/Refactoring-Dateigroessen.md), alle Zieldateien in
[Dateiliste.md](Dateiliste.md).

| Datei | Zweck |
|---|---|
| `plan.json` | welcher Teil in welche Datei kommt, nach Signatur (nicht nach Zeilennummer) |
| `auftraege_werkzeug.md` | Aufträge RF0a bis RF0e für die lokale KI: das Werkzeug `tools/zerlegen` |
| `eintragen.py` | trägt sie in `tasks.json` ein |
| `pruefe_teile.py` | Abnahme: Das Werkzeug findet jeden Teil des Plans genau einmal (nur vor Schritt 1) |
| `pruefe_werkzeug.py` | Abnahme: ganzer Plan auf einer Kopie, Vergleich, Build (nur vor Schritt 1) |
| `pruefe_zerlegung.py` | Vergleich alt gegen neu: gleiche Zeilen, gleiche Reihenfolge, Größe |

## Ablauf

Vorher muss alles committet sein. Auf dem Mac `python3` statt `py`.

1. **Erledigt: Werkzeug bauen (lokale KI).** Als ein Auftrag war es zu groß, das Modell dachte bis zur Zeitgrenze nach.
   Vier Aufträge mit je einer Datei und festem Gerüst gingen, dazu eine kurze Nachbesserung. Wichtig war der Satz
   „Rufe read_file und list_dir NICHT auf“, sonst las es den ganzen Ordner und vergaß den Auftrag.
2. **Vergleichswerte holen:** alle Ablaufgruppen mit `saat=100` laufen lassen und die Ausgabe aufheben.
3. **Schritt für Schritt** (1 und 2 sind erledigt), N = 3, 4:
   - `dotnet run --project tools/zerlegen -- tools/ollama-agent/vorbereitet/refactoring/plan.json --wurzel . --schritt N`
   - `py tools/ollama-agent/vorbereitet/refactoring/pruefe_zerlegung.py --schritt N`
   - DesktopGL, `tools/ai-pruefung` und `tools/kartenpruefung` bauen, `dotnet test`, dieselben Ablaufgruppen mit
     `saat=100`: Ergebnis wie in 2.
   - Anhalten. Der Nutzer prüft und committet, erst dann kommt der nächste Schritt.
4. **Schritt 1b und 1c (lokale KI)**, offen, Aufträge noch schreiben:
   - **1b:** In `spielablauf/Program.cs` stehen 112 Abfragen `if (gruppen.Contains(…))`. Daraus wird eine Tabelle
     in eigener Datei: Gruppe, Titel, nur auf Karte 1, Aufruf. Blöcke mit eigener Rechnung (`bauen`) werden eine
     Methode. Der Kopfkommentar wandert zu den Prüfungen, die er beschreibt. Abnahme: dieselben Gruppen, dieselben
     Ausgaben in derselben Reihenfolge.
   - **1c:** Kommentare an der falschen Stelle: Über `Hafen` steht die Beschreibung von `Werkstatt`, über `Zielen`
     die von `Welt`.

## Was die Probe gezeigt hat

Der Plan wurde am 2026-12-20 auf einer Wegwerf-Kopie von Commit `512684c` angewendet.

- Alle Builds ohne Fehler, `dotnet test` 1201/1201, 106 Ablaufgruppen mit `saat=100` ohne Unterschied zum Original.
- Auch mit fester Saat schwanken von Lauf zu Lauf: `blick`, die Zahl der KI-Forschungen in `kiforschung` (15 bis 17), die
  Jagdzeit in `jagd` und Zeiten in `api`. Lässt man eine Gruppe weg, ändern sich Werte in späteren Gruppen. Zum Vergleich
  also beide Stände mit genau derselben Gruppenliste laufen lassen.
- Die Gruppe `blick` schwankt besonders, auf beiden Ständen gleich oft (8 und 9 von 12 Läufen rot). Sie
  taugt nicht zum Vergleich.
- `dotnet format` ohne `--include` sortiert auch fremde Dateien um. Überflüssige `using`-Zeilen entfernt es nur, wenn
  IDE0005 vorher auf Warnung steht.
- `Anlegen` ist im Original eingerückt, alle anderen Prüfungen nicht.
- `Products` und `VillagerCost` müssen in derselben Datei bleiben, weil die eine Tabelle die andere liest.

## Wenn sich der Code bis dahin ändert

Neue Methoden, die der Plan nicht kennt, bleiben in der Quelldatei, und das Werkzeug nennt sie. Fehlt eine geplante
Methode oder heißt sie anders, bricht es ab; dann `plan.json` anpassen. Die Grenzen für die langen Dateien stehen in
`pruefe_zerlegung.py` unter `GROSS`.

## Wie der Plan entstand

`nemochonk-nano` mit drei Agenten zugleich: zwei ordneten jede Methode unabhängig einem Thema zu, einer entschied bei
Uneinigkeit, einer schnitt zu große Themen in Dateien. Bei `RTSGameplayScreen` waren sich die ersten beiden bei 249 von
281 Methoden einig. Die ganze Klasse in einer Frage ging nicht: Das Modell dachte bis zur Grenze nach und antwortete
nicht. Mit 28 Methoden je Frage klappte es. Danach von Claude durchgesehen: Dateinamen, rund 25 Methoden umsortiert
oder nachgetragen, Felder nach Benutzung verteilt.
