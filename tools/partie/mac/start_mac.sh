#!/bin/bash
# Startet eine Partie sichtbar auf dem Mac (docs/KI-Partie.md, Skill play-aoe) - das Gegenstück zu start.ps1.
#   tools/partie/mac/start_mac.sh [--land europa|aegypten|wiking] [--karte standard|kontinent|world]
#                                 [--gegner 1-7] [--tempo 1-10] [--port N] [--bauen] [--spieler] [--nur-vorbereiten]
# Läuft, bis das Spiel beendet ist; als Hintergrundaufgabe starten und auf die Zeile "Spiel läuft:" warten.
#
# VERTRAG:
# - HIER = absoluter Ordner dieses Skripts, PARTIE = "$HIER/..", PROJEKT = "$HIER/../../..", alle absolut
#   aufgelöst; LAUF = ${PARTIE_LAUF:-$PARTIE/lauf} (mkdir -p, dann absolut aufgelöst).
# - Schalter wie oben; PORT Vorgabe 8091. Unbekannter Schalter oder fehlender Wert: Meldung auf stderr, exit 2.
# - Zuerst: lauscht schon jemand auf PORT (lsof -nP -iTCP:$PORT -sTCP:LISTEN findet etwas), Meldung
#   "Port $PORT ist belegt - läuft noch eine Partie? Sonst --port angeben" auf stderr, exit 1. Das gilt auch
#   mit --nur-vorbereiten.
# - --bauen: dotnet build "$PROJEKT/AgeOfEvolutions/AgeOfEvolutions.DesktopGL" -c Release -v q --nologo;
#   scheitert es: "Build fehlgeschlagen" auf stderr, exit 1.
# - QUELLE = der Ordner der neuesten Datei
#   "$PROJEKT"/AgeOfEvolutions/AgeOfEvolutions.DesktopGL/bin/Release/net*/AgeOfEvolutions.dll (ls -t, erste);
#   gibt es keine: "Kein Release-Build gefunden - mit --bauen aufrufen" auf stderr, exit 1.
# - Die vorige Partie beiseitelegen: liegen in LAUF Dateien (nur Dateien, keine Ordner; find "$LAUF"
#   -maxdepth 1 -type f), alle nach "$LAUF/alt-$(date +%Y%m%d-%H%M%S)/" verschieben.
# - mkdir -p "$LAUF/spielstaende". "$PARTIE/plan-vorlage.json" nach "$LAUF/plan.json" kopieren; mit --tempo
#   darin "tempo" auf die Zahl setzen (python3 mit json, sonst unverändert, ensure_ascii=False, indent=1).
#   PORT nach "$LAUF/port.txt" schreiben (nur die Zahl), LAND (Vorgabe europa) nach "$LAUF/land.txt" - auf
#   wiking baut der Spieler eine Flotte (flotte.py).
# - rsync -a --delete --exclude logs "$QUELLE/" "$LAUF/spiel/"; scheitert es: exit 1.
# - --nur-vorbereiten: "vorbereitet: $LAUF" ausgeben, exit 0.
# - Starten: caffeinate -u -t 3 (weckt den Bildschirm). Dann im Ordner "$LAUF/spiel" im Hintergrund
#   AOE_SPEICHER_ORDNER="$LAUF/spielstaende" ./AgeOfEvolutions --rts --api $PORT [--land L] [--karte K]
#   [--gegner N] [--tempo T], Ausgabe nach "$LAUF/spiel-ausgabe.log"; PID=$! nach "$LAUF/pid.txt".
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

HIER=$(cd "$(dirname "$0")" && pwd -P)
PARTIE=$(cd "$HIER/.." && pwd -P)
PROJEKT=$(cd "$HIER/../../.." && pwd -P)
LAUF=${PARTIE_LAUF:-$PARTIE/lauf}
mkdir -p "$LAUF" || exit 1
LAUF=$(cd "$LAUF" && pwd -P)

PORT=8091
LAND=
KARTE=
GEGNER=
TEMPO=
BAUEN=0
SPIELER=0
NUR_VORBEREITEN=0

while [ "$#" -gt 0 ]; do
  case "$1" in
    --land|--karte|--gegner|--tempo|--port)
      if [ "$#" -lt 2 ] || [ -z "$2" ] || [ "${2#--}" != "$2" ]; then
        printf 'Fehlender Wert für %s\n' "$1" >&2
        exit 2
      fi
      case "$1" in
        --land) LAND=$2 ;;
        --karte) KARTE=$2 ;;
        --gegner) GEGNER=$2 ;;
        --tempo) TEMPO=$2 ;;
        --port) PORT=$2 ;;
      esac
      shift 2
      ;;
    --bauen)
      BAUEN=1
      shift
      ;;
    --spieler)
      SPIELER=1
      shift
      ;;
    --nur-vorbereiten)
      NUR_VORBEREITEN=1
      shift
      ;;
    *)
      printf 'Unbekannter Schalter: %s\n' "$1" >&2
      exit 2
      ;;
  esac
done

