"""Abnahme AE7: tools/bilder/mgcb_eintragen.py (fehlende Bilder eines Content-Ordners in die mgcb).

Auf einer Kopie der echten mgcb und einem Probe-Content-Ordner (PNG in Unterordnern, eins schon eingetragen,
dazu eine Textdatei): der alte Inhalt bleibt Byte für Byte vorn, neue Blöcke kommen sortiert ans Ende, je mit
einer Leerzeile davor und genau im Format der übrigen Texturen; ein zweiter Lauf trägt nichts ein; ohne Ordner
Rückgabe 2; die echte mgcb bleibt unberührt. Dazu eingetragen/fehlende/anhaengen einzeln (auch CRLF).

    python3 tools/ollama-agent/checks/aeg_mgcb.py
"""
import importlib.util
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

WURZEL = Path(__file__).resolve().parents[3]
SKRIPT = WURZEL / "tools/bilder/mgcb_eintragen.py"
MGCB = WURZEL / "AgeOfEvolutions/AgeOfEvolutions.Core/Content/AgeOfEvolutions.mgcb"
fehler = []
VORBILD = """#begin Gebaeude/aegypten/dunkel/haus_blau.png
/importer:TextureImporter
/processor:TextureProcessor
/processorParam:ColorKeyColor=255,0,255,255
/processorParam:ColorKeyEnabled=False
/processorParam:GenerateMipmaps=True
/processorParam:PremultiplyAlpha=True
/processorParam:ResizeToPowerOfTwo=False
/processorParam:MakeSquare=False
/processorParam:TextureFormat=Color
/build:Gebaeude/aegypten/dunkel/haus_blau.png
"""


def pruefe(bed, text):
    if not bed:
        fehler.append(text)
    return bed


def main():
    if not pruefe(SKRIPT.exists(), f"{SKRIPT} fehlt"):
        return
    echt = MGCB.read_bytes()
    pruefe(("\n" + VORBILD).encode() in echt, "das Vorbild steht nicht so in der echten mgcb")
    spec = importlib.util.spec_from_file_location("mgcb_probe", SKRIPT)
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    pruefe(m.BLOCK.format(pfad="Gebaeude/aegypten/dunkel/haus_blau.png") == VORBILD, "BLOCK weicht vom Format der Datei ab")
    pruefe(m.eingetragen("x\n#begin a/b.png\r\n/build:a/b.png\n#begin c.png\n#beginn d\n") == {"a/b.png", "c.png"},
           "eingetragen falsch (auch mit CRLF)")
    pruefe(m.anhaengen("abc\n", []) == "abc\n", "anhaengen ohne Pfade ändert den Text")
    pruefe(m.anhaengen("abc", ["p.png"]) == "abc\n\n" + m.BLOCK.format(pfad="p.png"), "anhaengen ohne Zeilenende am Schluss falsch")
    pruefe(m.anhaengen("abc\n", ["p.png", "q.png"]) == "abc\n\n" + m.BLOCK.format(pfad="p.png") + "\n" + m.BLOCK.format(pfad="q.png"),
           "anhaengen mit zwei Pfaden falsch")
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        content = tmp / "Content"
        for p in ("Einheiten/aegypten/miliz_blau.png", "Einheiten/aegypten/feudal/dorfbewohner_rot.png",
                  "Einheiten/aegypten/feudal/dorfbewohner_blau.png", "Einheiten/aegypten/b_blau.png",
                  "Einheiten/aegypten/notiz.txt", "Einheiten/andere_blau.png"):
            (content / p).parent.mkdir(parents=True, exist_ok=True)
            (content / p).write_bytes(b"png")
        pruefe(m.fehlende(content, "gibtsnicht", set()) == [], "fehlende: Ordner fehlt, nicht leer")
        pruefe(m.fehlende(content, "Einheiten/aegypten", {"Einheiten/aegypten/b_blau.png"}) ==
               ["Einheiten/aegypten/feudal/dorfbewohner_blau.png", "Einheiten/aegypten/feudal/dorfbewohner_rot.png",
                "Einheiten/aegypten/miliz_blau.png"], "fehlende falsch")
        kopie = tmp / "AgeOfEvolutions.mgcb"
        shutil.copy(MGCB, kopie)
        vorher = kopie.read_bytes() + b"\n" + m.BLOCK.format(pfad="Einheiten/aegypten/b_blau.png").encode()
        kopie.write_bytes(vorher)
        aufruf = [sys.executable, str(SKRIPT), "Einheiten/aegypten", "--mgcb", str(kopie), "--content", str(content)]
        lauf = subprocess.run(aufruf, capture_output=True, text=True)
        pruefe(lauf.returncode == 0, f"Rückgabe {lauf.returncode}: {lauf.stderr[-500:]}")
        pruefe(lauf.stdout.strip() == "3 Bilder in AgeOfEvolutions.mgcb eingetragen", f"Ausgabe {lauf.stdout.strip()!r}")
        nachher = kopie.read_bytes()
        neu = "".join("\n" + m.BLOCK.format(pfad=p) for p in ("Einheiten/aegypten/feudal/dorfbewohner_blau.png",
                      "Einheiten/aegypten/feudal/dorfbewohner_rot.png", "Einheiten/aegypten/miliz_blau.png"))
        pruefe(nachher == vorher + neu.encode(), "mgcb: alter Inhalt nicht unverändert oder neue Blöcke falsch")
        lauf2 = subprocess.run(aufruf, capture_output=True, text=True)
        pruefe(lauf2.returncode == 0 and lauf2.stdout.strip() == "0 Bilder in AgeOfEvolutions.mgcb eingetragen"
               and kopie.read_bytes() == nachher, "zweiter Lauf trägt etwas ein")
        lauf3 = subprocess.run([sys.executable, str(SKRIPT), "--mgcb", str(kopie)], capture_output=True, text=True)
        pruefe(lauf3.returncode == 2, f"ohne Ordner Rückgabe {lauf3.returncode} statt 2")
    pruefe(MGCB.read_bytes() == echt, "die echte mgcb wurde verändert")


if __name__ == "__main__":
    main()
    if fehler:
        print(f"NICHT ERFÜLLT ({len(fehler)}):")
        for f in fehler:
            print("  - " + f)
        sys.exit(1)
    print("ok: mgcb_eintragen.py")
