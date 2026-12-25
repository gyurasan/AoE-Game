"""Abnahme ZL1: die Welt klingt nach dem Zoom (Nutzer 2026-12-06: „zoomt man in die karte sollte
die Lautstärke entsprechend lauter werden, zoomt man raus soll sie wieder leiser werden … Zoomt man
ganz raus hört man nur noch 10% der lautstärke“).

Die Rechnung selbst prüft `tools/spielablauf -- zoomklang` (ZoomLoudness). Ob EmitSound den Faktor
anwendet, hört der Spielablauf nicht - ohne Audiogerät spielt das SoundBoard nichts. Hier wird nur
der Aufbau geprüft: ZoomLoudness ist gefüllt, und EmitSound multipliziert die Lautstärke aus
SoundMix genau einmal mit ZoomLoudness(cameraZoom, MinZoom, MaxZoom), bevor es prüft, ob sie
größer 0 ist, und abspielt. Die Angriffswarnung (RaiseUnderAttack) bleibt unberührt.
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from _cs import lies, melde, methode  # noqa: E402

text = lies()
fehler = []

laut = methode(text, "ZoomLoudness")
if laut is None:
    fehler.append("Methode ZoomLoudness fehlt")
elif "NotImplementedException" in laut:
    fehler.append("ZoomLoudness: Rumpf ist noch leer (NotImplementedException)")

AUFRUF = "volume *= ZoomLoudness(cameraZoom, MinZoom, MaxZoom);"
klang = methode(text, "EmitSound")
if klang is None:
    fehler.append("Methode EmitSound fehlt")
else:
    n = klang.count("ZoomLoudness(")
    if n != 1 or AUFRUF not in klang:
        fehler.append(f"EmitSound: „{AUFRUF}“ erwartet genau einmal, ZoomLoudness steht {n}-mal da")
    else:
        i = klang.index(AUFRUF)
        mix = klang.find("SoundMix(")
        schwelle = klang.find("if (volume > 0f)")
        spiel = klang.find("_sounds.Play(")
        if mix < 0 or i < mix:
            fehler.append("EmitSound: ZoomLoudness steht vor SoundMix - die Lautstärke kommt erst aus SoundMix")
        if schwelle < 0 or i > schwelle:
            fehler.append("EmitSound: ZoomLoudness steht nach „if (volume > 0f)“")
        if spiel < 0 or i > spiel:
            fehler.append("EmitSound: ZoomLoudness steht nach _sounds.Play")

warnung = methode(text, "RaiseUnderAttack")
if warnung is not None and "ZoomLoudness" in warnung:
    fehler.append("RaiseUnderAttack nutzt ZoomLoudness - die Angriffswarnung soll voll bleiben")

melde(fehler, "OK: ZoomLoudness gefüllt, EmitSound dämpft die Weltgeräusche nach dem Zoom")
