"""Trägt die Serie der ägyptischen Einheiten (Nutzer 2026-12-22: „die gebäude sind zwar egyptisch aber die Soldaten
und dorfbewohner sehen nicht so aus. Diese müssen wir wohl für die Karte neue generieren“; Probe abgenommen: „So
weiter“) als drei Gruppen in bilder.json ein - vorhandene Gruppen gleichen Namens werden an ihrer Stelle ersetzt,
neue kommen ans Ende, alle anderen Gruppen bleiben unverändert.

Alle Menschen (Dorfbewohner in vier Zeitaltern, alle Fuß- und Reitersoldaten, Mönche; Belagerung und Schiffe
bleiben), je Bild aus Content umgekleidet mit Inpainting über der Figur und Canny-ControlNet ("cn"), damit die
Haltung bleibt (Probe 2026-12-22). Ziel ist Einheiten/aegypten/ mit demselben Namen wie in Content, Blau gemalt,
Rot leitet uebernehmen.py ab ("spielerfarben").
  aeg_stand   die Standbilder (Vorlage und Figurmaske aus jahreszeiten_vorlagen.py, "maske_art": "figur")
  aeg_folgen  Geh- und Schlagbilder: der unveränderte Teil kommt vom gemalten ägyptischen Standbild, nur Beine
              oder Waffenarm werden neu gemalt (Vorlage und Maske aus aegypten_folgen.py, "folge_von")
  aeg_arbeit  die Arbeitsbilder der Dorfbewohner, je Zeitalter und Arbeit ein Seed (Vorlage wie aeg_stand)
Jede Figur steht HOEHE Leinwandpunkte hoch; ihre Geh-, Schlag- und Arbeitsbilder haben denselben Maßstab.

Ablauf (ComfyUI läuft, Ollama entladen; Python der ComfyUI-venv):
    py=~/Apps/ComfyUI/venv/bin/python
    $py tools/bilder/aegypten_einheiten_serie.py
    $py tools/bilder/jahreszeiten_vorlagen.py aeg_stand aeg_arbeit
    $py tools/bilder/qwen_image.py aeg_stand --seeds 2 --weiter      # Standbilder wählen: GEWAEHLT
    $py tools/bilder/aegypten_einheiten_serie.py && $py tools/bilder/jahreszeiten_vorlagen.py aeg_stand aeg_arbeit
    $py tools/bilder/aegypten_folgen.py aeg_folgen
    $py tools/bilder/qwen_image.py aeg_folgen --weiter
    $py tools/bilder/qwen_image.py aeg_arbeit --weiter
    $py tools/bilder/uebernehmen.py --gruppe aeg_stand   (ebenso aeg_folgen, aeg_arbeit)

Aufruf: aegypten_einheiten_serie.py [datei]   (ohne datei: tools/bilder/bilder.json)
"""
import json
import sys
from pathlib import Path

from PIL import Image

HIER = Path(__file__).resolve().parent
sys.path.insert(0, str(HIER))
from aegypten_einheiten_rezepte import DORF, GLEICH, KLEIDUNG, NEGATIV, STAND, STIL  # noqa: E402
from aegypten_folgen import CONTENT, leinwand  # noqa: E402

DATEI = HIER / "bilder.json"
STAND_GRUPPE, FOLGEN_GRUPPE, ARBEIT_GRUPPE = "aeg_stand", "aeg_folgen", "aeg_arbeit"
ZIEL = "Einheiten/aegypten/"
HOEHE = 880        # so hoch steht jedes Standbild auf seiner Leinwand (Probe: 30 Schritte, kleine Leinwand)
CN = 0.5           # Canny-ControlNet: 0,5 hält die Haltung, 0,7 hielt auch die Hosenbeine
CN_SCHLAG = 0.85   # Schlagbilder: erst 0,85 hält dünne Waffen (das waagrechte Schwert des Paladins)
SCHRITTE = 30
HINWEIS = ("Ägyptische Einheiten (Nutzer 2026-12-22, Probe abgenommen: „So weiter“): jedes Bild aus Content "
           "umgekleidet, Inpainting über der Figur mit Canny-ControlNet (cn) - Haltung und Umriss bleiben. Erzeugt von "
           "aegypten_einheiten_serie.py, nicht von Hand ändern.")

