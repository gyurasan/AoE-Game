"""Abnahme AE5: tools/bilder/aegypten_folgen.py (Vorlagen der Geh- und Schlagbilder vom ägyptischen Standbild).

Mit künstlichen Bildern, deren Ergebnis feststeht:
  - quadrat: gegen eine einfache Schleife (dehnen, schrumpfen, Rand, r = 0);
  - versatz: ein Standbild, um (3, 2) verschoben, im größeren Folgenbild mit anderen Beinen; ein leichter
    Farbstich im Rumpf (unter TOLERANZ) stört nicht; Gleichstand nimmt den ersten Versatz;
  - geaendert: Beine geändert, Rumpf gleich, ein einzelnes abweichendes Pixel fällt beim Öffnen heraus;
    ein dünner Strich, der an einem neuen Bein hängt, bleibt (Öffnen mit Rekonstruktion), ein freier dünner
    Strich nicht; was nur das Standbild hat, weit weg vom Umriss des Folgenbilds, kommt nicht in die Maske;
  - leinwand: feste Zahlen;
  - vorlage_und_maske: im Rumpf die Pixel des ägyptischen Standbilds, in den Beinen das europäische Folgenbild,
    die Maske weiß über den Beinen und schwarz über dem Rumpf; außerhalb des Umrisses des Folgenbilds kein
    Pixel des Standbilds; Vorlage und Maske gleich einer Rechnung nach dem Vertrag (weich hochgezogene Maske,
    Standbild läuft in der Maske weich aus, nur im Umriss);
  - main: in einer Kopie von HIER und CONTENT - groesse und ausschnitt eingetragen, andere Gruppen gleich,
    indent 1; fehlt das Standbild, Rückgabe 1; ohne Gruppe Rückgabe 2.

    ~/Apps/ComfyUI/venv/bin/python tools/ollama-agent/checks/aeg_folgen.py [rechnen]
("rechnen": nur quadrat, versatz, geaendert und leinwand - für den ersten Teilauftrag)
"""
import importlib.util
import json
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageFilter

WURZEL = Path(__file__).resolve().parents[3]
DATEI = WURZEL / "tools/bilder/aegypten_folgen.py"
fehler = []


def pruefe(bed, text):
    if not bed:
        fehler.append(text)
    return bed


def lade():
    spec = importlib.util.spec_from_file_location("aegypten_folgen_probe", DATEI)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def quadrat_ref(feld, r, dehnen):
    h, w = feld.shape
    aus = np.zeros_like(feld)
    for y in range(h):
        for x in range(w):
            werte = []
            for dy in range(-r, r + 1):
                for dx in range(-r, r + 1):
                    yy, xx = y + dy, x + dx
                    werte.append(feld[yy, xx] if 0 <= yy < h and 0 <= xx < w else (not dehnen))
            aus[y, x] = max(werte) if dehnen else min(werte)
    return aus


ROT, BLAU, GRUEN, BRAUN = (200, 30, 30), (30, 60, 220), (40, 170, 60), (120, 70, 30)


def figur(breite, hoehe, ox, oy, beine_x, stich=0, fleck=None):
    """RGBA-Feld: Rumpf (Kopf blau, Körper rot) an (ox, oy), darunter zwei braune Beine bei beine_x."""
    f = np.zeros((hoehe, breite, 4), int)
    f[oy + 2:oy + 10, ox + 14:ox + 26] = (*BLAU, 255)
    f[oy + 10:oy + 36, ox + 8:ox + 32] = (min(255, ROT[0] + stich), ROT[1], ROT[2], 255)
    for bx in beine_x:
        f[oy + 36:oy + 58, ox + bx:ox + bx + 7] = (*BRAUN, 255)
    if fleck:
        f[oy + fleck[1], ox + fleck[0]] = (*GRUEN, 255)
    return f


def stand_extra():
    """Das Standbild mit einem breiten Block (Spalten 36 bis 38, Zeilen 12 bis 30) und einem dünnen Strich
    (Spalte 2, Zeilen 40 bis 56), die das Folgenbild nicht hat - wie das erhobene Schwert und alte Beine."""
    f = figur(40, 60, 0, 0, (11, 22))
    f[12:31, 36:39] = (*GRUEN, 255)
    f[40:57, 2] = (*GRUEN, 255)
    return f


def hart(feld):
    return Image.fromarray(np.where(feld, 255, 0).astype(np.uint8), "L")


