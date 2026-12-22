"""Trägt die Bildrezepte des Ägypten-Pakets (Nutzer 2026-12-21) in bilder.json ein - vorhandene Einträge
gleichen Namens werden ersetzt, neue Gruppen angelegt:
- tiere: krokodil, krokodil2, schlange, schlange2 (WT, Wüstentiere); fleisch: fleisch_krokodil
- icons_befehle: abriss (Abriss-Taste)
- aegypten_dunkel bis aegypten_imperial: der ägyptische Gebäudesatz je Zeitalter (AG), das Wunder ist eine
  Pyramide. Ziel Gebaeude/aegypten/<zeitalter>/<name>.png, je Spieler eingefärbt wie die europäischen.
  Die Mühle ist ein Kornspeicher ohne Flügel (Name muehle, kein muehle_ohne - so dreht sich kein Windrad
  davor). Mauern (palisade, steinmauer) und der Hafen bleiben europäisch.
Aufruf: python3 tools/bilder/aegypten_rezepte.py
"""
import json
from pathlib import Path

HIER = Path(__file__).resolve().parent
DATEI = HIER / "bilder.json"

FLAGGE = ("and a small blue flag on a tall pole beside the building, the flag flying to the right on a "
          "{stange} pole")

STIL = ("Game sprite for a top-down 2D strategy game, three-quarter top-down view from the south: the front "
        "facade faces the viewer and the roof is seen from above. Detailed 16-bit pixel art, crisp pixels, soft "
        "light from the upper left. Ancient Egyptian architecture, realistic proportions, believable building "
        "materials and warm sandy desert colors, finely detailed pixel shading. One single building centered, "
        "fully visible, isolated on a plain white background, no ground plate, no shadow on the background, no "
        "text. Clearly visible square pixels, hard pixel edges, like a classic late 1990s strategy game sprite.")
NEGATIV = ("text, letters, logo, watermark, frame, border, isometric diamond grid, multiple buildings, people, "
           "trees, palm trees, landscape, scenery, sand dunes, cut off, cropped, blurry, photo, 3d render, realistic, "
           "painterly, digital painting, brush strokes, smooth gradients, smoke, ground, grass, black background, "
           "dark background, horses, camels, animals, blue roof, blue walls, medieval, european, gothic, timber "
           "framing, half-timbered, slate roof, tiled roof, pitched roof, pointed roof, spire, church, snow, sand ground, "
           "sand floor, patch of sand, ground plate, base plate, platform, plinth, desert floor, tile, diamond base")

# Je Zeitalter: Baustoffe und Pracht. dunkel: Lehmziegel; feudal: Lehmziegel und Kalkstein; ritter: Sandstein
# im Tempelstil; imperial: weißer Kalkstein, Granit und Gold.
ZEIT = {
    "dunkel": ("simple early ancient Egyptian building of sun-dried mudbrick, plastered and whitewashed in places, "
               "a flat roof with palm-trunk beams sticking out, reed mats and palm-frond awnings", "wooden"),
    "feudal": ("ancient Egyptian building of mudbrick and pale limestone with a flat roof, a cavetto cornice, "
               "painted red and ochre bands and small square windows", "wooden"),
    "ritter": ("ancient Egyptian building in temple style of warm yellow sandstone: battered sloping walls, a "
               "cavetto cornice, columns with papyrus capitals and painted hieroglyph friezes in red, ochre and green",
               "golden"),
    "imperial": ("magnificent ancient Egyptian royal building of polished white limestone and red granite: "
                 "battered sloping walls, a gilded cavetto cornice, lotus columns, colorful painted reliefs and gold "
                 "ornaments", "golden"),
}

