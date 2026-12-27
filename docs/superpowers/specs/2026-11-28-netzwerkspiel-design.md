# Netzwerkspiel – Design

Stand: 2026-11-28, ergänzt 2026-12-26 (WebSocket, Hosting) · Branch `feature/netzwerkspiel`

## 1. Absicht

Age of Evolutions soll online spielbar werden: **2 bis 8 Spieler, jeder gegen jeden**, auf einem
**eigenen Server, der in einem Container läuft**. Technisch im Stil von MMOs: Der Server führt die
Welt allein (autoritativ), die Spieler schicken nur Befehle und bekommen zurück, was sie sehen.
Zum Testen läuft der Server lokal in Docker; die 1 bis 8 Plätze eines Spiels können mit Menschen
oder KI besetzt sein, auch nur mit KI. Später sollen 1 bis x Container nebeneinander laufen, damit
mehr Spiele gleichzeitig gehen. Eine einfache Weboberfläche des Servers zeigt, was auf ihm los ist
(Servername, Spiele, Spieler).

## 2. Ziele, Nicht-Ziele, Anti-Ziele

**Ziele**

- Ein Spiel mit 2 bis 8 Teilnehmern übers Netz, jeder gegen jeden, beliebig gemischt aus Menschen
  und KI; ein reines KI-Spiel ist erlaubt (man schaut zu).
- Ein kopfloser Server als Docker-Image, lokal mit `docker compose up` startbar.
- Der Server ist die einzige Wahrheit: Er rechnet Wirtschaft, Kampf, Nebel, Tiere und KI.
- Jeder Spieler bekommt nur, was er im Nebel des Krieges sieht (Interest Management) – kein
  Kartenhack möglich, weniger Bandbreite.
- Weboberfläche zum Anschauen: Servername, Version, Laufzeit, Takt/Auslastung, Spiele, Spieler.
- Der Einzelspieler bleibt erhalten und nutzt dieselbe Simulation wie der Server.
- Die Lobby ist im Code ein eigener Teil, damit sie später als eigener Dienst mehrere Container
  bedienen kann.

**Nicht-Ziele (jetzt nicht, später vielleicht)**

- Teams, also auch 4 gegen 4.
- Mehrere Container mit vorgeschaltetem Lobby-Dienst (die Architektur bereitet es nur vor).
- Konten, Anmeldung, Ranglisten, Matchmaking nach Spielstärke.
- Bedienung über die Weboberfläche (Spieler entfernen, Spiel beenden) – dafür braucht es erst
  eine Admin-Anmeldung.
- Speichern und Laden von Netzwerkspielen, Pause im Netzwerkspiel.
- Ein Spieler hostet in seinem Spiel (Listen-Server). Lässt sich später günstig ergänzen, weil
  derselbe Server-Code im Prozess mitlaufen kann.
- Chat (kann klein nachgezogen werden, ist aber kein Abnahmekriterium).

**Anti-Ziele (wäre ein Fehlschlag, auch wenn es technisch läuft)**

- Der Einzelspieler fühlt sich schlechter an (ruckelt, reagiert träger, Features fallen weg) oder
  alte Spielstände lassen sich nicht mehr laden.
- Ein Client erfährt etwas, das sein Spieler nicht sehen darf (verdeckte Einheiten, fremde
  Vorräte, fremde Forschung).
- Ein einzelner fehlerhafter oder böswilliger Client bringt den Server oder ein Spiel zum Absturz.
- Netzwerkcode verteilt sich in die Spielregeln: Neue Features (wie zuletzt Belagerung, Jagd,
  Schiffe) sollen weiter nur an einer Stelle gebaut werden und im Netz automatisch wirken.
- Monatelanger Umbau ohne lauffähigen Zwischenstand: Jede Etappe endet mit einem Spiel, das
  läuft und dessen Tests grün sind.

## 3. Rahmenbedingungen

- C# auf .NET 10, MonoGame 3.8.6.1 (`Directory.Build.props`), Clients auf Windows, macOS, Linux
  (DesktopGL, WindowsDX).
- Der Server läuft in einem Linux-Container. Entwickelt wird auch auf einem Mac mit Apple
  Silicon: Das Image wird lokal für die Architektur des Rechners gebaut (arm64 bzw. x64).
- Die Spiellogik steckt heute fast ganz in `RTSGameplayScreen` (10.164 Zeilen plus Teildateien),
  vermischt mit Zeichnen, Klang und Eingabe. Die Update-Schritte sind private Methoden
  (`UpdateUnits`, `UpdateTraining`, `UpdateResearch`, `UpdateAges`, `UpdateConstruction`,
  `UpdateRepair`, `UpdateDeviceRepair`, `UpdatePredators`, `UpdateShips`, `UpdateBombard`,
  `UpdateFlee`, …).
- Das Spiel kennt genau zwei Spieler: die Felder `player1`/`player2` (64 Stellen in
  `RTSGameplayScreen.cs`), `owner == 0 ? player1 : player2`, `TileMap.StartPosition`
  (`_startP1`/`_startP2`), Nebel nur für Owner 0 und 1, `CheckDefeat` mit
  `winnerId = loser == 0 ? 1 : 0`, `SaveGameMapper.Capture(map, player1, player2, …)`.
