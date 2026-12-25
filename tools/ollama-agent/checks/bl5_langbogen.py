"""Bugliste 2026-12-20, Punkt 5: der Skript-Spieler (tools/partie/spieler.py) kennt den Langbogenschützen
(Kosten 35 Holz, 40 Gold, aus der Burg) und bildet Triboks in der Burg aus, nicht in der Werkstatt."""

import ast
import sys
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8", errors="replace")
pfad = Path("tools/partie/spieler.py")
text = pfad.read_text(encoding="utf-8")
ast.parse(text)   # Syntax

fehler = []
baum = ast.parse(text)
kosten = gebaeude = None
for knoten in ast.walk(baum):
    if isinstance(knoten, ast.Subscript) and isinstance(knoten.value, ast.Dict):
        schluessel = [k.value for k in knoten.value.keys if isinstance(k, ast.Constant)]
        if "Militia" in schluessel and "Catapult" in schluessel:
            werte = ast.literal_eval(knoten.value)
            if isinstance(werte.get("Militia"), dict):
                kosten = werte
            else:
                gebaeude = werte
if kosten is None or gebaeude is None:
    fehler.append("Kosten- oder Gebäudetabelle der Ausbildung nicht gefunden")
else:
    if kosten.get("Longbowman") != {"wood": 35, "gold": 40}:
        fehler.append(f"Kosten Longbowman {kosten.get('Longbowman')}, erwartet {{'wood': 35, 'gold': 40}}")
    if gebaeude.get("Longbowman") != "castle":
        fehler.append(f"Gebäude Longbowman {gebaeude.get('Longbowman')}, erwartet castle")
    if gebaeude.get("Trebuchet") != "castle":
        fehler.append(f"Gebäude Trebuchet {gebaeude.get('Trebuchet')}, erwartet castle (im Spiel aus der Burg)")
    if set(kosten) != set(gebaeude):
        fehler.append(f"Kosten- und Gebäudetabelle haben nicht dieselben Einheiten: {sorted(set(kosten) ^ set(gebaeude))}")
    for alt in ("Militia", "Archer", "Ram", "Catapult", "Monk"):
        if alt not in kosten:
            fehler.append(f"{alt} fehlt jetzt in der Kostentabelle")

if fehler:
    print("NICHT ERFUELLT:\n  - " + "\n  - ".join(fehler))
    sys.exit(1)
print("ok: Langbogenschütze und Tribok im Skript-Spieler")
