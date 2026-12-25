"""Abnahme PL0: jahreszeiten_vorlagen.py mit "hoehe" - Luft über der Figur für den erhobenen Arm.

Ohne die Angabe müssen Vorlage, Maske und Rahmen Bildpunkt für Bildpunkt wie vorher sein (Vergleich
mit dem Stand 03ef564), mit ihr steht die Figur in der verlangten Höhe auf demselben Fußpunkt.

    ~/Apps/ComfyUI/venv/bin/python tools/ollama-agent/checks/pl0_vorlagen.py
"""
import importlib.util
import json
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image

REPO = Path(__file__).resolve().parents[3]
SKRIPT = REPO / "tools" / "bilder" / "jahreszeiten_vorlagen.py"
CONTENT = REPO / "AgeOfEvolutions" / "AgeOfEvolutions.Core" / "Content"


def modul(pfad, name):
    spec = importlib.util.spec_from_file_location(name, pfad)
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m


def gleich(a, b):
    return np.array_equal(np.array(Image.open(a)), np.array(Image.open(b)))


fehler = []
with tempfile.TemporaryDirectory() as t:
    t = Path(t)
    alt_pfad = t / "alt.py"
    alt_pfad.write_text(subprocess.run(["git", "show", "03ef564:tools/bilder/jahreszeiten_vorlagen.py"], cwd=REPO,
                                       capture_output=True, text=True, check=True).stdout, encoding="utf-8")
    alt, neu = modul(alt_pfad, "alt"), modul(SKRIPT, "neu")
    (t / "a").mkdir(), (t / "n").mkdir()
    bild = CONTENT / "Einheiten" / "plaenkler_blau.png"
    for name, quelle, art in (("figur", bild, "figur"), ("eiche", next(CONTENT.glob("**/baum*.png"), bild), "krone")):
        ra = alt.vorlage_und_maske(quelle, (1024, 1024), t / "a", name, False, art)
        rn = neu.vorlage_und_maske(quelle, (1024, 1024), t / "n", name, False, art)
        if ra != rn:
            fehler.append(f"{name}: ohne hoehe anderer Rahmen {rn} statt {ra}")
        for datei in (t / "a").glob(f"{name}_*"):
            if not gleich(datei, t / "n" / datei.name):
                fehler.append(f"{datei.name}: ohne hoehe nicht mehr wie vorher")

    # mit hoehe: 217 Bildpunkte auf 651 (dreifach), unten bündig wie immer, in der Mitte
    rahmen, _ = neu.vorlage_und_maske(bild, (1024, 1024), t / "n", "hoch", False, "figur", hoehe=651)
    b = Image.open(bild)
    erwartet = [(1024 - 3 * b.width) // 2, 1024 - neu.RAND - 651, 3 * b.width, 651]
    if rahmen != erwartet:
        fehler.append(f"hoehe 651: Rahmen {rahmen}, erwartet {erwartet}")
    v = np.array(Image.open(t / "n" / "hoch_vorlage.png"))
    if (v[:erwartet[1]] != 255).any():
        fehler.append("hoehe 651: über der Figur ist nicht alles weiß")
    if (v[erwartet[1]:] != 255).sum() < 10000:
        fehler.append("hoehe 651: die Figur fehlt")

    # main reicht die Angabe aus bilder.json durch und trägt den Rahmen ein
    (t / "Content").mkdir()
    b.save(t / "Content" / "x.png")
    (t / "bilder.json").write_text(json.dumps({"g": {"groesse": [1024, 1024], "bilder": [
        {"name": "x", "sommer": "x.png", "maske_art": "figur", "hoehe": 651}]}}), encoding="utf-8")
    neu.HIER, neu.CONTENT = t, t / "Content"
    argv, sys.argv = sys.argv, ["jahreszeiten_vorlagen.py", "g"]
    neu.main()
    sys.argv = argv
    e = json.loads((t / "bilder.json").read_text(encoding="utf-8"))["g"]["bilder"][0]
    if e.get("ausschnitt") != erwartet:
        fehler.append(f"main: ausschnitt {e.get('ausschnitt')}, erwartet {erwartet}")
if "hoehe" not in (SKRIPT.read_text(encoding="utf-8").split('"""')[1]):
    fehler.append('die Beschreibung oben nennt "hoehe" nicht')

for f in fehler:
    print("FEHLER:", f)
if fehler:
    sys.exit(1)
print("ok: jahreszeiten_vorlagen.py mit hoehe; ohne sie wie vorher")