- Viele Eingaben des Menschen sind fest auf `player1` verdrahtet (Ausbildung, Forschung,
  Zeitalter, Markt) und wirken direkt. Daneben gibt es Owner-generische Varianten für die KI
  (`IWorldActions`, `AiBridge`) und eine Befehlsschlange (`EnqueueOrder`, `DrainOrders`), die
  heute `System.Action`-Closures annimmt.
- Die Simulation rechnet mit wechselnder Bildzeit (`gameTime.ElapsedGameTime`), mit `float` und
  mit `System.Random` ohne festen Startwert (`TileMap._random`, `_wildRng`). Bitgenaue
  Gleichheit über Rechner hinweg ist nicht gegeben – deshalb kein Lockstep (siehe 4).
- Was schon hilft:
  - `tools/ai-pruefung` und `tools/spielablauf` lassen die Spielschleife ohne Grafik laufen (per
    Reflexion auf `RTSGameplayScreen`).
  - `VisibilitySystem` (AoE.Core) rechnet die Sicht schon für beliebige Spieler-Ids.
  - Einheiten haben eine `Guid Id`, die KI arbeitet je Owner (`AiAgent`, `ActivateAi(owner)`).
  - `SaveGame`/`SaveGameMapper` bilden den ganzen Weltzustand als Daten ab.
- Spielerfarben: 434 Bilder liegen als `_blau` und `_rot` vor (`Content/Einheiten`,
  `Content/Gebaeude`), das Spiel lädt sie für Owner 0 und 1 (`RTSGameplayScreen.cs:1063`, `1197`,
  `1222`).
- Repo-Gewohnheiten: Doku und Kommentare auf Deutsch, Commit-Präfixe (`FEATURE:`, `BUGFIX:`,
  `CHANGED:`), Fortschritt in `TODO.md`, Tests in `tests/AoE.Tests`, Ablaufprüfungen als Gruppen
  in `tools/spielablauf`, KI-Prüfungen in `tools/ai-pruefung`.

## 4. Ansätze

| Ansatz | Kern | Für | Gegen |
|---|---|---|---|
| **A – Simulation herauslösen** *(gewählt)* | Die Spielregeln wandern aus `RTSGameplayScreen` in eine Klasse `GameSimulation` ohne Bildschirm. Server und Einzelspieler nutzen sie; der Client im Netz spiegelt nur den Zustand. | Eine Wahrheit, neue Features wirken automatisch im Netz, sauber testbar. | Größter Umbau, mehrere Etappen bis zum ersten Online-Spiel. |
| B – Bildschirm kopflos auf dem Server | Der Server baut `RTSGameplayScreen` ohne Grafik (wie `tools/ai-pruefung`) und ruft die Update-Schritte; Netz drumherum. | Erstes Online-Spiel schneller. | Zwei Simulationen im Client, Reflexions-Krücken, jedes Feature doppelt bedenken, landet meist doch bei A. |
| Lockstep (klassisches RTS, wie AoE selbst) | Alle Rechner rechnen dieselbe Simulation im Gleichschritt, nur Befehle gehen übers Netz. | Sehr wenig Bandbreite. | Braucht bitgenaue Gleichheit (fester Takt, Festkomma statt `float`, gesäter Zufall, feste Reihenfolgen) über Windows/Mac – riesiger Umbau; jeder Spieler kennt die ganze Welt (Kartenhack); passt nicht zum gewünschten MMO-Stil mit Server. |

**Entscheidung:** A, vom Nutzer gewählt. Lockstep schied wegen fehlender Determinismus und
gewünschtem Server-Modell aus, B wegen der dauerhaften Doppelpflege.

## 5. Vom Nutzer entschieden

- Netzwerkspiel im MMO-Stil: autoritativer Server, Clients schicken Befehle.
- Eigener Server, läuft in einem Container. Zum Testen lokal in Docker.
- 2 bis 8 Spieler online gegeneinander, jeder gegen jeden; 4 gegen 4 (Teams) vorerst nicht.
- Die Plätze eines Spiels (1 bis 8) können zum Testen alle KI sein.
- Später 1 bis x Container für größere Mengen.
- **Verbindung über WebSocket** statt UDP/LiteNetLib (2026-12-26).
- **Hosting in drei Stufen** (2026-12-26): lokal auf dem eigenen Rechner, dann der eigene Swarm,
  schließlich im Internet, z. B. Azure oder Google (Anbieter offen). Siehe 6.8.
- Der Server bekommt eine einfache Weboberfläche mit Informationen wie Spielern und Servername.
- Ansatz A (Simulation herauslösen).
- Spielerfarben 3 bis 8 für den Anfang durch Umfärben beim Zeichnen statt eigener Bilder
  (Alternative: je Farbe eigene Bilder über `uebernehmen.ps1`, etwa 2.600 Bilder und rund
  250 MB mehr – verworfen, weil jede neue Einheit sonst 8 Fassungen bräuchte).

## 6. Architektur

### 6.1 Bausteine und Projekte

```
AoE.Core (unverändert, Regeln)          AgeOfEvolutions.Net (neu)
        ▲                                 Protokoll: Nachrichten, Serialisierung,
        │                                 WebSocket-Hülle, Delta-Kodierung
AgeOfEvolutions.Core                             ▲            ▲
  Simulation/GameSimulation (neu)  ◄─────────────┼────┐       │
  Simulation/Commands, Events (neu)              │    │       │
  Data/ (TileMap, Unit, Player, …)               │    │       │
  Screens/ (Zeichnen, Eingabe, Menüs)  ──────────┘    │       │
        ▲                                             │       │
  DesktopGL / WindowsDX (Clients)        AgeOfEvolutions.Server (neu, Konsole, Docker)
                                           Lobby · Räume · Netz · Web-UI
```