# Dorfbewohner je Zeitalter: (Zeitalter, Unterordner in Content, Stärke, Seed); Seeds: Stand = Seed, Lauf = Seed + 1,
# Arbeit k (Reihenfolge in ARBEITEN, ab 0) = Seed + 10 + k
ZEITALTER = [
    ("dunkel", "", 0.85, 24000),
    ("feudal", "feudal/", 0.75, 24100),
    ("ritter", "ritter/", 0.75, 24200),
    ("imperial", "imperial/", 0.75, 24300),
]
LAUF_DORF = ("walking, mid-stride, his right hand raised to the shoulder and clenched into an empty fist, holding "
             "nothing.")
# Haltung je Arbeit (je 6 Bilder in Content: dorfbewohner_<arbeit>1 ... 6) - Werkzeuge aus Bronze
ARBEITEN = {
    "holz": ("he chops wood with a long wooden woodcutter's axe with a bronze blade that he grips firmly with both "
             "hands, both arms attached to his shoulders."),
    "abbau": ("he swings a heavy bronze pickaxe with a long wooden handle that he grips firmly with both hands, both "
              "arms attached to his shoulders."),
    "ernte": ("he harvests grain bent forward: one hand holds a small curved bronze sickle, the other hand holds a "
              "bundle of cut golden wheat stalks, both arms attached to his shoulders."),
    "schlachten": ("he works bent forward: one hand holds a small curved bronze blade, the other hand reaches forward, "
                   "both arms attached to his shoulders."),
    "pfluecken": ("he picks red berries with both hands: one hand reaches forward, the other hand is near his waist "
                  "sash, both arms attached to his shoulders."),
    "bauen": ("he works with a small hammer with a bronze head and a wooden handle held in one hand, the other arm "
              "hangs relaxed at his side, both arms attached to his shoulders."),
    "angeln": ("he holds a long wooden fishing rod firmly with both hands, a thin fishing line hangs from the tip of "
               "the rod, both arms attached to his shoulders."),
}

