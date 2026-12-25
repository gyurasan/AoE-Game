# Plan: Dateien und Klassen über 250 Zeilen aufteilen

Stand 2026-12-20: **Schritt 0 bis 2 sind umgesetzt**, 3 und 4 sind geplant und geprobt. Wunsch: Code-Dateien mit mehr als 250 Zeilen wenn möglich
aufteilen.

## Ausgangslage

102 von 396 Code-Dateien haben mehr als 250 Zeilen. In ihnen stecken 72.000 der 100.000 Zeilen.

| Bereich | Dateien über 250 | Zeilen darin | größte Datei |
|---|---|---|---|
| Spiel (`AgeOfEvolutions.Core`) | 38 | 30.900 | `RTSGameplayScreen.cs` 11.084 |
| Ablaufprüfungen (`tools/spielablauf`) | 15 | 16.900 | `Program.cs` 12.107 |
| Unit-Tests (`tests/AoE.Tests`) | 19 | 9.100 | `ArmyCommanderTests.cs` 1.294 |
| Spielregeln (`src/AoE.Core`) | 12 | 7.300 | `EconomyAi.cs` 1.598 |
| Werkzeuge (Bilder, Ollama, KI-Prüfung, Partie) | 18 | 8.200 | `arbeit.py` 714 |

Zwei Dateien machen ein Drittel davon aus: `RTSGameplayScreen.cs` und `spielablauf/Program.cs`.

**Dateien teilen heißt nicht Klassen teilen.** `RTSGameplayScreen` liegt schon in 19 Dateien, ist aber weiter eine
einzige Klasse mit 17.550 Zeilen. `TileMap` hat 4.670 in mehreren Dateien. Mehr Dateien machen das Lesen und die
Arbeit der lokalen KI leichter (sie scheitert heute an der großen Datei). Erst eigene Klassen trennen aber die Teile
wirklich. Der Plan macht deshalb beides, in dieser Reihenfolge.

## Regeln

1. **Erst verschieben, dann verbessern.** In Schritt 1 bis 4 wandert Code unverändert: keine Umbenennung, keine
   geänderte Zeile in einer Methode. So lässt sich jeder Schritt maschinell prüfen.
2. **Ein Schritt, ein Commit.** Geht etwas schief, ist nur dieser Schritt zurückzunehmen.
3. **Nach Thema teilen, nicht nach Zeilenzahl.** Lieber 280 zusammenhängende Zeilen als zwei zerrissene Hälften.
4. **Statische Tabellen bleiben beisammen.** Greift ein statisches Feld auf ein anderes zu, müssen beide in derselben
   Datei stehen: Über Dateigrenzen hinweg legt C# die Reihenfolge nicht fest.

## Schritte

Schritt 0 bis 4 sind **Teil 1**. Er ist fertig geplant und auf einer Wegwerf-Kopie geprobt: jede Methode und jedes Feld
hat eine Zieldatei. Anleitung, Auftrag fürs Werkzeug und Abnahme liegen in
[tools/ollama-agent/vorbereitet/refactoring](../tools/ollama-agent/vorbereitet/refactoring/LIESMICH.md), alle Zieldateien
mit Inhalt und Länge in der [Dateiliste](../tools/ollama-agent/vorbereitet/refactoring/Dateiliste.md).

| Schritt | Datei | Zeilen heute | danach | größte Datei danach |
|---|---|---|---|---|
| 1 | `spielablauf/Program.cs` | 12.107 | 61 Dateien | 487 |
| 2 | `RTSGameplayScreen.cs` | 11.084 | 71 Dateien | 399 |
| 3 | `TileMap.cs` | 2.896 | 19 Dateien | 225 |
| 4 | `EconomyAi.cs` | 1.598 | 13 Dateien | 192 |
| 4 | `ArmyCommander.cs` | 1.439 | 9 Dateien | 245 |
| 4 | zehn kleinere Dateien der Spielregeln | 4.227 | 55 Dateien | 273 |

Danach sind noch 17 dieser Dateien länger als 250 Zeilen: zwölf enthalten eine einzige lange Methode (Schritt 7), vier
einen einzelnen Typ mit 252 bis 288 Zeilen, dazu `spielablauf/Program.cs` mit 455, bis Schritt 1b die Tabelle bringt.

### 0 · Werkzeug

- `tools/zerlegen` (schreibt die lokale KI) verteilt die Teile nach `plan.json` und ändert keine Codezeile. Der
  C#-Parser kommt aus dem installierten .NET-SDK.
- Die Abnahme vergleicht alte und neue Zeilen unabhängig vom Werkzeug.

### 1 · `tools/spielablauf/Program.cs`

Geringstes Risiko, weil kein Spielcode betroffen ist, und der größte Gewinn.

- Die Prüfungen sind heute lokale Funktionen. Sie werden Methoden der Klasse `Pruefungen`, lange Prüfungen bekommen
  eine eigene Datei, kurze stehen nach Thema zusammen. `Welt` zieht in eine eigene Datei.
