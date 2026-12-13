"""Übernimmt die gewählten Bilder aus tools/bilder/ausgabe ins Content-Verzeichnis des Spiels.

Python-Fassung von uebernehmen.ps1 für den Mac (JZ0, 2026-12-13): das PowerShell-Skript rechnet
mit System.Drawing (GDI+), das es nur unter Windows gibt. Dieselben Felder in bilder.json,
dieselben Schritte in derselben Reihenfolge - die Beschreibung der Felder steht in
uebernehmen.ps1. Braucht numpy und Pillow, also das Python der ComfyUI-venv:

    ~/Apps/ComfyUI/venv/bin/python tools/bilder/uebernehmen.py                  # alle Gruppen
    ~/Apps/ComfyUI/venv/bin/python tools/bilder/uebernehmen.py --gruppe icons
    ~/Apps/ComfyUI/venv/bin/python tools/bilder/uebernehmen.py --gruppe baeume --namen 'birke*' 'buche*'

Für jeden Eintrag mit "ziel" nimmt es das Bild mit dem eingetragenen Seed
(ausgabe/<gruppe>/<name>_<seed>.png). Neue Ziele muss danach noch jemand in
Content/AgeOfEvolutions.mgcb eintragen.
"""
import argparse
import fnmatch
import json
import struct
import subprocess
import sys
import tempfile
from io import BytesIO
from pathlib import Path

import numpy as np
from PIL import Image

sys.stdout.reconfigure(encoding="utf-8", errors="replace")

HIER = Path(__file__).resolve().parent
CONTENT = (HIER / ".." / ".." / "AgeOfEvolutions" / "AgeOfEvolutions.Core" / "Content").resolve()


# --- Bausteine (wie die Klasse Nachbearbeitung in uebernehmen.ps1) -----------------------------

def px(bild: Image.Image) -> np.ndarray:
    """RGBA als float-Feld H x B x 4 (0 bis 255)."""
    return np.asarray(bild.convert("RGBA"), dtype=np.float64)


def bild(feld: np.ndarray) -> Image.Image:
    return Image.fromarray(np.clip(np.round(feld), 0, 255).astype(np.uint8), "RGBA")


def sichtbar(b: Image.Image, schwelle: int = 8):
    """Das kleinste Rechteck (x, y, b, h) mit Alpha über der Schwelle; das ganze Bild, wenn nichts sichtbar ist."""
    a = np.asarray(b.convert("RGBA"))[:, :, 3] > schwelle
    if not a.any():
        return (0, 0, b.width, b.height)
    ys, xs = np.nonzero(a)
    return (int(xs.min()), int(ys.min()), int(xs.max() - xs.min() + 1), int(ys.max() - ys.min() + 1))


def ausschnitt(b: Image.Image, r) -> Image.Image:
    x, y, w, h = (int(v) for v in r)
    return b.convert("RGBA").crop((x, y, x + w, y + h))


def auf_groesse(b: Image.Image, w: int, h: int) -> Image.Image:
    """Hochwertig verkleinern; Pillow rechnet RGBA dabei vormultipliziert (kein Saum)."""
    return b.convert("RGBA").resize((max(1, w), max(1, h)), Image.Resampling.BICUBIC, reducing_gap=3.0)


def auf_breite(b: Image.Image, breite: int) -> Image.Image:
    hoehe = max(1, round(b.height * breite / b.width))
    return auf_groesse(b, breite, hoehe)


def glatt(t: np.ndarray) -> np.ndarray:
    return t * t * (3 - 2 * t)