# Name -> (Breite im Spiel, ab Zeitalter, Was es ist)
GEBAEUDE = {
    "stadtzentrum": (384, "dunkel", {
        "dunkel": "The village chief's large mudbrick house: a compound with a flat roof terrace, a low courtyard wall and a wide wooden gate",
        "feudal": "A governor's residence: a large two-storey house with a columned porch, a walled courtyard and a wide gate",
        "ritter": "A palace with two sloping pylon towers flanking a tall gate, a columned hall behind",
        "imperial": "A grand pharaoh's palace with tall pylon towers flanking a gilded gate, two colossal seated statues and two small obelisks in front",
    }),
    "haus": (256, "dunkel", {
        "dunkel": "A small square mudbrick house with one dark doorway, two tiny windows and a flat roof with a reed shade",
        "feudal": "A two-storey town house of mudbrick with small windows, a flat roof terrace with a low wall and a reed awning",
        "ritter": "A town house of sandstone with a doorway framed by painted columns, small windows and a flat roof terrace",
        "imperial": "An elegant noble's villa of white limestone with a small columned porch, painted window frames and a flat roof terrace",
    }),
    "muehle": (256, "dunkel", {
        "dunkel": "A granary: three tall round beehive-shaped mudbrick grain silos side by side with small hatches near the top, sacks of grain at their feet",
        "feudal": "A granary: a walled mudbrick yard with four tall beehive-shaped grain silos, a ramp to their hatches and sacks of grain",
        "ritter": "A large granary: a row of domed sandstone grain silos behind a low wall with a painted gate, baskets of grain",
        "imperial": "A royal granary: domed white limestone grain silos with gilded tops behind a columned wall, heaps of golden grain",
    }),
    "holzfaellerlager": (256, "dunkel", {
        "dunkel": "A lumber camp: an open mudbrick shed with a palm-frond roof on posts, stacked palm and acacia logs and a copper axe",
        "feudal": "A lumber camp: a mudbrick shed with a flat roof on wooden posts, neat stacks of acacia logs and planks, a saw",
        "ritter": "A lumber yard: a sandstone storehouse with an open colonnade, stacks of cedar logs and planks",
        "imperial": "A royal lumber yard: a limestone storehouse with painted columns, stacks of cedar logs, planks and a gilded cornice",
    }),
    "bergbaulager": (256, "dunkel", {
        "dunkel": "A quarry camp: a small mudbrick storehouse with a flat roof, stacked rough limestone blocks and baskets of gold ore",
        "feudal": "A quarry camp: a mudbrick storehouse, cut limestone blocks on a wooden sledge, copper chisels and baskets of gold ore",
        "ritter": "A quarry depot: a sandstone storehouse with a wide doorway, neat stacks of cut stone blocks, a sledge and baskets of gold nuggets",
        "imperial": "A royal quarry depot: a limestone storehouse with painted columns, polished granite blocks and chests of gold",
    }),
    "kaserne": (384, "dunkel", {
        "dunkel": "A barracks: a long mudbrick building with a flat roof, racks of spears and cowhide shields in front",
        "feudal": "A barracks: a walled mudbrick compound with a gate, racks of spears, khopesh swords and cowhide shields",
        "ritter": "A barracks: a sandstone building with a small pylon gate, racks of spears, khopesh swords and painted shields",
        "imperial": "A grand barracks of white limestone with a pylon gate, gilded racks of spears, khopesh swords and painted shields",
    }),
    "wachturm": (256, "feudal", {
        "feudal": "A tall slender watchtower of mudbrick with gently sloping walls, a lookout platform with a crenellated parapet on top",
        "ritter": "A tall watchtower of sandstone with sloping walls, a crenellated parapet and a painted cornice",
        "imperial": "A tall watchtower of white limestone with sloping walls, a gilded crenellated parapet and painted reliefs",
    }),
    "schiessstand": (384, "feudal", {
        "feudal": "An archery range: a mudbrick colonnade with racks of composite bows and quivers, three round straw targets with red rings beside it",
        "ritter": "An archery range: a sandstone colonnade with papyrus columns, racks of composite bows, three round straw targets with red rings beside it",
        "imperial": "A royal archery range: a limestone colonnade with lotus columns and gold, racks of bows, three round straw targets with red rings beside it",
    }),
    "stall": (384, "feudal", {
        "feudal": "A chariot stable: a mudbrick building with wide open doorways, a light two-wheeled war chariot parked in front, hay and a water trough",
        "ritter": "A chariot stable: a sandstone building with wide doorways, a painted war chariot parked in front, hay and a stone water trough",
        "imperial": "A royal chariot stable of white limestone with wide doorways, a gilded war chariot parked in front, hay and a stone water trough",
    }),
    "schmiede": (384, "feudal", {
        "feudal": "A copper smithy: a mudbrick workshop with an open front, a glowing clay furnace with foot bellows, copper ingots and tools on a bench",
        "ritter": "A bronze smithy: a sandstone workshop with an open front, a glowing furnace, bellows, bronze ingots, an anvil stone and tools",
        "imperial": "A royal smithy of limestone with an open front, a glowing furnace, bellows, bronze and gold ingots and fine tools",
    }),
    "markt": (512, "feudal", {
        "feudal": "A marketplace: several stalls with striped linen awnings on poles, baskets of dates and grain, clay jars and rolls of linen",
        "ritter": "A market hall: a sandstone colonnade with striped awnings, stalls with baskets of dates, amphorae, pottery and rolls of linen",
        "imperial": "A grand bazaar: a white limestone colonnade with gilded capitals and striped awnings, stalls with spices, jars, linen and gold",
    }),
    "belagerungswerkstatt": (512, "ritter", {
        "ritter": "A siege workshop: a large open sandstone workshop with a wooden roof, a battering ram under construction, logs, ropes and tools",
        "imperial": "A large siege workshop of limestone with a wooden roof, a battering ram, beams, ropes and tools",
    }),
    "universitaet": (512, "ritter", {
        "ritter": "A house of life, a temple school and library: a sandstone building with a columned portico, shelves of papyrus scrolls and a small pylon gate",
        "imperial": "A great library of white limestone with a columned portico, gilded capitals, painted reliefs and shelves of papyrus scrolls",
    }),
    "kloster": (384, "ritter", {
        "ritter": "A temple: a sandstone temple with a pylon gate, two small obelisks in front and a columned court behind",
        "imperial": "A great temple of white limestone and granite with a tall pylon gate, two gilded obelisks and a row of ram-headed sphinxes",
    }),
    "burg": (512, "ritter", {
        "ritter": "A fortress: massive sloping mudbrick and sandstone walls with square towers, crenellations and a heavy gate",
        "imperial": "A mighty fortress of sandstone and limestone with sloping walls, tall square towers, crenellations, a gilded gate and painted reliefs",
    }),
    "wunder": (640, "imperial", {
        "imperial": "A great pyramid of smooth white limestone with a gleaming gilded capstone, a small mortuary temple with columns at its foot, two obelisks and a sphinx in front",
    }),
}

