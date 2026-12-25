"""Abnahme AE3: die ägyptische Kleidung im echten Spiel (Mac).

Startet das gebaute Spiel mit tools/partie/mac/start_mac.sh auf der Ägypten-Karte und auf Europa (Probe-Port
8097, eigener LAUF je Lauf), wartet auf „Spiel läuft:“ und liest das Spielprotokoll in LAUF/spiel/logs:
  - kein „Asset fehlt: Einheiten/aegypten/…“ (der ägyptische Satz lädt still),
  - keine Ausnahme (Zeilen mit „Exception“, „ERROR“ oder „FATAL“),
  - auf Ägypten genau eine Zeile „Ägyptische Kleidung: N Figuren“ mit N = --figuren (0: keine solche Zeile),
  - auf Europa nie eine solche Zeile.
Beendet danach genau die gestarteten Spiele.

    python3 tools/ollama-agent/checks/aeg_kleidung_spiel.py [--figuren N] [--nur-aegypten]
Vorher bauen (das Skript nimmt den neuesten Build aus bin/Debug).
"""
import os
import re
import subprocess
import sys
import tempfile
import time
from pathlib import Path

WURZEL = Path(__file__).resolve().parents[3]
START = WURZEL / "tools/partie/mac/start_mac.sh"
PORT = 8097
fehler = []


def pruefe(bed, text):
    if not bed:
        fehler.append(text)
    return bed


def ps_name(pid):
    return subprocess.run(["ps", "-p", str(pid), "-o", "comm="], capture_output=True, text=True).stdout.strip()


def aufraeumen():
    for z in subprocess.run(["pgrep", "-f", f"api {PORT}"], capture_output=True, text=True).stdout.split():
        if ps_name(z).endswith("AgeOfEvolutions"):
            os.kill(int(z), 15)


def port_frei(sekunden=60):
    """Wartet, bis niemand mehr auf PORT lauscht (das vorige Spiel gibt ihn erst nach dem Beenden frei)."""
    ende = time.time() + sekunden
    while time.time() < ende:
        belegt = subprocess.run(["lsof", "-nP", f"-iTCP:{PORT}", "-sTCP:LISTEN"], capture_output=True, text=True).stdout
        if not belegt.strip():
            return True
        time.sleep(1)
    return False


def lauf(land, figuren):
    if not pruefe(port_frei(), f"{land}: Port {PORT} bleibt belegt"):
        return
    with tempfile.TemporaryDirectory() as tmp:
        e = dict(os.environ, PARTIE_LAUF=tmp)
        proz = subprocess.Popen([str(START), "--port", str(PORT), "--land", land, "--tempo", "2"],
                                stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, env=e)
        zeile, gelesen, ende = "", [], time.time() + 240
        try:
            while time.time() < ende:
                zeile = proz.stdout.readline()
                gelesen.append(zeile)
                if not zeile or zeile.startswith("Spiel läuft:"):
                    break
            if not zeile:
                gelesen.append(proz.communicate(timeout=30)[0] or "")
            if not pruefe(zeile.startswith("Spiel läuft: Prozess "),
                          f"{land}: keine Zeile 'Spiel läuft:' - Ausgabe von start_mac.sh: {''.join(gelesen).strip()!r}"):
                return
            time.sleep(3)
            logs = sorted((Path(tmp) / "spiel" / "logs").glob("spiel-*.log"))
            if not pruefe(logs, f"{land}: kein Spielprotokoll unter {tmp}/spiel/logs"):
                return
            text = "\n".join(p.read_text(encoding="utf-8", errors="replace") for p in logs)
            fehlt = [z for z in text.splitlines() if "Asset fehlt: Einheiten/aegypten" in z]
            pruefe(not fehlt, f"{land}: {len(fehlt)}-mal „Asset fehlt: Einheiten/aegypten…“, etwa {fehlt[:1]}")
            aus = [z for z in text.splitlines() if "Exception" in z or re.search(r":\d\d (ERROR|FATAL)\b", z)]
            pruefe(not aus, f"{land}: Ausnahme im Protokoll: {aus[:2]}")
            kleid = re.findall(r"Ägyptische Kleidung: (\d+) Figuren", text)
            if land == "aegypten" and figuren > 0:
                pruefe(kleid == [str(figuren)], f"aegypten: „Ägyptische Kleidung“ {kleid} statt [{figuren}]")
            else:
                pruefe(not kleid, f"{land}: unerwartet „Ägyptische Kleidung: {kleid}“")
            pid_txt = Path(tmp) / "pid.txt"
            pid = int(pid_txt.read_text().strip()) if pid_txt.exists() else 0
            if pid and ps_name(pid).endswith("AgeOfEvolutions"):
                os.kill(pid, 15)
            try:
                proz.communicate(timeout=60)
            except subprocess.TimeoutExpired:
                pruefe(False, f"{land}: start_mac.sh endet nicht")
        finally:
            if proz.poll() is None:
                proz.kill()
            aufraeumen()


def main():
    figuren = int(sys.argv[sys.argv.index("--figuren") + 1]) if "--figuren" in sys.argv else 0
    laender = ["aegypten"] if "--nur-aegypten" in sys.argv else ["aegypten", "europa"]
    for land in laender:
        lauf(land, figuren)
    if fehler:
        print(f"NICHT ERFÜLLT ({len(fehler)}):")
        for f in fehler:
            print("  - " + f)
        return 1
    print(f"ok: {', '.join(laender)} ohne fehlende ägyptische Bilder und Ausnahmen, Figuren {figuren}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
