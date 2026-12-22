"""Ägypten AD1/AD2: Fahnentuch und Türmitte der ägyptischen Gebäudebilder (2026-12-21).

FAHNEN: am Bild gemessen (größter kräftig blauer Fleck in <name>_blau.png, um 2 Pixel Kontur erweitert,
geprüft an Ansichten mit dem Rechteck); TUEREN: Türmitte als Anteil der Bildbreite, an einem Raster
abgelesen. Die Mühle heißt in den Tür-Tabellen wie in Europa "muehle_ohne" (DoorFraction schlägt dort nach),
im Fahnentuch "muehle" (das geladene Bild). Abgabestellen kommen nach DoorCenters, der Rest nach
DoorFractions - wie bei den europäischen Bildern.

    python3 tools/ollama-agent/vorbereitet/aegypten/daten.py            # AD1, AD2 in tasks.json
    python3 tools/ollama-agent/vorbereitet/aegypten/daten.py --nur-pruefen
"""
import json
import sys
from pathlib import Path

HIER = Path(__file__).resolve().parent
WURZEL = HIER.parents[3]
sys.path.insert(0, str(HIER.parent / "wuestentiere"))
import eintragen as wt  # noqa: E402

FAHNEN = {
    "dunkel/bergbaulager": (212, 8, 44, 41), "dunkel/haus": (203, 7, 51, 34),
    "dunkel/holzfaellerlager": (220, 18, 36, 29), "dunkel/kaserne": (325, 16, 59, 42),
    "dunkel/muehle": (199, 13, 38, 33), "dunkel/stadtzentrum": (317, 46, 39, 30),
    "feudal/bergbaulager": (214, 15, 42, 28), "feudal/haus": (220, 50, 36, 36),
    "feudal/holzfaellerlager": (218, 26, 38, 36), "feudal/kaserne": (307, 10, 43, 32),
    "feudal/markt": (446, 19, 65, 73), "feudal/muehle": (205, 45, 33, 24),
    "feudal/schiessstand": (334, 15, 50, 61), "feudal/schmiede": (315, 53, 69, 61),
    "feudal/stadtzentrum": (337, 54, 42, 29), "feudal/stall": (307, 14, 71, 40),
    "feudal/wachturm": (220, 167, 36, 26),
    "ritter/belagerungswerkstatt": (448, 16, 62, 41), "ritter/bergbaulager": (216, 15, 35, 26),
    "ritter/burg": (413, 48, 60, 47), "ritter/haus": (231, 78, 25, 26),
    "ritter/holzfaellerlager": (223, 76, 33, 32), "ritter/kaserne": (344, 120, 40, 38),
    "ritter/kloster": (315, 26, 61, 40), "ritter/markt": (442, 42, 67, 71),
    "ritter/muehle": (228, 27, 28, 28), "ritter/schiessstand": (347, 164, 37, 47),
    "ritter/schmiede": (337, 120, 46, 41), "ritter/stadtzentrum": (330, 15, 54, 34),
    "ritter/stall": (299, 19, 53, 36), "ritter/universitaet": (455, 155, 57, 32),
    "ritter/wachturm": (213, 94, 41, 26),
    "imperial/belagerungswerkstatt": (420, 285, 65, 48), "imperial/bergbaulager": (220, 51, 36, 35),
    "imperial/burg": (397, 23, 107, 67), "imperial/haus": (223, 11, 33, 29),
    "imperial/holzfaellerlager": (229, 20, 27, 29), "imperial/kaserne": (344, 113, 40, 42),
    "imperial/kloster": (270, 46, 38, 30), "imperial/markt": (455, 76, 57, 50),
    "imperial/muehle": (216, 75, 40, 24), "imperial/schiessstand": (333, 81, 51, 52),
    "imperial/schmiede": (338, 130, 46, 67), "imperial/stadtzentrum": (332, 34, 50, 51),
    "imperial/stall": (346, 103, 38, 31), "imperial/universitaet": (460, 194, 52, 67),
    "imperial/wachturm": (224, 119, 32, 36), "imperial/wunder": (275, 358, 59, 43),
}

