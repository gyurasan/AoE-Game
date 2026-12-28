# Was in Azure steht

In Azure läuft nur der **Eingang** zum Netzwerkspiel: eine kleine VM, die Anmeldungen prüft und Verbindungen nach Hause
weiterreicht. Gerechnet wird auf dem eigenen Swarm. Wie Spiel, Server und Anmeldung zusammenspielen, steht in
[Architektur-Netzwerk.md](Architektur-Netzwerk.md), die Bedienung in [Server.md](Server.md).

Stand 2026-12-28. Ressourcen, Firewall und Zertifikat sind in Azure nachgesehen; was auf der VM läuft, stammt aus den Dateien
in `deploy/cloud/`.

| | |
|---|---|
| Adresse | `aoegame.germanywestcentral.cloudapp.azure.com` |
| Region | Germany West Central (Frankfurt) |
| Ressourcengruppe | `aoe-eingang`, darin liegt alles |
| Abrechnung | nach Verbrauch, kein Ausgabenlimit |

## 1. Die Ressourcen

```mermaid
flowchart LR
    netz["Internet"] --> ip
    subgraph rg["Ressourcengruppe aoe-eingang"]
        ip["aoe-ip<br/>feste IPv4, DNS-Name"]
        subgraph vnet["aoe-netz 10.78.0.0/24, Subnetz eingang"]
            nsg["aoe-nsg<br/>Firewall"]
            nic["aoe-nic<br/>Netzwerkkarte"]
        end
        vm["aoe-eingang<br/>VM, Ubuntu 24.04"]
        disk[("aoe-disk<br/>32 GB")]
        ip --> nsg --> nic --> vm --- disk
    end
```

| Ressource | Einstellung | CHF im Monat |
|---|---|---|
| `aoe-eingang` (VM) | `Standard_B2pts_v2`: 2 ARM-Kerne, 1 GB RAM | 5.84 |
| `aoe-ip` | Standard, statisch, IPv4 | 3.07 |
| `aoe-disk` | Standard-SSD (LRS), 32 GB | 2.01 |
| `aoe-netz`, `aoe-nsg`, `aoe-nic` | | 0 |
| **Total** | Listenpreise ohne MwSt., dazu ein paar Rappen für Diskzugriffe | **ca. 10.90** |

## 2. Firewall

Von außen offen ist nur, was hier steht. Alles andere weist Azure ab.

| Regel | Port | Von wo | Wofür |
|---|---|---|---|
| `web` | 443 TCP | überall | Spiel und Anmeldung (https, wss); auch das Zertifikat wird darüber geprüft |
| `zertifikat` | 80 TCP | überall | leitet nur auf 443 um |
| `tunnel` | 51820 UDP | überall | WireGuard; antwortet nur, wer den Schlüssel hat |
| `ssh-nur-von-zuhause` | 22 TCP | nur der eigene Anschluss | Wartung als `aoe`, nur mit SSH-Schlüssel |

## 3. Was auf der VM läuft

Drei Container aus `/opt/aoe/docker-compose.yml`. Sie teilen sich das Netz des Containers `tunnel`.

```mermaid
flowchart LR
    spieler["Spiel eines<br/>Mitspielers"]
    subgraph vm["VM in Azure"]
        traefik["traefik<br/>TLS, Bremse, Verteilung"]
        gate["gate<br/>Konten, Keys, Lobby"]
        wg["tunnel<br/>WireGuard 10.77.0.1"]
        konten[("Volume konten")]
        acme[("Volume acme<br/>Zertifikat")]
    end
    subgraph heim["Zuhause: Docker Swarm"]
        wgh["tunnel auf raspi2<br/>WireGuard 10.77.0.2"]
        s1["Spielserver 1<br/>raspi4"]
        s2["Spielserver 2<br/>raspi2"]
        sich[("Sicherung<br/>30 Tage, verschlüsselt")]
    end

    spieler -->|"443"| traefik
    traefik -->|"Anmelden, Lobby"| gate
    traefik -.->|"Schein gültig?"| gate
    traefik -->|"s1 und s2"| wg
    gate --- konten
    traefik --- acme
    wgh ==>|"baut den Tunnel auf, UDP 51820"| wg
    wgh --> s1
    wgh --> s2
    sich -->|"holt täglich die Konten"| wgh
```

| Container | Aufgabe | Rechte |
|---|---|---|
| `tunnel` | WireGuard zum Swarm; veröffentlicht die Ports 80, 443 und 51820 | darf das Netz einstellen |
| `traefik` | Zertifikat von Let's Encrypt, höchstens 20 Anmeldungen je Minute und Anschluss, sonst 404 | Dateisystem nur lesbar |
| `gate` | Anmeldedienst, auch für Google und Microsoft | Dateisystem nur lesbar, keine Sonderrechte |

Zu Hause ist kein Port offen: Der Swarm baut den Tunnel nach außen auf.

## 4. Wie es eingerichtet wurde

```mermaid
flowchart LR
    sh["azure.sh anlegen aoegame"] --> arm["azure.json<br/>ARM-Vorlage"]
    arm --> res["Gruppe, Netz, Firewall,<br/>IP, VM, Disk"]
    res --> ci["erster Start: cloud-init<br/>Docker, Swap, Updates"]
    ci --> hand["von Hand nach /opt/aoe:<br/>Compose, .env, geheim"]
    hand --> up["docker compose up -d"]
```

Beim ersten Start richtet cloud-init ein:

- Docker mit Compose
- 1 GB Swap, weil die VM nur 1 GB RAM hat
- automatische Sicherheitsupdates, bei Bedarf mit Neustart um 05:00
- Zeitzone Zürich und den Ordner `/opt/aoe`

In `/opt/aoe` liegen:

| Datei | Inhalt |
|---|---|
| `docker-compose.yml`, `eingang.yml` | wie in `deploy/cloud/` |
| `.env` | Hostname, Version, öffentliche Kennungen; Vorlage `deploy/cloud/.env.example` |
| `geheim/` | `tunnel_key`, `gate_secret`, `google_secret`; nie im Repo, Originale in `~/.config/aoe-eingang` auf dem Mac |

## 5. Betrieb

| Aufgabe | So geht es |
|---|---|
| Vorschau, ändert nichts | `deploy/cloud/azure.sh vorschau aoegame` |
| Neue Internet-Adresse zu Hause, SSH geht nicht mehr | `deploy/cloud/azure.sh anlegen aoegame` |
| Neue Version des Anmeldedienstes | Image auf die VM laden, `VERSION` in `.env` ändern, `docker compose up -d`; genauer in [Server.md](Server.md) |
| Konten wiederherstellen | `deploy/sicherung/einspielen.sh`, dann mit Datum |

**Gut zu wissen**

- Dauerhaft sind auf der VM nur die Konten und das Zertifikat. Das Zertifikat holt sich Traefik neu, die Konten nicht.
- Die Gruppe `aoe-eingang` zu löschen, entfernt alles samt Konten. Dann bleibt nur die Sicherung auf `raspi2`, und die öffnet
  nur `sicherung.key` vom Mac.
- In Azure selbst gibt es keine Sicherung und keine Löschsperre.
- Fällt die VM aus, kommt niemand über das Internet herein. Im Heimnetz geht das Spiel über `aoegame.lan` weiter.
