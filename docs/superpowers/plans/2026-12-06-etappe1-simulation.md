# Etappe 1 – Simulation herauslösen: Umsetzungsplan

Stand: 2026-12-06 · Branch `feature/netzwerkspiel` · Grundlage:
`docs/superpowers/specs/2026-11-28-netzwerkspiel-design.md`, Abschnitte 6.1–6.4 und 7.1.

## Ziel der Etappe

Die Spielregeln laufen in einer Klasse `GameSimulation` ohne Bildschirm. `RTSGameplayScreen`
steppt sie, nimmt ihre Ereignisse entgegen und stellt nur noch dar. Befehle sind Daten,
Objekte haben eine `NetId`. Für den Spieler ändert sich nichts.

**Abnahme der Etappe** (aus der Spezifikation): Das Spiel verhält sich wie vorher; alle
bestehenden Prüfungen sind grün (`dotnet test`, alle `tools/spielablauf`-Gruppen,
`tools/ai-pruefung` mit allen Gruppen), zusätzlich bei `dt = 0,05`; beide Clients bauen; die
Startprobe läuft (gl, dx); alte Spielstände laden.

## Befund (Messung 2026-12-06)

- `RTSGameplayScreen` hat 10.185 Zeilen plus zehn Teildateien, zusammen 724 Mitglieder.
- Von den Update-Schritten und den owner-generischen Befehlen aus erreichbar
  (Kopplungsanalyse, Bezeichner-Graph über alle Teildateien): **141 Methoden mit rund
  3.700 Zeilen, 103 Felder** – das ist der Kern der Simulation.
- Davon greifen nur diese Stellen auf Darstellung, Eingabe oder Klang zu:

  | Stelle | Zugriff | wird zu |
  |---|---|---|
  | 15 Methoden (`Train`, `Research`, `UpdateAges`, `DestroyUnit`, …) | `ShowHudMessage` | Ereignis `HudMessage` |
  | 8 Methoden (`HandleAttack`, `DestroyBuilding`, `UpdateBombard`, …) | `EmitSound` (Kamera, SoundBoard) | Ereignis `Sound` |
  | `RegisterDamageTaken` | Alarmton, Warnblinken, Minikartenkreis (AM1) | Ereignis `UnderAttack` (nur Darstellungsteil; die Trefferuhr `_lastDamageP0/P1` bleibt in der Simulation, die KI liest sie) |
  | `DestroyBuilding` → `StartCollapse` | Gebäudebild für den Einsturz, `selectedBuilding` | Ereignis `BuildingDestroyed` |
  | `DestroyUnit`, `Board`, `IssueCommand` | `selectedUnits`, `_unitMotion` | Ereignisse `UnitRemoved`, `UnitBoarded` |
  | `MaybeLaunchArrow`, `UpdateBombard` | `_arrows` (nur Bild, Schaden fällt beim Schlag) | Ereignis `Projectile` |
  | `PredatorKilled` → `AddFallen` | Wolf-/Bärenbild | Ereignis `PredatorFell` |
  | `CheckDefeat` | `ScreenManager`, `GameOverScreen` | Ereignis `GameOver` |
  | `PlaceBuildingFor` | `placing` (Baumodus des Menschen) | Ereignis oder Rückgabewert, der Bildschirm beendet den Baumodus selbst |
  | `FormArmyMove` | `_selectedFormation` (Wahl des Menschen) | Parameter des Befehls |
  | `CaptureSave`, `RestoreWorld` | Kamera, Zoom, `animationTime` | Aufteilen: Simulation speichert die Welt, der Bildschirm ergänzt die Ansicht |

- Die KI (`AiBridge`, `AiAgent`, `AiFerry`, `AiApiServer`) spricht den Bildschirm direkt
  an: `tileMap` (25×), `units` (10×), `EnqueueOrder` (8×) und zwölf Befehlsmethoden.
