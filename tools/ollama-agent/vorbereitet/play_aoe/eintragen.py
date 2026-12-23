"""Trägt die Aufträge PA1-PA5 (Mac-Helfer des Skills play-aoe, tools/partie/mac) in tasks.json ein.
Jeder Auftrag legt eine neue Datei nach einem Gerüst aus diesem Ordner an.
Aufruf: python3 tools/ollama-agent/vorbereitet/play_aoe/eintragen.py [--nur-pruefen]"""
import json
import sys
from pathlib import Path

HIER = Path(__file__).resolve().parent
WURZEL = HIER.parents[3]
PRUEF = "python3 tools/ollama-agent/checks/play_aoe.py "
NEU_DATEI = ("Rufe read_file und list_dir NICHT auf. Beginne gleich mit write_file. Nichts anderes ändern, "
             "danach sofort finish.")

AUFTRAEGE = [
    ("PA1", "Spieler-Hülle für den Mac", "spieler_mac.py", "Python 3 (nur Standardbibliothek)",
     "die Zeilen raise NotImplementedError", "spieler"),
    ("PA2", "Fensternummer des Spielfensters", "fenster.swift", "Swift (Skript für swiftc, macOS)",
     "die Zeile // HIER DER CODE", "fenster"),
    ("PA3", "Foto nur vom Spielfenster", "foto.sh", "POSIX-sh (macOS: /bin/sh, BSD-Werkzeuge)",
     "die Zeile # HIER DER CODE", "foto"),
    ("PA4", "Blick: warten, Foto, neue Protokollzeilen", "blick.sh", "POSIX-sh (macOS: /bin/sh, BSD-Werkzeuge)",
     "die Zeile # HIER DER CODE", "blick"),
    ("PA5", "Partie auf dem Mac starten", "start_mac.sh", "bash 3.2 (macOS, BSD-Werkzeuge, kein GNU)",
     "die Zeile # HIER DER CODE", "start"),
]


def alle():
    neu = []
    for tid, titel, name, sprache, platz, teil in AUFTRAEGE:
        ziel = f"tools/partie/mac/{name}"
        geruest = (HIER / f"geruest_{name}").read_text(encoding="utf-8")
        verify = ([f"chmod +x {ziel}"] if name.endswith(".sh") else []) + [PRUEF + teil]
        neu.append({
            "id": tid, "title": f"play-aoe: {titel} ({ziel})", "auto": False, "max_turns": 6, "think": "low",
            "context_files": [], "allow_write": [ziel], "verify": verify,
            "prompt": f"Aufgabe {tid}: Lege mit write_file die neue Datei {ziel} an ({sprache}). Übernimm das "
                      f"Gerüst unten wörtlich (alle Kommentare, Namen, Signaturen, Importe) und ersetze nur "
                      f"{platz} durch Code nach dem VERTRAG. Private Hilfsfunktionen sind erlaubt. Meldungen und "
                      f"Ausgaben genau mit dem Wortlaut aus dem VERTRAG.\n\nGERÜST:\n{geruest}\n{NEU_DATEI}",
        })
    return neu


if __name__ == "__main__":
    neu = alle()
    if "--nur-pruefen" in sys.argv:
        for t in neu:
            print(t["id"], len(t["prompt"]), "Zeichen", t["verify"])
        sys.exit(0)
    pfad = WURZEL / "tools/ollama-agent/tasks.json"
    daten = json.loads(pfad.read_text(encoding="utf-8"))
    daten["tasks"] = [t for t in daten["tasks"] if not t["id"].startswith("PA")] + neu
    pfad.write_text(json.dumps(daten, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("eingetragen:", ", ".join(t["id"] for t in neu))
