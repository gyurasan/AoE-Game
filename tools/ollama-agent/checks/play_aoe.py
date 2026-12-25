"""Abnahme PA1-PA5: die Mac-Helfer des Skills play-aoe in tools/partie/mac.

Aufruf aus dem Wurzelordner: python3 tools/ollama-agent/checks/play_aoe.py spieler|fenster|foto|blick|start
Jeder Teil probiert die Datei wirklich aus (vorderes Fenster, Probeordner, belegter Port) und räumt danach auf.
"""
import datetime
import importlib.util
import json
import os
import shutil
import socket
import subprocess
import sys
import tempfile
import types
from pathlib import Path

WURZEL = Path(__file__).resolve().parents[3]
MAC = WURZEL / "tools/partie/mac"
fehler = []


def pruefe(bedingung, text):
    if not bedingung:
        fehler.append(text)
    return bedingung


def lauf(befehl, env=None, timeout=120, **kw):
    e = dict(os.environ)
    e.update(env or {})
    return subprocess.run(befehl, capture_output=True, text=True, timeout=timeout, env=e, **kw)


def vorne():
    """Die Prozessnummer der vorderen Anwendung, unabhängig vom Prüfling."""
    import re
    asn = lauf(["lsappinfo", "front"]).stdout.strip().rstrip(":")
    m = re.search(r'\bpid"?\s*=\s*(\d+)', lauf(["lsappinfo", "info", "-only", "pid", asn]).stdout)
    return int(m.group(1)) if m else 0


def toter_prozess():
    p = subprocess.Popen(["true"])
    p.wait()
    return p.pid


def spieler():
    datei = MAC / "spieler_mac.py"
    if not pruefe(datei.exists(), f"{datei} fehlt"):
        return
    spec = importlib.util.spec_from_file_location("spieler_mac_probe", datei)
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)      # darf main() nicht ausführen
    pruefe(Path(m.PARTIE) == WURZEL / "tools/partie", f"PARTIE ist {m.PARTIE}")
    pid = m.vorne_pid()
    pruefe(isinstance(pid, int) and pid > 0 and pid == vorne(), f"vorne_pid() = {pid!r}, erwartet {vorne()}")
    alt = m.subprocess.run
    m.subprocess.run = lambda *a, **k: (_ for _ in ()).throw(OSError("probe"))
    try:
        pruefe(m.vorne_pid() == 0, "vorne_pid() gibt bei einem Fehler nicht 0 zurück")
    except Exception as e:
        pruefe(False, f"vorne_pid() wirft bei einem Fehler: {e!r}")
    m.subprocess.run = alt
    ers = m.windows_ersatz()
    p = ers.c_ulong()
    pruefe(ers.byref(p) is p, "byref gibt sein Argument nicht unverändert zurück")
    pruefe(ers.windll.user32.GetForegroundWindow() == 0, "GetForegroundWindow() ist nicht 0")
    ers.windll.user32.GetWindowThreadProcessId(0, ers.byref(p))
    pruefe(p.value == vorne(), f"GetWindowThreadProcessId setzt {p.value}, erwartet {vorne()}")
    aufrufe = []
    m.runpy.run_path = lambda pfad, run_name=None: aufrufe.append((pfad, run_name))
    m.main()
    pruefe(aufrufe == [(str(WURZEL / "tools/partie/lauf.py"), "__main__")], f"run_path-Aufrufe: {aufrufe}")
    sp = sys.modules.get("spieler")
    pruefe(sp is not None and Path(sp.__file__).resolve() == WURZEL / "tools/partie/spieler.py",
           "main() hat nicht tools/partie/spieler.py importiert")
    if sp is not None:
        pruefe(isinstance(sp.ctypes, types.SimpleNamespace) and hasattr(sp.ctypes, "windll"),
               "spieler.ctypes ist nicht der Ersatz")


