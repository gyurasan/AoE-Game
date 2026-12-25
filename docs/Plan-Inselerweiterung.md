# Plan: Die Spiel-KI erschließt auf der Wiking-Karte neue Inseln

Geplant 2026-12-20, **umgesetzt 2026-12-23** (IE1 bis IE6). „Ausgangslage“ beschreibt den Stand davor.

Gemessen auf der Wiking-Karte (Sparta gegen Normal, Minute 30, Tempo-Einstellungen 200 %, Jahreszeiten; alt 8, neu 16
Partien), alt → neu: Sparta 22,0 → 26,1 Soldaten, 54,8 → 6,5 Untätige, im Mittel 2,1 Lager auf anderen Inseln; Normal
6,9 → 7,1 Soldaten. Nach Minute 40 sind es wieder rund 36 Untätige, meist weil die bekannten Inseln leer sind.

Nutzer, 2026-12-20: „bei den Vikinger ist ein hafen sehr wichtig um zu neuen resourcen zu kommen und den gegner
zu finden“, „Nächstes die Inselerweiterung für die KI planen“.

## Ausgangslage

**Was die KI heute kann.** Der Fährdienst `AiFerry` (`AgeOfEvolutions.Core/AI/AiFerry.cs`):
- baut auf Inselkarten einen Hafen und hält 2 Transportschiffe, 3 Fischerboote und ab der Feudalzeit
  2 Kriegsschiffe bereit;
- sucht den Gegner zur See (`ScoutSea`);
- setzt Einheiten über, deren `Move`- oder `Attack`-Ziel auf einer anderen Insel liegt.

Die Wirtschafts-KI (`EconomyAi`, in `AoE.Core`) kennt keine Inseln und keine Schiffe.

**Was fehlt.** Gesammelt wird nur auf der eigenen Insel:

| Stelle | Verhalten |
|---|---|
| `TileMapGatherWorld.FindNearestSource` | sucht nur in der eigenen `LandRegion` |
| `AiBridge.Gather` | nutzt die Fähre nicht |
| `AiBridge.CanPlace` | verbietet Bauplätze auf fremden Inseln, außer für den Hafen |
| `FindNearestDropOff` | findet Lager nur auf derselben Insel |

**Beleg aus der Partie vom 2026-12-20** (Wiking, „Standard“, 47 min, siehe
`errors/bugliste-2026-12-20.md`, Punkt 9):
- Das Holz stand ab Minute 30 still (8816), der Stein ab Minute 35 (1612), das Gold blieb um 800.
- Die Nahrung stieg auf über 20.000, denn nur die Felder trugen noch.
- Bis zu 49 von 50 Dorfbewohnern standen untätig, im Winter ruhen die Felder.

## Entwurf

Vier Teile. Die Entscheidungen fällt eine reine Planung in `AoE.Core`, die sich ohne Spiel testen lässt. Das Spiel
führt sie aus, im selben Stil wie der Fährdienst.

### 1. Sammeln über die Fähre

`AiBridge.Gather` verhält sich wie `Move`: Liegt die Quelle auf einer anderen Insel, übernimmt der Fährdienst
(`Ferried`). Nach dem Absetzen ruft `RTSGameplayScreen.Unload` schon heute `IssueCommand` auf das Ziel auf. Ist das
Ziel eine Quelle, wird daraus ein Sammelauftrag.

Damit holt die KI von selbst Leute auf eine Außenposten-Insel, sobald dort ein Lager steht. Die Rückfallsuche aus
der Bugliste (BL2b, `AmLager` in `SendToSources`) sucht dann auch rund um das Lager auf der anderen Insel. Ist die
Außenposten-Insel leer, gilt dasselbe in Gegenrichtung.

### 2. Wer auf die Fähre wartet, gilt als unterwegs

`AiBridge.ToUnit` meldet eine Einheit als `Moving`, wenn der Fährdienst einen Wunsch für sie hat oder wenn der
Außenposten sie gerade braucht. Sonst sieht `EconomyAi` einen Wartenden am Ufer als untätig und schickt ihn jede
halbe Sekunde woanders hin. Damit fiele er aus der Fahrt.

Dazu bekommt `AiFerry` zwei kleine öffentliche Abfragen:
- `IsWaiting(Unit)`: Der Fährdienst hat einen Wunsch für die Einheit.
- `IslandMap`: Das zuletzt berechnete `_islandMap`.

### 3. Der Außenposten-Dienst `AiOutpost` (neu, Spielseite)

Getaktet von `AiAgent` direkt nach dem Fährdienst. Er führt höchstens eine Erkundungsfahrt (Expedition) zugleich.

**Auslöser, alle 5 Sekunden je Rohstoff, in der Reihenfolge Gold, Holz, Stein.** Eine Expedition startet, wenn
alles zutrifft:
- Es ist eine Inselkarte (`Ferry.IslandMap`), und es gibt einen eigenen fertigen Hafen und mindestens ein lebendes
  Transportschiff.
