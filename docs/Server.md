# Der Spielserver

Verwaltet die Netzwerkspiele: Lobby mit Räumen, bis zu acht Spieler oder KIs je Raum. Der Server rechnet das Spiel, die
Clients schicken nur Befehle und bekommen nur, was ihr Spieler sieht. Entwurf und Begründungen:
[Netzwerkspiel – Design](superpowers/specs/2026-11-28-netzwerkspiel-design.md).
Wie alles zusammenhängt, mit Diagrammen: [Aufbau des Netzwerkspiels](Architektur-Netzwerk.md).

Mitspielen und zuschauen im Spiel: siehe „Online spielen und zuschauen“. Zum Testen ohne Fenster: `tools/netz-bot`.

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
Instanz laufen (im Swarm `replicas: 1`). Image für amd64 und arm64: Zeile oben im `Dockerfile`. Die Cloud ist noch nicht ausprobiert.

## Im Swarm

Stack-Datei: `aoe/aoe-stack.yml` im Swarm-Repo, läuft seit 2026-12-26: http://aoegame.lan oder http://10.0.0.43:8090.

- `aoe_server` auf `raspi4`: der Server, höchstens sechs Räume, drei Kerne, 2 GB.
- `aoe_demo` auf `raspi2`: startet vier KI-Spiele, jedes läuft einmal (`netz-bot … demo land:karte:anzahl:stufe[:minuten],…`, siehe
  `tools/netz-bot/Demo.cs`). Stufe 0 Defense, 1 Normal, 2 This is Sparta; gemischt mit Plus, je KI eine (`2+1`). Seit 2026-12-27:
  Sparta gegen Normal (Europa, Wiking), Normal gegen Defense (Ägypten, höchstens 3 h), Sparta, zweimal Normal und Defense
  (Kontinent, höchstens 4 h). Danach bleibt es aus. Eine neue Runde:
  `docker service update --force aoe_demo`, auch jede neue Version des Dienstes beginnt eine. Alle Spiele aus: `docker service scale aoe_demo=0`.

Eine neue Version: beide Images bauen (`docker buildx build --platform linux/arm64 --target server -t 10.0.0.56:5000/aoe-server:<version>
--load .`, ebenso `--target netz-bot` als `aoe-netz-bot`), mit `docker save … | ssh raspi2 docker load` hinüberbringen, dort
`docker push`, Version in der Stack-Datei ändern und `docker stack deploy --resolve-image never -c aoe-stack.yml aoe`. Das beendet
laufende Spiele.

## Eingang im Internet

Anmeldedienst, Traefik und Tunnel: [Aufbau](Architektur-Netzwerk.md). Dateien in `deploy/`: `cloud/` für die VM, `heim/` für den Swarm,
`tunnel/` das Image für beide Seiten, `test/` der ganze Weg auf einem Rechner:

```bash
docker build --target gate -t aoe/aoe-gate:dev . && docker build --target server -t aoe-server . \
  && docker build --target netz-bot -t aoe-netz-bot . && docker build -t aoe/aoe-tunnel:dev deploy/tunnel
deploy/test/pruefe.sh                    # Rechte von außen, Konten, 20 Spieler auf zwei Servern, Sperren, Neustarts
deploy/cloud/azure.sh vorschau NAME      # zeigt, was in Azure entstünde; „anlegen“ kostet etwa 12 € im Monat
```

**Im Einsatz seit 2026-12-27:** `aoegame.germanywestcentral.cloudapp.azure.com`, Azure-Gruppe `aoe-eingang`, auf der VM alles in
`/opt/aoe` (`docker compose`, Anmeldung per SSH als `aoe`, nur vom eigenen Anschluss). Zu Hause der Stack `aoe-eingang`. Keys und Konten
stehen auf der Admin-Seite (`http://aoegame.lan/#konten`). Schlüssel und Geheimnis liegen auf dem Mac in `~/.config/aoe-eingang`, nie im Repo. Ändert sich
die Adresse des eigenen Anschlusses, öffnet `azure.sh anlegen aoegame` SSH für die neue. Neue Version: Image `aoe/aoe-gate` per
`docker save | ssh … docker load` auf die VM, `VERSION` in `/opt/aoe/.env` ändern, `docker compose up -d`.