- **`GameSimulation`** (in `AgeOfEvolutions.Core/Simulation/`, *meine Festlegung*: zunächst im
  bestehenden Projekt, weil `TileMap`, `Unit`, `Player`, `Building` dort liegen; ein späteres
  eigenes Projekt bleibt möglich). Hält `TileMap`, die Spielerliste, die Einheiten und alles, was
  heute die Update-Schritte des Bildschirms anfassen. Kennt **kein** `GraphicsDevice`, keinen
  `SoundBoard`, keinen `ScreenManager`, kein HUD.
  - `Apply(Command)` – prüft und führt einen Befehl aus (siehe 6.3).
  - `Step(float dt)` – ein Simulationsschritt, in derselben Reihenfolge wie heute
    `RTSGameplayScreen.Update`.
  - `Events` – was im Schritt passiert ist und den Bildschirm interessiert (siehe 6.2).
  - Darf die MonoGame-Mathe-Typen (`Vector2`) weiter nutzen; die verwaltete
    `MonoGame.Framework.dll` läuft im Container ohne Grafik, wie `tools/ai-pruefung` zeigt.
- **`AgeOfEvolutions.Net`** (neu, net10.0): Nachrichtentypen, Binär-Serialisierung,
  WebSocket-Anbindung hinter einer eigenen Schnittstelle (austauschbar). Von Server und Client
  benutzt.
- **`AgeOfEvolutions.Server`** (neu, net10.0, Konsole mit Generic Host): Lobby, Räume (je ein
  laufendes Spiel mit einer `GameSimulation`), Netzdienst, Weboberfläche. Dazu `Dockerfile` und
  `docker-compose.yml` im Repo.
- **Client**: `RTSGameplayScreen` bekommt zwei Betriebsarten (6.6): *lokal* (steppt eine
  eigene `GameSimulation`) und *Netz* (spiegelt den Zustand vom Server).

### 6.2 Ereignisse statt Direktaufrufe

Die Update-Schritte rufen heute direkt `ShowHudMessage`, `EmitSound`, Partikel, Kamera-Hinweise
und Angriffswarnungen auf. In `GameSimulation` werden daraus **Ereignisse** (`SimEvent`, z. B.
`HudMessage(owner, text)`, `Sound(kind, position)`, `UnitDied(id)`, `BuildingDestroyed(id)`,
`AgeReached(owner, age)`, `UnderAttack(owner, position)`, `GameOver(winner)`), die der Bildschirm
nach jedem Schritt abholt und darstellt. Ereignisse tragen den Owner, für den sie bestimmt sind
(oder „alle, die die Stelle sehen“), damit der Server sie später gezielt verschicken kann.

### 6.3 Befehle als Daten

Die Befehlsschlange nimmt keine Closures mehr, sondern **Befehle als Daten**
(`record`-Typen, alle mit `Owner`). Die Liste ergibt sich aus dem, was die Eingabe heute
(`HandleRtsInput`, `LeftClick`, `IssueCommand`, Tasten des Baumenüs und der Gebäude) und
`IWorldActions` tun; mindestens:

`Move`, `Gather`, `Build`, `AssignBuilder`, `Attack`, `Stop`, `Train` (Gebäude, Einheit, Anzahl),
`CancelTraining`, `Research`, `AdvanceAge`, `Trade`, `Repair`, Belagerung aufbauen/abbauen
(Taste S), an Bord gehen/absetzen (Schiffe), Formation, Sammelpunkt.

- Mensch, eingebaute KI, REST-API (`AiApiServer`) und Netz benutzen dieselben Befehle.
- `Apply` prüft alles, was ein Client fälschen könnte: Gehören die Einheiten/Gebäude dem
  `Owner`? Ist das Ziel für ihn sichtbar bzw. erkundet? Reichen die Rohstoffe? Ein abgelehnter
  Befehl ändert nichts (Konvention wie in `IWorldActions`).
- Alle Stellen, die heute fest `player1` nehmen, werden Owner-generisch.

### 6.4 Bezeichner

Jede Einheit, jedes Gebäude und jedes Tier bekommt eine kompakte, für die Lebensdauer feste
**`NetId`** (`int`, von der Simulation vergeben), *meine Festlegung*: 16 Byte `Guid` je Objekt
und Schnappschuss wären zu viel. Befehle und Schnappschüsse verweisen nur über die `NetId`.

### 6.5 2 bis 8 Spieler

- `player1`/`player2` werden zu einer Spielerliste (`Players[0..7]`, Owner = Index).
- **Startplätze** für N Spieler: gleichmäßig verteilt (z. B. auf einem Ring um die Kartenmitte
  mit Zufallsversatz), Mindestabstand untereinander, Seen nicht in Startzonen – wie bisher, nur
  für N. Insel-Karten (`ChooseStartPositionsOnIslands`) ebenso.
- **Kartengröße**, *meine Festlegung*: bis 4 Spieler jede Größe, ab 5 Spielern mindestens
  „Kontinent“ (128). Die Lobby erzwingt das.
