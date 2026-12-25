#!/bin/bash
# Startet eine Partie sichtbar auf dem Mac (docs/KI-Partie.md, Skill play-aoe) - das Gegenstück zu start.ps1.
#   tools/partie/mac/start_mac.sh [--land europa|aegypten|wiking] [--karte standard|kontinent|world]
#                                 [--tempo 1-8] [--port N] [--bauen] [--spieler] [--nur-vorbereiten]
# Läuft, bis das Spiel beendet ist; als Hintergrundaufgabe starten und auf die Zeile "Spiel läuft:" warten.
#
# VERTRAG:
# - HIER = absoluter Ordner dieses Skripts, PARTIE = "$HIER/..", PROJEKT = "$HIER/../../..", alle absolut
#   aufgelöst; LAUF = ${PARTIE_LAUF:-$PARTIE/lauf} (mkdir -p, dann absolut aufgelöst).
# - Schalter wie oben; PORT Vorgabe 8091. Unbekannter Schalter oder fehlender Wert: Meldung auf stderr, exit 2.
# - Zuerst: lauscht schon jemand auf PORT (lsof -nP -iTCP:$PORT -sTCP:LISTEN findet etwas), Meldung
#   "Port $PORT ist belegt - läuft noch eine Partie? Sonst --port angeben" auf stderr, exit 1. Das gilt auch
#   mit --nur-vorbereiten.
# - --bauen: dotnet build "$PROJEKT/AgeOfEvolutions/AgeOfEvolutions.DesktopGL" -c Debug -v q --nologo;
#   scheitert es: "Build fehlgeschlagen" auf stderr, exit 1.
# - QUELLE = der Ordner der neuesten Datei
#   "$PROJEKT"/AgeOfEvolutions/AgeOfEvolutions.DesktopGL/bin/Debug/net*/AgeOfEvolutions.dll (ls -t, erste);
#   gibt es keine: "Kein Debug-Build gefunden - mit --bauen aufrufen" auf stderr, exit 1.
# - Die vorige Partie beiseitelegen: liegen in LAUF Dateien (nur Dateien, keine Ordner; find "$LAUF"
#   -maxdepth 1 -type f), alle nach "$LAUF/alt-$(date +%Y%m%d-%H%M%S)/" verschieben.
# - mkdir -p "$LAUF/spielstaende". "$PARTIE/plan-vorlage.json" nach "$LAUF/plan.json" kopieren; mit --tempo
#   darin "tempo" auf die Zahl setzen (python3 mit json, sonst unverändert, ensure_ascii=False, indent=1).
#   PORT nach "$LAUF/port.txt" schreiben (nur die Zahl).
# - rsync -a --delete --exclude logs "$QUELLE/" "$LAUF/spiel/"; scheitert es: exit 1.
# - --nur-vorbereiten: "vorbereitet: $LAUF" ausgeben, exit 0.
# - Starten: caffeinate -u -t 3 (weckt den Bildschirm). Dann im Ordner "$LAUF/spiel" im Hintergrund
#   AOE_SPEICHER_ORDNER="$LAUF/spielstaende" ./AgeOfEvolutions --rts --api $PORT [--land L] [--karte K]
#   [--tempo T], Ausgabe nach "$LAUF/spiel-ausgabe.log"; PID=$! nach "$LAUF/pid.txt".
# - Bis zu 90 Mal je 1 s: läuft PID nicht mehr (kill -0), "Das Spiel hat sich beendet - siehe
#   $LAUF/spiel/logs" auf stderr, exit 1. Sonst curl -s -m 3 "http://127.0.0.1:$PORT/state?owner=0"; ist die
#   Antwort JSON mit "running": true, bereit. Nach 90 Versuchen: "Die Schnittstelle antwortet nicht", exit 1.
# - Bereit: genau eine Zeile "Spiel läuft: Prozess $PID, Port $PORT, Karte <width>x<height>, Stadtzentrum
#   (<townCenter.x>,<townCenter.y>)" (Werte mit python3 aus der Antwort lesen).
# - caffeinate -dimsu -w $PID im Hintergrund (hält den Bildschirm wach, solange das Spiel läuft).
# - --spieler: python3 -u "$HIER/spieler_mac.py" > "$LAUF/spieler-ausgabe.log" 2>&1 im Vordergrund (aus dem
#   Ordner PROJEKT); danach "Spieler fertig: <letzte Zeile von spieler-ausgabe.log>" ausgeben.
# - Zum Schluss warten, bis das Spiel beendet ist (wait $PID oder while kill -0 $PID; sleep 2), dann
#   "Spiel beendet" ausgeben, exit 0.

# HIER DER CODE
