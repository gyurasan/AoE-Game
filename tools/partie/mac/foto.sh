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

if [ -z "${1:-}" ]; then
    echo "Aufruf: foto.sh <name>" >&2
    exit 2
fi
name=$1

HIER=$(CDPATH= cd "$(dirname "$0")" && pwd) || exit 1
LAUF=${PARTIE_LAUF:-$HIER/../lauf}
LAUF=$(CDPATH= cd "$LAUF" 2>/dev/null && pwd) || exit 1

PID=${PARTIE_PID:-}
if [ -z "$PID" ]; then
    PID=$(cat "$LAUF/pid.txt" 2>/dev/null)
fi
if [ -z "$PID" ]; then
    echo "keine Prozessnummer" >&2
    exit 1
fi

if [ ! -e "$LAUF/fenster" ] || [ "$HIER/fenster.swift" -nt "$LAUF/fenster" ]; then
    swiftc -O "$HIER/fenster.swift" -o "$LAUF/fenster" || exit 1
fi

ausgabe=$("$LAUF/fenster" "$PID") || {
    echo "kein Spielfenster für Prozess $PID" >&2
    exit 1
}
nummer=$(printf '%s\n' "$ausgabe" | awk 'NR == 1 { print $1; exit }')

mkdir -p "$LAUF/fotos" || exit 1
screencapture -x -o -l "$nummer" "$LAUF/fotos/$name.png" || exit 1
sips -Z 1600 "$LAUF/fotos/$name.png" --out "$LAUF/fotos/${name}_k.png" >/dev/null

printf '%s\n' "$LAUF/fotos/${name}_k.png"
exit 0