ZEITALTER = ["dunkel", "feudal", "ritter", "imperial"]

# Gewählte Seeds (angesehen), wo nicht der erste genommen wurde: "zeitalter/name" -> Seed
WAHL = {"dunkel/haus": 15012, "dunkel/holzfaellerlager": 15032,
        "feudal/schiessstand": 15172, "feudal/schmiede": 15192, "feudal/stall": 15182, "feudal/wachturm": 15162,
        "ritter/belagerungswerkstatt": 15312, "ritter/bergbaulager": 15242, "ritter/haus": 15212,
        "ritter/holzfaellerlager": 15232, "ritter/schmiede": 15292, "ritter/wachturm": 15262,
        "imperial/belagerungswerkstatt": 15412, "imperial/universitaet": 15422, "imperial/wunder": 15473}

# Das Wunder ist eine echte Pyramide (Nutzer 2026-12-21: „als Wunder eine Pyramide“) - mit dem Baustoff-Text
# des Zeitalters malte Qwen einen Kasten mit kleiner Spitze, darum ein eigener Prompt und Negativ
PYRAMIDE = ("A huge ancient Egyptian great pyramid, centered and about three quarters of the image wide with empty "
            "white space on all sides, fully visible: a square base and four smooth sloping "
            "triangular faces of polished white limestone meeting in a single sharp point at the top, crowned by a "
            "gleaming gilded capstone. At its foot in front a small mortuary temple with columns, two slender "
            "obelisks and a sphinx. A small blue flag on a tall golden pole beside it, the flag flying to the right.")
PYRAMIDE_NEGATIV = ", box, cube, flat roof, house, building with a pyramid roof, stepped pyramid, ziggurat, mastaba"


