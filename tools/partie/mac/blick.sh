#!/bin/sh
# Wartet, fotografiert das Spielfenster und zeigt, was seit dem letzten Blick neu in den Protokollen steht
# (Skill play-aoe). Aufruf: tools/partie/mac/blick.sh <sekunden> <fotoname>
#
# VERTRAG:
# - HIER = absoluter Ordner dieses Skripts; LAUF = ${PARTIE_LAUF:-$HIER/../lauf}, absolut aufgelöst.
#   Fehlen die zwei Argumente: Meldung "Aufruf: blick.sh <sekunden> <fotoname>" auf stderr, exit 2.
# - sleep <sekunden>; dann "$HIER/foto.sh" <fotoname> aufrufen (stdout und stderr durchreichen; scheitert es,
#   trotzdem weitermachen).
# - Diese Protokolle in dieser Reihenfolge, jedes nur, wenn die Datei existiert (Pfade relativ zu LAUF):
#     verlauf.log  auffaellig.log  spieler-fehler.log  spieler-ausgabe.log  gegner.log
#     spiel/logs/spiel-$(date +%F).log
# - Je Protokoll steht in "$LAUF/.stand_<dateiname ohne Ordner>" die Zeilenzahl vom letzten Aufruf (fehlt die
#   Datei: 0). alt = dieser Wert, neu = aktuelle Zeilenzahl (wc -l, ohne Leerzeichen).
#   Ist neu > alt: zuerst die Kopfzeile "--- <pfad relativ zu LAUF> (+<neu - alt>)", dann die neuen Zeilen
#   (tail -n +$((alt + 1))):
#   * auffaellig.log und das Spielprotokoll spiel/logs/...: zusammengefasst. Vorn den Zeitstempel entfernen
#     (sed -e 's/^\[[^]]*\] //' -e 's/^[0-9-]* [0-9:]* //'), Zeilen mit "Spielmusik" oder "Menümusik"
#     weglassen (grep -v), dann cut -c1-230 | sort | uniq -c | sort -rn | head -15.
#   * alle anderen: die letzten 8 der neuen Zeilen, cut -c1-400.
#   Danach neu in die .stand-Datei schreiben (auch wenn neu <= alt, dann einfach neu).
# - Zum Schluss: Prozessnummer = ${PARTIE_PID}, sonst Inhalt von $LAUF/pid.txt. Gibt es eine, und läuft der
#   Prozess nicht mehr (kill -0 scheitert): Zeile "Spiel läuft nicht mehr (Prozess <pid>)".
# - exit 0.

if [ "$#" -ne 2 ]; then
    echo "Aufruf: blick.sh <sekunden> <fotoname>" >&2
    exit 2
fi

HIER=$(CDPATH= cd "$(dirname "$0")" && pwd)
LAUF=${PARTIE_LAUF:-$HIER/../lauf}
LAUF=$(CDPATH= cd "$LAUF" && pwd)

sleep "$1"
"$HIER/foto.sh" "$2" || :

for pfad in \
    verlauf.log \
    auffaellig.log \
    spieler-fehler.log \
    spieler-ausgabe.log \
    gegner.log \
    "spiel/logs/spiel-$(date +%F).log"
do
    datei=$LAUF/$pfad
    [ -f "$datei" ] || continue

    name=${pfad##*/}
    stand=$LAUF/.stand_$name
    alt=0
    if [ -f "$stand" ]; then
        alt=$(cat "$stand")
        alt=${alt:-0}
    fi
    neu=$(wc -l < "$datei" | tr -d '[:space:]')

    if [ "$neu" -gt "$alt" ]; then
        printf '%s\n' "--- $pfad (+$((neu - alt)))"
        case $pfad in
            auffaellig.log|spiel/logs/spiel-*.log)
                tail -n +$((alt + 1)) "$datei" \
                    | sed -e 's/^\[[^]]*\] //' -e 's/^[0-9-]* [0-9:]* //' \
                    | grep -v -e 'Spielmusik' -e 'Menümusik' \
                    | cut -c1-230 | sort | uniq -c | sort -rn | head -15
                ;;
            *)
                tail -n +$((alt + 1)) "$datei" | tail -n 8 | cut -c1-400
                ;;
        esac
    fi
    printf '%s\n' "$neu" > "$stand"
done

pid=${PARTIE_PID:-}
if [ -z "$pid" ] && [ -f "$LAUF/pid.txt" ]; then
    pid=$(cat "$LAUF/pid.txt")
fi
if [ -n "$pid" ] && ! kill -0 "$pid" 2>/dev/null; then
    printf '%s\n' "Spiel läuft nicht mehr (Prozess $pid)"
fi

exit 0
