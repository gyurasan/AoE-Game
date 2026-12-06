"""Arbeitsphasen der Dorfbewohner (AR1): beide Arme führen das Werkzeug.

Bis AR1 stand der Dorfbewohner bei der Arbeit still, und nur das Werkzeug drehte sich um seine
Faust (Nutzer 2026-11-27: „die Dorfbewohner ihre Arme sich nicht bewegen sondern nur das
werkzeug. Das ist unrealistisch“). Dieses Skript stellt aus dem Standbild je Arbeit eine
Bilderfolge, in der Rumpf, beide Arme und das Werkzeug zusammen gehen:

  holz       Axt: über die hintere Schulter ausholen, mit gestreckten Armen über den Kopf, im Bogen
             nach vorn und schräg an den Stamm
  abbau      Spitzhacke an Stein und Gold, hoch über den Kopf und steil nach unten
  ernte      Getreide: tief gebeugt, die vordere Hand greift die Halme, die Sichel schneidet
  schlachten wie ernte, aber ohne Halmbündel - Schaf und Wild zerlegen (Sichel als Messer)
  pfluecken  Beeren: abwechselnd mit beiden Händen in den Busch und zurück zum Beutel
  bauen      Hammer vor der Brust gehoben (Ellbogen unten an der Seite), Schlag aus dem Unterarm
             nach vorn unten, die andere Hand hält das Werkstück
  angeln     Angel mit beiden Händen, ruhiges Wippen und ein kurzer Ruck, Schnur bis ins Wasser

Das Skelett liegt in der Bildebene (die Figuren zeigen sich nur von der Seite). Der Rumpf ohne
Arme ("rumpf_bild", mit qwen_image.py neu gemalt; ohne ihn wird nur ausgeschnitten) beugt sich
weich in der Hüfte: Zeilen unter der Hüfte bleiben, darüber wächst der Winkel über "band"
Zeilen bis zur vollen Neigung - so entsteht keine Naht am Gürtel. Beide Arme kommen aus dem
hängenden Arm des Standbilds ("arm_quelle": Schulter, Ellbogen, Hand und ein Umriss), als
Oberarm und Unterarm mit Hand, und werden je Bild per Zwei-Knochen-IK an ihr Ziel gestellt: die
Hand am Stiel (nah am Stielende, die zweite "zweite_hand" weiter Richtung Kopf) oder frei. Die
Seite des Ellbogens ("ellbogen" je Arm, +1 natürliche Beugung, -1 umgeklappt, 0 in die Tiefe -
ohne Angabe nah +1, fern 0) wird zwischen den Schlüsselbildern weich gemischt; dazwischen wird der
Arm kürzer, als schwenke der Ellbogen durch die Tiefe, und die Teile werden entlang des Knochens
gestaucht.

Schichten: Werkzeug (wenn "hinten"), ferner Arm (abgedunkelt), Rumpf, ferner Unterarm mit Hand
noch einmal, Kopf noch einmal ("kopf", Ellipse), Werkzeug (sonst), naher Arm. Die Figur steht
schräg zum Betrachter: der ferne Oberarm liegt hinter der Brust ("schulter_fern" deshalb gut eine
Armbreite innerhalb der Rumpfkante), Unterarm und Hand kommen davor zum Stiel - wie die erhobene
Faust im Standbild ("fern_schicht": "vorn" oder "hinten" je Arbeit oder Figur legt den ganzen Arm
davor oder dahinter; "fern_vorn_bilder" je Arbeit tut es nur in diesen Bildern und legt die ferne
Hand vor den Stiel - seit 2026-12-06 ist die Puppe nur noch Vorlage für arbeit_malen.py, das die
Bilder mit Qwen-Image neu malt, und Qwen ergänzt keinen Arm, den die Puppe versteckt). Jeder Arm bekommt eine runde Schulterkappe (nur über dem Rumpf gezeichnet,
sonst stand sie als Puffärmel ab) und einen dunklen Umriss ("kontur" Pixel, Standard 6, Farbe
"kontur_farbe"), wo das Teil keinen gemalten hat - aus dem Standbild ausgeschnitten fehlte er an
der Innenseite, und vor dem gleichfarbigen Hemd sah der Arm aus, als hinge er nur am Werkzeug
(Nutzer 2026-12-06). Liegt der Unterarm abseits des Ellbogens über dem Oberarm, trennt ihn eine
Faltlinie.

Die Hände bleiben dabei möglichst eine gute Armlänge von der Schulter weg: lagen sie dicht davor
(Hände am Hut), musste der Arm ganz einknicken - der Ellbogen landete auf dem Kragen und der
Unterarm stieg senkrecht daraus auf, der Arm sah „am Hals angemacht“ aus, oder der Ellbogen stand
hinter dem Rücken (Nutzer 2026-12-06). Der ferne Ellbogen zeigt bei Händen vor dem Bauch nach unten
("ellbogen" [.., 1]); in die Tiefe (0) begann der Unterarm als Stummel unter der Schulter.

Die Bewegung steht als Schlüsselbilder in arbeit.json ("t" 0 bis 1, Bild 0 ist immer der
Treffer - dort klingt im Spiel das Werkzeug); dazwischen Hermite-Kurven mit Tempo aus den
Nachbarn (Catmull-Rom), "ruhe" hält an (Umkehrpunkt oben), "aufprall" kommt beschleunigt an
und hält schlagartig (Treffer). Gerechnet wird im 1024er Rohbild; jede Arbeit bekommt eine
gemeinsame Leinwand für alle Zeitalter: der Zuschnitt der Figur, erweitert bis alle Bilder
hineinpassen, die Unterkante bleibt. Wie bei schlag.py liegt sie waagerecht symmetrisch um die
Figurenmitte ("anker" 0,5), so zeichnet das Spiel sie wie die Schlagbilder
(RTSGameplayScreen.Arbeit.cs). Das Skript gibt je Arbeit die Zielbreite für bilder.json aus
(Gruppe "arbeit", gesammelt in ausgabe/arbeit/leinwand.json).

Ergebnis unter ausgabe/arbeit/: <figur>_<arbeit><N>_1.png (Namensschema für uebernehmen.ps1,
Seed 1), Kontaktbogen <figur>_<arbeit>_blatt.png und die Teile-Probe <figur>_teile.png.

Braucht numpy, scipy und Pillow - die Python von ComfyUI hat alles:

    D:/Apps/ComfyUI/ComfyUI_windows_portable/python_embeded/python.exe tools/bilder/arbeit.py [arbeit ...] [--figur name ...]
"""
import argparse
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