def gebaeudegruppen():
    gruppen = {}
    for zi, zeit in enumerate(ZEITALTER):
        bilder = []
        for gi, (name, (breite, ab, texte)) in enumerate(GEBAEUDE.items()):
            if ZEITALTER.index(ab) > zi:
                continue
            stoff, stange = ZEIT[zeit]
            flagge = FLAGGE.format(stange=stange)
            if name == "wunder":
                flagge = "and a small blue flag on a tall golden pole beside it, the flag flying to the right"
            artikel = "An" if stoff[0] in "aeiou" else "A"
            prompt = PYRAMIDE if name == "wunder" else f"{texte[zeit]}. {artikel} {stoff}, {flagge}."
            seed = WAHL.get(f"{zeit}/{name}", 15001 + 100 * zi + 10 * gi)
            bilder.append({"name": name, "seed": seed, "prompt": prompt,
                           "ziel": f"Gebaeude/aegypten/{zeit}/{name}.png", "zielbreite": breite})
            if name == "wunder":
                bilder[-1]["negativ"] = PYRAMIDE_NEGATIV.lstrip(", ")   # kommt zum Negativ der Gruppe dazu
        gruppen[f"aegypten_{zeit}"] = {
            "_hinweis": f"Ägyptischer Gebäudesatz, Zeitalter {zeit} (AG, Nutzer 2026-12-21: „in Egypt als Wunder eine "
                        "Pyramide … und die Gebäude mehr nach egypten aussehen“). Erzeugt von aegypten_rezepte.py.",
            "groesse": [1024, 1024], "schritte": 30, "cfg": 3.0, "freistellen": True, "stil": STIL, "negativ": NEGATIV,
            "zuschneiden": True, "zielbreite": 256, "spielerfarben": True, "blau_saettigung": 0.6, "bilder": bilder,
        }
    return gruppen


TIER_STIL_SCHLANGE = ("Game sprite for a top-down 2D strategy game, seen from above at a three-quarter angle from the "
                      "south, the body shown from the side, detailed 16-bit pixel art, crisp pixels, warm natural colors, "
                      "soft light from the upper left. One single snake lying stretched out horizontally on the ground, "
                      "centered and fully visible from the head to the tip of the tail, isolated on a plain flat solid "
                      "green background like a green screen, no ground, no sand, no grass, no shadow, no text.")
TIERE = [
    {"name": "krokodil", "seed": 14103, "ziel": "Tiere/krokodil.png", "figur": "krokodil", "zielbreite": 256,
     "entgruenen": True,
     "prompt": "A large Nile crocodile with a long armored body, rough dark olive-green and brown scales with "
               "rows of bony ridges on its back, a pale yellowish belly, a long flat snout with visible teeth, four "
               "short sprawling legs with claws and a long thick tail, facing right, seen from the side, standing low on "
               "all four legs with its belly just above the ground, its body and its tail stretched out straight and "
               "horizontal behind it to the left, all four legs visible.",
     "negativ": "alligator cartoon, cute, lizard, dinosaur, standing upright, two legs, open water, river, swimming, curled tail, curved tail, coiled, top view, seen from above, diagonal"},
    {"name": "krokodil2", "seed": 14111, "ziel": "Tiere/krokodil2.png", "figur": "krokodil2", "zielbreite": 256,
     "entgruenen": True,
     "prompt": "A large Nile crocodile with a long armored body, rough grey-brown scales with dark bands and rows of "
               "bony ridges on its back, a pale belly, a long flat snout with its jaws slightly open showing teeth, "
               "four short sprawling legs with claws and a long thick tail, facing right, seen from the side, walking low "
               "on all four legs, its body and its tail stretched out straight and horizontal behind it to the left, "
               "all four legs visible.",
     "negativ": "alligator cartoon, cute, lizard, dinosaur, standing upright, two legs, open water, river, swimming, curled tail, curved tail, coiled, top view, seen from above, diagonal"},
    {"name": "schlange", "seed": 14122, "ziel": "Tiere/schlange.png", "figur": "schlange", "zielbreite": 256,
     "entgruenen": True, "stil": TIER_STIL_SCHLANGE,
     "prompt": "A desert cobra with sandy yellow-brown scales and dark brown bands, a pale belly, its long body "
               "stretched out horizontally to the left in a gentle low wave, the head at the right end slightly raised "
               "with a small spread hood, a forked tongue, facing right.",
     "negativ": "coiled, coil, knot, spiral, curled up, cartoon, cute, legs, multiple snakes, worm, dragon"},
    {"name": "schlange2", "seed": 14131, "ziel": "Tiere/schlange2.png", "figur": "schlange2", "zielbreite": 256,
     "entgruenen": True, "stil": TIER_STIL_SCHLANGE,
     "prompt": "A horned desert viper with pale sandy-grey scales and darker diamond markings, a broad flat head with "
               "two small horns above the eyes, its long thick body stretched out horizontally to the left in a gentle "
               "low wave, the head at the right end facing right.",
     "negativ": "coiled, coil, knot, spiral, curled up, cartoon, cute, legs, multiple snakes, worm, dragon"},
]
ANGRIFF_STIL = ("Game sprite for a top-down 2D strategy game, seen from above at a three-quarter angle from the south, "
                "the body shown from the side, detailed 16-bit pixel art, crisp pixels, warm natural colors, soft light "
                "from the upper left. One single wild animal attacking, centered and fully visible, isolated on a plain "
                "flat solid green background like a green screen, no ground, no grass, no shadow, no text.")
