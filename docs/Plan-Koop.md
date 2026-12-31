# Plan: gemeinsam gegen Computergegner (Teams)

Wunsch vom 2026-12-31: „Kooparatives netzwerk game. Heisst echte Spieler können sich gegen AI gegner zusammen tun“.

## Entschieden (Nutzer 2026-12-31)

- **Team je Platz.** Vorauswahl „Menschen gegen KI“; auch 2 gegen 2, Mensch mit KI-Partner und jeder gegen jeden.
- **Das Team spielt weiter**, wenn einer fällt. Verloren ist erst, wenn alle im Team besiegt sind; gewinnt einer, gewinnt das Team.
- **Gemeinsame Sicht ab Start**, auch auf der Minikarte.
- **Dazu in der ersten Fassung:** Rohstoffe schicken, Partner heilen und reparieren, Textnachrichten im Team.
  Eine Markierung auf der Karte gehört nicht dazu.

## Festlegungen (änderbar)

- `Player.Team`, Vorgabe ist die eigene Nummer: Ohne Teams bleibt alles jeder gegen jeden, auch lokal und in alten Spielständen.
- Freund oder Feind entscheidet nur `GameSimulation.Allied(a, b)`. Befehle, Vorräte und Auswahl bleiben beim Besitzer.
- Teams stehen beim Anpfiff fest und ändern sich im Spiel nicht.
- Wer ausscheidet, sieht weiter nur, was sein Team sieht. Die ganze Karte sieht er erst, wenn das Team verloren hat, sonst
  könnte er sie dem Partner verraten.
- Verbündete Computergegner spielen für sich, greifen den Partner aber nie an. Absprachen kommen später.

## Schritte

1. **KOOP1 Regeln:** Team, Sieg und Niederlage, gemeinsame Sicht.
2. **KOOP2 Kampf:** Soldaten, Türme, Mönche, Wurfgeräte und die KI verschonen Verbündete.
3. **KOOP3 Helfen:** Heilen und Reparieren beim Partner; bezahlt, wer repariert.
   Dazu Rohstoffe schicken: Befehl mit Prüfung auf dem Server, nur an lebende Verbündete.
4. **KOOP4 Protokoll, Server und Client (Fassung 4):** Team in `Slot` und `StartPlayer`, Sieger als Team, Textnachrichten
   nur ans Team mit Längen- und Mengengrenze.
5. **KOOP5 Lobby:** Teams beim Anlegen und im Warteraum.
6. **KOOP6 Spiel:** Freund und Feind auf Minikarte und Mauszeiger, Fenster für Rohstoffe und
   Nachrichten, Endbildschirm. Auf Deutsch und Englisch.
7. **KOOP7 Abnahme:** netz-bot mit Teams, alle Gruppen von `spielablauf`, `ai-pruefung siege`, Partie mit zwei Clients im Fenster.

Protokoll 4 heißt: Server, Spiel und netz-bot müssen zusammen erneuert werden. v0.6.0 spricht Fassung 3 und passt danach
nicht mehr zu einem neuen Server.
