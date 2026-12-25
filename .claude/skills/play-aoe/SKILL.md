---
name: play-aoe
description: Spielt AgeOfEvolutions sichtbar auf dem Bildschirm und sucht dabei Fehler - startet das echte Spiel (Mac tools/partie/mac/start_mac.sh, Windows tools/partie/start.ps1), lässt den Skript-Spieler eine Partie gegen die Spiel-KI spielen, beobachtet mit Fotos des Spielfensters und den Protokollen, prüft jede Auffälligkeit im Code nach und schreibt eine Bugliste nach errors/. Verwende diesen Skill immer, wenn der Nutzer das Spiel spielen, laufen lassen, testen oder zuschauen will, eine Partie gegen die KI, einen Test „im echten Spiel“, eine Bugliste oder Fehler im laufenden Spiel möchte - auch bei „spiel mal eine Runde“, „lass es laufen, ich schaue zu“, „teste die Ägypten-Karte im Spiel“, „spielen für tests so das ich es sehe“. Nicht für reine Unit-Tests oder die spielablauf-Gruppen ohne Fenster.
---

# play-aoe: eine sichtbare Partie spielen und Fehler finden

Der Nutzer will sehen, wie das Spiel wirklich läuft, und eine belastbare Fehlerliste. Gespielt wird Seite 0 (blau)
vom Skript-Spieler aus `tools/partie` über die HTTP-Schnittstelle des Spiels, der Gegner ist die Spiel-KI. Du
startest, beobachtest, steuerst bei Bedarf um, prüfst nach und schreibst auf. Die Hintergründe zu Spieler und Plan
stehen in `docs/KI-Partie.md` - lies dort „Der Plan“ und „Fallen“, bevor du umsteuerst.

**Nichts am Code korrigieren.** Das Ergebnis ist die Bugliste. Will der Nutzer danach Korrekturen, laufen sie wie
jede Programmierung im Repo über die lokale KI (`tools/ollama-agent`). Nicht committen, das macht der Nutzer.

## 1. Vorher

- **Bildschirm entsperrt?** Ein gesperrter oder schlafender Bildschirm liefert schwarze oder gar keine Fotos:
  `ioreg -n Root -d1 | grep -q '"CGSSessionScreenIsLocked"=Yes' && echo gesperrt`. Ist er gesperrt, sag es dem
  Nutzer, statt blind weiterzuspielen.
- **Einstellungen:** Die Partie übernimmt, was zuletzt im Menü stand (Mac:
  `~/Library/Application Support/AgeOfEvolutions/settings.json`: `AiDifficulty`, `StartingCapital`,
  `PopulationCap`, `SeasonYearMinutes`). Lies sie und nenne sie im Bericht.
- **Was soll getestet werden?** Die Karte (`--land europa|aegypten|wiking`) nach dem, was zuletzt geändert wurde.
  Auf `wiking` baut der Spieler von selbst Hafen und Schiffe, besiedelt Nachbarinseln und landet beim Gegner
  (Zeilen `FLOTTE …` in `verlauf.log`; Plan-Feld `flotte` in `docs/KI-Partie.md`). Fehlen sie, ist das ein Befund.
  Tempo: 3 bis 4 zum Zuschauen, 8 für einen schnellen Durchlauf.
- Läuft schon ein Spiel auf dem Port, meldet das Startskript „Port … ist belegt“ - fremde Spiele nicht schließen,
  sondern `--port` wählen oder den Nutzer fragen. ComfyUI und Ollama stören die Partie nicht.

## 2. Starten

**Mac** - als Hintergrundaufgabe (`run_in_background`), das Skript läuft, bis das Spiel beendet ist:

```bash
tools/partie/mac/start_mac.sh --bauen --land aegypten --tempo 4 --spieler
```

