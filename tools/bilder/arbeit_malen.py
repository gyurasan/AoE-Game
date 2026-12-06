"""Malt die Arbeitsbilder der Dorfbewohner (AR1) mit Qwen-Image neu - die Gliederpuppe aus
arbeit.py ist nur noch Vorlage für Pose, Umriss und Werkzeuglage (Nutzer 2026-12-06: die
Puppenbilder mit ausgeschnittenen, gedrehten Armen „unbrauchbar“; gewählt: Neuzeichnen mit
ControlNet, 6 Bilder je Arbeit).

Ablauf je Arbeit, für alle Figuren (Zeitalter) aus arbeit.json:

 1. arbeit.py <arbeit> zeichnet die Puppe: 12 Bilder je Figur auf einer gemeinsamen Leinwand
    nach ausgabe/arbeit/ (Eckpixel mit Deckkraft 9 legen die Leinwand fest).
 2. arbeit_malen.py <arbeit> schneidet aus jedem in "auswahl" genannten Puppenbild denselben
    Ausschnitt (Hülle aller Puppenbilder + "rand"), vergrößert ihn auf "hoehe" Pixel und lässt
    ihn neu malen: Bild-zu-Bild mit "staerke" (Entrauschen) und Canny-ControlNet ("cn", InstantX
    ControlNet Union in models/controlnet). Pose, Umriss und Werkzeug bleiben, Arme, Hände und
    Kleidung malt das Modell. Prompt: "stil" mit {figur} = figuren.<figur>.beschreibung und
    {arbeit} = arbeiten.<arbeit>.malen.text; "negativ" je Arbeit oder aus "malen".
    Rohbilder: ausgabe/arbeit_gemalt/roh/<figur>_<arbeit>_p<k>_<seed>.png (k = Puppenbild);
    vorhandene werden nicht neu gerechnet (--neu erzwingt es).
 3. arbeit_malen.py <arbeit> --bogen: Prüfbogen je Figur (alle Seeds je Bild) - in jedem Bild
    Arme und Hände zählen, die Wahl als "wahl": {"<figur>": {"<k>": seed}} eintragen (ohne
    Eintrag gilt der erste Seed aus "seeds"). Malt in einem Zeitalter kein Seed beide Hände, nimmt
    "auswahl_je": {"<figur>": [...]} dort ein Nachbarbild doppelt (er hält kurz inne).
 4. arbeit_malen.py <arbeit> --fertig: die gewählten Rohbilder mit BiRefNet freistellen, auf die
    Puppen-Leinwand zurücksetzen (gleicher Maßstab, Füße an der Unterkante, Eckpixel wie
    arbeit.py) und als ausgabe/arbeit_gemalt/<figur>_<arbeit><n>_1.png schreiben - Bild n der
    neuen Folge ist auswahl[n-1], Bild 1 bleibt der Treffer. An den Füßen (unterer Anteil "fuss_band"
    der Figur) bleibt nur, was im um "fuss_rand" Pixel erweiterten Umriss der Puppe liegt - sonst
    stand etwa ein dazugemalter Baumstumpf unter dem Fuß. "schnur_aus_roh": true (angeln) holt die
    1-2 px dünne Schnur, die BiRefNet oft weglässt, aus dem Rohbild zurück. Dazu <arbeit>_vorschau.png (Spielgröße,
    dreifach) und die Zielbreite in ausgabe/arbeit_gemalt/leinwand.json für bilder.json
    (Gruppe "arbeit_gemalt"), danach uebernehmen.ps1 -Gruppe arbeit_gemalt.

Neumalen ergänzt keinen Arm, den die Puppe nicht zeigt (Nutzer 2026-12-06 zu einem Bild mit
erhobener Axt: „wo sind hier die Arme“ - der ferne Arm lag in der Puppe hinter dem Kopf). Darum
Puppenbilder wählen, in denen beide Arme zu sehen sind, oder in arbeit.py mit "fern_vorn_bilder"
den fernen Arm vor die Brust legen. Eine Hand ohne Arm dazu (Faust auf der Brust) zählt nicht.

ComfyUI muss laufen, das Ollama-Modell entladen sein - nie beide zugleich auf der Grafikkarte.
Aufruf mit ComfyUIs Python (Pillow, numpy):

    python_embeded/python.exe -I tools/bilder/arbeit_malen.py holz
    python_embeded/python.exe -I tools/bilder/arbeit_malen.py holz --figur dorfbewohner_feudal --bilder 7,8 --seeds 2,3
    python_embeded/python.exe -I tools/bilder/arbeit_malen.py holz --bogen
    python_embeded/python.exe -I tools/bilder/arbeit_malen.py holz --fertig
"""

