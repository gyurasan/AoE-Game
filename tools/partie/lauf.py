# Führt spieler.py aus, bis die Partie entschieden ist, und lädt es neu, wenn sich die Datei
# ändert - Aufträge und Zeiten bleiben dabei erhalten. Start: py tools/partie/lauf.py
import importlib, os, sys, time, traceback, urllib.error

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import spieler

DATEI = spieler.__file__
stand, sp, fehler = os.path.getmtime(DATEI), spieler.Spieler(), 0
while True:
    if os.path.getmtime(DATEI) != stand:
        stand = os.path.getmtime(DATEI)
        try:
            importlib.reload(spieler)
            sp.__class__ = spieler.Spieler
            print("spieler.py neu geladen", flush=True)
        except Exception:
            print(traceback.format_exc(), flush=True)
    try:
        if not sp.runde():
            print(f"Partie entschieden: {'verloren, mehrere Gegner übrig' if sp.s['winner'] is None else 'Sieger ' + str(sp.s['winner'])} nach {sp.zeit() / 60:.1f} Spielminuten", flush=True)
            break
        fehler = 0
    except (urllib.error.URLError, ConnectionError, TimeoutError) as e:
        fehler += 1
        if fehler > 10:
            print(f"Spiel antwortet nicht mehr: {e}", flush=True)
            break
        time.sleep(2)
    except Exception:
        spieler.log("spieler-fehler.log", traceback.format_exc())
        time.sleep(1)
    time.sleep(0.12)   # kurz, sonst reagiert der Spieler bei Tempo 5 zu selten
