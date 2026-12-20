"""Abnahme fuer Auftrag RF0b: tools/zerlegen --liste findet jeden Teil aus plan.json genau einmal, mit richtigen Zeilen."""
import json
import re
import subprocess
import sys
from pathlib import Path

HIER = Path(__file__).resolve().parent
WURZEL = HIER.parents[3]
fehler = []
for q in json.loads((HIER / "plan.json").read_text(encoding="utf-8"))["quellen"]:
    r = subprocess.run(["dotnet", "run", "--no-build", "--project", "tools/zerlegen", "--", "--liste", q["quelle"]],
                       cwd=WURZEL, capture_output=True, text=True, encoding="utf-8")
    if r.returncode:
        fehler.append(f"{q['quelle']}: Ende {r.returncode} {r.stderr[-300:]}")
        continue
    teile = [z.split("\t") for z in r.stdout.splitlines() if z.count("\t") == 4]
    quelltext = (WURZEL / q["quelle"]).read_text(encoding="utf-8").split("\n")
    for t in (t for d in q["dateien"] for t in d["teile"]):
        innen = t["art"] == "typ" or t["art"] == "lokal"
        n = [x for x in teile if x[4] == t["teil"] and x[2] == ("" if innen else q["klasse"])]
        if len(n) != 1:
            fehler.append(f"{q['quelle']}: {t['teil'][:90]!r} {len(n)}-mal gefunden")
    for ebene in {x[2] for x in teile}:
        L = sorted((int(x[0]), int(x[1]), x[4]) for x in teile if x[2] == ebene)
        fehler += [f"{q['quelle']}: {a[2][:50]!r} und {b[2][:50]!r} ueberlappen" for a, b in zip(L, L[1:]) if b[0] <= a[1]]
        for a, b in zip(L, L[1:]):
            luecke = [z for z in quelltext[a[1]:b[0] - 1] if z.strip()]
            if luecke and ebene:
                fehler.append(f"{q['quelle']}: Zeile {a[1] + 1} gehoert zu keinem Teil: {luecke[0][:70]!r}")
    print(q["quelle"], len(teile), "Teile")
print("\n".join("  - " + f for f in fehler[:25]) or "In Ordnung")
sys.exit(1 if fehler else 0)