import argparse
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

# python -I nimmt den Skriptordner nicht in den Suchpfad
sys.path.insert(0, str(Path(__file__).resolve().parent))
import qwen_image as q  # noqa: E402
import schlag  # noqa: E402  - zuschnitt

sys.stdout.reconfigure(encoding="utf-8", errors="replace")

HIER = Path(__file__).resolve().parent
PUPPE = HIER / "ausgabe" / "arbeit"
ZIEL = HIER / "ausgabe" / "arbeit_gemalt"
ROH = ZIEL / "roh"
CONTROLNET = "Qwen-Image-InstantX-ControlNet-Union.safetensors"
GRAS = (110, 150, 80, 255)


def mal_graph(prompt: str, negativ: str, vorlage: str, seed: int, staerke: float, cn: float,
              praefix: str, schritte: int = 30, cfg: float = 3.0) -> dict:
    """Bild-zu-Bild aus der Puppe: VAEEncode der Vorlage, nur teilweise entrauscht ("staerke"), dazu
    Canny-Kanten der Vorlage über das InstantX-ControlNet ("cn") über die ganze Laufzeit."""
    g = q.workflow(prompt, negativ, 0, 0, seed, schritte, cfg, praefix)
    del g["7"]
    g.update({
        "11": {"class_type": "LoadImage", "inputs": {"image": vorlage}},
        "13": {"class_type": "VAEEncode", "inputs": {"pixels": ["11", 0], "vae": ["3", 0]}},
        "20": {"class_type": "ControlNetLoader", "inputs": {"control_net_name": CONTROLNET}},
        "21": {"class_type": "Canny", "inputs": {"image": ["11", 0], "low_threshold": 0.15, "high_threshold": 0.35}},
        "22": {"class_type": "ControlNetApplyAdvanced",
               "inputs": {"positive": ["5", 0], "negative": ["6", 0], "control_net": ["20", 0],
                          "image": ["21", 0], "strength": cn, "start_percent": 0.0,
                          "end_percent": 1.0, "vae": ["3", 0]}},
    })
    g["8"]["inputs"].update({"latent_image": ["13", 0], "denoise": staerke,
                             "positive": ["22", 0], "negative": ["22", 1]})
    return g


def puppe(figur: str, arbeit: str, k: int) -> Path:
    return PUPPE / f"{figur}_{arbeit}{k}_1.png"


def roh(figur: str, arbeit: str, k: int, seed: int) -> Path:
    return ROH / f"{figur}_{arbeit}_p{k}_{seed}.png"


def auswahl(am: dict, figur: str) -> list:
    """Die Puppenbilder der neuen Folge - "auswahl_je" für eine Figur, wo in einem Zeitalter kein Seed
    beide Hände malt (dann steht dort etwa dasselbe Bild zweimal: er hält kurz inne), sonst "auswahl"."""
    return am.get("auswahl_je", {}).get(figur, am["auswahl"])


def ausschnitt(figur: str, arbeit: str, n: int, rand: int) -> tuple:
    """Hülle aller n Puppenbilder (alles mit Deckkraft über 0, also mit den Eckpixeln) plus rand -
    derselbe Ausschnitt für jedes Bild der Folge, damit alle gleich liegen."""
    box = None
    for k in range(1, n + 1):
        b = Image.open(puppe(figur, arbeit, k)).getbbox()
        box = b if box is None else (min(box[0], b[0]), min(box[1], b[1]), max(box[2], b[2]), max(box[3], b[3]))
    return box[0] - rand, box[1] - rand, box[2] + rand, box[3] + rand