- **Nebel** für jeden Spieler im Takt (`UpdateFogOfWarForPlayer` für alle Owner).
- **Niederlage und Sieg:** Die Regel bleibt (keine Dorfbewohner und keine Gebäude = besiegt).
  Ein Besiegter schaut danach zu (sieht alles). Das Spiel endet, wenn nur noch einer übrig ist.
- **KI unter mehreren Gegnern:** `EnemyInfo` bekommt den Owner; `ArmyCommander` wählt einen
  Gegner als Ziel (z. B. den nächsten oder schwächsten) und bleibt eine Weile dabei, statt
  Wellen über alle Gegner zu verstreuen.
- **Markt:** ein Kurs für alle Spieler, wie heute.
- **Wege** (`TileMap.UpgradeRoads`) werden heute beim Aufstieg eines der beiden Spieler für die
  ganze Karte ausgebaut. *Meine Festlegung:* Die Wegstufe folgt dem höchsten Zeitalter, das
  irgendein Spieler erreicht hat – also wie heute, nur für N.
- **Völker** (`Player.Civilization`, heute fest „Briten“ und „Azteken“), *meine Festlegung*: Die
  vorhandenen Völker werden den Plätzen reihum zugeteilt; eine Auswahl im Raum kommt später.
- **Spielstände** speichern alle Spieler; alte Spielstände mit zwei Spielern laden weiter
  (*meine Festlegung*: `SaveGame` bekommt eine Spielerliste; ältere Fassungen werden beim Laden
  auf die Liste umgesetzt).
- **Spielerfarben** für 8 Spieler: Blau, Rot, Grün, Gelb, Türkis, Lila, Grau, Orange (in dieser
  Reihenfolge den Owners 0 bis 7 zugeordnet). Vom Nutzer für den Anfang entschieden:
  **Umfärben beim Zeichnen.** Blau und Rot nutzen weiter ihre eigenen Bilder (`_blau`, `_rot`).
  Die Farben 3 bis 8 entstehen aus den `_blau`-Bildern über einen Shader, der nur die
  Teamfarbe (Fahne, Banner, Kittel) gegen die Spielerfarbe tauscht; es kommen keine neuen
  Bilddateien hinzu. Wie der Shader die Teamfarbe erkennt (Farbtonbereich, Maske), entscheidet
  der Bauende. Färbt er bei einem Bild sichtbar falsch, darf für dieses Bild später eine eigene
  Fassung über `tools/bilder/uebernehmen.ps1` nachgelegt werden; das Laden muss eine solche
  Fassung dann dem Shader vorziehen.
- Der **Einzelspieler** bekommt im Hauptmenü „Gegner: 1 bis 7“ (*meine Festlegung*: so lässt sich
  N-Spieler-Logik schon vor dem Netz spielen und prüfen).

### 6.6 Takt und Darstellung

- **Server:** fester Takt von **20 Schritten pro Sekunde** (`dt = 0,05 s`), *meine Festlegung*.
  Reicht das für Kampf oder Wegfindung nachweislich nicht, darf der Bauende auf 30 gehen.
- **Einzelspieler** steppt seine `GameSimulation` in Etappe 1 weiter mit der Bildzeit, damit
  sich nichts ändert. `Step(dt)` muss mit beiden Takten dasselbe Spiel ergeben; das wird mit
  `tools/ai-pruefung` und `tools/spielablauf` bei `dt = 0,05` nachgewiesen.
- **Netz-Client:** `RTSGameplayScreen` hält im Netzbetrieb eine **Spiegelwelt** – dieselben
  `TileMap`-/`Unit`-/`Building`-Objekte, die das Zeichnen heute liest, aber gefüllt aus den
  Schnappschüssen statt gerechnet. So bleibt der gesamte Zeichencode (Gang nach Strecke,
  Schatten, Wind, Animationen) erhalten.
  - **Interpolation:** Der Client zeichnet etwa 100–150 ms in der Vergangenheit und
    interpoliert Positionen zwischen zwei Schnappschüssen; so bewegen sich Figuren weich,
    obwohl nur 10 Schnappschüsse pro Sekunde ankommen.
  - **Sofortige Rückmeldung:** Auswahl, Zielmarke, Bestätigungsklang und Mauszeiger reagieren
    ohne Warten auf den Server. Die eigentliche Bewegung beginnt, wenn der Server sie bestätigt
    (bei lokaler Verbindung kaum spürbar).
  - **Vorhersage** der eigenen Bewegung (Client rechnet vor, Server korrigiert) ist *meine
    Festlegung* für später (Abschnitt 8), nicht für diese Etappen.

### 6.7 Netz

- **Verbindung:** WebSocket (binäre Nachrichten), vom Nutzer entschieden (2026-12-26). Grund: ein
  Port für Spiel, Lobby und Weboberfläche, HTTPS als Verschlüsselung, läuft auch hinter Firewalls
  und auf Diensten, die nur HTTP annehmen (Azure Container Apps, Google Cloud Run). Nachteil: Geht
  ein Paket verloren, wartet alles dahinter; bei 10 Schnappschüssen pro Sekunde und 100 bis 150 ms
  Versatz (6.6) vertretbar.
  - Alles kommt zuverlässig und geordnet an. Kommt ein Client nicht nach, lässt der Server für ihn
    veraltete Schnappschüsse aus, statt sie zu stauen; Befehle, Ereignisse und private Daten nie.
  - `TCP_NODELAY` ist an. Spiel und Server kennen nur eine Schnittstelle (z. B. `IConnection`), damit
    die Verbindungsart später ohne Eingriff in die Regeln wechseln kann.
