#!/bin/bash
# Legt die VM für den Eingang in Azure an oder zeigt vorher, was entstehen würde.
#   deploy/cloud/azure.sh vorschau NAME       ändert nichts und kostet nichts
#   deploy/cloud/azure.sh anlegen  NAME       KOSTET etwa 12 € im Monat, bis die Gruppe aoe-eingang gelöscht ist
# NAME wird zu NAME.germanywestcentral.cloudapp.azure.com. Neue Adresse zu Hause: „anlegen“ noch einmal ausführen.
set -euo pipefail
cd "$(dirname "$0")"
was=${1:?vorschau oder anlegen}; name=${2:?Name im Internet}
# Ohne den Kommentar am Ende: Dort steht oft eine E-Mail-Adresse
key=$(cut -d' ' -f1,2 "${SSH_PUB:-$HOME/.ssh/id_ed25519.pub}")
von=$(curl -4 -fsS -m 10 https://api.ipify.org)/32
args=(--name aoe-eingang --location germanywestcentral --template-file azure.json --parameters name="$name" sshKey="$key" sshVon="$von")
case $was in
  vorschau) az deployment sub what-if "${args[@]}" --result-format ResourceIdOnly ;;
  anlegen) az deployment sub create "${args[@]}" --query properties.provisioningState -o tsv ;;
  *) echo "vorschau oder anlegen" >&2; exit 2 ;;
esac