def leinwand(figur: str, arbeit: str, n: int) -> tuple:
    """Die Leinwand der Puppe: Hülle aller Pixel mit Deckkraft über 8 (wie uebernehmen.ps1 sie sieht)."""
    x0 = y0 = 10 ** 9
    x1 = y1 = -1
    for k in range(1, n + 1):
        ys, xs = np.nonzero(np.array(Image.open(puppe(figur, arbeit, k)))[:, :, 3] > 8)
        x0, y0, x1, y1 = min(x0, xs.min()), min(y0, ys.min()), max(x1, xs.max() + 1), max(y1, ys.max() + 1)
    return int(x0), int(y0), int(x1), int(y1)


def groesse(box: tuple, hoehe: int) -> tuple:
    """Malgröße: hoehe Pixel hoch, Breite im Seitenverhältnis auf ein Vielfaches von 16."""
    s = hoehe / (box[3] - box[1])
    return int(round((box[2] - box[0]) * s / 16)) * 16, hoehe


def malen(cfg: dict, arbeit: str, figuren: list, bilder: list | None, seeds: list | None, neu: bool) -> None:
    m, acfg = cfg["malen"], cfg["arbeiten"][arbeit]
    am = acfg["malen"]
    n = cfg.get("bilder", 12)
    for figur in figuren:
        box = ausschnitt(figur, arbeit, n, m["rand"])
        breite, hoehe = groesse(box, m["hoehe"])
        prompt = m["stil"].replace("{figur}", cfg["figuren"][figur]["beschreibung"]).replace("{arbeit}", am["text"])
        negativ = am.get("negativ", m["negativ"])
        print(f"{figur}/{arbeit}: Ausschnitt {box}, Malgröße {breite}x{hoehe}")
        for k in bilder or dict.fromkeys(auswahl(am, figur)):
            vorlage = ROH / "vorlagen" / f"{figur}_{arbeit}_p{k}.png"
            vorlage.parent.mkdir(parents=True, exist_ok=True)
            f = Image.open(puppe(figur, arbeit, k)).convert("RGBA").crop(box)
            weiss = Image.new("RGBA", f.size, (255, 255, 255, 255))
            weiss.alpha_composite(f)
            weiss.convert("RGB").resize((breite, hoehe), Image.LANCZOS).save(vorlage)
            name = None
            for seed in seeds or am.get("seeds", m["seeds"]):
                ziel = roh(figur, arbeit, k, seed)
                if ziel.exists() and not neu:
                    continue
                name = name or q.hochladen(vorlage)
                graph = mal_graph(prompt, negativ, name, seed, am.get("staerke", m["staerke"]),
                                  am.get("cn", m["cn"]), f"aoe_ar_{figur}_{arbeit}{k}")
                dauer = q.ausfuehren(graph, ziel)
                print(f"  {ziel.relative_to(HIER)}  ({dauer:.0f} s)")


