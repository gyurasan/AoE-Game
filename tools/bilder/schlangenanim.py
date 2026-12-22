"""Schlange in Bewegung (WT): je acht Kriech- und Angriffsphasen aus Stand- und Angriffsbild.

Die Schlange hat keine Beine - das Skelett von tieranim.py greift nicht. Statt dessen wird das Bild
spaltenweise verbogen: jede Spalte der Figur wandert senkrecht (Kriechen) und im Angriff der
Vorderkörper zusätzlich waagerecht. Das Standbild zeigt die Schlange waagerecht ausgestreckt, den
Kopf rechts (Gruppe tiere, freigestellt).

Kriechen (lauf1 bis lauf8): eine Welle läuft vom Kopf zum Schwanz, der Kopf bleibt ruhig.
Angriff (angriff1 bis angriff8), Phasen wie RTSGameplayScreen.PredatorAttackFrame: 0 und 1 ausholen
(Vorderkörper zieht zurück und hebt sich), 2 aufgerichtet, 3 zustoßen, 4 nachfassen, 5 bis 7 zurück.
Je Phase die Quelle - Standbild oder Angriffsbild (Gruppe tiere_lauf: Maul offen) - und der Versatz
(dx, dy) des Kopfes in Pixeln des Rohbilds; der Vorderkörper folgt weich.

Ausgabe wie tieranim.py, damit uebernehmen.py und das Spiel sie gleich behandeln: unter
ausgabe/schlangenanim/ <figur>_lauf<N>_1.png (1024er Leinwand des Standbilds) und
<figur>_angriff<N>_1.png (größere Leinwand, seitlich gleich weit und nach oben erweitert, die Unterkante
bleibt; zwei Eckpixel mit Deckkraft 9 legen das Rechteck fest), Kontaktbögen <figur>_lauf_blatt.png und
<figur>_angriff_blatt.png. Die Zielbreite der Angriffsbilder steht in der Ausgabe (bilder.json, Gruppe
schlangenanim).

Aufruf mit der Python von ComfyUI (numpy, scipy, Pillow):

    ~/Apps/ComfyUI/venv/bin/python tools/bilder/schlangenanim.py [--json PFAD] [--aus ORDNER] [figur ...]

schlangenanim.json je Figur:
    "schlange": {"bild": "tiere/schlange_14111.png", "angriff_bild": "tiere_lauf/schlange_angriff_14121.png",
                 "kopf": 0.25, "welle": 0.8, "hub": 14, "vorn": 0.45, "zielbreite": 256,
                 "angriff": [[-40, -20, "stand"], [-60, -40, "stand"], [-30, -70, "angriff"], [90, -30, "angriff"],
                             [110, -10, "angriff"], [60, 0, "stand"], [25, 0, "stand"], [8, 0, "stand"]]}
Pfade in "bild" und "angriff_bild" sind relativ zu ausgabe/ (wie bei tieranim.py).
"""
import argparse
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

HIER = Path(__file__).resolve().parent
sys.path.insert(0, str(HIER))
import tieranim  # noqa: E402  - lade, sichtbar, vereinige, blatt, RAND, GROESSE, ZIELBREITE

RAND = tieranim.RAND          # 220 Pixel Platz rund um das 1024er Bild
GROESSE = tieranim.GROESSE    # 1024
PHASEN = 8