**Sicherung der Konten:** Der Dienst `aoe-eingang_sicherung` auf `raspi2` holt die Kontendatei einmal am Tag durch den Tunnel und legt
sie verschlüsselt in das Volume `aoe-eingang_sicherung`; die letzten 30 Tage bleiben. Öffnen kann sie nur `sicherung.key` in
`~/.config/aoe-eingang`: Ohne diese Datei sind die Sicherungen wertlos, sie gehört also auch an einen zweiten Ort.

```bash
deploy/sicherung/einspielen.sh               # welche Tage es gibt, und ob sie sich öffnen lassen
deploy/sicherung/einspielen.sh 2027-01-15    # Konten auf der VM durch diesen Stand ersetzen, mit Rückfrage
```

**Gemessen über das Internet** (20 Testspieler vom Mac über Azure zum Swarm, Dörfer ohne Ausbau, 1,2 min): Ping 22 ms, 1,6 KB/s je
Spieler, Rechenzeit P95 23 ms auf `raspi4` neben vier KI-Spielen, 6 ms auf `raspi2`; die VM braucht 470 von 944 MB. Nach einem
Neustart der VM ist alles nach etwa 25 s wieder da.

**Gemessen am 2026-12-27** (Mac, 20 Spieler in drei Spielen, durch TLS, Anmeldung und Tunnel): Rechenzeit im 95. Perzentil höchstens
5 ms, 1,8 KB/s je Spieler; Traefik, Tunnel und Anmeldedienst brauchen zusammen unter 200 MB.

## Aufbau

- `AgeOfEvolutions.Net`: Nachrichten, Schnappschüsse mit Deltas, Verbindung; ohne Abhängigkeit vom Spiel.
- `AgeOfEvolutions.Core/Online`: `WorldFeed`/`PlayerFeed` (was ein Spieler sehen darf), `CommandCodec`, `PrivateState`.
- `AgeOfEvolutions.Server`: `Lobby` (Räume, Rückkehr nach Verbindungsabbruch), `RunningGame` (je Spiel ein Faden, 20 Schritte/s,
  10 Schnappschüsse/s; die KIs denken versetzt, nicht alle im selben Schritt), `GameOverview`/`GameHistory` (Daten für den Admin).
- `AgeOfEvolutions.Server/web`: die Weboberfläche, siehe unten. Der Bau liegt in `wwwroot/` (nicht in Git).

**Zuschauen:** Ein Zuschauer sieht alles ohne Nebel. Bei Spielen mit Menschen darf das deshalb nur, wer selbst mitgespielt und
aufgegeben hat; bei reinen KI-Spielen jeder. Der Admin sieht auf `/admin` jedes Spiel. Er kann es auch beenden, dort mit „Beenden“ oder im Spiel im Pausenmenü (Esc) mit „Spiel für alle beenden“; einen Sieger gibt es dann nicht. Solange er zusieht, läuft es auch ohne Clients weiter.

## Online spielen und zuschauen

Hauptmenü → „Neues Spiel“ → „Online“: Bei jedem Spielstart steht dort der Server im Internet
(`ServerAddress.DEFAULT`); eine andere Adresse, z. B. `aoegame.lan` oder `localhost:8090`, gilt bis zum Beenden. Enter verbindet.
Land und Karte aus dem Hauptmenü sind für ein neues Spiel schon vorgewählt. Der Name bleibt in den Einstellungen. Das Admin-Passwort (`ADMIN_PASSWORD` des Servers) ist freiwillig und wird nie
gespeichert.

- **Neues Spiel anlegen:** Name des Spiels, Land, Karte, Startkapital und je Platz leer, offen für einen Mitspieler oder eine KI mit ihrer Stufe. Bevölkerungsgrenze,
  Jahreslänge und Tempos kommen aus den eigenen Einstellungen. Nur gegen KIs beginnt es sofort.