def bogen(cfg: dict, arbeit: str, figuren: list) -> None:
    """Prüfbogen je Figur: Spalten die ausgewählten Puppenbilder, oben die Puppe, darunter alle
    vorhandenen Seeds - groß genug, um Arme und Hände zu zählen. Die gewählten Seeds sind grün
    umrandet."""
    am = cfg["arbeiten"][arbeit]["malen"]
    h = 720
    for figur in figuren:
        wahl = am.get("wahl", {}).get(figur, {})
        spalten = []
        for k in dict.fromkeys(auswahl(am, figur)):
            alle = sorted(ROH.glob(f"{figur}_{arbeit}_p{k}_*.png"), key=lambda p: int(p.stem.rsplit("_", 1)[1]))
            alle = [p for p in alle if p.stem.rsplit("_", 1)[1].isdigit()]
            spalten.append((k, ROH / "vorlagen" / f"{figur}_{arbeit}_p{k}.png", alle))
        if not any(a for _, _, a in spalten):
            print(f"{figur}/{arbeit}: keine Rohbilder")
            continue
        beispiel = Image.open(next(a[0] for _, _, a in spalten if a))
        w = int(beispiel.width * h / beispiel.height)
        zeilen = 1 + max(len(a) for _, _, a in spalten)
        blatt = Image.new("RGB", (len(spalten) * w, zeilen * (h + 24)), (255, 255, 255))
        d = ImageDraw.Draw(blatt)
        for x, (k, vorlage, alle) in enumerate(spalten):
            gewaehlt = int(wahl.get(str(k), (am.get("seeds") or cfg["malen"]["seeds"])[0]))
            for y, p in enumerate([vorlage] + alle):
                if not p.exists():
                    continue
                blatt.paste(Image.open(p).convert("RGB").resize((w, h), Image.LANCZOS), (x * w, y * (h + 24) + 24))
                titel = f"Puppe {k}" if y == 0 else f"p{k} Seed {p.stem.rsplit('_', 1)[1]}"
                d.text((x * w + 8, y * (h + 24) + 6), titel, fill=(0, 0, 0))
                if y and int(p.stem.rsplit("_", 1)[1]) == gewaehlt:
                    d.rectangle((x * w + 2, y * (h + 24) + 24, x * w + w - 3, y * (h + 24) + 24 + h - 1),
                                outline=(0, 170, 0), width=6)
        aus = ZIEL / f"{figur}_{arbeit}_pruefen.png"
        blatt.save(aus)
        print(f"  {aus.relative_to(HIER)}")


def schnur_dazu(roh_bild: Image.Image, frei: Image.Image, weiss: float = 250.0, schwach: int = 236,
                stark: int = 215, laenge: int = 60) -> Image.Image:
    """Dünne Linien (die Angelschnur), die BiRefNet beim Freistellen verliert, aus dem Rohbild zurückholen:
    zusammenhängende Stücke dunkler als "schwach" mit mindestens einem Pixel dunkler als "stark", mehr als
    2 px neben der Figur, mindestens "laenge" Pixel hoch oder breit (Rauschen im weißen Grund bleibt
    draußen). Deckkraft und Farbe aus der Mischung mit dem weißen Grund."""
    rgb = np.asarray(roh_bild.convert("RGB")).astype(np.float32)
    fa = np.array(frei.convert("RGBA"))
    figur = fa[:, :, 3] > 8
    lum = rgb.mean(axis=2)
    kandidat = (lum < schwach) & (ndimage.distance_transform_edt(~figur) > 2)
    marken, _ = ndimage.label(kandidat, structure=np.ones((3, 3)))
    schnur = np.zeros(kandidat.shape, bool)
    for i, sl in enumerate(ndimage.find_objects(marken), 1):
        if sl is None:
            continue
        teil = marken[sl] == i
        if max(sl[0].stop - sl[0].start, sl[1].stop - sl[1].start) >= laenge and (lum[sl][teil] < stark).any():
            schnur[sl] |= teil
    a = np.clip((weiss - lum) / (weiss - 120), 0, 1)
    a[~schnur] = 0
    farbe = (rgb - (1 - a[..., None]) * weiss) / np.maximum(a[..., None], 1e-3)
    fa[schnur, :3] = farbe[schnur].clip(0, 255).round().astype(np.uint8)
    fa[schnur, 3] = (a[schnur] * 255).round().astype(np.uint8)
    return Image.fromarray(fa)