- **Port** (Standard, per Umgebungsvariable änderbar): `8090/tcp` für alles, das Spiel unter `/ws`
  (*meine Festlegung*: nicht 8080, das belegt die lokale KI-API des Spiels mit
  `--api`, `AiApiServer.DefaultPort`).
- **Verbindungsaufbau:** Client nennt Protokollversion und Spielernamen. Die Protokollversion
  ist eine eigene Konstante in `AgeOfEvolutions.Net`, unabhängig von der Spielversion; passt sie
  nicht, lehnt der Server mit klarer Meldung ab. Spielernamen sind frei wählbar, keine Konten;
  doppelte Namen im selben Raum bekommen eine Nummer angehängt.
- **Schnappschüsse** (Ablauf wie in Quake 3 / Overwatch):
  - Der Server schickt jedem Client **10 Schnappschüsse pro Sekunde** (jeden zweiten Takt).
  - Inhalt: alle eigenen Objekte plus alle fremden Objekte und Tiere auf Kacheln, die der
    Spieler **gerade sieht**. Was im Nebel liegt, fehlt – der Client zeigt dort das zuletzt
    Gesehene, wie heute (Gebäude-Erinnerung).
  - **Delta:** gegen den letzten an diesen Client gesendeten Schnappschuss (die Verbindung ist
    zuverlässig, eine Bestätigung ist nicht nötig) nur geänderte Felder;
    Positionen quantisiert (z. B. 1/16 Kachel in `int16`), Lebenspunkte und Zustände als kleine
    Ganzzahlen.
  - Neu sichtbare Objekte kommen vollständig, verschwundene als Liste von `NetId`s.
- **Karte:** Beim Spielstart bekommt jeder Client die Karte vollständig (Kacheltypen,
  komprimiert) – der Client würfelt die Karte nicht selbst nach. Änderungen an Kacheln (Bäume
  gefällt, Vorräte, Trampelpfade, Felder) gehen als Deltas, aber nur für Kacheln, die der
  Spieler gerade sieht; im Nebel bleibt der zuletzt gesehene Stand.
- **Private Spielerdaten** (Vorräte, Bevölkerung, Zeitalter und Aufstieg, Forschungen,
  Warteschlangen) gehen nur an ihren Besitzer, zuverlässig, bei Änderung.
- **Zuschauer** (Besiegte, oder wer einem reinen KI-Spiel zusieht) bekommen alles, ohne Nebel. Bei Spielen mit Menschen
  lässt der Server niemanden sonst zusehen.
- **Schutz:** Befehle je Client begrenzt (z. B. 50 pro Sekunde), Nachrichten mit Größenlimit,
  fehlerhafte Nachrichten trennen nur diesen Client. Ein Fehler in einem Raum beendet nur diesen
  Raum, nicht den Server.
- **Verbindungsabbruch**, *meine Festlegung*: Die Einheiten des Spielers bleiben stehen,
  Warteschlangen laufen weiter. Er kann in dasselbe Spiel zurück, solange es läuft, und bekommt
  dann einen vollständigen Schnappschuss. Erkannt wird er an einem Rückkehr-Schlüssel, den der
  Server beim Beitritt vergibt und der Client sich merkt – nicht am Namen allein, sonst könnte
  jeder einen fremden Platz übernehmen. Seit 2026-12-27 vertritt nach 1 Minute eine KI (siehe unten).
- **Budget** (Abnahme in Etappe 3/4): im Mittel höchstens 30 KB/s je Client, Spitzen höchstens
  100 KB/s, bei 8 Spielern auf „Welt“-Karte nach 30 Minuten KI-Spiel.

### 6.8 Server

- Konsole mit Generic Host, Logging über `Microsoft.Extensions.Logging` auf die Konsole (landet
  in `docker logs`).
- **Lobby** (eigene Schnittstelle, z. B. `ILobby`, damit sie später als eigener Dienst mehrere
  Container bedienen kann):
  - Liste der Räume (Name, Karte, Kartengröße, Plätze belegt/8, Zustand).
  - Raum anlegen; wer ihn anlegt, ist sein Gastgeber.
  - Der Gastgeber stellt Karte, Kartengröße, Kartenstil, Startkapital, Tempo (heute
    `UnitSpeed`, `GatherSpeed`, `ProductionSpeed` in den Einstellungen) und die 8 Plätze ein:
    *offen*, *KI (Stufe)*, *geschlossen*.
  - Beitreten, Bereit melden, der Gastgeber startet. Ab 1 Mensch oder nur KI mit Zuschauer.
- **Räume:** Jeder laufende Raum hat seine `GameSimulation`, seine KI-Agenten und seinen Takt.
  Mehrere Räume pro Container; wie sie auf Threads verteilt werden, entscheidet der Bauende.
  Beendete Räume werden nach kurzer Zeit aufgeräumt.
- **Konfiguration** über Umgebungsvariablen: `SERVER_NAME`, `HTTP_PORT`, `MAX_ROOMS`,
  `SERVER_PASSWORD` (leer: kein Zugangsschutz; auch als Docker-Secret lesbar).
- **Zugang**, *meine Festlegung*, bis der Nutzer anders entscheidet: anfangs ein gemeinsames
  Server-Passwort, keine Benutzerkonten.
