"""Vorlagen und Masken für die Winterbilder der Jahreszeiten (JZ8): kahle Laubbäume, kahler Beerenbusch.

Ein kahler Baum muss genau auf dem Sommerbaum liegen - gleicher Stamm, gleicher Fuß, gleicher
Maßstab -, sonst springt er beim Wechsel der Jahreszeit. Darum malt Qwen-Image ihn nicht neu,
sondern bessert nur die Krone des Sommerbilds aus: Dieses Skript setzt das Bild aus Content/
vergrößert auf Weiß in die Leinwand der Gruppe (Vorlage) und zeichnet die Maske der Krone
(Laub, gedehnt und geschlossen, Ränder weich; der Stamm unten bleibt). Den Rahmen, in dem das
Sommerbild in der Vorlage liegt, schreibt es als "ausschnitt" in die Einträge von bilder.json -
uebernehmen.py schneidet das Ergebnis darauf zurück und verkleinert es auf die Breite des
Sommerbilds: Pixel für Pixel deckungsgleich.

Winterkleidung der Figuren (Nutzer 2026-12-13: „soldaten und dorfbewohner müssen sich natürlich
den witterungen entsprechend kleiden“) geht genauso: Einträge mit "maske_art": "figur" bekommen
statt der Laubmaske den Umriss der Figur, etwas gedehnt (Mütze und Umhang dürfen ein wenig über
den Sommerumriss hinaus) - Haltung und Fuß bleiben, die Bilder einer Folge bleiben deckungsgleich.

Ohne weitere Angabe füllt das Bild die Leinwand. "hoehe": n im Eintrag macht es n Leinwandpunkte
hoch: so bleibt Luft über dem Kopf, etwa für einen zum Wurf erhobenen Arm (Gruppe schuetzen).

    ~/Apps/ComfyUI/venv/bin/python tools/bilder/jahreszeiten_vorlagen.py [gruppe ...] [--pruefen]

Ohne Gruppe jz_baeume und jz_beeren. Schreibt nach tools/bilder/ausgabe/<gruppe>/<name>_vorlage.png
und <name>_kronenmaske.png bzw. <name>_figurmaske.png; --pruefen legt daneben je Eintrag ein Bild
mit der Maske rot über der Vorlage ab.
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

sys.stdout.reconfigure(encoding="utf-8", errors="replace")

HIER = Path(__file__).resolve().parent
CONTENT = HIER.parents[1] / "AgeOfEvolutions" / "AgeOfEvolutions.Core" / "Content"
RAND = 48            # Luft um das Bild in der Leinwand
DEHNEN = 26          # so weit wächst die Laubmaske, bevor sie geschlossen wird
SCHLIESSEN = 18      # danach so weit zurück: Lücken zwischen Blattbüscheln bleiben in der Maske
WEICH = 5            # Ränder der Maske laufen über so viele Pixel aus
WURZELN = 0.15       # unterer Anteil eines Baums, der nie zur Krone gehört
FIGUR_DEHNEN = 18    # so weit darf die Winterkleidung über den Sommerumriss hinaus (Leinwandpunkte)


def quadrat_filter(feld: np.ndarray, r: int, dehnen: bool) -> np.ndarray:
    aus = feld.copy()
    for achse in (1, 0):
        pad = [(0, 0), (0, 0)]
        pad[achse] = (r, r)
        p = np.pad(aus, pad, constant_values=not dehnen)
        fenster = np.lib.stride_tricks.sliding_window_view(p, 2 * r + 1, axis=achse)
        aus = fenster.any(axis=-1) if dehnen else fenster.all(axis=-1)
    return aus


def loecher_fuellen(feld: np.ndarray) -> np.ndarray:
    """Was von außen nicht erreichbar ist, gehört dazu (Löcher in der Krone)."""
    h, w = feld.shape
    aussen = np.zeros_like(feld)
    aussen[0, :] = ~feld[0, :]
    aussen[-1, :] = ~feld[-1, :]
    aussen[:, 0] = ~feld[:, 0]
    aussen[:, -1] = ~feld[:, -1]
    while True:
        neu = aussen.copy()
        neu[1:, :] |= aussen[:-1, :]
        neu[:-1, :] |= aussen[1:, :]
        neu[:, 1:] |= aussen[:, :-1]
        neu[:, :-1] |= aussen[:, 1:]
        neu &= ~feld
        if (neu == aussen).all():
            return ~aussen
        aussen = neu


def vorlage_und_maske(quelle: Path, leinwand, ordner: Path, name: str, pruefen: bool, art: str = "krone",
                      hoehe: int | None = None):
    """Setzt das Content-Bild auf die Leinwand und zeichnet die Maske (Laub oder ganze Figur);
    mit hoehe wird es so viele Leinwandpunkte hoch, sonst so groß, wie es passt.
    Rückgabe: der Rahmen und der Anteil der Maske an der Leinwand."""
    b = Image.open(quelle).convert("RGBA")
    lw, lh = leinwand
    f = hoehe / b.height if hoehe else min((lw - 2 * RAND) / b.width, (lh - 2 * RAND) / b.height)
    w, h = round(b.width * f), round(b.height * f)
    x, y = (lw - w) // 2, lh - RAND - h
    gross = b.resize((w, h), Image.Resampling.LANCZOS)
    vorlage = Image.new("RGBA", (lw, lh), (255, 255, 255, 255))
    vorlage.alpha_composite(gross, (x, y))
    vorlage.convert("RGB").save(ordner / f"{name}_vorlage.png")

    a = np.asarray(gross, dtype=np.float64)
    r, g, bl, al = a[:, :, 0], a[:, :, 1], a[:, :, 2], a[:, :, 3]
    if art == "figur":
        feld = np.zeros((lh, lw), bool)
        feld[y:y + h, x:x + w] = al > 32
        figur = quadrat_filter(quadrat_filter(feld, FIGUR_DEHNEN + 8, True), 8, False)
        figur = loecher_fuellen(figur)
        rahmen = np.zeros_like(figur)
        rahmen[y:y + h, x:x + w] = True
        figur &= rahmen
        maske = Image.fromarray((figur * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(3))
        maske.save(ordner / f"{name}_figurmaske.png")
        if pruefen:
            rot = Image.new("RGBA", (lw, lh), (230, 40, 40, 0))
            rot.putalpha(maske.point(lambda v: v * 110 // 255))
            bild = vorlage.copy()
            bild.alpha_composite(rot)
            bild.convert("RGB").save(ordner / f"{name}_pruefen.png")
        return [x, y, w, h], float(figur.mean())
    # Laub: Grün überwiegt (auch im Schatten); Rinde ist braun oder grau, Beeren rot
    laub = (al > 96) & (g >= r * 1.02) & (g >= bl * 1.05)
    if name.startswith("beerenbusch"):
        laub |= (al > 96) & (r > g * 1.3)   # die Beeren gehen mit
    feld = np.zeros((lh, lw), bool)
    feld[y:y + h, x:x + w] = laub
    krone = quadrat_filter(quadrat_filter(feld, DEHNEN, True), SCHLIESSEN, False)
    krone = loecher_fuellen(krone)
    # nur im Rahmen des Sommerbilds: was darüber hinausragte, schnitte uebernehmen.py ab
    rahmen = np.zeros_like(krone)
    rahmen[y:y + h, x:x + w] = True
    # die Wurzeln bleiben: Grasbüschel am Stammfuß sind grün, gehören aber nicht zur Krone
    # (ausgenommen der Beerenbusch, der bis zum Boden belaubt ist)
    if not name.startswith("beerenbusch"):
        rahmen[y + round(h * (1 - WURZELN)):, :] = False
    krone &= rahmen
    maske = Image.fromarray((krone * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(WEICH))
    maske.save(ordner / f"{name}_kronenmaske.png")
    if pruefen:
        rot = Image.new("RGBA", (lw, lh), (230, 40, 40, 0))
        rot.putalpha(maske.point(lambda v: v * 110 // 255))
        bild = vorlage.copy()
        bild.alpha_composite(rot)
        bild.convert("RGB").save(ordner / f"{name}_pruefen.png")
    return [x, y, w, h], float(krone.mean())


def main() -> None:
    pruefen = "--pruefen" in sys.argv
    gruppen = [a for a in sys.argv[1:] if not a.startswith("--")] or ["jz_baeume", "jz_beeren"]
    katalog_pfad = HIER / "bilder.json"
    katalog = json.loads(katalog_pfad.read_text(encoding="utf-8"))
    geaendert = False
    for gname in gruppen:
        gruppe = katalog.get(gname)
        if not gruppe:
            continue
        ordner = HIER / "ausgabe" / gname
        ordner.mkdir(parents=True, exist_ok=True)
        for e in gruppe["bilder"]:
            if "sommer" not in e:
                continue
            leinwand = e.get("groesse", gruppe["groesse"])
            rahmen, anteil = vorlage_und_maske(CONTENT / e["sommer"], leinwand, ordner, e["name"], pruefen,
                                               e.get("maske_art", "krone"), e.get("hoehe"))
            print(f"{gname}/{e['name']:<22} Rahmen {rahmen}, Maske {anteil:.0%} der Leinwand")
            if e.get("ausschnitt") != rahmen:
                e["ausschnitt"] = rahmen
                geaendert = True
    if geaendert:
        # indent 1 und Zeilenende: so ist bilder.json geschrieben, der Rest bleibt Byte für Byte
        # erst daneben schreiben, dann ersetzen: qwen_image.py liest die Datei womöglich gerade
        neu = katalog_pfad.with_suffix(".json.neu")
        neu.write_text(json.dumps(katalog, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        neu.replace(katalog_pfad)
        print("Rahmen in bilder.json eingetragen")


if __name__ == "__main__":
    main()
