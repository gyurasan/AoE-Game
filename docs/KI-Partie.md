# Claude gegen die Spiel-KI spielen lassen

Claude spielt Seite 0 (blau) über die HTTP-Schnittstelle des Spiels, die Spiel-KI ist der Gegner. Die
Partie läuft im normalen Fenster, du kannst zuschauen. Am Ende steht eine Bugliste.

## Was du tust

1. **Einstellungen im Spiel wählen** - Schwierigkeit, Startkapital, Jahreslänge, Bevölkerungsgrenze.
   Die Partie übernimmt, was zuletzt im Menü stand.
2. **Claude den Auftrag geben**, zum Beispiel:

   > Spiele eine Partie gegen die Spiel-KI nach docs/KI-Partie.md, sichtbar auf dem Bildschirm, Tempo 8.
   > Achte auf Fehler und schreibe eine Bugliste nach errors/. Nichts korrigieren.

   Nützliche Zusätze: „auf der Wiking-Karte“, „achte besonders auf Schiffe“, „spiel bis zur Imperialzeit,
   auch wenn du früher gewinnen kannst“, „miss die Leistung im Herbst“.
3. **Zuschauen.** Was dir auffällt, einfach schreiben - Claude liest mit und steuert während der Partie um.

### Was dabei zu beachten ist

- **Das Fenster vorn lassen, wenn es um Bilder/s geht.** Ohne Fokus bremst das Spiel auf rund 27 Bilder/s,
  und Fotos macht Claude nur vom Fenster im Vordergrund. Für den Spielablauf ist es egal.
- **Nicht ins Spiel klicken**, außer du willst eingreifen: Deine Befehle gelten genauso. Karte ziehen und
  zoomen ist harmlos, die Kamera springt aber nach ein paar Sekunden zurück (`"kamera": false` schaltet das ab).
- **Nicht pausieren oder ins Menü gehen** - solange nimmt das Spiel keine Befehle an (Antwort 503).
- **Tempo 1 bis 10** ändert am Ablauf nichts, gerechnet wird in denselben Schritten. Nur reagiert der Spieler
  bei 8 achtmal seltener je Spielsekunde; für genaues Hinsehen im Gefecht 2 oder 3.
- **Rider kann weiterlaufen.** Gespielt wird eine Kopie des Debug-Builds - Änderungen am Code sieht die
  Partie erst nach einem neuen Build und Neustart.
- **Deine Spielstände bleiben unberührt**, die Partie hat einen eigenen Ordner.
- **Dauer:** eine Partie braucht 30 bis 50 Spielminuten, bei Tempo 8 also rund 4 bis 7 Minuten reine Laufzeit.
- Schließt du das Spiel, hört der Spieler von selbst auf.

## Ohne Claude

Die Skripte spielen auch allein, im Plan ist je Zeitalter hinterlegt, was zu tun ist:

```bash
pwsh tools/partie/start.ps1 -Bauen -Spieler
```

Weitere Schalter: `-Land wiking`, `-Karte kontinent`, `-Port 8092`, `-Maximiert`. Ohne `-Spieler` startet nur
das Spiel. Voraussetzung: Windows, PowerShell 7 und Python (`py`).

## Auf dem Mac

Für den Mac gibt es eigene Helfer in `tools/partie/mac/`. Der Skript-Spieler ist derselbe, `spieler_mac.py` ersetzt
nur die Windows-Abfrage, ob das Fenster vorn liegt. Claude nutzt dafür den Skill `play-aoe`
(`.claude/skills/play-aoe/SKILL.md`). Von Hand:

```bash
tools/partie/mac/start_mac.sh --bauen --land aegypten --tempo 4 --spieler   # läuft, bis das Spiel endet
tools/partie/mac/blick.sh 60 p1        # in einem zweiten Terminal: warten, Foto, neue Protokollzeilen
python3 tools/partie/plane.py '{"tempo": 3}'
```