- **Mit anderen Menschen:** Mit offenen Plätzen geht es zuerst in den Warteraum. Die anderen finden das Spiel in der Lobby unter
  „Beitreten“ und melden sich dort bereit. Gestartet wird erst, wenn alle bereit sind und kein Platz mehr offen ist; der Gastgeber kann
  freie Plätze schließen oder einer KI geben. Danach steht die Spielzeit, bis alle Rechner geladen haben, dann zählt es für alle
  3-2-1. Wer nach 60 Sekunden noch lädt, wird von einer KI (Normal) vertreten, bis er da ist.
- **Teams:** Beim Anlegen und als Gastgeber im Warteraum schaltet „Teams“ zwischen „Menschen gegen KI“ (Vorgabe) und „jeder gegen
  jeden“ um. Ein Rechtsklick auf einen Platz (oder die Pfeiltasten links und rechts) gibt ihm ein anderes Team, 1 bis 4 oder keins;
  so gehen auch 2 gegen 2 oder ein Mensch mit KI-Partner. Ändert der Gastgeber das Team eines Mitspielers, muss der neu zustimmen.
  Verbündete sehen von Anfang an dasselbe, greifen einander nicht an und gewinnen zusammen. Wer ausscheidet, sieht seinem Team
  weiter zu; verloren ist erst, wenn alle im Team besiegt sind.
- **Dem Team helfen:** `Enter` schreibt eine Nachricht, die nur das Team liest. `Tab` öffnet die Tafel „Rohstoffe schicken“: Ein
  Klick schickt 100, mit Umschalt 500. Mönche heilen auch Einheiten der Verbündeten, Dorfbewohner reparieren deren Gebäude und
  Belagerungsgeräte; es bezahlt, wer repariert.
- **Verbindung verloren:** Alle sehen oben, wer fehlt. Nach 1 Minute spielt eine KI (Normal) für ihn weiter, bis er zurück ist. Das Spiel
  verbindet sich fünf Minuten lang von selbst neu. Nach einem Absturz genügt es, sich am selben Rechner wieder anzumelden: Der
  Rückkehr-Schlüssel steht in den Einstellungen. Wer „Aufgeben und verlassen“ wählt oder das Fenster schließt, kommt nicht zurück.
  Ein stilles Ende (WLAN weg, Rechner schläft) merken beide Seiten nach höchstens etwa 15 Sekunden.
- **Im Spiel:** wie allein, aber ohne Speichern und ohne Pause. „Aufgeben und verlassen“ (Esc) beendet es; hat jeder Mensch mit seinem
  ganzen Team verloren, endet das Spiel auf dem Server, die KIs spielen nicht unter sich weiter.
- **Zuschauen:** bei jedem Spiel ohne Menschen, mit dem Admin-Passwort bei allen. Ohne Nebel, ohne eigene Farbe. Der Admin kann das Spiel
  im Menü (Esc) für alle beenden.
  Links unten stehen alle Spieler: Ein Klick oder die Tasten 1 bis 8 fliegen zur Stadt und zeigen oben deren Vorräte. Ein Klick auf eine
  Einheit oder ein Gebäude sagt, was es ist und wem es gehört.

Spiel und Server müssen dieselbe Protokollversion haben (`Protocol.VERSION`). Das Bild läuft dem Server etwas nach, damit Bewegungen
glatt bleiben: beim Zuschauen 0,6 Sekunden, beim Spielen nur so viel, wie die
Verbindung schwankt (`PlaybackClock`, höchstens 0,3).

`AOE_ADMIN_PASSWORD=… AgeOfEvolutions --zuschauen localhost:8090` meldet sich gleich an.

Aufbau: `OnlineClient` (Verbindung), `MirrorWorld` (die Welt nach den Schnappschüssen; man selbst ist darin immer Spieler 0),
`RTSGameplayScreen.Issue` (jeder Befehl: allein sofort, online an den Server).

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
