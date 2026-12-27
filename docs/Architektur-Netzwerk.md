# Aufbau des Netzwerkspiels

Wie Spiel, Spielserver, Anmeldedienst und Swarm zusammenhängen, mit Diagrammen. Bedienung und Einstellungen stehen in
[Server.md](Server.md), Begründungen im [Entwurf](superpowers/specs/2026-11-28-netzwerkspiel-design.md).

Stand 2026-12-27. Im Überblick läuft alles, was **grün** ist. Der Eingang: `aoegame.germanywestcentral.cloudapp.azure.com`.

| Teil | Stand |
|---|---|
| Spielserver, Lobby, Warteraum, Rückkehr nach Abbruch | läuft auf dem Swarm |
| Konten, Einmal-Keys, Anmeldescheine, gemeinsame Lobby | läuft in Azure |
| Anmeldung und gemeinsame Lobby im Spiel | gebaut, Mitspieler brauchen die neue Spielversion |
| Admin-Seite für Keys und Konten | läuft, Teil der Admin-Seite auf `aoegame.lan`, dieselbe Anmeldung |
| Traefik, Tunnel, zwei Spielserver dahinter | läuft, mit 20 Testspielern über das Internet geprüft |
| VM in Azure, Tunnel und zweiter Spielserver auf `raspi2` | läuft seit 2026-12-27 |
| Anmelden mit Google und Microsoft | geplant |

## 1. Überblick

Gerechnet wird immer zu Hause. In der Cloud steht nur der Eingang: Er prüft, wer herein darf, und reicht weiter.

```mermaid
flowchart LR
    subgraph internet["Internet"]
        spieler["Spiel eines Mitspielers"]
    end
    subgraph azure["Azure, Frankfurt: kleine VM"]
        traefikC["Traefik<br/>TLS, Zertifikat, Bremse"]
        gate["Anmeldedienst<br/>AgeOfEvolutions.Gate"]
        datei[("konten.json")]
        wgC["WireGuard"]
    end
    subgraph heim["Zuhause"]
        subgraph swarm["Docker Swarm"]
            subgraph tunnel["Dienst tunnel auf raspi2"]
                wgH["WireGuard"]
                traefikH["Traefik"]
            end
            s1["Spielserver 1<br/>raspi4"]
            s2["Spielserver 2<br/>raspi2"]
            demo["KI-Spiele zum Zuschauen<br/>aoe_demo auf raspi2"]
        end
        lan["Spiel im Heimnetz"]
        browser["Status- und Admin-Seite<br/>mit Keys und Konten"]
    end

    spieler -->|"https, wss: Port 443"| traefikC
    traefikC -->|"anmelden, Lobby"| gate
    traefikC -.->|"darf der rein?"| gate
    gate --- datei
    traefikC --> wgC
    gate -->|"Spiele abfragen, Konto trennen"| wgC
    wgH ==>|"baut den Tunnel nach außen auf"| wgC
    wgH --> traefikH
    traefikH -->|"/s1, Tunnel-Port"| s1
    traefikH -->|"/s2, Tunnel-Port"| s2
    lan -->|"ws: Port 8090"| s1
    browser -->|"Port 8090"| s1
    demo --> s1
    s1 -->|"Keys und Konten,<br/>durch den Tunnel"| traefikH

    classDef laeuft fill:#2e7d32,color:#fff,stroke:#1b5e20
    class s1,s2,demo,lan,browser,gate,datei,traefikC,wgC,wgH,traefikH,spieler laeuft
```

Am Router ist kein Port offen: Der Swarm baut den Tunnel nach außen auf. Mitspieler sehen nur die Adresse der VM, nie die von
zu Hause.

Im Swarm stecken WireGuard und Traefik in einem Container, weil sich dort zwei Container kein Netz teilen können. In der Cloud teilen
sich Tunnel, Traefik und Anmeldedienst eines. Fällt eine Seite aus oder startet neu, finden sie sich in höchstens einer halben
Minute wieder; das Spiel verbindet sich so lange von selbst neu.

## 2. Projekte