def vorlage_ref(m, stand_eu, bild_eu, stand_aeg, st_rahmen):
    """Vorlage und Maske nach dem Vertrag gerechnet (mit versatz, geaendert, leinwand, quadrat des Skripts)."""
    stand_bild = Image.open(stand_eu).convert("RGBA")
    bild_bild = Image.open(bild_eu).convert("RGBA")
    stand, bild = np.array(stand_bild, dtype=np.int32), np.array(bild_bild, dtype=np.int32)
    f = st_rahmen[2] / stand.shape[1]
    ox, oy = m.versatz(stand, bild)
    neu = m.geaendert(stand, bild, ox, oy)
    groesse, rahmen = m.leinwand(bild.shape[1], bild.shape[0], f)
    x, y, w, h = rahmen
    vorlage = Image.new("RGBA", groesse, (255, 255, 255, 255))
    vorlage.alpha_composite(bild_bild.resize((w, h), Image.LANCZOS), (x, y))
    sx, sy, sw, sh = st_rahmen
    aeg = Image.open(stand_aeg).convert("RGB").crop((sx, sy, sx + sw, sy + sh))
    aeg = aeg.resize((round(stand.shape[1] * f), round(stand.shape[0] * f)), Image.LANCZOS)
    ax, ay = x + round(ox * f), y + round(oy * f)
    maske = Image.new("L", groesse, 0)
    maske.paste(hart(neu).resize((w, h), Image.BILINEAR).filter(ImageFilter.GaussianBlur(1.5 * f))
                .point(lambda p: 255 if p >= 128 else 0), (x, y))
    umriss = Image.new("L", groesse, 0)
    umriss.paste(hart(m.quadrat(bild[..., 3] > 128, 1, True)).resize((w, h), Image.BILINEAR)
                 .point(lambda p: 255 if p >= 128 else 0), (x, y))
    r = round(1.5 * f)
    weich = maske.filter(ImageFilter.MinFilter(2 * r + 1)).filter(ImageFilter.GaussianBlur(r))
    erhalten = ImageChops.multiply(weich.point(lambda p: 255 - p), umriss)
    vorlage.paste(aeg, (ax, ay), erhalten.crop((ax, ay, ax + aeg.width, ay + aeg.height)))
    return (np.asarray(vorlage.convert("RGB")).astype(int),
            np.asarray(maske.filter(ImageFilter.GaussianBlur(3))).astype(int))


def speichere(feld, pfad):
    Image.fromarray(feld.astype(np.uint8), "RGBA").save(pfad)


