# Der Spielserver

Verwaltet die Netzwerkspiele: Lobby mit Räumen, bis zu acht Spieler oder KIs je Raum. Der Server rechnet das Spiel, die
Clients schicken nur Befehle und bekommen nur, was ihr Spieler sieht. Entwurf und Begründungen:
[Netzwerkspiel – Design](superpowers/specs/2026-11-28-netzwerkspiel-design.md).

**Mitspielen geht im Spiel noch nicht** (Etappe 4), bis dahin spielt der Test-Client `tools/netz-bot`. **Zuschauen geht:** siehe
„Im Spiel zuschauen“.

## Starten

```bash
docker compose up --build          # Statusseite: http://localhost:8090
ADMIN_PASSWORD=geheim docker compose up --build            # mit Übersicht laufender Spiele unter /admin
SERVER_PASSWORD=geheim docker compose up --build           # nur mit Passwort zu betreten
# ohne Docker: einmal die Weboberfläche bauen (braucht Node), dann den Server
(cd AgeOfEvolutions/AgeOfEvolutions.Server/web && npm ci && npm run build)
dotnet run --project AgeOfEvolutions/AgeOfEvolutions.Server
```

Auf dem eigenen Rechner stehen die Einstellungen am besten in `.env` (Vorlage `.env.example`, nicht in Git): `docker compose` liest
sie von selbst.

| Umgebungsvariable | Vorgabe | Bedeutung |
|---|---|---|
| `SERVER_NAME` | Age of Evolutions | Name auf der Statusseite und in der Lobby |
| `HTTP_PORT` | 8090 | der eine Port für alles |
| `MAX_ROOMS` | 4 | höchstens so viele Räume zugleich |
| `SERVER_PASSWORD` | leer | Passwort zum Verbinden; leer: jeder darf herein |
| `SERVER_PASSWORD_FILE` | – | Datei mit dem Passwort (Docker-Secret), geht vor |
| `ADMIN_PASSWORD` | leer | Passwort für `/admin`; leer: kein Admin. Auch als `ADMIN_PASSWORD_FILE` |
| `ALLOW_AUTOPILOT` | aus | `1` nur für Tests: Clients dürfen ihren Platz der KI überlassen |

| Adresse | |
|---|---|
| `/` | Startseite: Server, Räume, Spieler, Rechenzeit (ohne Passwort lesbar) |
| `/api/status` | dasselbe als JSON |
| `/admin` | dieselbe Seite, öffnet gleich die Anmeldung. Danach: ein laufendes Spiel ansehen – Karte ohne Nebel, Rangliste, Verlauf, Chronik |
| `/health` | für den Healthcheck |
| `/ws` | WebSocket des Spiels |

Im Internet gehört ein Proxy mit TLS davor, der `/ws` als WebSocket durchreicht (`wss://`): Der Server selbst spricht nur
unverschlüsselt, auch das Passwort. Räume liegen nur im Speicher: Ein Neustart beendet laufende Spiele, und es darf nur **eine**
Instanz laufen (im Swarm `replicas: 1`). Image für amd64 und arm64: Zeile oben im `Dockerfile`. Swarm und Cloud sind noch nicht
ausprobiert.

## Aufbau

- `AgeOfEvolutions.Net`: Nachrichten, Schnappschüsse mit Deltas, Verbindung; ohne Abhängigkeit vom Spiel.
- `AgeOfEvolutions.Core/Online`: `WorldFeed`/`PlayerFeed` (was ein Spieler sehen darf), `CommandCodec`, `PrivateState`.
- `AgeOfEvolutions.Server`: `Lobby` (Räume, Rückkehr nach Verbindungsabbruch), `RunningGame` (je Spiel ein Faden, 20 Schritte/s,
  10 Schnappschüsse/s; die KIs denken versetzt, nicht alle im selben Schritt), `GameOverview`/`GameHistory` (Daten für den Admin).
- `AgeOfEvolutions.Server/web`: die Weboberfläche, siehe unten. Der Bau liegt in `wwwroot/` (nicht in Git).

**Zuschauen:** Ein Zuschauer sieht alles ohne Nebel. Bei Spielen mit Menschen darf das deshalb nur, wer selbst mitgespielt und
aufgegeben hat; bei reinen KI-Spielen jeder. Der Admin sieht auf `/admin` jedes Spiel. Solange er zusieht, läuft es auch ohne Clients weiter.

## Im Spiel zuschauen