```mermaid
flowchart BT
    core["AoE.Core<br/>Spielregeln, KI"]
    net["AgeOfEvolutions.Net<br/>Nachrichten, Verbindung"]
    game["AgeOfEvolutions.Core<br/>Simulation, Bildschirme, Online"]
    server["AgeOfEvolutions.Server<br/>Lobby, laufende Spiele, Web"]
    gate["AgeOfEvolutions.Gate<br/>Konten, Keys, gemeinsame Lobby"]
    gl["DesktopGL<br/>Mac, Linux"]
    dx["WindowsDX<br/>Windows"]
    bot["tools/netz-bot<br/>Testspieler, KI-Spiele"]

    game --> core
    game --> net
    server --> game
    server --> net
    gate --> net
    gl --> game
    dx --> game
    bot --> game
```

Der Server rechnet mit derselben Simulation wie das Spiel allein. Der Anmeldedienst kennt vom Spiel nur die Nachrichten und
bleibt dadurch klein.

## 3. Konto erstellen und anmelden

Ein Konto bekommt nur, wer einen Key hat. Danach braucht es ihn nicht mehr. Das Spiel fragt zuerst nach der E-Mail-Adresse und
zeigt dann eine Frage je Seite: bei einem bekannten Konto das Passwort, sonst Key, neues Passwort und Anzeigename.

```mermaid
sequenceDiagram
    actor A as Admin
    actor S as Spieler
    participant G as Spiel
    participant D as Anmeldedienst

    A->>D: Key für „Joe“ anlegen
    D-->>A: K7QF-…, nur jetzt im Klartext
    A->>S: schickt den Key
    S->>G: E-Mail-Adresse
    G->>D: POST /api/check
    D-->>G: noch kein Konto
    S->>G: Key
    G->>D: POST /api/check, mit Key
    D-->>G: Key gilt
    S->>G: Passwort, Anzeigename
    G->>D: POST /api/register
    D->>D: Key gültig? Adresse und Name frei? Passwort lang genug?
    D->>D: Prüfsummen speichern, Key verbraucht
    D-->>G: Anmeldeschein
    Note over G: merkt sich den Schein, nie das Passwort
    S->>G: an einem anderen Rechner: E-Mail-Adresse
    G->>D: POST /api/check
    D-->>G: Konto bekannt
    S->>G: Passwort
    G->>D: POST /api/login
    D-->>G: neuer Anmeldeschein
```

```mermaid
stateDiagram-v2
    state "Key offen" as offen
    state "Key verbraucht" as verbraucht
    state "Key ungültig" as ungueltig
    state "Konto aktiv" as aktiv
    state "Konto gebremst" as gebremst
    state "Konto gesperrt" as gesperrt

    [*] --> offen: Admin legt an
    offen --> verbraucht: Konto erstellt
    offen --> ungueltig: 14 Tage vorbei oder zurückgezogen
    verbraucht --> aktiv
    aktiv --> gebremst: 5 falsche Passwörter
    gebremst --> aktiv: 1 Minute Pause
    aktiv --> gesperrt: Admin sperrt
    gesperrt --> aktiv: Admin gibt frei
    aktiv --> [*]: Admin löscht, Name und Adresse sind wieder frei
```

| | |
|---|---|
| Key | 16 Zeichen ohne 0, O, 1 und I; einmal, 14 Tage |
| Passwort | mindestens 10 Zeichen; PBKDF2-SHA256, 600 000 Runden, eigenes Salz |
| Anmeldeschein | 32 zufällige Bytes, 30 Tage; gespeichert ist nur SHA-256 davon |
| Verfällt bei | Abmelden, Sperre, neuem Passwort |
| E-Mail-Adresse | Damit meldet man sich an. Groß und klein zählen gleich. Es geht keine Nachricht dorthin, geprüft wird nur die Form |
| Anzeigename | sehen die anderen Spieler, 3 bis 24 Buchstaben oder Ziffern, einmalig |
| Falsches Passwort, gesperrt | dieselbe Antwort |
| „Gibt es zu dieser Adresse ein Konto?“ | beantwortet `/api/check` jedem, damit das Spiel richtig weiterfragt; höchstens 20 Anfragen je Minute und Anschluss |