def main():
    if not pruefe(DATEI.exists(), f"{DATEI} fehlt"):
        return
    m = lade()
    for name, wert in (("RAND", 48), ("TOLERANZ", 40), ("SUCHE", 12), ("OEFFNEN", 1), ("SCHLIESSEN", 3), ("DEHNEN", 3),
                       ("WEICH", 3), ("UMRISS", 1), ("UEBERGANG", 1.5)):
        pruefe(getattr(m, name, None) == wert, f"{name} ist {getattr(m, name, None)!r} statt {wert}")

    rng = np.random.default_rng(5)
    for r in (0, 1, 2):
        for dehnen in (True, False):
            feld = rng.random((9, 11)) > 0.6
            ist = m.quadrat(feld.copy(), r, dehnen)
            pruefe(ist.dtype == bool and np.array_equal(ist, quadrat_ref(feld, r, dehnen)),
                   f"quadrat(r={r}, dehnen={dehnen}) falsch")

    stand = figur(40, 60, 0, 0, (11, 22))
    bild = figur(52, 66, 3, 2, (5, 27), stich=25)   # Beine gespreizt, Rumpf leicht anders gefärbt
    pruefe(m.versatz(stand, bild) == (3, 2), f"versatz {m.versatz(stand, bild)} statt (3, 2)")
    leer = np.zeros((10, 10, 4), int)
    pruefe(m.versatz(leer, np.zeros((12, 12, 4), int)) == (-12, -12), "versatz: Gleichstand nimmt nicht den ersten Versatz")

    neu = m.geaendert(stand, figur(52, 66, 3, 2, (5, 27), fleck=(20, 20)), 3, 2)
    pruefe(neu.shape == (66, 52) and neu.dtype == bool, f"geaendert: Form {getattr(neu, 'shape', None)}")
    pruefe(not neu[2 + 20, 3 + 20], "geaendert: ein einzelnes abweichendes Pixel im Rumpf bleibt in der Maske")
    pruefe(not neu[2 + 20, 3 + 12:3 + 28].any(), "geaendert: der gleiche Rumpf ist in der Maske")
    pruefe(neu[2 + 45, 3 + 6] and neu[2 + 45, 3 + 30], "geaendert: die neuen Beine fehlen in der Maske")
    pruefe(neu[2 + 45, 3 + 13] and neu[2 + 45, 3 + 24], "geaendert: die alten Beine (jetzt leer) fehlen in der Maske")
    pruefe(neu[2 + 34, 3 + 10], "geaendert: um DEHNEN gedehnt fehlt (Rumpf knapp über den Beinen)")
    pruefe(not neu[2 + 30, 3 + 20], "geaendert: zu weit gedehnt")
    # dünner Strich am rechten neuen Bein (Folgenbild, Zeile 2+50, Spalten 3+34 bis 3+46) und ein freier Strich
    # (Zeile 64, Spalten 40 bis 48); im Standbild ein breiter Block nur dort, weit weg vom Folgenbild
    mit_strich = figur(52, 66, 3, 2, (5, 27))
    mit_strich[2 + 50, 3 + 34:3 + 47] = (*GRUEN, 255)
    mit_strich[64, 40:49] = (*GRUEN, 255)
    neu2 = m.geaendert(stand_extra(), mit_strich, 3, 2)
    pruefe(neu2[2 + 50, 3 + 44], "geaendert: der dünne Strich am Bein fehlt in der Maske (Öffnen mit Rekonstruktion)")
    pruefe(not neu2[64, 45], "geaendert: ein freier dünner Strich bleibt in der Maske (Öffnen fehlt)")
    pruefe(not neu2[2 + 20, 3 + 37], "geaendert: was nur das Standbild hat, weit weg vom Umriss, ist in der Maske")
    pruefe(neu2[2 + 34, 3 + 10] and not neu2[2 + 20, 3 + 20], "geaendert: mit Strich und Block Rumpf oder Beine falsch")

    pruefe(m.leinwand(128, 234, 880 / 234) == ([592, 976], [55, 48, 481, 880]),
           f"leinwand(128, 234, ...) {m.leinwand(128, 234, 880 / 234)}")
    pruefe(m.leinwand(340, 276, 4.0) == ([1456, 1200], [48, 48, 1360, 1104]),
           f"leinwand(340, 276, 4) {m.leinwand(340, 276, 4.0)}")
    if "rechnen" in sys.argv[1:]:
        return

    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        speichere(stand_extra(), tmp / "stand_eu.png")
        speichere(bild, tmp / "bild_eu.png")
        # ägyptisches Standbild: Leinwand 300 x 340, Rahmen [70, 40, 160, 240] (f = 4), Figur grün, Rest weiß
        aeg = np.full((340, 300, 3), 255, np.uint8)
        aeg[40:40 + 240, 70:70 + 160][stand_extra()[..., 3].repeat(4, 0).repeat(4, 1) > 128] = GRUEN
        Image.fromarray(aeg, "RGB").save(tmp / "aeg_roh.png")
        ordner = tmp / "aus"
        ordner.mkdir()
        groesse, rahmen, anteil = m.vorlage_und_maske(tmp / "stand_eu.png", tmp / "bild_eu.png", tmp / "aeg_roh.png",
                                                     [70, 40, 160, 240], ordner, "x", True)
        pruefe(groesse == m.leinwand(52, 66, 4.0)[0] and rahmen == m.leinwand(52, 66, 4.0)[1],
               f"vorlage_und_maske: Leinwand {groesse} / Rahmen {rahmen}")
        pruefe(0.0 < anteil < 0.5, f"vorlage_und_maske: Maskenanteil {anteil}")
        for n in ("x_vorlage.png", "x_figurmaske.png", "x_pruefen.png"):
            pruefe((ordner / n).exists(), f"vorlage_und_maske: {n} fehlt")
        if (ordner / "x_vorlage.png").exists() and (ordner / "x_figurmaske.png").exists():
            v = np.asarray(Image.open(ordner / "x_vorlage.png"))
            mk = np.asarray(Image.open(ordner / "x_figurmaske.png"))
            pruefe(Image.open(ordner / "x_vorlage.png").mode == "RGB", "Vorlage nicht RGB")
            pruefe(Image.open(ordner / "x_figurmaske.png").mode == "L", "Figurmaske nicht L")
            x, y = rahmen[0], rahmen[1]
            # Rumpfmitte (Bild (3+20, 2+20)) -> grün vom ägyptischen Standbild, Maske schwarz
            py, px = y + (2 + 20) * 4 + 2, x + (3 + 20) * 4 + 2
            pruefe(tuple(v[py, px]) == GRUEN, f"Vorlage im Rumpf {tuple(v[py, px])} statt grün (ägyptisches Standbild)")
            pruefe(mk[py, px] == 0, f"Maske im Rumpf {mk[py, px]} statt 0")
            # neues Bein (Bild (3+8, 2+48)) -> braun vom europäischen Folgenbild, Maske weiß
            py, px = y + (2 + 48) * 4 + 2, x + (3 + 8) * 4 + 2
            pruefe(np.abs(v[py, px].astype(int) - BRAUN).max() <= 6, f"Vorlage im neuen Bein {tuple(v[py, px])} statt braun")
            pruefe(mk[py, px] == 255, f"Maske im neuen Bein {mk[py, px]} statt 255")
            # Hintergrund weit weg: weiß, Maske 0
            pruefe(tuple(v[5, 5]) == (255, 255, 255) and mk[5, 5] == 0, "Hintergrund nicht weiß oder in der Maske")
            # Block nur im Standbild (Bild (3+37, 2+20)): weiß, nicht in der Maske; dünner Strich (Bild (3+2, 2+50)): weiß
            py, px = y + (2 + 20) * 4 + 2, x + (3 + 37) * 4 + 2
            pruefe(tuple(v[py, px]) == (255, 255, 255) and mk[py, px] == 0,
                   f"Block nur im Standbild: Vorlage {tuple(v[py, px])}, Maske {mk[py, px]} statt weiß und 0")
            py, px = y + (2 + 50) * 4 + 2, x + (3 + 2) * 4 + 2
            pruefe(v[py, px].min() >= 240, f"dünner Strich nur im Standbild in der Vorlage: {tuple(v[py, px])} statt weiß")
            rv, rm = vorlage_ref(m, tmp / "stand_eu.png", tmp / "bild_eu.png", tmp / "aeg_roh.png", [70, 40, 160, 240])
            if pruefe(rv.shape == v.shape and rm.shape == mk.shape, "Vorlage oder Maske: andere Größe als nach dem Vertrag"):
                dv, dm = np.abs(rv - v.astype(int)).max(), np.abs(rm - mk.astype(int)).max()
                pruefe(dv <= 2, f"Vorlage weicht bis {dv} von der Rechnung nach dem Vertrag ab")
                pruefe(dm <= 2, f"Figurmaske weicht bis {dm} von der Rechnung nach dem Vertrag ab")

        # main in einer Kopie
        hier = tmp / "bilder"
        content = tmp / "Content"
        (content / "Einheiten").mkdir(parents=True)
        speichere(stand, content / "Einheiten/a_blau.png")
        speichere(bild, content / "Einheiten/a_lauf1_blau.png")
        (hier / "ausgabe/st").mkdir(parents=True)
        Image.fromarray(aeg, "RGB").save(hier / "ausgabe/st/aeg_a_7_roh.png")
        katalog = {
            "andere": {"groesse": [8, 8], "bilder": [{"name": "z", "prompt": "ä"}]},
            "st": {"groesse": [300, 340], "bilder": [{"name": "aeg_a", "seed": 7, "sommer": "Einheiten/a_blau.png",
                                                     "ausschnitt": [70, 40, 160, 240]}]},
            "fo": {"groesse": [8, 8], "bilder": [{"name": "aeg_a_lauf1", "sommer": "Einheiten/a_lauf1_blau.png",
                                                  "folge_von": {"gruppe": "st", "name": "aeg_a"}},
                                                 {"name": "ohne", "prompt": "bleibt"}]},
        }
        (hier / "bilder.json").write_text(json.dumps(katalog, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        m.HIER, m.CONTENT = hier, content
        alt = sys.argv

        def aufruf(*args):
            sys.argv = ["aegypten_folgen.py", *args]
            try:
                m.main()
                return 0
            except SystemExit as e:
                return e.code if isinstance(e.code, int) else 1
            finally:
                sys.argv = alt
        pruefe(aufruf("fo") == 0, "main fo: Fehler")
        text = (hier / "bilder.json").read_text(encoding="utf-8")
        neu_k = json.loads(text)
        e = neu_k["fo"]["bilder"][0]
        pruefe(e.get("groesse") == groesse and e.get("ausschnitt") == rahmen,
               f"main: groesse/ausschnitt {e.get('groesse')}/{e.get('ausschnitt')} statt {groesse}/{rahmen}")
        pruefe(neu_k["andere"] == katalog["andere"] and neu_k["st"] == katalog["st"] and neu_k["fo"]["bilder"][1] == katalog["fo"]["bilder"][1],
               "main: andere Einträge verändert")
        pruefe(text == json.dumps(neu_k, ensure_ascii=False, indent=1) + "\n", "main: bilder.json nicht mit indent 1 und Zeilenende")
        pruefe((hier / "ausgabe/fo/aeg_a_lauf1_vorlage.png").exists(), "main: Vorlage fehlt in ausgabe/fo")
        pruefe(not (hier / "bilder.json.neu").exists(), "main: bilder.json.neu bleibt liegen")
        (hier / "ausgabe/st/aeg_a_7_roh.png").unlink()
        pruefe(aufruf("fo") == 1, "main: fehlendes Standbild gibt nicht 1")
        pruefe(aufruf() == 2, "main ohne Gruppe gibt nicht 2")
        pruefe(aufruf("gibtsnicht") == 1, "main: unbekannte Gruppe gibt nicht 1")


if __name__ == "__main__":
    main()
    if fehler:
        print(f"NICHT ERFÜLLT ({len(fehler)}):")
        for f in fehler:
            print("  - " + f)
        sys.exit(1)
    print("ok: aegypten_folgen.py")
