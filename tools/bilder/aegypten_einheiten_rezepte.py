"""Trägt die Probe der ägyptischen Einheiten (Nutzer 2026-12-22: „die gebäude sind zwar egyptisch aber die
Soldaten und dorfbewohner sehen nicht so aus“) als Gruppe aeg_einheiten_probe in bilder.json ein - eine
vorhandene Gruppe gleichen Namens wird ersetzt, alle anderen Gruppen bleiben unverändert.
Umgekleidet wie die Winterkleidung: das Bild aus Content ("sommer") per Inpainting neu gekleidet, Vorlage und
Figurmaske aus jahreszeiten_vorlagen.py, Haltung und Fuß bleiben. Vier Stufen der Dorfbewohner (gewählt
2026-12-22): schlichter Leinenschurz, Kopftuch, farbige Kleidung, Gold und Schmuck. Die Probe vergleicht die
Stärken 0,62, 0,75 und 0,85; noch kein ziel - erst nach der Abnahme.

Aufruf: python3 tools/bilder/aegypten_einheiten_rezepte.py [datei]   (ohne datei: tools/bilder/bilder.json)
danach: ~/Apps/ComfyUI/venv/bin/python tools/bilder/jahreszeiten_vorlagen.py aeg_einheiten_probe --pruefen
        ~/Apps/ComfyUI/venv/bin/python tools/bilder/qwen_image.py aeg_einheiten_probe
"""
import json
import sys
from pathlib import Path

HIER = Path(__file__).resolve().parent
DATEI = HIER / "bilder.json"
GRUPPE = "aeg_einheiten_probe"

HINWEIS = ("Probe ägyptische Einheiten (Nutzer 2026-12-22): die Bilder aus Content per Inpainting ägyptisch "
           "gekleidet wie die Winterkleidung, Vorlage und Figurmaske aus jahreszeiten_vorlagen.py. Stärken 0,62, "
           "0,75 und 0,85 im Vergleich. Noch kein ziel - erst nach der Abnahme.")
STIL = ("Game character sprite for a top-down 2D strategy game, three-quarter view from the front, full body from "
        "head to feet, detailed 16-bit pixel art, crisp pixels, warm colors of ancient Egypt, soft light from the "
        "upper left. One single character centered, fully visible, isolated on a plain white background, no shadow "
        "on the background, no text.")
NEGATIV = ("text, letters, logo, watermark, frame, border, multiple characters, crowd, building, landscape, scenery, "
           "cut off feet, cropped, blurry, photo, 3d render, medieval clothing, european clothing, trousers, hose, "
           "straw hat, felt hat, hood, cloak, fur, boots, chain mail, iron helmet, snow, red clothing, red tunic")
GLEICH = " Exactly the same pose, same size and same position as before."
ARBEIT = [1104, 1216]   # Leinwand der Arbeitsbilder (wie jz_winterkleidung_arbeit)

DORF = "An ancient Egyptian peasant villager with sun-tanned skin and short black hair, friendly face, {kleidung}, {haltung}"
KLEIDUNG = {
    "dunkel": ("a plain knee-length white linen kilt with a broad bright blue waist sash, a bright blue linen cloth "
               "slung over one shoulder and across the chest, bare arms, simple reed sandals"),
    "feudal": ("a bright blue and white striped linen headcloth that covers the head and falls behind the shoulders, "
               "a bright blue linen cloth slung over one shoulder and across the chest, a white linen kilt with a "
               "bright blue waist sash, bare arms, leather sandals"),
    "ritter": ("a white linen headcloth with bright blue stripes, a short-sleeved bright blue linen tunic reaching to "
               "the knees, a broad collar of turquoise and blue beads, a white cloth sash, leather sandals"),
    "imperial": ("a bright blue and gold striped headcloth held by a thin gold band, a finely pleated bright blue linen "
                 "tunic, a broad collar of gold and blue beads, golden arm rings and bracelets, gilded leather sandals"),
}
STAND = ("walking pose turned slightly to the right, his right hand raised to the shoulder and clenched into an empty "
         "fist, holding nothing.")
HOLZ = ("he chops wood with a long wooden woodcutter's axe with a bronze blade that he grips firmly with both hands, "
        "both arms attached to his shoulders.")
MILIZ = ("An ancient Egyptian foot soldier with sun-tanned skin, determined face, a bright blue and white striped linen "
         "headcloth, a bright blue padded linen corselet over the chest, a white linen kilt with a bright blue belt, "
         "leather sandals, a short bronze sword in his right hand and a round wooden shield painted bright blue on his "
         "left arm, standing pose turned slightly to the right.")
MOENCH = ("An ancient Egyptian temple priest with a shaved head, a long white linen robe reaching just below his knees, "
          "a bright blue sash across the chest and a bright blue linen cloth over the shoulders, bare shins and leather "
          "sandals, a tall plain wooden staff in his right hand, calm kind face, walking pose turned to the right.")