## 4. Der Weg ins Spiel

Traefik fragt vor **jeder** Verbindung zu einem Spielserver den Anmeldedienst. Erst dessen Antwort bringt den Namen und das
Geheimnis mit, ohne die der Spielserver niemanden hereinlässt.

```mermaid
sequenceDiagram
    participant G as Spiel
    participant T as Traefik in Azure
    participant D as Anmeldedienst
    participant S as Spielserver, Tunnel-Port

    G->>T: GET /api/lobby mit Schein
    T->>D: weiterreichen
    D->>S: GET /gate/lobby an jeden Server
    S-->>D: Spiele, freie Räume, Auslastung
    D-->>G: eine Liste, dazu der Server mit der meisten Luft

    G->>T: wss …/s1/ws mit Schein
    T->>D: GET /internal/auth
    alt Schein gilt
        D-->>T: 200, X-Aoe-User und X-Aoe-Secret
        T->>S: /ws mit beiden Kopfzeilen, durch den Tunnel
        S->>S: Geheimnis richtig? Name vom Konto übernehmen
        S-->>G: Welcome
    else ungültig, abgelaufen oder gesperrt
        D-->>T: 401
        T-->>G: 401, nichts erreicht den Swarm
    end
```

Die gemeinsame Liste fragt höchstens alle 1,5 Sekunden nach, für alle zusammen, und nur, wenn jemand in der Lobby steht. Fällt ein
Raspi aus, bleiben die Spiele des anderen sichtbar.

**Wohin kommt ein neues Spiel?** Auf den Server, bei dem das Knappere von beidem am wenigsten belegt ist: Rechenzeit oder Räume.

```mermaid
flowchart LR
    neu["Neues Spiel"] --> voll{"Raum frei?"}
    voll -->|"nein"| raus["Server fällt weg"]
    voll -->|"ja"| wert["Belegung = der größere Wert aus<br/>Rechenzeit und belegten Räumen"]
    wert --> best["kleinste Belegung gewinnt"]
```

## 5. Vom Warteraum zum Anpfiff

```mermaid
sequenceDiagram
    participant H as Gastgeber
    participant L as Lobby des Spielservers
    participant M as Mitspieler
    participant R as RunningGame

    H->>L: CreateRoom
    M->>L: JoinRoom
    M->>L: Ready
    H->>L: StartGame
    alt jemand ist nicht bereit oder ein Platz ist offen
        L-->>H: Notice mit dem Grund
    else alle bereit
        L->>R: Spiel aufbauen, die Zeit steht
        R-->>H: GameStart mit Karte
        R-->>M: GameStart mit Karte
        H->>R: Loaded
        R-->>H: Kickoff: es fehlt noch M
        M->>R: Loaded
        R-->>H: Kickoff 3, 2, 1
        R-->>M: Kickoff 3, 2, 1
        Note over H,M: die Spielzeit läuft für alle zugleich los
    end
```

Wer nach 60 Sekunden noch lädt, wird von einer KI vertreten, bis er da ist.

## 6. Das laufende Spiel

Der Server entscheidet alles. Das Spiel schickt nur Befehle und zeigt, was sein Volk sehen darf.

```mermaid
flowchart LR
    subgraph client["Spiel"]
        eingabe["Maus, Tastatur"] --> issue["RTSGameplayScreen.Issue"]
        issue --> oc["OnlineClient"]
        oc --> uhr["PlaybackClock<br/>gleicht Schwankungen aus"]
        uhr --> spiegel["MirrorWorld<br/>man selbst ist Spieler 0"]
        spiegel --> bild["Bild und Ton"]
    end
    subgraph server["Spielserver: je Spiel ein eigener Faden"]
        eingang["Eingang<br/>höchstens 50 Befehle/s"] --> sim["GameSimulation<br/>20 Schritte/s"]
        ki["KIs, denken versetzt"] --> sim
        sim --> welt["WorldFeed<br/>10 Schnappschüsse/s"]
        welt --> sicht["PlayerFeed je Spieler<br/>nur, was er sieht"]
    end
    oc -->|"Befehle"| eingang
    sicht -->|"Schnappschuss, nur Änderungen"| oc
```