- Auf der Heiminsel (Landmasse des Stadtzentrums) liegen von diesem Rohstoff zusammen höchstens `LOW` Einheiten:
  Holz 300, Gold 200, Stein 200. Gezählt wird `ResourceAmount` aller Kacheln der Heiminsel.
- Es gibt noch keinen lebenden Außenposten für den Rohstoff. Ein Außenposten ist ein eigenes Lager der passenden
  Art (Holz → Holzfällerlager, Gold und Stein → Bergbaulager) auf einer anderen Insel. Er zählt nur, wenn er im Bau
  ist oder in 10 Kacheln noch eine Quelle hat.
- Die Kosten des Lagers sind bezahlbar. Sonst legt die Wirtschaft seit 2026-12-25 das Holz dafür zurück (`WoodHold`) und kauft es
  notfalls am Markt.

**Ziel.** Die Quellkachel des Rohstoffs, die
- der Spieler schon erkundet hat (`IsTileExplored`),
- auf einer anderen Insel liegt (`LandRegion` nicht 0 und nicht die Heiminsel),
- nicht auf einer Insel mit einem bekannten feindlichen Gebäude liegt,
- nicht auf einer Insel liegt, die in den letzten 600 s gescheitert ist.

Unter diesen Kacheln gewinnt die dem eigenen Hafen nächste (kleinster quadrierter Abstand, dann kleineres Y, dann
X). Gibt es keine, wartet die KI. Die Seeerkundung deckt weiter auf.

**Bauplatz.** Ring um Ring um die Quellkachel, bis 6 Kacheln weit, in derselben Reihenfolge wie
`EconomyAi.TryBuildNear`. Gesucht ist die linke obere Ecke, bei der alles zutrifft:
- `CanPlace(owner, Lager, Ecke)`;
- die Ecke liegt auf derselben Insel wie die Quelle;
- die Grundfläche überdeckt die Quellkachel nicht.

**Mannschaft.** Bis zu 4 Dorfbewohner der Heiminsel, nicht an Bord und nicht schon beim Fährdienst. Zuerst
untätige, dann Sammler von Nahrung, dann andere Sammler, jeweils die dem Hafen nächsten. Bauarbeiter bleiben.

**Ablauf.**
1. Jede Kraft der Mannschaft bekommt `Ferry.Request(einheit, Bauplatz)`.
2. Sobald mindestens einer auf der Zielinsel steht, setzt der Dienst das Lager mit
   `PlaceBuildingFor(owner, Lager, Bauplatz, Gelandete)`. Später Gelandete schickt er per `AssignBuilder` zur
   Baustelle.
3. Ist das Lager fertig, endet die Expedition. Die Dorfbewohner drüben sind dann gewöhnliche Sammler.
   `EconomyAi.SendToSources` findet die Quellen auf ihrer Insel, abgeliefert wird am neuen Lager.

**Abbruch.**
- Alle der Mannschaft sind tot oder bekehrt.
- Das Lager wurde zerstört.
- Der Bauplatz ist belegt, und auch ein neuer findet sich nicht.
- Nach 240 s steht noch keine Baustelle.

Dann gilt die Insel 600 s lang als gescheitert, und die Fährwünsche der Mannschaft fallen weg (`Ferry.Cancel`).

**Für Protokoll und Prüfung:**
- `Active`: Rohstoff, Ziel, Bauplatz, Mannschaft, Alter der Expedition.
- `IsReserved(Unit)`: Die Einheit gehört zur Mannschaft, und es steht noch keine Baustelle.
- `Log`: eine Zeile je Schritt.

### 4. Die reine Planung `OutpostPlanner` (neu, `AoE.Core`)

Statische Funktionen ohne Spielbezug, Daten über Funktionen hereingereicht, wie `SpawnSearch`:

| Funktion | Ergebnis |
|---|---|
| `NeedsOutpost(...)` | der Auslöser aus Teil 3, aus Zahlen und Wahrheitswerten |
| `ChooseTarget(...)` | die Zielkachel oder `null` |
| `CampSite(...)` | der Bauplatz oder `null` |
| `PickTeam(...)` | die Ids der Mannschaft |

Dazu die Konstanten aus Teil 3: `LowWood`, `LowGold`, `LowStone`, `TEAM`, `SITE_RING`, `TIMEOUT`, `RETRY`,
`PLAN_INTERVAL`.

## KI-Stufen

Alle drei Stufen erschließen Inseln, denn ohne Außenposten steht jede Stufe auf der Wiking-Karte nach etwa
30 Minuten still. Die Drossel bleibt, wie sie ist: Obergrenzen für Dorfbewohner, Mindestzeiten und Soll der Armee.
„Standard“ soll so stark bleiben wie jetzt (Nutzer: „Standard lassen wir mal so“). Defense greift weiter nie an,
ein Außenposten ist kein Angriff. Gemessen wird vorher und nachher, siehe Abnahme.