# (name, seed, sommer, staerke, prompt ohne GLEICH, groesse oder None)
PROBE = [
    ("aeg_dorfbewohner_s62", 23001, "Einheiten/dorfbewohner_blau.png", 0.62,
     DORF.format(kleidung=KLEIDUNG["dunkel"], haltung=STAND), None),
    ("aeg_dorfbewohner_s75", 23001, "Einheiten/dorfbewohner_blau.png", 0.75,
     DORF.format(kleidung=KLEIDUNG["dunkel"], haltung=STAND), None),
    ("aeg_dorfbewohner_s85", 23001, "Einheiten/dorfbewohner_blau.png", 0.85,
     DORF.format(kleidung=KLEIDUNG["dunkel"], haltung=STAND), None),
    ("aeg_feudal_dorfbewohner", 23002, "Einheiten/feudal/dorfbewohner_blau.png", 0.75,
     DORF.format(kleidung=KLEIDUNG["feudal"], haltung=STAND), None),
    ("aeg_ritter_dorfbewohner", 23003, "Einheiten/ritter/dorfbewohner_blau.png", 0.75,
     DORF.format(kleidung=KLEIDUNG["ritter"], haltung=STAND), None),
    ("aeg_imperial_dorfbewohner", 23004, "Einheiten/imperial/dorfbewohner_blau.png", 0.75,
     DORF.format(kleidung=KLEIDUNG["imperial"], haltung=STAND), None),
    ("aeg_dorfbewohner_holz1", 23005, "Einheiten/dorfbewohner_holz1_blau.png", 0.75,
     DORF.format(kleidung=KLEIDUNG["dunkel"], haltung=HOLZ), ARBEIT),
    ("aeg_dorfbewohner_holz2", 23005, "Einheiten/dorfbewohner_holz2_blau.png", 0.75,
     DORF.format(kleidung=KLEIDUNG["dunkel"], haltung=HOLZ), ARBEIT),
    ("aeg_miliz_s62", 23006, "Einheiten/miliz_blau.png", 0.62, MILIZ, None),
    ("aeg_miliz_s75", 23006, "Einheiten/miliz_blau.png", 0.75, MILIZ, None),
    ("aeg_moench", 23007, "Einheiten/moench_blau.png", 0.75, MOENCH, None),
]


def eintrag(name: str, seed: int, sommer: str, staerke: float, prompt: str, groesse) -> dict:
    """VERTRAG: ein Eintrag für bilder.json, ein dict mit genau diesen Schlüsseln in dieser Reihenfolge:
    "name": name, "seed": seed, "sommer": sommer, "maske_art": "figur", "vorlage": name + "_vorlage.png",
    "maske": {"datei": name + "_figurmaske.png"}, "staerke": staerke, "prompt": prompt + GLEICH;
    ist groesse nicht None, folgt zuletzt noch "groesse": list(groesse)."""
    ergebnis = {
        "name": name,
        "seed": seed,
        "sommer": sommer,
        "maske_art": "figur",
        "vorlage": name + "_vorlage.png",
        "maske": {"datei": name + "_figurmaske.png"},
        "staerke": staerke,
        "prompt": prompt + GLEICH,
    }
    if groesse is not None:
        ergebnis["groesse"] = list(groesse)
    return ergebnis


def main() -> None:
    """VERTRAG: datei = Path(sys.argv[1]) wenn ein Argument da ist, sonst DATEI. Liest sie (utf-8) als JSON,
    setzt daten[GRUPPE] auf das dict {"_hinweis": HINWEIS, "groesse": [832, 1216], "schritte": 50, "cfg": 3.0,
    "freistellen": True, "stil": STIL, "negativ": NEGATIV, "bilder": [eintrag(*p) for p in PROBE]} (Schlüssel
    in dieser Reihenfolge; ersetzt eine vorhandene Gruppe gleichen Namens an ihrer Stelle, eine neue kommt ans
    Ende), schreibt json.dumps(daten, ensure_ascii=False, indent=1) + "\\n" zurück (utf-8) und druckt
    f"eingetragen: {len(PROBE)} Probebilder in {GRUPPE}"."""
    datei = Path(sys.argv[1]) if len(sys.argv) > 1 else DATEI
    daten = json.loads(datei.read_text(encoding="utf-8"))
    daten[GRUPPE] = {
        "_hinweis": HINWEIS,
        "groesse": [832, 1216],
        "schritte": 50,
        "cfg": 3.0,
        "freistellen": True,
        "stil": STIL,
        "negativ": NEGATIV,
        "bilder": [eintrag(*p) for p in PROBE],
    }
    datei.write_text(json.dumps(daten, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"eingetragen: {len(PROBE)} Probebilder in {GRUPPE}")


if __name__ == "__main__":
    main()
