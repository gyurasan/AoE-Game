"""Abnahme KL1 (F16, Kloster): die Rümpfe der Mönchs- und Reliquienregeln sind gefüllt.

Das Verhalten prüfen die Tests (MonkRulesTests, RelicRulesTests, ResearchTests). Hier nur, dass kein
Vertragsrumpf mehr NotImplementedException wirft und TechEffects.Apply einen Fall für Heiligkeit hat.

Aufruf: py kl1_regeln.py moench | reliquien
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from _cs import lies, melde, methode  # noqa: E402

teil = sys.argv[1] if len(sys.argv) > 1 else "moench"
fehler = []

if teil == "moench":
    text = lies(Path("src/AoE.Core/Combat/MonkRules.cs"))
    for name in ["CanConvert", "ConversionSeconds", "Step"]:
        rumpf = methode(text, name)
        if rumpf is None:
            fehler.append(f"MonkRules.cs: Methode {name} fehlt")
        elif "NotImplementedException" in rumpf:
            fehler.append(f"MonkRules.cs: {name} wirft noch NotImplementedException")
    forschung = lies(Path("src/AoE.Core/Economy/Research.cs"))
    apply = methode(forschung, "Apply")
    if apply is None or apply.count("case Tech.Sanctity") != 1:
        fehler.append("Research.cs: TechEffects.Apply braucht genau einen Fall 'case Tech.Sanctity'")
else:
    text = lies(Path("src/AoE.Core/Economy/Relics.cs"))
    for name in ["CountFor", "ChoosePlaces"]:
        rumpf = methode(text, name)
        if rumpf is None:
            fehler.append(f"Relics.cs: Methode {name} fehlt")
        elif "NotImplementedException" in rumpf:
            fehler.append(f"Relics.cs: {name} wirft noch NotImplementedException")

melde(fehler, f"KL1 {teil}")
