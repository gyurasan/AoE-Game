"""Mauerbilder aus mauern_blender.py verkleinern und auf eine gemeinsame Höhe je Art und Zeitalter schneiden.

    python mauern_fertig.py <renderordner> <zielordner>      -> <ziel>/<zeitalter>/mauer/<art>_<maske>.png
"""
import glob, os, re, sys
from PIL import Image

quelle, ziel = sys.argv[1:3]
B, H = 128, 272
gruppen = {}
for f in sorted(glob.glob(quelle + "/*.png")):
    m = re.fullmatch(r"(palisade|steinmauer)_(\w+)_(\d\d)\.png", os.path.basename(f))
    if m:
        gruppen.setdefault(m.groups()[:2], []).append((m[3], f))
for (art, alter), bilder in gruppen.items():
    fertig = []
    for maske, f in bilder:
        # premultipliziert verkleinern, sonst werden die Kanten dunkel
        fertig.append((maske, Image.open(f).convert("RGBA").convert("RGBa").resize((B, H), Image.LANCZOS).convert("RGBA")))
    oben = min(b.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox()[1] for _, b in fertig)
    oben -= oben % 4                       # Bildhöhe durch 4 teilbar (Texturkompression)
    os.makedirs(f"{ziel}/{alter}/mauer", exist_ok=True)
    for maske, b in fertig:
        b.crop((0, oben, B, H)).save(f"{ziel}/{alter}/mauer/{art}_{maske}.png", optimize=True)
    print(art, alter, len(fertig), "Bilder", B, "x", H - oben)