STEHT = "standing pose turned slightly to the right."
GEHT = "walking, mid-stride."
HIEB = "striking with his weapon in the middle of an attack."
# Soldaten (Name in Content, ohne Unterordner): (Beschreibung ohne Haltung, Schlag-Haltung oder None wenn es keine
# Schlagbilder gibt, Stärke, Seed); Seeds: Stand = Seed, Lauf = Seed + 1, Schlag = Seed + 2.
# Die Waffe bleibt in der Form wie in Content (ControlNet), aus Eisen wird Bronze; die blauen Flächen tragen die
# Spielerfarbe.
SOLDATEN = {
    "miliz": ("An ancient Egyptian foot soldier with sun-tanned skin, determined face, a bright blue and white striped "
              "linen headcloth, a bright blue padded linen corselet over the chest, a white linen kilt with a bright "
              "blue belt, leather sandals, a short bronze sword in his right hand and a round wooden shield painted "
              "bright blue on his left arm", HIEB, 0.62, 24400),
    "krieger": ("A sturdy ancient Egyptian warrior with sun-tanned skin and a bright blue headband, a bright blue linen "
                "tunic with a spotted leopard skin over one shoulder, a white linen kilt with a brown leather belt, "
                "leather sandals, a short bronze sword in his right hand and a small round wooden shield on his left "
                "arm", HIEB, 0.62, 24410),
    "schwertkaempfer": ("An ancient Egyptian infantryman with sun-tanned skin, determined face, a rounded bronze helmet "
                        "over a bright blue headcloth, a shirt of overlapping bronze scales over a bright blue linen "
                        "tunic, a white linen kilt with a bright blue belt, leather sandals, a bronze sword in his right "
                        "hand and a round wooden shield painted bright blue on his left arm", HIEB, 0.62, 24420),
    "langschwertkaempfer": ("An ancient Egyptian elite swordsman with sun-tanned skin, determined face, a polished "
                            "bronze helmet with cheek guards, a gleaming bronze scale cuirass with bronze shoulder "
                            "plates over a bright blue linen tunic, a pleated white linen kilt with a bright blue belt, "
                            "bronze greaves and leather sandals, a long bronze sword in his right hand", HIEB, 0.62,
                            24430),
    "speerkaempfer": ("An ancient Egyptian spearman with sun-tanned skin, determined face, a bright blue and white "
                      "striped linen headcloth, a bright blue padded linen corselet, a white linen kilt with a bright "
                      "blue belt, leather sandals, a long wooden spear with a bronze spearhead in his right hand",
                      HIEB, 0.62, 24440),
    "pikenier": ("An ancient Egyptian pikeman with sun-tanned skin, a bronze helmet over a bright blue headcloth, a "
                 "bronze breastplate over a bright blue padded linen corselet, a white linen kilt with a bright blue "
                 "belt, leather sandals, a very long wooden pike with a small narrow bronze point", HIEB, 0.62, 24450),
    "hellebardier": ("An ancient Egyptian halberdier with sun-tanned skin, a polished bronze helmet, a bright blue and "
                     "white striped linen tunic under a bronze breastplate with bronze shoulder guards, a pleated white "
                     "linen kilt with a bright blue belt, bronze greaves and leather sandals, a bronze-bladed halberd "
                     "on a long wooden shaft", HIEB, 0.62, 24460),
    "plaenkler": ("A light ancient Egyptian skirmisher with sun-tanned skin, a bright blue linen headband, bare "
                  "chest with a bright blue linen cloth slung over one shoulder, a short white linen kilt with a "
                  "bright blue waist sash, bare legs and reed sandals, a small round wicker shield on his left "
                  "arm, a quiver with short javelins on his back and one javelin in his right hand",
                  "throwing a javelin with his right arm.", 0.8, 24620),
    "elite_plaenkler": ("An ancient Egyptian elite skirmisher with sun-tanned skin, a rounded bronze cap, a "
                        "short-sleeved bright blue linen tunic with a broad bronze collar, a pleated white linen "
                        "kilt with a bright blue waist sash, bare legs and leather sandals, a round wooden shield "
                        "painted bright blue on his left arm, a quiver with javelins on his back and one javelin "
                        "in his right hand",
                        "throwing a javelin with his right arm.", 0.8, 24630),
    "bogenschuetze": ("An ancient Egyptian archer with sun-tanned skin, focused face, a bright blue linen "
                      "headband, bare chest with a broad bright blue and gold beaded collar, a pleated white linen "
                      "kilt with a bright blue waist sash, bare legs and reed sandals, a quiver of arrows on his "
                      "back and a wooden composite bow in his left hand",
                      "drawing his bow to shoot an arrow.", 0.8, 24640),
    "langbogenschuetze": ("An ancient Egyptian elite archer with sun-tanned skin, a rounded bronze cap, a "
                          "short-sleeved bright blue linen tunic with a broad bronze collar, a pleated white linen "
                          "kilt with a bright blue waist sash, bare legs and leather sandals, a quiver of arrows "
                          "on his back and a very tall wooden bow in his left hand",
                          "drawing his tall bow to shoot an arrow.", 0.8, 24650),
    "armbrustschuetze": ("An ancient Egyptian crossbowman with sun-tanned skin, a rounded bronze helmet, a "
                         "short-sleeved bright blue linen tunic with a leather cross strap, a pleated white linen "
                         "kilt with a bright blue waist sash, bare legs and leather sandals, a quiver of bolts at "
                         "his hip and a wooden crossbow",
                         "aiming and shooting his crossbow.", 0.8, 24660),
    "schwerer_armbrustschuetze": ("A heavy ancient Egyptian crossbowman with sun-tanned skin, a polished bronze "
                                  "helmet, a bronze scale corselet over a short-sleeved bright blue linen tunic, a "
                                  "pleated white linen kilt, bronze greaves and leather sandals, a quiver of bolts "
                                  "on his back and a heavy crossbow with a dark wooden stock",
                                  "aiming and shooting his heavy crossbow.", 0.8, 24670),
    "spaeher": ("An ancient Egyptian scout rider on a brown horse, the rider with sun-tanned skin in a bright blue "
                "linen tunic and a white linen kilt, a bright blue and white striped headcloth, a short bronze-tipped "
                "spear, the horse with a simple saddle cloth and bridle, the whole horse visible from ears to hooves",
                "striking with his spear from the saddle.", 0.62, 24530),
    "leichte_kavallerie": ("An ancient Egyptian light cavalryman on a brown horse, the rider with sun-tanned skin in a "
                           "bronze scale shirt over a bright blue linen tunic and a rounded bronze helmet, a short "
                           "bronze-tipped spear in his right hand, the horse with a bright blue saddle cloth and "
                           "bridle, the whole horse visible from ears to hooves",
                           "striking with his spear from the saddle.", 0.62, 24540),
    "ritter": ("An ancient Egyptian noble warrior on a strong grey horse, the rider with sun-tanned skin in gleaming "
               "bronze scale armour over a bright blue linen tunic and a tall bronze helmet, a bronze sword raised in "
               "his right hand, the horse covered by a long bright blue caparison with a golden border, the whole "
               "horse visible from ears to hooves", "striking with his sword from the saddle.", 0.62, 24550),
    "kavalier": ("An ancient Egyptian royal guard rider on a strong grey horse, the rider with sun-tanned skin in heavy "
                 "polished bronze armour and a bronze helmet crowned by a tall bright blue plume, a long bronze sword "
                 "raised upright in his right hand, the horse covered by a long bright blue caparison with a white and "
                 "gold checkered border and a golden scarab, the whole horse visible from ears to hooves",
                 "striking with his sword from the saddle.", 0.62, 24560),
    "paladin": ("An ancient Egyptian royal champion on a strong grey horse, the rider with sun-tanned skin in ornate "
                "gilded armour with golden trim and a golden helmet with a falcon crest, a long bronze sword raised "
                "upright in his right hand, the horse covered by a long bright blue caparison decorated with golden "
                "lotus flowers, the whole horse visible from ears to hooves",
                "striking with his sword from the saddle.", 0.62, 24570),
    "kamelreiter": ("An ancient Egyptian camel rider on a tan one-humped dromedary camel, the rider with sun-tanned "
                    "skin in a bright blue linen tunic with a white linen kilt and a white cloth head wrap, a curved "
                    "bronze khopesh sword held upright in his right hand, the camel with a bright blue saddle blanket",
                    None, 0.62, 24580),
    "berittener_schuetze": ("An ancient Egyptian mounted archer on a brown horse, the rider with sun-tanned skin in a "
                            "bright blue linen tunic and a bright blue and white striped headcloth, a quiver of arrows "
                            "on his back, a short curved composite bow held upright in his left hand, the horse with a "
                            "simple saddle cloth and bridle, the whole horse visible from ears to hooves",
                            None, 0.62, 24590),
    "moench": ("An ancient Egyptian temple priest with sun-tanned skin and a shaved head, calm kind face, a long plain "
               "white linen robe reaching just below his knees, a bright blue sash hanging from his neck and a bright "
               "blue linen cloth over the shoulders, bare shins and leather sandals, a tall plain wooden staff in his "
               "left hand", "raising his right hand in blessing.", 0.85, 24600),
    "moench_reliquie": ("An ancient Egyptian temple priest with sun-tanned skin and a shaved head, calm kind face, a "
                        "long plain white linen robe reaching to his calves, a bright blue sash hanging from his neck "
                        "and a bright blue linen cloth over the shoulders, bare shins and leather sandals, a tall plain "
                        "wooden staff in his left hand, carrying a small golden relic box in his right arm",
                        None, 0.85, 24610),
}
# Gewählte Seeds der Standbilder nach dem Prüfbogen: Name des Eintrags -> Seed (sonst gilt der Seed aus den Daten)
GEWAEHLT: dict = {
    "aeg_dorfbewohner_dunkel": 24000,
    "aeg_dorfbewohner_feudal": 24100,
    "aeg_dorfbewohner_ritter": 24200,
    "aeg_dorfbewohner_imperial": 24300,
    "aeg_miliz": 24400,
    "aeg_krieger": 24410,
    "aeg_schwertkaempfer": 24420,
    "aeg_langschwertkaempfer": 24430,
    "aeg_speerkaempfer": 24440,
    "aeg_pikenier": 24450,
    "aeg_hellebardier": 24460,
    "aeg_spaeher": 24531,
    "aeg_leichte_kavallerie": 24540,
    "aeg_ritter": 24550,
    "aeg_kavalier": 24560,
    "aeg_paladin": 24570,
    "aeg_kamelreiter": 24580,
    "aeg_berittener_schuetze": 24591,
    "aeg_moench": 24601,
    "aeg_moench_reliquie": 24611,
    "aeg_plaenkler": 24620,
    "aeg_elite_plaenkler": 24630,
    "aeg_bogenschuetze": 24641,
    "aeg_langbogenschuetze": 24650,
    "aeg_armbrustschuetze": 24661,
    "aeg_schwerer_armbrustschuetze": 24670,
}