- Die Prüfwerkzeuge greifen per Reflexion über Namen auf den Bildschirm zu:
  `tools/spielablauf` 320 `Call`-Stellen auf 84 Methoden, dazu Felder über `Get`/`Set`, alles
  in der Klasse `Welt` gebündelt; `tools/ai-pruefung` hat sechs eigene Hilfsfunktionen
  (`Program`, `Gegenwehr`, `Entwicklung`, `Stufen`, `Karten`).

## Vorgehen: erst entkoppeln, dann verschieben

Jeder Schritt endet mit grünem Build, grünen Tests und grünen Prüfgruppen. Damit die
Prüfwerkzeuge während des Umbaus gültig bleiben, bekommen ihre zentralen
Reflexions-Hilfen (`Welt.Call/Get/Set`, die Helfer in `ai-pruefung`) als Erstes einen
**Rückfall auf die Simulation**: Wer `Call("UpdateConstruction", dt)` ruft, trifft die
Methode, egal ob sie noch im Bildschirm oder schon in `GameSimulation` steht. Erst im
letzten Schritt sprechen die Werkzeuge die Simulation direkt an.

Die internen Namen (`tileMap`, `player1`, `player2`, `units`, `gatherWorld`, …) bleiben beim
Umzug gleich: Das hält den Umzug mechanisch und die Reflexions-Namen der Prüfungen gültig.
Aus `player1`/`player2` wird erst in Etappe 2 eine Spielerliste.

### 1a – Ereignisse im Bildschirm (noch kein Umzug)

- Neu: `Simulation/SimEvent.cs` mit `record`-Typen `HudMessage(int Owner, string Text)`,
  `Sound(string Name, Vector2 WorldPos)`, `UnderAttack(int Owner, Vector2 WorldPos)`,
  `BuildingDestroyed(Building B)`, `UnitRemoved(Unit U)`, `UnitBoarded(Unit U, Unit Ship)`,
  `Projectile(...)`, `PredatorFell(...)`, `GameOver(int Winner, int Loser)`.
  `Owner = -1` heißt „wie bisher, an die Ansicht“ – Etappe 1 ändert nicht, wer eine Meldung
  sieht.
- Die 13 Kopplungsstellen der Tabelle melden ein Ereignis in eine Liste, statt die Anzeige
  zu ändern. `PresentSimEvents()` arbeitet die Liste ab (Meldung, Klang samt `SoundLog`,
  Warnung, Einsturz, Auswahl, Spielende) – am Ende jedes `Update` und nach jeder Eingabe.
- Werkzeuge: `Welt.Call`, `Welt.Get`, `Welt.LaufeBis` rufen nach jedem Aufruf bzw. Bild
  `PresentSimEvents`, damit `hudMessage` und `SoundLog` sofort stimmen.
- Prüfung: alle Gruppen, besonders `angriffsort`, `kampfklang`, `arbeitsklang`, `markt`,
  `zeitalter`, `schiff*`, `raubtiere`, `pfeile`, `einsturz`; Startprobe gl/dx.

### 1b – Umzug von Zustand und Regeln

- Neu: `Simulation/GameSimulation.cs` (`public sealed partial class`) plus Teildateien nach
  dem Vorbild der Bildschirm-Teildateien (`.Kampf`, `.Bauen`, `.Flucht`, `.Schiffe`,
  `.Raubtiere`, `.Belagerung`, `.Beschuss`, `.Formation`, `.Spielstand`).
- Die 141 Methoden und 103 Felder der Kopplungsanalyse ziehen um – per Skript nach
  Zeilenbereichen, damit nichts von Hand abgeschrieben wird. Darstellungsgrößen (Pfeilbahn,
  Einsturzdauer, Bildmaße) bleiben im Bildschirm; was beide brauchen (z. B. `ArrowFlight`
  für den Abschusszeitpunkt), wandert als `internal static` in die Simulation.
