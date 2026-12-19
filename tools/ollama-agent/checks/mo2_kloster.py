"""Abnahme MO2: Mönche heilen im Spiel (F16, Nutzer 2026-12-17: „haben alle gebäude bis auf
Weltwunder auch einen Sinn. Zum Beispiel kloster haben mönche die Heilen“).

Das Verhalten prüft `tools/spielablauf -- kloster` (Ausbildung, von selbst und auf Klick heilen,
folgen, nichts Falsches heilen, Laufbefehl, Laden). Hier nur der Aufbau, als Eigenschaften und
nicht als Schreibweisen: HandleHeal und AutoHeal in RTSGameplayScreen.Kloster.cs sind gefüllt und
stützen sich auf die getesteten Regeln aus AoE.Core (HealRules), statt sie nachzubauen; der
Spielbildschirm ruft AutoHeal in UpdateUnits (seit 2026-12-19 über UpdateMonks, zusammen mit
Bekehren und Reliquien) und HandleHeal im Zustand Healing auf.
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from _cs import SCREEN, lies, melde, methode  # noqa: E402

KLOSTER = SCREEN.parent / "RTSGameplayScreen.Kloster.cs"
fehler = []

kloster = lies(KLOSTER)
for name, teile in {
    # wer geheilt werden darf und wann: nur über HealRules; außer Reichweite nachlaufen
    "HandleHeal": ["HealRules.CanHeal(", "HealRules.InRange(", "HealRules.Tick(", "StopHealing(",
                   "HealStandPoint(", "PathToStand(", "MaxHealth"],
    # im Takt suchen, in der Suchweite, über den einen Heilbefehl
    "AutoHeal": ["_healSearchTimer", "HEAL_SEARCH_INTERVAL", "HealRules.SEARCH_TILES",
                 "HealRules.CanHeal(", "HealUnit("],
}.items():
    rumpf = methode(kloster, name)
    if rumpf is None:
        fehler.append(f"RTSGameplayScreen.Kloster.cs: Methode {name} fehlt")
        continue
    if "NotImplementedException" in rumpf:
        fehler.append(f"{name}: Rumpf ist noch leer (NotImplementedException)")
        continue
    for teil in teile:
        if teil not in rumpf:
            fehler.append(f"{name}: „{teil}“ fehlt")

# Kein eigener Nachbau der Regeln: keine Typlisten der Geräte und Schiffe im Spielbildschirm
for name in ("HandleHeal", "AutoHeal"):
    rumpf = methode(kloster, name) or ""
    for typ in ("UnitType.Ram", "UnitType.TransportShip", "IsShip", "IsSiegeType("):
        if typ in rumpf:
            fehler.append(f"{name}: „{typ}“ - wer heilbar ist, entscheidet HealRules.CanHeal")

screen = lies()
einheiten = methode(screen, "UpdateUnits") or ""
moenche = methode(kloster, "UpdateMonks") or ""
if "AutoHeal(dt)" not in einheiten and ("UpdateMonks(dt)" not in einheiten or "AutoHeal(dt)" not in moenche):
    fehler.append("UpdateUnits ruft AutoHeal(dt) nicht auf, auch nicht über UpdateMonks(dt)")
if "case UnitState.Healing:" not in einheiten or "HandleHeal(unit, dt)" not in einheiten:
    fehler.append("UpdateUnits: der Zustand Healing ruft HandleHeal(unit, dt) nicht auf")

melde(fehler, "OK: HandleHeal und AutoHeal gefüllt, auf HealRules gestützt und eingebunden")