- **1b:** Statt der 112 Abfragen `if (gruppen.Contains(…))` eine Tabelle: Gruppenname → Prüfung.
- **1c:** Zwei Beschreibungen stehen über der falschen Funktion (`Hafen`, `Zielen`) und wandern zurück.

### 2 · `RTSGameplayScreen.cs`

Weiter mit `partial`, wie bei den 18 vorhandenen Teildateien. Themen: Boden, Pflanzen, Tiere, Gebäude, Einheiten und
Nebel zeichnen; Leiste, Minikarte, Ersatzbilder; Eingabe, Auswahl, Angriff, Aufträge, Türen, Bauen, Ausbildung,
Forschung, Verteidigung; Laden, Ablauf, Klang, Spielstand, Kamera. Felder stehen bei den Methoden, die sie benutzen,
viel benutzte bleiben in der Hauptdatei.

### 3 · `TileMap.cs`

Karte, Inseln, Wasser, Rohstoffe, Startplätze, Wegsuche, Gebäude, Straßen, Felder und Gras, Sicht und vier Dateien für
die Tiere. `Building` bekommt eine eigene Datei.

### 4 · Spielregeln in `src/AoE.Core` (12 Dateien)

- **Je Typ eine Datei:** neun Dateien, zum Beispiel `UnitTypes.cs` mit 17 Typen.
- **Nach Aufgaben:** `EconomyAi`, `ArmyCommander` und `Formation` werden `partial`.

### 5 · Übrige Dateien des Spiels (rund 25)

`AiApiServer`, `UpdateService`, `Animationen`, `Raubtiere`, `Schatten`, `Schiffe`, `MainMenuScreen`, `AiFerry`,
`AiBridge`, `SaveGameMapper`, `InputState` und kleinere. Je Datei zwei bis vier Teile.

### 6 · Echte Klassen aus `RTSGameplayScreen` lösen

Erst hier ändert sich der Aufbau. Nur Teile, die wenig vom Rest brauchen, einzeln und in dieser Reihenfolge:

| Neue Klasse | Zeilen | Warum zuerst |
|---|---|---|
| Ersatzbilder und Bodentexturen | 575 | 20 Methoden, benutzen nur 5 Felder |
| Kamera und Koordinaten | 196 | benutzt 4 Felder |
| Niederlage-Regel | 60 | reine Regel, gehört zu den Spielregeln in `AoE.Core` |
| Minikarte und Alarme | 198 | benutzt 8 Felder |
| Arbeits- und Kampfklang | 216 | benutzt 10 Felder |

Leiste, Einheiten und Boden hängen an 20 bis 40 Feldern. Sie bleiben vorerst Teile derselben Klasse.

### 7 · Zu lange Methoden

Hier wird Code wirklich umgeschrieben, deshalb zuletzt und einzeln: `LoadContent` (380), `DrawUnits` (330),
`HandleRtsInput` (255), dazu `UpdateUnits` (212), `IssueCommand` (201) und `DrawUI` (191), die knapp darunter liegen.
Danach die sieben langen Prüfungen aus Schritt 1.

### 8 · Tests und Werkzeuge, nur bei Gelegenheit

19 Testdateien und 18 Werkzeuge. Geteilt wird, wenn man ohnehin daran arbeitet. Lohnend sind nur `ArmyCommanderTests`
(1.294) und `EconomyAiTests` (1.122).

## Was so bleibt

- `Resources.Designer.cs`: wird automatisch erzeugt.
- `Boden.fx`, `Jahreszeit.fx`: je ein zusammenhängender Shader.
- `Lang.En.cs`: eine Wörterliste.
- 16 Dateien mit 251 bis 300 Zeilen: Teilen bringt dort kaum etwas.

## Prüfung nach jedem Schritt

1. Das Werkzeug meldet: dieselben Methoden, derselbe Text.
2. Build DesktopGL ohne Fehler, alle Unit-Tests grün.
3. Alle Ablaufgruppen vorher und nachher auf denselben Karten (`saat=100`): dieselben Ergebnisse. `blick` schwankt auch
   dann und zählt nicht mit.
4. Nach Schritt 2, 6 und 7 zusätzlich das echte Spiel mit Fotos. Das Zeichnen prüft kein Test vollständig.

## Worauf zu achten ist

- `tools/spielablauf` greift über Namen auf private Felder und Methoden zu. Solange die Klasse gleich bleibt
  (Schritt 1 bis 5), stört das nicht. In Schritt 6 müssen die Prüfungen mitziehen.
- 41 alte Abnahmeskripte in `tools/ollama-agent/checks` nennen eine der Dateien, die in Teil 1 geteilt werden. Sie
  gehören zu erledigten Aufgaben und werden nicht angepasst; `run_tasks.py --recheck` meldet sie danach als rot.
- `docs/PROJEKT_STRUKTUR.md` beschreibt die Dateien und wird je Schritt nachgezogen.
- `git blame` zeigt für verschobene Zeilen den neuen Commit. `git blame -C` findet den alten.

## Empfehlung

Schritt 0 bis 4 nacheinander, mit einem Commit nach jedem Schritt: Das löst die großen Brocken bei kleinem Risiko. Danach neu entscheiden, ob 5 bis 7 sich
lohnen.
