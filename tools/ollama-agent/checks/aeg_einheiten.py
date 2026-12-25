"""Abnahme für tools/bilder/aegypten_einheiten_rezepte.py (AE1): die Probe der ägyptischen Einheiten.

Läuft das Skript auf einer Kopie von bilder.json und prüft:
  - Ausgabe „eingetragen: 11 Probebilder in aeg_einheiten_probe“, Rückgabe 0
  - alle anderen Gruppen unverändert, in derselben Reihenfolge; die neue Gruppe am Ende
  - Gruppenfelder und Schlüsselreihenfolge, die 11 Einträge (Name, Seed, Quelle, Stärke, Maske, Vorlage,
    Leinwand), jede Quelle liegt in Content, jeder Prompt endet mit dem Satz zur gleichen Haltung
  - die Daten (Prompts, PROBE usw.) gleichen dem Gerüst in vorbereitet/aeg_einheiten
  - ein zweiter Lauf ändert nichts; die Datei ist json.dumps(..., indent=1) + Zeilenende
Das echte bilder.json bleibt unberührt.

    python3 tools/ollama-agent/checks/aeg_einheiten.py
"""
import json
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

WURZEL = Path(__file__).resolve().parents[3]
SKRIPT = WURZEL / "tools" / "bilder" / "aegypten_einheiten_rezepte.py"
GERUEST = WURZEL / "tools" / "ollama-agent" / "vorbereitet" / "aeg_einheiten" / "geruest_rezepte.py"
DATEN = ["GRUPPE", "HINWEIS", "STIL", "NEGATIV", "GLEICH", "ARBEIT", "DORF", "KLEIDUNG", "STAND", "HOLZ", "MILIZ",
         "MOENCH", "PROBE"]
BILDER = WURZEL / "tools" / "bilder" / "bilder.json"
CONTENT = WURZEL / "AgeOfEvolutions" / "AgeOfEvolutions.Core" / "Content"
GRUPPE = "aeg_einheiten_probe"
GLEICH = " Exactly the same pose, same size and same position as before."

# name, seed, sommer, staerke, Leinwand der Arbeitsbilder ja/nein, Wörter, die im Prompt stehen müssen
ERWARTET = [
    ("aeg_dorfbewohner_s62", 23001, "Einheiten/dorfbewohner_blau.png", 0.62, False, ["white linen kilt", "empty fist"]),
    ("aeg_dorfbewohner_s75", 23001, "Einheiten/dorfbewohner_blau.png", 0.75, False, ["white linen kilt"]),
    ("aeg_dorfbewohner_s85", 23001, "Einheiten/dorfbewohner_blau.png", 0.85, False, ["white linen kilt"]),
    ("aeg_feudal_dorfbewohner", 23002, "Einheiten/feudal/dorfbewohner_blau.png", 0.75, False, ["striped linen headcloth"]),
    ("aeg_ritter_dorfbewohner", 23003, "Einheiten/ritter/dorfbewohner_blau.png", 0.75, False, ["bright blue linen tunic"]),
    ("aeg_imperial_dorfbewohner", 23004, "Einheiten/imperial/dorfbewohner_blau.png", 0.75, False, ["golden arm rings"]),
    ("aeg_dorfbewohner_holz1", 23005, "Einheiten/dorfbewohner_holz1_blau.png", 0.75, True, ["woodcutter's axe"]),
    ("aeg_dorfbewohner_holz2", 23005, "Einheiten/dorfbewohner_holz2_blau.png", 0.75, True, ["woodcutter's axe"]),
    ("aeg_miliz_s62", 23006, "Einheiten/miliz_blau.png", 0.62, False, ["foot soldier", "bronze sword"]),
    ("aeg_miliz_s75", 23006, "Einheiten/miliz_blau.png", 0.75, False, ["foot soldier"]),
    ("aeg_moench", 23007, "Einheiten/moench_blau.png", 0.75, False, ["temple priest", "wooden staff"]),
]

fehler = []


def pruefe(bed, text):
    if not bed:
        fehler.append(text)


def lauf(datei: Path) -> subprocess.CompletedProcess:
    return subprocess.run([sys.executable, str(SKRIPT), str(datei)], capture_output=True, text=True,
                          encoding="utf-8", timeout=60)