ANGRIFF_HINWEIS = "Vorlage der acht Angriffsphasen (tieranim.py bzw. schlangenanim.py) - nicht selbst im Spiel."


def angriff(name, seed, vorlage, rechtecke, prompt, negativ):
    return {"name": name + "_angriff", "seed": seed, "figur": name, "zielbreite": 256, "entgruenen": True,
            "vorlage": f"../tiere/{vorlage}_roh.png", "maske": {"rechtecke": rechtecke, "weich": 16},
            "stil": ANGRIFF_STIL, "negativ": negativ, "prompt": prompt, "_hinweis": ANGRIFF_HINWEIS}


KROKO_NEG = "calm, closed mouth, standing upright, two legs, blood, gore, alligator cartoon, curled tail"
SCHLANGE_NEG = "calm, closed mouth, coiled, knot, legs, blood, gore, multiple snakes, two heads"
ANGRIFFE = [
    angriff("krokodil", 14161, "krokodil_14103", [[640, 260, 384, 520]],
            "A large Nile crocodile with a long armored body, rough olive-brown scales with rows of bony ridges, facing "
            "right, attacking: it lunges forward with its long jaws snapped wide open, showing rows of sharp white teeth "
            "and a pale pink mouth, its head raised and thrust forward, front legs braced.", KROKO_NEG),
    angriff("krokodil2", 14172, "krokodil2_14111", [[620, 300, 404, 500]],
            "A large Nile crocodile with a long armored body, rough grey-brown scales with dark bands, facing right, "
            "attacking: it lunges forward with its long jaws snapped wide open, showing rows of sharp white teeth and a "
            "pale pink mouth, its head raised and thrust forward, front legs braced.", KROKO_NEG),
    angriff("schlange", 14181, "schlange_14122", [[600, 120, 424, 620]],
            "A desert cobra with sandy yellow-brown scales and dark brown bands, facing right, striking: its head and "
            "neck reared up and thrust forward to the right with the hood fully spread, the mouth wide open showing "
            "two long white fangs, a forked tongue.", SCHLANGE_NEG),
    angriff("schlange2", 14191, "schlange2_14131", [[600, 140, 424, 620]],
            "A horned desert viper with pale sandy-grey scales and darker diamond markings, a broad flat head with two "
            "small horns, facing right, striking: its head and neck reared up in an S-curve and thrust forward to the "
            "right, the mouth wide open showing two long white fangs.", SCHLANGE_NEG),
]
FLEISCH = [
    {"name": "fleisch_krokodil", "seed": 14141, "ziel": "Tiere/fleisch_krokodil.png", "figur": "fleisch_krokodil",
     "zielbreite": 448, "entgruenen": True,
     "prompt": "Butchered crocodile meat: a neat pile of pale pink raw meat - a thick tail section with a strip of "
               "scaly olive-green hide still on one side, a rack of ribs and two pale steaks - lying directly on the "
               "ground, nothing underneath."},
]
# Abbaustufen wie beim Bär (abbau.py, dann Inpainting des Schnittrands): Ellipsen so, dass 75, 50 und 25 %
# der deckenden Pixel von fleisch_krokodil_14141 drinliegen (berechnet 2026-12-21)
STUFE_PROMPT = ("Butchered crocodile meat: a low flat pile of pale pink raw meat - a thick tail section with a strip "
                "of scaly olive-green hide still on one side, a rack of ribs and two pale steaks - lying directly on "
                "the ground, nothing underneath.")
