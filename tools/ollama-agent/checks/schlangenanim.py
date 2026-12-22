"""Abnahme WT8: tools/bilder/schlangenanim.py an einer künstlichen Schlange.

Malt eine waagerechte Schlange (Band mit Kopf rechts) und ihr Angriffsbild in einen Scratch-Ordner,
lässt schlangenanim.py darauf laufen und prüft: acht Kriech- und acht Angriffsphasen in der richtigen
Größe, keine Löcher, ruhiger Kopf, eine Welle nach dem Vertrag, Vorstoß und Rückzug im Angriff, ein
festes Rechteck über alle Angriffsbilder (Eckpixel) und die gedruckte Zielbreite.
Aufruf aus dem Wurzelordner mit der Python von ComfyUI:
    ~/Apps/ComfyUI/venv/bin/python tools/ollama-agent/checks/schlangenanim.py
"""
import json
import math
import re
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

WURZEL = Path(__file__).resolve().parents[3]
SKRIPT = WURZEL / "tools/bilder/schlangenanim.py"
RAND, GROESSE = 220, 1024
fehler = []


def soll(bed, text):
    if not bed:
        fehler.append(text)


def streifen(x):
    """Farbe der Spalte x: Querbänder alle 25 Pixel (prüft, dass die Farben beim Biegen bleiben)."""
    return (150, 120, 60) if (x // 25) % 2 else (90, 60, 30)


def schlange(maul=False):
    # Wie die Freisteller aus qwen_image.py: fast alles knapp unter voller Deckkraft (250), nur das Auge
    # deckt ganz - eine Ladefunktion, die nur Deckkraft 255 als deckend nimmt, färbte alles in Augenfarbe
    b = Image.new("RGBA", (GROESSE, GROESSE), (0, 0, 0, 0))
    z = ImageDraw.Draw(b)
    for x in range(150, 860):
        dicke = 10 + 30 * min(1.0, (x - 150) / 300)          # Schwanz spitz, Körper 40 dick
        z.line([(x, 600 - dicke / 2), (x, 600 + dicke / 2)], fill=streifen(x) + (250,))
    z.ellipse([840, 570, 905, 630], fill=(130, 100, 50, 250))
    z.ellipse([878, 584, 884, 590], fill=(250, 250, 250, 255))
    if maul:
        z.polygon([(880, 600), (905, 590), (905, 612)], fill=(200, 40, 40, 250))
    return b


def spaltenfarben(a, x0, x1):
    """Mittlere Farbe je Spalte x0..x1-1 über die deckenden Pixel (NaN ohne)."""
    deck = a[:, x0:x1, 3] > 128
    n = deck.sum(axis=0)
    with np.errstate(invalid="ignore", divide="ignore"):
        return np.stack([np.where(n > 0, (a[:, x0:x1, k] * deck).sum(axis=0) / n, np.nan) for k in range(3)], axis=1)


def schwerpunkte(a):
    """Je Spalte die mittlere Zeile der deckenden Pixel (NaN ohne)."""
    deck = a[:, :, 3] > 128
    ys = np.arange(a.shape[0])[:, None]
    n = deck.sum(axis=0)
    with np.errstate(invalid="ignore", divide="ignore"):
        return np.where(n > 0, (deck * ys).sum(axis=0) / n, np.nan)


def glatt(t):
    t = np.clip(t, 0.0, 1.0)
    return t * t * (3 - 2 * t)


with tempfile.TemporaryDirectory() as tmp:
    tmp = Path(tmp)
    (tmp / "tiere").mkdir()
    (tmp / "tiere_lauf").mkdir()
    schlange().save(tmp / "tiere/s.png")
    schlange(True).save(tmp / "tiere_lauf/s_angriff.png")
    cfg = {"bild": "tiere/s.png", "angriff_bild": "tiere_lauf/s_angriff.png", "kopf": 0.25, "welle": 0.8,
           "hub": 14, "vorn": 0.45, "zielbreite": 256,
           "angriff": [[-40, -20, "stand"], [-60, -40, "stand"], [-30, -70, "angriff"], [90, -30, "angriff"],
                       [110, -10, "angriff"], [60, 0, "stand"], [25, 0, "stand"], [8, 0, "stand"]]}
    (tmp / "s.json").write_text(json.dumps({"_hinweis": "Probe", "probe": cfg}), encoding="utf-8")
    lauf = subprocess.run([sys.executable, str(SKRIPT), "--json", str(tmp / "s.json"), "--aus", str(tmp)],
                          capture_output=True, text=True, timeout=600)
    print(lauf.stdout[-2000:], lauf.stderr[-3000:])
    if lauf.returncode != 0:
        print("FEHLER: schlangenanim.py endete mit", lauf.returncode)
        sys.exit(1)
    ziel = tmp / "schlangenanim"

    # Kriechen ----------------------------------------------------------------------
    stand = np.array(schlange())
    s_stand = schwerpunkte(stand)
    deck_stand = (stand[:, :, 3] > 128).sum()
    x0, x1 = 150, 905                                     # sichtbares Rechteck der Probe (x1 ausschließlich 906)
    laenge = (x1 + 1 - 1) - x0
    xs = np.arange(GROESSE)
    s = (x1 - xs) / laenge
    h = glatt((s - 0.125) / 0.125)
    korr = []
    for p in range(8):
        f = ziel / f"probe_lauf{p + 1}_1.png"
        if not f.exists():
            fehler.append(f"{f.name} fehlt")
            continue
        b = Image.open(f).convert("RGBA")
        soll(b.size == (GROESSE, GROESSE), f"{f.name}: Größe {b.size}, erwartet 1024 x 1024")
        a = np.array(b)
        deck = (a[:, :, 3] > 128).sum()
        soll(abs(deck - deck_stand) <= 0.06 * deck_stand, f"{f.name}: {deck} deckende Pixel, Standbild {deck_stand} (Löcher?)")
        fs, fl = spaltenfarben(stand, 170, 840), spaltenfarben(a, 170, 840)
        ok_f = np.isfinite(fs).all(axis=1) & np.isfinite(fl).all(axis=1)
        abw = float(np.abs(fs[ok_f] - fl[ok_f]).mean()) if ok_f.any() else 99
        soll(abw < 8, f"{f.name}: die Farben der Bänder weichen im Mittel um {abw:.1f} ab (erwartet < 8 - Farben verschmiert?)")
        d = schwerpunkte(a) - s_stand
        kopf = np.nanmax(np.abs(d[860:900])) if np.isfinite(d[860:900]).any() else 99
        soll(kopf < 2.0, f"{f.name}: der Kopf wandert um {kopf:.1f} px, erwartet ruhig (< 2)")
        erwartet = 14 * h * np.sin(2 * math.pi * (s / 0.8 - p / 8))
        teil = slice(170, 700)
        ok = np.isfinite(d[teil])
        if ok.sum() > 100 and np.std(erwartet[teil][ok]) > 1:
            korr.append(float(np.corrcoef(d[teil][ok], erwartet[teil][ok])[0, 1]))
    soll(len(korr) == 8 and min(korr) > 0.9, f"Kriechwelle folgt dem Vertrag nicht (Korrelation je Phase {['%.2f' % k for k in korr]})")

    # Angriff -----------------------------------------------------------------------
    rechts_stand = 905 + RAND
    boxen, rechts = [], []
    for p in range(8):
        f = ziel / f"probe_angriff{p + 1}_1.png"
        if not f.exists():
            fehler.append(f"{f.name} fehlt")
            continue
        a = np.array(Image.open(f).convert("RGBA"))
        soll(a.shape[:2] == (GROESSE + 2 * RAND, GROESSE + 2 * RAND), f"{f.name}: Größe {a.shape[1]} x {a.shape[0]}, erwartet 1464 x 1464")
        boxen.append(Image.fromarray(((a[:, :, 3] > 8) * 255).astype(np.uint8)).getbbox())
        deckend = np.where((a[:, :, 3] > 128).any(axis=0))[0]
        rechts.append(int(deckend.max()) if len(deckend) else -1)
    if len(boxen) == 8:
        soll(len(set(boxen)) == 1, f"die Angriffsbilder haben verschiedene Rechtecke {sorted(set(boxen))} - Eckpixel fehlen?")
        soll(rechts[3] >= rechts_stand + 60, f"Phase 4 (dx +90): rechte Kante {rechts[3]}, erwartet ≥ {rechts_stand + 60}")
        soll(rechts[1] <= rechts_stand - 40, f"Phase 2 (dx -60): rechte Kante {rechts[1]}, erwartet ≤ {rechts_stand - 40}")
        r = boxen[0]
        soll(r[3] == 630 + 1 + RAND or r[3] >= 600 + RAND, f"Unterkante der Angriffsleinwand {r[3]} liegt nicht unter der Figur")
    m = re.search(r"zielbreite (\d+)", lauf.stdout)
    soll(m is not None and int(m.group(1)) > 256, f"keine passende zielbreite in der Ausgabe ({m.group(0) if m else '-'})")

if fehler:
    print("FEHLER:\n  " + "\n  ".join(fehler))
    sys.exit(1)
print("schlangenanim: alles stimmt")