def glatt(t):
    """Smoothstep: t auf 0 bis 1 begrenzt, dann t * t * (3 - 2 * t). Geht auch mit numpy-Feldern.
    VERTRAG: t = np.clip(t, 0.0, 1.0); Rückgabe t * t * (3.0 - 2.0 * t)."""
    t = np.clip(t, 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def koerperlage(box):
    """Für eine Figur mit sichtbarem Rechteck box = (x0, y0, x1, y1) (x1, y1 ausschließlich, wie
    tieranim.sichtbar) die Funktion s(x): 0 an der Kopfspitze (rechte Kante), 1 am Schwanzende.
    VERTRAG: laenge = max(1, box[2] - 1 - box[0]); Rückgabe lambda x: (box[2] - 1 - x) / laenge
    (für Zahlen und numpy-Felder; Werte außerhalb der Figur bleiben unbegrenzt)."""
    laenge = max(1, box[2] - 1 - box[0])
    return lambda x: (box[2] - 1 - x) / laenge


def verbiege(a, versatz_x, versatz_y):
    """Verbiegt das Bild a (numpy uint8, Form (H, W, 4)) spaltenweise.
    versatz_x(x) und versatz_y(x): je ein numpy-Feld gleicher Länge wie x (Spalten des QUELLbilds,
    float) - um so viele Pixel wandert die Spalte x nach rechts bzw. nach unten.
    VERTRAG:
    - H, W = a.shape[:2]; xs = np.arange(W, dtype=float); tx = xs + versatz_x(xs) - dort landet jede
      Quellspalte. tx muss streng steigen: tx = np.maximum.accumulate(tx), dann tx += np.arange(W) * 1e-6.
    - Für jede Zielspalte X (0 bis W - 1): Quellspalte xf = np.interp(X, tx, xs); senkrechter Versatz
      d = versatz_y(np.array([xf]))[0] - als Feld für alle Spalten: xf = np.interp(np.arange(W), tx, xs),
      d = versatz_y(xf).
    - Ziel(Y, X) = Quelle(Y - d[X], xf[X]) bilinear: ndimage.map_coordinates je Kanal mit order=1,
      mode="constant", cval=0, Koordinaten [Y - d[X], xf[X]] für das ganze Raster (np.meshgrid mit
      indexing="ij"). Vorher die Farben mit der Deckkraft vormultiplizieren (rgb * alpha / 255), danach
      wieder teilen (wo alpha > 0), damit an den Rändern kein dunkler Saum entsteht.
    - Rückgabe uint8 (gerundet, auf 0 bis 255 begrenzt), Form wie a."""
    H, W = a.shape[:2]
    xs = np.arange(W, dtype=float)
    tx = xs + np.asarray(versatz_x(xs), dtype=float)
    tx = np.maximum.accumulate(tx)
    tx += np.arange(W) * 1e-6
    xf = np.interp(np.arange(W), tx, xs)
    d = np.asarray(versatz_y(xf), dtype=float)

    arbeit = a.astype(float)
    arbeit[..., :3] *= arbeit[..., 3:4] / 255.0
    Y, X = np.meshgrid(np.arange(H), np.arange(W), indexing="ij")
    koordinaten = [Y - d[X], xf[X]]
    ergebnis = np.empty_like(arbeit)
    for kanal in range(4):
        ergebnis[..., kanal] = ndimage.map_coordinates(
            arbeit[..., kanal], koordinaten, order=1, mode="constant", cval=0
        )

    alpha = ergebnis[..., 3]
    farben = np.zeros_like(ergebnis[..., :3])
    np.divide(
        ergebnis[..., :3] * 255.0,
        alpha[..., None],
        out=farben,
        where=alpha[..., None] > 0,
    )
    ergebnis[..., :3] = farben
    return np.clip(np.rint(ergebnis), 0, 255).astype(np.uint8)


def kriechen(a, box, cfg, p):
    """Phase p (0 bis PHASEN - 1) des Kriechens aus dem Standbild a (Leinwand mit RAND, box = sein
    sichtbares Rechteck darauf).
    VERTRAG: s = koerperlage(box); kopf = cfg.get("kopf", 0.25), welle = cfg.get("welle", 0.8),
    hub = cfg.get("hub", 14.0). Hülle h(x) = glatt((s(x) - kopf / 2) / (kopf / 2)) - 0 am Kopf, ab
    s = kopf ganz 1. versatz_y(x) = hub * h(x) * np.sin(2 * math.pi * (s(x) / welle - p / PHASEN)) -
    die Welle läuft mit wachsendem p zum Schwanz. versatz_x(x) = 0 (np.zeros_like(x)).
    Rückgabe verbiege(a, versatz_x, versatz_y)."""
    s = koerperlage(box)
    kopf = cfg.get("kopf", 0.25)
    welle = cfg.get("welle", 0.8)
    hub = cfg.get("hub", 14.0)

    def h(x):
        return glatt((s(x) - kopf / 2) / (kopf / 2))

    def versatz_x(x):
        return np.zeros_like(x)

    def versatz_y(x):
        return hub * h(x) * np.sin(2 * math.pi * (s(x) / welle - p / PHASEN))

    return verbiege(a, versatz_x, versatz_y)


def angriffsbild(quellen, boxen, cfg, phase):
    """Eine Angriffsphase. phase = [dx, dy, quelle] aus cfg["angriff"], quelle "stand" oder "angriff".
    quellen und boxen: dict Quelle -> Bild (Leinwand mit RAND) bzw. sichtbares Rechteck.
    VERTRAG: a = quellen[quelle], s = koerperlage(boxen[quelle]); vorn = cfg.get("vorn", 0.45);
    g(x) = 1 - glatt(s(x) / vorn) - 1 am Kopf, 0 ab s = vorn; versatz_x(x) = dx * g(x),
    versatz_y(x) = dy * g(x). Rückgabe verbiege(a, versatz_x, versatz_y)."""
    dx, dy, quelle = phase
    a = quellen[quelle]
    s = koerperlage(boxen[quelle])
    vorn = cfg.get("vorn", 0.45)

    def g(x):
        return 1 - glatt(s(x) / vorn)

    def versatz_x(x):
        return dx * g(x)

    def versatz_y(x):
        return dy * g(x)

    return verbiege(a, versatz_x, versatz_y)


def lade(pfad):
    """Bild auf die Leinwand mit RAND laden und halbdurchsichtige Randfarben aufhellen."""
    # Wie tieranim.lade: erst auf die Leinwand, dann nur die Pixel mit Deckkraft unter 200 in der Farbe des
    # nächsten deckenden. Die Freisteller decken fast nirgends ganz (254 und weniger) - mit "nur 255 ist
    # deckend" färbte das alles in die Farbe der wenigen ganz deckenden Pixel um (WT8b)
    bild = np.array(Image.open(pfad).convert("RGBA"))
    a = np.zeros((GROESSE + 2 * RAND, GROESSE + 2 * RAND, 4), np.uint8)
    a[RAND:RAND + GROESSE, RAND:RAND + GROESSE] = bild
    halb = a[:, :, 3] < 200
    _, (ny, nx) = ndimage.distance_transform_edt(halb, return_indices=True)
    a[halb, :3] = a[ny[halb], nx[halb], :3]
    return a


def figur(name, cfg, ausgabe, ziel):
    """Alle Phasen einer Figur. ausgabe: Ordner, gegen den "bild" und "angriff_bild" gelten; ziel: Ordner
    für die Ergebnisse (wird angelegt).
    VERTRAG:
    - stand = lade(ausgabe / cfg["bild"]) - wie tieranim.lade (Leinwand GROESSE + 2 * RAND, Bild bei
      (RAND, RAND), halbdurchsichtige Pixel in der Farbe des nächsten deckenden), aber mit dem übergebenen
      Pfad: eigene Hilfsfunktion lade(pfad) mit genau diesem Ablauf. box = tieranim.sichtbar(Image.fromarray(stand)).
    - Kriechen: lauf = [kriechen(stand, box, cfg, p) for p in range(PHASEN)]. figur_r = box, vereinigt
      (tieranim.vereinige) mit tieranim.sichtbar jedes Laufbilds. innen = (RAND, RAND, RAND + GROESSE,
      RAND + GROESSE); ragt figur_r über innen hinaus, eine WARNUNG drucken. Jedes Laufbild auf innen
      zugeschnitten speichern als ziel / f"{name}_lauf{p + 1}_1.png"; tieranim.blatt(Liste der
      PIL-Bilder, ziel / f"{name}_lauf_blatt.png"). Drucken: Name, Rechteck figur_r (Breite x Höhe).
    - Angriff nur, wenn "angriff" in cfg: quellen = {"stand": stand}, mit "angriff_bild" dazu
      quellen["angriff"] = lade(ausgabe / cfg["angriff_bild"]); boxen je Quelle wie box. bilder =
      [angriffsbild(quellen, boxen, cfg, ph) for ph in cfg["angriff"]].
      alle = Vereinigung von tieranim.sichtbar aller bilder; seitlich = max(figur_r[0] - alle[0],
      alle[2] - figur_r[2], 0); rahmen = (figur_r[0] - seitlich, min(figur_r[1], alle[1]),
      figur_r[2] + seitlich, figur_r[3]). rahmen[0] < 0, rahmen[1] < 0 oder rahmen[2] > GROESSE + 2 * RAND:
      SystemExit mit Meldung. Je Bild: alles ab Zeile rahmen[3] durchsichtig (Deckkraft 0); an
      (rahmen[0], rahmen[1]) und (rahmen[2] - 1, rahmen[3] - 1) die Deckkraft auf 9, wo sie höchstens 8 ist;
      speichern als ziel / f"{name}_angriff{p + 1}_1.png" (die ganze große Leinwand). tieranim.blatt(...,
      ziel / f"{name}_angriff_blatt.png", [figur_r[3]]).
      zielbreite = round(cfg.get("zielbreite", tieranim.ZIELBREITE) * (rahmen[2] - rahmen[0]) /
      (figur_r[2] - figur_r[0])); drucken: f"{name}: {len(bilder)} Angriffsphasen, Leinwand {breite} x
      {hoehe} - zielbreite {zielbreite} (bilder.json, Gruppe schlangenanim)".
    - Rückgabe zielbreite (ohne Angriff None)."""
    ziel.mkdir(parents=True, exist_ok=True)
    stand = lade(ausgabe / cfg["bild"])
    box = tieranim.sichtbar(Image.fromarray(stand))

    lauf = [kriechen(stand, box, cfg, p) for p in range(PHASEN)]
    figur_r = box
    for bild in lauf:
        figur_r = tieranim.vereinige(figur_r, tieranim.sichtbar(Image.fromarray(bild)))
    innen = (RAND, RAND, RAND + GROESSE, RAND + GROESSE)
    if (
        figur_r[0] < innen[0]
        or figur_r[1] < innen[1]
        or figur_r[2] > innen[2]
        or figur_r[3] > innen[3]
    ):
        print(f"WARNUNG: {name}: Kriechbild ragt über den 1024er Bildbereich hinaus: {figur_r}")
    lauf_bilder = [Image.fromarray(bild).crop(innen) for bild in lauf]
    for p, bild in enumerate(lauf_bilder):
        bild.save(ziel / f"{name}_lauf{p + 1}_1.png")
    tieranim.blatt(lauf_bilder, ziel / f"{name}_lauf_blatt.png")
    print(
        f"{name}: Kriechen, Rechteck {figur_r} "
        f"({figur_r[2] - figur_r[0]} x {figur_r[3] - figur_r[1]})"
    )

    if "angriff" not in cfg:
        return None

    quellen = {"stand": stand}
    if "angriff_bild" in cfg:
        quellen["angriff"] = lade(ausgabe / cfg["angriff_bild"])
    boxen = {
        quelle: tieranim.sichtbar(Image.fromarray(bild))
        for quelle, bild in quellen.items()
    }
    bilder = [angriffsbild(quellen, boxen, cfg, ph) for ph in cfg["angriff"]]
    alle = tieranim.sichtbar(Image.fromarray(bilder[0]))
    for bild in bilder[1:]:
        alle = tieranim.vereinige(alle, tieranim.sichtbar(Image.fromarray(bild)))
    seitlich = max(figur_r[0] - alle[0], alle[2] - figur_r[2], 0)
    rahmen = (
        figur_r[0] - seitlich,
        min(figur_r[1], alle[1]),
        figur_r[2] + seitlich,
        figur_r[3],
    )
    if rahmen[0] < 0 or rahmen[1] < 0 or rahmen[2] > GROESSE + 2 * RAND:
        raise SystemExit(f"{name}: Angriffsleinwand außerhalb der verfügbaren Leinwand: {rahmen}")

    angriff_bilder = []
    for p, bild in enumerate(bilder):
        b = bild.copy()
        b[rahmen[3]:, :, 3] = 0
        for x, y in ((rahmen[0], rahmen[1]), (rahmen[2] - 1, rahmen[3] - 1)):
            if b[y, x, 3] <= 8:
                b[y, x, 3] = 9
        pil_bild = Image.fromarray(b)
        pil_bild.save(ziel / f"{name}_angriff{p + 1}_1.png")
        angriff_bilder.append(pil_bild)
    tieranim.blatt(
        angriff_bilder, ziel / f"{name}_angriff_blatt.png", [figur_r[3]]
    )
    breite = rahmen[2] - rahmen[0]
    hoehe = rahmen[3] - rahmen[1]
    zielbreite = round(
        cfg.get("zielbreite", tieranim.ZIELBREITE)
        * (rahmen[2] - rahmen[0])
        / (figur_r[2] - figur_r[0])
    )
    print(
        f"{name}: {len(bilder)} Angriffsphasen, Leinwand {breite} x {hoehe} - "
        f"zielbreite {zielbreite} (bilder.json, Gruppe schlangenanim)"
    )
    return zielbreite


def main(argv=None):
    """VERTRAG: argparse mit --json (Standard HIER / "schlangenanim.json"), --aus (Standard HIER / "ausgabe")
    und den Namen der Figuren (nargs="*"; leer: alle Schlüssel des JSON, die nicht mit "_" beginnen).
    ziel = Path(aus) / "schlangenanim". Für jede Figur figur(name, daten[name], Path(aus), ziel)."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--json", type=Path, default=HIER / "schlangenanim.json")
    parser.add_argument("--aus", type=Path, default=HIER / "ausgabe")
    parser.add_argument("figuren", nargs="*")
    args = parser.parse_args(argv)
    with args.json.open("r", encoding="utf-8") as datei:
        daten = json.load(datei)
    namen = args.figuren or [name for name in daten if not name.startswith("_")]
    ziel = Path(args.aus) / "schlangenanim"
    for name in namen:
        figur(name, daten[name], Path(args.aus), ziel)


if __name__ == "__main__":
    main()