## Aufträge für die lokale KI

Eine Datei je Auftrag, feste Gerüste, genaue Suchtexte. Die Aufträge stehen nach der Freigabe in
`tools/ollama-agent/vorbereitet/inseln/`.

| Auftrag | Datei | Inhalt |
|---|---|---|
| IE1 | `src/AoE.Core/Ai/OutpostPlanner.cs` (neu) | Teil 4 nach Gerüst |
| IE2 | `AgeOfEvolutions.Core/AI/AiFerry.cs` | `IsWaiting`, `IslandMap` (zwei Zeilen) |
| IE3 | `AgeOfEvolutions.Core/AI/AiOutpost.cs` (neu) | Teil 3 nach Gerüst |
| IE4 | `AgeOfEvolutions.Core/AI/AiBridge.cs` | `Outpost`, Sammeln über die Fähre, Wartende als `Moving` |
| IE5 | `AgeOfEvolutions.Core/AI/AiAgent.cs` | `Outpost.Tick` nach `Ferry.Tick` |

Parallel möglich: IE1 und IE2. Danach IE3, dann IE4 und IE5.

## Abnahme (schreibt Claude vorher, alle schlagen am alten Stand an)

- **`tests/AoE.Tests/AI/OutpostPlannerTests.cs`:**
  - Auslöser: Grenzwerte, ohne Hafen, ohne Schiff, mit lebendem Außenposten, zu wenig Holz.
  - Ziel: nur Erkundetes, nicht die Heiminsel, nicht die Feindinsel, nicht gescheiterte Inseln; das nächste gewinnt;
    gleicher Abstand.
  - Bauplatz: Reihenfolge, nicht auf der Quelle, nur dieselbe Insel, keiner.
  - Mannschaft: Reihenfolge untätig, Nahrung, andere; nicht an Bord; höchstens 4.
- **`tools/spielablauf`, Gruppe `aussenposten`** (Wiking-Karte, Standardgröße, mit `saat=N`):
  - Spieler 2 bekommt Hafen, ein Transportschiff, 8 Dorfbewohner und 5000 von allem. Die ganze Karte ist für ihn
    erkundet, alles Gold seiner Heiminsel ist entfernt.
  - Die KI (`AiAgent` mit `EconomyAi` Standard) läuft bis zu 600 s.
  - Verlangt:
    - Ein Bergbaulager von Spieler 2 steht fertig auf einer anderen Insel.
    - Mindestens 2 seiner Dorfbewohner sammeln dort Gold.
    - Das Gold von Spieler 2 steigt danach.
  - Gegenproben:
    - Mit Gold auf der Heiminsel startet keine Expedition.
    - Europa: keine.
    - Auf der Feindinsel entsteht nie ein Außenposten.
- **Bestehendes bleibt grün:**
  - `hafen`, `anlegen`, `apischiffe`, `tasche`, `abriss`;
  - `dotnet test`;
  - `tools/ai-pruefung -- stufen 40 sparta defense karten 2 seed 100`: Defense greift nie an.
- **Messung Wiking:** `tools/ai-pruefung -- stufen 40 normal karten 4 seed 100 wiking zeitlinie`, alt gegen neu.
  - Holz, Gold und Stein der KI wachsen nach Minute 30 weiter.
  - Untätige im Mittel deutlich weniger.
  - Sparta bleibt gegen Normal überlegen.
- **Zum Schluss** eine Partie auf der Wiking-Karte gegen „Standard“. Der Skript-Spieler kann nicht übersetzen, also
  zählt nur, was die KI auf ihren Inseln tut (Fotos, `gegner.log`).

## Risiken

- **Andrang am Hafen:** Im Winter ruhen die Felder, und viele Untätige wollen auf einmal hinüber. Die Fähre fährt
  mehrmals, das ist langsam, aber richtig. Weil Wartende als unterwegs gelten, schickt `EconomyAi` sie nicht hin und
  her.
- **Die Feindinsel** ist ausgeschlossen, sobald dort ein feindliches Gebäude gesehen wurde. Vorher kann die KI
  unwissentlich dort landen, wie ein Mensch auch.
- **Rechenzeit:** Die Suche läuft alle 5 s über alle Kacheln. Auf der World-Karte sind das 33.000 Kacheln, unter
  1 ms. Wird gemessen.
- **Keine Umschichtung:** Die KI holt Sammler nicht zurück, wenn im Frühling die Felder frei werden. Das ist der
  bekannte Punkt 1 der Bugliste vom 2026-12-19, nicht Teil dieses Plans.

## Nicht Teil dieses Plans

- Hafen und Schiffe im Skript-Spieler (`tools/partie`, Bugliste 2026-12-20, Punkt 11).
- Ein Außenposten für Nahrung (Felder gehen auf jeder Insel, Fisch holen die Fischerboote).
- Verteidigung der Außenposten.
