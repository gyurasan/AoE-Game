"""Abnahme AD1/AD2: die Fahnen- und Türzeilen der ägyptischen Gebäudebilder stehen genau so in Laden.cs und
TuerLage.cs (Werte aus vorbereitet/aegypten/daten.py), jede Zeile in der richtigen Tabelle, und jedes Bild
mit Fahnentuch gibt es als _blau und _rot unter Content/ und in der mgcb.
Aufruf aus dem Wurzelordner: python3 tools/ollama-agent/checks/aegypten_daten.py [fahnen|tueren] (ohne: beides)"""
import re
import sys
from pathlib import Path

WURZEL = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(WURZEL / "tools/ollama-agent/vorbereitet/aegypten"))
import daten  # noqa: E402

fehler = []
teil = sys.argv[1] if len(sys.argv) > 1 else "beides"
CONTENT = WURZEL / "AgeOfEvolutions/AgeOfEvolutions.Core/Content"
mgcb = (CONTENT / "AgeOfEvolutions.mgcb").read_text(encoding="utf-8")


def tabelle(text, name):
    """Der Rumpf des Dictionary name = new() { ... };"""
    m = re.search(name + r" = new\(\)\s*\{(.*?)\n    \};", text, re.S)
    return m.group(1) if m else ""


for datei, zeilen in daten.eintraege().items():
    if (teil == "fahnen" and "TuerLage" in datei) or (teil == "tueren" and "Laden" in datei):
        continue
    text = (WURZEL / datei).read_text(encoding="utf-8")
    for z in zeilen:
        n = text.count(z + "\n")
        if n != 1:
            fehler.append(f"{Path(datei).name}: Zeile {n}-mal statt einmal: {z.strip()}")

laden = (WURZEL / daten.CORE / "RTSGameplayScreen.Laden.cs").read_text(encoding="utf-8")
tuer = (WURZEL / daten.CORE / "RTSGameplayScreen.TuerLage.cs").read_text(encoding="utf-8")
fahnen, zentren, anteile = tabelle(laden, "FlagCloth"), tabelle(tuer, "DoorCenters"), tabelle(tuer, "DoorFractions")
for k in (daten.FAHNEN if teil != "tueren" else {}):
    if f'["Gebaeude/aegypten/{k}"]' not in fahnen:
        fehler.append(f"FlagCloth: Gebaeude/aegypten/{k} fehlt in der Tabelle")
    for farbe in ("_blau", "_rot"):
        p = f"Gebaeude/aegypten/{k}{farbe}.png"
        if not (CONTENT / p).exists():
            fehler.append(f"Bild fehlt: {p}")
        if f"#begin {p}\n" not in mgcb:
            fehler.append(f"mgcb: {p} fehlt")
for zeit, werte in (daten.TUEREN.items() if teil != "fahnen" else []):
    for name in werte:
        schluessel = f'["Gebaeude/aegypten/{zeit}/{name}"]'
        ziel, anders = (zentren, anteile) if name in daten.ABGABE else (anteile, zentren)
        if schluessel not in ziel:
            fehler.append(f"Tür: {schluessel} steht nicht in {'DoorCenters' if name in daten.ABGABE else 'DoorFractions'}")
        if schluessel in anders:
            fehler.append(f"Tür: {schluessel} steht zusätzlich in der anderen Tabelle")

if fehler:
    print("FEHLER:\n  " + "\n  ".join(fehler[:40]) + (f"\n  ... und {len(fehler) - 40} weitere" if len(fehler) > 40 else ""))
    sys.exit(1)
print(f"aegypten_daten: {len(daten.FAHNEN)} Fahnentücher und {sum(len(w) for w in daten.TUEREN.values())} Türen stimmen")