- Bildschirm: `internal GameSimulation sim`; die Weltfelder werden zu Eigenschaften, die auf
  `sim` zeigen; Aufrufe umgezogener Methoden werden per Skript zu `sim.Name(…)`.
- Werkzeuge: Rückfall auf `GameSimulation` in allen Reflexions-Hilfen, auch für statische
  Mitglieder (`DefeatRule`, `IsSiegeType`, `StoneOf`, …).
- Prüfung: Strukturtest „keine Grafik/Klang/Eingabe in der Simulation“ (Reflexion über alle
  Felder, Parameter und Rückgabetypen von `GameSimulation`: nichts aus
  `Microsoft.Xna.Framework.Graphics`, `.Audio`, `.Input`, kein `ScreenManager`); alle
  Gruppen; Startprobe gl/dx; Spielstand speichern und laden.

### 1c – `Step(dt)` und KI an der Simulation

- `GameSimulation.Step(float dt)` übernimmt die Reihenfolge aus `RTSGameplayScreen.Update`
  (Einheiten, Bevölkerung, Niederlage, Ausbildung, Forschung, Zeitalter, Bau, Reparatur,
  Felder, Gras, Markt, Tiere, Nebel für beide, Befehlsschlange, KI-Takt). Der Bildschirm ruft
  `sim.Step(dt)` mit der Bildzeit (Einzelspieler unverändert) und danach
  `PresentSimEvents()`.
- `UpdateUnits(GameTime)` wird `UpdateUnits(float dt)`.
- `AiBridge`, `AiAgent`, `AiFerry` nehmen `GameSimulation` statt des Bildschirms;
  `ActivateAi` und `Agents` wandern mit. `AiApiServer` hängt an der Simulation.
- Prüfung: alle Gruppen; `ai-pruefung` (Grundlauf, `gegenwehr`, `entwicklung`,
  `stufen … karten 8 seed …`, `land`); Startprobe.

### 1d – Befehle als Daten

- Neu: `Simulation/Commands.cs`: `abstract record Command(int Owner)` und je Befehl ein
  `record` – `Move`, `Gather`, `Build`, `AssignBuilder`, `Attack` (Einheit, Gebäude, Tier),
  `Stop`, `Train`, `CancelTraining`, `Research`, `AdvanceAge`, `Trade`, `Repair`
  (Gebäude, Gerät), `ToggleSiege`, `Board`, `Unload`, `CommandShips`, `SetFormation`,
  `SetRallyPoint` (falls vorhanden).
- `GameSimulation.Apply(Command)` prüft Besitz (jede genannte Einheit bzw. jedes Gebäude
  gehört `Owner`), Zielsichtbarkeit für `Owner` (Ziel erkundet bzw. Einheit sichtbar) und
  ruft dann die bestehende owner-generische Methode. Ein abgelehnter Befehl ändert nichts.
- Die Befehlsschlange nimmt `Command` statt `System.Action` (`Enqueue(Command)`,
  thread-sicher wie bisher). `AiBridge` und `AiApiServer` erzeugen Befehle.
- Die Eingabe des Menschen baut Befehle und ruft im Einzelspieler `sim.Apply` **sofort** –
  wie heute innerhalb von `HandleRtsInput`, damit sich die Reihenfolge im Bild nicht ändert.
- Tests (`tests/AoE.Tests`): je Befehl Annahme und Ablehnung (fremde Einheit, unsichtbares
  Ziel, fehlende Rohstoffe).

### 1e – `NetId`

- Einheiten, Gebäude und Wildtiere bekommen eine `int NetId`, vergeben von der Simulation
  (fortlaufend, nie wiederverwendet; im Spielstand gespeichert, alte Spielstände bekommen
  beim Laden neue).
- Befehle verweisen nur über `NetId`; `GameSimulation` hält `Dictionary<int, …>` zum
  Nachschlagen.
