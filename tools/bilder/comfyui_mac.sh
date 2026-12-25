#!/bin/zsh
# Startet ComfyUI auf dem Mac (eingerichtet mit comfyui_mac_einrichten.sh) auf 127.0.0.1:8188.
# Bereit, sobald "To see the GUI go to: http://127.0.0.1:8188" erscheint.
#
# Speicherregel (Nutzer 2026-12-13): nie zugleich mit einem geladenen Ollama-Modell -
# Qwen-Image bf16 braucht rund 61 GB vom gemeinsamen Speicher. Darum vorher entladen.
set -euo pipefail
COMFY="${COMFY:-$HOME/Apps/ComfyUI}"
if command -v ollama >/dev/null; then
    ollama ps 2>/dev/null | awk 'NR > 1 { print $1 }' | while read -r m; do
        echo "Ollama-Modell $m wird entladen"
        ollama stop "$m"
    done
fi
cd "$COMFY"
exec "$COMFY/venv/bin/python" main.py --listen 127.0.0.1 --port 8188 "$@"