| Was andere über mich erfahren | |
|---|---|
| Name, Verbindung, besiegt oder nicht | immer |
| Zeitalter, Stufen der Soldaten, Pfeile | immer, sonst sähen Gebäude und Soldaten falsch aus |
| Einheiten und Gebäude | nur, was sie gerade sehen |
| Vorräte, Bevölkerung, übrige Forschungen | nie |

Ein Schritt darf höchstens 50 ms dauern. Je Client fallen im Mittel 2 bis 6,5 KB/s an.

## 7. Verbindung verloren

```mermaid
stateDiagram-v2
    state "spielt" as spielt
    state "fehlt, Volk steht still" as fehlt
    state "KI vertritt" as ki
    state "draußen" as raus

    [*] --> spielt
    spielt --> fehlt: Verbindung weg, bemerkt nach höchstens etwa 15 s
    fehlt --> spielt: wieder da
    fehlt --> ki: nach 1 Minute
    ki --> spielt: wieder da
    spielt --> raus: aufgeben oder Fenster schließen
```

Das Spiel verbindet sich 5 Minuten lang alle 2 Sekunden neu. Auf seinen Platz kommt man mit dem **Rückkehr-Schlüssel**. Über den
Eingang gilt er nur zusammen mit demselben Konto, ein fremder Schlüssel nützt also nichts.

## 8. Ein Konto sperren

```mermaid
sequenceDiagram
    actor A as Admin
    participant D as Anmeldedienst
    participant S1 as Spielserver 1
    participant S2 as Spielserver 2
    participant G as Spiel des Gesperrten

    A->>D: Konto sperren
    D->>D: alle Scheine löschen
    par an alle Server
        D->>S1: POST /gate/kick
    and
        D->>S2: POST /gate/kick
    end
    S1-->>G: „Dein Konto ist gesperrt“, getrennt
    G->>D: neuer Versuch mit altem Schein
    D-->>G: 401
```

## 9. Ports und was dort erreichbar ist

| Dienst | Port | Wer kommt hin | Was es dort gibt |
|---|---|---|---|
| Traefik in Azure | 443 | alle | Anmelden, Lobby, mit Schein `/s1` und `/s2` |
| Anmeldedienst, öffentlich | 8080 | nur Traefik | `/api/register`, `/api/login`, `/api/logout`, `/api/lobby` |
| Anmeldedienst, innen | 8081 | nur Traefik | `/internal/auth`; die Antwort enthält das Geheimnis |
| Anmeldedienst, Admin | 8082 | nur Spielserver, durch den Tunnel, mit Geheimnis | Keys und Konten verwalten; Seite und Anmeldung dazu hat der Spielserver |
| Tunnel | 51820 (UDP) | nur, wer den Schlüssel hat | WireGuard; antwortet Fremden nicht |
| Spielserver, Heimnetz | 8090 | Heimnetz | `/ws`, Status- und Admin-Seite; ohne Anmeldung |
| Spielserver, Tunnel | `GATE_PORT` | nur der Tunnel, nur mit Geheimnis | `/ws`, `/api/status`, `/gate/lobby`, `/gate/kick` |

```mermaid
flowchart TB
    v["Verbindung aus dem Internet"] --> a{"TLS und Bremse<br/>Traefik"}
    a --> b{"Schein gültig?<br/>Anmeldedienst"}
    b -->|"nein"| x["401"]
    b -->|"ja"| c{"Geheimnis richtig?<br/>Tunnel-Port"}
    c -->|"nein"| x
    c -->|"ja"| d{"Nachrichten lesbar,<br/>nicht zu viele, nicht zu groß?"}
    d -->|"nein"| y["getrennt"]
    d -->|"ja"| e["Befehl gehört dem eigenen Volk<br/>und ist nach den Regeln erlaubt"]
```

Unverschlüsselt schickt das Spiel Passwort und Schein nur im eigenen Netz.

## 10. Einstellungen