# Die eingebettete Python von ComfyUI nimmt den Ordner des Skripts nicht in den Suchpfad auf
sys.path.insert(0, str(Path(__file__).resolve().parent))
import schlag  # noqa: E402  - lade, zuschnitt, abstand_strecke, RAND

HIER = Path(__file__).resolve().parent
AUSGABE = HIER / "ausgabe"
RAND = schlag.RAND
ZIEL = AUSGABE / "arbeit"


def v(p):
    return np.array(p, float)


def auf_leinwand(p):
    return v(p) + RAND


def kreuz(a, b):
    return a[0] * b[1] - a[1] * b[0]


def vieleck(punkte, H, W):
    """Fläche eines Vielecks (Rohbild-Pixel) auf der Leinwand."""
    bild = Image.new("L", (W, H), 0)
    ImageDraw.Draw(bild).polygon([(x + RAND, y + RAND) for x, y in punkte], fill=255)
    return np.array(bild) > 127


def scheibe(mitte, r, H, W):
    yy, xx = np.ogrid[0:H, 0:W]
    return (xx - mitte[0]) ** 2 + (yy - mitte[1]) ** 2 <= r * r


def affin(teil, p0, q0, p, q):
    """Das Glied p0-q0 eines RGBA-Felds (Leinwandpixel) auf p-q legen: drehen, verschieben und
    entlang des Knochens strecken oder stauchen, quer dazu bleibt die Breite."""
    a, b = q0 - p0, q - p
    l0, l1 = np.linalg.norm(a), np.linalg.norm(b)
    u0, u1 = a / l0, b / l1
    # aus = p + R1 * diag(l1/l0, 1) * R0^T * (ein - p0)  ->  ein = p0 + M^-1 (aus - p)
    r0 = np.array([[u0[0], -u0[1]], [u0[1], u0[0]]])
    r1 = np.array([[u1[0], -u1[1]], [u1[1], u1[0]]])
    m = r1 @ np.diag([l1 / l0, 1.0]) @ r0.T
    mi = np.linalg.inv(m)
    c = p0 - mi @ p
    koeff = (mi[0, 0], mi[0, 1], c[0], mi[1, 0], mi[1, 1], c[1])
    bild = Image.fromarray(teil)
    return np.array(bild.transform(bild.size, Image.AFFINE, koeff, resample=Image.BICUBIC))


def drehen(teil, um, grad, ziel):
    """RGBA-Feld um 'um' im Uhrzeigersinn um grad drehen und 'um' auf 'ziel' legen."""
    r = math.radians(grad)
    c, s = math.cos(r), math.sin(r)
    # aus = ziel + R (ein - um)  ->  ein = um + R^T (aus - ziel)
    koeff = (c, s, um[0] - c * ziel[0] - s * ziel[1], -s, c, um[1] + s * ziel[0] - c * ziel[1])
    bild = Image.fromarray(teil)
    return np.array(bild.transform(bild.size, Image.AFFINE, koeff, resample=Image.BICUBIC))


def ueber(unten, oben):
    """oben über unten legen (beide RGBA uint8, nicht vormultipliziert)."""
    return np.array(Image.alpha_composite(Image.fromarray(unten), Image.fromarray(oben)))


def beuge_gewicht(y, huefte_y, band):
    """Anteil der Neigung in Zeile y: 0 unter der Hüfte, 1 ab 'band' Zeilen darüber, weich."""
    s = np.clip((huefte_y - y) / band, 0.0, 1.0)
    return s * s * (3 - 2 * s)


def beugen(bild, huefte, grad, band, kasten):
    """Den Oberkörper weich um die Hüfte neigen (+ nach vorn = im Uhrzeigersinn). Rückwärts
    abgetastet: zu jedem Zielpixel q das Quellpixel p mit p = h + R(-phi(p_y)) (q - h), per
    Fixpunkt (phi ändert sich nur langsam mit y). Nur im Kasten [x0, y0, x1, y1] (Leinwand)."""
    if abs(grad) < 1e-3:
        return bild.copy()
    x0, y0, x1, y1 = kasten
    yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float64)
    hx, hy = huefte
    px, py = xx.copy(), yy.copy()
    for _ in range(6):
        phi = -np.radians(grad) * beuge_gewicht(py, hy, band)
        c, s = np.cos(phi), np.sin(phi)
        px = hx + c * (xx - hx) - s * (yy - hy)
        py = hy + s * (xx - hx) + c * (yy - hy)
    a = bild.astype(np.float32)
    vor = a.copy()
    vor[:, :, :3] *= a[:, :, 3:4] / 255.0
    aus = np.stack([ndimage.map_coordinates(vor[:, :, i], [py, px], order=1, cval=0.0) for i in range(4)], axis=2)
    al = np.maximum(aus[:, :, 3:4], 1e-3)
    aus[:, :, :3] = np.where(aus[:, :, 3:4] > 0.5, aus[:, :, :3] * 255.0 / al, 0.0)
    erg = np.zeros_like(bild)
    erg[y0:y1, x0:x1] = np.clip(aus + 0.5, 0, 255).astype(np.uint8)
    return erg


