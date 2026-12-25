# Plan: Ägypten mit Oasen wie die Inseln der Wiking-Karte

Stand 2026-12-20, nur geplant, nichts umgesetzt.

Nutzer, 2026-12-20:
- „Egypten können wir bei der Generierung so ähnlich mache wie die Inseln in Wiking Stellen wo es Wasser hat, gibt
  es Palmen“
- „Heisst die Stellen ums Wasser herum etwas grösser mit grad und Palmen, In der Wüsste dann Steine und Gold.
  Allerdings etwas weniger als bisher“

## Ausgangslage

Seit 2026-11-07 hat Ägypten Oasen (Nutzer damals: „in der nähe von Palmen auch meist etwas Wasser“, „um das wasser
etwas mehr grün“).
- Seen kommen aus `AddLakes`, halb so viele wie in Europa.
- Ein Wiesenrand von 2 Kacheln kommt aus `AddGreenBanks`.
- Palmenhaine setzt `PlacePalmCenters`. Mindestens die Hälfte der Haine muss am Ufer stehen, der Rest darf irgendwo in
  die Wüste.
- Stein und Gold liegen wie in Europa irgendwo, auch am Wasser.
- Der Startwald steht 10 Kacheln schräg vor dem Stadtzentrum in der Wüste.

Gemessen am 2026-12-20, Mittel über 30 Karten je Größe:

| Karte | Stein | Gold | Palmen | davon ≤ 5 Kacheln am Wasser |
|---|---|---|---|---|
| Standard 120×68 | 212 Kacheln in 14 Klumpen | 99 in 11 | 135 | 72 % |
| Kontinent 171×96 | 448 in 27 | 169 in 18 | 234 | 83 % |
| World 241×136 | 822 in 51 | 312 in 35 | 420 | 90 % |

Von den Steinklumpen berühren auf Standard etwa 9 das Wasser (in 2 Kacheln). Sie liegen also im Grünen statt in der
Wüste.

## Entwurf

Die Wiking-Karte setzt Inseln ins Wasser, und jede Startinsel trägt ihre Rohstoffe. Ägypten macht es umgekehrt:
Oasen in der Wüste, und jede Oase trägt Gras und Palmen.

1. **Oasen statt Seen.** So viele wie Inseln auf der Wiking-Karte: 2 bis 8 auf Standard und Kontinent, auf World bis
   10, dazu die zwei Startoasen. Der Teich hat Radius 2 bis 4. Die Radien wachsen wie die Inseln mit der Wurzel der
   Seitenlänge. Zwischen zwei Oasen und zu den Startzonen bleibt Abstand, wie heute bei den Seen.
2. **Größerer grüner Rand.** `OASIS_GREEN_DEPTH` = 4 statt 2: Bis 4 Kacheln vom Wasser wird Sand zu Wiese.
3. **Palmen nur an Oasen.** Jede Oase bekommt einen Palmenhain (Radius 2 bis 3) auf ihrem grünen Rand, Mitte 2 bis 3
   Kacheln vom Wasser. Oasen mit Teichradius ab 3 bekommen einen zweiten Hain auf der Gegenseite. Haine in der Wüste
   gibt es nicht mehr.
4. **Startoase.** Hinter dem Startwald, 13 Kacheln schräg vor dem Stadtzentrum, liegt ein kleiner Teich
   (Radius 2) mit grünem Rand. Der Startwald sind damit Palmen am Wasser. Startstein und Startgold bleiben, wo sie sind.
5. **Stein und Gold in der Wüste.** Klumpenmitten nur auf Sand, mindestens 6 Kacheln vom Wasser. Die Klumpen sind
   etwa 25 % weniger: auf Standard rund 160 statt 212 Steinkacheln und rund 75 statt 99 Goldkacheln.
6. **Der Rest bleibt:**
   - Schafe stehen weiter auf der Wiese, die jetzt vor allem an den Oasen liegt.
   - Es gibt keine Fische.
   - Europa und Wiking ändern sich nicht.

## Aufträge für die lokale KI

