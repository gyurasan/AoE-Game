#!/bin/bash
# Prüft den ganzen Weg vom Eingang bis zu zwei Spielservern auf diesem Rechner, mit 20 Spielern in drei Spielen.
#   deploy/test/pruefe.sh [Minuten]      Vorgabe 1,5. Räumt danach auf; mit BEHALTE=1 bleibt alles stehen
# Vorher die Images bauen: siehe docs/Server.md, „Eingang im Internet“
set -euo pipefail
cd "$(dirname "$0")"
MINUTEN=${1:-1.5}
fehler=0
pruefe() { if [ "$2" = "$3" ]; then echo "  gut     $1"; else echo "  FALSCH  $1: erwartet $2, war $3"; fehler=1; fi; }

mkdir -p geheim/scheine
wg() { docker run --rm -i --network none --entrypoint wg aoe/aoe-tunnel:dev "$@"; }
[ -s geheim/tunnel_key ] || wg genkey > geheim/tunnel_key
[ -s geheim/heim_key ] || wg genkey > geheim/heim_key
[ -e geheim/google_secret ] || : > geheim/google_secret
[ -s geheim/gate_secret ] || openssl rand -hex 32 > geheim/gate_secret
[ -s geheim/admin_password ] || openssl rand -hex 16 > geheim/admin_password
[ -s geheim/zertifikat.pem ] || openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:prime256v1 -nodes -days 3650 -subj /CN=eingang.test \
  -addext subjectAltName=DNS:eingang.test -keyout geheim/zertifikat.key -out geheim/zertifikat.pem 2>/dev/null
find geheim -maxdepth 1 -type f -exec chmod 644 {} +   # nur Wegwerf-Schlüssel; die Container laufen ohne Root
export GAME_HOST=eingang.test WG_CLOUD_KEY WG_PEER_KEY
WG_CLOUD_KEY=$(wg pubkey < geheim/tunnel_key)
WG_PEER_KEY=$(wg pubkey < geheim/heim_key)

[ "${BEHALTE:-}" = 1 ] || trap 'docker compose --profile bots down -v --remove-orphans >/dev/null 2>&1' EXIT
docker compose --profile bots down -v --remove-orphans >/dev/null 2>&1   # immer mit leerer Kontendatei
docker compose up -d --quiet-pull 2>&1 | grep -iE 'error|fail' || true

EIN=(curl -s -m 10 --cacert geheim/zertifikat.pem --resolve eingang.test:18443:127.0.0.1)
AUSSEN=https://eingang.test:18443
ADMIN=http://127.0.0.1:18091
KEKSE=$(mktemp)
antwort() { "${EIN[@]}" -o /dev/null -w '%{http_code}' "$@"; }
for _ in $(seq 40); do [ "$(antwort $AUSSEN/api/lobby)" = 401 ] && [ "$(curl -s -m 3 -o /dev/null -w '%{http_code}' $ADMIN/)" = 200 ] && break; sleep 1; done

echo "Von außen, ohne Anmeldung"
pruefe "Wege der Anmeldung" 200 "$(antwort $AUSSEN/api/ways)"
pruefe "Lobby" 401 "$(antwort $AUSSEN/api/lobby)"
pruefe "Spielserver" 401 "$(antwort $AUSSEN/s1/ws)"
pruefe "Spielserver mit erfundenen Kopfzeilen" 401 "$(antwort -H 'X-Aoe-User: Joe' -H "X-Aoe-Secret: $(cat geheim/gate_secret)" $AUSSEN/s1/ws)"
for pfad in / /konten.html /health /internal/auth /api/admin/me /api/admin/login /s1/api/status /s1/gate/lobby /s1/gate/kick /s1/ /s1/ws/../api/status; do
  pruefe "$pfad gibt es nicht" 404 "$(antwort --path-as-is $AUSSEN$pfad)"
done