Warte auf die Zeile `Spiel läuft: Prozess …, Port 8091, Karte 120x68, Stadtzentrum (x,y)` in der Ausgabe. Das
Skript baut (`--bauen`), legt die vorige Partie nach `tools/partie/lauf/alt-…/`, kopiert den Release-Build nach
`tools/partie/lauf/spiel/` (so kann daneben weiter gebaut werden), startet mit eigenem Spielstand-Ordner, hält den
Bildschirm wach und lässt mit `--spieler` gleich `tools/partie/mac/spieler_mac.py` spielen. Ohne `--spieler`
startet nur das Spiel.

**Windows:** `pwsh tools/partie/start.ps1 -Bauen -Spieler -Land aegypten`, beobachten mit
`tools/partie/blick.ps1 -Warte 45 -Foto p1` (siehe `docs/KI-Partie.md`).

## 3. Beobachten

```bash
tools/partie/mac/blick.sh 60 p2
```

wartet 60 s, fotografiert nur das Spielfenster und zeigt, was seit dem letzten Blick neu ist in `verlauf.log`
(Stand alle 30 Spielsekunden), `auffaellig.log`, `spieler-fehler.log`, `gegner.log` und dem Spielprotokoll
(gleiche Meldungen zusammengefasst). Das Foto (`…/fotos/p2_k.png`, 1600 px breit) **wirklich ansehen** -
Grafikfehler stehen in keinem Protokoll. Für Einzelheiten das große Foto (`p2.png`) ausschneiden und vergrößern,
z. B. mit `~/Apps/ComfyUI/venv/bin/python -c "from PIL import Image; …crop…"`.

Worauf achten:
- **Bild:** fehlende oder falsche Bilder, Figuren auf falscher Kachel, Bildfehler, Linien, Flackern - und ob das
  Neue aus der letzten Arbeit richtig aussieht (z. B. Gebäudesatz je Zeitalter, neue Tiere).
- **Wirtschaft beider Seiten:** `gegner.log` zeigt Vorräte, Bevölkerung und Gebäude der KI. Stauen sich Vorräte,
  während die Bevölkerung an der Grenze steht oder ein Rohstoff lange auf einem Wert bleibt, hängt etwas.
- **Leistung:** `tools/partie/lauf/leistung.csv` (Bilder/s, Rechen- und Zeichenzeit, Spalte `vorn`).
- **Spielprotokoll** `tools/partie/lauf/spiel/logs/spiel-<datum>.log`: `ERROR`, Ausnahmen, neue `Asset fehlt`.

Halte den Nutzer mit kurzen Zwischenständen auf dem Laufenden (Zeitalter, Minute, was auffällt) und beantworte
seine Fragen während der Partie - er schaut zu. Was er mitten in der Partie wünscht, gehört in die Bugliste unter
„Wünsche des Nutzers“.

## 4. Umsteuern

Der Plan (`tools/partie/lauf/plan.json`) wird jede Runde neu gelesen; ändern aus Bash:

```bash
python3 tools/partie/plane.py '{"tempo": 3}'
python3 tools/partie/plane.py '{"handel": {"kaufe": "wood", "bis": 400, "gold": 300}, "verkaufen": {"food": 2500}}'
python3 tools/partie/plane.py '{"mindest": 20, "angriff": true}'
```

Umsteuern, wenn der Spieler festhängt (z. B. kein Holz, Bevölkerungsgrenze) oder der Nutzer etwas Bestimmtes
sehen will (Kampf, ein Zeitalter, ein Gebäude). Die Schnittstelle kennt nicht alles: Abriss, Mauern und andere
Klick-Befehle lassen sich nicht auslösen - das kommt als „nicht geprüft“ in die Liste.

## 5. Typische Fehlalarme

Diese Dinge sehen nach Fehlern aus, sind aber keine - erst nachprüfen, dann aufschreiben:
- **Weniger als 55 Bilder/s:** seit 2026-12-23 kein Fehlalarm mehr, auch nicht im Hintergrund (`vorn` = 0) oder bei Tempo 8.
  Erst prüfen, ob wirklich der Release-Build läuft - der Debug-Build rechnet etwa doppelt so lange.