`start_mac.sh` kennt `--land`, `--karte`, `--gegner`, `--tempo`, `--port`, `--bauen`, `--spieler` und `--nur-vorbereiten`.
Es legt die vorige Partie nach `lauf/alt-…`, kopiert den Debug-Build nach `lauf/spiel/`, startet mit eigenem
Spielstand-Ordner, wartet auf die Schnittstelle und hält den Bildschirm wach. `foto.sh <name>` fotografiert nur
das Spielfenster nach `lauf/fotos/` (Fensternummer über `fenster.swift`, beim ersten Mal übersetzt).

- **Der Bildschirm muss an und entsperrt sein.** Schläft er beim Start, lädt das Spiel, zeichnet aber nie ein
  Bild. Ist er gesperrt, gibt es keine Fotos („could not create image from window“).
- Mit `--laden <Datei>` statt `--rts` beginnt die Partie mit einem Spielstand (dann das Spiel von Hand starten:
  `cd tools/partie/lauf/spiel && AOE_SPEICHER_ORDNER=../spielstaende ./AgeOfEvolutions --laden <Datei> --api 8091`).

## Für Claude: Ablauf

1. **Vorher prüfen:** Build und Tests grün? Läuft schon ein Spiel (`Get-Process AgeOfEvolutions`)? Fremde Fenster
   nicht schließen. Die Partie braucht wenig Grafikspeicher und stört ComfyUI oder Ollama nicht.
2. **Starten:** `tools/partie/start.ps1 -Spieler` als Hintergrundaufgabe. Das Skript kopiert den neuesten
   Debug-Build, startet das Spiel, wartet auf die Schnittstelle, hält den Monitor wach und spielt bis zum Ende.
3. **Beobachten:** `tools/partie/blick.ps1 -Warte 45 -Foto p1` wartet, fotografiert und zeigt, was neu im
   Protokoll steht. Fotos wirklich ansehen - Grafikfehler stehen in keinem Protokoll.
4. **Umsteuern:** `py tools/partie/plane.py '{"tempo": 3, "angriff": true}'` (aus Bash).
5. **Gegner ansehen:** `py tools/partie/gegner.py`. Nur zum Prüfen der KI, nicht um besser zu spielen.
6. **Auswerten:** Jede Auffälligkeit im Code nachschlagen, bevor sie auf die Liste kommt, und belegen: Zeitpunkt,
   Ort, Zahl, Codestelle. Vermutungen als solche kennzeichnen.
7. **Aufräumen:** nur das selbst gestartete Spiel schließen (Prozessnummer in `lauf/pid.txt`).

### Die Dateien in `tools/partie`

| Datei | Zweck |
|---|---|
| `start.ps1` | Spiel starten, auf Wunsch mit Spieler |
| `spieler.py`, `lauf.py` | Der Spieler und seine Schleife; `spieler.py` wird bei Änderung im laufenden Spiel neu geladen |
| `flotte.py` | Hafen, Schiffe, Siedlungen auf Nachbarinseln und Landung beim Gegner (nur Wikinger-Karte); Änderungen erst in der nächsten Partie |
| `flotte_pruefen.py` | Prüft `flotte.py` ohne Spiel: `python3 tools/partie/flotte_pruefen.py` |
| `plan-vorlage.json` | Die Strategie, beim Start nach `lauf/plan.json` kopiert |
| `plane.py` | Ändert den Plan der laufenden Partie |
| `gegner.py`, `blick.ps1`, `bild.ps1` | Gegner ansehen, Protokolle lesen, Fenster fotografieren |
| `mac/` | Dasselbe auf dem Mac: `start_mac.sh`, `spieler_mac.py`, `blick.sh`, `foto.sh`, `fenster.swift` |
| `lauf/` | Alles zur laufenden Partie, nicht in Git; die vorige liegt in `lauf/alt-…` |

In `lauf/` entstehen `verlauf.log` (Stand alle 30 Spielsekunden, Bauten, Verluste), `auffaellig.log` (untätige
Arbeiter, abgelehnte Befehle, hängende oder pendelnde Einheiten, wenig Bilder/s), `treffer.log` (wer wurde wo
verletzt, was stand daneben), `gegner.log`, `leistung.csv` (Tempo soll und ist, Bilder/s, Rechen- und Zeichenzeit,
Fenster vorn ja/nein) und `spieler-fehler.log`.