def content_groesse(sommer: str) -> list:
    """VERTRAG: [Breite, Höhe] des Bilds CONTENT / sommer (mit PIL geöffnet), als Liste aus int."""
    with Image.open(CONTENT / sommer) as bild:
        return [int(bild.width), int(bild.height)]


def bildeintrag(name: str, seed: int, sommer: str, staerke: float, prompt: str, f: float) -> dict:
    """Ein Standbild- oder Arbeitsbild-Eintrag (Vorlage und Figurmaske aus jahreszeiten_vorlagen.py).
    VERTRAG: w, h = content_groesse(sommer); groesse, rahmen = leinwand(w, h, f); ein dict mit genau diesen
    Schlüsseln in dieser Reihenfolge: "name": name, "seed": seed, "ziel": ZIEL + sommer ohne "Einheiten/" vorn und
    ohne "_blau.png" hinten, dazu ".png" (Einheiten/feudal/dorfbewohner_holz1_blau.png wird
    Einheiten/aegypten/feudal/dorfbewohner_holz1.png), "sommer": sommer, "maske_art": "figur",
    "vorlage": name + "_vorlage.png", "maske": {"datei": name + "_figurmaske.png"}, "staerke": staerke,
    "cn": CN, "groesse": groesse, "hoehe": rahmen[3], "zielgroesse": [w, h], "prompt": prompt + GLEICH."""
    w, h = content_groesse(sommer)
    groesse, rahmen = leinwand(w, h, f)
    return {
        "name": name,
        "seed": seed,
        "ziel": ZIEL + sommer[len("Einheiten/"):-len("_blau.png")] + ".png",
        "sommer": sommer,
        "maske_art": "figur",
        "vorlage": name + "_vorlage.png",
        "maske": {"datei": name + "_figurmaske.png"},
        "staerke": staerke,
        "cn": CN,
        "groesse": groesse,
        "hoehe": rahmen[3],
        "zielgroesse": [w, h],
        "prompt": prompt + GLEICH,
    }


