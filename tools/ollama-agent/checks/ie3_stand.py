"""Plan Inselerweiterung, Aufträge IE3a bis IE3c: AgeOfEvolutions.Core/AI/AiOutpost.cs wird in drei Schritten
gefüllt. Aufruf mit a, b oder c: die Methoden dieses und der früheren Schritte sind umgesetzt, die der späteren
stehen noch unberührt im Gerüst, und die festen Teile des Gerüsts sind unverändert."""

import sys
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8", errors="replace")
stufe = sys.argv[1] if len(sys.argv) > 1 else "c"
pfad = Path("AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiOutpost.cs")
if not pfad.exists():
    print(f"FEHLT: {pfad}")
    sys.exit(1)
text = pfad.read_text(encoding="utf-8")
teile = {"a": ["HomeAmount", "HasOutpost", "Excluded", "Candidates"], "b": ["TryStart"], "c": ["Advance", "Fail"]}
fehler = []
for schritt, namen in teile.items():
    for name in namen:
        marke = f'throw new NotImplementedException("IE3{schritt}: {name}");'
        if schritt <= stufe and marke in text:
            fehler.append(f"{name} ist noch nicht umgesetzt (steht noch: {marke})")
        if schritt > stufe and marke not in text:
            fehler.append(f"{name} gehört zu IE3{schritt} und darf jetzt noch nicht geändert werden (es fehlt: {marke})")
for fest in [
    "public bool IsReserved(Unit unit) => Active is { Building: null } e && e.Team.Contains(unit);",
    "public Expedition? Active { get; private set; }",
    "_planTimer = OutpostPlanner.PlanInterval;",
    "public Building? Building;",
    "public float Age;",
    "public AiOutpost(RTSGameplayScreen screen, AiFerry ferry, int owner)",
    "private bool Aboard(Unit u) => _screen.units.Any(s => s.IsShip && s.Passengers.Contains(u));",
]:
    if fest not in text:
        fehler.append(f"Gerüst verändert, es fehlt: {fest}")
import re
# Log ist ein Action<string>? und im Spiel meist null (AiAgent setzt es nur mit eigenem Protokoll): nur über ?.Invoke
for nr, zeile in enumerate(text.splitlines(), 1):
    if re.search(r"(?<![\w.])Log\(", zeile):
        fehler.append(f"Zeile {nr}: Log(...) direkt aufgerufen - im Spiel ist Log meist null, richtig ist Log?.Invoke(...): {zeile.strip()}")
if "NotImplementedException();" in text:
    fehler.append("ein leeres throw new NotImplementedException(); steht in der Datei")
for f in fehler:
    print("FEHLER:", f)
if fehler:
    sys.exit(1)
print(f"AiOutpost.cs: Stand IE3{stufe} in Ordnung")
