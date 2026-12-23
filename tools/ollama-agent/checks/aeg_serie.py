"""Abnahme AE6: tools/bilder/aegypten_einheiten_serie.py (die drei Gruppen der ägyptischen Einheiten).

Läuft das Skript auf einer Kopie von bilder.json und prüft:
  - Ausgabe, Rückgabe 0, die echte bilder.json bleibt unberührt, andere Gruppen bleiben gleich und an ihrer Stelle;
  - die Daten (ZEITALTER, ARBEITEN, SOLDATEN, Konstanten) sind die des Gerüsts; Schlagbilder mit CN_SCHLAG 0,85;
  - aeg_stand 26, aeg_folgen 360, aeg_arbeit 168 Einträge, Gruppenfelder, Schlüssel in Reihenfolge;
  - jedes "sommer" liegt in Content, "zielgroesse" ist seine Größe, "ziel" der Name unter Einheiten/aegypten/;
  - Leinwand und Höhe aus leinwand() mit dem Maßstab des Standbilds, Standbilder HOEHE hoch;
  - Seeds (Stand, Lauf + 1, Schlag + 2, Arbeit + 10 + k, GEWAEHLT), Stärke, cn, Prompts;
  - zweimal laufen ergibt dieselbe Datei; ein GEWAEHLT-Seed wirkt nur auf sein Standbild.

    ~/Apps/ComfyUI/venv/bin/python tools/ollama-agent/checks/aeg_serie.py [eintraege]
("eintraege": nur content_groesse, bildeintrag und folgeeintrag - für den ersten Teilauftrag)
"""
import importlib.util
import json
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image

WURZEL = Path(__file__).resolve().parents[3]
BILDER = WURZEL / "tools/bilder"
SKRIPT = BILDER / "aegypten_einheiten_serie.py"
GERUEST = WURZEL / "tools/ollama-agent/vorbereitet/aeg_einheiten/geruest_serie.py"
CONTENT = WURZEL / "AgeOfEvolutions/AgeOfEvolutions.Core/Content"
fehler = []


def pruefe(bed, text):
    if not bed:
        fehler.append(text)
    return bed


def lade(pfad, name):
    sys.path.insert(0, str(BILDER))
    spec = importlib.util.spec_from_file_location(name, pfad)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def ziel_von(sommer):
    return "Einheiten/aegypten/" + sommer[len("Einheiten/"):-len("_blau.png")] + ".png"


def groesse(sommer):
    with Image.open(CONTENT / sommer) as b:
        return [b.width, b.height]


