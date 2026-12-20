# Plan: Dateien und Klassen über 250 Zeilen aufteilen

Stand 2026-12-20, **nur geplant, nichts umgebaut**. Wunsch: Code-Dateien mit mehr als 250 Zeilen wenn möglich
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

### 0 · Vorbereiten

- Offene Änderungen (sieben Korrekturen, Burg und Universität) zuerst committen, sonst vermischt sich alles.
- Kleines Werkzeug `tools/zerlegen`: verschiebt genannte Methoden samt Kommentar in eine neue `partial`-Datei und
  prüft, dass vorher und nachher genau dieselben Methoden mit demselben Text da sind.
- Eine Liste der Dateien über 250 Zeilen als Prüfung, damit die Zahl nicht wieder wächst.

### 1 · `tools/spielablauf/Program.cs` (12.107 → rund 60 Dateien)

Geringstes Risiko, weil kein Spielcode betroffen ist, und der größte Gewinn.

- Je Prüfgruppe eine Datei, wie es `Kloster.cs`, `Konter.cs` oder `BurgUni.cs` schon vormachen.
- Die Hilfsklasse `Welt` (278 Zeilen) bekommt eine eigene Datei.
- Statt der langen Kette aus `if (gruppen.Contains(…))` eine Tabelle: Gruppenname → Prüfung.
- Sieben Prüfungen sind einzeln länger als 250 Zeilen (`Hafen` 462, `Schatten` 438, `UpdateMenue` 382,
  `FormationMarsch` 354, `Forschung` 347, `Tuerweg` 341, `Sichtkontakt` 306). Sie bekommen hier nur eine eigene Datei.

### 2 · `RTSGameplayScreen.cs` (11.084 → rund 45 Dateien)

Weiter mit `partial`, wie bei den 18 vorhandenen Teildateien. In drei Teilschritten, nach jedem wird geprüft:

| Teil | Themen | Zeilen |
|---|---|---|
| 2a Zeichnen | Boden und Straßen, Gras und Felder, Bäume und Tiere, Gebäude, Einheiten, Nebel, Leiste, Minikarte, Ersatzbilder | 4.700 |
| 2b Befehle und Regeln | Eingabe, Auswahl, Angriff, Aufträge und Wege, Türen, Bauen, Reparatur, Ausbildung, Forschung, Markt, Verteidigung | 4.100 |
| 2c Rahmen | Felder und Tabellen, Laden, Ablauf, Klang, Spielstand, Niederlage, Kamera | 2.300 |

Im Rest bleiben Felder, Konstruktor und der Ablauf eines Spielschritts.

### 3 · `TileMap.cs` (2.896 → rund 12 Dateien)

Kartenerzeugung (Inseln, Seen, Rohstoffe, Startplätze, Wild), Wegsuche, Gebäude und Bauplätze, Straßen, Felder und
Gras, Tiere, Sicht.

### 4 · Spielregeln in `src/AoE.Core` (12 Dateien)

- **Nur auseinanderlegen:** `Research.cs` enthält sechs Typen, `UnitTypes.cs` siebzehn. Je Typ eine Datei,
  kleine zusammen.
- **Nach Aufgaben teilen:** `EconomyAi` in Bauen, Ausbilden, Sammler, Kundschafter, Überfall, Markt; `ArmyCommander`
  in Welle, Kampf, Aufstellung, Erkunden, Überfahrt.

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
3. Alle 100 Ablaufgruppen vorher und nachher auf denselben Karten (`saat=100`): dieselben Ergebnisse.
4. Nach Schritt 2, 6 und 7 zusätzlich das echte Spiel mit Fotos. Das Zeichnen prüft kein Test vollständig.

## Worauf zu achten ist

- `tools/spielablauf` greift über Namen auf private Felder und Methoden zu. Solange die Klasse gleich bleibt
  (Schritt 1 bis 5), stört das nicht. In Schritt 6 müssen die Prüfungen mitziehen.
- 16 alte Abnahmeskripte in `tools/ollama-agent/checks` suchen Text in `RTSGameplayScreen.cs`. Sie gehören
  zu erledigten Aufgaben und werden nicht angepasst.
- `docs/PROJEKT_STRUKTUR.md` beschreibt die Dateien und wird je Schritt nachgezogen.
- `git blame` zeigt für verschobene Zeilen den neuen Commit. `git blame -C` findet den alten.

## Empfehlung

Schritt 0 bis 4 am Stück, das löst die großen Brocken bei kleinem Risiko. Danach neu entscheiden, ob 5 bis 7 sich
lohnen.