for _stufe, _seed, _ell in ((75, 14201, [518, 837, 375, 592]), (50, 14211, [518, 837, 307, 485]),
                            (25, 14221, [518, 837, 219, 347])):
    FLEISCH.append({"name": f"fleisch_krokodil_{_stufe}", "seed": _seed, "figur": "fleisch_krokodil",
                    "abbau": {"von": "fleisch_krokodil_14141_roh.png", "ellipse": _ell, "grund": [46, 176, 36]},
                    "vorlage": f"fleisch_krokodil_{_stufe}_vorlage.png",
                    "maske": {"boegen": [_ell + [100]], "weich": 12}, "prompt": STUFE_PROMPT, "zielbreite": 448,
                    "entgruenen": True, "ziel": f"Tiere/fleisch_krokodil_{_stufe}.png"})

ICONS = [
    {"name": "abriss", "seed": 14151, "ziel": "Icons/abriss.png",
     "prompt": "A small half-built wooden house frame with scaffolding collapsing, a big iron sledgehammer swinging "
               "against it and wooden planks and bricks falling."},
]


# Lauf- und Angriffsphasen aus tieranim.py (Krokodil) und schlangenanim.py (Schlange); die Zielbreite der
# Angriffsbilder hat das jeweilige Skript ausgegeben (2026-12-21)
PHASEN = {"tieranim": {"krokodil": 270, "krokodil2": 278}, "schlangenanim": {"schlange": 286, "schlange2": 287}}


def phasen(figur, angriff_breite):
    lauf = [{"name": f"{figur}_lauf{i}", "seed": 1, "ziel": f"Tiere/{figur}_lauf{i}.png", "figur": figur}
            for i in range(1, 9)]
    angriff = [{"name": f"{figur}_angriff{i}", "seed": 1, "ziel": f"Tiere/{figur}_angriff{i}.png",
                "figur": f"{figur}_angriff", "zielbreite": angriff_breite} for i in range(1, 9)]
    return lauf + angriff


def ersetze(gruppe, eintraege):
    namen = {e["name"] for e in eintraege}
    gruppe["bilder"] = [b for b in gruppe["bilder"] if b.get("name") not in namen] + eintraege


def main():
    daten = json.loads(DATEI.read_text(encoding="utf-8"))
    ersetze(daten["tiere"], TIERE)
    ersetze(daten["tiere_lauf"], ANGRIFFE)
    ersetze(daten["fleisch"], FLEISCH)
    ersetze(daten["icons_befehle"], ICONS)
    daten.update(gebaeudegruppen())
    daten.setdefault("schlangenanim", {
        "_hinweis": "Acht Kriech- und acht Angriffsphasen je Schlange aus tools/bilder/schlangenanim.py (Bild "
                    "spaltenweise gebogen, Werte in schlangenanim.json), nicht aus qwen_image.py. Angriffsbilder auf "
                    "größerer Leinwand im Maßstab des Standbilds - zielbreite aus der Ausgabe des Skripts. Seed 1 ist "
                    "nur das Namensschema.",
        "zielbreite": 256, "entgruenen": True, "bilder": []})
    for gruppe, figuren in PHASEN.items():
        ersetze(daten[gruppe], [e for f, b in figuren.items() for e in phasen(f, b)])
    DATEI.write_text(json.dumps(daten, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    n = sum(len(g["bilder"]) for k, g in daten.items() if k.startswith("aegypten_"))
    print(f"eingetragen: {len(TIERE)} Tiere, {len(FLEISCH)} Fleisch, {len(ICONS)} Symbol, {n} Gebäude in 4 Gruppen")


if __name__ == "__main__":
    main()
