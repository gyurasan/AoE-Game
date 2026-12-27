# WireGuard und Traefik in einem Container: Ein Swarm-Dienst kann sich kein Netz mit einem anderen Container teilen.
# In der Cloud läuft dasselbe Image nur als Tunnel („nur-tunnel“), dort teilen sich Traefik und Anmeldedienst sein Netz.
FROM traefik:v3.8 AS traefik
FROM alpine:3.23
RUN apk add --no-cache wireguard-tools-wg iproute2 su-exec ca-certificates
COPY --from=traefik /usr/local/bin/traefik /usr/local/bin/traefik
COPY start.sh /start.sh
COPY heim.yml /etc/traefik/dynamisch/heim.yml
ENTRYPOINT ["/bin/sh", "/start.sh"]