### Der Plan

| Feld | Bedeutung |
|---|---|
| `tempo`, `kamera` | Spieltempo 1-10; Kamera folgt dem Geschehen |
| `dorf`, `max_bev`, `hauspuffer` | Dorfbewohner, Bevölkerungsziel, freie Plätze, ab denen ein Haus kommt |
| `anteil` | Verhältnis der Sammler für Nahrung, Holz, Gold, Stein |
| `lager`, `farmen`, `bauern_je_feld` | Zahl der Lager; höchstens so viele Felder, eines je sieben Nahrungssammler |
| `gebaeude`, `orte` | Gebäude und Zahl; Wunschort je Gebäude, sonst am Sammelplatz |
| `truppen`, `forschung`, `aufstieg` | Sollstärke, Reihenfolge der Forschungen, erlaubte Zeitalter |
| `sammeln`, `angriffsziel`, `erkunden` | Kacheln, oder `null` = selbst wählen |
| `angriff`, `mindest` | `true`, `false` oder `"auto"`: los ab `mindest` Soldaten, zurück unter einem Drittel |
| `flotte` | `an`: `"auto"` (nur auf der Wikinger-Karte, die Startskripte schreiben die Landart nach `lauf/land.txt`), `true` oder `false`; Zahl der `transporter`, `kriegsschiffe`, `fischerboote`; `inseln` = wie viele Nachbarinseln er mit je `siedler` Leuten besiedelt (Bergbau- und Holzlager, Haus, Turm); `landung` = ab so vielen Soldaten setzt er zum Gegner über |
| `tausch` | Von selbst tauschen: `{"unter": 200, "ab": 1500}` - fehlt Nahrung, Holz oder Gold und liegt von einem anderen Gut mehr als `ab`, verkauft er das und kauft das Fehlende |
| `verkaufen`, `handel` | Überschuss verkaufen (`{"wood": 900}`), Fehlendes kaufen (`{"kaufe": "food", "bis": 800, "gold": 250}`) |
| `phasen` | Änderungen, die beim Erreichen eines Zeitalters in den Plan wandern |

### Fallen

- **Ein Feld trägt neun Bauern** (je Kachel einer), nicht einen wie in Age of Empires. Abgeerntete Kacheln
  brauchen 100 s. Nach dem Winter sind alle Felder leer: 100 s im Frühling ohne Ernte, dafür im Herbst Vorrat anlegen.
- **`/state` zeigt keine fertigen Felder.** Man zählt sie in `/map` (`a`), dort sieht man aber nicht, ob eine
  Kachel gerade Vorrat hat. Beeren (`f`) tragen im Winter nicht.
- **„Nach 3 s wieder untätig“ und „abgelehnt“** in `auffaellig.log` ist meist der Spieler selbst: leere Kachel,
  Schaf weggelaufen, Rohstoffe schon ausgegeben. Erst prüfen, dann auf die Liste.
- **`/place` kennt nur die Insel des eigenen Stadtzentrums.** Für andere Inseln sucht `flotte.py` den Bauplatz selbst
  in `/map`. Ohne Lager drüben können die Siedler nichts abliefern.
- **Vor einer neuen Partie den alten Spieler beenden**, sonst steuern zwei dieselbe Seite (jede Zeile doppelt im
  Verlauf).
- **`plane.py` aus Bash aufrufen.** PowerShell nimmt dem JSON die Anführungszeichen.
- **Schwarze Fotos** heißen: Der Monitor schläft. `start.ps1 -Spieler` verhindert das.
- **Bilder/s nur vergleichen, wenn das Fenster vorn lag** (Spalte `vorn`) und die Jahreszeit gleich ist - der
  Herbst kostet am meisten.
- **Zum Messen oder Ausprobieren nie im Arbeitsbaum patchen**, sondern in einer Kopie, und diese mit
  `start.ps1 -Quelle <Ordner mit AgeOfEvolutions.exe>` starten.
- **Gegen „This is Sparta“ gewinnt** ein Dorf mit 44 Leuten, dann rund 28 Soldaten mit Rammen aufs Stadtzentrum.
  Fällt es, ist die Partie entschieden.
