"""Abnahme SL0: schlag.py kann je Phase ein anderes Standbild ("bild"), Arm und Waffe als Ganzes
verschieben ("versatz") und einen festen Zuschnitt ("zuschnitt") - für den Schuss der Armbrust (F14).

Gerechnet wird an gemalten Testfiguren in einem eigenen Ordner, die Rohbilder des Projekts braucht es
nicht. Ohne die neuen Angaben müssen dieselben Bilder herauskommen wie mit der Fassung davor
(Commit 018744f). Braucht numpy, scipy und Pillow:

    ~/Apps/ComfyUI/venv/bin/python tools/ollama-agent/checks/sl0_schlag.py
"""
import copy
import importlib.util
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

WURZEL = Path(__file__).resolve().parents[3]
VORHER = "018744f"
fehler = []


def modul(name, pfad, ausgabe):
    spez = importlib.util.spec_from_file_location(name, pfad)
    m = importlib.util.module_from_spec(spez)
    spez.loader.exec_module(m)
    m.AUSGABE = ausgabe
    return m


def figur_malen(arm, bolzen):
    b = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    z = ImageDraw.Draw(b)
    z.ellipse((400, 80, 520, 220), fill=(220, 170, 130, 255))
    z.rectangle((380, 220, 540, 620), fill=(40, 90, 200, 255))
    z.rectangle((400, 620, 520, 960), fill=(90, 60, 30, 255))
    if arm:
        z.rectangle((420, 300, 800, 340), fill=(150, 90, 40, 255))
        if bolzen:
            z.rectangle((560, 280, 880, 299), fill=(200, 200, 210, 255))
    return b


CFG = {
    "bild": "voll.png", "rumpf_bild": "rumpf.png", "figur": "test", "zuschnitt": [380, 80, 900, 960],
    "arm": {"schulter": [430, 320], "ellbogen": [600, 320], "hand": [790, 320]},
    "oberarm_breite": 40, "unterarm_breite": 60, "arm_differenz": 40, "waffe": [[560, 290, 880, 290, 24]],
    "kopf": [460, 150, 60, 70], "schulterkappe": [430, 240, 10, 10], "schulter_schnitt": 300,
    "verlaengerung": 1, "huefte": [460, 620],
    "phasen": [{"oberarm": 0, "unterarm": 0}, {"oberarm": -25, "unterarm": 10, "rumpf": 4},
               {"oberarm": 60, "unterarm": -20, "hinter_kopf": True}],
}

with tempfile.TemporaryDirectory() as tmp:
    tmp = Path(tmp)
    alt_datei = tmp / "schlag_alt.py"
    alt_datei.write_bytes(subprocess.run(["git", "show", f"{VORHER}:tools/bilder/schlag.py"], cwd=WURZEL,
                                         check=True, capture_output=True).stdout)
    figur_malen(True, True).save(tmp / "voll.png")
    figur_malen(True, False).save(tmp / "leer.png")
    figur_malen(False, False).save(tmp / "rumpf.png")
    alt, neu = modul("schlag_alt", alt_datei, tmp / "a"), modul("schlag_neu", WURZEL / "tools/bilder/schlag.py", tmp / "n")
    for ordner in ("a", "n"):
        (tmp / ordner).mkdir()
        for name in ("voll.png", "leer.png", "rumpf.png"):
            (tmp / ordner / name).write_bytes((tmp / name).read_bytes())
    alt.zuschnitt = lambda figur: tuple(CFG["zuschnitt"])

    def verboten(figur):
        raise AssertionError("zuschnitt() gerufen, obwohl cfg['zuschnitt'] vorgegeben ist")

    neu.zuschnitt = verboten

    def lauf(m, cfg, name="test"):
        m.figur(name, copy.deepcopy(cfg))
        ordner = m.AUSGABE / "schlag"
        return [np.array(Image.open(ordner / f"{name}_schlag{n + 1}_1.png")) for n in range(len(cfg["phasen"]))]

    # 1. Ohne neue Angaben: Pixel für Pixel dasselbe
    for n, (a, b) in enumerate(zip(lauf(alt, CFG), lauf(neu, CFG))):
        if a.shape != b.shape or (a != b).any():
            fehler.append(f"Phase {n + 1} sieht ohne neue Angaben anders aus als vorher")

    # 2. "bild" je Phase: diese Phase wie ein Lauf mit dem anderen Standbild, die übrigen unverändert.
    # Leinwand und Eckpixel hängen an allen Phasen - verglichen wird deshalb nur das deutlich Deckende
    def deckend(b):
        b = b.copy()
        b[b[:, :, 3] <= 9] = 0
        return b

    cfg = copy.deepcopy(CFG)
    cfg["phasen"][1]["bild"] = "leer.png"
    gemischt, voll = lauf(neu, cfg), lauf(neu, CFG)
    leer = lauf(neu, {**CFG, "bild": "leer.png"})
    for n, soll in enumerate((voll[0], leer[1], voll[2])):
        if (deckend(gemischt[n]) != deckend(soll)).any():
            fehler.append(f"'bild' in Phase 2: Phase {n + 1} stimmt nicht")
    if (deckend(voll[1]) == deckend(leer[1])).all():
        fehler.append("die Testfiguren mit und ohne Bolzen sind gleich - die Prüfung prüft nichts")

    # 3. "versatz": Arm und Waffe wandern um genau so viele Pixel, der Körper bleibt
    cfg = copy.deepcopy(CFG)
    cfg["phasen"] = [{"oberarm": 0, "unterarm": 0}, {"oberarm": 0, "unterarm": 0, "versatz": [-30, 12]}]
    ruhe, schub = lauf(neu, cfg)
    r = neu.RAND
    rechts = (slice(r + 240, r + 420), slice(r + 600, r + 950))       # nur Arm und Waffe vor dem Hintergrund
    verschoben = (slice(r + 252, r + 432), slice(r + 570, r + 920))
    if (deckend(ruhe)[rechts] != deckend(schub)[verschoben]).any():
        fehler.append("'versatz' verschiebt Arm und Waffe nicht um genau [-30, 12]")
    if (ruhe[r + 640:] != schub[r + 640:]).any() or (ruhe[:r + 220] != schub[:r + 220])[:, r + 390:r + 530].any():
        fehler.append("'versatz' bewegt auch den Körper")

for f in fehler:
    print("FEHLER:", f)
print("ok: schlag.py mit bild, versatz und zuschnitt; ohne sie wie vorher" if not fehler else f"{len(fehler)} Fehler")
sys.exit(1 if fehler else 0)
