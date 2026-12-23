"""Vorlagen der Geh- und Schlagbilder für die ägyptische Kleidung (Nutzer 2026-12-22: „die gebäude sind zwar
egyptisch aber die Soldaten und dorfbewohner sehen nicht so aus“).

Jedes Folgenbild einzeln umzukleiden flackert: Ärmel und Schurz wechseln von Bild zu Bild (Probe 2026-12-22).
Die europäischen Folgenbilder sind aber aus dem Standbild gebaut (gang.py, schlag.py): beim Gehen bleibt der
Rumpf Pixel für Pixel, nur um das Auf und Ab verschoben, beim Schlagen bleiben die Beine. Darum kommt alles,
was im Folgenbild dem verschobenen europäischen Standbild gleicht, vom fertig gemalten ägyptischen Standbild;
nur der Rest (Beine, Waffenarm) liegt unter der Maske und wird mit qwen_image.py ("cn") neu gemalt - darunter
das europäische Folgenbild, damit Haltung und Umriss bleiben. Maßstab wie beim Standbild.

Nach der Probe 2026-12-22 (Laufzyklus des Dorfbewohners, Hiebe von Miliz, Späher und Paladin): die Maske wird
weich hochgezogen (sonst Treppen am Schurzsaum), das Standbild läuft in der Maske weich aus (sonst zeichnet das
ControlNet die Kante nach), es kommt nur in den Umriss des Folgenbilds (sonst bleiben alte Beine als Geister),
die Maske endet knapp außerhalb dieses Umrisses (sonst malt das Modell das erhobene Schwert des Standbilds
dorthin), und dünne Teile wie ein Speerschaft bleiben in der Maske, wenn sie an einem breiten hängen.

Zu jedem Eintrag mit "folge_von" in den genannten Gruppen von bilder.json:
  "sommer"     das europäische Folgenbild in Content, etwa Einheiten/miliz_lauf3_blau.png
  "folge_von"  {"gruppe": ..., "name": ...}: der Eintrag des Standbilds. Dessen "sommer" ist das europäische
               Standbild, "ausschnitt" sein Rahmen [x, y, w, h] auf der Leinwand, "seed" der gewählte Seed;
               das gemalte ägyptische Standbild ist ausgabe/<gruppe>/<name>_<seed>_roh.png.
Schreibt <name>_vorlage.png und <name>_figurmaske.png (mit --pruefen auch <name>_pruefen.png) nach
ausgabe/<gruppe>/ und trägt "groesse" (Leinwand) und "ausschnitt" (Rahmen des Folgenbilds) in den Eintrag.

Aufruf (Python der ComfyUI-venv, braucht numpy und Pillow):
    ~/Apps/ComfyUI/venv/bin/python tools/bilder/aegypten_folgen.py <gruppe> [<gruppe> ...] [--pruefen]
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageFilter

HIER = Path(__file__).resolve().parent
CONTENT = HIER.parents[1] / "AgeOfEvolutions" / "AgeOfEvolutions.Core" / "Content"
RAND = 48         # Luft um das Bild in der Leinwand (wie jahreszeiten_vorlagen.py)
TOLERANZ = 40     # so weit dürfen R, G, B abweichen und noch als gleich gelten (Verkleinern beim Übernehmen)
SUCHE = 12        # so weit (Content-Pixel) über den Rand hinaus wird der Versatz gesucht
OEFFNEN = 1       # einzelne abweichende Pixel im gleichen Rumpf fallen aus der Maske (Content-Pixel)
SCHLIESSEN = 3    # Lücken und Zacken bis zu dieser Breite schließen sich (Content-Pixel)
DEHNEN = 3        # danach wächst die Maske so weit, höchstens so weit über den Umriss des Folgenbilds
WEICH = 3         # Weichzeichnen der Maske (Leinwandpunkte)
UMRISS = 1        # das Standbild kommt nur so weit um den Umriss des Folgenbilds in die Vorlage (Content-Pixel)
UEBERGANG = 1.5   # so weit (Content-Pixel) läuft das Standbild in der Maske weich aus


def quadrat(feld: np.ndarray, r: int, dehnen: bool) -> np.ndarray:
    """VERTRAG: für ein bool-Feld das Maximum (dehnen) oder Minimum (sonst) über das Quadrat (2r+1) x (2r+1) um
    jeden Punkt; Punkte außerhalb des Felds zählen beim Dehnen als False, beim Schrumpfen als True.
    r = 0: eine unveränderte Kopie. Rückgabe: neues bool-Feld derselben Form."""
    if r == 0:
        return feld.copy()
    h, w = feld.shape
    gepolstert = np.pad(feld, r, mode="constant", constant_values=not dehnen)
    ergebnis = gepolstert[r:r + h, r:r + w].copy()
    for dy in range(2 * r + 1):
        for dx in range(2 * r + 1):
            ausschnitt = gepolstert[dy:dy + h, dx:dx + w]
            if dehnen:
                ergebnis |= ausschnitt
            else:
                ergebnis &= ausschnitt
    return ergebnis


def versatz(stand: np.ndarray, bild: np.ndarray) -> tuple:
    """stand, bild: RGBA-Felder (Form (Höhe, Breite, 4), int) aus Content.
    VERTRAG: der Versatz (ox, oy), um den das Standbild im Folgenbild liegt (Standpixel (sx, sy) fällt auf
    Bildpixel (sx + ox, sy + oy)). Geprüft werden alle oy in range(-SUCHE, hb - hs + SUCHE + 1) und alle
    ox in range(-SUCHE, wb - ws + SUCHE + 1) (ws, hs, wb, hb: Breite und Höhe von stand und bild). Gezählt wird
    je Versatz, wie viele deckende Standbild-Pixel (Alpha > 128) auf ein deckendes Bild-Pixel fallen, dessen
    R, G und B je höchstens TOLERANZ von ihnen abweichen. Der Versatz mit der größten Zahl gewinnt, bei
    Gleichstand der zuerst gefundene (oy außen, ox innen, beide aufsteigend). Rückgabe (ox, oy) als int."""
    hs, ws = stand.shape[0], stand.shape[1]
    hb, wb = bild.shape[0], bild.shape[1]
    deckend_stand = stand[..., 3] > 128
    deckend_bild = bild[..., 3] > 128
    rgb_stand = stand[..., :3].astype(np.int32)
    rgb_bild = bild[..., :3].astype(np.int32)
    beste_zahl = -1
    bestes = (-SUCHE, -SUCHE)
    for oy in range(-SUCHE, hb - hs + SUCHE + 1):
        for ox in range(-SUCHE, wb - ws + SUCHE + 1):
            # Überlappung: Standpixel (sx, sy) -> Bildpixel (sx + ox, sy + oy)
            sx0 = max(0, -ox)
            sy0 = max(0, -oy)
            sx1 = min(ws, wb - ox)
            sy1 = min(hs, hb - oy)
            zahl = 0
            if sx1 > sx0 and sy1 > sy0:
                a = deckend_stand[sy0:sy1, sx0:sx1]
                b = deckend_bild[sy0 + oy:sy1 + oy, sx0 + ox:sx1 + ox]
                if a.any() and b.any():
                    diff = np.abs(rgb_stand[sy0:sy1, sx0:sx1] - rgb_bild[sy0 + oy:sy1 + oy, sx0 + ox:sx1 + ox]).max(axis=2)
                    zahl = int((a & b & (diff <= TOLERANZ)).sum())
            if zahl > beste_zahl:
                beste_zahl = zahl
                bestes = (ox, oy)
    return int(bestes[0]), int(bestes[1])


def geaendert(stand: np.ndarray, bild: np.ndarray, ox: int, oy: int) -> np.ndarray:
    """VERTRAG: bool-Feld in der Größe des Folgenbilds (Höhe, Breite): True, wo neu gemalt werden muss.
    Das Standbild liegt um (ox, oy) verschoben darüber (wo es nicht hinreicht, gilt es als durchsichtig).
    Ein Pixel ist gleich, wenn beide durchsichtig sind (Alpha <= 128) oder beide deckend und R, G, B je
    höchstens TOLERANZ abweichen; alle anderen sind geändert. Danach öffnen: quadrat(.., OEFFNEN, False),
    dann quadrat(.., OEFFNEN, True); danach zurückholen, was an den Resten hängt: wiederholt
    quadrat(.., 1, True) & geändert, bis sich nichts mehr ändert (Öffnen mit Rekonstruktion: ein Speerschaft
    am Arm bleibt, einzelne Pixel nicht); dann schließen: quadrat(quadrat(.., SCHLIESSEN, True), SCHLIESSEN,
    False); zuletzt quadrat(.., DEHNEN, True) und davon nur, was in quadrat(deckend im Folgenbild, DEHNEN, True)
    liegt."""
    hb, wb = bild.shape[0], bild.shape[1]
    hs, ws = stand.shape[0], stand.shape[1]
    # Standbild auf die Leinwand des Folgenbilds legen (durchsichtig außerhalb)
    canvas = np.zeros((hb, wb, 4), dtype=stand.dtype)
    sx0 = max(0, -ox)
    sy0 = max(0, -oy)
    sx1 = min(ws, wb - ox)
    sy1 = min(hs, hb - oy)
    if sx1 > sx0 and sy1 > sy0:
        canvas[sy0 + oy:sy1 + oy, sx0 + ox:sx1 + ox] = stand[sy0:sy1, sx0:sx1]
    deckend_a = canvas[..., 3] > 128
    deckend_b = bild[..., 3] > 128
    diff = np.abs(canvas[..., :3].astype(np.int32) - bild[..., :3].astype(np.int32)).max(axis=2)
    gleich = (deckend_a & deckend_b & (diff <= TOLERANZ)) | (~deckend_a & ~deckend_b)
    geaendert_feld = ~gleich
    geaendert_feld = quadrat(geaendert_feld, OEFFNEN, False)
    geaendert_feld = quadrat(geaendert_feld, OEFFNEN, True)
    anders = ~gleich
    while True:
        weiter = quadrat(geaendert_feld, 1, True) & anders
        if (weiter == geaendert_feld).all():
            break
        geaendert_feld = weiter
    geaendert_feld = quadrat(quadrat(geaendert_feld, SCHLIESSEN, True), SCHLIESSEN, False)
    geaendert_feld = quadrat(geaendert_feld, DEHNEN, True) & quadrat(deckend_b, DEHNEN, True)
    return geaendert_feld


def leinwand(breite: int, hoehe: int, f: float) -> tuple:
    """VERTRAG: Leinwand und Rahmen eines Content-Bilds breite x hoehe im Maßstab f: w = round(breite * f),
    h = round(hoehe * f); lw = w + 2 * RAND und lh = h + 2 * RAND, je auf das nächste Vielfache von 16
    aufgerundet; x = (lw - w) // 2, y = lh - RAND - h (die Füße stehen wie in jahreszeiten_vorlagen.py
    RAND über der Unterkante). Rückgabe ([lw, lh], [x, y, w, h]) - zwei Listen aus int."""
    w = round(breite * f)
    h = round(hoehe * f)
    lw = math.ceil((w + 2 * RAND) / 16) * 16
    lh = math.ceil((h + 2 * RAND) / 16) * 16
    x = (lw - w) // 2
    y = lh - RAND - h
    return [int(lw), int(lh)], [int(x), int(y), int(w), int(h)]


def vorlage_und_maske(stand_eu: Path, bild_eu: Path, stand_aeg: Path, stand_rahmen: list, ordner: Path,
                      name: str, pruefen: bool) -> tuple:
    """VERTRAG:
    - stand und bild: stand_eu und bild_eu als RGBA, als int-Felder; f = stand_rahmen[2] / Breite von stand;
      (ox, oy) = versatz(stand, bild); neu = geaendert(stand, bild, ox, oy);
    - (groesse, rahmen) = leinwand(Breite von bild, Höhe von bild, f); x, y, w, h = rahmen;
    - vorlage: weiße RGBA-Leinwand der Größe groesse, darauf bild_eu (RGBA) auf (w, h) vergrößert (LANCZOS)
      mit alpha_composite bei (x, y);
    - aeg: stand_aeg als RGB, ausgeschnitten im Rahmen stand_rahmen (crop((sx, sy, sx + sw, sy + sh))), mit
      LANCZOS auf (round(Breite von stand * f), round(Höhe von stand * f)) gebracht; es liegt auf der Leinwand
      bei (ax, ay) = (x + round(ox * f), y + round(oy * f));
    - maske: schwarze L-Leinwand groesse, darauf neu als L-Bild (255 wo True, sonst 0) mit BILINEAR auf (w, h)
      gebracht, mit GaussianBlur(1.5 * f) weichgezeichnet und bei 128 wieder hart (255 ab 128, sonst 0), bei (x, y);
    - umriss: schwarze L-Leinwand groesse, darauf quadrat(Alpha von bild > 128, UMRISS, True) ebenso als L-Bild
      mit BILINEAR auf (w, h) und bei 128 hart, bei (x, y);
    - wo aeg liegt, bekommt die Vorlage das Pixel von aeg mit einer L-Maske „erhalten“ der Größe von aeg:
      r = round(UEBERGANG * f), weich = maske mit MinFilter(2 * r + 1) und dann GaussianBlur(r); im Ausschnitt
      bei (ax, ay) (außerhalb der Leinwand 0) ImageChops.multiply(255 minus weich, umriss), dann
      vorlage.paste(aeg, (ax, ay), erhalten);
    - speichern nach ordner: <name>_vorlage.png (RGB), <name>_figurmaske.png (maske mit
      ImageFilter.GaussianBlur(WEICH), L); mit pruefen dazu <name>_pruefen.png: die Vorlage, darüber die maske
      halbdurchsichtig rot (RGB);
    - Rückgabe (groesse, rahmen, Anteil der Maske: Mittel der maske (vor dem Weichzeichnen) / 255 als float)."""
    stand_bild = Image.open(stand_eu).convert("RGBA")
    bild_bild = Image.open(bild_eu).convert("RGBA")
    stand = np.array(stand_bild, dtype=np.int32)
    bild = np.array(bild_bild, dtype=np.int32)
    f = stand_rahmen[2] / stand.shape[1]
    ox, oy = versatz(stand, bild)
    neu = geaendert(stand, bild, ox, oy)
    groesse, rahmen = leinwand(bild.shape[1], bild.shape[0], f)
    x, y, w, h = rahmen

    vorlage = Image.new("RGBA", groesse, (255, 255, 255, 255))
    vorlage.alpha_composite(bild_bild.resize((w, h), Image.LANCZOS), (x, y))

    sx, sy, sw, sh = stand_rahmen
    aeg = Image.open(stand_aeg).convert("RGB")
    aeg = aeg.crop((sx, sy, sx + sw, sy + sh))
    aeg = aeg.resize((round(stand.shape[1] * f), round(stand.shape[0] * f)), Image.LANCZOS)
    ax = x + round(ox * f)
    ay = y + round(oy * f)

    maske = Image.new("L", groesse, 0)
    neu_l = Image.fromarray(np.where(neu, 255, 0).astype(np.uint8), "L")
    glatt = neu_l.resize((w, h), Image.BILINEAR).filter(ImageFilter.GaussianBlur(1.5 * f))
    maske.paste(glatt.point(lambda p: 255 if p >= 128 else 0), (x, y))
    umriss = Image.new("L", groesse, 0)
    sil = Image.fromarray(np.where(quadrat(bild[..., 3] > 128, UMRISS, True), 255, 0).astype(np.uint8), "L")
    umriss.paste(sil.resize((w, h), Image.BILINEAR).point(lambda p: 255 if p >= 128 else 0), (x, y))

    erhalten = Image.new("L", aeg.size, 0)
    ix0, iy0 = max(ax, 0), max(ay, 0)
    ix1 = min(ax + aeg.width, groesse[0])
    iy1 = min(ay + aeg.height, groesse[1])
    if ix1 > ix0 and iy1 > iy0:
        r = round(UEBERGANG * f)
        weich = maske.filter(ImageFilter.MinFilter(2 * r + 1)).filter(ImageFilter.GaussianBlur(r))
        teil = ImageChops.multiply(weich.crop((ix0, iy0, ix1, iy1)).point(lambda p: 255 - p),
                                   umriss.crop((ix0, iy0, ix1, iy1)))
        erhalten.paste(teil, (ix0 - ax, iy0 - ay))
    vorlage.paste(aeg, (ax, ay), erhalten)

    vorlage.convert("RGB").save(ordner / f"{name}_vorlage.png")
    anteil = float(np.array(maske).mean() / 255.0)
    maske.filter(ImageFilter.GaussianBlur(WEICH)).save(ordner / f"{name}_figurmaske.png")
    if pruefen:
        rot = Image.new("RGBA", groesse, (255, 0, 0, 0))
        rot.putalpha(maske.point(lambda p: p // 2))
        Image.alpha_composite(vorlage, rot).convert("RGB").save(ordner / f"{name}_pruefen.png")

    return groesse, rahmen, anteil


def main() -> None:
    """VERTRAG:
    - Gruppen: die Argumente ohne "--"; keine: "Aufruf: aegypten_folgen.py <gruppe> [...] [--pruefen]" ausgeben
      und sys.exit(2). "--pruefen" schaltet die Prüfbilder ein.
    - katalog = json aus HIER / "bilder.json" (utf-8). Eine Gruppe, die es nicht gibt: Meldung, sys.exit(1).
    - je Gruppe, je Eintrag e mit "folge_von": st = der Eintrag mit dem Namen e["folge_von"]["name"] in der
      Gruppe e["folge_von"]["gruppe"]; fehlt er oder hat er kein "ausschnitt": Meldung und sys.exit(1).
      stand_aeg = HIER / "ausgabe" / <folge_von gruppe> / f"{st['name']}_{st['seed']}_roh.png"; fehlt die Datei:
      Meldung "<pfad> fehlt - erst das Standbild malen" und sys.exit(1).
      ordner = HIER / "ausgabe" / <gruppe> (anlegen, parents=True, exist_ok=True);
      groesse, rahmen, anteil = vorlage_und_maske(CONTENT / st["sommer"], CONTENT / e["sommer"], stand_aeg,
      st["ausschnitt"], ordner, e["name"], pruefen); eine Zeile ausgeben: f"{gruppe}/{e['name']}: Leinwand
      {groesse}, Maske {anteil:.0%}"; weicht e.get("groesse") von groesse oder e.get("ausschnitt") von rahmen
      ab, beide eintragen.
    - Wurde etwas eingetragen: wie jahreszeiten_vorlagen.py schreiben - json.dumps(katalog, ensure_ascii=False,
      indent=1) + "\\n" nach HIER / "bilder.json.neu" (utf-8), dann .replace(HIER / "bilder.json") - und
      "Rahmen in bilder.json eingetragen" ausgeben."""
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    pruefen = "--pruefen" in sys.argv[1:]
    if not args:
        print("Aufruf: aegypten_folgen.py <gruppe> [...] [--pruefen]")
        sys.exit(2)

    hier = HIER
    content = CONTENT
    katalog = json.loads((hier / "bilder.json").read_text(encoding="utf-8"))
    eingetragen = False

    for gruppe in args:
        if gruppe not in katalog:
            print(f"Gruppe {gruppe} gibt es nicht")
            sys.exit(1)
        for e in katalog[gruppe]["bilder"]:
            if "folge_von" not in e:
                continue
            fv = e["folge_von"]
            st = next((s for s in katalog[fv["gruppe"]]["bilder"] if s["name"] == fv["name"]), None)
            if st is None or "ausschnitt" not in st:
                print(f"{gruppe}/{e['name']}: Standbild {fv['gruppe']}/{fv['name']} fehlt oder hat keinen Ausschnitt")
                sys.exit(1)
            stand_aeg = hier / "ausgabe" / fv["gruppe"] / f"{st['name']}_{st['seed']}_roh.png"
            if not stand_aeg.exists():
                print(f"{stand_aeg} fehlt - erst das Standbild malen")
                sys.exit(1)
            ordner = hier / "ausgabe" / gruppe
            ordner.mkdir(parents=True, exist_ok=True)
            groesse, rahmen, anteil = vorlage_und_maske(content / st["sommer"], content / e["sommer"],
                                                        stand_aeg, st["ausschnitt"], ordner, e["name"], pruefen)
            print(f"{gruppe}/{e['name']}: Leinwand {groesse}, Maske {anteil:.0%}")
            if e.get("groesse") != groesse:
                e["groesse"] = groesse
                eingetragen = True
            if e.get("ausschnitt") != rahmen:
                e["ausschnitt"] = rahmen
                eingetragen = True

    if eingetragen:
        neu = hier / "bilder.json.neu"
        neu.write_text(json.dumps(katalog, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        neu.replace(hier / "bilder.json")
        print("Rahmen in bilder.json eingetragen")


if __name__ == "__main__":
    main()