echo "Konten über die Admin-Seite, durch den Tunnel"
schick() { curl -s -m 10 -b "$KEKSE" -c "$KEKSE" -H 'Content-Type: application/json' -d "$2" "$ADMIN/api/admin$1"; }
schick /login "{\"password\":\"$(cat geheim/admin_password)\"}"
rm -f geheim/scheine/*
for i in $(seq 20); do
  key=$(schick /invites "{\"for\":\"Test $i\"}" | sed 's/.*"key":"\([^"]*\)".*/\1/')
  # Am Eingang gilt die Bremse je Adresse; 20 auf einmal sind genau erlaubt
  "${EIN[@]}" -H 'Content-Type: application/json' -d "{\"key\":\"$key\",\"email\":\"spieler$i@test.ch\",\"name\":\"Spieler$i\",\"password\":\"ein langes Passwort $i\"}" $AUSSEN/api/register \
    | grep -o '"ticket":"[^"]*"' | cut -d'"' -f4 >> geheim/scheine/alle || true
done
pruefe "Konten angelegt" 20 "$(wc -l < geheim/scheine/alle | tr -d ' ')"
pruefe "Zu viele Versuche werden gebremst" 429 "$(for _ in $(seq 25); do antwort -H 'Content-Type: application/json' -d '{"email":"x@test.ch"}' $AUSSEN/api/check; echo; done | sort -u | tail -1)"
sed -n 1,8p geheim/scheine/alle > geheim/scheine/a; sed -n 9,16p geheim/scheine/alle > geheim/scheine/b; sed -n 17,20p geheim/scheine/alle > geheim/scheine/c
pruefe "Lobby mit Schein" 200 "$(antwort -H "Authorization: Bearer $(head -1 geheim/scheine/a)" $AUSSEN/api/lobby)"

echo "20 Spieler, $MINUTEN min"
bots() { docker compose --profile bots run --rm --no-deps -T bots adresse http://server$2:8090 eingang wss://eingang.test/s$2/ws scheine /scheine/$1 spieler $3 minuten "$MINUTEN" karte standard land $4 > geheim/bots-$1.log 2>&1; }
bots a 1 8 europa & A=$!; bots b 2 8 wiking & B=$!; bots c 1 4 egypten & C=$!
sleep 25
lobby=$("${EIN[@]}" -H "Authorization: Bearer $(head -1 geheim/scheine/a)" $AUSSEN/api/lobby)
pruefe "Spiele beider Server in einer Lobby" "s1 s1 s2" "$(echo "$lobby" | grep -o '"server":"s[12]"' | cut -d'"' -f4 | sort | xargs)"
for p in "a $A" "b $B" "c $C"; do set -- $p; wait $2 && e=0 || e=$?; pruefe "Spiel $1" 0 $e; grep -E 'Takt des Servers|NICHT|^  - ' geheim/bots-$1.log || true; grep -E 'KB/s im Mittel' geheim/bots-$1.log | head -2 || true; done

echo "Sperren"
schick /accounts/lock '{"name":"Spieler1","locked":true}'; echo
pruefe "Gesperrter Schein" 401 "$(antwort -H "Authorization: Bearer $(head -1 geheim/scheine/a)" $AUSSEN/s1/ws)"
schick /accounts/delete '{"name":"Spieler20"}' >/dev/null
pruefe "Schein eines gelöschten Kontos" 401 "$(antwort -H "Authorization: Bearer $(sed -n 4p geheim/scheine/c)" $AUSSEN/api/lobby)"
echo "Neustart: beide Seiten finden sich von selbst wieder"
unten() { "${EIN[@]}" -H "Authorization: Bearer $(sed -n 2p geheim/scheine/a)" $AUSSEN/api/lobby | grep -o '"down":\[[^]]*\]' || true; }
wieder() { local n=0; while [ "$(unten)" != '"down":[]' ] && [ $n -lt 60 ]; do sleep 1; n=$((n+1)); done; pruefe "$1 (nach $n s)" '"down":[]' "$(unten)"; }
docker restart aoe-weg-heim-1 >/dev/null; wieder "Zuhause"
docker restart aoe-weg-tunnel-1 >/dev/null; docker restart aoe-weg-traefik-1 aoe-weg-gate-1 >/dev/null; wieder "Cloud, Konten sind noch da"
echo "Speicher"; docker stats --no-stream --format '  {{.Name}} {{.MemUsage}}'  $(docker compose ps -q)
rm -f "$KEKSE"
[ $fehler = 0 ] && echo "Alles gut." || { echo "Es gab Fehler."; exit 1; }