def folgeeintrag(name: str, seed: int, sommer: str, staerke: float, prompt: str, stand: str) -> dict:
    """Ein Geh- oder Schlagbild-Eintrag (Vorlage und Maske aus aegypten_folgen.py, groesse und ausschnitt trägt
    jenes Skript ein). VERTRAG: w, h = content_groesse(sommer); ein dict mit genau diesen Schlüsseln in dieser
    Reihenfolge: "name": name, "seed": seed, "ziel": wie in bildeintrag, "sommer": sommer,
    "folge_von": {"gruppe": STAND_GRUPPE, "name": stand}, "vorlage": name + "_vorlage.png",
    "maske": {"datei": name + "_figurmaske.png"}, "staerke": staerke, "cn": CN_SCHLAG, wenn "_schlag" in name
    steht, sonst CN, "zielgroesse": [w, h],
    "prompt": prompt + GLEICH."""
    w, h = content_groesse(sommer)
    return {
        "name": name,
        "seed": seed,
        "ziel": ZIEL + sommer[len("Einheiten/"):-len("_blau.png")] + ".png",
        "sommer": sommer,
        "folge_von": {"gruppe": STAND_GRUPPE, "name": stand},
        "vorlage": name + "_vorlage.png",
        "maske": {"datei": name + "_figurmaske.png"},
        "staerke": staerke,
        "cn": CN_SCHLAG if "_schlag" in name else CN,
        "zielgroesse": [w, h],
        "prompt": prompt + GLEICH,
    }