- **Container:** mehrstufiges `Dockerfile` (SDK-Image zum Bauen, schlankes Laufzeit-Image),
  `docker-compose.yml` für den lokalen Test, Healthcheck auf `/health`.
- **Hosting:** überall dasselbe Image, nur die Umgebungsvariablen unterscheiden sich.
  1. *Eigener Rechner:* `docker compose up`, ohne Passwort.
  2. *Eigener Swarm:* Image aus einer Registry (Swarm baut nicht selbst), gebaut für amd64 und
     arm64; genau eine Instanz, weil laufende Spiele im Speicher des Containers liegen.
  3. *Internet:* HTTPS/WSS, Passwort, Begrenzungen aus 6.7, Wiederverbinden. Für den Anfang eine
     kleine VM: kein Zeitlimit je Verbindung (Cloud Run trennt nach höchstens 60 Minuten). Ein
     Neustart des Containers beendet laufende Spiele.

### 6.9 Weboberfläche

- Liefert der Server-Container selbst (ASP.NET Core Minimal API auf `HTTP_PORT`).
- `GET /` – eine schlichte Seite (statisches HTML/JS, eingebettet, keine Frameworks), lädt sich
  alle 2–5 s selbst neu. Zeigt:
  - Servername, Version, Laufzeit, Takt und Auslastung (Zeit je Takt, Räume, Verbindungen).
  - Räume: Name, Zustand (offen, läuft, beendet), Karte und Größe, Spielzeit.
  - Je Raum die Spieler: Name, Mensch oder KI (mit Stufe), Ping, Zeitalter, Bevölkerung,
    besiegt ja/nein.
- `GET /api/status` – dieselben Daten als JSON. Eine spätere Lobby für mehrere Container fragt
  genau diese Schnittstelle ab.
- `GET /health` – für den Container-Healthcheck.
- Nur Anzeige; keine Aktionen.
- `GET /admin` (seit 2026-12-26) – nach Anmeldung mit `ADMIN_PASSWORD` ein laufendes Spiel ansehen, siehe Wunsch unten.

### 6.10 Client

- Hauptmenü: neuer Eintrag **„Netzwerkspiel“** → Serveradresse (Vorgabe `localhost:8090`) und
  Spielername (beides gemerkt in den Einstellungen) → **Lobby** (Räume, „Spiel anlegen“,
  „Beitreten“, „Zuschauen“) → **Raum** (Plätze, Einstellungen, Bereit, Start) → Spiel.
- Optik der neuen Menüs wie die bestehenden (`MenuScreen`, `MainMenuScreen`).
- Im Netzspiel: kein Speichern, keine Pause; Verbindungsverlust zeigt einen Hinweis und
  versucht neu zu verbinden.
- HUD zeigt die Mitspieler (Name, Farbe, Ping, besiegt).

## 7. Etappen

Jede Etappe endet mit einem lauffähigen Spiel, grünen Tests (`dotnet test`), grünen
`tools/spielablauf`-Gruppen und `tools/ai-pruefung`, beide Clients bauen.

1. **Simulation herauslösen.** `GameSimulation`, Ereignisse, Befehle als Daten, `NetId`.
   `RTSGameplayScreen` steppt sie und stellt nur noch dar. `tools/ai-pruefung` und
   `tools/spielablauf` sprechen `GameSimulation` direkt an statt per Reflexion den Bildschirm.
   *Abnahme:* Spiel verhält sich wie vorher; alle bestehenden Prüfungen grün, zusätzlich bei
   `dt = 0,05`.
2. **2 bis 8 Spieler lokal.** Spielerliste, Startplätze für N, Farben, Nebel für alle,
   Sieg/Niederlage für N, KI-Zielwahl unter mehreren Gegnern, Spielstände mit N Spielern (alte
   laden weiter), Menüpunkt „Gegner: 1 bis 7“.
   *Abnahme:* lokales Spiel 1 Mensch gegen 7 KI auf „Kontinent“ läuft 30 Minuten ohne Fehler;
   neue `ai-pruefung`-Gruppe mit 8 KI.
3. **Server, Lobby, Weboberfläche im Container.** `AgeOfEvolutions.Net`,
   `AgeOfEvolutions.Server`, Schnappschüsse mit Interest Management und Delta, `Dockerfile`,
   `docker-compose.yml`. Ein kopfloser **Test-Bot-Client** (Konsole) verbindet sich, legt Räume
   an, schaut zu und misst Bandbreite.
   *Abnahme:* `docker compose up`, Weboberfläche zeigt Server und Räume; reines KI-Spiel mit 8
   Plätzen läuft 30 Minuten; Budget aus 6.7 eingehalten, auch mit 8 Test-Clients bei künstlich
   100 ms Verzögerung und 2 % Paketverlust; Takt im 95. Perzentil unter 25 ms;
   Test, dass ein Schnappschuss nie ein Objekt außerhalb der Sicht enthält.
4. **Spiel als Netz-Client.** Menüs Netzwerkspiel/Lobby/Raum, Spiegelwelt, Interpolation,
   sofortige Rückmeldung, Zuschauen, Wiederverbinden.
   *Abnahme:* auf einem Rechner 2 Clients plus KI gegen den lokalen Docker-Server, ein Spiel bis
   zum Sieg; Wiederverbinden nach Trennung; Weboberfläche zeigt Ping und Stand je Spieler.