def fenster(tmp):
    datei = MAC / "fenster.swift"
    if not pruefe(datei.exists(), f"{datei} fehlt"):
        return
    exe = Path(tmp) / "fenster"
    r = lauf(["swiftc", "-O", str(datei), "-o", str(exe)], timeout=300)
    if not pruefe(r.returncode == 0, "swiftc scheitert:\n" + r.stderr[-1500:]):
        return
    r = lauf([str(exe), str(vorne())])
    teile = r.stdout.split()
    ok = r.returncode == 0 and len(teile) == 5 and all(t.lstrip("-").isdigit() for t in teile)
    if pruefe(ok, f"vorderes Fenster: Exit {r.returncode}, Ausgabe {r.stdout!r}"):
        pruefe(int(teile[3]) > 50 and int(teile[4]) > 50, f"Fenster zu klein: {r.stdout!r}")
    for args, was in (([str(toter_prozess())], "beendeter Prozess"), ([], "ohne Argument"), (["abc"], "keine Zahl")):
        r = lauf([str(exe)] + args)
        pruefe(r.returncode == 1 and r.stdout.strip() == "keins", f"{was}: Exit {r.returncode}, Ausgabe {r.stdout!r}")


def gesperrt():
    """Ist der Bildschirm gesperrt? Dann lässt sich kein Fenster fotografieren."""
    return '"CGSSessionScreenIsLocked"=Yes' in lauf(["ioreg", "-n", "Root", "-d1"]).stdout


def foto(tmp):
    datei = MAC / "foto.sh"
    if not pruefe(not gesperrt(), "Der Bildschirm ist gesperrt - Fotos gehen erst nach dem Entsperren"):
        return
    if not pruefe(datei.exists() and os.access(datei, os.X_OK), f"{datei} fehlt oder ist nicht ausführbar"):
        return
    env = {"PARTIE_LAUF": tmp, "PARTIE_PID": str(vorne())}
    r = lauf([str(datei), "probe"], env, timeout=300)
    zeilen = r.stdout.strip().splitlines()
    ziel = Path(tmp).resolve() / "fotos/probe_k.png"
    if pruefe(r.returncode == 0 and len(zeilen) == 1 and Path(zeilen[0]).is_absolute() and Path(zeilen[0]).resolve() == ziel, f"Exit {r.returncode}, Ausgabe {r.stdout!r} {r.stderr[-500:]!r}"):
        breite = lauf(["sips", "-g", "pixelWidth", str(ziel)]).stdout.split()[-1]
        pruefe(breite.isdigit() and 100 < int(breite) <= 1600, f"verkleinertes Foto {breite} px breit")
        pruefe((Path(tmp) / "fotos/probe.png").exists(), "das große Foto fehlt")
        pruefe((Path(tmp) / "fenster").exists(), "der Fensterhelfer wurde nicht nach LAUF übersetzt")
    r = lauf([str(datei), "probe2"], {"PARTIE_LAUF": tmp, "PARTIE_PID": str(toter_prozess())})
    pruefe(r.returncode == 1 and r.stdout.strip() == "", f"beendeter Prozess: Exit {r.returncode}, {r.stdout!r}")
    r = lauf([str(datei)], env)
    pruefe(r.returncode == 2, f"ohne Namen: Exit {r.returncode}")
    os.remove(ziel) if ziel.exists() else None


