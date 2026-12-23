"""Vorlagen der Geh- und Schlagbilder für die ägyptische Kleidung (Nutzer 2026-12-22: „die gebäude sind zwar
egyptisch aber die Soldaten und dorfbewohner sehen nicht so aus“).

Jedes Folgenbild einzeln umzukleiden flackert: Ärmel und Schurz wechseln von Bild zu Bild (Probe 2026-12-22).
Die europäischen Folgenbilder sind aber aus dem Standbild gebaut (gang.py, schlag.py): beim Gehen bleibt der
Rumpf Pixel für Pixel, nur um das Auf und Ab verschoben, beim Schlagen bleiben die Beine. Darum kommt alles,
was im Folgenbild dem verschobenen europäischen Standbild gleicht, vom fertig gemalten ägyptischen Standbild;
nur der Rest (Beine, Waffenarm) liegt unter der Maske und wird mit qwen_image.py ("cn") neu gemalt - darunter
das europäische Folgenbild, damit Haltung und Umriss bleiben. Maßstab wie beim Standbild.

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
from PIL import Image, ImageFilter

HIER = Path(__file__).resolve().parent
CONTENT = HIER.parents[1] / "AgeOfEvolutions" / "AgeOfEvolutions.Core" / "Content"
RAND = 48         # Luft um das Bild in der Leinwand (wie jahreszeiten_vorlagen.py)
TOLERANZ = 40     # so weit dürfen R, G, B abweichen und noch als gleich gelten (Verkleinern beim Übernehmen)
SUCHE = 12        # so weit (Content-Pixel) über den Rand hinaus wird der Versatz gesucht
OEFFNEN = 1       # einzelne abweichende Pixel im gleichen Rumpf fallen aus der Maske (Content-Pixel)
DEHNEN = 2        # danach wächst die Maske so weit (Content-Pixel)
WEICH = 3         # Weichzeichnen der Maske (Leinwandpunkte)


def quadrat(feld: np.ndarray, r: int, dehnen: bool) -> np.ndarray:
    """VERTRAG: für ein bool-Feld das Maximum (dehnen) oder Minimum (sonst) über das Quadrat (2r+1) x (2r+1) um
    jeden Punkt; Punkte außerhalb des Felds zählen beim Dehnen als False, beim Schrumpfen als True.
    r = 0: eine unveränderte Kopie. Rückgabe: neues bool-Feld derselben Form."""
    raise NotImplementedError("quadrat")


def versatz(stand: np.ndarray, bild: np.ndarray) -> tuple:
    """stand, bild: RGBA-Felder (Form (Höhe, Breite, 4), int) aus Content.
    VERTRAG: der Versatz (ox, oy), um den das Standbild im Folgenbild liegt (Standpixel (sx, sy) fällt auf
    Bildpixel (sx + ox, sy + oy)). Geprüft werden alle oy in range(-SUCHE, hb - hs + SUCHE + 1) und alle
    ox in range(-SUCHE, wb - ws + SUCHE + 1) (ws, hs, wb, hb: Breite und Höhe von stand und bild). Gezählt wird
    je Versatz, wie viele deckende Standbild-Pixel (Alpha > 128) auf ein deckendes Bild-Pixel fallen, dessen
    R, G und B je höchstens TOLERANZ von ihnen abweichen. Der Versatz mit der größten Zahl gewinnt, bei
    Gleichstand der zuerst gefundene (oy außen, ox innen, beide aufsteigend). Rückgabe (ox, oy) als int."""
    raise NotImplementedError("versatz")


def geaendert(stand: np.ndarray, bild: np.ndarray, ox: int, oy: int) -> np.ndarray:
    """VERTRAG: bool-Feld in der Größe des Folgenbilds (Höhe, Breite): True, wo neu gemalt werden muss.
    Das Standbild liegt um (ox, oy) verschoben darüber (wo es nicht hinreicht, gilt es als durchsichtig).
    Ein Pixel ist gleich, wenn beide durchsichtig sind (Alpha <= 128) oder beide deckend und R, G, B je
    höchstens TOLERANZ abweichen; alle anderen sind geändert. Danach öffnen: quadrat(.., OEFFNEN, False),
    dann quadrat(.., OEFFNEN, True); danach quadrat(.., DEHNEN, True)."""
    raise NotImplementedError("geaendert")


def leinwand(breite: int, hoehe: int, f: float) -> tuple:
    """VERTRAG: Leinwand und Rahmen eines Content-Bilds breite x hoehe im Maßstab f: w = round(breite * f),
    h = round(hoehe * f); lw = w + 2 * RAND und lh = h + 2 * RAND, je auf das nächste Vielfache von 16
    aufgerundet; x = (lw - w) // 2, y = lh - RAND - h (die Füße stehen wie in jahreszeiten_vorlagen.py
    RAND über der Unterkante). Rückgabe ([lw, lh], [x, y, w, h]) - zwei Listen aus int."""
    raise NotImplementedError("leinwand")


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
    - maske: schwarze L-Leinwand groesse, darauf neu als L-Bild (255 wo True, sonst 0) mit NEAREST auf (w, h)
      gebracht bei (x, y);
    - wo maske 0 ist und aeg liegt, bekommt die Vorlage das Pixel von aeg: eine L-Maske „erhalten“ der Größe
      von aeg = 255 minus der Ausschnitt der maske bei (ax, ay) (außerhalb der Leinwand 0), dann
      vorlage.paste(aeg, (ax, ay), erhalten);
    - speichern nach ordner: <name>_vorlage.png (RGB), <name>_figurmaske.png (maske mit
      ImageFilter.GaussianBlur(WEICH), L); mit pruefen dazu <name>_pruefen.png: die Vorlage, darüber die maske
      halbdurchsichtig rot (RGB);
    - Rückgabe (groesse, rahmen, Anteil der Maske: Mittel der maske (vor dem Weichzeichnen) / 255 als float)."""
    raise NotImplementedError("vorlage_und_maske")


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
    raise NotImplementedError("main")


if __name__ == "__main__":
    main()