def fertig(cfg: dict, arbeit: str, figuren: list, neu: bool) -> None:
    m, am = cfg["malen"], cfg["arbeiten"][arbeit]["malen"]
    n = cfg.get("bilder", 12)
    zs = schlag.zuschnitt(cfg["figur"])
    # Freistellen erst, nachdem Qwen-Image den Grafikspeicher geräumt hat: BiRefNet daneben bricht
    # ComfyUI ab (qwen_image.py)
    q.anfrage("/free", {"unload_models": True, "free_memory": True})
    reihen, zielbreite, hoch = [], None, None
    for figur in figuren:
        box = ausschnitt(figur, arbeit, n, m["rand"])
        x0, y0, x1, y1 = leinwand(figur, arbeit, n)
        zb = round(128 * (x1 - x0) / (zs[2] - zs[0]))
        if zielbreite not in (None, zb):
            raise SystemExit(f"{figur}/{arbeit}: Zielbreite {zb} statt {zielbreite} - Leinwand der Puppen "
                             f"nicht gemeinsam (arbeit.py {arbeit} für alle Figuren laufen lassen)")
        zielbreite = zb
        groesse_lw = Image.open(puppe(figur, arbeit, 1)).size
        wahl = am.get("wahl", {}).get(figur, {})
        folge = []
        for nr, k in enumerate(auswahl(am, figur), 1):
            seed = int(wahl.get(str(k), (am.get("seeds") or m["seeds"])[0]))
            quelle = roh(figur, arbeit, k, seed)
            if not quelle.exists():
                raise SystemExit(f"fehlt: {quelle} - erst arbeit_malen.py {arbeit} laufen lassen")
            frei = quelle.with_name(quelle.stem + "_frei.png")
            if neu or not frei.exists():
                q.ausfuehren(q.freistell_graph(q.hochladen(quelle), f"aoe_frei_ar_{figur}_{arbeit}{k}"), frei)
            b = Image.open(frei).convert("RGBA")
            # die Angelschnur ist 1-2 px dünn - BiRefNet ließ sie in der Hälfte der Bilder weg
            if am.get("schnur_aus_roh"):
                b = schnur_dazu(Image.open(quelle), b)
            b = b.resize((box[2] - box[0], box[3] - box[1]), Image.LANCZOS)
            lw = Image.new("RGBA", groesse_lw, (0, 0, 0, 0))
            lw.paste(b, (box[0], box[1]))
            arr = np.array(lw)
            arr[arr[:, :, 3] <= 8] = 0
            # An den Füßen nichts Neues: in den unteren "fuss_band" der Figur bleibt nur, was im um
            # "fuss_rand" Pixel erweiterten Umriss der Puppe liegt - deren Beine sind die des Standbilds.
            # Qwen malte der Feudalzeit sonst einen Baumstumpf unter den hinteren Fuß (2026-12-06)
            p_alpha = np.array(Image.open(puppe(figur, arbeit, k)))[:, :, 3] > 8
            p_alpha[y1:] = False
            nah = ndimage.distance_transform_edt(~p_alpha) <= m.get("fuss_rand", 8)
            band_oben = int(y1 - m.get("fuss_band", 0.22) * (zs[3] - zs[1]))
            weg = np.zeros(nah.shape, bool)
            weg[band_oben:y1] = ~nah[band_oben:y1]
            weg &= arr[:, :, 3] > 8
            if weg.sum() > 500:
                print(f"  {figur} Bild {nr}: {weg.sum()} Pixel an den Füßen außerhalb der Puppe entfernt")
            arr[weg] = 0
            # Steht der Stumpf dort, wo die Puppe ihren Stiefel hat (Feudalzeit: Fuß auf den Stumpf
            # gehoben), hilft der Umriss nicht - "fuesse_aus_puppe" (Figuren je Arbeit) nimmt im Band die
            # Pixel der Puppe, darüber auf "fuss_blende" Zeilen weich überblendet. Die gemalten Beine
            # liegen bis auf 2 px deckungsgleich auf denen der Puppe.
            if figur in am.get("fuesse_aus_puppe", []):
                pa = np.array(Image.open(puppe(figur, arbeit, k)).convert("RGBA")).astype(np.float32)
                ga = arr.astype(np.float32)
                blende = m.get("fuss_blende", 40)
                w = np.clip((np.arange(arr.shape[0]) - (band_oben - blende)) / blende, 0, 1)
                w[y1:] = 0
                w = w[:, None, None]
                a, b = ga[:, :, 3:] / 255, pa[:, :, 3:] / 255
                alpha = (1 - w) * a + w * b
                rgb = ((1 - w) * a * ga[:, :, :3] + w * b * pa[:, :, :3]) / np.maximum(alpha, 1e-6)
                arr = np.dstack([rgb, alpha * 255]).round().clip(0, 255).astype(np.uint8)
                arr[arr[:, :, 3] <= 8] = 0
            # was über die Leinwand der Puppe hinausragt (das Modell malt die Axt etwas größer), fällt
            # weg - die Leinwand bestimmt Maßstab und Lage im Spiel; nur melden, wenn es mehr ist
            sicht = arr[:, :, 3] > 8
            draussen = sicht.copy()
            draussen[y0:y1, x0:x1] = False
            if draussen.sum() > 200:
                ys, xs = np.nonzero(draussen)
                print(f"  {figur} Bild {nr}: {draussen.sum()} Pixel außerhalb der Leinwand abgeschnitten "
                      f"(x {xs.min()}..{xs.max()}, y {ys.min()}..{ys.max()})")
            maske = np.zeros(sicht.shape, bool)
            maske[y0:y1, x0:x1] = True
            arr[~maske] = 0
            for px, py in ((x0, y0), (x1 - 1, y1 - 1)):
                if arr[py, px, 3] <= 8:
                    arr[py, px] = (0, 0, 0, 9)
            ziel = ZIEL / f"{figur}_{arbeit}{nr}_1.png"
            Image.fromarray(arr).save(ziel)
            folge.append(arr[y0:y1, x0:x1])
            print(f"  {ziel.relative_to(HIER)}  (Puppe {k}, Seed {seed})")
        hoch = round(zielbreite * (y1 - y0) / (x1 - x0))
        reihen.append([Image.fromarray(a).resize((zielbreite, hoch), Image.LANCZOS) for a in folge])
    # Vorschau: je Figur eine Reihe in Spielgröße auf Gras, dreifach vergrößert
    spalten = len(reihen[0])
    blatt = Image.new("RGBA", (spalten * zielbreite, len(reihen) * hoch), GRAS)
    for y, r in enumerate(reihen):
        for x, kb in enumerate(r):
            blatt.alpha_composite(kb, (x * zielbreite, y * hoch))
    vorschau = ZIEL / f"{arbeit}_vorschau.png"
    blatt.resize((blatt.width * 3, blatt.height * 3), Image.NEAREST).save(vorschau)
    datei = ZIEL / "leinwand.json"
    alle = json.loads(datei.read_text(encoding="utf-8")) if datei.exists() else {}
    alle[arbeit] = {"zielbreite": int(zielbreite), "bilder": spalten}
    datei.write_bytes((json.dumps(alle, indent=1, ensure_ascii=False) + "\n").encode("utf-8"))
    print(f"{arbeit}: Zielbreite {zielbreite}, Vorschau {vorschau.relative_to(HIER)}")


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("arbeit")
    ap.add_argument("--figur", nargs="*", help="nur diese Figuren (sonst alle aus arbeit.json)")
    ap.add_argument("--bilder", help="nur diese Puppenbilder, etwa 7,8 (sonst die Auswahl)")
    ap.add_argument("--seeds", help="diese Seeds, etwa 2,3 (sonst \"seeds\" aus arbeit.json)")
    ap.add_argument("--neu", action="store_true", help="vorhandene Roh- und Freistellbilder neu rechnen")
    ap.add_argument("--bogen", action="store_true", help="nur den Prüfbogen je Figur zeichnen")
    ap.add_argument("--fertig", action="store_true", help="gewählte Bilder freistellen, auf die Leinwand, Vorschau")
    a = ap.parse_args()
    cfg = json.loads((HIER / "arbeit.json").read_text(encoding="utf-8"))
    figuren = a.figur or list(cfg["figuren"])
    if a.fertig:
        fertig(cfg, a.arbeit, figuren, a.neu)
    elif a.bogen:
        bogen(cfg, a.arbeit, figuren)
    else:
        malen(cfg, a.arbeit, figuren,
              [int(x) for x in a.bilder.split(",")] if a.bilder else None,
              [int(x) for x in a.seeds.split(",")] if a.seeds else None, a.neu)
        bogen(cfg, a.arbeit, figuren)


if __name__ == "__main__":
    main()
