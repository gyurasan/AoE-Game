"""Macht aus den Rohlingen der Gruppen leiste_borte und leiste_wappen (bilder.json) die Zierde der oberen Leiste
(Nutzer 2026-12-23: „dezent sieht gut aus“): Content/Leiste/borte_<land>.png und wappen_<land>.png.

Die Borte wird nahtlos, indem ein Stück zwischen zwei möglichst spiegelgleichen Stellen des Musters und sein
Spiegelbild aneinandergesetzt werden; ungleiches Licht entlang des Bands wird vorher ausgeglichen. Beide Bilder sind
doppelt so groß wie im Spiel (Borte 18, Wappen 95 Punkte hoch).

Aufruf: ~/Apps/ComfyUI/venv/bin/python tools/bilder/leiste_zuschnitt.py [Zielordner]
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

HIER = Path(__file__).resolve().parent
ZIEL = HIER.parents[1] / "AgeOfEvolutions" / "AgeOfEvolutions.Core" / "Content" / "Leiste"
# Land: Borte, Wappen, so viele Zeilen oben am Wappen weg (der Skarabäus hat dort ein zweites Zierband)
WAHL = {
    "europa": ("borte_europa_15001", "wappen_europa_15101", 0),
    "aegypten": ("borte_aegypten_15012", "wappen_aegypten_15111", 195),
    "wiking": ("borte_wiking_15021", "wappen_wiking_15121", 0),
}
BORTE_HOCH, WAPPEN_HOCH = 36, 190


def borte(pfad: Path) -> Image.Image:
    bild = np.asarray(Image.open(pfad).convert("RGBA")).astype(float)
    zeilen = np.where((bild[:, :, 3] > 128).mean(1) > 0.8)[0]
    a = bild[zeilen[0] + 3:zeilen[-1] - 2, :, :3]
    # Licht entlang des Bands ausgleichen: Spaltenmittel, breit geglättet
    b = a.shape[1]
    hell = np.pad(a.mean((0, 2)), 200, mode="reflect")
    glatt = np.convolve(hell, np.ones(401) / 401, mode="valid")[:b]
    a = np.clip(a * (glatt.mean() / glatt)[None, :, None], 0, 255)
    # Wie ungleich sind links und rechts einer Spalte? Die beiden besten Stellen mit genug Abstand
    r = 60
    fehler = {x: np.abs(a[:, x - r:x] - a[:, x:x + r][:, ::-1]).mean() for x in range(r + 20, b - r - 20)}
    x0, x1 = min(((p, q) for p in fehler if p < b // 2 for q in range(p + 350, b - r - 20, 1)),
                 key=lambda s: fehler[s[0]] + fehler[s[1]])
    print(f"{pfad.stem}: Spalten {x0} bis {x1}, Ungleichheit {fehler[x0]:.1f} und {fehler[x1]:.1f}")
    stueck = a[:, x0:x1]
    band = Image.fromarray(np.concatenate([stueck, stueck[:, ::-1]], 1).round().astype(np.uint8))
    breite = max(1, round(band.width * BORTE_HOCH / band.height / 4)) * 4
    return band.resize((breite, BORTE_HOCH), Image.LANCZOS)


def wappen(pfad: Path, oben: int) -> Image.Image:
    bild = Image.open(pfad).convert("RGBA")
    bild = bild.crop((0, oben, bild.width, bild.height))
    bild = bild.crop(bild.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox())
    breite = max(1, round(bild.width * WAPPEN_HOCH / bild.height / 2)) * 2
    # Vormultipliziert verkleinern, sonst säumt das Weiß des Grunds den Rand
    f = np.asarray(bild).astype(np.float32)
    f[:, :, :3] *= f[:, :, 3:] / 255
    klein = np.stack([np.asarray(Image.fromarray(f[:, :, k]).resize((breite, WAPPEN_HOCH), Image.LANCZOS))
                      for k in range(4)], 2)
    alpha = np.clip(klein[:, :, 3:], 0, 255)
    klein[:, :, :3] = np.where(alpha > 1, klein[:, :, :3] * 255 / np.maximum(alpha, 1), 0)
    klein[:, :, 3:] = alpha
    return Image.fromarray(np.clip(klein, 0, 255).round().astype(np.uint8), "RGBA")


def main():
    ziel = Path(sys.argv[1]) if len(sys.argv) > 1 else ZIEL
    ziel.mkdir(parents=True, exist_ok=True)
    for land, (b, w, oben) in WAHL.items():
        borte(HIER / "ausgabe" / "leiste_borte" / f"{b}.png").save(ziel / f"borte_{land}.png")
        wappen(HIER / "ausgabe" / "leiste_wappen" / f"{w}.png", oben).save(ziel / f"wappen_{land}.png")


if __name__ == "__main__":
    main()
