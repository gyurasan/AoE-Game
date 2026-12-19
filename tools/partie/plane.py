# Ändert die Strategie der laufenden Partie: py tools/partie/plane.py '{"tempo": 5, "dorf": 40}'
# Aus Bash aufrufen - PowerShell verschluckt die Anführungszeichen im JSON.
import json, os, sys

PLAN = os.path.join(os.path.dirname(os.path.abspath(__file__)), "lauf", "plan.json")
with open(PLAN, encoding="utf-8") as f:
    plan = json.load(f)
plan.update(json.loads(sys.argv[1]))
with open(PLAN, "w", encoding="utf-8") as f:
    json.dump(plan, f, indent=1, ensure_ascii=False)
print("ok")