def blick(tmp):
    datei = MAC / "blick.sh"
    if not pruefe(datei.exists() and os.access(datei, os.X_OK), f"{datei} fehlt oder ist nicht ausführbar"):
        return
    t = Path(tmp)
    (t / "spiel/logs").mkdir(parents=True)
    (t / "verlauf.log").write_text("".join(f"[  {i}.0] Zeile {i}\n" for i in range(1, 13)), encoding="utf-8")
    (t / "auffaellig.log").write_text("[  1.0 min] Dorfbewohner untätig\n[  2.5 min] Dorfbewohner untätig\n"
                                      "[  3.0 min] abgelehnt: Haus\n", encoding="utf-8")
    heute = datetime.date.today().isoformat()
    (t / f"spiel/logs/spiel-{heute}.log").write_text(
        "2026-12-22 07:27:56 WARN  [Thread 1] Asset fehlt: Gebaeude/x\n"
        "2026-12-22 07:28:10 WARN  [Thread 1] Asset fehlt: Gebaeude/x\n"
        "2026-12-22 07:28:29 INFO  [Thread 1] Spielmusik: Sounds/Angriff läuft (36 s)\n", encoding="utf-8")
    (t / "pid.txt").write_text(str(toter_prozess()), encoding="utf-8")
    r = lauf([str(datei), "0", "probe"], {"PARTIE_LAUF": tmp})
    o = r.stdout
    pruefe(r.returncode == 0, f"Exit {r.returncode}: {r.stderr[-500:]}")
    pruefe("--- verlauf.log (+12)" in o, "Kopfzeile verlauf.log (+12) fehlt")
    pruefe("Zeile 12" in o and "Zeile 5" in o and "Zeile 4\n" not in o, "verlauf.log: nicht die letzten 8 Zeilen")
    pruefe("--- auffaellig.log (+3)" in o, "Kopfzeile auffaellig.log (+3) fehlt")
    pruefe(any(z.split()[:2] == ["2", "Dorfbewohner"] for z in o.splitlines()), "auffaellig.log nicht zusammengefasst")
    pruefe(f"--- spiel/logs/spiel-{heute}.log (+3)" in o, "Kopfzeile des Spielprotokolls fehlt")
    pruefe(any(z.split()[:2] == ["2", "WARN"] for z in o.splitlines()), "Spielprotokoll nicht zusammengefasst")
    pruefe("Spielmusik" not in o, "Spielmusik-Zeilen nicht weggelassen")
    pruefe("Spiel läuft nicht mehr" in o, "Hinweis 'Spiel läuft nicht mehr' fehlt")
    r = lauf([str(datei), "0", "probe"], {"PARTIE_LAUF": tmp})
    pruefe("---" not in r.stdout, f"zweiter Blick zeigt alte Zeilen: {r.stdout[:300]!r}")
    with open(t / "verlauf.log", "a", encoding="utf-8") as f:
        f.write("[ 13.0] neu\n")
    r = lauf([str(datei), "0", "probe"], {"PARTIE_LAUF": tmp})
    pruefe("--- verlauf.log (+1)" in r.stdout and "neu" in r.stdout, f"neue Zeile nicht gezeigt: {r.stdout[:300]!r}")
    r = lauf([str(datei)], {"PARTIE_LAUF": tmp})
    pruefe(r.returncode == 2, f"ohne Argumente: Exit {r.returncode}")


def start(tmp):
    datei = MAC / "start_mac.sh"
    if not pruefe(datei.exists() and os.access(datei, os.X_OK), f"{datei} fehlt oder ist nicht ausführbar"):
        return
    r = lauf(["bash", "-n", str(datei)])
    if not pruefe(r.returncode == 0, "Syntaxfehler: " + r.stderr):
        return
    t = Path(tmp)
    (t / "verlauf.log").write_text("alte Partie\n", encoding="utf-8")
    vorher = set(lauf(["pgrep", "-f", "AgeOfEvolutions --rts"]).stdout.split())
    r = lauf([str(datei), "--nur-vorbereiten", "--tempo", "3", "--port", "8093", "--land", "aegypten"],
             {"PARTIE_LAUF": tmp}, timeout=600)
    pruefe(r.returncode == 0, f"--nur-vorbereiten: Exit {r.returncode}: {r.stderr[-800:]}")
    pruefe(not (t / "verlauf.log").exists(), "die alte verlauf.log liegt noch in LAUF")
    alt = list(t.glob("alt-*/verlauf.log"))
    pruefe(len(alt) == 1 and alt[0].read_text(encoding="utf-8") == "alte Partie\n", "alte Partie nicht nach alt-…/ verschoben")
    try:
        plan = json.loads((t / "plan.json").read_text(encoding="utf-8"))
        vorlage = json.loads((WURZEL / "tools/partie/plan-vorlage.json").read_text(encoding="utf-8"))
        pruefe(plan.get("tempo") == 3, f"plan.json tempo = {plan.get('tempo')!r}")
        pruefe({k: v for k, v in plan.items() if k != "tempo"} == {k: v for k, v in vorlage.items() if k != "tempo"},
               "plan.json weicht außer im Tempo von der Vorlage ab")
    except (OSError, ValueError) as e:
        pruefe(False, f"plan.json: {e}")
    pruefe((t / "port.txt").exists() and (t / "port.txt").read_text().strip() == "8093", "port.txt ist nicht 8093")
    exe = t / "spiel/AgeOfEvolutions"
    pruefe(exe.exists() and os.access(exe, os.X_OK), "spiel/AgeOfEvolutions fehlt")
    pruefe((t / "spiel/Content").is_dir(), "spiel/Content fehlt")
    pruefe(not (t / "spiel/logs").exists(), "spiel/logs wurde mitkopiert")
    pruefe((t / "spielstaende").is_dir(), "spielstaende fehlt")
    pruefe(not (t / "pid.txt").exists(), "--nur-vorbereiten hat ein Spiel gestartet (pid.txt)")
    nachher = set(lauf(["pgrep", "-f", "AgeOfEvolutions --rts"]).stdout.split())
    pruefe(nachher <= vorher, "--nur-vorbereiten hat ein Spiel gestartet")
    s = socket.socket()
    s.bind(("127.0.0.1", 0))
    s.listen(1)
    port = s.getsockname()[1]
    r = lauf([str(datei), "--nur-vorbereiten", "--port", str(port)], {"PARTIE_LAUF": tmp})
    s.close()
    pruefe(r.returncode == 1 and "belegt" in r.stderr, f"belegter Port: Exit {r.returncode}, {r.stderr[-300:]!r}")
    r = lauf([str(datei), "--gibtsnicht"], {"PARTIE_LAUF": tmp})
    pruefe(r.returncode == 2, f"unbekannter Schalter: Exit {r.returncode}")


