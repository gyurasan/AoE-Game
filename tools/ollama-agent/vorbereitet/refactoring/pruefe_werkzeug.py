"""Abnahme fuer Auftrag RF0: laesst tools/zerlegen den ganzen Plan auf eine frische Kopie des letzten Commits los.

    python3 pruefe_werkzeug.py [--befehl "..."]

Die Kopie liegt im Temp-Ordner und wird am Ende entfernt, der Arbeitsordner bleibt unberuehrt. Ende 0 = in Ordnung.
--befehl ersetzt den Aufruf des Werkzeugs ({plan} und {kopie} werden eingesetzt).
"""
import argparse, shlex, shutil, subprocess, sys, tempfile
from pathlib import Path

HIER = Path(__file__).resolve().parent
WURZEL = HIER.parents[3]
BAUEN = ["AgeOfEvolutions/AgeOfEvolutions.Core", "tools/spielablauf", "tests/AoE.Tests"]


def lauf(befehl, ordner):
    r = subprocess.run(befehl, cwd=ordner, capture_output=True, text=True, encoding="utf-8", errors="replace")
    return r.returncode, r.stdout + r.stderr


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--befehl", default="dotnet run --project tools/zerlegen -- {plan} --wurzel {kopie}")
    a = p.parse_args()
    temp = Path(tempfile.mkdtemp(prefix="zerlegen-"))
    kopie = temp / "kopie"
    try:
        code, text = lauf(["git", "worktree", "add", "--detach", str(kopie), "HEAD"], WURZEL)
        if code:
            print(text)
            return 1
        befehl = [t.replace("{plan}", str(HIER / "plan.json")).replace("{kopie}", str(kopie)) for t in shlex.split(a.befehl)]
        code, text = lauf(befehl, WURZEL)
        print(text[-1500:])
        if code:
            print(f"Werkzeug endet mit {code}")
            return 1
        code, text = lauf([sys.executable, str(HIER / "pruefe_zerlegung.py"), "--wurzel", str(kopie)], WURZEL)
        print(text[-3000:])
        if code:
            return 1
        if (kopie / ".globalconfig").exists():
            print("Das Werkzeug hat .globalconfig liegen lassen")
            return 1
        for projekt in BAUEN:
            code, text = lauf(["dotnet", "build", projekt, "--nologo", "-v", "q"], kopie)
            print(f"Build {projekt}: {'ok' if code == 0 else text[-1500:]}")
            if code:
                return 1
        return 0
    finally:
        lauf(["git", "worktree", "remove", "--force", str(kopie)], WURZEL)
        shutil.rmtree(temp, ignore_errors=True)


if __name__ == "__main__":
    sys.exit(main())
