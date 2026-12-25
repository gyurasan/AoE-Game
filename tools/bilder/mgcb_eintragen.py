"""Trägt Bilder eines Content-Ordners in Content/AgeOfEvolutions.mgcb ein, die dort noch fehlen - etwa nach
uebernehmen.py („Neue Ziele muss danach noch jemand in Content/AgeOfEvolutions.mgcb eintragen“), zuerst für die
ägyptischen Einheiten (Einheiten/aegypten, 2026-12-22). Jedes fehlende PNG unter Content/<ordner> (mit
Unterordnern) bekommt am Ende der Datei einen Block wie die übrigen Texturen, sortiert nach Pfad; alles, was
schon in der Datei steht, bleibt Byte für Byte.

Aufruf: python3 tools/bilder/mgcb_eintragen.py <ordner unter Content> [--mgcb DATEI] [--content ORDNER]
    etwa: python3 tools/bilder/mgcb_eintragen.py Einheiten/aegypten
"""
import sys
from pathlib import Path

HIER = Path(__file__).resolve().parent
CONTENT = HIER.parents[1] / "AgeOfEvolutions" / "AgeOfEvolutions.Core" / "Content"
BLOCK = ("#begin {pfad}\n/importer:TextureImporter\n/processor:TextureProcessor\n"
         "/processorParam:ColorKeyColor=255,0,255,255\n/processorParam:ColorKeyEnabled=False\n"
         "/processorParam:GenerateMipmaps=True\n/processorParam:PremultiplyAlpha=True\n"
         "/processorParam:ResizeToPowerOfTwo=False\n/processorParam:MakeSquare=False\n"
         "/processorParam:TextureFormat=Color\n/build:{pfad}\n")


def eingetragen(text: str) -> set:
    """VERTRAG: die Menge der Pfade aller Zeilen, die mit "#begin " beginnen - der Rest der Zeile nach "#begin ",
    ohne Zeilenende (auch ohne "\\r")."""
    return {
        zeile[len("#begin "):]
        for zeile in text.splitlines()
        if zeile.startswith("#begin ")
    }


def fehlende(content: Path, ordner: str, vorhanden: set) -> list:
    """VERTRAG: alle Dateien *.png unter content / ordner (rglob), als Pfad relativ zu content mit "/" (as_posix),
    die nicht in vorhanden stehen, sortiert. Gibt es den Ordner nicht: leere Liste."""
    basis = content / ordner
    if not basis.is_dir():
        return []
    return sorted(
        datei.relative_to(content).as_posix()
        for datei in basis.rglob("*.png")
        if datei.is_file()
        and datei.relative_to(content).as_posix() not in vorhanden
    )


def anhaengen(text: str, pfade: list) -> str:
    """VERTRAG: ohne Pfade text unverändert. Sonst: endet text nicht mit "\\n", kommt zuerst "\\n" dazu; dann je Pfad
    (in der gegebenen Reihenfolge) "\\n" + BLOCK.format(pfad=pfad) - eine Leerzeile vor jedem Block wie in der Datei."""
    if not pfade:
        return text
    if not text.endswith("\n"):
        text += "\n"
    for pfad in pfade:
        text += "\n" + BLOCK.format(pfad=pfad)
    return text


def main() -> None:
    """VERTRAG: Argumente: genau ein Ordner (ein Argument ohne "--", das kein Wert eines Schalters ist), dazu wahlweise
    "--mgcb DATEI" (Vorgabe CONTENT / "AgeOfEvolutions.mgcb") und "--content ORDNER" (Vorgabe CONTENT); fehlt der
    Ordner: "Aufruf: mgcb_eintragen.py <ordner unter Content> [--mgcb DATEI] [--content ORDNER]" und sys.exit(2).
    CONTENT erst beim Aufruf lesen. Liest die mgcb mit open(..., encoding="utf-8", newline="") (Zeilenenden bleiben),
    pfade = fehlende(content, ordner, eingetragen(text)); sind es welche, schreibt es anhaengen(text, pfade) ebenso
    zurück (encoding="utf-8", newline=""); druckt f"{len(pfade)} Bilder in {mgcb.name} eingetragen"."""
    mgcb = CONTENT / "AgeOfEvolutions.mgcb"
    content = CONTENT
    ordner = None
    args = sys.argv[1:]
    i = 0
    while i < len(args):
        arg = args[i]
        if arg == "--mgcb":
            i += 1
            mgcb = Path(args[i])
        elif arg == "--content":
            i += 1
            content = Path(args[i])
        elif not arg.startswith("--"):
            ordner = arg
        i += 1
    if ordner is None:
        print("Aufruf: mgcb_eintragen.py <ordner unter Content> [--mgcb DATEI] [--content ORDNER]")
        sys.exit(2)
    with open(mgcb, encoding="utf-8", newline="") as datei:
        text = datei.read()
    pfade = fehlende(content, ordner, eingetragen(text))
    if pfade:
        with open(mgcb, "w", encoding="utf-8", newline="") as datei:
            datei.write(anhaengen(text, pfade))
    print(f"{len(pfade)} Bilder in {mgcb.name} eingetragen")


if __name__ == "__main__":
    main()