def kachelbar(b: Image.Image, breite: int) -> Image.Image:
    """Um eine halbe Breite und Höhe versetzt, die Naht im Mittelkreuz weich mit dem Original überdeckt."""
    o = px(b)
    h, w = o.shape[:2]
    s = np.roll(o, shift=(-(h // 2), -(w // 2)), axis=(0, 1))
    mx = np.maximum(0, 1 - np.abs(np.arange(w) - w / 2.0) / breite)
    my = np.maximum(0, 1 - np.abs(np.arange(h) - h / 2.0) / breite)
    m = np.maximum(glatt(mx)[None, :], glatt(my)[:, None])[:, :, None]
    return bild(s * (1 - m) + o * m)


def filter_quadrat(feld: np.ndarray, r: int, dehnen: bool) -> np.ndarray:
    """Minimum (erodieren) oder Maximum (dehnen) eines Ja/Nein-Felds über ein Quadrat mit Halbmesser r."""
    aus = feld.copy()
    for achse in (1, 0):
        pad = [(0, 0), (0, 0)]
        pad[achse] = (r, r)
        p = np.pad(aus, pad, constant_values=not dehnen)
        fenster = np.lib.stride_tricks.sliding_window_view(p, 2 * r + 1, axis=achse)
        aus = fenster.any(axis=-1) if dehnen else fenster.all(axis=-1)
    return aus


def weisse_loecher(b: Image.Image, rand: int = 3) -> Image.Image:
    """Weiße Löcher in einem freigestellten Bild durchsichtig machen (siehe uebernehmen.ps1)."""
    o = px(b)
    rgb = o[:, :, :3]
    lo, hi = rgb.min(axis=2), rgb.max(axis=2)
    weiss = (lo >= 232) & (hi - lo <= 24)
    loch = filter_quadrat(filter_quadrat(weiss, 2, False), 2, True)
    zone = filter_quadrat(loch, rand, True)
    # Einzelne weiße Glanzpunkte außerhalb der Löcher bekommen die Farbe ihrer nicht weißen Nachbarn
    h, w = weiss.shape
    nicht = (~weiss).astype(np.float64)
    summe = np.zeros_like(rgb)
    anzahl = np.zeros((h, w))
    p_rgb = np.pad(rgb, ((1, 1), (1, 1), (0, 0)))
    p_n = np.pad(nicht, 1)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            n = p_n[1 + dy:1 + dy + h, 1 + dx:1 + dx + w]
            summe += p_rgb[1 + dy:1 + dy + h, 1 + dx:1 + dx + w] * n[:, :, None]
            anzahl += n
    rand_frei = np.zeros((h, w), bool)
    rand_frei[1:-1, 1:-1] = True
    glanz = weiss & ~zone & rand_frei & (anzahl > 0)
    rgb[glanz] = np.floor(summe[glanz] / anzahl[glanz][:, None])
    # In den Löchern Weiß wie "Farbe zu Alpha" herausrechnen; ab a = 0,45 voll deckend
    a = ((255 - rgb) / 255.0).max(axis=2)
    t = np.minimum(1.0, a / 0.45)
    neu = glatt(t)
    mit = zone & (a > 0.001)
    entmischt = np.clip(255 - (255 - rgb) / np.maximum(a, 1e-9)[:, :, None], 0, 255)
    rgb[mit] = np.round(entmischt[mit])
    o[:, :, 3] = np.where(zone, np.minimum(o[:, :, 3], np.round(neu * 255)), o[:, :, 3])
    o[:, :, :3] = rgb
    return bild(o)


def kasten(feld: np.ndarray, r: int, achse: int) -> np.ndarray:
    """Kastenfilter mit Halbmesser r entlang einer Achse, am Rand gespiegelt."""
    pad = [(0, 0), (0, 0)]
    pad[achse] = (r + 1, r)
    p = np.pad(feld, pad, mode="symmetric")
    c = np.cumsum(p, axis=achse)
    n = feld.shape[achse]
    hinten = np.take(c, np.arange(2 * r + 1, 2 * r + 1 + n), axis=achse)
    vorn = np.take(c, np.arange(0, n), axis=achse)
    return (hinten - vorn) / (2 * r + 1)


def ausgleichen(b: Image.Image, r: int) -> Image.Image:
    """Großflächige Helligkeit und Farbe je Kanal ausgleichen: Pixel * Mittel / Umgebung."""
    o = px(b)
    for k in range(3):
        kanal = o[:, :, k]
        mittel = kanal.mean()
        g = kanal
        for _ in range(2):
            g = kasten(kasten(g, r, 1), r, 0)
        o[:, :, k] = np.clip(np.round(kanal * (mittel / np.maximum(1.0, g))), 0, 255)
    return bild(o)


def entgruenen(b: Image.Image) -> Image.Image:
    """Grünstich vom Green-Screen entfernen: Grün höchstens so stark wie das stärkere von Rot und Blau."""
    o = px(b)
    sicht = o[:, :, 3] > 0
    grenze = np.maximum(o[:, :, 0], o[:, :, 2])
    o[:, :, 1] = np.where(sicht, np.minimum(o[:, :, 1], grenze), o[:, :, 1])
    return bild(o)


def blau_zu_rot(b: Image.Image, saettigung: float) -> Image.Image:
    """Kräftiges Blau (Farbton 190-260 Grad, Sättigung ab saettigung) wird Rot, Helligkeit bleibt."""
    o = px(b)
    r, g, bl = o[:, :, 0] / 255, o[:, :, 1] / 255, o[:, :, 2] / 255
    mx = np.maximum(r, np.maximum(g, bl))
    mn = np.minimum(r, np.minimum(g, bl))
    c = mx - mn
    with np.errstate(divide="ignore", invalid="ignore"):
        s = np.where(mx > 0, c / mx, 0)
        h = np.where(mx == r, 60 * np.fmod((g - bl) / c, 6),
                     np.where(mx == g, 60 * ((bl - r) / c + 2), 60 * ((r - g) / c + 4)))
    h = np.where(h < 0, h + 360, h)
    wahl = (o[:, :, 3] > 0) & (c > 0) & (mx >= 0.15) & (h >= 190) & (h <= 260) & (s >= saettigung)
    neu = np.nan_to_num(np.fmod((h - 225) * 0.4 + 360, 360))   # Grau (c = 0) hat keinen Farbton
    x = c * (1 - np.abs(np.fmod(neu / 60, 2) - 1))
    m = mx - c
    z = np.zeros_like(c)
    sektor = np.floor(neu / 60).astype(int)
    r1 = np.select([sektor == 0, sektor == 1, sektor == 4, sektor == 5], [c, x, x, c], z)
    g1 = np.select([sektor == 0, sektor == 1, sektor == 2, sektor == 3], [x, c, c, x], z)
    b1 = np.select([sektor == 2, sektor == 3, sektor == 4, sektor == 5], [x, c, c, x], z)
    for k, kanal in enumerate((r1, g1, b1)):
        o[:, :, k] = np.where(wahl, np.round((kanal + m) * 255), o[:, :, k])
    return bild(o)


def quadratisch(b: Image.Image, schwelle: int, rand: float) -> Image.Image:
    """Auf den sichtbaren Bereich beschneiden und mittig auf ein durchsichtiges Quadrat setzen."""
    x, y, w, h = sichtbar(b, schwelle)
    kante = int(np.ceil(max(w, h) / (1 - 2 * rand)))
    ziel = Image.new("RGBA", (kante, kante), (0, 0, 0, 0))
    ziel.paste(ausschnitt(b, (x, y, w, h)), ((kante - w) // 2, (kante - h) // 2))
    return ziel


def von_unten_bgra(b: Image.Image) -> bytes:
    a = np.asarray(b.convert("RGBA"))[::-1, :, [2, 1, 0, 3]]
    return np.ascontiguousarray(a).tobytes()


def ico_speichern(b: Image.Image, ziel: Path, groessen) -> None:
    """Windows-Symbol: bis 128 px als 32-Bit-DIB mit UND-Maske, 256 px als PNG."""
    bilder = []
    for n in groessen:
        q = auf_groesse(b, n, n)
        if n >= 256:
            puffer = BytesIO()
            q.save(puffer, "PNG")
            bilder.append(puffer.getvalue())
            continue
        daten = von_unten_bgra(q)
        zeile = (n + 31) // 32 * 4
        maske = bytearray(zeile * n)
        alpha = np.asarray(q)[::-1, :, 3]
        for y in range(n):
            for x in range(n):
                if alpha[y, x] == 0:
                    maske[y * zeile + x // 8] |= 0x80 >> (x % 8)
        kopf = struct.pack("<iiihhiiiiii", 40, n, 2 * n, 1, 32, 0, len(daten) + len(maske), 0, 0, 0, 0)
        bilder.append(kopf + daten + bytes(maske))
    with open(ziel, "wb") as f:
        f.write(struct.pack("<hhh", 0, 1, len(groessen)))
        versatz = 6 + 16 * len(groessen)
        for n, daten in zip(groessen, bilder):
            k = 0 if n >= 256 else n
            f.write(struct.pack("<BBBBhhii", k, k, 0, 0, 1, 32, len(daten), versatz))
            versatz += len(daten)
        for daten in bilder:
            f.write(daten)


def bmp_speichern(b: Image.Image, ziel: Path) -> None:
    """32-Bit-BMP mit BITMAPV5HEADER und Alphamaske (SDL zeigt das Fenstersymbol sonst eckig)."""
    daten = von_unten_bgra(b)
    with open(ziel, "wb") as f:
        f.write(b"BM" + struct.pack("<iii", 14 + 124 + len(daten), 0, 14 + 124))
        f.write(struct.pack("<iiihhiiiiii", 124, b.width, b.height, 1, 32, 3, len(daten), 2835, 2835, 0, 0))
        f.write(struct.pack("<IIII", 0x00FF0000, 0x0000FF00, 0x000000FF, 0xFF000000))
        f.write(struct.pack("<I", 0x73524742))          # LCS_sRGB
        f.write(bytes(36 + 12))                          # Endpunkte und Gamma: bei sRGB ungenutzt
        f.write(struct.pack("<iiii", 4, 0, 0, 0))        # LCS_GM_IMAGES, kein Profil
        f.write(daten)


def naht(b: Image.Image) -> Image.Image:
    """"kachelbar": "naht" - Image Quilting in naht.py (mit demselben Python)."""
    with tempfile.TemporaryDirectory() as tmp:
        ein, aus = Path(tmp) / "ein.png", Path(tmp) / "aus.png"
        b.save(ein)
        subprocess.run([sys.executable, "-I", str(HIER / "naht.py"), str(ein), str(aus)], check=True)
        return Image.open(aus).convert("RGBA").copy()


# --- Ablauf (wie der Skriptteil von uebernehmen.ps1) -------------------------------------------

def wert(eintrag: dict, gruppe: dict, feld: str):
    return eintrag[feld] if eintrag.get(feld) is not None else gruppe.get(feld)


def quelle_von(gruppe: str, e: dict) -> Path:
    return HIER / "ausgabe" / gruppe / f"{e['name']}_{e['seed']}.png"


def vereinigung(a, b):
    x0, y0 = min(a[0], b[0]), min(a[1], b[1])
    x1, y1 = max(a[0] + a[2], b[0] + b[2]), max(a[1] + a[3], b[1] + b[3])
    return (x0, y0, x1 - x0, y1 - y0)


def main() -> None:
    teile = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    teile.add_argument("--gruppe", default="")
    teile.add_argument("--namen", nargs="*", default=[], help="nur Einträge, deren Name auf ein Muster passt (* und ?)")
    args = teile.parse_args()
    namen = [n for m in args.namen for n in m.split(",") if n]
    katalog = json.loads((HIER / "bilder.json").read_text(encoding="utf-8"))
    gruppen = {k: v for k, v in katalog.items() if isinstance(v, dict) and "bilder" in v}

    # Figuren: das gemeinsame Rechteck aller Einträge einer Figur, über alle Gruppen
    figuren: dict = {}
    for gname, g in gruppen.items():
        for e in g["bilder"]:
            if not e.get("figur") or not e.get("ziel"):
                continue
            q = quelle_von(gname, e)
            if not q.exists():
                continue
            r = sichtbar(Image.open(q), 8)
            figuren[e["figur"]] = vereinigung(figuren[e["figur"]], r) if e["figur"] in figuren else r

    # Figuren mit "figur_basis": Rechteck der Basis symmetrisch und nach oben erweitert, Unterkante fest
    basis_faktor: dict = {}
    for gname, g in gruppen.items():
        for e in g["bilder"]:
            if not e.get("figur_basis") or not e.get("ziel") or e.get("figur") in basis_faktor:
                continue
            if e["figur_basis"] not in figuren or e.get("figur") not in figuren:
                continue
            b, f = figuren[e["figur_basis"]], figuren[e["figur"]]
            mitte = b[0] + b[2] / 2.0
            halb = max(b[2] / 2.0, max(mitte - f[0], f[0] + f[2] - mitte))
            links, rechts = int(np.floor(mitte - halb)), int(np.ceil(mitte + halb))
            oben = min(b[1], f[1])
            if links < 0:
                sys.exit(f"{e['figur']}: Rechteck ragt links aus dem Bild ({links})")
            figuren[e["figur"]] = (links, oben, rechts - links, b[1] + b[3] - oben)
            basis_faktor[e["figur"]] = (rechts - links) / b[2]

    for gname, g in gruppen.items():
        if args.gruppe and gname != args.gruppe:
            continue
        for e in g["bilder"]:
            if not e.get("ziel"):
                continue
            if namen and not any(fnmatch.fnmatchcase(e["name"], m) for m in namen):
                continue
            q = quelle_von(gname, e)
            if not q.exists():
                sys.exit(f"fehlt: {q} - erst qwen_image.py {gname} laufen lassen")
            ziel = CONTENT / e["ziel"]
            ziel.parent.mkdir(parents=True, exist_ok=True)
            b = Image.open(q).convert("RGBA")

            if wert(e, g, "programmsymbol"):
                basis = ziel.with_suffix("")
                quadrat = quadratisch(b, 8, 0.02)
                ico_speichern(quadrat, basis.with_suffix(".ico"), [16, 20, 24, 32, 40, 48, 64, 128, 256])
                bmp_speichern(auf_groesse(quadrat, 256, 256), basis.with_suffix(".bmp"))
                auf_groesse(quadrat, 1024, 1024).save(ziel.parent / "icon-1024.png")
                print(f"{q.name:<34} -> {e['ziel']} (ico 16-256, bmp 256, icon-1024.png)")
                continue
            if rahmen := wert(e, g, "ausschnitt"):
                b = ausschnitt(b, rahmen)
            if groesse := wert(e, g, "zielgroesse"):
                b = auf_groesse(b, int(groesse[0]), int(groesse[1]))
            if ausgleich := wert(e, g, "ausgleichen"):
                b = ausgleichen(b, int(b.width * float(ausgleich)))
            kachel = wert(e, g, "kachelbar")
            if kachel == "naht":
                b = naht(b)
            elif kachel:
                b = kachelbar(b, b.width // 8)
            if wert(e, g, "loecher"):
                b = weisse_loecher(b, 3)
            if wert(e, g, "entgruenen"):
                b = entgruenen(b)
            if e.get("figur") and e["figur"] in figuren:
                b = ausschnitt(b, figuren[e["figur"]])
            elif wert(e, g, "zuschneiden"):
                b = ausschnitt(b, sichtbar(b, 8))
            breite = wert(e, g, "zielbreite")
            if breite and e.get("figur_basis") and e.get("figur") in basis_faktor:
                breite = round(float(breite) * basis_faktor[e["figur"]])
            if breite:
                b = auf_breite(b, int(breite))
            if wert(e, g, "spielerfarben"):
                basis = str(ziel.with_suffix(""))
                b.save(basis + "_blau.png")
                s = wert(e, g, "blau_saettigung")
                blau_zu_rot(b, 0.3 if s is None else float(s)).save(basis + "_rot.png")
                print(f"{q.name:<34} -> {e['ziel']} (blau, rot; {b.width}x{b.height})")
            else:
                b.save(ziel)
                print(f"{q.name:<34} -> {e['ziel']}")


if __name__ == "__main__":
    main()