| Anmeldedienst | Vorgabe | |
|---|---|---|
| `GATE_SECRET` oder `GATE_SECRET_FILE` | – | mindestens 32 Zeichen, sonst startet er nicht; derselbe Wert wie am Spielserver |
| `GAME_SERVERS` | leer | `s1=http://adresse:port,s2=http://…`; der Name steht in der öffentlichen Adresse |
| `GOOGLE_CLIENT_ID`, `MICROSOFT_CLIENT_ID` | leer | Kennung des Spiels beim Anbieter; leer: Der Knopf fehlt im Spiel |
| `GOOGLE_CLIENT_SECRET` oder `GOOGLE_CLIENT_SECRET_FILE` | leer | gehört zur Kennung bei Google (Typ „Desktop-App“) |
| `DATA_FILE` | `/data/konten.json` | gehört auf eine dauerhafte Platte und in die Sicherung |
| `HTTP_PORT`, `INTERNAL_PORT`, `ADMIN_PORT` | 8080, 8081, 8082 | |

| Spielserver, zusätzlich zu [Server.md](Server.md) | Vorgabe | |
|---|---|---|
| `GATE_PORT` | 0 = aus | Port nur für den Tunnel |
| `GATE_SECRET` oder `GATE_SECRET_FILE` | – | Pflicht, sobald `GATE_PORT` gesetzt ist |
| `ACCOUNTS_URL` | leer = ohne | Admin-Port des Anmeldedienstes, im Swarm `http://tunnel:8082`; damit zeigt die Admin-Seite „Keys und Konten“ |

## 11. Eine neue Version aufspielen

```mermaid
flowchart LR
    code["Branch"] --> test["dotnet test"]
    test --> bau["docker buildx<br/>linux/arm64"]
    bau --> reg["Registry<br/>10.0.0.56:5000"]
    reg --> frei{"spielt gerade<br/>ein Mensch?"}
    frei -->|"ja"| warten["warten"] --> frei
    frei -->|"nein"| stack["aoe-stack.yml<br/>docker stack deploy"]
    stack --> pruef["Räume, Schrittzeit,<br/>Protokoll prüfen"]
```

Laufende Spiele liegen nur im Arbeitsspeicher und enden dabei. Konten bleiben erhalten.

## 12. Anmelden mit Google oder Microsoft

```mermaid
sequenceDiagram
    actor S as Spieler
    participant G as Spiel
    participant B as Browser
    participant D as Anmeldedienst
    participant P as Google oder Microsoft

    G->>D: GET /api/ways
    D-->>G: Kennungen des Spiels, danach gibt es die Knöpfe
    S->>G: „Mit … anmelden“
    G->>G: öffnet eine Tür nur auf diesem Rechner
    G->>B: öffnet die Seite des Anbieters
    S->>P: Konto wählen, Passwort nur dort
    P-->>B: Code
    B-->>G: Code, über 127.0.0.1
    G->>D: POST /api/external: Code und Gegenprobe (PKCE)
    D->>P: tauscht den Code ein
    P-->>D: Kennung und E-Mail-Adresse
    alt Konto ist verknüpft
        D-->>G: Anmeldeschein
    else zum ersten Mal
        D-->>G: Merkzettel, 15 Minuten gültig
        S->>G: Key und Name, nur der Name oder das Passwort
        G->>D: POST /api/register oder /api/login, mit Merkzettel
        D-->>G: Anmeldeschein
    end
    Note over G,D: ab hier alles wie in Abschnitt 4
```

| Beim ersten Mal | nötig |
|---|---|
| Google, Einladung lautet auf dieselbe Adresse | nur ein Anzeigename; Google hat die Adresse geprüft |
| Google ohne solche Einladung, Microsoft immer | Key und Anzeigename; auf die Adresse von Microsoft ist laut Microsoft kein Verlass |
| Zu der Adresse gibt es schon ein Konto mit Passwort | einmal das Passwort, danach ist beides verknüpft |

Wiedererkannt wird man an der Kennung des Anbieters, nicht an der Adresse. Gespeichert sind Anbieter, Kennung und Adresse. Das
Google-Geheimnis kennt nur der Anmeldedienst; bei Microsoft gibt es keines. Der Anmeldedienst braucht dafür Zugang ins Internet.