Hauptmenü → „Online zuschauen“: Serveradresse (Vorgabe `localhost:8090`) und Admin-Passwort (`ADMIN_PASSWORD` des Servers)
eingeben oder mit Strg/⌘+V einfügen, Enter, laufendes Spiel wählen. Zu sehen ist das echte Spiel ohne Nebel und ohne eigene Farbe;
Befehle gibt es nicht. Links unten stehen alle Spieler: Ein Klick oder die Tasten 1 bis 8 fliegen zur Stadt und zeigen oben deren
Vorräte. Ein Klick auf eine Einheit oder ein Gebäude sagt, was es ist und wem es gehört.

Die Adresse merkt sich das Spiel, das Passwort nie. Spiel und Server müssen dieselbe Protokollversion haben (`Protocol.VERSION`).
Das Bild läuft dem Server gut eine halbe Sekunde nach, damit Bewegungen glatt bleiben. Für Tests:
`AOE_ADMIN_PASSWORD=… AgeOfEvolutions --zuschauen localhost:8090` zeigt gleich die laufenden Spiele zur Auswahl.

Aufbau: `Online/SpectatorClient` (Verbindung), `Online/MirrorWorld` (Welt aus den Schnappschüssen), `Online/PlaybackClock` (Uhr),
`Screens/WatchScreen` (Anmeldung), `Screens/RTSGameplayScreen.Zuschauen.cs` (Bild).

## Weboberfläche

React, TypeScript, Vite, Tailwind, TanStack Query und Radix; Karte (Canvas) und Verlaufskurven (SVG) sind selbst gezeichnet.
Alles kommt vom eigenen Server, auch die Schriften (Alegreya). In `web/`:

```bash
npm run dev       # mit sofortigen Änderungen; Daten vom Server auf Port 8090 (anders: SERVER=http://… npm run dev)
npm run build     # Typprüfung und Bau nach ../wwwroot
npm test
npm run bilder    # verkleinert Bilder aus AgeOfEvolutions.Core/Content nach public/bild; nur nach Änderungen an der Spielgrafik
```

Die Karte zeigt Böden, Bäume und Gebäude des Spiels, Einheiten als Zeichen: Kreis Dorfbewohner, Raute Soldat, Kreuz Mönch, Rumpf Schiff.
Die Umfärbung in `web/src/karte/farbe.ts` folgt `Spielerfarbe.fx`: Ändert sich die eine, muss die andere mit. Der Stand kommt jede
Sekunde (`/api/admin/games/ID`), Verlauf (`/history`) alle 5 s, Boden (`/terrain`) alle 10 s.

Meldungstexte aus den Spielregeln kommen vom Server auf Deutsch, die Sprache gilt je Prozess – für Etappe 4 bedenken.

## Abnahme

```bash
# acht Clients, je Richtung 100 ms Verzögerung und 2 % Paketverlust; eigener Port 8091
docker compose -p aoe-test -f docker-compose.test.yml up --build --abort-on-container-exit --exit-code-from bots
docker compose -p aoe-test -f docker-compose.test.yml down

# acht KIs, ein Zuschauer, gegen den laufenden Server
dotnet run -c Release --project tools/netz-bot -- spieler 0 minuten 30 land wiking
```

Kürzer oder anders: `MINUTEN=1`, `LAND=wiking`, `KARTE=standard`, `NETEM="delay 0ms"` vor den ersten Befehl.
Der Bot liest jede Nachricht wie später das Spiel und endet mit 1, wenn etwas nicht passt: Fehler im Protokoll, fremde Vorräte,
mehr als 30 KB/s im Mittel oder 100 KB/s in einer Sekunde, Takt im 95. Perzentil ab 25 ms, keine Rückkehr nach Verbindungsabbruch.

**Gemessen am 2026-12-26** (Mac, Docker, je 30 min in echter Zeit, größte Karte „World“, vor der Admin-Seite):

| | acht Clients, gestörtes Netz (Europa) | acht KIs, ein Zuschauer (Wiking) |
|---|---|---|
| Datenmenge je Client | 1,9–2,6 KB/s im Mittel, Spitze 39,5 KB/s | 6,5 KB/s, Spitze 16,9 KB/s |
| Takt, 95. Perzentil der schlechtesten Minute | 20,2 ms | 17,3 ms |
| längste Lücke zwischen zwei Schnappschüssen | 1039 ms | 136 ms |

Die Lücken im gestörten Netz sind eine Folge von TCP: Geht ein Paket verloren, warten alle späteren darauf. Der Client (Etappe 4)
muss sie überbrücken.
