#!/bin/bash
# Holt die Sicherungen der Konten vom Swarm und öffnet sie mit dem privaten Schlüssel auf diesem Rechner.
#   deploy/sicherung/einspielen.sh                     zeigt, welche es gibt und ob sie sich öffnen lassen
#   deploy/sicherung/einspielen.sh 2027-01-15          ersetzt die Konten auf der VM durch diesen Tag; die jetzigen bleiben als Kopie daneben
set -euo pipefail
SWARM=${SWARM:-gyurasan@10.0.0.56} VM=${VM:-aoe@51.116.181.177} SCHLUESSEL=${SCHLUESSEL:-$HOME/.config/aoe-eingang/sicherung}
BAND=aoe-eingang_sicherung
ordner=$(mktemp -d); trap 'rm -rf "$ordner"' EXIT
ssh -o BatchMode=yes "$SWARM" "docker run --rm --network none --entrypoint tar -v $BAND:/s:ro 10.0.0.56:5000/aoe-sicherung:1 cf - -C /s ." | tar xf - -C "$ordner"
oeffne() { openssl cms -decrypt -binary -inform DER -in "$1" -recip "$SCHLUESSEL.crt" -inkey "$SCHLUESSEL.key"; }

if [ $# = 0 ]; then
  for datei in "$ordner"/konten-*.cms; do
    oeffne "$datei" | python3 -c 'import json,sys; d=json.load(sys.stdin); print(sys.argv[1], len(d["Accounts"]), "Konten,", sum(i["UsedBy"] is None for i in d["Invites"]), "offene Keys")' "$(basename "$datei" .cms)"
  done
  exit
fi
oeffne "$ordner/konten-$1.cms" > "$ordner/konten.json"
python3 -c 'import json,sys; json.load(open(sys.argv[1]))["Accounts"]' "$ordner/konten.json"
read -rp "Die Konten auf $VM durch den Stand vom $1 ersetzen? Ja eintippen: " antwort
[ "$antwort" = Ja ] || exit 1
ssh -o BatchMode=yes "$VM" 'set -e; cd /opt/aoe; d=/var/lib/docker/volumes/aoe-eingang_konten/_data
  docker compose stop gate; sudo cp -p $d/konten.json $d/konten.json.vor-einspielen
  sudo tee $d/konten.json >/dev/null; docker compose start gate' < "$ordner/konten.json"
echo "Eingespielt."