ABGABE = ("stadtzentrum", "muehle_ohne", "holzfaellerlager", "bergbaulager")
TUEREN = {
    "dunkel": {"stadtzentrum": 0.27, "muehle_ohne": 0.34, "holzfaellerlager": 0.31, "bergbaulager": 0.27,
               "haus": 0.26, "kaserne": 0.36},
    "feudal": {"stadtzentrum": 0.26, "muehle_ohne": 0.28, "holzfaellerlager": 0.40, "bergbaulager": 0.30,
               "haus": 0.26, "kaserne": 0.33, "markt": 0.36, "schiessstand": 0.28, "schmiede": 0.27,
               "stall": 0.31, "wachturm": 0.19},
    "ritter": {"stadtzentrum": 0.36, "muehle_ohne": 0.31, "holzfaellerlager": 0.35, "bergbaulager": 0.40,
               "haus": 0.31, "kaserne": 0.28, "markt": 0.33, "schiessstand": 0.40, "schmiede": 0.25,
               "stall": 0.41, "universitaet": 0.36, "kloster": 0.31, "burg": 0.28,
               "belagerungswerkstatt": 0.34, "wachturm": 0.25},
    "imperial": {"stadtzentrum": 0.40, "muehle_ohne": 0.60, "holzfaellerlager": 0.31, "bergbaulager": 0.33,
                 "haus": 0.37, "kaserne": 0.43, "markt": 0.33, "schiessstand": 0.40, "schmiede": 0.29,
                 "stall": 0.38, "universitaet": 0.36, "kloster": 0.37, "burg": 0.32,
                 "belagerungswerkstatt": 0.28, "wachturm": 0.27, "wunder": 0.40},
}

CORE = wt.CORE + "Screens/"


def fahnen_zeilen():
    return "".join(f'        ["Gebaeude/aegypten/{k}"] = new({x}, {y}, {w}, {h}),\n'
                   for k, (x, y, w, h) in FAHNEN.items())


def tuer_zeilen(abgabe):
    zeilen = ""
    for zeit, werte in TUEREN.items():
        for name, wert in werte.items():
            if (name in ABGABE) == abgabe:
                zeilen += f'        ["Gebaeude/aegypten/{zeit}/{name}"] = {wert:.2f}f,\n'
    return zeilen


def eintraege():
    """Alle erwarteten Zeilen je Datei (für die Abnahme checks/aegypten_daten.py)."""
    return {CORE + "RTSGameplayScreen.Laden.cs": fahnen_zeilen().splitlines(),
            CORE + "RTSGameplayScreen.TuerLage.cs": (tuer_zeilen(True) + tuer_zeilen(False)).splitlines()}


AD1 = [(
    '        ["Gebaeude/imperial/hafen"] = new(334, 25, 48, 30),\n    };\n',
    '        ["Gebaeude/imperial/hafen"] = new(334, 25, 48, 30),\n'
    '        // Ägypten (AG, 2026-12-21): am Bild gemessen - größter kräftig blauer Fleck, um die Kontur erweitert\n'
    + fahnen_zeilen() + '    };\n')]

AD2 = [
    ('        ["Gebaeude/imperial/bergbaulager"] = 0.30f,\n    };\n',
     '        ["Gebaeude/imperial/bergbaulager"] = 0.30f,\n'
     '        // Ägypten (AG, 2026-12-21): Abgabestellen, am Raster abgelesen; die Mühle ist der Kornspeicher\n'
     + tuer_zeilen(True) + '    };\n'),
    ('        ["Gebaeude/imperial/wachturm"] = 0.48f,\n    };\n',
     '        ["Gebaeude/imperial/wachturm"] = 0.48f,\n'
     '        // Ägypten (AG, 2026-12-21): am Raster abgelesen\n'
     + tuer_zeilen(False) + '    };\n'),
]

PRUEFUNG = "python3 tools/ollama-agent/checks/aegypten_daten.py"
ABLAUF = "dotnet run --project tools/spielablauf -- tuer tuerweg gebaeudewege"


def alle():
    t1 = wt.auftrag("AD1", "Fahnentuch der ägyptischen Gebäudebilder (RTSGameplayScreen.Laden.cs)",
                    [(CORE + "RTSGameplayScreen.Laden.cs", AD1)], [wt.BAU, PRUEFUNG + " fahnen"])
    t2 = wt.auftrag("AD2", "Türmitte der ägyptischen Gebäudebilder (RTSGameplayScreen.TuerLage.cs)",
                    [(CORE + "RTSGameplayScreen.TuerLage.cs", AD2)], [wt.BAU, PRUEFUNG, ABLAUF])
    for t in (t1, t2):
        t["title"] = t["title"].replace("Wüstentiere: ", "Ägypten: ")
    return [t1, t2]


if __name__ == "__main__":
    neu = alle()
    if "--nur-pruefen" in sys.argv:
        for t in neu:
            print(t["id"], len(t["prompt"]), "Zeichen", t["verify"])
        sys.exit(0)
    pfad = WURZEL / "tools/ollama-agent/tasks.json"
    daten = json.loads(pfad.read_text(encoding="utf-8"))
    daten["tasks"] = [t for t in daten["tasks"] if t["id"] not in ("AD1", "AD2")] + neu
    pfad.write_text(json.dumps(daten, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("eingetragen:", ", ".join(t["id"] for t in neu))
