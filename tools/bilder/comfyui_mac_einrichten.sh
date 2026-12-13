#!/bin/zsh
# Richtet ComfyUI mit Qwen-Image-2512 auf einem Mac mit Apple Silicon ein (JZ0).
#
#   tools/bilder/comfyui_mac_einrichten.sh            # alles, was fehlt
#
# Ergebnis: ~/Apps/ComfyUI mit eigener venv (Python 3.13, PyTorch mit MPS),
# dem Zusatzknoten ComfyUI-GGUF (für spätere GGUF-Modelle) und den Modellen
# unter genau den Namen, die qwen_image.py auf dem Mac erwartet (MODELLE_MAC
# dort). Schon vorhandene Dateien werden übersprungen, abgebrochene Downloads
# fortgesetzt.
#
# Modelle in bf16: MPS rechnet kein float8, die fp8-Dateien aus Windows laufen
# hier nicht. bf16 ist die volle Qualität (Wunsch des Nutzers 2026-12-13: „nihm
# das grössere model für bessere qualität“). Speicher: Bildmodell 41 GB +
# Text-Encoder 17 GB + Rechnen ~3 GB = ~61 GB von 96 GB - neben einem geladenen
# Ollama-Modell (qwen4:35b, 36 GB) wird es eng, dann lagert macOS aus.
set -euo pipefail

COMFY="${COMFY:-$HOME/Apps/ComfyUI}"
PY=/opt/homebrew/bin/python3.13

if [[ ! -x $PY ]]; then
    echo "== Python 3.13 über Homebrew"
    brew install python@3.13
fi

if [[ ! -d $COMFY ]]; then
    echo "== ComfyUI klonen"
    mkdir -p "${COMFY:h}"
    git clone --depth 1 https://github.com/comfyanonymous/ComfyUI.git "$COMFY"
fi
if [[ ! -d $COMFY/custom_nodes/ComfyUI-GGUF ]]; then
    git clone --depth 1 https://github.com/city96/ComfyUI-GGUF.git "$COMFY/custom_nodes/ComfyUI-GGUF"
fi

if [[ ! -x $COMFY/venv/bin/python ]]; then
    echo "== venv"
    $PY -m venv "$COMFY/venv"
fi
VPY=$COMFY/venv/bin/python
echo "== Pakete"
$VPY -m pip install --upgrade pip -q
$VPY -m pip install torch torchvision torchaudio -q
$VPY -m pip install -r "$COMFY/requirements.txt" -q
$VPY -m pip install -r "$COMFY/custom_nodes/ComfyUI-GGUF/requirements.txt" -q
$VPY -m pip install numpy pillow -q    # für naht.py, uebernehmen.py und Co.
$VPY -c "import torch; print('torch', torch.__version__, 'MPS', torch.backends.mps.is_available())"

# Download mit Fortsetzen; erst als .part, damit eine halbe Datei nie als fertig gilt
hole() {   # hole <url> <ziel>
    local url=$1 ziel=$2
    if [[ -f $ziel ]]; then echo "vorhanden: ${ziel:t}"; return; fi
    mkdir -p "${ziel:h}"
    echo "== lade ${ziel:t}"
    curl -L --fail --retry 5 --retry-delay 10 -C - -o "$ziel.part" "$url"
    mv "$ziel.part" "$ziel"
}
HF=https://huggingface.co
hole $HF/Comfy-Org/Qwen-Image/resolve/main/split_files/diffusion_models/qwen_image_2512_bf16.safetensors \
     "$COMFY/models/diffusion_models/qwen_image_2512_bf16.safetensors"
hole $HF/Comfy-Org/Qwen-Image/resolve/main/split_files/text_encoders/qwen_2.5_vl_7b.safetensors \
     "$COMFY/models/text_encoders/qwen_2.5_vl_7b.safetensors"
hole $HF/Comfy-Org/Qwen-Image/resolve/main/split_files/vae/qwen_image_vae.safetensors \
     "$COMFY/models/vae/qwen_image_vae.safetensors"
hole $HF/Comfy-Org/BiRefNet/resolve/main/background_removal/birefnet.safetensors \
     "$COMFY/models/background_removal/birefnet.safetensors"
echo "== fertig"