- **„nach 3 s wieder untätig“, „abgelehnt“** in `auffaellig.log`: meist der Skript-Spieler (leere Kachel,
  Schaf weg, Rohstoffe ausgegeben).
- **„Jagd auf Wildschwein bei (x, y)“ immer wieder:** Der Spieler schickt nach, solange das erlegte Tier auf der
  Karte steht.
- **Viele „Asset fehlt“ beim Laden** (rund 80): die Ausweichsuche nach Bildern, die es bewusst nicht gibt (rote
  Mauern, Mühle mit Windrad auf Ägypten). Ein Fehler ist nur ein Bild, das wirklich fehlt.
- **Bevölkerung über der Grenze** (z. B. 64/60): Bekehrungen durch Mönche, kein Zählfehler.
- **Schwarzes Foto oder „could not create image from window“:** Bildschirm gesperrt oder im Schlaf.

## 6. Gegenprobe ohne Grafik

Ein Verdacht zur KI oder zur Karte wird stärker, wenn er sich ohne Fenster wiederholt:

```bash
dotnet run --project tools/ai-pruefung -- land        # KI gegen KI auf Europa, Ägypten, Wiking, 18 min
dotnet run --project tools/spielablauf -- <gruppe>    # gezielte Abläufe, siehe README
```

Die vorgesehene Laufzeit nicht kürzen: Mit 12 statt 18 Minuten meldete `land` fälschlich „baut keinen Hafen“.
Lies die Zahlen selbst (Bevölkerung, Gebäude, Vorrat je Landart) - „Alle Prüfungen ok“ heißt nicht, dass die
Wirtschaft gesund ist.

## 7. Bugliste

Jede Auffälligkeit im Code nachschlagen, bevor sie auf die Liste kommt: Zeitpunkt, Ort, Zahlen, Codestelle
(`Datei:Zeile`). Kennzeichne, wie sicher etwas ist: **belegt** (im Spiel nachgewiesen und Codestelle gefunden),
**beobachtet** (gesehen, Ursache nicht gesucht), **Vermutung**. Datei: `errors/bugliste-JJJJ-MM-TT.md` (gibt es
sie schon, `-2` anhängen). Aufbau wie die vorigen Listen in `errors/`:

```markdown
# Bugliste aus einer Partie gegen die Spiel-KI „<Stufe>“ auf der <Karte> (<Datum>)

<Rechner, Stand (Commit + was nicht committet ist), Karte, Menüeinstellungen, Tempo, wer gespielt hat, Umsteuern>

**Sieger: … nach … Spielminuten.** <Absturz? Ausnahmen? Asset-Warnungen?> **Am Code ist nichts korrigiert.**

## Fehler
1. **<Was falsch ist>** (belegt/beobachtet/Vermutung). In der Partie: <Zahlen, Zeiten>. Ohne Grafik: <falls
   geprüft>. Codestelle: <Datei:Zeile, was dort passiert>. Vorschlag: <Richtung, plus Abnahme>.

## Zu entscheiden
<Dinge, bei denen der Nutzer sagen muss, was gewollt ist>

## Geprüft, kein Fehler
<Fehlalarme und was richtig aussah, mit Beleg>

## Nicht geprüft
<was die Schnittstelle nicht kann oder nicht vorkam>

## Wünsche des Nutzers aus der Partie
<wörtlich zitiert>
```

## 8. Abschluss

- Das Startskript endet von selbst, wenn das Spiel beendet ist (`Spiel beendet`). Schließe nur das Spiel, das du
  gestartet hast (Prozessnummer in `tools/partie/lauf/pid.txt`), nie fremde Fenster.
- Fotos und Protokolle bleiben in `tools/partie/lauf/` (nicht in Git), die vorige Partie in `lauf/alt-…`.
- Bericht an den Nutzer auf Deutsch: Ergebnis der Partie, die wichtigsten Befunde in ein, zwei Sätzen je Punkt,
  was offen oder zu entscheiden ist, und der Pfad der Bugliste.