def main() -> int:
    if not SKRIPT.exists():
        print(f"FEHLT: {SKRIPT}")
        return 1
    # die Daten des Gerüsts bleiben Zeichen für Zeichen
    import importlib.util
    def modul(pfad, name):
        spec = importlib.util.spec_from_file_location(name, pfad)
        m = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(m)
        return m
    neu, vorgabe = modul(SKRIPT, "aeg_neu"), modul(GERUEST, "aeg_vorgabe")
    for n in DATEN:
        pruefe(getattr(neu, n, None) == getattr(vorgabe, n), f"Wert {n} weicht vom Gerüst ab")
    original = BILDER.read_bytes()
    with tempfile.TemporaryDirectory() as tmp:
        kopie = Path(tmp) / "bilder.json"
        shutil.copyfile(BILDER, kopie)
        r = lauf(kopie)
        pruefe(r.returncode == 0, f"Rückgabe {r.returncode}, stderr: {r.stderr.strip()[-600:]}")
        pruefe(r.stdout.strip() == f"eingetragen: 11 Probebilder in {GRUPPE}", f"Ausgabe: {r.stdout.strip()!r}")
        if r.returncode != 0:
            return bericht()
        text = kopie.read_text(encoding="utf-8")
        daten = json.loads(text)
        pruefe(json.dumps(daten, ensure_ascii=False, indent=1) + "\n" == text,
               "Datei nicht im Format json.dumps(..., ensure_ascii=False, indent=1) + Zeilenende")
        alt = json.loads(original.decode("utf-8"))
        alte_gruppen = [k for k in alt if k != GRUPPE]
        neue_gruppen = [k for k in daten if k != GRUPPE]
        pruefe(neue_gruppen == alte_gruppen, "Reihenfolge oder Menge der übrigen Gruppen geändert")
        for k in alte_gruppen:
            if k in daten and daten[k] != alt[k]:
                fehler.append(f"Gruppe {k} verändert")
        if GRUPPE not in alt:
            pruefe(list(daten)[-1] == GRUPPE, "neue Gruppe steht nicht am Ende")
        g = daten.get(GRUPPE)
        if not isinstance(g, dict):
            fehler.append(f"Gruppe {GRUPPE} fehlt")
            return bericht()
        pruefe(list(g) == ["_hinweis", "groesse", "schritte", "cfg", "freistellen", "stil", "negativ", "bilder"],
               f"Gruppenschlüssel {list(g)}")
        pruefe(g.get("groesse") == [832, 1216] and g.get("schritte") == 50 and g.get("cfg") == 3.0
               and g.get("freistellen") is True, "groesse/schritte/cfg/freistellen falsch")
        pruefe("ancient Egypt" in g.get("stil", ""), "stil ohne ancient Egypt")
        pruefe("trousers" in g.get("negativ", "") and "red clothing" in g.get("negativ", ""), "negativ unvollständig")
        bilder = g.get("bilder", [])
        pruefe(len(bilder) == len(ERWARTET), f"{len(bilder)} statt {len(ERWARTET)} Einträge")
        for e, (name, seed, sommer, staerke, arbeit, woerter) in zip(bilder, ERWARTET):
            schl = ["name", "seed", "sommer", "maske_art", "vorlage", "maske", "staerke", "prompt"] + (
                ["groesse"] if arbeit else [])
            pruefe(list(e) == schl, f"{name}: Schlüssel {list(e)}")
            pruefe(e.get("name") == name, f"Name {e.get('name')} statt {name}")
            pruefe(e.get("seed") == seed, f"{name}: Seed {e.get('seed')}")
            pruefe(e.get("sommer") == sommer, f"{name}: Quelle {e.get('sommer')}")
            pruefe((CONTENT / sommer).exists(), f"{name}: Quelle fehlt in Content: {sommer}")
            pruefe(e.get("maske_art") == "figur", f"{name}: maske_art")
            pruefe(e.get("vorlage") == f"{name}_vorlage.png", f"{name}: vorlage {e.get('vorlage')}")
            pruefe(e.get("maske") == {"datei": f"{name}_figurmaske.png"}, f"{name}: maske {e.get('maske')}")
            pruefe(e.get("staerke") == staerke, f"{name}: staerke {e.get('staerke')}")
            p = e.get("prompt", "")
            pruefe(p.endswith(GLEICH) and not p.endswith(GLEICH + GLEICH), f"{name}: Prompt endet nicht genau einmal mit dem Haltungssatz")
            for w in woerter:
                pruefe(w in p, f"{name}: Prompt ohne „{w}“")
            pruefe("{" not in p and "}" not in p, f"{name}: Platzhalter im Prompt")
            if arbeit:
                pruefe(e.get("groesse") == [1104, 1216], f"{name}: groesse {e.get('groesse')}")
        # zweiter Lauf: nichts ändert sich
        vorher = kopie.read_bytes()
        r2 = lauf(kopie)
        pruefe(r2.returncode == 0 and kopie.read_bytes() == vorher, "zweiter Lauf ändert die Datei")
    pruefe(BILDER.read_bytes() == original, "das echte bilder.json wurde verändert")
    return bericht()


def bericht() -> int:
    if fehler:
        print(f"NICHT ERFÜLLT ({len(fehler)}):")
        for f in fehler[:40]:
            print("  - " + f)
        return 1
    print("ok: aeg_einheiten_probe mit 11 Einträgen, übrige Gruppen unverändert")
    return 0


if __name__ == "__main__":
    sys.exit(main())
