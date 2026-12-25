# Zeigt den Stand eines Spielers (ohne Angabe: der Gegner): py tools/partie/gegner.py [0|1]
import collections, sys

import spieler

sys.stdout.reconfigure(encoding="utf-8")
_, s = spieler.frage(f"/state?owner={sys.argv[1] if len(sys.argv) > 1 else 1}")
print(f"[{s['gameSeconds'] / 60:.1f}] {s['age']} -> {s['ageTarget']}  Bev {s['popCount']}/{s['popCap']}  {s['resources']}")
print("Einheiten:", dict(collections.Counter((u["type"], u["state"], u["gathering"]) for u in s["units"])))
for b in s["buildings"]:
    if b["type"] != "house":
        print(f"  {b['type']} ({b['x']},{b['y']}) {'fertig' if b['complete'] else format(b['progress'], '.0%')} LP {b['hp']} bildet aus {b['training']} forscht {b['researching']}")
print("Soldaten:", [(u["type"], u["state"], u["x"], u["y"], u["hp"]) for u in s["units"] if u["kind"] != "villager"])
print("untätig:", [(u["id"], u["x"], u["y"]) for u in s["units"] if u["kind"] == "villager" and u["state"] == "idle"])
print("Techs:", s["techs"], " Reliquien:", s["relicsHeld"])