- Tests: Vergabe beim Erscheinen (Ausbildung, Kartenerzeugung, Laden, Aussteigen),
  Eindeutigkeit, Speichern/Laden.

### 1f – Werkzeuge direkt an der Simulation, Nachweis bei `dt = 0,05`

- `Welt` (spielablauf) und die `ai-pruefung`-Helfer bauen eine `GameSimulation` und
  steppen sie; der Bildschirm wird nur noch für Gruppen gebraucht, die Eingabe oder Zeichnen
  prüfen (Tasten, Minikarte, Zoom, Schatten). `InternalsVisibleTo` für die Werkzeuge, damit
  sie Simulationsmethoden ohne Reflexion rufen können.
- Schalter `--dt 0.05` in beiden Werkzeugen; neue Gruppe `simulation`: Struktur (keine
  Grafiktypen), Ereignisse statt Anzeige, `Apply` lehnt fremde Befehle ab, `Step` mit
  `dt = 1/60` und `dt = 0,05` führt denselben Ablauf (Bau, Ausbildung, Kampf) zum selben
  Ergebnis.
- Abnahme der ganzen Etappe (siehe oben).

## Fortschritt

- **1a fertig (2026-12-06).** `Simulation/SimEvent.cs`; die Kopplungsstellen melden Ereignisse
  (`Emit`, `Notify`), `PresentSimEvents` stellt sie dar, `PresentStep(dt)` altert erst die
  Effekte und stellt dann dar (Pfeilzeitpunkt wie vorher). `Welt.Call/Get` und `LaufeBis`
  stellen nach jedem Aufruf bzw. Bild dar; die `ai-pruefung`-Schleifen rufen `PresentStep`.
  - Nachweis auf identischen Karten: neuer Schalter `--seed=N` in `tools/spielablauf`
    (`TileMap.TestSeed`). Alle Gruppen, 24 Seeds, HEAD gegen 1a: Ausgabe Zeile für Zeile gleich
    (ohne Zeitstempel und Pfade). Die zuerst gemessenen höheren Rotquoten von `kampfklang` und
    `forschung` waren Rauschen der Zufallskarten.
- **1e vorgezogen (2026-12-06): `NetId`.** `Unit.NetId`, `Building.NetId`, `WildAnimal.NetId`;
  vergeben in `TileMap` (`AddUnit`, `AddVillager`, `AddBuilding`, neue Tiere), fortlaufend ab 1,
  im Spielstand (`NextNetId`, je Einheit/Gebäude/Tier); `RepairNetIds` gibt alten Ständen
  (alle 0) und doppelten Nummern neue. `AiBridge` verweist über `NetId` statt über
  `Guid.GetHashCode()`.
  - Nebenwirkung, gewollt: Die KI sortiert ihre Einheiten nach Id – mit dem Guid-Hash war jedes
    KI-Spiel auch bei festem Karten-Seed anders. Jetzt sind `ai-pruefung stufen … seed N`-Läufe
    Zeichen für Zeichen reproduzierbar (geprüft: 2 × 8 min Duell, 2 × 20 min Sparta). Für das
    Netzwerkspiel ist das die Voraussetzung für Wiederholungen und Fehlersuche.
  - Tests: `NetIdTests` (Kartenerzeugung, fortlaufende Vergabe, Speichern/Laden, alter Stand,
    doppelte Nummern).