### Wunsch vom 2026-12-26: als Admin zusehen

Der Nutzer möchte auf der Weboberfläche als Admin ein laufendes Spiel auswählen, eine Übersicht darüber bekommen und es dann
bei sich im echten Spiel öffnen: ohne Nebel des Krieges, ohne eigene Farbe, nur zusehen, wie KIs und Spieler spielen.

- **Teil A, Weboberfläche: fertig (2026-12-26).** Admin-Anmeldung mit eigenem Passwort, Karte und Zahlen je Spiel.
- **Teil B, Zusehen im Spiel: fertig (2026-12-26).** Nutzer: „Lokal wird das Spiel gestartet und ich kann mich als admin an laufende
  spiele Anmelden.“ Deshalb ein Menüpunkt im Spiel („Online zuschauen“) statt eines Knopfs im Web. Spiegelwelt, Interpolation und
  Verbindung sind damit für den Rest von Etappe 4 vorhanden.
- Zuschauer bekommen vom Server schon heute alles ohne Nebel (`PlayerFeed.SPECTATOR`).

### Entschieden am 2026-12-26: selbst online spielen

Schritte: 1. selbst spielen gegen KIs, 2. Lobby und Raum für mehrere Menschen, 3. Wiederverbinden, 4. Abnahme.

- Spielername und Name des Spiels sind frei editierbar.
- Verliert jemand die Verbindung, übernimmt eine KI, bis er zurück ist (Schritt 3, **fertig 2026-12-27**). Nutzer: „2min sind etwas
  viel, nach 1min“ (`ServerOptions.DeputyAfter`).
- Im Heimnetz darf jeder Spiele anlegen; ein Passwort erst fürs Internet.
- Neben Spielen mit Menschen laufen im Swarm nur 3 bis 4 KI-Spiele.
- Auf dem eigenen Rechner ist man in der Welt immer Spieler 0: `MirrorWorld` tauscht die Nummern beim Empfang, die Farbe
  (`Player.Colour`) bleibt die des Servers.

### Wunsch vom 2026-12-27 zu Schritt 2: gemeinsam anfangen

Nutzer: „nachdem der erste das Spiel startet, kann jemand anders erst später einloggen, was manchmal minuten dauern kann. Solange
würden die Anderen ja scon spielen können, was unfair wäre“.

**Entschieden** (Nutzer: „ja, Warteraum und gemeinsamen Anpfiff so umsetzen“):
1. *Warteraum:* Nach dem Anlegen sieht man die Plätze und wer da und bereit ist. Solange ein Platz offen ist, startet nichts; der
   Gastgeber kann ihn schließen oder einer KI geben. Ändert er nur einen freien Platz, bleiben die anderen bereit, sonst nicht.
2. *Gemeinsamer Anpfiff:* Nach „Start“ steht die Spielzeit, bis jeder Rechner `Loaded` meldet, dann 3-2-1 für alle (`Kickoff`,
   `RunningGame.WaitForAll`). Wer nach 60 Sekunden nicht geladen hat, wird von einer KI (Stufe Normal) vertreten, bis er da ist.
   Allein gegen KIs entfällt das Herunterzählen, bei reinen KI-Spielen auch das Warten.

### Etappe 5 (Wunsch vom 2026-12-26): mehrere Knoten mit einem Master

Nutzer: „das man wie in swarm oder kubernetes üblich mehrere nodes für Spiel-Server benutzen kann. Dafür brauchen wir dann noch einen
Master der weiss welche server am laufen sind“. Entwurf, noch nicht begonnen:

- **Master** (eigener Dienst, eine Instanz): die eine Adresse, die Spieler und Weboberfläche kennen. Führt die Liste der Spiel-Server
  und aller Räume, wählt für ein neues Spiel den Server mit der meisten Reserve. Rechnet selbst keine Spiele.
- **Spiel-Server** (beliebig viele): melden sich beim Start selbst beim Master an und schicken regelmäßig ein Lebenszeichen mit
  Räumen und Rechenzeit. Bleibt es aus, nimmt der Master den Server aus der Liste. So geht es in Swarm und Kubernetes gleich.
- **Weg der Spieldaten:** zu entscheiden. Über den Master (eine Adresse, ein Port, ein Zertifikat, dafür läuft aller Verkehr durch ihn)
  oder direkt zum Spiel-Server (weniger Last und Verzögerung, dafür braucht jeder Knoten eine erreichbare Adresse).
- Ein laufendes Spiel bleibt auf seinem Knoten, denn es lebt im Speicher; fällt er aus, ist es verloren. Beim Aktualisieren nimmt ein
  Server erst keine neuen Spiele mehr an und endet, wenn seine letzten vorbei sind.
- Ein einzelner Server ohne Master muss weiter gehen (eigener Rechner).

## 8. Später (nicht in diesen Etappen)

- Vorhersage der eigenen Bewegung mit Server-Korrektur, falls es übers Internet träge wirkt.
- Teams (4 gegen 4), gemeinsame Sicht im Team.
- Spieler hostet im eigenen Spiel (Server im Prozess).
- Konten, Admin-Aktionen in der Weboberfläche, Chat.

## 9. Offene Fragen an den Nutzer

Keine. Die einzige offene Frage nach der Prüfung (Spielerfarben) ist in Abschnitt 5 und 6.5
beantwortet.

