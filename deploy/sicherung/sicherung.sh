#!/bin/sh
# Eine Datei je Tag, die letzten 30 bleiben. Verschlüsselt für ZERTIFIKAT: Öffnen kann sie nur der private Schlüssel dazu,
# und der liegt nicht auf diesem Rechner. Einspielen: deploy/sicherung/einspielen.sh
set -eu
: "${QUELLE:?Adresse der Sicherung beim Anmeldedienst}" "${GATE_SECRET_FILE:?}" "${ZERTIFIKAT:?}"
ZIEL=/sicherung BEHALTEN=30
trap 'exit 0' TERM INT
umask 077

sichere() {
  datei=$ZIEL/konten-$(date +%F).cms
  # Nur im Arbeitsspeicher unverschlüsselt
  wget -q -T 20 --header "X-Aoe-Secret: $(cat "$GATE_SECRET_FILE")" -O /tmp/konten.json "$QUELLE" || return 1
  grep -q '"Accounts":' /tmp/konten.json || return 1
  openssl cms -encrypt -binary -aes-256-gcm -outform DER -in /tmp/konten.json -out "$datei.neu" "$ZERTIFIKAT" || return 1
  rm -f /tmp/konten.json
  mv "$datei.neu" "$datei"
  ls -1 $ZIEL/konten-*.cms | sort -r | tail -n +$((BEHALTEN + 1)) | xargs -r rm -f
  echo "$(date '+%F %T') gesichert: $(basename "$datei"), $(ls -1 $ZIEL/konten-*.cms | wc -l) Tage vorhanden"
}

while true; do
  if sichere; then warte=86400; else rm -f /tmp/konten.json; echo "$(date '+%F %T') Der Anmeldedienst hat keine Konten geliefert, neuer Versuch in 10 min"; warte=600; fi
  sleep $warte & wait $!
done
