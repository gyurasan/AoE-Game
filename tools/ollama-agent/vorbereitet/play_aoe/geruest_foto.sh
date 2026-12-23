#!/bin/sh
# Fotografiert nur das Spielfenster (Skill play-aoe). Aufruf: tools/partie/mac/foto.sh <name>
#
# VERTRAG:
# - HIER = absoluter Ordner dieses Skripts; LAUF = ${PARTIE_LAUF:-$HIER/../lauf}, absolut aufgelöst
#   (cd "$LAUF" && pwd). Fehlt <name>: Meldung "Aufruf: foto.sh <name>" auf stderr, exit 2.
# - Prozessnummer = ${PARTIE_PID}, sonst der Inhalt von $LAUF/pid.txt. Gibt es keine: Meldung auf stderr, exit 1.
# - Fensterhelfer $LAUF/fenster: fehlt er oder ist $HIER/fenster.swift neuer (test "$HIER/fenster.swift" -nt
#   "$LAUF/fenster"), mit swiftc -O "$HIER/fenster.swift" -o "$LAUF/fenster" übersetzen; scheitert das: exit 1.
# - nummer = erstes Feld der Ausgabe von "$LAUF/fenster" <pid>; scheitert der Aufruf (Exit nicht 0):
#   Meldung "kein Spielfenster für Prozess <pid>" auf stderr, exit 1.
# - mkdir -p "$LAUF/fotos"; screencapture -x -o -l <nummer> "$LAUF/fotos/<name>.png"; scheitert das: exit 1.
# - Verkleinern: sips -Z 1600 "$LAUF/fotos/<name>.png" --out "$LAUF/fotos/<name>_k.png", Ausgabe von sips nach
#   /dev/null.
# - Ausgabe auf stdout: genau eine Zeile, der absolute Pfad von <name>_k.png; exit 0.

# HIER DER CODE