def gruppen() -> dict:
    """VERTRAG: {STAND_GRUPPE: ..., FOLGEN_GRUPPE: ..., ARBEIT_GRUPPE: ...} in dieser Reihenfolge, jede Gruppe ein dict
    mit genau diesen Schlüsseln in dieser Reihenfolge: "_hinweis": HINWEIS, "groesse": [592, 976],
    "schritte": SCHRITTE, "cfg": 3.0, "freistellen": True, "spielerfarben": True, "stil": STIL, "negativ": NEGATIV,
    "bilder": die Liste der Einträge.
    Figuren, zuerst die Dorfbewohner in der Reihenfolge von ZEITALTER, dann die Soldaten in der Reihenfolge von
    SOLDATEN; je Figur: stand = "aeg_dorfbewohner_" + zeitalter bzw. "aeg_" + soldat, Content-Name
    basis = "Einheiten/" + unterordner + "dorfbewohner" bzw. "Einheiten/" + soldat,
    f = HOEHE / Höhe von content_groesse(basis + "_blau.png").
    - aeg_stand: bildeintrag(stand, GEWAEHLT.get(stand, seed), basis + "_blau.png", staerke, prompt_stand, f);
    - aeg_folgen: für i = 1 ... 8 folgeeintrag(stand + "_lauf" + str(i), seed + 1, basis + "_lauf" + str(i) + "_blau.png",
      staerke, prompt_lauf, stand); danach, wenn es eine Schlag-Haltung gibt (nicht None), für i = 1 ... 8
      folgeeintrag(stand + "_schlag" + str(i), seed + 2, basis + "_schlag" + str(i) + "_blau.png", staerke,
      prompt_schlag, stand); alle Lauf- und Schlagbilder einer Figur stehen beieinander, Figur für Figur;
    - aeg_arbeit (nur Dorfbewohner): für jede Arbeit (Index k in der Reihenfolge von ARBEITEN) und i = 1 ... 6
      bildeintrag(stand + "_" + arbeit + str(i), seed + 10 + k, "Einheiten/" + unterordner + "dorfbewohner_" + arbeit
      + str(i) + "_blau.png", staerke, prompt_arbeit, f) - mit dem f des Standbilds dieses Zeitalters.
    Prompts: Dorfbewohner DORF.format(kleidung=KLEIDUNG[zeitalter], haltung=STAND bzw. LAUF_DORF bzw.
    ARBEITEN[arbeit]); Soldat beschreibung + ", " + STEHT bzw. GEHT bzw. die Schlag-Haltung."""
    figuren = []
    for zeitalter, unterordner, staerke, seed in ZEITALTER:
        figuren.append({
            "dorf": True,
            "zeitalter": zeitalter,
            "unterordner": unterordner,
            "staerke": staerke,
            "seed": seed,
        })
    for soldat, (beschreibung, schlag_haltung, staerke, seed) in SOLDATEN.items():
        figuren.append({
            "dorf": False,
            "soldat": soldat,
            "beschreibung": beschreibung,
            "schlag_haltung": schlag_haltung,
            "staerke": staerke,
            "seed": seed,
        })

    stand_bilder = []
    folgen_bilder = []
    arbeit_bilder = []
    for figur in figuren:
        staerke = figur["staerke"]
        seed = figur["seed"]
        schlag_haltung = None
        if figur["dorf"]:
            zeitalter = figur["zeitalter"]
            unterordner = figur["unterordner"]
            stand = "aeg_dorfbewohner_" + zeitalter
            basis = "Einheiten/" + unterordner + "dorfbewohner"
            prompt_stand = DORF.format(kleidung=KLEIDUNG[zeitalter], haltung=STAND)
            prompt_lauf = DORF.format(kleidung=KLEIDUNG[zeitalter], haltung=LAUF_DORF)
        else:
            soldat = figur["soldat"]
            beschreibung = figur["beschreibung"]
            schlag_haltung = figur["schlag_haltung"]
            stand = "aeg_" + soldat
            basis = "Einheiten/" + soldat
            prompt_stand = beschreibung + ", " + STEHT
            prompt_lauf = beschreibung + ", " + GEHT

        f = HOEHE / content_groesse(basis + "_blau.png")[1]
        stand_bilder.append(bildeintrag(
            stand, GEWAEHLT.get(stand, seed), basis + "_blau.png", staerke, prompt_stand, f
        ))
        for i in range(1, 9):
            folgen_bilder.append(folgeeintrag(
                stand + "_lauf" + str(i), seed + 1,
                basis + "_lauf" + str(i) + "_blau.png", staerke, prompt_lauf, stand
            ))
        if schlag_haltung is not None:
            prompt_schlag = beschreibung + ", " + schlag_haltung
            for i in range(1, 9):
                folgen_bilder.append(folgeeintrag(
                    stand + "_schlag" + str(i), seed + 2,
                    basis + "_schlag" + str(i) + "_blau.png", staerke, prompt_schlag, stand
                ))
        if figur["dorf"]:
            for k, (arbeit, haltung) in enumerate(ARBEITEN.items()):
                prompt_arbeit = DORF.format(kleidung=KLEIDUNG[zeitalter], haltung=ARBEITEN[arbeit])
                for i in range(1, 7):
                    arbeit_bilder.append(bildeintrag(
                        stand + "_" + arbeit + str(i), seed + 10 + k,
                        "Einheiten/" + unterordner + "dorfbewohner_" + arbeit + str(i) + "_blau.png",
                        staerke, prompt_arbeit, f
                    ))

    def gruppe(bilder):
        return {
            "_hinweis": HINWEIS,
            "groesse": [592, 976],
            "schritte": SCHRITTE,
            "cfg": 3.0,
            "freistellen": True,
            "spielerfarben": True,
            "stil": STIL,
            "negativ": NEGATIV,
            "bilder": bilder,
        }

    return {
        STAND_GRUPPE: gruppe(stand_bilder),
        FOLGEN_GRUPPE: gruppe(folgen_bilder),
        ARBEIT_GRUPPE: gruppe(arbeit_bilder),
    }


