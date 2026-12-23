"""Lässt den Skript-Spieler aus tools/partie auf dem Mac spielen (docs/KI-Partie.md, Skill play-aoe).

spieler.py fragt in leistung() über die Windows-API (ctypes.windll) ab, ob das Spielfenster vorn liegt. Diese
Hülle setzt dafür einen Ersatz ein, der den vorderen Prozess mit lsappinfo bestimmt, und startet dann lauf.py.
spieler.py und lauf.py bleiben unverändert.

Aufruf aus dem Wurzelordner: python3 -u tools/partie/mac/spieler_mac.py
"""
import ctypes
import os
import re
import runpy
import subprocess
import sys
import types

PARTIE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))   # tools/partie


def vorne_pid():
    """VERTRAG: die Prozessnummer der Anwendung, die gerade vorn liegt, als int; 0 bei jedem Fehler, nie werfen.
    1. subprocess.run(["lsappinfo", "front"], capture_output=True, text=True, timeout=2): stdout ist z. B.
       "ASN:0x0-0x4d04d:" - Leerraum und den Doppelpunkt am Ende abschneiden (strip, dann rstrip(":")).
    2. subprocess.run(["lsappinfo", "info", "-only", "pid", asn], capture_output=True, text=True, timeout=2):
       die Nummer steht in stdout als '"pid"=1234' oder 'pid = 1234'; mit
       re.search(r'\\bpid"?\\s*=\\s*(\\d+)', stdout) lesen und int(gruppe 1) zurückgeben."""
    raise NotImplementedError


def windows_ersatz():
    """VERTRAG: ein Ersatz für das Modul ctypes, soweit spieler.leistung() es braucht: types.SimpleNamespace mit
      c_ulong = ctypes.c_ulong
      byref   = eine Funktion, die ihr Argument unverändert zurückgibt
      windll  = types.SimpleNamespace(user32=types.SimpleNamespace(
                    GetForegroundWindow = Funktion ohne Argumente, gibt 0 zurück,
                    GetWindowThreadProcessId = Funktion (h, p), setzt p.value = vorne_pid()))"""
    raise NotImplementedError


def main():
    """VERTRAG: PARTIE an Stelle 0 in sys.path einfügen, `import spieler`, spieler.ctypes = windows_ersatz(),
    dann runpy.run_path(os.path.join(PARTIE, "lauf.py"), run_name="__main__")."""
    raise NotImplementedError


if __name__ == "__main__":
    main()
