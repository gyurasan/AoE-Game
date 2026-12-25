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

# HIER DER CODE