def gebeugt(p, huefte, grad, band):
    """Wohin ein Punkt des Oberkörpers beim Beugen wandert (vorwärts, wie beugen)."""
    w = beuge_gewicht(p[1], huefte[1], band)
    r = math.radians(grad) * w
    c, s = math.cos(r), math.sin(r)
    d = p - huefte
    return huefte + np.array([c * d[0] - s * d[1], s * d[0] + c * d[1]])


# ---------------------------------------------------------------- Schlüsselbilder

KANAELE = ("gx", "gy", "winkel", "neigung", "hx", "hy", "e_nah", "e_fern", "zweite")


def kanaele(k, vorig, zweite=0.0):
    """Die Zahlen eines Schlüsselbilds; was fehlt, bleibt wie im vorigen. "zweite" ist der Abstand
    der zweiten Hand vom Griff als Anteil an der Werkzeuglänge - die obere Hand gleitet am Stiel."""
    # Der ferne Ellbogen zeigt ohne Angabe in die Tiefe (0): der Arm läuft gerade an der Brustkante
    # herab zum Ziel. Mit +1 knickte er quer über die Brust zurück.
    w = dict(vorig) if vorig else {"gx": 0, "gy": 0, "winkel": 0, "neigung": 0, "hx": 0, "hy": 0,
                                   "e_nah": 1, "e_fern": 0, "zweite": zweite}
    if "griff" in k:
        w["gx"], w["gy"] = k["griff"]
    if "hand" in k:
        w["hx"], w["hy"] = k["hand"]
    for name in ("winkel", "neigung", "zweite"):
        if name in k:
            w[name] = k[name]
    if "ellbogen" in k:
        w["e_nah"], w["e_fern"] = k["ellbogen"]
    return w