def starten(tmp):
    """Startet das Spiel wirklich (Probe-Port 8095, eigener LAUF), prüft pid.txt und die Schnittstelle und
    beendet genau dieses Spiel wieder."""
    import time
    import urllib.request
    datei = MAC / "start_mac.sh"
    if not pruefe(datei.exists(), f"{datei} fehlt"):
        return
    port = 8095
    e = dict(os.environ, PARTIE_LAUF=tmp)
    proz = subprocess.Popen([str(datei), "--port", str(port), "--land", "aegypten", "--tempo", "2"],
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, env=e)
    zeile, ende = "", time.time() + 240
    try:
        while time.time() < ende:
            zeile = proz.stdout.readline()
            if not zeile or zeile.startswith("Spiel läuft:"):
                break
        pruefe(zeile.startswith("Spiel läuft: Prozess "), f"keine Zeile 'Spiel läuft:' (zuletzt {zeile!r})")
        pid_txt = Path(tmp) / "pid.txt"
        pid = int(pid_txt.read_text().strip()) if pid_txt.exists() else 0
        name = lauf(["ps", "-p", str(pid), "-o", "comm="]).stdout.strip()
        pruefe(name.endswith("AgeOfEvolutions"), f"pid.txt ({pid}) ist nicht das Spiel, sondern {name!r}")
        pruefe(f"Prozess {pid}," in zeile, f"die Zeile nennt nicht den Prozess aus pid.txt: {zeile!r}")
        try:
            with urllib.request.urlopen(f"http://127.0.0.1:{port}/state?owner=0", timeout=5) as r:
                pruefe(json.loads(r.read()).get("running") is True, "die Schnittstelle meldet running nicht")
        except OSError as fehler_api:
            pruefe(False, f"die Schnittstelle antwortet nicht: {fehler_api}")
        if name.endswith("AgeOfEvolutions"):
            os.kill(pid, 15)
        try:
            rest = proz.communicate(timeout=60)[0]
            pruefe("Spiel beendet" in rest, f"nach dem Ende fehlt 'Spiel beendet': {rest[-200:]!r}")
        except subprocess.TimeoutExpired:
            pruefe(False, "start_mac.sh endet nicht, nachdem das Spiel beendet ist")
    finally:
        if proz.poll() is None:
            proz.kill()
        for z in lauf(["pgrep", "-f", f"api {port}"]).stdout.split():
            if lauf(["ps", "-p", z, "-o", "comm="]).stdout.strip().endswith("AgeOfEvolutions"):
                os.kill(int(z), 15)


if __name__ == "__main__":
    teil = sys.argv[1] if len(sys.argv) > 1 else ""
    if teil not in ("spieler", "fenster", "foto", "blick", "start", "starten"):
        sys.exit("Aufruf: play_aoe.py spieler|fenster|foto|blick|start|starten")
    tmp = tempfile.mkdtemp(prefix="play_aoe_")
    try:
        globals()[teil](tmp) if teil != "spieler" else spieler()
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    if fehler:
        print(f"play_aoe {teil}: {len(fehler)} Fehler")
        for f in fehler:
            print("  " + f)
        sys.exit(1)
    print(f"play_aoe {teil}: alles stimmt")
