# Holt die Konten täglich vom Anmeldedienst und legt sie verschlüsselt ab. Läuft zu Hause im Stack „aoe-eingang“
FROM alpine:3.23
RUN apk add --no-cache openssl
COPY sicherung.sh /sicherung.sh
HEALTHCHECK --interval=10m --start-period=2m CMD find /sicherung -name 'konten-*.cms' -mmin -1560 | grep -q .
ENTRYPOINT ["/bin/sh", "/sicherung.sh"]
