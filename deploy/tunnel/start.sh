#!/bin/sh
# Baut den Tunnel auf und startet dann Traefik ohne Rechte am Netz.
#   WG_KEY_FILE    eigener privater Schlüssel        WG_PEER_KEY  öffentlicher Schlüssel der Gegenseite
#   WG_ADDRESS     eigene Adresse im Tunnel          WG_PEER      Adresse der Gegenseite im Tunnel
#   WG_ENDPOINT    host:port der Cloud (nur zu Hause; die Cloud wartet)      WG_PORT  Port der Cloud
set -eu
ip link del wg0 2>/dev/null || true
ip link add wg0 type wireguard
wg set wg0 private-key "$WG_KEY_FILE" ${WG_PORT:+listen-port "$WG_PORT"} \
  peer "$WG_PEER_KEY" allowed-ips "$WG_PEER/32" ${WG_ENDPOINT:+endpoint "$WG_ENDPOINT" persistent-keepalive 25}
ip addr add "$WG_ADDRESS/32" dev wg0
# Kleiner als üblich: Über IPv6 oder PPPoE passt sonst ein Paket nicht hinein und bliebe still hängen
ip link set wg0 mtu 1380 up
ip route replace "$WG_PEER/32" dev wg0
echo "Tunnel $WG_ADDRESS -> $WG_PEER steht bereit"
if [ "${1:-}" = nur-tunnel ]; then
  trap 'exit 0' TERM INT
  while :; do sleep 3600 & wait $!; done
fi
# Startet die Cloud neu, merkt WireGuard das erst, wenn auf Daten keine Antwort kommt, sonst dauert es Minuten
su-exec nobody sh -c 'while sleep 10; do wget -q -T 5 -O /dev/null "http://$WG_PEER:8080/health" || true; done' &
exec su-exec nobody traefik \
  --providers.file.directory=/etc/traefik/dynamisch --log.level=WARN \
  --entrypoints.tunnel.address="$WG_ADDRESS:8092" --entrypoints.admin.address=:8082 \
  --global.checknewversion=false --global.sendanonymoususage=false
