"""Traegt die Auftraege aus auftraege_werkzeug.md in tools/ollama-agent/tasks.json ein; vorhandene RF0* werden ersetzt."""
import json
import re
from pathlib import Path

HIER = Path(__file__).resolve().parent
GERUEST = [f"tools/zerlegen/{n}.cs" for n in ("Plan", "Quelltext", "Zerleger", "Putzer", "Program")]
SCHLUSS = ("Alle nötigen Dateien stehen unten im vorgeladenen Kontext, es sind Gerüste mit NotImplementedException. Rufe read_file "
           "und list_dir NICHT auf, sie helfen nicht und kosten Züge. Dein erster Schritt ist write_file mit der fertigen Datei, "
           "der letzte finish.")
KURZ = "Rufe read_file und list_dir NICHT auf. Beginne gleich mit replace_in_file."
datei = HIER.parents[1] / "tasks.json"
daten = json.loads(datei.read_text(encoding="utf-8"))
daten["tasks"] = [t for t in daten["tasks"] if not t["id"].startswith("RF0")]
for block in re.split(r"(?m)^## (?=RF)", (HIER / "auftraege_werkzeug.md").read_text(encoding="utf-8"))[1:]:
    kopf, schreibt, prueft, text = block.split("\n", 3)
    ident, titel = kopf.split(" ", 1)
    daten["tasks"].append({
        "id": ident, "title": titel, "auto": False, "max_turns": 8, "think": "low", "context_files": [] if "replace_in_file" in text else GERUEST,
        "allow_write": schreibt.removeprefix("schreibt: ").split(),
        "verify": prueft.removeprefix("prüft: ").split(" | "), "prompt": text.strip() + "\n\n" + (KURZ if "replace_in_file" in text else SCHLUSS)})
    print(ident, "eingetragen")
datei.write_text(json.dumps(daten, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