- **Vorbereitung 1b (2026-12-06).**
  - Werkzeuge: `tools/spielablauf/SpielTyp.cs` sucht Felder, Eigenschaften und Methoden erst im
    Bildschirm, dann in seiner Simulation (Feld `sim`), statische Mitglieder ebenso
    (`SpielTyp.Beide` statt `typeof(RTSGameplayScreen)`). `ai-pruefung` bindet dieselbe Datei
    ein. Dabei behoben: `ai-pruefung` (`Karten`, Grundlauf) übersprang fehlende Methoden
    stillschweigend – nach dem Umzug wären die Schritte ohne Meldung ausgefallen; `Welt`
    fragte `UpdateAges`/`UpdateResearch` ebenso mit `?.Invoke` ab.
  - Bildschirm: `CaptureSave` = `CaptureWorld` (Welt, Spielzeit, Flucht) + Ansicht/KI;
    `RestoreWorld` = `RestoreWorldState` + Ansicht/KI. Die gewählte Aufstellung gilt je
    Spieler (`FormationOf`, `SetFormation`) – vorher marschierte auch die KI in der Wahl des
    Menschen. Taste S: Regel `ToggleSiegeDeploy(owner, devices)` getrennt von Auswahl und
    Meldung.
  - Nachweis: spielablauf auf 8 Seeds gleich bis auf `arbeitsklang` (±1 Axt-/Hammerschlag,
    beide grün). Ursache: die Schlagphase hängt an `unit.GetHashCode()` (Objekt-Hash, der
    Reihe nach je Thread vergeben); die Reflexions-Hilfe verbraucht andere Hashes. Nur
    Darstellung – die Simulation darf aber nie an Objekt-Hashes hängen (für das Netz merken).
  - Alle 11 echten Spielstände des Nutzers laden (Probe im Scratchpad, nur lesend): NetIds
    eindeutig, Ringschluss gleich. Startprobe gl/dx 10 s.
  - KI-Prüfung mit NetId: grund 0/4, entwicklung 1/4, gegenwehr 0/6 (HEAD 0/6). `land`
    bekam `seed N` und `wiking` (nur die Wiking-Karte; Achtung: die erste Zahl ist die
    Spieldauer, also `land 18 wiking seed N`). Wiking auf 40 gemeinsamen Seeds: HEAD 5 rot,
    neu 4 rot, dieselben Fehlerarten („kein Hafen“, „Hafen, aber kein Transportschiff“ –
    der Hafen kommt bei Holzmangel erst kurz vor Schluss).
- **Umzugsskript 1b** (Scratchpad, an einer Kopie erprobt): 210 Mitglieder, rund 4.800 Zeilen
  ziehen in `Simulation/GameSimulation[.Teil].cs`; Weiterleitungs-Eigenschaften im Bildschirm
  für Zustand, den er noch liest; Aufrufe werden `sim.X(…)`; KI-Dateien `_screen.sim.X`. Die
  Kopie baut bis auf zwei Tabellen, die Regeln und Tasten mischen (`Products`, `BuildMenu`
  mit `Keys`) – die werden vorher getrennt.
- **Kopplung nach 1a** (Analyse erneut): Aus der Simulation erreichbar sind noch Kamera, Zoom,
  `animationTime`, Leistenmaße – alle nur über `CaptureSave`/`RestoreWorld` – und
  `_selectedFormation` über `FormArmyMove`. Alles andere ist Simulation.