def bahn(schluessel, n, zweite=0.0):
    """n Posen gleichmäßig über die Zeit 0..1 (zyklisch) aus den Schlüsselbildern."""
    ks, werte, vorig = [], [], None
    for k in schluessel:
        vorig = kanaele(k, vorig, zweite)
        werte.append(vorig)
        ks.append(k)
    # das erste Schlüsselbild gilt auch am Ende (t = 1) - ohne fehlende Werte vom letzten
    werte = [kanaele(ks[0], werte[-1])] + werte[1:]
    ts = [k["t"] for k in ks]
    m = len(ks)

    def zeit(i):
        # zyklische Zeit des Schlüssels i (auch außerhalb 0..m-1)
        return ts[i % m] + (i // m)

    def wert(i, kanal):
        return werte[i % m][kanal]

    def tangente(i, kanal, seite):
        k = ks[i % m]
        if k.get("ruhe"):
            return 0.0
        if k.get("aufprall"):
            if seite == "aus":
                return 0.0
            return 2.0 * (wert(i, kanal) - wert(i - 1, kanal)) / (zeit(i) - zeit(i - 1))
        return (wert(i + 1, kanal) - wert(i - 1, kanal)) / (zeit(i + 1) - zeit(i - 1))

    posen = []
    for f in range(n):
        t = f / n
        i = max(j for j in range(m) if ts[j] <= t + 1e-9)
        t0, t1 = zeit(i), zeit(i + 1)
        dt = t1 - t0
        u = (t - t0) / dt
        h00, h10 = 2 * u ** 3 - 3 * u ** 2 + 1, u ** 3 - 2 * u ** 2 + u
        h01, h11 = -2 * u ** 3 + 3 * u ** 2, u ** 3 - u ** 2
        pose = {}
        for kanal in KANAELE:
            p0, p1 = wert(i, kanal), wert(i + 1, kanal)
            m0, m1 = tangente(i, kanal, "aus"), tangente(i + 1, kanal, "ein")
            pose[kanal] = h00 * p0 + h10 * dt * m0 + h01 * p1 + h11 * dt * m1
        naechster = ks[i % m] if u < 0.5 else ks[(i + 1) % m]
        # "hinten" nur, wo ein Schlüsselbild es ausdrücklich sagt; sonst entscheidet der Kopf
        pose["hinten"] = naechster.get("hinten") if abs(u) < 1e-6 or abs(u - 1) < 1e-6 else None
        pose["extra"] = naechster.get("extra", [])
        pose["t"] = t
        posen.append(pose)
    return posen


# ---------------------------------------------------------------- Teile

def arm_teile(a, cfg, H, W):
    """Oberarm und Unterarm mit Hand aus dem hängenden Arm des Standbilds, dazu die Gelenke."""
    q = cfg["arm_quelle"]
    S0, E0, H0 = (auf_leinwand(q[n]) for n in ("schulter", "ellbogen", "hand"))
    umriss = vieleck(q["umriss"], H, W) & (a[:, :, 3] > 8)
    yy, xx = np.mgrid[0:H, 0:W]
    ab_o = schlag.abstand_strecke(xx, yy, S0, E0)
    ab_u = schlag.abstand_strecke(xx, yy, E0, H0)
    unter = umriss & (ab_u < ab_o)
    ober = umriss & ~unter
    # Gelenkscheiben: an der Schulter rund (dreht sie, bleibt die Kappe rund), am Ellbogen im
    # Unterarm, damit das Gelenk bei jedem Winkel geschlossen bleibt
    ober |= scheibe(S0, q["schulter_r"], H, W) & (a[:, :, 3] > 8) & umriss_erweitert(q, H, W)
    unter |= scheibe(E0, q["ellbogen_r"], H, W) & umriss

    def schicht(maske):
        t = a.copy()
        t[~maske, 3] = 0
        return t
    return schicht(ober), schicht(unter), S0, E0, H0


def schulterkappe(ober, S0, H, W):
    """Eine runde Schulter für den Oberarm, als eigene Schicht: eine Scheibe um das Schultergelenk,
    so breit wie der Arm, in der Farbe des nächsten Ärmelpixels tief im Inneren (nicht vom
    gemalten Umriss). Der Ausschnitt aus dem Standbild endete oben mit einer geraden
    Schnittkante - beim Heben des Arms stand sie schräg über der Schulter, der Arm sah angesteckt
    aus (Nutzer 2026-12-06: „als wäre der linke Arm teilweise nur am Werkzeug und nicht am
    Dorfbewohner festgemacht“). Um das Gelenk gedreht bleibt die Scheibe, wo sie ist. figur_posen
    zeichnet sie nur über dem Rumpf - nach außen stand sie als Puffärmel über die Schulterlinie."""
    m = ober[:, :, 3] > 8
    tiefe = ndimage.distance_transform_edt(m)
    r = float(tiefe.max())
    innen = tiefe > 0.5 * r
    kappe = scheibe(S0, r, H, W) & ~m
    _, (ny, nx) = ndimage.distance_transform_edt(~innen, return_indices=True)
    k = np.zeros_like(ober)
    k[kappe, :3] = ober[ny[kappe], nx[kappe], :3]
    k[kappe, 3] = 255
    return k


def kontur(teil, breite, farbe, nur=None, hell=60):
    """Ein dunkler Umriss außen um ein Teil (RGBA, Leinwand), wie ihn die gemalten Figuren haben.
    Die Arme kommen aus dem Standbild, wo sie an der Innenseite den Rumpf berührten - dort fehlt
    ihnen der Umriss, und vor dem gleichfarbigen Hemd verschwand der Ärmel. Der Ring liegt nur, wo
    das nächste Pixel des Teils hell ist (am gemalten Umriss ist schon eine dunkle Kante) und, mit
    nur (bool-Feld), nur dort. Gibt den Ring als eigene Schicht zurück."""
    m = teil[:, :, 3] > 100
    ring_lage = np.zeros_like(teil)
    if not m.any():
        return ring_lage
    ys, xs = np.where(m)
    Hh, Ww = m.shape
    y0, y1 = max(0, ys.min() - breite - 2), min(Hh, ys.max() + breite + 3)
    x0, x1 = max(0, xs.min() - breite - 2), min(Ww, xs.max() + breite + 3)
    sub = m[y0:y1, x0:x1]
    d, (ny, nx) = ndimage.distance_transform_edt(~sub, return_indices=True)
    ring = (d > 0) & (d <= breite)
    lum = teil[y0:y1, x0:x1, :3].astype(np.float32) @ np.array([0.299, 0.587, 0.114], np.float32)
    ring &= lum[ny, nx] > hell
    if nur is not None:
        ring &= nur[y0:y1, x0:x1]
    sub_lage = ring_lage[y0:y1, x0:x1]
    sub_lage[ring, :3] = farbe
    sub_lage[ring, 3] = 255
    return ring_lage


def arm_mit_kontur(lo, lu, E, r_e, breite, farbe):
    """Ober- und Unterarm zusammen mit Umriss: außen um beide (kein Strich quer durchs Gelenk),
    dazu eine Faltlinie, wo der Unterarm abseits des Ellbogens über dem Oberarm liegt - beim stark
    gebeugten Arm läge sonst Blau auf Blau."""
    arm = ueber(lo, lu)
    lage = ueber(kontur(arm, breite, farbe), arm)
    Hh, Ww = arm.shape[:2]
    yy, xx = np.ogrid[0:Hh, 0:Ww]
    fern_vom_gelenk = (xx - E[0]) ** 2 + (yy - E[1]) ** 2 > (1.4 * r_e) ** 2
    falte = kontur(lu, breite, farbe, nur=(lo[:, :, 3] > 100) & fern_vom_gelenk)
    return ueber(ueber(lage, falte), lu)


def umriss_erweitert(q, H, W):
    pkt = q.get("schulter_umriss", q["umriss"])
    return vieleck(pkt, H, W)


def werkzeug_bild(wcfg, figur_hoehe):
    """Werkzeug aus dem freigestellten Rohbild, auf Länge gebracht; Griff wie ToolGrip im Spiel:
    ein Zwölftel der Breite vom Stielende, Mitte der deckenden Pixel dieser Spalte."""
    a = np.array(Image.open(AUSGABE / wcfg["bild"]).convert("RGBA"))
    for x0, y0, x1, y1 in wcfg.get("weg", []):
        a[y0:y1, x0:x1, 3] = 0
    ys, xs = np.where(a[:, :, 3] > 8)
    a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    halb = a[:, :, 3] < 200
    if halb.any() and (~halb).any():
        _, (ny, nx) = ndimage.distance_transform_edt(halb, return_indices=True)
        a[halb, :3] = a[ny[halb], nx[halb], :3]
    breite = wcfg["laenge"] * figur_hoehe
    k = breite / a.shape[1]
    bild = Image.fromarray(a).resize((max(1, round(a.shape[1] * k)), max(1, round(a.shape[0] * k))), Image.LANCZOS)
    arr = np.array(bild)
    spalte = arr.shape[1] // 12
    zeilen = np.where(arr[:, spalte, 3] > 128)[0]
    griff = np.array([spalte, zeilen.mean() if len(zeilen) else arr.shape[0] / 2], float)
    spitze = np.array([arr.shape[1] - 1, griff[1]], float)
    return arr, griff, spitze


def werkzeug_lage(arr, griff, G, winkel, H, W):
    """Das Werkzeug mit dem Griff auf G, um winkel gedreht (0 = Kopf nach vorn, + nach unten)."""
    lage = np.zeros((H, W, 4), np.uint8)
    ox, oy = int(round(G[0] - griff[0])), int(round(G[1] - griff[1]))
    h, w = arr.shape[:2]
    lage[oy:oy + h, ox:ox + w] = arr
    return drehen(lage, G, winkel, G)


def zwei_knochen(S, Z, L1, L2, seite):
    """Ellbogen und Hand für Schulter S und Ziel Z. seite +1: natürliche Beugung (der Ellbogen
    liegt bei Blick nach rechts auf der Seite mit kreuz(Z - S, E - S) > 0), -1: umgeklappt,
    dazwischen schwenkt er durch die Tiefe (der Arm erscheint kürzer). Reicht der Arm nicht,
    bleibt die Hand vor dem Ziel stehen; zurück kommt auch die Fehlstrecke."""
    d = float(np.linalg.norm(Z - S))
    d_eff = min(max(d, abs(L1 - L2) + 1.0), L1 + L2 - 0.5)
    ach = (Z - S) / max(d, 1e-6)
    a = (L1 ** 2 - L2 ** 2 + d_eff ** 2) / (2 * d_eff)
    h = math.sqrt(max(L1 ** 2 - a ** 2, 0.0))
    senk = np.array([-ach[1], ach[0]])
    E = S + a * ach + seite * h * senk
    Hd = S + d_eff * ach
    return E, Hd, max(0.0, d - d_eff)


# ---------------------------------------------------------------- Zugaben

def zeichne_extra(bild, pose, punkte, cfg_arbeit):
    """Kleinigkeiten, die zur Arbeit gehören: Halmbündel, Beeren, Angelschnur, Späne."""
    zeich = ImageDraw.Draw(bild)
    for extra in pose["extra"]:
        art = extra["art"]
        if art == "buendel":
            # ein paar goldene Halme in der freien Hand, nach oben und vorn gefächert
            hx, hy = punkte["hand_frei"]
            for k, (dx, dy) in enumerate(((60, -150), (95, -130), (120, -100), (30, -160), (140, -70))):
                farbe = ((214, 170, 70), (186, 140, 52), (232, 196, 96), (170, 126, 44), (204, 160, 64))[k]
                zeich.line([(hx, hy), (hx + dx * extra.get("gross", 1), hy + dy * extra.get("gross", 1))],
                           fill=(70, 48, 20, 255), width=11)
                zeich.line([(hx, hy), (hx + dx * extra.get("gross", 1), hy + dy * extra.get("gross", 1))],
                           fill=farbe + (255,), width=6)
        elif art == "beeren":
            hx, hy = punkte[extra.get("hand", "hand_nah")]
            for dx, dy in ((-8, -14), (10, -6), (-2, 8)):
                zeich.ellipse([hx + dx - 11, hy + dy - 11, hx + dx + 11, hy + dy + 11], fill=(60, 10, 24, 255))
                zeich.ellipse([hx + dx - 8, hy + dy - 8, hx + dx + 8, hy + dy + 8], fill=(196, 30, 52, 255))
        elif art == "schnur":
            sx, sy = punkte["spitze"]
            ex, ey = extra["ende"][0] + RAND, extra["ende"][1] + RAND
            durchhang = extra.get("durchhang", 40)
            kurve = [(sx + (ex - sx) * s, sy + (ey - sy) * s + durchhang * 4 * s * (1 - s)) for s in np.linspace(0, 1, 24)]
            zeich.line(kurve, fill=(60, 46, 30, 230), width=6, joint="curve")
            zeich.line(kurve, fill=(214, 200, 170, 200), width=3, joint="curve")
    return bild


# ---------------------------------------------------------------- Figur

def rumpf_saeubern(rumpf, fcfg, H, W):
    """Was Qwen beim Rumpf ohne Arme stehen ließ, entfernen.

    "rumpf_flicken": Vielecke, die die Farbe des nächsten Rumpfpixels außerhalb bekommen - eine
    Hand, die hinter dem Rücken an der Hüfte hervorschaut. "rumpf_schnitt": Vielecke, die
    durchsichtig werden - ein Ärmelstummel an der Seite -, dazu eine dunkle Kante ("kante" Pixel
    breit) entlang des Schnitts, wie sie der gemalte Umriss sonst hat."""
    rumpf = rumpf.copy()
    deckt = rumpf[:, :, 3] > 8
    for punkte in fcfg.get("rumpf_flicken", []):
        loch = vieleck(punkte, H, W)
        quelle = ~loch & deckt
        _, (ny, nx) = ndimage.distance_transform_edt(~quelle, return_indices=True)
        rumpf[loch & deckt] = rumpf[ny[loch & deckt], nx[loch & deckt]]
    schnitt = np.zeros((H, W), bool)
    for punkte in fcfg.get("rumpf_schnitt", []):
        schnitt |= vieleck(punkte, H, W)
    if schnitt.any():
        schnitt &= rumpf[:, :, 3] > 0
        rumpf[schnitt, 3] = 0
        breite = fcfg.get("kante", 5)
        rand = ndimage.binary_dilation(schnitt, iterations=breite) & (rumpf[:, :, 3] > 8)
        farbe = np.array(fcfg.get("kante_farbe", [26, 22, 34]), np.float32)
        rumpf[rand, :3] = (0.2 * rumpf[rand, :3] + 0.8 * farbe).astype(np.uint8)
        rumpf[rand, 3] = 255
    for x0, y0, x1, y1 in fcfg.get("rumpf_weg_rechtecke", []):
        rumpf[y0 + RAND:y1 + RAND, x0 + RAND:x1 + RAND, 3] = 0
    return rumpf


def figur_posen(name, fcfg, arbeit, acfg, werkzeuge, figur_hoehe, n):
    a = schlag.lade(AUSGABE / fcfg["bild"])
    H, W = a.shape[:2]
    if fcfg.get("rumpf_bild"):
        rumpf = schlag.lade(AUSGABE / fcfg["rumpf_bild"])
    else:
        rumpf = a.copy()
        for punkte in fcfg["arme_weg"]:
            rumpf[vieleck(punkte, H, W), 3] = 0
    rumpf = rumpf_saeubern(rumpf, fcfg, H, W)
    ober, unter, S0, E0, H0 = arm_teile(a, fcfg, H, W)
    kappe = schulterkappe(ober, S0, H, W)
    # "arm_streckung": die Arme der Figuren sind kurz gemalt (großer Kopf) - etwas länger reichen sie
    # bis an den Stiel vor dem Körper; der Unterschied ist im Spiel kaum ein Pixel
    k_arm = fcfg.get("arm_streckung", 1.0)
    L1, L2 = float(np.linalg.norm(E0 - S0)) * k_arm, float(np.linalg.norm(H0 - E0)) * k_arm
    r_ellbogen = fcfg["arm_quelle"]["ellbogen_r"]
    # "kontur": Breite des dunklen Umrisses um die Arme in Rohbild-Pixeln (0 = keiner), so breit wie
    # die gemalten Umrisse; "kontur_farbe" wie die Kante der Rumpfschnitte
    k_breite = int(fcfg.get("kontur", 6))
    k_farbe = np.array(fcfg.get("kontur_farbe", fcfg.get("kante_farbe", [26, 22, 34])), np.uint8)
    dunkel = fcfg.get("fern_dunkel", 0.8)
    ober_f, unter_f, kappe_f = ober.copy(), unter.copy(), kappe.copy()
    for t in (ober_f, unter_f, kappe_f):
        t[:, :, :3] = (t[:, :, :3].astype(np.float32) * dunkel).astype(np.uint8)
    huefte = auf_leinwand(fcfg["huefte"])
    band = fcfg.get("band", 170)
    S_nah0, S_fern0 = auf_leinwand(fcfg["schulter_nah"]), auf_leinwand(fcfg["schulter_fern"])
    ys, xs = np.where(rumpf[:, :, 3] > 8)
    kasten = (max(0, xs.min() - 300), max(0, ys.min() - 300), min(W, xs.max() + 300), min(H, int(huefte[1]) + 40))

    wname = acfg.get("werkzeug")
    if wname:
        warr, wgriff, wspitze = werkzeug_bild(werkzeuge[wname], figur_hoehe)
    halter = acfg.get("halter", "beide")       # beide, nah, fern - wer das Werkzeug hält
    fehler = []
    bilder = []
    for k, pose in enumerate(bahn(acfg["schluessel"], n, acfg.get("zweite_hand", 0.0))):
        lam = pose["neigung"]
        unten = rumpf.copy()
        unten[:int(huefte[1]) - 60] = 0
        koerper = beugen(rumpf, huefte, lam, band, kasten)
        # unter der Hüfte bleibt alles, wo beugen nichts hinlegt
        koerper = ueber(unten, koerper) if lam else koerper
        S_nah, S_fern = gebeugt(S_nah0, huefte, lam, band), gebeugt(S_fern0, huefte, lam, band)
        G = auf_leinwand((pose["gx"], pose["gy"]))
        frei = auf_leinwand((pose["hx"], pose["hy"]))
        punkte = {}
        werkzeug = None
        if wname:
            r = math.radians(pose["winkel"])
            u = np.array([math.cos(r), math.sin(r)])
            werkzeug = werkzeug_lage(warr, wgriff, G, pose["winkel"], H, W)
            punkte["spitze"] = G + (wspitze[0] - wgriff[0]) * u
            G2 = G + pose["zweite"] * warr.shape[1] * u
        ziele = {}
        if halter == "beide":
            ziele["nah"], ziele["fern"] = G, G2
        elif halter == "nah":
            ziele["nah"], ziele["fern"] = G, frei
        elif halter == "fern":
            ziele["nah"], ziele["fern"] = frei, G
        else:   # keine Hand am Werkzeug: beide frei (pfluecken: "griff" ist die nahe Hand)
            ziele["nah"], ziele["fern"] = G, frei
        lagen, unterarme = {}, {}
        for arm, S, seite, (to, tu, tk) in (("nah", S_nah, pose["e_nah"], (ober, unter, kappe)),
                                            ("fern", S_fern, pose["e_fern"], (ober_f, unter_f, kappe_f))):
            E, Hd, fehl = zwei_knochen(S, ziele[arm], L1, L2, seite)
            if fehl > 2:
                fehler.append(f"{arm} Bild {k + 1}: {fehl:.0f} px zu kurz")
            lo, lu = affin(to, S0, E0, S, E), affin(tu, E0, H0, E, Hd)
            lk = affin(tk, S0, E0, S, E)
            lk[koerper[:, :, 3] <= 8, 3] = 0
            lo = ueber(lk, lo)
            # runde Schulterkappe (schon im Oberarm), Umriss um den ganzen Arm (Nutzer 2026-12-06)
            lagen[arm] = arm_mit_kontur(lo, lu, E, r_ellbogen, k_breite, k_farbe) if k_breite else ueber(lo, lu)
            unterarme[arm] = (lu, E)
            punkte["hand_" + arm] = Hd
            punkte["ellbogen_" + arm] = E
        punkte["hand_frei"] = punkte["hand_fern"] if halter in ("nah", "keiner") else punkte["hand_nah"]
        if werkzeug is not None and pose["hinten"] is None:
            # Kreuzt das Werkzeug vom Griff bis zum Kopf den Kopf der Figur ("kopf": Ellipse um Kopf
            # und Hut, beugt sich mit), liegt es dahinter - ein erhobener Stiel vor dem Gesicht
            # verdeckte es (Hammer und Spitzhacke beim Ausholen); sonst davor
            kx, ky, krx, kry = fcfg["kopf"]
            K = gebeugt(auf_leinwand((kx, ky)), huefte, lam, band)
            r = math.radians(pose["winkel"])
            ende = G + (wspitze[0] - wgriff[0]) * np.array([math.cos(r), math.sin(r)])
            pose["hinten"] = any(((G[0] + s * (ende[0] - G[0]) - K[0]) / krx) ** 2
                                 + ((G[1] + s * (ende[1] - G[1]) - K[1]) / kry) ** 2 <= 1
                                 for s in np.linspace(0, 1, 40))
            # Liegt die nahe Hand, die den Griff hält, selbst über dem Kopf, ist das Werkzeug davor: die
            # Faust wird vor dem Kopf gezeichnet, ein Stiel, der von ihr aus hinter den Hut lief, sah aus,
            # als stecke die Axt hinter dem Dorfbewohner (Nutzer 2026-12-06, Holz Bild 11)
            if halter in ("beide", "nah") and ((G[0] - K[0]) / krx) ** 2 + ((G[1] - K[1]) / kry) ** 2 <= 1:
                pose["hinten"] = False
            # "vorn_bilder" (Bildnummern ab 1): dort liegt das Werkzeug trotzdem vorn - der Hammer
            # schwingt in der nahen Hand vor dem Gesicht hoch; hinter Kopf und Rumpf verschwand er
            # im Durchschwung ganz (im Spiel ein Flackern)
            if k + 1 in acfg.get("vorn_bilder", []):
                pose["hinten"] = False
        bild = np.zeros_like(a)
        if werkzeug is not None and pose["hinten"]:
            bild = ueber(bild, werkzeug)
        # Der ferne Arm ("fern_schicht"):
        #   "geteilt" (Standard) - der Oberarm hinter dem Rumpf, Unterarm und Hand davor, wie die
        #       erhobene Faust im Standbild: der Arm kommt hinter der Brust hervor und greift den Stiel.
        #   "vorn" - der ganze Arm vor dem Rumpf (2026-11-27; die Schulter saß dann wie ein loses
        #       Ärmelstück mitten auf der Brust).
        #   "hinten" - der ganze Arm hinter dem Rumpf (bis 2026-11-27; Nutzer: „als hätten die
        #       dorfbewohner beim hacken nur einen Arm“).
        # Alte Angabe "fern_vorn": true/false steht für "vorn"/"hinten".
        alt = acfg.get("fern_vorn", fcfg.get("fern_vorn"))
        fern_schicht = acfg.get("fern_schicht", fcfg.get("fern_schicht",
                                "geteilt" if alt is None else ("vorn" if alt else "hinten")))
        # "fern_vorn_bilder" (Bildnummern ab 1): dort liegt der ganze ferne Arm vor der Brust - er
        # kreuzt sie zum Griff an der nahen Schulter (Axt geschultert, Ausholen). Hinter dem Rumpf
        # verschwand er dort ganz, und Qwen-Image malte beim Neumalen nur einen Arm (Nutzer
        # 2026-12-06: „wo sind hier die Arme“)
        fern_hand_vorn = k + 1 in acfg.get("fern_vorn_bilder", [])
        if fern_hand_vorn:
            fern_schicht = "vorn"
        if fern_schicht in ("hinten", "geteilt"):
            bild = ueber(bild, lagen["fern"])
        bild = ueber(bild, koerper)
        if fern_schicht in ("vorn", "geteilt"):
            if fern_schicht == "vorn":
                bild = ueber(bild, lagen["fern"])
            else:
                # Unterarm samt Hand noch einmal vor dem Rumpf; sein Umriss nur über dem Rumpf (wo er
                # über den Rand hinausragt, zeigt ihn schon der ganze Arm dahinter - ohne Strich im Gelenk)
                lu, E = unterarme["fern"]
                if k_breite:
                    bild = ueber(bild, kontur(lu, k_breite, k_farbe, nur=koerper[:, :, 3] > 8))
                bild = ueber(bild, lu)
            kx, ky, krx, kry = fcfg["kopf"]
            K = gebeugt(auf_leinwand((kx, ky)), huefte, lam, band)
            yy, xx = np.ogrid[0:H, 0:W]
            kopf = koerper.copy()
            kopf[((xx - K[0]) / krx) ** 2 + ((yy - K[1]) / kry) ** 2 > 1, 3] = 0
            bild = ueber(bild, kopf)
        if werkzeug is not None and not pose["hinten"]:
            bild = ueber(bild, werkzeug)
        # In den "fern_vorn_bilder" greift auch die ferne Hand vor dem Stiel: Unterarm samt Hand noch
        # einmal über dem Werkzeug - darunter blieb von ihr nur ein Ärmelstummel auf der Brust
        if fern_hand_vorn and werkzeug is not None and not pose["hinten"]:
            lu, _ = unterarme["fern"]
            if k_breite:
                bild = ueber(bild, kontur(lu, k_breite, k_farbe))
            bild = ueber(bild, lu)
        bild = ueber(bild, lagen["nah"])
        bild_img = zeichne_extra(Image.fromarray(bild), pose, punkte, acfg)
        bilder.append(np.array(bild_img))
    if fehler:
        print(f"  {name}/{arbeit}: Arm reicht nicht - " + "; ".join(fehler))
    return bilder, (ober, unter)


def teile_probe(name, fcfg):
    """Kontrollbild: Oberarm rot, Unterarm grün, Gelenke und Schultern als Punkte."""
    a = schlag.lade(AUSGABE / fcfg["bild"])
    H, W = a.shape[:2]
    ober, unter, S0, E0, H0 = arm_teile(a, fcfg, H, W)
    probe = a.copy()
    for t, farbe in ((ober, (255, 0, 0)), (unter, (0, 255, 0))):
        m = t[:, :, 3] > 8
        probe[m, :3] = (0.45 * probe[m, :3] + 0.55 * np.array(farbe)).astype(np.uint8)
    for punkte in fcfg.get("arme_weg", []):
        m = vieleck(punkte, H, W)
        probe[m, 2] = np.maximum(probe[m, 2], 200)
    bild = Image.fromarray(probe)
    zeich = ImageDraw.Draw(bild)
    for p, farbe in ((S0, (255, 255, 0)), (E0, (255, 255, 0)), (H0, (255, 255, 0)),
                     (auf_leinwand(fcfg["schulter_nah"]), (255, 0, 255)), (auf_leinwand(fcfg["schulter_fern"]), (255, 0, 255)),
                     (auf_leinwand(fcfg["huefte"]), (0, 255, 255))):
        zeich.ellipse([p[0] - 7, p[1] - 7, p[0] + 7, p[1] + 7], fill=farbe + (255,))
    ZIEL.mkdir(parents=True, exist_ok=True)
    bild.crop((RAND, RAND, W - RAND, H - RAND)).save(ZIEL / f"{name}_teile.png")


def ausgeben(arbeit, acfg, alle, figur):
    """Gemeinsame Leinwand aller Zeitalter für eine Arbeit: Zuschnitt der Figur, erweitert bis
    alle Bilder hineinpassen, Unterkante fest. Eckpixel (Deckkraft 9) legen sie fest.

    Wie bei schlag.py waagerecht symmetrisch um die Figurenmitte (anker 0,5): das Spiel zeichnet
    die Arbeitsbilder dann wie die Schlagbilder der Soldaten und braucht keine Ankerwerte, die
    nach jedem neuen Lauf nachzutragen wären. Die Axt ragt nur nach vorn - die Leinwand wird
    dadurch höchstens ein Viertel breiter, die Bilder bleiben klein."""
    zx0, zy0, zx1, zy1 = (v_ + RAND for v_ in schlag.zuschnitt(figur))
    box = [zx0, zy0, zx1, zy1]
    for bilder in alle.values():
        for b in bilder:
            ys, xs = np.where(b[:zy1, :, 3] > 8)
            box = [min(box[0], xs.min()), min(box[1], ys.min()), max(box[2], xs.max() + 1), box[3]]
    mitte = (zx0 + zx1) / 2
    halb = max(mitte - box[0], box[2] - mitte) + 4
    # zx0 + zx1 ist ganzzahlig: x1 = zx0 + zx1 - x0 legt die Mitte genau auf mitte
    x0 = int(math.floor(mitte - halb))
    x1 = zx0 + zx1 - x0
    y0, y1 = box[1] - 4, zy1
    breite_lw = alle[next(iter(alle))][0].shape[1]
    if x0 < 0 or x1 > breite_lw:
        raise SystemExit(f"{arbeit}: Leinwand {x0}..{x1} ragt aus dem Bild (0..{breite_lw}) - RAND in schlag.py vergrößern")
    anker = (mitte - x0) / (x1 - x0)
    zielbreite = round(128 * (x1 - x0) / (zx1 - zx0))
    ZIEL.mkdir(parents=True, exist_ok=True)
    for name, bilder in alle.items():
        for k, b in enumerate(bilder):
            b = b.copy()
            b[y1:] = 0
            for px, py in ((x0, y0), (x1 - 1, y1 - 1)):
                if b[py, px, 3] <= 8:
                    b[py, px] = (0, 0, 0, 9)
            Image.fromarray(b).save(ZIEL / f"{name}_{arbeit}{k + 1}_1.png")
            bilder[k] = b
        sk = 0.3
        bw, bh = int((x1 - x0) * sk), int((y1 - y0) * sk)
        blatt = Image.new("RGBA", (bw * len(bilder), bh), (110, 150, 80, 255))
        for k, b in enumerate(bilder):
            blatt.alpha_composite(Image.fromarray(b[y0:y1, x0:x1]).resize((bw, bh), Image.LANCZOS), (k * bw, 0))
        blatt.save(ZIEL / f"{name}_{arbeit}_blatt.png")
    print(f"{arbeit}: Leinwand {x1 - x0}x{y1 - y0} (Figur {zx1 - zx0}x{zy1 - zy0}), "
          f"Zielbreite {zielbreite}, anker {anker:.4f}")
    return {"zielbreite": int(zielbreite), "anker": round(float(anker), 4), "breite": int(x1 - x0), "hoehe": int(y1 - y0)}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("arbeiten", nargs="*")
    ap.add_argument("--figur", nargs="*", default=None)
    ap.add_argument("--bilder", type=int, default=None, help="Zahl der Bilder je Arbeit (sonst aus arbeit.json)")
    args = ap.parse_args()
    cfg = json.loads((HIER / "arbeit.json").read_text(encoding="utf-8"))
    figuren = {k: f for k, f in cfg["figuren"].items() if args.figur is None or k in args.figur}
    zuschnitt = schlag.zuschnitt(cfg["figur"])
    figur_hoehe = zuschnitt[3] - zuschnitt[1]
    for name, fcfg in figuren.items():
        teile_probe(name, fcfg)
    ergebnis = {}
    for arbeit in args.arbeiten or list(cfg["arbeiten"]):
        acfg = cfg["arbeiten"][arbeit]
        n = args.bilder or acfg.get("bilder", cfg.get("bilder", 12))
        alle = {}
        for name, fcfg in figuren.items():
            alle[name], _ = figur_posen(name, fcfg, arbeit, acfg, cfg["werkzeuge"], figur_hoehe, n)
        ergebnis[arbeit] = ausgeben(arbeit, acfg, alle, cfg["figur"])
    # die Leinwände aller Arbeiten (auch der diesmal nicht gerechneten) in einer Datei
    datei = ZIEL / "leinwand.json"
    alle = json.loads(datei.read_text(encoding="utf-8")) if datei.exists() else {}
    alle.update(ergebnis)
    datei.write_bytes((json.dumps(alle, indent=1, ensure_ascii=False) + "\n").encode())


if __name__ == "__main__":
    main()