if lsof -nP -iTCP:"$PORT" -sTCP:LISTEN 2>/dev/null | grep -q .; then
  printf 'Port %s ist belegt - läuft noch eine Partie? Sonst --port angeben\n' "$PORT" >&2
  exit 1
fi

if [ "$BAUEN" -eq 1 ]; then
  if ! dotnet build "$PROJEKT/AgeOfEvolutions/AgeOfEvolutions.DesktopGL" -c Release -v q --nologo; then
    printf 'Build fehlgeschlagen\n' >&2
    exit 1
  fi
fi

QUELLE_DATEI=$(ls -t "$PROJEKT"/AgeOfEvolutions/AgeOfEvolutions.DesktopGL/bin/Release/net*/AgeOfEvolutions.dll 2>/dev/null | head -n 1)
if [ -z "$QUELLE_DATEI" ]; then
  printf 'Kein Release-Build gefunden - mit --bauen aufrufen\n' >&2
  exit 1
fi
QUELLE=$(dirname "$QUELLE_DATEI")

ALT="$LAUF/alt-$(date +%Y%m%d-%H%M%S)"
if find "$LAUF" -maxdepth 1 -type f -print | grep -q .; then
  mkdir -p "$ALT" || exit 1
  find "$LAUF" -maxdepth 1 -type f -exec mv {} "$ALT/" \; || exit 1
fi

mkdir -p "$LAUF/spielstaende" || exit 1
cp "$PARTIE/plan-vorlage.json" "$LAUF/plan.json" || exit 1
if [ -n "$TEMPO" ]; then
  if python3 - "$LAUF/plan.json" "$TEMPO" <<'PY'
import json
import sys

path = sys.argv[1]
with open(path, "r", encoding="utf-8") as f:
    plan = json.load(f)
plan["tempo"] = int(sys.argv[2])
with open(path, "w", encoding="utf-8") as f:
    json.dump(plan, f, ensure_ascii=False, indent=1)
PY
  then
    :
  else
    exit 1
  fi
fi
printf '%s\n' "$PORT" > "$LAUF/port.txt" || exit 1
printf '%s\n' "${LAND:-europa}" > "$LAUF/land.txt" || exit 1

if ! rsync -a --delete --exclude logs "$QUELLE/" "$LAUF/spiel/"; then
  exit 1
fi

if [ "$NUR_VORBEREITEN" -eq 1 ]; then
  printf 'vorbereitet: %s\n' "$LAUF"
  exit 0
fi

caffeinate -u -t 3

set -- --rts --api "$PORT"
if [ -n "$LAND" ]; then
  set -- "$@" --land "$LAND"
fi
if [ -n "$KARTE" ]; then
  set -- "$@" --karte "$KARTE"
fi
if [ -n "$GEGNER" ]; then
  set -- "$@" --gegner "$GEGNER"
fi
if [ -n "$TEMPO" ]; then
  set -- "$@" --tempo "$TEMPO"
fi

(
  cd "$LAUF/spiel" || exit 1
  # exec: die Unterschale wird selbst zum Spiel, sonst wäre $! die bash und pid.txt falsch (foto.sh, spieler_mac.py)
  AOE_SPEICHER_ORDNER="$LAUF/spielstaende" exec ./AgeOfEvolutions "$@"
) > "$LAUF/spiel-ausgabe.log" 2>&1 &
PID=$!
printf '%s\n' "$PID" > "$LAUF/pid.txt" || exit 1

BEREIT=0
VERSUCH=0
while [ "$VERSUCH" -lt 90 ]; do
  if ! kill -0 "$PID" 2>/dev/null; then
    printf 'Das Spiel hat sich beendet - siehe %s/spiel/logs\n' "$LAUF" >&2
    exit 1
  fi
  ANTWORT=$(curl -s -m 3 "http://127.0.0.1:$PORT/state?owner=0")
  if printf '%s' "$ANTWORT" | python3 -c 'import json,sys; d=json.load(sys.stdin); sys.exit(0 if d.get("running") is True else 1)' >/dev/null 2>&1; then
    BEREIT=1
    break
  fi
  VERSUCH=$((VERSUCH + 1))
  sleep 1
done

if [ "$BEREIT" -ne 1 ]; then
  printf 'Die Schnittstelle antwortet nicht\n' >&2
  exit 1
fi

printf '%s' "$ANTWORT" | python3 -c 'import json,sys
d = json.load(sys.stdin)
print("Spiel läuft: Prozess %s, Port %s, Karte %sx%s, Stadtzentrum (%s,%s)" % (sys.argv[1], sys.argv[2], d["width"], d["height"], d["townCenter"]["x"], d["townCenter"]["y"]))' "$PID" "$PORT"

caffeinate -dimsu -w "$PID" &

if [ "$SPIELER" -eq 1 ]; then
  (
    cd "$PROJEKT" || exit 1
    python3 -u "$HIER/spieler_mac.py" > "$LAUF/spieler-ausgabe.log" 2>&1
  )
  printf 'Spieler fertig: %s\n' "$(tail -n 1 "$LAUF/spieler-ausgabe.log")"
fi

wait "$PID" 2>/dev/null || true
printf 'Spiel beendet\n'
exit 0