def main():
    if not pruefe(SKRIPT.exists(), f"{SKRIPT} fehlt"):
        return
    g = lade(GERUEST, "geruest_serie_probe")
    s = lade(SKRIPT, "serie_probe")
    pruefe(getattr(s, "CN_SCHLAG", None) == 0.85, f"CN_SCHLAG ist {getattr(s, 'CN_SCHLAG', None)!r} statt 0.85")
    for name in ("ZEITALTER", "ARBEITEN", "SOLDATEN", "GEWAEHLT", "HOEHE", "CN", "SCHRITTE", "ZIEL", "HINWEIS",
                 "STAND_GRUPPE", "FOLGEN_GRUPPE", "ARBEIT_GRUPPE", "LAUF_DORF", "STEHT", "GEHT", "HIEB"):
        pruefe(getattr(s, name, None) == getattr(g, name), f"{name} weicht vom Gerüst ab")
    af = lade(BILDER / "aegypten_folgen.py", "folgen_probe")
    rz = lade(BILDER / "aegypten_einheiten_rezepte.py", "rezepte_probe")
    if "eintraege" in sys.argv[1:]:
        pruefe(s.content_groesse("Einheiten/miliz_schlag4_blau.png") == [340, 276], "content_groesse falsch")
        lw, rahmen = af.leinwand(281, 305, 880 / 234)
        soll = {"name": "x_holz1", "seed": 5, "ziel": "Einheiten/aegypten/feudal/dorfbewohner_holz1.png",
                "sommer": "Einheiten/feudal/dorfbewohner_holz1_blau.png", "maske_art": "figur",
                "vorlage": "x_holz1_vorlage.png", "maske": {"datei": "x_holz1_figurmaske.png"}, "staerke": 0.75,
                "cn": 0.5, "groesse": lw, "hoehe": rahmen[3], "zielgroesse": [281, 305], "prompt": "P" + rz.GLEICH}
        ist = s.bildeintrag("x_holz1", 5, "Einheiten/feudal/dorfbewohner_holz1_blau.png", 0.75, "P", 880 / 234)
        pruefe(ist == soll and list(ist) == list(soll), f"bildeintrag: {ist}")
        soll = {"name": "m_lauf2", "seed": 9, "ziel": "Einheiten/aegypten/miliz_lauf2.png",
                "sommer": "Einheiten/miliz_lauf2_blau.png", "folge_von": {"gruppe": "aeg_stand", "name": "aeg_miliz"},
                "vorlage": "m_lauf2_vorlage.png", "maske": {"datei": "m_lauf2_figurmaske.png"}, "staerke": 0.62,
                "cn": 0.5, "zielgroesse": [128, 216], "prompt": "Q" + rz.GLEICH}
        ist = s.folgeeintrag("m_lauf2", 9, "Einheiten/miliz_lauf2_blau.png", 0.62, "Q", "aeg_miliz")
        pruefe(ist == soll and list(ist) == list(soll), f"folgeeintrag: {ist}")
        ist = s.folgeeintrag("m_schlag2", 9, "Einheiten/miliz_schlag2_blau.png", 0.62, "Q", "aeg_miliz")
        pruefe(ist.get("cn") == 0.85, f"folgeeintrag: Schlagbild mit cn {ist.get('cn')} statt CN_SCHLAG 0.85")
        return

    echt = (BILDER / "bilder.json").read_bytes()
    with tempfile.TemporaryDirectory() as tmp:
        kopie = Path(tmp) / "bilder.json"
        shutil.copy(BILDER / "bilder.json", kopie)
        vorher = json.loads(kopie.read_text(encoding="utf-8"))
        lauf = subprocess.run([sys.executable, str(SKRIPT), str(kopie)], capture_output=True, text=True, cwd=WURZEL)
        if not pruefe(lauf.returncode == 0, f"Rückgabe {lauf.returncode}: {lauf.stderr[-800:]}"):
            return
        pruefe(lauf.stdout.strip() == "eingetragen: 26 Standbilder, 360 Geh- und Schlagbilder, 168 Arbeitsbilder",
               f"Ausgabe {lauf.stdout.strip()!r}")
        text = kopie.read_text(encoding="utf-8")
        daten = json.loads(text)
        pruefe(text == json.dumps(daten, ensure_ascii=False, indent=1) + "\n", "nicht mit indent 1 und Zeilenende geschrieben")
        alte = [k for k in vorher if k not in ("aeg_stand", "aeg_folgen", "aeg_arbeit")]
        pruefe([k for k in daten if k in alte] == alte, "die Reihenfolge der anderen Gruppen hat sich geändert")
        pruefe(all(daten[k] == vorher[k] for k in alte), "andere Gruppen verändert")
        neu = [k for k in daten if k not in alte]
        if "aeg_stand" not in vorher:
            pruefe(list(daten)[-3:] == ["aeg_stand", "aeg_folgen", "aeg_arbeit"], f"neue Gruppen nicht am Ende: {neu}")
        else:
            pruefe(list(daten) == list(vorher), "vorhandene Gruppen nicht an ihrer Stelle ersetzt")

        kopf = ["_hinweis", "groesse", "schritte", "cfg", "freistellen", "spielerfarben", "stil", "negativ", "bilder"]
        for gname in ("aeg_stand", "aeg_folgen", "aeg_arbeit"):
            gr = daten.get(gname, {})
            pruefe(list(gr) == kopf, f"{gname}: Schlüssel {list(gr)}")
            pruefe([gr.get(k) for k in kopf[:-1]] == [g.HINWEIS, [592, 976], 30, 3.0, True, True, rz.STIL, rz.NEGATIV],
                   f"{gname}: Gruppenfelder falsch")
        stand = daten["aeg_stand"]["bilder"]
        folgen = daten["aeg_folgen"]["bilder"]
        arbeit = daten["aeg_arbeit"]["bilder"]
        pruefe((len(stand), len(folgen), len(arbeit)) == (26, 360, 168), f"Anzahl {len(stand)}/{len(folgen)}/{len(arbeit)}")
        namen = [e["name"] for e in stand + folgen + arbeit]
        pruefe(len(namen) == len(set(namen)), "Namen doppelt")

        # Erwartung aus den Daten des Gerüsts
        figuren = [(f"aeg_dorfbewohner_{z}", f"Einheiten/{u}dorfbewohner", st, sd, None, z) for z, u, st, sd in g.ZEITALTER]
        figuren += [(f"aeg_{n}", f"Einheiten/{n}", v[2], v[3], v, None) for n, v in g.SOLDATEN.items()]
        pruefe([e["name"] for e in stand] == [f[0] for f in figuren], "Standbilder: Namen oder Reihenfolge falsch")
        erw_folgen, erw_arbeit = [], []
        bild_k = ["name", "seed", "ziel", "sommer", "maske_art", "vorlage", "maske", "staerke", "cn", "groesse", "hoehe",
                  "zielgroesse", "prompt"]
        folge_k = ["name", "seed", "ziel", "sommer", "folge_von", "vorlage", "maske", "staerke", "cn", "zielgroesse", "prompt"]

        def bild(name, seed, sommer, st, prompt, f):
            w, h = groesse(sommer)
            lw, rahmen = af.leinwand(w, h, f)
            return {"name": name, "seed": seed, "ziel": ziel_von(sommer), "sommer": sommer, "maske_art": "figur",
                    "vorlage": name + "_vorlage.png", "maske": {"datei": name + "_figurmaske.png"}, "staerke": st,
                    "cn": 0.5, "groesse": lw, "hoehe": rahmen[3], "zielgroesse": [w, h], "prompt": prompt + rz.GLEICH}

        def folge(name, seed, sommer, st, prompt, stand_name):
            return {"name": name, "seed": seed, "ziel": ziel_von(sommer), "sommer": sommer,
                    "folge_von": {"gruppe": "aeg_stand", "name": stand_name}, "vorlage": name + "_vorlage.png",
                    "maske": {"datei": name + "_figurmaske.png"}, "staerke": st,
                    "cn": 0.85 if "_schlag" in name else 0.5,
                    "zielgroesse": groesse(sommer), "prompt": prompt + rz.GLEICH}

        erw_stand = []
        for name, basis, st, sd, sold, zeit in figuren:
            f = 880 / groesse(basis + "_blau.png")[1]
            if zeit:
                p = lambda haltung: rz.DORF.format(kleidung=rz.KLEIDUNG[zeit], haltung=haltung)
                ps, pl, pa = p(rz.STAND), p(g.LAUF_DORF), None
            else:
                ps, pl, pa = sold[0] + ", " + g.STEHT, sold[0] + ", " + g.GEHT, (sold[0] + ", " + sold[1]) if sold[1] else None
            erw_stand.append(bild(name, g.GEWAEHLT.get(name, sd), basis + "_blau.png", st, ps, f))
            for i in range(1, 9):
                erw_folgen.append(folge(f"{name}_lauf{i}", sd + 1, f"{basis}_lauf{i}_blau.png", st, pl, name))
            if pa:
                for i in range(1, 9):
                    erw_folgen.append(folge(f"{name}_schlag{i}", sd + 2, f"{basis}_schlag{i}_blau.png", st, pa, name))
            if zeit:
                for k, (arb, haltung) in enumerate(g.ARBEITEN.items()):
                    for i in range(1, 7):
                        erw_arbeit.append(bild(f"{name}_{arb}{i}", sd + 10 + k, f"{basis}_{arb}{i}_blau.png", st, p(haltung), f))
        for ist, soll, art in ((stand, erw_stand, "Standbild"), (folgen, erw_folgen, "Folgenbild"), (arbeit, erw_arbeit, "Arbeitsbild")):
            falsch = [(a.get("name"), [k for k in set(a) | set(b) if a.get(k) != b.get(k)]) for a, b in zip(ist, soll) if a != b]
            pruefe(not falsch, f"{art}: {len(falsch)} Einträge weichen ab, etwa {falsch[:2]}")
            reihen = [(a.get("name"), list(a)) for a in ist if list(a) != (bild_k if art != "Folgenbild" else folge_k)]
            pruefe(not reihen, f"{art}: Schlüsselreihenfolge falsch, etwa {reihen[:1]}")
        pruefe(all(e["hoehe"] == 880 for e in stand), "Standbilder nicht 880 hoch")
        fehlen = [e["sommer"] for e in stand + folgen + arbeit if not (CONTENT / e["sommer"]).exists()]
        pruefe(not fehlen, f"sommer fehlt in Content: {fehlen[:3]}")

        # zweimal: dieselbe Datei
        lauf2 = subprocess.run([sys.executable, str(SKRIPT), str(kopie)], capture_output=True, text=True, cwd=WURZEL)
        pruefe(lauf2.returncode == 0 and kopie.read_text(encoding="utf-8") == text, "zweiter Lauf ändert die Datei")

    # GEWAEHLT wirkt nur auf das Standbild
    alt_gewaehlt = dict(s.GEWAEHLT)
    s.GEWAEHLT["aeg_miliz"] = 12345
    try:
        gr = s.gruppen()
        miliz = [e for e in gr["aeg_stand"]["bilder"] if e["name"] == "aeg_miliz"]
        pruefe(miliz and miliz[0]["seed"] == 12345, "GEWAEHLT wirkt nicht auf das Standbild")
        pruefe(all(e["seed"] != 12345 for e in gr["aeg_folgen"]["bilder"]), "GEWAEHLT wirkt auch auf die Folgenbilder")
    finally:
        s.GEWAEHLT.clear()
        s.GEWAEHLT.update(alt_gewaehlt)
    pruefe((BILDER / "bilder.json").read_bytes() == echt, "die echte bilder.json wurde verändert")


if __name__ == "__main__":
    main()
    if fehler:
        print(f"NICHT ERFÜLLT ({len(fehler)}):")
        for f in fehler:
            print("  - " + f)
        sys.exit(1)
    print("ok: aegypten_einheiten_serie.py")