| Auftrag | Datei | Inhalt |
|---|---|---|
| OA1 | `AgeOfEvolutions.Core/Data/MapSettings.cs` | Ägypten: `OasesMin/Max`, `OasisRadiusMin/Max`, Stein und Gold ×0,75 |
| OA2 | `AgeOfEvolutions.Core/Data/TileMap.Oasen.cs` (neu) | `PlaceOases`, `StampOasis`, `PlaceOasisPalms`, `IsDeepDesert`, `PlaceStartOasis` nach Gerüst |
| OA3 | `AgeOfEvolutions.Core/Data/TileMap.cs` | In `AddResourcePatches` und `PlaceStartResources` für Ägypten die neuen Methoden aufrufen; Stein und Gold mit Wüstenfilter (genaue Suchtexte, die Datei wird nicht gelesen) |

**Zur Reihenfolge mit dem Refactoring:** Schritt 3 zerlegt gerade diese Datei `TileMap.cs`. Das Werkzeug arbeitet nach
Signaturen und lässt Unbekanntes stehen. Die neuen Methoden liegen ohnehin in der neuen Datei `TileMap.Oasen.cs`,
und in `TileMap.cs` ändern sich nur wenige Zeilen. Beides verträgt sich. Sicherer ist trotzdem eins nach dem anderen,
jeweils mit Commit dazwischen.

## Abnahme (schreibt Claude vorher, alle schlagen am alten Stand an)

**`tools/kartenpruefung`, neue Gruppe `oasen`.** Ägypten, je 20 Karten in Standard, Kontinent und World, dazu die
Testgröße. Verlangt wird:
- Jede Palme (Wald) steht höchstens 6 Kacheln vom Wasser.
- Jede Oase (zusammenhängendes Wasser ab 4 Kacheln) hat eine Palme in höchstens 6 Kacheln.
- Bis 4 Kacheln vom Wasser kein Sand. Ausgenommen sind Kacheln mit Rohstoff, Nahrung oder Gebäude.
- Kein Stein und kein Gold in 4 Kacheln vom Wasser.
- Mittlere Stein- und Goldkacheln je Größe zwischen 60 % und 85 % der Werte oben.
- Oasen je Karte (ohne Startoasen) innerhalb der Spannen aus Punkt 1.
- Jedes Stadtzentrum hat Wasser in 20 Kacheln, Holz in 14 Kacheln, Stein und Gold wie bisher in 14 Kacheln.
- Europa und Wiking: dieselben Zahlen wie vorher, bei gleicher Saat.

**`tools/spielablauf`, Gruppe `landart`.** Die Ägypten-Regel „die Hälfte der Haine am Wasser“ wird zu „alle Haine“, der
grüne Rand zu 4 Kacheln.

**Bestehendes bleibt grün:** `dotnet test`, `kartenpruefung rohstoffe start wild groessen beeren seen`,
`spielablauf landart bauen tasche`.

**Zum Schluss** Fotos von einer Ägypten-Karte jeder Größe zur Sichtprüfung durch den Nutzer und eine Partie gegen
„Standard“.

## Entschieden (Nutzer, 2026-12-20)

- Startoase (Punkt 4): „1, ja“. Der Startwald steht an einem eigenen kleinen Teich.
- Anzahl der Oasen (Punkt 1): „ja wie die Inseln genau“. Es gelten dieselben Zahlen wie für die Wiking-Inseln
  (`MapSettings.WIKING_ISLANDS_MIN/MAX/MAX_WORLD` minus die zwei Startinseln), dazu die zwei Startoasen.
- Größe: „auch die Grösse könnte passen“. Eine Oase ist so groß wie eine Insel: Radius aus
  `IslandRadiusMin/Max`, auf Standard 6 bis 9, mit der Wurzel der Seitenlänge wachsend.
  - In der Mitte liegt ein Teich mit einem Drittel dieses Radius, mindestens 2 Kacheln.
  - Bis zum Oasenrand ist alles Wiese, mindestens aber `OASIS_GREEN_DEPTH` = 4 Kacheln um das Wasser.
  - Die Palmen stehen auf dieser Wiese.
  - Damit ersetzt diese Regel Punkt 1 (Teichradius) und Punkt 2 (grüner Rand) im Entwurf oben. Ausnahme ist die
    Startoase (Punkt 4): Sie bleibt klein, damit die Startzone frei bleibt.