- **1b und 1c fertig (2026-12-26).** 322 Mitglieder, rund 5.000 Zeilen, liegen in
  `Simulation/GameSimulation[.Teil].cs`; der Umzug lief über den C#-Compiler (Roslyn, Kopplung und
  Umschreiben nach Symbolen, Werkzeug nur im Scratchpad).
  - Der Bildschirm hält `sim` und reicht nur durch, was er ständig liest (`tileMap`, `players`, `units`,
    Spielzeit, …); alles andere heißt `sim.X` bzw. `GameSimulation.X`. `AiBridge`, `AiAgent`, `AiFerry`
    und `AiOutpost` hängen an der Simulation, `AiApiServer` noch am Bildschirm (Kamera, Tempo, Bilder/s).
  - `Step(dt)` ist ein Schritt der Welt samt Nebel, Befehlsschlange und KI. `NewWorld`/`EnterWorld` bauen
    eine Partie ohne Bildschirm auf, `CaptureWorld`/`RestoreWorldState` speichern und laden sie.
  - Vorher getrennt: Tasten von Regeln (`ProductKeys`, `BuildMenu` gegen `Products`, `BuildingNames`),
    neues Ereignis `UnitConverted`, `UpdateUnits(float)`.
  - Nachweis: 117 Gruppen auf saat=500 und KI-Partien mit festem Startwert zeichengleich mit dem Stand
    davor, solange die Werkzeuge `dt` wie früher auf 100 ns runden (`GameTime`); ohne diese Rundung andere
    Nachkommastellen, dieselben Ergebnisse. Alle 13 Spielstände des Nutzers laden.
  - Noch im Bildschirm, für 1d: die Befehle des Menschen (`Train`, `Research`, `AdvanceAge`,
    `TradeAtMarket`, `PlaceWall`, …), fest auf Spieler 0.
  - Für den Server merken: Meldungen gehen noch an alle (`SimEvent.AnyOwner`), einige Regeln fragen
    `OwnerId == 0` (Mauern, Eiswarnung); die KI rechnet im selben Faden.

- **1d fertig (2026-12-26).** `Simulation/Command.cs`, `GameSimulation.Apply` prüft Besitz, Sicht und Vorräte; die Eingabe des
  Menschen läuft über `Apply`. Meldungen gehen nur noch an den betroffenen Spieler.
  - Abweichung vom Plan: Die eingebaute KI ruft weiter die Regeln direkt. Sie läuft im Server und braucht keine Prüfung.
- **1f fertig (2026-12-26).** `ai-pruefung` läuft ohne Bildschirm, beide Werkzeuge kennen `dt=0.05`.
  - Abweichung vom Plan: Die Gruppe `simulation` sind xUnit-Tests geworden (`GameSimulationTests`, `CommandTests`): keine
    Grafiktypen, fremde Befehle abgelehnt, Bau, Ausbildung, Laufen und Zweikampf dauern bei 1/60 und 0,05 gleich lang.
  - `spielablauf` läuft weiter über den Bildschirm: Die meisten Gruppen prüfen Eingabe, Anzeige und Regeln zusammen.

## Aufteilung der Arbeit

Architektur, Umzug (Skripte), Einbindung, Abnahme und Doku mache ich selbst; das ist
Architekturarbeit und für das lokale Modell zu groß (Dateien mit 10.000 Zeilen sprengen
seinen Kontext). Abgegrenzte Rümpfe nach Vertrag gehen an das lokale Modell
(`tools/ollama-agent`, qwen3.8:27b): in 1d die Prüf- und Ausführungsrümpfe von `Apply` je
Befehl, in 1e die `NetId`-Vergabe – jeweils mit meinen Tests und gegen eine eigene Referenz
im Scratchpad geprüft. Nur ein lokales Modell zur Zeit (kein ComfyUI daneben).

## Risiken

- **Reihenfolge im Bild:** Ereignisse werden erst nach dem Schritt dargestellt. Meldungen und
  Klänge erscheinen damit im selben Bild wie bisher (gezeichnet wird nach `Update`), aber
  Prüfungen, die direkt nach einem Aufruf `hudMessage` lesen, brauchen den Abruf in `Welt`
  (1a).
- **Zufallskarten:** Mehrere Gruppen wackeln auch auf HEAD (`angriff`, `beschuss`,
  `kampfklang`, `flucht`, `arbeitsklang`, `forschung`). Rote Läufe zuerst gegen HEAD
  gegenprüfen.
- **Stillschweigend übersprungene Gruppen:** `spielablauf` übergeht unbekannte Namen; für die
  Vollregression alle Gruppennamen aus dem Quelltext übergeben und je Gruppe die
  `ok`-Zeilen zählen.
- **Der Nutzer baut parallel aus Rider:** Startproben und Fotos nur in einer Scratchpad-Kopie,
  keine Quellpatches für Prüfzwecke im Arbeitsbaum.