## 10. Dem Bauenden überlassen

- Innerer Aufbau von `GameSimulation` (Teildateien, Systeme), solange die Regeln aus 6.1–6.3
  gelten.
- Serialisierung (handgeschrieben mit `BinaryWriter` oder eine Bibliothek) und genaues
  Nachrichtenformat.
- Delta-Kodierung im Detail, Quantisierung, Kompression der Karte.
- Thread-Modell der Räume.
- Aufbau der Weboberfläche innerhalb der Vorgaben aus 6.9.
- Reihenfolge der Arbeiten innerhalb einer Etappe.

## Zugang übers Internet (Entwurf 2026-12-27)

Vorgaben des Nutzers: Jeder hat Benutzername und Passwort, ein Konto anlegen kann nur, wer vorher einen Key bekommen hat. Online steht nur
der Eingang (Azure), die Spiele rechnen auf dem eigenen Swarm, verteilt auf zwei Raspis. Traefik in der Cloud und auf dem Swarm. Höchstens
10 bis 20 externe Spieler.

**Weg:** Spiel → Traefik (Azure, TLS) → Tunnel → Traefik (Swarm) → Spielserver `/s1` (`raspi4`) oder `/s2` (`raspi2`). Der Swarm baut den
Tunnel nach außen auf, am Router ist kein Port offen. Traefik fragt vor jeder Verbindung nach `/s1` und `/s2` den Anmeldedienst (ForwardAuth).

**Anmeldedienst** (`AgeOfEvolutions.Gate`, eigener kleiner Container neben dem Traefik in Azure):
- *Keys:* legt der Admin an, mit einem Vermerk für wen. Gelten einmal und 14 Tage.
- *Konten:* Name und Passwort (PBKDF2 mit Salz). Der Admin kann sperren und ein Passwort zurücksetzen. Keine E-Mail-Adressen.
- *Anmeldeschein:* zufällig, 30 Tage gültig, gespeichert ist nur seine Prüfsumme. Das Spiel merkt sich den Schein, nie das Passwort, und
  schickt ihn beim Verbinden als `Authorization: Bearer` mit.
- *Ablage:* eine Datei auf der dauerhaften Platte, bei jeder Änderung neu geschrieben und dann umbenannt. Für 20 Konten braucht es keine Datenbank.
- *Bremse:* Fehlversuche je Konto und für alle zusammen. Falscher Name und falsches Passwort geben dieselbe Antwort.
- *Lobby:* fragt beide Spielserver ab und gibt Angemeldeten eine gemeinsame Liste. Ein neues Spiel kommt auf den Server mit weniger Last.
- *Admin-Seite:* nicht über den öffentlichen Eingang erreichbar.

**Spielserver:** Ein zweiter Port (`GATE_PORT`) ist nur für den Tunnel da. Er verlangt bei jeder Anfrage das gemeinsame Geheimnis, kennt weder
Status- noch Admin-Seite und nimmt den Spielernamen vom Anmeldedienst statt aus der Begrüßung. Eine Sperre meldet ihm der Anmeldedienst, er
trennt dann auch laufende Verbindungen. Der bisherige Port bleibt fürs Heimnetz und die KI-Spiele, wie er ist.

**Spiel:** unter „Online“ zusätzlich „Anmelden“ und „Konto erstellen“ (Key, Name, Passwort). Der Rückkehr-Schlüssel merkt sich auch den Server.

**Viele Spiele (Nutzer 2026-12-27):** Lobby im Spiel und Admin-Seite müssen mit 100 Spielen klarkommen, auch wenn es heute viel weniger sind:
blättern mit Maus und Tastatur, beitretbare Spiele zuerst, filtern nach Name. Getestet wird mit 100 Einträgen.

**Abnahme auf dem Mac:** beide Traefik, Anmeldedienst, zwei Spielserver und 20 Spieler mit dem Netz-Bot. Kein Zugang ohne Schein, mit
gesperrtem Konto, verbrauchtem oder abgelaufenem Key; Rückkehr nach Abbruch; Takt im 95. Perzentil unter 25 ms.

**Anmelden über einen Anbieter (OAuth, Nutzer 2026-12-27: „wäre praktisch“):** zweiter Weg neben Name und Passwort, gebaut nach dem ersten.
- Der Anmeldedienst spricht OpenID Connect (Authorization Code mit PKCE), damit Google und Microsoft derselbe Code sind.
- Das Spiel öffnet den Browser und wartet auf einem nur lokal erreichbaren Port auf die Rückkehr. So bekommt der Rechner den Schein, auf dem
  angemeldet wurde; ein zugeschickter Link kann niemandem fremde Scheine verschaffen.
- Beim ersten Mal verlangt der Dienst einen Key und einen Spielernamen. Gespeichert werden nur Anbieter und Kennung, keine E-Mail.
- Danach gilt derselbe Anmeldeschein wie sonst; Traefik, Lobby und Spielserver ändern sich nicht. Sperren wirkt für beide Wege.
- Ein bestehendes Konto lässt sich verknüpfen, wenn man angemeldet ist. Nie automatisch über gleiche Namen oder E-Mails.
- Anbieter: Google und Microsoft, sofern beide kostenlos bleiben (Nutzer 2026-12-27).

**Offen:** VM oder App Service in Azure (Empfehlung VM: WireGuard, keine Grenze für lange Verbindungen).