def main() -> None:
    """VERTRAG: datei = Path(sys.argv[1]) wenn ein Argument da ist, sonst DATEI. Liest sie (utf-8) als JSON, setzt
    daten[name] = gruppe für jede Gruppe aus gruppen() (eine vorhandene Gruppe gleichen Namens bleibt an ihrer
    Stelle, eine neue kommt ans Ende), schreibt json.dumps(daten, ensure_ascii=False, indent=1) + "\\n" zurück
    (utf-8) und druckt f"eingetragen: {a} Standbilder, {b} Geh- und Schlagbilder, {c} Arbeitsbilder" mit den
    Längen der drei Bildlisten."""
    if len(sys.argv) > 1:
        datei = Path(sys.argv[1])
    else:
        datei = Path(DATEI)
    daten = json.loads(datei.read_text(encoding="utf-8"))
    for name, gruppe in gruppen().items():
        daten[name] = gruppe
    datei.write_text(json.dumps(daten, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    stand = daten[STAND_GRUPPE]["bilder"]
    folgen = daten[FOLGEN_GRUPPE]["bilder"]
    arbeit = daten[ARBEIT_GRUPPE]["bilder"]
    print(f"eingetragen: {len(stand)} Standbilder, {len(folgen)} Geh- und Schlagbilder, {len(arbeit)} Arbeitsbilder")


if __name__ == "__main__":
    main()
