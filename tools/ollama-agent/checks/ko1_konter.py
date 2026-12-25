"""Abnahme KO1: Konter-Einheiten ausbilden (F2, Nutzer 2026-12-17: „ja“ zu „F2 als Nächstes“).

Das Verhalten prüft `tools/spielablauf -- konter` (Tasten, Kosten, Dauer, Sperre vor dem Zeitalter,
Bilder, Symbole, Kämpfe, Laden). Hier nur, dass die Aufgabe eine reine Ergänzung der drei Tabellen
in RTSGameplayScreen.cs ist: Products, NameIcons und SoldierSprites bekommen je drei Einträge, sonst
ändert sich in der Datei nichts (gemessen am letzten Commit).
"""

import re
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from _cs import SCREEN, lies, melde  # noqa: E402

fehler = []
text = lies(SCREEN)


def tabelle(name: str) -> str:
    """Text der statischen Tabelle 'name' von ihrem '=' bis zum schließenden '};'."""
    m = re.search(rf"\b{name}\s*=\s*\{{", text)
    if not m:
        fehler.append(f"Tabelle {name} nicht gefunden")
        return ""
    ende = text.find("};", m.end())
    return text[m.end():ende]


products = tabelle("Products")
for gebaeude, einheit, kosten, sekunden, zeit in [
    ("Barracks", "SpearMan", {"Food": 35, "Wood": 25}, "22f", "Feudal"),
    ("ArcheryRange", "Skirmisher", {"Food": 25, "Wood": 35}, "22f", "Feudal"),
    ("Stable", "Cavalry", {"Food": 60, "Gold": 75}, "30f", "Castle"),
]:
    m = re.search(rf"\(\s*BuildingType\.{gebaeude}\s*,\s*Keys\.W\s*,\s*UnitType\.{einheit}\s*,"
                  rf"\s*new\s+Dictionary<Resource,\s*int>\s*\{{([^}}]*)\}}\s*,\s*{sekunden}\s*,\s*Age\.{zeit}\s*\)",
                  products)
    if not m:
        fehler.append(f"Products: kein Eintrag (BuildingType.{gebaeude}, Keys.W, UnitType.{einheit}, ..., {sekunden}, Age.{zeit})")
        continue
    gefunden = dict(re.findall(r"\[Resource\.(\w+)\]\s*=\s*(\d+)", m.group(1)))
    if {k: int(v) for k, v in gefunden.items()} != kosten:
        fehler.append(f"Products {einheit}: Kosten {gefunden}, erwartet {kosten}")

icons = tabelle("NameIcons")
for name, asset in [("Speerkämpfer", "speerkaempfer"), ("Plänkler", "plaenkler"), ("Ritter", "ritter")]:
    if not re.search(rf'\(\s*"{name}"\s*,\s*"Icons/{asset}"\s*\)', icons):
        fehler.append(f'NameIcons: ("{name}", "Icons/{asset}") fehlt')

sprites = tabelle("SoldierSprites")
for einheit, asset, mass in [("SpearMan", "speerkaempfer", r"1(\.0)?f"), ("Skirmisher", "plaenkler", r"1(\.0)?f"),
                             ("Cavalry", "ritter", r"1\.4f")]:
    if not re.search(rf'\(\s*UnitType\.{einheit}\s*,\s*"Einheiten/{asset}"\s*,\s*{mass}\s*\)', sprites):
        fehler.append(f'SoldierSprites: (UnitType.{einheit}, "Einheiten/{asset}", ...) fehlt oder falscher Maßstab')

# Reine Ergänzung: kaum entfernte Zeilen, nicht mehr als die Einträge samt Kommentaren
zahlen = subprocess.run(["git", "diff", "--numstat", "HEAD", "--", str(SCREEN)],
                        capture_output=True, text=True).stdout.split()
if len(zahlen) >= 2:
    neu, weg = int(zahlen[0]), int(zahlen[1])
    if weg > 3 or neu > 30:
        fehler.append(f"RTSGameplayScreen.cs: {neu} Zeilen neu, {weg} entfernt - erwartet nur die Einträge "
                      f"(höchstens 30 neu, 3 entfernt)")
else:
    fehler.append("RTSGameplayScreen.cs unverändert gegenüber HEAD")

melde(fehler, "KO1 ok: Products, NameIcons und SoldierSprites je drei Einträge, sonst nichts geändert")
