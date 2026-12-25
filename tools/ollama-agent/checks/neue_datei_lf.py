"""Abnahme PA0: write_file legt neue Dateien mit LF an (wie .gitattributes: eol=lf) und behält bei
bestehenden Dateien deren Zeilenenden (CRLF bleibt CRLF, LF bleibt LF).
Aufruf aus dem Wurzelordner: python3 tools/ollama-agent/checks/neue_datei_lf.py"""
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import ollama_agent  # noqa: E402

fehler = []
with tempfile.TemporaryDirectory() as tmp:
    root = Path(tmp)
    (root / "alt_crlf.txt").write_bytes(b"a\r\nb\r\n")
    (root / "alt_lf.txt").write_bytes(b"a\nb\n")
    box = ollama_agent.Sandbox(root, ["*"])
    for name in ("neu.sh", "alt_crlf.txt", "alt_lf.txt"):
        antwort = box.write(name, "#!/bin/sh\necho eins\r\necho zwei\n")
        if not str(antwort).startswith("OK"):
            fehler.append(f"{name}: {antwort}")
    erwartet = {"neu.sh": b"#!/bin/sh\necho eins\necho zwei\n",
                "alt_crlf.txt": b"#!/bin/sh\r\necho eins\r\necho zwei\r\n",
                "alt_lf.txt": b"#!/bin/sh\necho eins\necho zwei\n"}
    for name, soll in erwartet.items():
        ist = (root / name).read_bytes()
        if ist != soll:
            fehler.append(f"{name}: {ist!r} statt {soll!r}")
if fehler:
    print("neue_datei_lf:", len(fehler), "Fehler")
    for f in fehler:
        print("  " + f)
    sys.exit(1)
print("neue_datei_lf: neue Dateien LF, bestehende behalten ihre Zeilenenden")
