# AoE-Clone — TODO / Meilensteine

**Stand:** 2026-11-17 · verifiziert durch Build + Testlauf, nicht aus Doku übernommen.

## Wiederaufnahme — hier weitermachen

**Online als Team gegen Computergegner** (2026-12-31, noch nicht committet, der Nutzer testet zuerst) — Nutzer: „Kooparatives netzwerk game. Heisst echte Spieler können sich gegen AI gegner zusammen tun“.
**Jetzt:** Team je Platz (Vorgabe Menschen gegen KI, auch 2 gegen 2, KI-Partner, jeder gegen jeden), gemeinsame Sicht ab Start, das Team spielt weiter, wenn einer ausscheidet, Rohstoffe schicken (`Tab`), Nachrichten ans Team (`Enter`), beim Partner heilen und reparieren. Entscheidungen und Aufbau: `docs/Plan-Koop.md`; Freund oder Feind entscheidet `GameSimulation.Allied`. Protokoll 4: Server, Spiel und netz-bot müssen zusammen erneuert werden, v0.6.0 passt nicht mehr zu einem neuen Server.
**Prüfung:** `dotnet test` 1726/1726 (neu 5 Klassen `Koop…Tests`), netz-bot mit vier Clients im Team gegen vier KIs „Alles erfüllt“ (2,5 KB/s je Spieler), `spielablauf` saat=500 116 von 120, die vier roten zeichengleich mit vorher (`forschung`, `kampfklang`, `reparatur`, `sichtkontakt`; `api` war neben einem Build einmal rot, danach dreimal grün). `ai-pruefung siege`: mit den Standardkarten Sparta gegen Normal 89 % statt 90 %, vor der Änderung genau gleich; 72 weitere Karten 93 %. Lobby, Warteraum, Spiel und Ende gezeichnet angesehen, der Mitspieler war ein Programm.
**Version 0.7.0 vorbereitet** (nur bei Änderungen am Spiel neu bauen): Pakete für macOS, Linux (x64, ARM) und Windows (OpenGL) und Notizen in `release/` (nicht im Repo), Update von 0.6.0 mit dessen eigenem Updater geprüft.
**Offen:** Test des Nutzers, committen und veröffentlichen, danach Server und netz-bot im Swarm auf 0.7.0. Partie mit zwei Menschen an zwei Rechnern. Startplätze werden ohne Rücksicht auf Teams verteilt. Verbündete KIs sprechen sich nicht ab.

**Version 0.6.0 vorbereitet, Holzfäller neben Häusern** (2026-12-28, Branch `feature/netzwerkspiel`) — Nutzer: „was hacken hier die Dorfbewohner?“, „dann sollten wir eine neue Version vorbereiten. v0.6.0“.
**Fehler:** Schräg zum Baum liegt der Arbeitspunkt auf der Ecke von vier Kacheln. Zählte die Ecke zur Kachel eines Hauses, blieben Holzfäller 1,41 Kacheln vom Baum entfernt stehen. Jetzt stehen sie knapp vor der Ecke, 0,78 Kacheln (`GameSimulation.WorkStandPoint`, `HolzfaellerStandTests`, im Spiel angesehen). Online braucht das einen neuen Server.
**Version:** Notizen in `release/RELEASE_NOTES_v0.6.0.md` (nicht im Repo), Pakete für macOS, Linux (x64 und neu ARM für den Raspberry Pi) und Windows (OpenGL). ARM nur in einem Debian-Container mit Software-Grafik gestartet, Bildrate auf einem echten Raspi unbekannt. **Offen:** veröffentlichen, WindowsDX auf dem Windows-Rechner bauen.
**Prüfung:** `dotnet test` 1682/1682, Update von 0.5.0 mit dessen eigenem Updater, `spielablauf` saat=500 116 von 120 Gruppen grün. Rot `forschung`, `kampfklang`, `reparatur`, `sichtkontakt` auf einzelnen Karten, ohne die Korrektur gleich; Ursache nicht untersucht. Mit saat=100, 600, 700 und 800 grün bis auf `kampfklang` bei 100.

**Server im Internet: Eingang mit Anmeldung** (2026-12-27, Branch `feature/netzwerkspiel`, in Arbeit) — Nutzer: „nur die mit eine Key können darauf Konnekten“, „jeder user ein Passwort und Benutzer“, „muss auch mit 100 Spielen klar kommen“.
**Fertig:** Anmeldedienst `AgeOfEvolutions.Gate` (Konten, Einmal-Keys, Scheine, Prüfung für Traefik, gemeinsame Lobby), tägliche Sicherung der Konten, Anmelden mit Google und Microsoft, geführte Anmeldung im Spiel (E-Mail-Adresse, dann Passwort oder Key, Passwort und Anzeigename), „Keys und Konten“ auf der Admin-Seite von `aoegame.lan` (eine Anmeldung), Server im Internet als Vorgabe im Spiel, Status-Seite mit Suche und Filter ab 9 Spielen, Traefik und WireGuard-Tunnel (`deploy/`), VM in Azure (`aoegame.germanywestcentral.cloudapp.azure.com`, etwa 12 € im Monat), Tunnel und Server 2 im Swarm. Aufbau: `docs/Architektur-Netzwerk.md`.
**Offen:** Probe mit dem echten Spiel aus einem fremden Netz (Handy-Hotspot), neue Spielversion für die Mitspieler, KI-Spiele machen Platz, wenn viele Menschen spielen.
**Prüfung:** `dotnet test` 1667/1667; `deploy/test/pruefe.sh` mit 20 Spielern auf zwei Servern, auch nach Neustart beider Tunnelseiten; beide Seiten im Browser angesehen, Status-Seite mit 100 Spielen. Im Einsatz: 20 Testspieler über das Internet, Sperren, Neustart von VM und Tunnel. Swarm und VM: 0.5.0-20261227h.

**Online: Klötze statt Gebäuden, falsche Soldaten bei Gegnern** (2026-12-27, Branch `feature/netzwerkspiel`) — Nutzer: „wieso gibt es sowas mit den Bildern?“, „ja, solange weiter nach Fehler ausschau halten“.
**Ursache:** Der Server verschwieg Mitspielern Zeitalter und Forschungen der anderen. Das Spiel nahm überall die Dunkle Zeit an, und für Burg, Universität und Belagerungswerkstatt gibt es dort kein Bild.
**Jetzt:** Mitspieler bekommen das Zeitalter der anderen und nur die Forschungen, die man Soldaten und Pfeilen ansieht (`RunningGame.AsSeenBy`), nie die über das eigene Volk. Dafür genügt ein neuer Server.
**Dabei gefunden:** Wer nach einem Abbruch zurückkam, hatte entdeckte gegnerische Gebäude im Nebel vergessen (`MirrorWorld.Recall`, braucht die neue Spielversion).
**Prüfung:** `dotnet test` 1631/1631; Vergleich von Server und Client auf drei Ländern, je 20 bis 25 min bis zur Imperialzeit, rund 1,7 Mio. Werte: Aussehen, Namen, Lebenspunkte, Karte und Tiere ohne Abweichung. Seit 2026-12-27 auf dem Swarm als 0.5.0-20261227d.

**Verbindung verloren: anzeigen, vertreten, zurückkommen** (2026-12-27, Branch `feature/netzwerkspiel`) — Nutzer: „ich glaub der remote spieler hat die verbindung verloren.. das wird scheinbar nicht geprüft“, „2min sind etwas viel, nach 1min“.
**Ursache:** Der Server bemerkte die Trennung, sagte sie aber niemandem; das Volk stand still, und das Spiel konnte nicht zurück. Warum die Verbindung abbrach, ist offen (steht nur im Protokoll des anderen Rechners).
**Jetzt:** Hinweis im Spielfenster, nach 1 Minute vertritt eine KI (`RunningGame.ReplaceLost`), `OnlineClient` verbindet sich von selbst neu und bekommt eine frische Welt (`RTSGameplayScreen.CheckReturned`), nach einem Absturz führt der gespeicherte Schlüssel zurück.
**Prüfung:** `dotnet test` 1626/1626 (zweimal; neu zwei Tests in `WarteraumTests`), netz-bot mit Trennen und Wiederkommen „Alles erfüllt“, im Fenster beide Seiten eines Abbruchs angesehen (lokaler Server). **Offen:** `StartplaetzeFuerAlleTests` (Ägypten, Kontinent, acht Spieler, Zufallskarten) war einmal rot und danach nicht mehr; WLAN-Ausfall mit zwei echten Rechnern.

**Online mit mehreren Menschen: Warteraum und gemeinsamer Anpfiff** (2026-12-27, Branch `feature/netzwerkspiel`) — Nutzer: „nachdem der erste das Spiel startet, kann jemand anders erst später einloggen … Solange würden die Anderen ja scon spielen können, was unfair wäre“, „ja, Warteraum und gemeinsamen Anpfiff so umsetzen“.
**Jetzt:** Beim Anlegen kann ein Platz „offen für einen Mitspieler“ sein, andere finden das Spiel unter „Beitreten“ und melden sich bereit. Solange ein Platz offen oder jemand nicht bereit ist, startet nichts. Danach steht die Spielzeit, bis alle geladen haben, dann 3-2-1 (`RunningGame.WaitForAll`); wer nach 60 s fehlt, wird von einer KI (Normal) vertreten, bis er da ist. Nur gegen KIs beginnt es sofort wie bisher. Protokoll 3: Server, Spiel und netz-bot müssen zusammen erneuert werden.
**Prüfung:** `dotnet test` 1624/1624 (neu `WarteraumTests`), netz-bot mit vier Clients „Alles erfüllt“, im Fenster als Gastgeber und als Gast angesehen (lokaler Server, der andere Spieler war ein Programm). Seit 2026-12-27 auf dem Swarm als 0.5.0-20261227c. **Offen:** zwei echte Rechner.

**Normal spielte stundenlang ohne Sieger, gemischte KI-Spiele** (2026-12-27, Branch `feature/netzwerkspiel`) — Nutzer: „ja, untersuche warum KI-Spiel 2 so lange dauert“, „sollten verschiedene AIs auch auf Karten Spielen“.
**Ursache:** Normal griff das Dorfzentrum zuletzt an, mit nur 8 Soldaten; der Gegner baute inzwischen alles wieder auf.
**Jetzt:** Ab der Ritterzeit geht Normal zuerst auf ein bekanntes Dorfzentrum (`FoeMemory.NearestTownCenter`), vorher unverändert. Die KI-Spiele des Swarms mischen die Stufen und haben auf Wunsch eine Höchstdauer (`tools/netz-bot/Demo.cs`).
**Prüfung:** Normal unter sich 18 von 18 entschieden (29 bis 272 min, Ägypten vorher 2 von 6 in 600 min), Sparta schlägt Normal 18 von 18, `ai-pruefung stufen` besteht. Normal gegen Defense bleibt meist ohne Sieger. Auf dem Swarm als 0.5.0-20261227b.

**Zwei Partien auf dem Swarm über das Netzwerk** (2026-12-27) — Nutzer: „auch du solltest in 1 -2 Partien mitspielen damit auch das Netzwerk einberechnet wird“. Skript-Spieler auf dem Mac (Kabel) gegen Normal auf `raspi4`, schnelles Tempo, 0.5.0-20261227b.
**Ergebnis:** beide gewonnen, Europa nach 25,5 min, Wiking mit Flotte nach 23,9. Kein Abbruch; Rückstand meist 80 bis 90 ms, höchstens 173, längster Stillstand 75 ms; Schrittzeit P95 höchstens 7,9 ms (Budget 50). **Nicht geprüft:** WLAN, Internet, zwei Menschen.

**Leere Karte: Sparta-Partien endeten nie** (2026-12-27, Branch `feature/netzwerkspiel`) — Nutzer: „was ist das Problem KI-Spiel 3? Das läuft seit über 9h“, „ja, machen wir das so 1-3“.
**Ursache:** Auf Wiking waren Holz, Gold und Stein aufgebraucht. Beide schickten kleine Trupps, riefen sie bei jeder Gegenlandung zurück, und ohne Holz gab es irgendwann keine Schiffe und keinen Hafen mehr.
**Jetzt** (nur Sparta, ab der Ritterzeit mit Markt; Regeln in `LastStand`, Lage aus `IWorldState.MapSpent`): 40 Soldaten je Angriff (nach 10 min Warten 28), nach einer abgewehrten großen Landung sofort ein Gegenstoß ab 14; wenige Gegner im Dorf rufen die Welle nicht zurück; Gelandete halten den Strand, bis der Rest da ist. Nahrung wird in mehreren Losen verkauft; zuerst Felder für Untätige, dann Hafen und Schiffe, dann Soldaten (Soll 70). Dorfbewohner werden nur noch bis 60 ersetzt, entlassen wird niemand.
**Prüfung** (KI gegen KI, Wiking, bis 300 min, alt → neu): 56 vorher unbenutzte Karten 52 → 56 entschieden; 98 Karten, an denen abgestimmt wurde, 87 → 97. Europa und Ägypten je 14 von 14 wie vorher. `dotnet test` 1614/1614 (neu `LeereKarteTests`). Auf dem Swarm als 0.5.0-20261227a.

**Komplette Partien über das Netzwerk** (2026-12-26, Branch `feature/netzwerkspiel`) — Nutzer: „Partien bitte komplett durchspielen“. Skript-Spieler als Mensch gegen eine KI, alles auf dem Mac (Stand vor den KI- und Bauplatz-Korrekturen).
**Ergebnis:** Wiking schnell gewonnen (23,4 min), Wiking normal gewonnen (45,8), Europa normal gewonnen (76,5), Europa schnell verloren (19,5), Ägypten normal verloren (46,2), Ägypten schnell nach der Höchstdauer von 120 min ohne Sieger.
**Netzwerk:** kein Abbruch, größter Rückstand 143 ms, längster Stillstand 40 ms. **Nicht geprüft:** zwei echte Rechner, WLAN, Internet.
**Swarm nach 73 min** (`raspi4`, 0.5.0-20261226c): Schrittzeit P95 9,5 ms (Ägypten), 19,2 (Wiking), 17,0 (Kontinent), Budget 50; auf Wiking ein einzelner Schritt mit 60 ms.

**Bauplatz online: angezeigt frei, vom Server abgelehnt** (2026-12-26, Branch `feature/netzwerkspiel`) — Nutzer: „1 ja gerne“.
**Ursachen:** Ein Tier im Nebel, das der Spieler nicht sehen kann. Und der Nebelrand: Beide Seiten tasten die Sicht viermal je Sekunde ab, aber nicht im selben Augenblick.
**Jetzt:** Ein unsichtbares Tier verhindert keinen Bau mehr, es weicht aus (`TileMap.ShooAnimals`, auch offline und für die KI). Der Server (`GameSimulation.RemoteOrders`) lässt bei Aufträgen von Menschen eine Kachel Nebelrand durch und verscheucht auch ein Tier, das eben erst auf den Platz lief; der Bildschirm zeigt weiter nur Erkundetes als frei.
**Prüfung:** neu `BauplatzNetzTests`; sechs Netzwerk-Spiele zu 6 min mit Vergleich beider Welten: 93 von 93 Bauaufträgen angenommen, Tiere und Nebel kommen als Grund nicht mehr vor. **Offen:** Läuft gerade eine eigene Einheit über den Platz, können die Seiten für Sekundenbruchteile verschieden urteilen.
**Swarm:** Version 0.5.0-20261226c mit allem bis hier auf `raspi4`.

**Überlegene KI stand still** (2026-12-26, Branch `feature/netzwerkspiel`) — Nutzer: „KI-Spiel 1 scheint auch nicht anzugreifen blau steht nur da“, „Ist ok wenn defens aber nicht wenn normal oder "This is sparta"“, „hier bitte noch anzeigen wenn KI welche variante“.
**Sparta** (`ArmyCommander`): Ein einzelner Gegner hielt eine Welle beliebig lange im Zustand „Kampf“; ab 16 Soldaten und dreifacher Stärke stellen ihn jetzt einige, der Rest zieht weiter (`Overwhelms`). Nachschub zählte zur Startstärke, Gefallene blieben darin („nur noch 23 von 66“) - eine Übermacht zieht deshalb nicht mehr ab. Drei Feinde im Dorf rufen eine Übermacht vor dem Ziel nicht mehr zurück. Dorfzentrum und Burg zählen für sie nicht mehr als Abwehr, vor der sie ausweicht. Hindernisse umgeht der Marsch (`NextAnchor`). Ein Halt zwischen Häusern gilt nicht mehr als andere Insel (falsche „Überfahrt“). Der Rückzug wartet nicht mehr auf den letzten Nachzügler.
**Normal** (`EconomyAi.Raid`): griff nur Sichtbares an und stand nach der ersten verlorenen Welle für immer. Jetzt merkt es sich gesehene Gebäude (`FoeMemory`) und schickt einen Späher, wenn es keins kennt. Soll und Stärke unverändert.
**Messung** (feste Karten, 90 min, je 14 auf Europa und Ägypten, zwei KIs): entschiedene Partien Sparta 14 → 27 von 28, Normal 2 → 8 von 28. Sparta, 100 min: Europa Kontinent mit vier KIs (6 Karten) schieden insgesamt 5 → 15 Völker aus, Wiking 2 → 5 von 6 entschieden.
**Prüfung:** `dotnet test` 1601/1601 (neu `UebermachtTests`), `ai-pruefung` `stufen` (Sparta/Normal/Defense, 4 Karten), `land`, `viele`. Webseite: Stufe neben dem Namen in der Rangliste, im Browser breit und schmal angesehen.

**Lange Schritte auf dem Server** (2026-12-26, Branch `feature/netzwerkspiel`) — nach einer Stunde auf `raspi4` lag Wiking im 95. Perzentil bei 52 ms (Budget 50).
**Ursache:** fast nur das Denken der KI. Wiking: Findet sich kein Bauplatz, suchte sie jede halbe Sekunde den ganzen Umkreis ab. Große Karten: jeder Laufbefehl baute das Wissen des Spielers für die ganze Karte neu auf. Überall: Einheiten- und Gebäudelisten bei jeder Frage neu.
**Jetzt:** `GridSearch` (Wegsuche mit wiederverwendeten Feldern), `TrapCheck` (Bauplatz schneidet etwas ab), `TileMap.KnownGrid` (gilt, bis sich Sicht oder Kacheln ändern; `Tile.Walkable`/`Building` zählen mit), `AiBridge.KeepSnapshots` (Listen gelten bis zum nächsten Befehl der KI). Jeder neue Befehl in `IWorldActions` muss in der Brücke zuerst `Changed()` rufen.
**Messung** (Mac, 95. Perzentil der letzten 10 min): Wiking 1,7–2,1 → 0,5 ms, Europa Kontinent 1,8 → 0,7, Europa World mit acht KIs 4,5 → 1,5. Seltene Ausreißer von 5 bis 14 ms bleiben. Auf dem Pi noch nicht gemessen.
**Prüfung:** fünf Partien mit festem Startwert (25 bis 50 min) enden mit denselben Einheiten, Gebäuden und Vorräten wie vorher. `dotnet test` 1589/1589 (neu `SchnelleSucheTests`), `api`, `apischiffe`, `leistung` grün, alle anderen Spielablauf-Gruppen wie im letzten Commit (rot dort wie hier mit saat=5: `anlegen`, `aussenposten`, `bewegen`, `forschung`, `reparatur`, `update`), `ai-pruefung` `land`, `viele`, `stufen` (je 4 Karten).

**Laufen auf der Stelle, Dachklick, Panzerung je Stufe** (2026-12-26, Branch `feature/netzwerkspiel`) — Nutzer: „der Dorbewohner bewegt sich sehr schnell aber nicht von der Stelle“, „und ich kann gebäude mehr reparieren“ (gemeint: nicht mehr), „weiterentwickelte Soldaten sollten sich dann auch etwas weniger schnell besiegen lassen. Sie sind je nach entwicklung immer besser gepanzert“.
**Laufen:** Bei 200 % Tempo war ein Server-Schritt länger als das Fenster, in dem ein Wegpunkt als erreicht gilt; die Figur sprang ewig darüber hin und her. `StepTo` geht nie über den Punkt hinaus (auch Schiffe).
**Reparieren:** Ein Klick aufs Dach (Turm: anderthalb Kacheln über der Grundfläche) schickte die Dorfbewohner dahinter, obwohl das Gebäude schon aufleuchtete. Klick und Hervorhebung fragen jetzt beide `RepairTargetUnder`.
**Panzerung:** Jede Stufe jeder Soldatenlinie bringt Rüstung +1 (`UnitLine.ARMOR_PER_STAGE`), auch beim Laden alter Spielstände. Gegen gleich weit Entwickelte hält ein Soldat 0 bis 3 Treffer mehr aus, gegen Unentwickelte deutlich mehr. Der Plänkler trifft Schützen dafür mit +4 statt +3, sonst wäre er kein Konter gegen Armbrustschützen mehr.
**Prüfung:** `dotnet test` 1585/1585 (neu `LaufschrittTests`, `ReparaturLaufTests`, `UnitLinesTests.Jede_Stufe_ist_besser_gepanzert_und_haelt_mehr_aus`), Spielablauf `reparatur` (mit Dachklick), `milizlinie`, `schuetzenlinie`, `einheitenlinien`, `konter`, `bewegen`, `hover`, `hafen`; Laufen und Dachklick mit Gegenprobe.
**KI-Stufen** (40 min, gleiche Karten mit und ohne Panzerung, 4× Sparta gegen Standard, 2× Defense gegen Standard): erste Angriffe zur selben Zeit, Stufenprüfung besteht. In diesen Spielen fiel mit und ohne Panzerung kein Dorfzentrum.
**Swarm:** seit 2026-12-26 auf `raspi4`, vier KI-Spiele.

**Online selbst spielen, Schritt 1: ein Mensch gegen KIs** (2026-12-26, Branch `feature/netzwerkspiel`) — Nutzer: „was wir noch planen müssen wie ich lokal ein online spiel starten kann“, „Spielername sollte editierbar sein. Ebenso der Name des spiels. sonst sehen die Vorschläge gut aus“.
**Jetzt:** Hauptmenü → „Neues Spiel“ → „Online“ (Nutzer: „Online Spielen unter neues Spiel als submenü“), daneben „Offline“: Server, Spielername, neues Spiel mit eigenem Namen anlegen, spielen, aufgeben. Der Server beendet Spiele, in denen kein Mensch mehr ist. Bedienung: `docs/Server.md`.
**Prüfung:** `dotnet test` 1572/1572, darunter die Welt des Mitspielers gegen die des Servers auf drei Ländern; im Fenster gegen einen lokalen Server gespielt (anlegen, ausbilden, bauen, Menü).
**Verzögerung** (Nutzer: „der delay ist etwas mühsam, vorallem wenn man bedenkt das es aktuell lokal läuft“): Mitspieler bekommen 20 statt 10 Bilder je Sekunde, Vorräte und Warteschlangen ohne Umweg, der Rückstand richtet sich nach der Verbindung statt fest 0,3 s. Klick bis Loslaufen 479 → 191 ms, Ausbildung 304 → 63 ms. Offen: Last auf dem Pi mit einem Mitspieler messen.
**Weiter:** Schritt 2 Lobby/Raum für mehrere Menschen (auch Server-Passwort eingeben), 3 Wiederverbinden mit KI-Vertretung nach 2 Minuten, 4 Abnahme. Danach Etappe 5: mehrere Knoten mit Master (Entwurf in der Spezifikation). Meldungen des Servers sind immer deutsch.

**Als Admin im Spiel zuschauen, neue Weboberfläche** (2026-12-26, Branch `feature/netzwerkspiel`) — Nutzer: „Lokal wird das Spiel gestartet und ich kann mich als admin an laufende spiele Anmelden“, „das UI würde ich nun gern anspruchs voller gestallten“.
**Jetzt:** Hauptmenü → „Online zuschauen“: Server und Admin-Passwort, laufendes Spiel wählen, zusehen ohne Nebel und ohne eigene Farbe. Weboberfläche mit React/TypeScript/Tailwind. Bedienung und Aufbau: `docs/Server.md`. Der Admin kann Spiele auch beenden (Web und Pausenmenü). Protokoll ist jetzt Version 2: Server und Spiel gemeinsam aktualisieren.
**Prüfung:** `dotnet test` 1561/1561, beide Clients bauen ohne Warnung, `spielablauf` alle Gruppen außer `api`: rot mit saat=5 nur `anlegen`, `aussenposten`, `bewegen`, `forschung`, zeichengleich mit dem letzten Commit. Im echten Spiel mit Fotos: Anmeldung, Spielauswahl, Zusehen auf Europa. Nicht im Fenster geprüft: Spielende, Ägypten und Wiking beim Zusehen, Bilder/s, Windows.
**Weiter:** Rest von Etappe 4 – selbst mitspielen (Lobby im Spiel, Befehle senden, Wiederverbinden).

**Netzwerkspiel: Befehle als Daten (1d), Werkzeuge im Server-Takt (1f), Server im Container (Etappe 3), Admin-Seite** (2026-12-26, Branch `feature/netzwerkspiel`) — Nutzer: „ok machen wir mit Punk 1 - 3 weiter“, „ja, deshalb mal nur A bauen“.
**Jetzt:** `docker compose up --build` startet den Server mit Lobby, Statusseite und `/admin` (laufendes Spiel mit Karte ohne Nebel). Bedienung, Aufbau und Messwerte: `docs/Server.md`.
**Prüfung:** `dotnet test` 1536/1536 (3×), beide Clients bauen ohne Warnung, `spielablauf` zeichengleich mit dem Stand vor dem Netz-Umbau (rot wie auf `main`: `forschung`, `kampfklang`, `reparatur`, `sichtkontakt`), 13 Spielstände laden, Abnahme zweimal 30 min erfüllt.
**Nicht geprüft:** Cloud, Proxy mit TLS. Im Swarm läuft er seit 2026-12-26 (`docs/Server.md`).

**Netzwerkspiel, Etappe 1: Spielregeln laufen ohne Bildschirm (1b, 1c)** (2026-12-26, Branch `feature/netzwerkspiel`) — Nutzer: „erledigt“ (Zusammenführung gepusht).
**Jetzt:** `Simulation/GameSimulation` hält Karte, Spieler, Einheiten, alle Regeln und die KI; `Step(dt)` ist ein Spielschritt, `NewWorld`/`EnterWorld` starten eine Partie ohne Fenster. `RTSGameplayScreen` nimmt nur noch Eingaben an und zeichnet. Für den Spieler ändert sich nichts.
**Prüfung:** `dotnet test` 1471/1471 (neu `GameSimulationTests`), Spielabläufe und KI-Partien zeichengleich mit dem Stand davor, `stufen` 4× und `land` ok, alle 13 Spielstände laden, Spiel läuft mit 60 Bildern/s. Nicht mit Fotos geprüft (Bildschirm gesperrt).
**Weiter:** 1d – Befehle als Daten (`Commands.cs`, `Apply`), dann 1f, danach der Server (Etappe 3). Plan: `docs/superpowers/plans/2026-12-06-etappe1-simulation.md`.

**Branch `feature/netzwerkspiel` mit `main` (`4bddc46`, bis zu acht Spieler) zusammengeführt** (2026-12-26) — Nutzer: „ist gepusht“, „ok, dann websocket“.
**Zusammengeführt:** Spielerliste aus `main`, Ereignisse aus dem Branch. `SimEvent.GameOver.Winner` darf null sein (Spieler hat verloren, mehrere Gegner übrig). Neu `EndsWithViewer` (Vorgabe an): aus spielen im Netzwerkspiel die übrigen Menschen weiter, wenn Spieler 0 verliert.
**Entwurf:** WebSocket statt UDP, ein Port (8090), Hosting in drei Stufen (eigener Rechner, Swarm, Internet), siehe `docs/superpowers/specs/2026-11-28-netzwerkspiel-design.md`.
**Prüfung:** `dotnet test` 1468/1468, 116 von 120 Gruppen grün (saat=500; `kampfklang`, `forschung`, `reparatur`, `sichtkontakt` rot wie auf `main`; `api` erst im zweiten Lauf grün), `land` ok, `stufen` 4× ok, `viele 25 spieler 8` ok. Nicht im Spiel mit Fenster gespielt.
**Weiter:** 1b – Umzug von Zustand und Regeln in `GameSimulation`.

**Branch `feature/netzwerkspiel` auf den Stand von `main` gebracht** (2026-12-25) — Nutzer: „Danach müssen wir den branch feature/netzwerkspiel mit main aktualisieren“.
**Zusammengeführt:** `main` hatte `RTSGameplayScreen.cs` und `tools/spielablauf` in Teildateien zerlegt; die Ereignisse des Branches sitzen jetzt in `RTSGameplayScreen.Ereignisse.cs` und an den neuen Stellen. Meldungen bleiben übersetzt (`Notify(Lang.T(…))`). `DamageTaken` kennt den Tierbiss, `PredatorFell` die Tierart. Die NetId gilt jetzt auch in der HTTP-Schnittstelle (`AiApiServer`). `--seed=N` und `saat=N` sind in spielablauf dasselbe.
**Prüfung:** `dotnet test` 1392/1392, alle 120 Gruppen grün (saat=500), `land` ok, DesktopGL 0 Fehler. `stufen 30 sparta defense karten 3 seed 100` rot („Normal hat in keinem von 6 Spielen angegriffen“): Streuung – auf 28 gemeinsamen Partien greift Normal in 9 an, auf `main` in 10. Nicht im Spiel mit Fenster gespielt.

**Netzwerkspiel, Etappe 1 „Simulation herauslösen“: Ereignisse, NetId, Vorbereitung des Umzugs (1a, 1e)** (2026-12-06, Branch `feature/netzwerkspiel`) — Wunsch: „ok, kannst du hier weitermachen“ (nach dem Entwurf `docs/superpowers/specs/2026-11-28-netzwerkspiel-design.md`). Plan mit Fortschritt: `docs/superpowers/plans/2026-12-06-etappe1-simulation.md`.
**1a Ereignisse:** `Simulation/SimEvent.cs` (Meldung, Klang, Treffer, Einsturz, Einheit weg/an Bord, Geschoss, Raubtier gefallen, Gebäude gesetzt, Spielende). Die Regelmethoden melden mit `Emit`/`Notify`, statt Leiste, Klang, Auswahl, Pfeile oder `GameOverScreen` selbst anzufassen; `PresentSimEvents` stellt dar (nach der Eingabe und am Ende jedes `Update`), `PresentStep` altert vorher die Effekte (Pfeilzeitpunkt wie bisher).
**1e NetId (vorgezogen):** `Unit`/`Building`/`WildAnimal.NetId`, fortlaufend ab 1 aus `TileMap`, im Spielstand (`NextNetId`, alte Stände und doppelte Nummern repariert `RepairNetIds`); `AiBridge` verweist über die NetId statt über `Guid.GetHashCode()`. Nebenwirkung: KI-Spiele mit festem Seed sind jetzt Zeichen für Zeichen wiederholbar (vorher sortierte die KI nach Zufalls-Hashes).
**Vorbereitung 1b:** `CaptureWorld`/`RestoreWorldState` (Weltteil des Spielstands), Aufstellung je Spieler (`FormationOf`/`SetFormation` – vorher marschierte auch die KI in der Wahl des Menschen), Tribok-Regel `ToggleSiegeDeploy(owner, devices)` getrennt von der Taste S. Werkzeuge: `tools/spielablauf/SpielTyp.cs` (Reflexion mit Rückfall auf `GameSimulation`, auch in `ai-pruefung` eingebunden; behoben: stilles Überspringen fehlender Methoden in `ai-pruefung` und `Welt`), Schalter `--seed=N` in spielablauf, `seed N` und `wiking` in `ai-pruefung land`.
Abnahme: `dotnet test` 794/794 (neu `NetIdTests`) · Build DesktopGL und WindowsDX 0 Fehler, 0 Warnungen · Startprobe gl und dx · alle spielablauf-Gruppen gegen HEAD auf festen Karten (24 + 16 + 8 + 12 Seeds): Ausgabe gleich bis auf die Schlagzahl von `arbeitsklang` (±1; Schlagphase hängt an `unit.GetHashCode()`), Rotzahlen je Gruppe identisch · `ai-pruefung`: grund 0/4, entwicklung 1/4, gegenwehr 0/6 (HEAD 0/6), land Wiking auf 40 gemeinsamen Seeds 4 rot (HEAD 5) · alle 11 echten Spielstände laden mit eindeutigen NetIds (Probe im Scratchpad, nur lesend).
**Weiter:** 1b – Umzug von Zustand und Regeln in `GameSimulation` per Skript (im Scratchpad erprobt: 210 Mitglieder, rund 4.800 Zeilen; vorher `Products`/`BuildMenu` in Regeln und Tasten trennen), dann 1c (`Step`, KI an der Simulation), 1d (Befehle als Daten), 1f (Werkzeuge direkt, `dt = 0,05`).

**Wege ins Leere wachsen zu (WZ1, WZ2, lokale KI)** (2026-12-25) — Nutzer auf die Frage, ob Wege zu abgeholzten Wäldern zuwachsen sollen: ja; nachwachsendes Holz: nein.
**Jetzt** (`TileMap.RegrowRoads`): Alle 15 s verschwindet an jedem losen Wegende eine Kachel, bis zur nächsten Kreuzung oder zum Gebäude - nur, wenn im Umkreis von 5 Kacheln weder Quelle noch Feld ist. Straßen von Gebäude zu Gebäude bleiben. Gilt auch für alte Spielstände.
**Prüfung:** `dotnet test` 1462/1462, 116 von 120 Gruppen grün (rot wie bei KW1), `land` ok, `stufen` 4× ok; Wege nach bis zu 60 min: Europa 24 → 15 %, Ägypten 3 KIs 13 → 10 %, Wiking 32 → 30 % des Landes. Im Spiel an einem alten Spielstand angesehen; breite Wegflächen aus älteren Ständen bleiben.

**Untätige Dorfbewohner der Computergegner (KW1, lokale KI)** (2026-12-25) — Nutzer: „ja prüf mal die vier Punkte“ (`errors/bugliste-2026-12-25-2.md`, 1 bis 4).
**Jetzt:** `AiBridge.OnThawingIce` holt beim Tauen auch Leute von Inselchen im See ans Festland (`HomeShore`); `AiBridge.CutsOff` lehnt Bauplätze ab, die Kacheln abschneiden; `EconomyAi.LandIsEmpty` (ab 10 Leuten ohne Quelle): Felder für alle bis `EmptyLandFood`, Holz dafür vom Markt, Sparta kauft Holz für die große Armee.
**Prüfung:** `dotnet test` 1458/1458, 116 von 120 Gruppen grün (`kampfklang`, `forschung`, `reparatur`, `sichtkontakt` rot wie zuvor), `land` ok, `stufen` 4× ok. Untätige in zehn Partien zu 60 min: Ägypten 39 → 17 %, Europa 24 → 13 %, Wiking 49 → 35 %.
**Offen:** Auf Wiking und Ägypten ist die Karte ab Minute 30 bis 45 leer - so gewollt, kein nachwachsendes Holz (Nutzer 2026-12-25).

**Steinfelder auf halber Fläche, gleiche Menge (ST1, lokale KI)** (2026-12-25) — Nutzer: „Flächenmässig sollten wir die Steine nicht so verteilen. Lieber Fläche halbieren aber "Menge" sollte dann gleicht bleiben“.
**Jetzt** (`TileMap.StampStones`): Von jedem Steinfeld bleibt die innere Hälfte und trägt den Vorrat der äußeren mit, auf allen Landarten, auch beim Startstein. Gold unverändert. Gemessen an je 150 Karten: 46 bis 49 % weniger Steinkacheln, Menge je Karte 0 bis 4 % mehr. Gilt nur für neue Karten.
**Prüfung:** `dotnet test` 1451/1451, `land` und `kartenpruefung rohstoffe start` grün. Mit saat=500 sind jetzt `forschung`, `kampfklang`, `reparatur`, `sichtkontakt` rot: Die Karten fallen anders aus, und diese Gruppen hängen an der Karte (24 Saaten: `forschung` 7 rot vorher, 10 jetzt; `kampfklang` 7 und 7; `sichtkontakt` 8 und 12). `api` wackelt ebenfalls schon länger.
**Offen:** diese fünf Gruppen von der Zufallskarte unabhängig machen.

**Oasen auf Ägypten größer, Palmen an jeder (OA2, lokale KI)** (2026-12-25) — Nutzer: „die Oasen können wir noch etwas vergrössern. etwa 80% grösser“, „und da sollten dann auch immer ein paar Palmen sein in der Wasser nähe“.
**Größe:** 80 % mehr Fläche, nicht Radius (`EGYPT_LAKE_SCALE` 2 → 2,7, grünes Ufer `GREEN_BANK_DEPTH` 4 → 6 Kacheln). Gemessen an je 60 Karten: Wasser +69 bis +81 %, Oase mit Ufer +67 bis +80 %. Gilt nur für neue Karten.
**Palmen:** Jede Oase (ab 9 Wasserkacheln) hat mindestens 6 Palmen höchstens 3 Kacheln vom Wasser (`PlaceOasisPalms`). Vorher hatten 160 von 1882 weniger. Der Holzvorrat der Karte bleibt etwa gleich.
**Prüfung:** neu `OasenPalmenTests`; `dotnet test` 1451/1451, alle Gruppen (saat=500) und `land` grün.

**Arbeitswege statt Austreten (MS15–MS17, lokale KI)** (2026-12-25) — Nutzer: „Eigentlich sollten sie nur von Gebäude zu Gebäude führen und stellen welche die Dorfbewohner wirklich häufig ablaufen. Beispiel: Bei Holz zur lagerstelle. Oder Bei Feldern zu Stadtzentrum oder Mühle“, „so kurze Strassen die nirgends hinführen sollten wir vermeiden“.
**Neue Regel** (`TileMap.Arbeitswege.cs`): Laufen tritt nichts mehr aus (`Trample`, `RegrowGrass`, `HasRoomForPath` entfernt). Gezählt werden Ablieferungen: Nach 20 (`DELIVERIES_FOR_ROAD`) aus derselben Ecke von 4×4 Kacheln beim selben Gebäude entsteht die ganze Strecke von der Quelle bis ans Gebäude, in der Dunklen Zeit als Trampelpfad, danach als Weg. Vorhandene Wege werden mitbenutzt. Kein neuer, wenn die Quelle höchstens 3 Kacheln entfernt ist oder schon ein Weg an ihr vorbeiführt. Wild zählt nicht. Die Wege der Gebäude zum Stadtzentrum bleiben.
**Spielstand:** Die Zähler werden gespeichert (`Deliveries`). Alte Spielstände laden, behalten aber ihre alten Wege.
**Messung** (`ai-pruefung viele`, zählt jetzt auch Stücke ohne Gebäude): 4 KIs nach 30 min Europa 9 %, Ägypten 7 %, Wiking 15 % des Landes, Europa nach 60 min 19 % (vorher 30 %). Kein einziges Stück ohne Gebäude.

**Straßen statt Flächen, Nebel am oberen Rand, Spielende bei Niederlage (MS11–MS14, lokale KI)** (2026-12-25) — Nutzer: „die Strassen werden zu einer grossen Fläche .. das war so eigentlich nicht gedacht“, „oben wir der Bilschirm noch etwas abgeschnitten“, „quasi ein Teil des Nebels der nie sichbar wird statt schwarz“, „entweder besiegt der Spieler beide, oder wenn er verliert ist das game beendet“.
**Straßen:** seit MS15 ganz anders gelöst, siehe oben (`HasRoomForPath` gibt es nicht mehr).
**Oberer Rand:** Die Karte lässt sich eine Kachel weiter schieben (`MAP_TOP_MARGIN`). Dort liegt ein Nebel, der nie verschwindet (`DrawTopFog`), Dächer und Baumkronen stehen davor. Die Zoomgrenzen sind unverändert; nur `--test` zeigt große Karten jetzt bildschirmfüllend statt mit schwarzem Rand.
**Spielende:** Verliert Spieler 0, ist das Spiel zu Ende, auch ohne Sieger („Du hast verloren“). Nur mit `--both` spielen die KIs bis zum Letzten. Schnittstelle: `gameOver`, `winner` bleibt dann null.
**Beim Zusammenführen mit `feature/netzwerkspiel` beachten:** Dort dürfen die übrigen Menschen weiterspielen (`CheckDefeat` prüft nur Spieler 0).
**Prüfung:** `dotnet test` 1446/1446, alle 120 Gruppen (saat=500) und `land` grün, `stufen` je 36 Spiele unverändert (Druck Sparta 346±30 s, Standard auf Defense 658±36 s). Nebelstreifen, Straßen und Endbildschirm im Spiel angesehen.

**Bis zu acht Spieler auf einer Karte (MS1–MS10, lokale KI)** (2026-12-25) — Nutzer: „Danach arbeiten wir daran das Mehr als nur 2 Spieler auf der Karte sein können“, „einbauen das gefragt wird wenn man ein Spiel startet (lokal) wieviele Gegner es haben soll“, „lokal spielen dann immer alle gegen alle“.
**Grundlage:** Spielerliste statt zweier fester Spieler, Nebel und Spielstand je Spieler (`RestoreAll`), Startplätze bis 8. Ab 5 Spielern ist die Karte mindestens Kontinent (`MapSizes.ForPlayers`).
**Regeln:** Wer verliert, scheidet aus (`Eliminate`: Einheiten und Gebäude fallen). Der letzte Übrige gewinnt (verliert der Spieler, endet das Spiel sofort, siehe oben). Lokal gibt es keine Bündnisse.
**KI:** ein Gegner nach dem anderen (`ArmyCommander.Foe`): der nächste, für 10 min oder bis er eine Welle abschlägt.
**Farben:** Blau, Rot, Grün, Gelb, Türkis, Lila, Grau, Orange (`PlayerColours`). Ab Spieler 3 färbt `Spielerfarbe.fx` die blauen Bilder beim Zeichnen um, neue Bilddateien gibt es nicht.
**Menü:** „Neues Spiel“ fragt „Wie viele Gegner?“ (1 bis 7, `NewGameScreen`), die Zahl wird gemerkt. Kommandozeile: `--gegner 1..7`.
**Werkzeuge:** `ai-pruefung viele [minuten] [spieler N] [landart] [seed N]`; `tools/partie` kennt `--gegner`, der Skript-Spieler nimmt einen Gegner nach dem anderen.
**Dabei gefunden:** Reliquien merkten sich nur zwei Spieler (Absturz ab dem dritten), behoben.
**Prüfung:** `dotnet test` 1443/1443, alle 120 Gruppen (saat=500) und `land` grün; `viele 25` mit 8 Spielern auf allen Landarten ok, `viele 90` mit 4 und 8 Spielern ohne Fehler, aber noch ohne Sieger. KI-Stufen: je 120 Spiele gegen `4c64b99` ohne messbaren Unterschied (Standard greift selbst an 40 → 36, Druck Sparta 329±21 → 340±22 s, Standard auf Defense 577±27 → 605±37 s); `stufen … karten 3` ist mit 6 Spielen zu klein und wird auch auf dem alten Stand manchmal rot.
**Offen:** Fehler aus den acht Partien (`errors/bugliste-2026-12-25-2.md`), vor allem untätige KI-Dorfbewohner; `aussenposten` schwankt weiter (rot in 17 von 48 Läufen auf `4c64b99`, 22 von 48 mit Schritt 3); Bildrate mit 8 großen Dörfern ohne Nebenlast messen (22 Bilder/s bei Tempo 10 unter Last); Branch `feature/netzwerkspiel` erneut mit `main` zusammenführen.

**Untätige Dorfbewohner der KI auf Wiking, mehr Soldaten für Sparta bei vollem Lager (UD1–UD6, lokale KI)** (2026-12-25) — Nutzer: „1 kann vorerst bleiben. 2. bei This is Sparta ja, sonst nein. 3 ja bitte danach angehen“. Einzelheiten in `errors/bugliste-2026-12-25.md`.
**Sparta:** ab 2000 Nahrung und 1000 Holz bis 50 statt 30 Soldaten (`AiProfile.FullStoreSoldiers`, `EconomyAi.SoldierGoal`). Stadtzentrum bleibt bei 500 LP.
**Baustellen:** nur Leute derselben Insel bauen mit (`OnSiteLand`); ein Haus daheim band sonst die Leute drüben in jedem Takt.
**Außenposten:** 100 Holz fürs Lager werden zurückgelegt (`AiOutpost.WoodHold`), notfalls am Markt gekauft (`CampWoodMissing`).
**Quellen:** die KI wählt nur, was zu Fuß erreichbar ist und auf der Insel abgeliefert werden kann (`FindWorkSource`); ist die Kachel neben der Quelle versperrt, geht es von einer anderen aus (auch für den Spieler).
**Prüfung:** neu `InselArbeitTests` und Gruppe `sammelorte` (vorher rot); `dotnet test` 1387/1387, alle 120 Gruppen grün (saat=500), `land` und `stufen 30 sparta defense karten 3 seed 100` ok. Sparta gegen Standard auf Wiking (je 20 Partien) im Rahmen der Streuung unverändert. Nicht im Spiel mit Fenster gespielt.
**Als Nächstes:** Branch `feature/netzwerkspiel` auf den Stand von `main` bringen.

**Bugliste 2026-12-25 abgearbeitet: Wiking-Überfahrt, Absetzen, Tempo (BW1–BW7, lokale KI)** (2026-12-25) — Nutzer: „ok, dann kannst du an der Abarbeitung der bugliste weitermachen“. Einzelheiten in `errors/bugliste-2026-12-25.md`.
**Armee (`ArmyCommander.cs`):** Brückenkopf nur auf begehbarer Kachel, Überfahrt endet nach 300 s ohne Leute drüben, Nachschub zählt sofort zu den Lebenden.
**Schiffe:** untätig abgedrängte Transporter setzen trotzdem ab (`UpdateShips`); 2 bis 5 Transporter nach Armeegröße (`AiFerry.TransportsFor`); ein Hafen im Wasser als Ziel zählt zu seinem Ufer (`TileMap.LandBeside`); KI-Befehle und Absetzen lassen niemanden wieder einsteigen (`IssueCommand`, `board: false`).
**Schnittstelle:** Tempo bis `MAX_TEMPO` auch im laufenden Spiel.
**Prüfung:** neu `UeberfahrtTests`, `aussenposten` Teile 5 bis 7, `api` Tempo (vorher rot); `dotnet test` 1375/1375; 118 von 119 Gruppen grün (saat=500), `api` einmal rot, danach 8 von 8 grün. Im Spiel greift die KI auf Wiking bis Minute 58 an. Sparta gegen Normal auf Europa unverändert (je 22 Partien, Druck 323±20 s alt, 283±29 s neu).
**Offen:** schwankende Prüfung `aussenposten` (siehe Bugliste).

**Zweites Stadtzentrum, Frühlingsernte, Niederlage ohne Soldaten, Tempo 10 (ZF1–ZF7, lokale KI)** (2026-12-25) — Nutzer zur Bugliste: „3 nein machen wir nicht. Tempo über 8 für Testing ist ok. 2. müssen wir Anpassen ja. und 1 bitte ja auch fixen“ (zu 3 nachgefragt: Regel ändern).
**Stadtzentrum:** ab der Ritterzeit baubar (`Z`), auch mehrere. Aufgestiegen wird im Hauptzentrum (`TownCenterOf`: das erste fertige), die anderen bilden weiter aus (`IsAdvancing`). Abreißen geht, solange ein anderes fertig ist (`CanDemolish`). Verloren ist erst, wer keins mehr hat. Der Computergegner baut keins.
**Niederlage:** Soldaten und Mönche zählen nicht mehr, nur ein Weg zu neuen Dorfbewohnern (Ausbildung, Nahrung, Markt, Reliquie, Fischerboot mit Hafen).
**Frühling:** erfrorene Felder tragen 30 s nach Frühlingsbeginn statt nach 100 s (`FARM_SPRING_SECONDS`, `CropGrowth`).
**`speichern` wackelte:** kein Ladefehler. Die Raubtiere würfeln in beiden Vergleichswelten verschieden, ein Biss in nur einer davon sah wie ein Fehler aus. Die Prüfung läuft jetzt ohne Raubtiere, saat=100 grün.
**Prüfung:** `dotnet test` 1366/1366, Spielablauf alle 119 Gruppen (saat=500) grün, neu `zweites_zentrum`; `ai-pruefung stufen 30 sparta defense karten 3 seed 100` und `land` ok. **Im Spiel gespielt** (4 Partien, alle Karten): `errors/bugliste-2026-12-25.md`.

**Spielstand zeigte Europa statt Wiking (VLA1, VLA2, lokale KI)** (2026-12-25) — Nutzer: „Der Speicher Eintrag zeigt karte Europa ist aber Viking“.
**Ursache:** Bis zum 2026-12-23 ging die Landart beim Laden verloren, der nächste Speichervorgang schrieb Europa. Solche Stände blieben danach falsch. **Jetzt** erkennen Liste und Laden die Landart am Boden (`LandartErkennung`: über 45 % Wasser Wiking, über 25 % Sand Ägypten), wenn im Stand Europa steht. Alte Dateien bleiben unverändert, beim nächsten Speichern steht die richtige Landart darin.
**Prüfung:** `dotnet test` 1357/1357, Spielablauf `abriss menue jahreszeit kloster_spielstand` grün; `speichern` wackelt auf einzelnen Karten (saat=100) auf dem alten Stand genauso. Alle 11 echten Spielstände richtig benannt.
**Offen:** nichts (`speichern` siehe oben).

**Abriss gibt die Hälfte zurück (AR1–AR3, lokale KI)** (2026-12-25) — Nutzer: „wird ein gebäude abgerissen kommt die hälfte der resourcen zurück die für den Aufbau gebraucht werden“.
**Jetzt** (`DemolishBuilding`): ein fertiges Gebäude erstattet die Hälfte der Baukosten, abgerundet. Eine Baustelle erstattet den verbauten Teil halb und den Rest ganz (0 % gebaut: alles, kurz vor fertig: die Hälfte). Laufende Ausbildung kommt wie bisher voll zurück; Schaden am Gebäude mindert nichts.
**Prüfung:** `dotnet test` 1353/1353, Spielablauf `abriss leiste fenster neubauten auswahl mauerzug tuerweg gebaeudewege bauen weiterbauen` grün. **Offen:** Hinweistext der Taste im Bild ansehen.

**Verbundene Mauern, Rest der Bugliste (REST1–REST3, MB1, MB2, HU1–HU3, lokale KI)** (2026-12-24) — Nutzer: „ja“ zu den Fehlern 2 bis 6 und den Mauerbildern. Kam nach der Veröffentlichung von 0.5.0, steckt also erst in der nächsten Version.
**Mauerbilder:** 112 Bilder (Palisade 4, Steinmauer 3 Zeitalter, je 16 Nachbarmasken) aus `tools/bilder/mauern_blender.py` (Blender, 3D) und `mauern_fertig.py`, im Content unter `Gebaeude/<zeitalter>/mauer/`. `RTSGameplayScreen.Mauerbild.cs` wählt das Bild nach den eigenen Nachbarmauern (N=1, O=2, S=4, W=8); beide Mauerarten und Baustellen verbinden sich, fremde nicht. Ägypten nutzt weiter die europäischen Mauern.
**Fehler:** Endtext nennt bei der Sackgasse den wahren Grund; das Zeitalter gilt beim Bauen auch für KI und Schnittstelle; Mönche gehen zum Heilen um Hindernisse (`PathToMonkStand`); ein Tierbiss zeigt nur noch den Kreis auf der Minikarte, kein roter Alarm und keine Angriffsmusik; weitere Lager der KI bis 60 statt 40 Kacheln vom Stadtzentrum.
**Dabei gefunden:** Ohne den verbotenen frühen Schießstand blieb Sparta auf einzelnen Karten bei 7 Dorfbewohnern stehen (Nahrung 0, Holz bis 1960), weil niemand die Arbeit wechselt. Jetzt wechselt bei Hunger und über 300 von einem anderen Rohstoff alle 10 s ein Sammler zur Nahrung (`RelieveHunger`), nur bei Sparta: für alle wurde Standard zu stark.
**Messung** (`stufen 40 sparta`, 96 feste Karten, alt → neu): Dorfzentren von Standard gefallen 16 → 11, von Sparta 0 → 0, Sparta ohne Feudalzeit 1 → 0, größte Armee Standard 8,1 → 8,1, Sparta 26,7 → 27,9. Untätige KI-Dorfbewohner (12 Partien, 45 min) Ägypten 0,8 → 0,8 %, Wiking 1,6 → 1,0 %.
**Prüfung:** `dotnet test` 1349/1349, `spielablauf` 110 Gruppen; rot nur Wackler, die auf dem alten Stand genauso ausfallen (`anlegen`, `blick`, `forschung`, `sichtkontakt`, `speichern`). Fotos im Spiel.
**Offen:** Einzelne Partien enden mit untätigen KI-Leuten (Ägypten einmal 23 ab Minute 44, Wiking bis 12). Entschieden und umgesetzt am 2026-12-25: zweites Stadtzentrum, Ernte im Frühling; Verfolgung durch den Nebel seit 2026-12-24 behoben.

**Mauern ziehen, Gruppen mit Umschalt entfernen (MZ1, MZ2, GR7, lokale KI)** (2026-12-23) — Nutzer: „mit den ersten klick und dann halten den Start definieren und dort wo ich die maus los lasse das ende“, „statt dessen mit shift und die Gruppe wählen wird sie aus der liste der Gruppe entfernt“.
**Mauern** (`RTSGameplayScreen.Mauerzug.cs`): Palisade und Steinmauer mit gedrückter linker Taste ziehen, Loslassen baut. Die Stücke teilen immer eine ganze Seite, auch schräg. Vorschau grün/gelb (Rohstoffe fehlen)/rot (kein Platz), Stückzahl und Kosten in der Leiste. Wald, Wasser und Gebäude auf der Linie werden ausgelassen; reichen die Rohstoffe nicht, entstehen die ersten Stücke. Wo eigene Einheiten oder Tiere stehen, wird bis zu 60 s lang nachgesetzt, Untätige gehen beiseite. Ein Klick setzt weiter ein Stück, Rechtsklick bricht ab, über der Leiste loslassen baut nichts.
**Gruppen:** Umschalt + Zifferntaste oder Umschalt + Klick auf die Gruppentaste (`RemoveGroup`, `CommandButton.ShiftAction`). Taste D und der Knopf „Entfernen“ sind weg, D ist wieder nur der Hafen.
**Prüfung:** `dotnet test` 1342/1342, `spielablauf` 110 Gruppen, neu `mauerzug` (24 Karten); rot nur `update`, `updatehilfen` (schon vorher) und der Wackler `kampfklang`. Foto in einer Partie, die Maus dabei im Code nachgestellt.
**Mauerbilder:** seit 2026-12-24 verbunden, siehe oben.

**This is Sparta stärker (SPS1 bis SPS3)** (2026-12-23) — Nutzer: „ja, mach Sparta stärker und lass Standard bei 8“. Nur Sparta geändert, Schalter `WarriorPeople` und neu `SiegeFocus`.
**Befund:** ab der Feudalzeit über 1000 Nahrung, aber unter 60 Gold; Holzlager erst nach 25-35 min; das Dorf blieb bei 10 Dorfbewohnern stehen, solange die Armee zu klein war; ohne Soldaten kein Aufstieg trotz 1750 Nahrung; ein einzelner Verteidiger holte die ganze Welle (25) alle paar Sekunden vom Gebäude.
**Änderungen:** Sammler ab Feudal 30/35/35/0, Ritterzeit 30/30/35/5 (Nahrung/Holz/Gold/Stein); `WarriorVillagerFloor` 10 → 16; `HoldForCamp` ab 14 Dorfbewohnern; ab Minute 15 Aufstieg ohne Mindestarmee, wenn 200 Nahrung übrig bleiben; `DefendSiege` (höchstens 3 Soldaten je Verteidiger, der Rest belagert weiter); ab 22 Soldaten zieht die Welle zum Dorfzentrum.
**Messung** (`ai-pruefung stufen 40 sparta`, 32 feste Karten, alt → neu): Dorfzentren von Standard gefallen 0 → 11, getötete Dorfbewohner 10,4 → 16,8, eigene tote Dorfbewohner 8,8 → 7,2, Feudalzeit 24,4 → 20,0 min, erste Welle unter 10 min 28 → 26 von 32 (Median 6,5 → 7,9 min). Ägypten (16 Karten): 0 → 1, eigenes Dorfzentrum verloren 2 → 0. Wiking: etwas mehr Druck, kein Dorfzentrum. Verworfen: Soll 40 statt 30 (schwächer), Markt früher (kein Gewinn), Untergrenze 20 (erste Welle zu spät).
**Prüfung:** `dotnet test` 1316/1316 (7 neue Fälle), `spielablauf` konterki kiforschung klosterki bauen grün. Messen in der Release-Fassung (`dotnet build -c Release`) ist rund siebenmal schneller.
**Offen:** Sparta bricht Defense weiter nicht; Spielgefühl gegen einen Menschen nicht angesehen.

**Ägyptisches Volk im Spiel, Buglisten abgearbeitet** (2026-12-23) — Nutzer: „nach den Bildern kannst du die Bugliste abarbeiten“.
**Bilder:** 554 Bilder in Blau und Rot unter `Einheiten/aegypten`, in der mgcb. Gruppen in dieser Reihenfolge übernehmen: `aeg_stand`, `aeg_folgen`, `aeg_arbeit`, `aeg_nachmalen` (117 nachgemalt), `aeg_rest` (14, strengere Haltung mit `cn` 0,8 und Stärke 0,78, weil Kopf oder Stiel sonst neben die Maske gerieten). Abnahme `checks/aeg_kleidung_spiel.py --figuren 48` grün, in einer Partie gesehen.
**Fehler (BX1 bis BX9, lokale KI):** Späher arbeitet wieder, graue Linien, Musik nach dem Sieg, Wiking-Startinseln, Wildbestand, leises Laden; Einzelheiten in `errors/bugliste-2026-12-22.md` und `-2.md`. `dotnet test` 1309/1309 (dreimal), 20 Gruppen `spielablauf` grün, sichtbare Partie auf Ägypten: Sieg nach 23,7 Minuten, kein `ERROR`.
**Offen:** Bildrate im Winter (nicht mehr aufgetreten, Ursache unbekannt). „Standard“ bleibt bei 8 Soldaten (Nutzer, 2026-12-23).

**Holzfäller hören nicht mehr auf (HF1), Rinder und Leoparden auf Ägypten (RI1-RI6, LE1-LE4)** (2026-12-22) — Meldungen des Nutzers aus der eigenen Partie, Einzelheiten am Ende von `errors/bugliste-2026-12-22.md`. HF1 in `RTSGameplayScreen.Auftraege.cs` (`FollowJob`), Abnahme `spielablauf holzwechsel`. Rinder statt Wildschweine (300 Nahrung, fliehen wie Rehe, greifen nie an), Leoparden statt Wölfe (Nutzer: „und stadt wölfe gibt es da leoparden“; Werte wie der Wolf, Einzelgänger). Bilder eingebaut (je 8 Laufbilder, Leopard 8 Angriffsbilder, Rindfleisch in vier Stufen; Schritt RI7), im Spiel angesehen. Testpartie auf Ägypten: `errors/bugliste-2026-12-22-2.md`. **Offen:** die Punkte dort und der ab und zu rote Wiking-Test (Bugliste 2026-12-22).

**KI findet auf Ägypten ihr Holz, Probe der ägyptischen Einheiten** (2026-12-22) — Bugliste 2026-12-22 Fehler 1; Nutzer: „die gebäude sind zwar egyptisch aber die Soldaten und dorfbewohner sehen nicht so aus“; gewählt: alle Menschen (Dorfbewohner, Fuß- und Reitersoldaten, Mönche; Belagerung und Schiffe bleiben), 4 Stufen (Leinenschurz → Kopftuch → farbige Kleidung → Gold und Schmuck), erst der KI-Fehler.
**KI (KS1, KS1b, KS2, lokale KI):** Der Start-Palmenhain liegt knapp außerhalb der Startsicht, der Späher lief am Kartenrand entlang. Jetzt erkundet er zuerst das Heimquadrat (16 Kacheln, `EconomyAi.ScoutHomeRadius`), solange die KI dort kein Holz kennt. `ai-pruefung land`: Ägypten 40-57 statt meist 15-24 Einwohner nach 18 min. Stufen geprüft (Sparta wie vorher, Defense greift nie an; Normal beginnt seinen Druck etwas früher, richtet etwa gleich viel an). Details und Zahlen in der Bugliste. `dotnet test` 1279/1279. **Offen:** `land` prüft kein Wachstum (Mindestbevölkerung fehlt); ein Wiking-Lauf von 8 ohne Transportschiff (Ursache nicht belegt).
**Einheiten (AE1):** Probe in Gruppe `aeg_einheiten_probe` (Rezepte `tools/bilder/aegypten_einheiten_rezepte.py`, Abnahme `checks/aeg_einheiten.py`), umgekleidet wie die Winterkleidung (Vorlage und Figurmaske aus `jahreszeiten_vorlagen.py`), 11 Bilder zu je rund 90 s. Befund: Dorfbewohner erst bei Stärke 0,85 ägyptisch (0,62 behält Strohhut und Hose), Zeitalter bei 0,75 gut, Miliz schon bei 0,62, Mönch bei 0,75 noch braun. Arbeitsbilder: beim Umkleiden wandert die Haltung - für sie stattdessen die Puppe aus `arbeit.py` mit ägyptischem Standbild und Rumpf, dann `arbeit_malen.py` (Canny-ControlNet hält die Pose). Geh- und Schlagbilder aus `gang.py`/`schlag.py` vom ägyptischen Standbild (Gelenke bleiben, die Haltung ist gleich). Laden im Spiel wie die Winterkleidung: je Figur ganz oder gar nicht (`WinterClothes.CompleteSet`, `LoadQuiet`). Nutzer: Aussehen „So weiter“, Bugliste 5 „Knappheit lassen“.
**Im Spiel (AE2, AE3):** `EgyptClothes.EgyptAsset` (`src/AoE.Core/World/EgyptClothes.cs`, Tests `AegyptenKleidungTests`): Einheiten/x wird Einheiten/aegypten/x. `LoadEgyptClothes` (`RTSGameplayScreen.AegyptenKleidung.cs`, vor `LoadWinterClothes`) tauscht auf Ägypten Dorfbewohner, Soldaten und den Mönch mit Reliquie, je Figur ganz oder gar nicht, still geladen, und schreibt „Ägyptische Kleidung: N Figuren“ ins Protokoll. Abnahme im echten Spiel `checks/aeg_kleidung_spiel.py [--figuren N]` (Ägypten und Europa, kein „Asset fehlt: Einheiten/aegypten“); mit einem Platzhaltersatz im Build geprüft: 4 Figuren. Erwartet nach der Serie: 48 (8 Dorfbewohner, 19 Soldatenstufen × 2, 2 Mönche mit Reliquie). Kamelreiter und berittener Schütze nutzt das Spiel nicht, sie werden trotzdem mitgemalt.
**Serie, Weg geändert:** Die Rohbilder für Puppe, `gang.py` und `schlag.py` (ausgabe/einheiten, soldaten, werkzeuge, arbeit) liegen nur auf dem Windows-Rechner. Darum wird jedes Bild aus Content umgekleidet, mit Canny-ControlNet (InstantX Union, jetzt auch auf dem Mac in `models/controlnet`): CN 0,5 hält die Haltung (Holz 2 ohne den Klotz auf der Schulter, Miliz-Hieb mit Schwert und Schild an derselben Stelle), CN 0,7 hielt auch die Hosenbeine. Einzeln umgekleidete Laufbilder flackerten (Ärmel, Schurzlänge), darum bei Geh- und Schlagbildern: was dem verschobenen europäischen Standbild gleicht (beim Gehen der Rumpf, beim Schlagen die Beine), kommt vom ägyptischen Standbild, nur der Rest wird gemalt. 30 Schritte und 880 Punkte Figurhöhe sehen so gut aus wie 50 Schritte groß; ComfyUI mit `--gpu-only --cache-classic` (sonst Textencoder auf der CPU und Modelle bei jeder Anfrage neu geladen): rund 33 s statt 190 s je Bild.
**Werkzeuge (AE4-AE7, lokale KI):** `qwen_image.py` Feld `cn` und `--weiter` (Abnahme `checks/aeg_cn.py`); `tools/bilder/aegypten_folgen.py` baut Vorlage und Maske der Folgenbilder (`checks/aeg_folgen.py`); `tools/bilder/aegypten_einheiten_serie.py` schreibt die Gruppen `aeg_stand` (26), `aeg_folgen` (360), `aeg_arbeit` (168), Ablauf im Kopf des Skripts (`checks/aeg_serie.py`); `tools/bilder/mgcb_eintragen.py <ordner>` trägt fehlende PNG in die mgcb ein (`checks/aeg_mgcb.py`).
**Standbilder gewählt (AE8, AE9):** 26 Figuren mit je 2 Seeds. Die 6 Fernkämpfer (Plänkler, Elite-Plänkler, Bogen-, Langbogen-, Armbrust-, schwerer Armbrustschütze) behielten bei 0,62 Steppwams und Stiefel, weil die Rezepte „quilted/padded“ sagten: neue Rezepte (Schurz, Schärpe, Halskragen, Sandalen), Stärke 0,8, Seeds ab 24620.
**Folgenbilder nach der Probe (AE10, AE11):** Der erste Laufzyklus zeigte Treppen am Schurzsaum, Geisterbeine und beim Späher keinen Speerschaft; der Paladin verlor das waagrechte Schwert. Jetzt in `aegypten_folgen.py`: Maske weich hochgezogen, Standbild läuft in der Maske weich aus (`UEBERGANG`), nur im Umriss des Folgenbilds (`UMRISS`), Maske endet knapp außerhalb dieses Umrisses, Öffnen mit Rekonstruktion (dünne Teile am breiten bleiben), `SCHLIESSEN`. Schlagbilder mit `CN_SCHLAG` 0,85 (bei 0,7 noch kein Schwert), Gehbilder 0,5.
**Offen:** Serie fertig malen (gestartet 2026-12-22, rund 7 bis 8 Stunden), Zyklen ansehen, übernehmen, mgcb, Spielprobe mit `--figuren 48`, Sichtprüfung. Die 188 „Asset fehlt“ beim Laden kommen vom ägyptischen Gebäudesatz (fehlende Zeitalter laden laut) und vom Zählen der Arbeitsbilder (Bild 7 fehlt immer).

**Sichtbare Partie auf Ägypten, Bugliste, Skill `play-aoe` mit Mac-Helfern** (2026-12-22) — Nutzer: „kannst du das spiel spielen für tests so das ich es sehe“, „danach würde ich gerne einen skill erstellen play-aoe“, „genau für das Spiel laufen lassen und auf Fehler prüfen“.
**Partie:** Skript-Spieler gegen KI Standard, Ägypten, Tempo 4, Sieg nach 35,3 Spielminuten, kein Absturz. Bugliste `errors/bugliste-2026-12-22.md`. Wichtigster Fehler: Die KI findet auf Ägypten kaum Holz und wächst nicht (`ai-pruefung land`, 18 min: Bevölkerung 10/25 gegen 56/43 auf Europa). Ursache wahrscheinlich `EconomyAi.cs:1525-1529`: Es zählt nur die nächste Quelle, und die ist oft noch im Nebel. Außerdem: kurzer Bildrateneinbruch im Winter, dünne Linien im Sand, Spielmusik nach dem Sieg. Zu entscheiden: Holzknappheit auf Ägypten.
**Skill:** `.claude/skills/play-aoe/SKILL.md` (starten, beobachten, umsteuern, Fehlalarme, Gegenprobe, Bugliste). Neue Mac-Helfer in `tools/partie/mac/` von der lokalen KI (PA1-PA5, PA2b, PA5b): `start_mac.sh`, `spieler_mac.py`, `blick.sh`, `foto.sh`, `fenster.swift`. Abnahme `checks/play_aoe.py spieler|fenster|foto|blick|start|starten`, alle grün; `starten` startet das Spiel wirklich kurz auf Port 8095. `docs/KI-Partie.md` „Auf dem Mac“ neu.
**Agent (PA0):** `write_file` legte neue Dateien mit CRLF an, Shell-Skripte liefen damit nicht. Jetzt gilt LF wie in `.gitattributes`, bestehende Dateien behalten ihre Zeilenenden (`checks/neue_datei_lf.py`). Die abgelehnten PA3 bis PA5 sind nur in LF umgewandelt und unverändert übernommen. `tools/bilder/schlangenanim.py` (WT8) hat noch CRLF, Git stellt das beim Einchecken um.
**Nächstes (Wunsch des Nutzers):** „die gebäude sind zwar egyptisch aber die Soldaten und dorfbewohner sehen nicht so aus. Diese müssen wir wohl für die Karte neue generieren“. Auf Ägypten gibt es keinen Winter (`Seasons.cs:327`), also je Zeitalter 102 Dorfbewohnerbilder statt 186. Dazu rund 33 Soldatentypen mit je 34 Bildern. Werkzeuge: `gang.py`, `schlag.py`, `arbeit.py`.

**Ägypten: Krokodile und Schlangen, ägyptische Gebäude mit Pyramide, Abriss-Taste** (2026-12-21) — Nutzer: „auf der Egypten Karte machen bären und wölfe keinen sinn. Hier müssten wir Tiere wie Krokodile verwenden und Schlangen verwenden“, „auch auf der Wikinger Karte kann man Bären weglassen“, „in Egypt als Wunder eine Pyramide … und die Gebäude mehr nach egypten aussehen“, „wenn ein Dorfbewohner ein gebäude anfäng und nicht fertig stellt, muss es auch wieder abgerissen werden können“; gewählt: Krokodil am Wasser, Schlange in der Wüste, 4 Zeitalter, Knopf zu den Tasten.
**Tiere (WT1–WT9):** `FoodSource.Crocodile` (höchstens 3 Kacheln vom Wasser, stark wie der Bär, lässt Fleisch mit Abbaustufen) und `FoodSource.Snake` (im Sand, allein oder zu zweit, beißt schwach wie der Wolf, verschwindet erlegt). Ägypten ohne Bären und Wölfe, Wiking ohne Bären. Bilder: je zwei Krokodile (`tieranim.py`, Skelett in `tieranim.json`) und Schlangen (neues Werkzeug `tools/bilder/schlangenanim.py`: Bild spaltenweise gebogen, Werte in `schlangenanim.json`), je 8 Lauf- und 8 Angriffsphasen; Schritt Krokodil 4,5, Schlange 11,2.
**Gebäude (AG1, AG2, AD1, AD2):** auf Ägypten `Gebaeude/aegypten/<zeitalter>/<name>` vor dem europäischen Bild (fehlt eins, gilt das ägyptische des Zeitalters davor): Lehmziegel, Lehm mit Kalkstein, Sandstein im Tempelstil, weißer Kalkstein mit Granit und Gold; die Mühle ist ein Kornspeicher ohne Windrad, das Wunder eine Pyramide. Mauern und Hafen bleiben europäisch. 48 Bilder (blau/rot), Rezepte und gewählte Seeds in `tools/bilder/aegypten_rezepte.py`; Fahnentuch gemessen, Türmitte abgelesen (`tools/ollama-agent/vorbereitet/aegypten/daten.py`).
**Abriss-Taste (AB1–AB3):** eigenes Gebäude oder Baustelle ausgewählt (nie das Stadtzentrum): Taste „Abriss“ mit Symbol, wirkt wie Entf/Rücktaste - die Baustelle gibt den nicht verbauten Teil zurück, ein fertiges Gebäude nichts.
**Prüfung:** `dotnet test` 1274/1274 (neu `WuestentiereTests`), Spielablauf `raubtiere raubtieranim abriss tuerweg gebaeudewege land` grün, `tuer` 2 von 3 grün (bekannter Wackler, läuft auf Europa); Abnahmen `checks/schlangenanim.py`, `checks/aegypten_daten.py`. Im Spiel (Ägypten, `--api`) laden alle neuen Bilder ohne „Asset fehlt“. **Offen:** Sichtprüfung im Bild (der Bildschirm war gesperrt, alle Fotos schwarz); die Hornviper hat im Bissbild einen etwas goldeneren Kopf; einige Gebäude stehen auf einer kleinen Sandfläche.

**Burg und Universität mit eigenen Funktionen (F17), sieben Korrekturen am Kloster und an der Niederlage** (2026-12-20) — Nutzer: „Frage zu Burg und Universität, was für Funktionen können diese haben. Aktuell macht die Burg das gleiche wie auch schon ein anderes Gebäude“ → Vorschlag → „ja, erst die sieben Fehler, dann Burg und Universität“; zur Chemie: „dann reicht +1“, „oder +2“ (Schützen +1, schießende Gebäude +2).
**Jetzt:** Burg `Q` Langbogenschütze (35 Holz + 40 Gold, 18 s, 35 LP, Angriff 6, Reichweite 6, Ritterzeit), `W` Tribok (nur noch hier), `E` Wehrpflicht (Kaserne, Schießstand, Stall, Burg 33 % schneller). Universität `Q` Maurerkunst → Baukunst, `W` Tretkran (bauen 20 % schneller), `E` Chemie, `R` Belagerungsingenieure. Werkstatt nur noch Rammbock und Katapult. Der Computergegner baut höchstens eine Burg (650 Stein, fertige Kaserne und Wachtürme), holt dort Langbogenschützen und forscht Wehrpflicht, Tretkran, Baukunst nach den Forschungen der Armee.
**Korrekturen:** Niederlage zählt laufende und bezahlbare Ausbildung sowie Markt mit Reliquie (Bugliste 3 und 13); Mönche finden zum Bekehren einen Weg um Hindernisse; Reliquienträger weichen auf das nächste erreichbare Kloster aus; Reliquien fallen nie auf unerreichbares Land; Bekehrte fliehen nicht mehr vor den neuen Gefährten.
**Bilder (lokal, Qwen auf dem Mac):** fünf Symbole und acht Schussbilder `langbogenschuetze_schlag1` bis `8`, blau/rot. Gemalt über dem kleiner gesetzten Spielbild (Gruppe `schuetzen`, `hoehe` 780), damit der ganze Langbogen auf die Leinwand passt.
**Lokale KI:** FR1 bis FR5, KB1 bis KB6, SB1 bis SB3 mit `nemochonk-nano:latest`, zwei Agenten zugleich auf einem eigenen Ollama-Server (61,7 → zusammen 106,8 Token/s). Die große `RTSGameplayScreen.cs` darf der Agent nicht lesen, sonst vergisst er den Auftrag: Suchtexte und Signaturen gehören in den Auftrag. Bei fünf der 14 Aufträge war der abgelehnte Code richtig, der Fehler lag in der Abnahme (falsche Argumente, wacklige Prüfungen).
**Prüfung:** neu `BurgUniversitaetTests`, Gruppen `burg`, `universitaet`, `niederlage_nachschub`, `bekehren_weg`, `traeger_weg`, `reliquie_fall`, `flucht_bekehrt`; `dotnet test` 1201/1201. Neu `saat=N` für `tools/spielablauf`: feste Karten. Damit alle 100 Gruppen auf altem und neuem Stand verglichen, keine Verschlechterung. KI gegen KI, 36 Partien: 46 von 72 Seiten bauen eine Burg (vorher keine), meist um die 34. bis 45. Minute. Sparta gegen Normal auf 96 Karten: Sparta verliert 16-mal (vorher 17-mal). Fotos aus dem echten Spiel.
**Offen:** Das Heilen (`HealUnit`, `HandleHeal`) hat denselben Wegfehler wie vorher das Bekehren. Rote Gruppen mit `saat=100`, auch vor diesen Änderungen: Anlegen eines Schiffs, `sichtkontakt`, Holzfällerlager, Türen. Wehrturm/Bergfried und Einheiten im Gebäude sind nicht gebaut. Der Skript-Spieler in `tools/partie` läuft nur unter Windows.

**Parallel.For prüfen** (2026-12-20) — Nutzer: „es gibt viele stellen wo zwei for schleifen erstellt worden sind … kann man da Teilweise nicht auch Parallel.For verwenden. Prüfe das bei gelegenheit“, „ja nur dort wo es sinn macht“. 74 Doppelschleifen in Spiel und Regeln. Nicht in Frage kommen Zeichnen über den SpriteBatch, die Kartenerzeugung mit fester Saat und kleine Schleifen. Übrig bleiben gut zehn reine Rechnungen, zum Beispiel `BlurFog`, `UpdateGroundMemory`, `RegrowCrop`, `RoadDrawData`, `BakeShadowMask` und `AutumnOverlay`. Erst messen, was davon je Bild Zeit kostet, dann nur dort umbauen (lokale KI).

**Refactoring: Dateien über 250 Zeilen aufteilen** (2026-12-20) — Nutzer: „Klassen (bzw Dateien) mit mehr als 250 Zeilen sollten wenn möglich aufgeteilt werden“. Plan in `docs/Refactoring-Dateigroessen.md`, Teil 1 von drei Agenten der lokalen KI ausgearbeitet. **Umgesetzt:** das Werkzeug `tools/zerlegen` (von `nemochonk-nano`) Schritt 1, `spielablauf/Program.cs` von 12.107 auf 455 Zeilen, dazu 60 Dateien nach Thema, und Schritt 2, `RTSGameplayScreen.cs` von 11.084 auf 191 Zeilen, dazu 70 neue Teildateien; Builds, Tests, Ablaufgruppen und Fotos aus dem Spiel wie vorher. **Offen:** nach dem Commit Schritt 3 (`TileMap.cs`), 4 (Spielregeln), 1b (Tabelle statt `if`-Kette) und 1c (zwei Kommentare an der falschen Funktion). Weiter mit `tools/ollama-agent/vorbereitet/refactoring/LIESMICH.md`.

**Inselerweiterung der KI gebaut** (geplant 2026-12-20, umgesetzt 2026-12-23) — Nutzer: „bei den Vikinger ist ein hafen sehr wichtig um zu neuen resourcen zu kommen und den gegner zu finden“, „Nächstes die Inselerweiterung für die KI planen“. Plan in `docs/Plan-Inselerweiterung.md`: Sammeln über die Fähre, Wartende gelten als unterwegs, neuer Dienst `AiOutpost` (Expedition mit 4 Dorfbewohnern, Lager auf der nächsten erkundeten Insel, wenn die Heiminsel einen Rohstoff nicht mehr hat), reine Planung `OutpostPlanner` in AoE.Core; Aufträge IE1–IE5. **Fertig:** IE1–IE6, Gruppe `aussenposten` in `tools/spielablauf`. „Standard“ bleibt so stark wie jetzt (Nutzer: „Standard lassen wir mal so“).

**Ägypten mit Oasen wie die Wiking-Inseln geplant** (2026-12-20) — Nutzer: „Stellen wo es Wasser hat, gibt es Palmen“, „Stellen ums Wasser herum etwas grösser mit gras und Palmen, In der Wüsste dann Steine und Gold. Allerdings etwas weniger als bisher“. Plan in `docs/Plan-Aegypten-Oasen.md`: Oasen so viele wie Wiking-Inseln, grüner Rand 4 statt 2 Kacheln, Palmen nur an Oasen, Startoase, Stein und Gold nur in der Wüste und 25 % weniger (Ausgangswerte gemessen); Aufträge OA1–OA3, Abnahme `kartenpruefung oasen`. **Offen:** Freigabe und zwei Fragen an den Nutzer (Startoase, Anzahl der Oasen).

**Bugliste aus der Partie gegen „Standard“** (2026-12-20) — `errors/bugliste-2026-12-20.md`. Vorgabe des Nutzers: nur „This is Sparta“ darf so stark sein, Defense verteidigt nur. **Umgesetzt** von der lokalen KI (drei Agenten, Aufträge BL0a–BL5, F18a/b): Drossel je Stufe (höchstens 40/50/100 Dorfbewohner, frühester Aufstieg Defense 14/26/40, Standard 12/22/34 min, Sparta ohne), neue Einheiten nicht mehr in zugebauter Tasche (`SpawnSearch`), weitere Lager, wenn das alte keine Quelle mehr hat (höchstens 4 je Art, bis 40 Kacheln), Soll zählt die Warteschlange, Skript-Spieler kennt den Langbogenschützen, **Abriss** (F18: Entf/Rücktaste, Erstattung des nicht verbauten Teils, nie das Stadtzentrum). Abnahme: `dotnet test` 1232 grün, `spielablauf tasche abriss forschung` grün, `ai-pruefung stufen`: Defense greift nie an, Sparta gegen Normal jetzt klar überlegen (vorher umgekehrt). Nachgezogen BL6: eingereihte Soldaten zählen für den Aufstieg (sonst saß „Standard“ unter Druck in der Dunklen Zeit fest). Partien auf Ägypten (2×) und Wiking gespielt: keine Ausnahmen, Aufstieg von „Standard“ genau zu den Mindestzeiten. **Offen:** (9) die KI holt auf der Wiking-Karte keine Rohstoffe von anderen Inseln - Nutzer: „bei den Vikinger ist ein hafen sehr wichtig um zu neuen resourcen zu kommen und den gegner zu finden“; (10) „Standard“ verliert jetzt nach 20-24 min gegen den Skript-Spieler, Stärke zu entscheiden; (11) Skript-Spieler ohne Hafen; Werkzeugpunkte 6 und 7.

**Bugliste aus zwei Partien gegen die Spiel-KI abarbeiten** (2026-12-19) — 22 Punkte mit Beleg und Codestelle in `errors/bugliste-2026-12-19.md`, am Code noch nichts geändert. Zuerst: KI schichtet Sammler nie um und baut Felder, ohne freie zu zählen (1, 2), Niederlage trotz laufender Ausbildung (3), Herbst-Ruckeln (5).
**Neu dazu:** `tools/partie` (Skript spielt Seite 0 über die Schnittstelle) und `docs/KI-Partie.md` (wie man eine solche Partie startet und was zu beachten ist).

**Niederlage: Dead-End-Regel (0 Dorf + 0 Soldat + kein Nachschub)** (2026-12-19) — Nutzer, beim Zuschauen einer Partie gegen „This is Sparta": „Wenn es keine Dorfbewohner gibt und auch nicht mehr genug Nahrung um neuen auszubilden hat man das Spiel logischerweise verloren. Man kann ja nix mehr machen!" + „beachte aber, wenn ein Marktplatz vorhanden ist und andere Rohstoffe mit denen man wieder Essen tauschen kann, kann man auch wieder Dorfbewohner ausbilden."
**Davor:** verloren wurde nur ohne Stadtzentrum — ein Spiel mit 0 Dorfbewohnern, 0 Soldaten und 15 Nahrung lief so lange weiter, bis der Feind das (intakte) TC abriss; der Spieler konnte in der Zwischenzeit nichts mehr tun. **Jetzt:** `DefeatRule(units, buildings, ownerId, resources, market)` zählt zusätzlich die eigenen Dorfbewohner und Soldaten und prüft den Nachschub. Ein Spieler ist auch dann geschlagen, wenn weder Dorf noch Soldat lebt und kein neuer Dorfbewohner herstellbar ist — weder direkt (Nahrung < 25) noch über den Markt (kein fertiger Markt, oder nach Verkauf von ⌊Holz/100⌋ + ⌊Stein/100⌋ Los(n) reicht das Gold nicht für ein Los Nahrung). Damit endet eine Partie, in der wirklich nichts mehr zu tun ist, sofort.
**Code:** `RTSGameplayScreen.DefeatRule` (neue Parameter `ResourcePool`, `MarketPrices`), `CheckDefeat` übergibt `playerX.Resources` + `tileMap.Market`; `tools/spielablauf` Niederlage-Gruppe prüft den Dead-End-Zweig (Nahrung 0 ⇒ verloren, Nahrung wieder ⇒ weiter).
**Prüfung:** `dotnet build` (0 Fehler) · `dotnet test` 1173/1173 · `tools/spielablauf -- niederlage` (3 Karten grün, inkl. neuem Dead-End-Szenario).

**Kloster fertig: Bekehren, Reliquien, Forschungen im Spiel (F16, KL2 bis KL6)** (2026-12-19) — Nutzer: „kannst du damit weitermachen: … Bekehren/Reliquien sind Kernregeln mit Tests, aber noch nicht im Spiel eingebaut (UI, KI, Bilder folgen)“.
**Jetzt:** Linksklick mit Mönchen auf einen Feind bekehrt ihn (9 Kacheln, 4 bis 10 s, danach 30 s Erholung), auf eine Reliquie holt sie; der Träger geht von selbst ins nächste eigene Kloster, jede Reliquie bringt dort 30 Gold je Minute und fällt zu Boden, wenn Träger, Schiff oder Kloster verloren gehen. Forschungen `W` Glaube, `E` Heilkunde, `R` Heiligkeit. Der Mönch segnet beim Heilen und Bekehren und trägt die Reliquie im Arm; goldene Kreuze über dem Bekehrten, goldener Erholungsbalken, Reliquien auf der Minikarte, Infozeile für Kloster und Mönch. Der Computergegner baut in der Ritterzeit ein Kloster, bildet zwei Mönche aus (Sparta drei), holt Reliquien, danach begleiten sie die Armee. Spielstand und HTTP-Schnittstelle kennen alles, alte Stände laden ohne Reliquien.
**Code:** `RTSGameplayScreen.Bekehren.cs`, `.Reliquien.cs`, `.KlosterBilder.cs`, `Data/Relic.cs`, `TileMap.Reliquien.cs`, `src/AoE.Core/Ai/MonkCommander.cs`.
**Entscheidungen:** (1) Bekehrte bekommen den Forschungsstand des neuen Besitzers und zählen auch über die Bevölkerungsgrenze hinaus. (2) Von selbst bekehrt ein Mönch nur Soldaten, Dorfbewohner nur auf Befehl. (3) Reliquien kennt man wie Gras und Wege nur vom letzten Anblick (`TileMap.KnownRelics`): im Nebel verrät nichts, dass sie geholt wurden. (4) Soldaten wehren sich gegen einen bekehrenden Mönch schon aus 9 Kacheln, sonst stünde sein Opfer wehrlos da. (5) Statt eines Rings um das Ziel steigen goldene Kreuze auf. (6) Die Symbole Heilkunde und Heiligkeit sind aus vorhandenen Bildern zusammengesetzt, nicht gemalt.
**Prüfung:** Spielablauf-Gruppen `bekehren`, `reliquien`, `kloster_spielstand`, `kloster_ki`, `kloster_bild` (mit `kloster` je 8 Läufe auf 3 Karten grün; `kloster` wackelt nicht mehr, das Feld wird jetzt geebnet); 23 eingebaute Fehler, alle erkannt; `ai-pruefung -- kloster` (Normal gegen Sparta ab der Ritterzeit, 4 Karten: beide bauen, heilen, bekehren, sammeln); `MonkCommanderTests`, `ReliquienKarteTests`, `dotnet test` 1173/1173; Fotos der Szene.
**Offen:** Reliquien-Sieg (F9); KI-Mönche fahren nicht mit der Fähre; beim Bekehren erklingt nichts Eigenes. Vorbestehende Wackler, auch auf 0855012 gemessen: `hover` (Baum am Kartenrand), `forschung`, `kampfklang`, `reparatur`, `beschuss`, `sichtkontakt`; `update` ist dort fest rot (5 Zeilen). `ai-pruefung -- stufen … seed` wiederholt sich auf derselben Saat nicht.

**Gemaltes Bild für Sieg und Niederlage** (2026-12-19) — Nutzer: „Wenn jemand gewonnen hat, hätte ich noch gern ein generiertes Bild das es schön ilustriert“. Zwei Bilder lokal mit Qwen-Image (`bilder.json`: `endbild`, 1664×928, Stil wie das Menübild): `Backgrounds/sieg.png` (Feldherr und jubelndes Heer vor der eroberten Burg, Seed 61003) und `Backgrounds/niederlage.png` (zerrissenes blaues Banner vor dem brennenden Dorf, rote Banner auf dem Hügel, Seed 61021). `GameOverScreen` (Auftrag EB1, lokale KI) zeigt sie fensterfüllend und blendet in 1,5 s ein, Schrift in Menüschrift auf weichem Schatten; fehlt ein Bild, bleibt die alte Abdunklung. Dabei behoben: der Hinweis „Enter oder Klick“ versprach einen Klick, der nichts tat. Jetzt schließt ein Klick beim Loslassen, aber nur, wenn er nach dem Einblenden begonnen hat. Prüfgruppe `tools/spielablauf endbild`; beide Bildschirme im echten Fenster am Ende eines Spielstands gesehen, den Klick nur in der Prüfgruppe. Verworfen: drei Varianten „Siegeszug durchs Dorf“ (Uniformen aus dem 19. Jahrhundert) und zwei von drei Burgbildern (Himmel als eigenes Bild darübergesetzt).

**Partie über die HTTP-Schnittstelle, volle Bevölkerung, gefundene Fehler** (2026-12-18) — Nutzer: „kannst du die Seite eines Spielers übernemen und gegen die KI spielen … Gleichzeitig ob das game via API wie gewünscht steuerbar ist“, „auch mit maximaler Anzehl Dorfbewohner und Einheiten Testen“, „bitte auch die Wikinger Karte Testen“.
**Ergebnis:** durchspielbar. Ein Skript hat als Spieler 0 im echten Fenster bei doppeltem Tempo gegen „Normal“ gewonnen (21,4 Spielminuten, Aufstiege bei 4,0 / 8,9 / 16,6 min, Angriff ab 20,4 min); Siegbildschirm, Siegmusik, Protokoll ohne Fehler. Der Gegner hatte am Ende 85 Dorfbewohner, 2100 Nahrung, 2200 Holz, 210 Gold und keinen Soldaten. Danach bei dreifachem Tempo auch gegen „This is Sparta“ (18,0 min) und „Defense“ (20,2 min) gewonnen; beide hatten am Ende nur noch 1 und 2 Milizen.
**Wiking-Karte:** gegen „Normal“ in 21,3 min gewonnen: Hafen, Seeerkundung mit dem Transportschiff, acht Überfahrten mit fünf Schiffen, Sturm auf das Stadtzentrum. 950 erzeugte Karten in den drei wählbaren Größen: auf jeder Startinsel Holz, Stein und Gold. Der bekannte Wackler `HafenSchiffeTests.Kleine_Wiking_Startinseln…` (9 von 40 Läufen rot) betrifft nur die 32er-Testkarte (10 von 400 Karten), die im Menü nicht wählbar ist.
**Schnittstelle neu** (`AiApiServer`, `RTSGameplayScreen.Api.cs`, README „Über die Schnittstelle spielen“): vorher scheiterten schon die dokumentierten Beispiele an der Groß- und Kleinschreibung, jeder Befehl meldete Erfolg, und ohne Fensterfokus stand das Spiel. Jetzt: Befehle laufen im Spiel-Faden und melden das echte Ergebnis (200/400/409/503), dazu Soldaten, Angriff, Forschung, Markt, Gruppen, Befehlslisten, Kamera, Tempo (`--tempo n`), `/map`, `/place`, Gegner, Messwerte. Für die Wiking-Karte: Schiffe und Besatzung in `/state` (`ships`, `enemyShips`, `aboard`, `boarding`), Schalter `--land europa|aegypten|wiking`, und `/place` nennt nur Plätze, die ein Dorfbewohner zu Fuß erreicht.
**Gefundene und behobene Spielfehler:** (1) Ein fliehender Dorfbewohner, der stirbt, lief mit 0 Lebenspunkten ewig weiter (`UpdateFlee` setzte den Toten auf „läuft“). (2) Derselbe Angriffsbefehl noch einmal begann den Schlag von vorn: wer schnell klickte, machte keinen Schaden. (3) War der Standplatz neben dem Gegner versperrt, verwarf der Soldat den Angriff und stand untätig (`PathToAttack`). (4) Jeder Angreifer plante beim Laufen in jedem Bild einen ganzen Weg (93 % der Rechenzeit; 400 gegen 400 lief mit 1-2 Bildern je Sekunde) - jetzt erst prüfen, dann planen, höchstens alle 0,2 bis 0,34 s (`ReplanDue`). (5) Bei Überlast holte das Spiel bis zu 30 Schritte je Bild nach und blieb stehen - jetzt höchstens drei (`MaxElapsedTime`). (6) Die KI verteilte alle freien Dorfbewohner in einem Takt (200 Untätige: 2,5 s Stillstand) - jetzt höchstens 20 je Takt.
**Messung** (Rechenzeit je Schritt, Debug-Bau, `spielablauf -- leistung`, `VOLL_POP`): Schlacht 200 gegen 200 vorher 5,2, jetzt 0,9 ms; Alltag mit 400 je Seite vorher 17,7, jetzt rund 4-5 ms (Release rund 1 ms); im Fenster 400 gegen 400 vorher 1-2, jetzt 29-56 Bilder je Sekunde; 200 gegen 200 beim Marsch vorher 17-20, jetzt durchgehend 54-60 (je Seite zur Hälfte Dorfbewohner und Soldaten).
**Forschung des Computergegners:** 100 Partien Sparta gegen Normal (beide forschen, nur einer, keiner): kein Nachteil durch die Forschung erkennbar, die Regel bleibt.
**Lokale KI:** A1 bis A9 mit `qwen4:35b-a3b-mlx-8bit`; A2 (Server, rund 900 Zeilen) brauchte sieben Läufe, meist wegen ungenauer Namen im Auftrag. Einen Fehler aus A1 (Wertetyp mit `null` verglichen) fand die Abnahme.
**Prüfung:** neue Gruppen `api`, `apischiffe`, `standplatz`, `kampfbefehl`, `leistung`; `VieleUntaetigeTests`; `dotnet test` 1070/1070; `angriff`, `formation`, `kampfbild`, `verteidigung`, `zielen`, `schlag`, `schuss`, `jagd`, `raubflucht`, `hafen`, `konter`, `soldaten`, `kiforschung` grün.
**Offen:** Der Computergegner bleibt schwach: im Mittel Feudalzeit erst nach 22 Minuten (16 KI-Partien), am Ende Vorräte ohne Soldaten - er könnte überschüssige Nahrung und Holz am Markt verkaufen oder Speerkämpfer und Plänkler (ohne Gold) ausbilden. Auf der Wiking-Karte fällt KI gegen KI oft gar nichts: in 3 von 4 Partien über 60 Minuten kein Gebäude zerstört, obwohl Soldaten übersetzen, dabei bis zu 43 000 Rohstoffe gehortet (Europa und Ägypten: je 1 von 4). Startet das Spiel, während der Bildschirm schläft, bleibt das Fenster auch danach schwarz. Mehr als zwei Parteien gibt es nicht (siehe „Spielmodi“ unten).

**Computergegner forscht, übrige Aufstiegslinien, fehlende Bilder (F2, F14)** (2026-12-18) — Nutzer: „punkt 1 würde ich gerne noch die Fehlenden Bildern generieren. Also alles in Punkt 1 ohne Gesperrte Einheiten Anzeige“.
**Jetzt:** Die KI forscht ab der Feudalzeit (`ResearchChoice`: erst Wirtschaft, dann die Forschung, die den meisten eigenen Soldaten hilft, Rücklage für den nächsten Aufstieg) und baut dafür Schmiede und Universität. Neu sind Pikenier, Hellebardier, Leichte Kavallerie, Kavalier, Paladin und der Schwere Armbrustschütze (50 statt 40 LP, weil die Ritterzeit-Stufe die 40 schon hat) samt Bildern; Plänkler und Elite-Plänkler werfen sichtbar.
**Prüfung:** Gruppen `kiforschung`, `einheitenlinien`, `schuetzenlinie`; `ForschungKiTests`, `UnitLinesTests`. `forschung` wackelt weiterhin, auch ohne diese Änderungen (je 15 Läufe: 7 rot vorher, 8 jetzt).
**Offen:** Husar (keine Bilder), gesperrte Einheiten grau in der Leiste (zurückgestellt), Schussbilder für den Langbogenschützen.

**Schützen-Linien: Armbrustschütze und Elite-Plänkler (F14, Teil 2)** (2026-12-18) — Nutzer: „gut das ist der weg für die Miliz. Wie sieht das aus führ die Bogenschützen“ → Vorschlag Ritterzeit-Stufen plus Schussbilder → „ja“.
**Jetzt:** im Schießstand ab der Ritterzeit, zwei unabhängige Forschungen: `E` Armbrustschütze (175 Nahrung + 100 Gold, 35 s; 40 LP / 5 Angriff / Reichweite 5 / Sicht 6 statt 30/4/4/5) und `R` Elite-Plänkler (230 Holz + 130 Gold, 50 s; 40/3/5/6 statt 30/2/4/5, dazu Angriff gegen Schützen und Rüstung gegen Pfeile je +1). Kosten, Dauer und Werte aus den Daten des aoe2techtree (AoE II DE), nur die Lebenspunkte sind höher: 40 statt 35 (Nutzer: „statt 35 würde ich da 40 LP machen jeweils“). `MilitiaLine` ist jetzt `UnitLine` (`Militia`, `Archer`, `Skirmisher`), im Spiel genügt je Linie eine Zeile in `UnitLines` (`RTSGameplayScreen.Einheitenlinien.cs`).
**Bilder (lokal, Qwen auf dem Mac):** acht Schussbilder `armbrustschuetze_schlag1` bis `8`, blau/rot, 175×191, samt mgcb; das Symbol neu gemalt, weil das alte eher einen Bogen zeigte. Die Rohbilder vom Windows-Rechner fehlen auf dem Mac, deshalb ist über dem vergrößerten Spielbild gemalt (Gruppe `schuetzen` in `bilder.json`, Vorlage aus `jahreszeiten_vorlagen.py schuetzen`): Kopf, Köcher und Beine blieben stehen. `schlag.py` kann dafür je Phase ein anderes Standbild (`bild`: Armbrust ohne Bolzen), Rückstoß (`versatz`) und einen festen `zuschnitt`.
**Lokale KI:** SL0 (`schlag.py`, 96 s), SL1 (Kern, 20 s) und SL2 (Spiel, 11 s) mit `qwen4:35b-a3b-mlx-8bit`. SL2 brauchte drei Läufe mit demselben Auftrag, die Ablehnungen kamen von zwei Fehlern in der eigenen Abnahme (falscher Name des Wachturms im Test). SL3 (40 statt 35 LP, 5 s) einmal abgelehnt, weil der bekannte Wackler `HafenSchiffeTests.Kleine_Wiking_Startinseln…` rot war (auf HEAD 11 von 60 Läufen).
**Prüfung:** neu `ArcherLineTests` und Spielablauf-Gruppe `schuetzenlinie` (12 Läufe auf je 3 Karten grün), `checks/sl0_schlag.py` (ohne neue Angaben Pixel für Pixel wie vorher) · `dotnet test` 1015/1015 · `milizlinie`, `soldaten`, `konter`, `konterki`, `typauswahl`, `warteschlange`, `schuss`, `schlag`, `laden`, `speichern`, `werkstatt`, `hafen`, `fischerboot`, `kloster` grün · neun Gegenproben mit eingebauten Fehlern, alle erkannt · im echten Spiel fotografiert: beide Farben, beide Richtungen, Leiste mit den neuen Symbolen.
**Offen** (Forschung der KI, Wurfbilder und der Schwere Armbrustschütze sind erledigt, siehe oben): der Langbogenschütze bleibt für die Burg der Briten zurückgestellt.

**Miliz-Linie: Krieger, Schwertkämpfer, Langschwertkämpfer (F14, Teil 1)** (2026-12-18) — Frage: „Miliz und Speerkämpfer kann man die in der selben Epoche ausbilden?“ → Bestandsaufnahme: die Startzeitalter stimmen (Miliz Dunkle Zeit, Speerkämpfer Feudalzeit), aber die Miliz blieb bis zur Imperialzeit dieselbe → „In AoE II wird sie in der Feudalzeit zum Krieger und später zum Schwertkämpfer ... das würde ich auch gerne ähnlich machen“.
**Jetzt:** Taste `E` in der Kaserne forscht die nächste Stufe, Kosten und Dauer nach AoE II: Krieger (Feudalzeit, 100 Nahrung + 40 Gold, 40 s, 45 LP / 6 Angriff), Schwertkämpfer (Ritterzeit, 200 + 65, 45 s, 55/9), Langschwertkämpfer (Imperialzeit, 300 + 100, 75 s, 60/11); die Miliz hat 40/4. Neu `TechRules.PrerequisiteOf` - `TechProgress.CanStart` verlangt den Vorgänger. Die Einheit bleibt `UnitType.Militia`; `MilitiaLine.StageOf` liest die Stufe aus dem Forschungsstand ihres Spielers, danach richten sich Bild (`FigureOf`, Schlüssel jetzt Einheit + Stufe + Spieler), Name (`UnitName`) und Symbol. Alte Spielstände laden unverändert, geladene Einheiten bekommen ihre Stufe über `TechEffects.ApplyAll`.
**Entscheidungen:** (1) Der Schlag gegen Reiter bleibt in jeder Stufe bei 14 (Speerkämpfer 16): der Schadensrechner zählt den Grundangriff gegen Reiter doppelt, sonst träfe schon der Krieger Reiter härter als der Speer; der Ritter schlägt jede Stufe im Zweikampf (Nutzer 2026-10-18). (2) Bilder und Symbole von Miliz und Krieger sind getauscht: `krieger_*` (Fell, Mütze) sieht schwächer aus als `miliz_*` (Helm, Brustpanzer), der Aufstieg hätte wie ein Abstieg ausgesehen.
**Lokale KI:** ML1 (Kern, 19 s) und ML2 (Spiel, 20 s) mit `qwen4:35b-a3b-mlx-8bit`. Beide brauchten einen zweiten Lauf, beide Male lag es an der Vorgabe bzw. Abnahme: ML1 an einer missverständlichen Angabe zu `CurrentHp`, ML2 an einer Prüfung, die ein Angriff auf die Testmiliz störte, und an der wackelnden Gruppe `forschung`.
**Prüfung:** neu `MilitiaLineTests` und Spielablauf-Gruppe `milizlinie` (3 Karten) · `dotnet test` 999/999 · `soldaten`, `konter`, `konterki`, `typauswahl`, `warteschlange`, `werkstatt`, `laden`, `speichern` grün · fünf Gegenproben mit eingebauten Fehlern, alle erkannt · echtes Spiel 25 s gestartet, alle Miliz-Bilder geladen. Nicht geprüft: das Bild im laufenden Gefecht.
**Offen** (der Computergegner forscht inzwischen, siehe oben): gesperrte Einheiten sind in der Leiste unsichtbar statt grau mit „Erst ab der …“; `forschung` wackelt unabhängig davon (je 40 Läufe: vorher 17 rot, jetzt 21, gleiche Fehlerarten - Testeinheiten sterben vor der Forschung).

**Testkorrektur für die KI-Verteidigung und den Kräftevergleich** (2026-12-18): Die sechs roten Unit-Tests waren behoben; drei veraltete Dorfbewohner-Tests erwarteten noch Angriffsbefehle, obwohl die KI Dorfbewohner bewusst nicht zum Kämpfen schickt. Die Armeetests wurden an die neue Stärke- und Heimverteidigungslogik angepasst. In `ArmyCommander` zählt der Kräftevergleich nun auch bewehrte Gebäude und Feinde im Feuer der Turmleine mit, damit die Leine die reale Abwehr nicht künstlich verkleinert. Neu ist `ArmyCommanderStaerkeTests`; die Szenarien mit Zusatzgebäuden liegen außerhalb des Heimverteidigungsradius. Verifiziert: `dotnet test AgeOfEvolutions.slnx --nologo` 976/976 grün, Solution-Build 0 Fehler und 0 Warnungen, `git diff --check` ohne Befund. Commit und Release bleiben beim Nutzer.

**Die KI bildet Speerkämpfer, Plänkler und Ritter aus (F2)** (2026-12-17) — Nutzer: „ok, mach weiter“ (offener F2-Punkt: die KI bildet die Konter-Einheiten nicht aus).
**Jetzt:** `EconomyAi` merkt sich das zuletzt gesehene feindliche Heer (`_seen`, ein `EnemyPicture` aus `VisibleEnemies()` ohne Dorfbewohner und Gebäude; ohne Soldaten im Blick gilt das alte Bild weiter). Jeder Ausbildungswunsch geht über `CounterChoice.For` (neu, `src/AoE.Core/Ai/CounterChoice.cs`): Miliz → Speerkämpfer ab der Feudalzeit, wenn mindestens 2 Reiter und ein Drittel des Bilds Reiter sind; Bogenschütze → Plänkler ebenso bei Schützen; Späher → Ritter ab der Ritterzeit, wenn 60 Nahrung und 75 Gold da sind. Die Rollen und Anteile der Stufen bleiben. `UnitKind` hat dafür `Skirmisher` und `Knight` (nur als Wunsch; im Lagebild zählen sie als Archer/Cavalry), `AiBridge.TrainSoldier` setzt sie auf `UnitType.Skirmisher` und `UnitType.Cavalry`. Normal bildet nur in der Kaserne aus (den Schießstand nur ohne Kaserne) und hat keinen Stall - dort wirkt praktisch nur der Speerkämpfer.
**Lokale KI:** KI1 (Regel, neue Datei aus dem Vertrag) 53 s, KI2 (9 vorgegebene Ersetzungen in `EconomyAi` und `AiBridge`) 27 s, beide mit `qwen4:35b-a3b-mlx-8bit` beim ersten Versuch angenommen; Diffs genau wie vorgegeben.
**Prüfung:** neu `CounterChoiceTests`, `KonterKiTests` (Normal und Sparta, Feudal und Ritterzeit, Gedächtnis, Gold knapp, Miliz-Rückfall) und Spielablauf-Gruppe `konterki` (echte Brücke; die KI sieht drei Ritter des Spielers und bildet Speerkämpfer, ohne Reiter Milizen), vorher an genau diesen Stellen rot · `dotnet test` 974/974 · `konterki`, `konter`, `soldaten`, `markt`, `verteidigung`, `warteschlange`, `werkstatt`, `formation`, `autoantwort`, `sichtkontakt` grün · `tools/ai-pruefung stufen 30 sparta karten 2 seed 100` neu und auf HEAD: gleiche Bilanz (Normal greift in beiden nicht selbst an); die Partien sind auch auf HEAD mit gleicher Saat nicht wiederholbar (zwei Läufe gehen ab Minute 2 auseinander), ein Stärkevergleich mit 2 Spielen ist daher Rauschen. In diesen Partien kam kein Konter zum Zug: Normal zeigt nur Milizen, Spartas Heer hat knapp unter einem Drittel Reiter. Nicht im laufenden Spiel angesehen.
**Offen:** `kloster` wackelt auch auf HEAD (je 3 Läufe: neu 0/2/4, HEAD 0/5/0 Verstöße - mal heilt der Mönch den 14 Kacheln entfernten Bogenschützen nach Klick nicht, mal folgt er der weggehenden Miliz nicht); `_seen` wird nicht gespeichert, nach dem Laden kontert die KI erst wieder, wenn sie Soldaten sieht; die Anteile richten sich nicht nach dem Gegner (F2: „KI stellt ihre Wellen nach dem zusammen, was sie vom Gegner sieht“).

**Wildschwein halb so widerstandsfähig** (2026-12-17) — Nutzer: „die Wildschweine sind übrigens zu stark. Hier sollten sie nur halb so resistent gegen angriffe sein“.
**Jetzt:** `MapSettings.BoarHealth` 30 statt 60 (Rüstung hat das Wildschwein keine, also halbe Lebenspunkte = halb so viele Treffer); Biss (5, bei Dorfbewohnern höchstens 1), Verfolgung und 300 Nahrung bleiben. `SaveGameMapper.Restore` begrenzt die Lebenspunkte geladener Tiere auf `PredatorMaxHealth` ihrer Art - alte Spielstände mit 60er-Wildschweinen laden sie mit 30, verwundete behalten ihre.
**Lokale KI:** WS1 mit `qwen4:35b-a3b-mlx-8bit`, 18 s, 4 Züge, beim ersten Versuch angenommen; Diff genau wie vorgegeben.
**Prüfung:** neu `WildschweinStaerkeTests` (30 auf jeder Karte und Größe, 10 Dorfbewohner-Schläge, alter Spielstand 60 → 30, verwundet 12 bleibt, Wolf unberührt) und in der Gruppe `jagd` „Wildschwein allein erlegt“, beide vorher rot (60 LP, 20 Schläge) · `dotnet test` 958/958 · `jagd`, `raubtiere`, `raubflucht`, `wild` zweimal auf je 3 Karten grün: 10 Schläge in 22 s, Jäger behält 14/25 LP. Nicht im laufenden Spiel angesehen.

**Konter-Einheiten: Speerkämpfer, Plänkler, Ritter (F2)** (2026-12-17) — Frage „was ist noch offen?“ → Vorschlag F2, weil die Bilder schon da waren → „ja“.
**Jetzt:** Taste `W` bildet in der Kaserne den Speerkämpfer (35 Nahrung + 25 Holz, 22 s), im Schießstand den Plänkler (25 Nahrung + 35 Holz, 22 s), beide ab der Feudalzeit, und im Stall ab der Ritterzeit den Ritter (60 Nahrung + 75 Gold, 30 s) aus; `Q` bleibt Miliz, Bogenschütze, Späher. Drei Einträge in `Products`, `NameIcons` und `SoldierSprites` (Ritter Maßstab 1,4; Speer und Ritter mit Stoß-/Schlagbildern, der Plänkler wirft aus dem Stand). Kampfwerte unverändert aus AoE.Core, wie 2026-10-18 abgestimmt (ein Ritter schlägt einen Speerkämpfer allein; Speer trifft den Ritter mit 16 je Stoß, die Miliz mit 14).
**Lokale KI:** KO1 mit `qwen4:35b-a3b-mlx-8bit`, 94 s, 6 Züge, beim ersten Versuch angenommen (ein Fehlgriff mit leerem Pfad wurde von der Freigabeliste abgewiesen); Diff genau die 12 verlangten Zeilen. Claude: Prüfgruppe `konter` (`tools/spielablauf/Konter.cs`), `checks/ko1_konter.py`, Aufgabe, Durchsicht.
**Prüfung:** Abnahme vorher rot (54 Verstöße: Tasten, Kosten, Bilder, Symbole; die Kämpfe schon grün) · Build 0 Fehler · `dotnet test` 955/955 · `konter` auf 9 Karten grün (Plänkler schlägt Bogenschützen mit 26/30 LP, Ritter schlägt Bogenschützen und Miliz, drei Speere fällen den Ritter in 7 s ohne Verlust, vorher gesperrt, Laden) - ein früher Fehlschlag kam von gegnerischen Dorfbewohnern neben dem Kampfplatz, die Prüfung räumt ihn jetzt leer · 24 Nachbargruppen grün bis auf drei, die schon vorher wackeln, gemessen im Vergleich HEAD gegen HEAD+KO1: `kampfklang` je 4 von 6 Läufen rot, `speichern` je 3 von 8, `forschung` auch auf HEAD rot (Schmiedekunst, Doppelaxt). Nicht geprüft: das Bild im laufenden Spiel.
**Offen:** die KI bildet die drei nicht aus (`AiBridge` setzt `UnitKind.Cavalry` auf den Späher); die wackelnden Gruppen `kampfklang`, `speichern`, `forschung` haben keine Ursache gefunden bekommen.

**Mönche im Kloster heilen (F16, Teil 1)** (2026-12-17) — Frage: „haben alle gebäude bis auf Weltwunder auch einen Sinn. Zum Beispiel kloster haben mönche die Heilen, oder Schmide das Pfeile weiterentwickeln kann“ → Bestandsaufnahme: nur Kloster und Wunder ohne Wirkung (Universität, Burg, Stall dünn) → „ja“ zum Heilen. Dazu: „für Programmieraufgaben bitte immer lokale ki verwenden. Du überwachst dann nur!“ (Modelle: `qwen4:35b-a3b-mlx-8bit` oder `qwen3.8:27b-q8_0`).
**Jetzt:** Kloster Taste Q ab der Ritterzeit: Mönch (100 Gold, 51 s; Kern `Monk`, 30 HP, kein Angriff). Regeln in `src/AoE.Core/Combat/HealRules.cs`: Reichweite 4 Kacheln, 1 LP/s (mehrere Mönche addieren sich), untätige Mönche suchen bis 6 Kacheln im Takt von 1 s; nur eigene, lebende, verwundete Einheiten, nicht sich selbst, keine Belagerungsgeräte, Schiffe, Gebäude. Spiel: `RTSGameplayScreen.Kloster.cs` (HealUnit, HealStandPoint 2 Kacheln vor dem Patienten, HandleHeal, AutoHeal, grüne aufsteigende Kreuze über dem Patienten), Zustand `UnitState.Healing`, `Unit.HealTarget`/`HealCarry`, Blick zum Patienten. Mit ausgewählten Mönchen ist der Linksklick auf eine eigene Verwundete ein Heilauftrag statt der Auswahl (wie das Transportschiff, B2); jeder Befehl über IssueCommand beendet das Heilen; der Mönch folgt dem Patienten. Spielstand: `UnitSave.HealTarget` (Index wie UnitTarget). Bilder: vorhandene `Einheiten/moench` (Stand + 8 Lauf; die 2 Schlagbilder bleiben ungenutzt), `Icons/moench`.
**Lokale KI:** Verträge, Tests, Prüfgruppe und Einbindung von Claude (die Einbindung noch vor der Anweisung „immer lokale KI“); die Rümpfe von `qwen3.8:27b-q8_0` über `tools/ollama-agent`: MO1 (HealRules, 39 s) und MO2 (HandleHeal, AutoHeal, 37 s), beide auf Anhieb angenommen. Auf dem Mac fehlt `py` für die Abnahmen: beim Aufruf ein Shim `py` → `python3` vorn in den PATH.
**Prüfung:** Abnahmen zuerst gegen die leeren Rümpfe rot (26 Tests, Gruppe `kloster` mit NotImplementedException) · Build DesktopGL 0 Fehler, 0 Warnungen · `dotnet test` 955/955 (neu `HealRulesTests`, 26) · neue Spielablauf-Gruppe `kloster` auf 3 Karten grün (Ausbildung 51 s, von selbst +10 LP in 10 s, Klick auf eine Miliz 10 Kacheln weg: nach 7 s am Patienten, folgt ihr 7 Kacheln, Rammbock/Gegner/sich selbst bleiben, Laufbefehl beendet, Laden mitten im Heilen, kämpft nicht) · 21 Nachbargruppen grün (soldaten, werkstatt, linksklick, zielen, verteidigung, sichtkontakt, kampfbild, formation, typauswahl, hover, speichern, fischerboot, hafen, schiffsklick, flucht, angriff, reparatur, raubtiere, warteschlange, leiste, auswahl) · Strukturprüfungen: dieselben 48 alten rot wie auf HEAD, neu `mo2_kloster.py` grün. Nicht geprüft: das Bild im laufenden Spiel (Kreuze, Mönchsfigur).
**Offen** (inzwischen erledigt, siehe oben): Bekehren und Glaube, Reliquien (F16), die KI bildet keine Mönche aus.

**FX Lautstärke wirkt jetzt, Musik getrennt** (2026-12-16) — Meldung: „Die Sound (nicht die Musik) lässt sich zwar im Menü umstellen, hat aber scheinbar keine Wirkung“, dann: „Musik im Spiel hat eine eigene Einstellung … Du musst unter Lautstärke das ändern. Und umbenennen in FX Lautstärke“ und „Lautstärke FX ist dann das Maximum der Lautstärke für Geräusche die Dorfbewohner und Soldaten etc machen. Musik ändert nur die Musiklautstärke“.
**Ursachen:** (1) Das Spiel las „Lautstärke“ und „Musik im Spiel“ nur beim Laden (`ApplyStoredGameSettings`), über Pause → Einstellungen geändert, wirkte nichts bis zum nächsten Spiel. (2) Die Musik hing an der Lautstärke: die Menümusik ganz (`MenuMusic.Volume(SoundVolume, …)`), die Spielmusik als Faktor (`GameVolume(SoundVolume, MusicVolume, …)`) - im Menü änderte die Lautstärke hörbar nur die Musik. (3) Menüklick und Angriffswarnung spielten immer voll.
**Jetzt:** Option „FX Lautstärke“ (Feld bleibt `SoundVolume`, gespeicherte Einstellungen gelten; englisch „FX Volume“) = Maximum aller Geräusche: Weltgeräusche `MasterVolume` (mal Lage und Zoom, beide höchstens 1), Menüklick `SoundBoard.EffectVolume`, Angriffswarnung genau die FX Lautstärke; beim Umstellen eine Hörprobe in den Einstellungen. Musik: `MenuMusic.Volume(fade)` fest auf `LEVEL` 0,36 (= vorher bei der Standardeinstellung 60 % × 0,6, mit Standardwerten klingt alles wie bisher), Spielmusik `GameVolume(MusicVolume, fade)` allein nach „Musik im Spiel“. `RTSGameplayScreen.FollowVolumeSettings` übernimmt beide Werte in jedem Bild über den gemerkten Einstellungsdienst, vor `IsActive` - also auch unter Pause und Einstellungen. Alle anderen Einstellungen gelten weiter ab dem nächsten Spiel.
**Prüfung:** Build DesktopGL 0 Fehler, 0 Warnungen · `dotnet test` 926/926 (`MenuMusicTests` auf den festen Pegel umgestellt, `LautstaerkeTests` für den Klick) · neue Spielablauf-Gruppe `lautstaerke`: FX 0-100 % sofort in den Weltgeräuschen, Musik bleibt dabei gleich, „Musik im Spiel“ 0-100 % sofort in der Musik, Geräusche bleiben, Lage und Zoom nie über 1, ohne Dienst unverändert, im IL von Update vor `IsActive`; Mutanten (Aufruf nach `IsActive`, MasterVolume nicht gesetzt, Musik an FX gekoppelt) gefangen · `menue` (Optionsname „FX Lautstärke“), `klangbrett zoomklang angriffsort kampfklang` grün, `arbeitsklang` wackelt im Testaufbau (Holzfäller kämpft, auch auf HEAD rot) · `checks/mm_menumusik.py einbindung` an den festen Pegel angepasst und grün. **Offen:** gehört hat es niemand - Hörprobe und Pegel im Spiel prüfen; die Menümusik hat keinen eigenen Regler mehr.

**Fischerboot, Sandsorten, Winter-Arbeitsbilder** (2026-12-16) — Wunsch: „wurden die fischer boote schon realisiert“ (nein: nur Dorfbewohner angelten vom Ufer), „kannst du sonst noch die restlichen fehlenden bilder generieren“, dann „bitte dann gleich Einbauen und Testen“.
**Fischerboot:** neue Einheit `FishingBoat` (Kern `src/AoE.Core/Entities/UnitTypes.cs`: 60 HP, kein Angriff, Tempo 1,4, Sicht 5, Schiffsklasse; Traglast 15, fängt 1,5-mal so schnell wie ein Dorfbewohner, also 15 Fisch in 30 s). `GatherJob` hat jetzt eine Traglast je Auftrag (`Capacity`, Konstruktor und `FromState` mit `capacity`, Standard 10) - der Spielstand bleibt gleich, beim Laden folgt sie aus dem Typ (`CoreUnits.CarryCapacity`). Am Hafen Taste E (75 Holz, 40 s, ab der Dunklen Zeit). Eigene Sammelwelt `Data/BoatGatherWorld.cs`: nur Fischkacheln im selben Gewässer (Suche 16 Kacheln), Abgabe nur am eigenen fertigen Hafen auf einer befahrbaren Randkachel. `RTSGameplayScreen.Fischerboote.cs`: Fahrt mit `FindShipPath`, Fangplatz auf oder neben dem Schwarm (frei bevorzugt), nach leerem Schwarm der nächste; frisch ausgebildet fährt es selbst zum nächsten Schwarm; Linksklick mit Boot auf einen erkundeten Schwarm schickt es dorthin (`CommandShips`, der Fang an Bord bleibt). KI (`AiFerry`): nach den Transportschiffen bis zu 3 Fischerboote, wenn vom Hafen aus Fisch erreichbar ist; untätige Boote schickt sie alle 5 s fischen. Bilder: `Einheiten/fischerboot_blau/_rot` (Seed 13021), `Icons/fischerboot` (13231).
**Sandsorten:** `Boden/sand_duene` (Seed 13311) und `Boden/sand_kies` (13322) mischt `Boden.fx` fleckweise in den Sand (`SandVariety`, `DuneTexture`, `GravelTexture`): von den Bildern zählt nur die Zeichnung (geteilt durch ihre mittlere Farbe), die Farbe bleibt die des Sandbilds; Ränder mit mittlerem und feinem Rauschen ausgefranst. Fehlt eines der Bilder, bleibt der Sand wie vorher. ps_3_0 übersetzt noch.
**Winter-Arbeitsbilder:** alle 168 Rohbilder der Gruppe `jz_winterkleidung_arbeit` gemalt und freigestellt, übernommen (`_winter_blau`/`_winter_rot`, 336 Dateien) und in der mgcb. **Im Spiel noch unsichtbar:** `WinterClothes` zieht eine Figur erst um, wenn auch Stand- und Gehbilder im Winterkleid da sind - die brauchen die Rohbilder vom Windows-Rechner.
**Nebenbei:** `tools/spielablauf` baute seit a807c01 nicht (CS8803: `SpeicherEinstellungen` stand als Typ zwischen den Anweisungen) - jetzt eigene Datei `SpeicherEinstellungen.cs`.
**Prüfung:** Build DesktopGL 0 Fehler, 0 Warnungen (336 Winterbilder übersetzt, alle so groß wie ihr Sommerbild); WindowsDX-Code 0 Fehler, `Boden.fx` für Windows (ps_4_0, jetzt 12 Texturen) dort noch zu prüfen · Startprobe `--rts` ohne neue Warnung · `dotnet test` 926/926 (neu `FischerbootTests`, 8) · neue Spielablauf-Gruppe `fischerboot` (Wiking-Testkarte: Taste und Kosten, 40 s Ausbildung, selbst zum Fisch, Linksklick auf einen Schwarm 6-9 Kacheln weg, nie an Land, 15 Fisch in rund 30 s, Abgabe genau 15 am Hafen, zurück zum Schwarm, Speichern/Laden mit Traglast 15, nächster Schwarm, Landklick löscht den Auftrag, KI bildet aus und bringt Nahrung) in 15 Läufen grün; Mutanten (kein schnelleres Fangen, Traglast 10, kein Auslaufen nach der Ausbildung) gefangen. Alle 84 Gruppen neu gegen HEAD: rot nur Wackler, die auf HEAD genauso fallen (`anlegen`, `tuer`, `bauen`, `kampfklang`, `land`, `update`, `updatehilfen`; `reparatur` einmal im Parallellauf, danach 3 von 3 grün). `speichern` wackelt auf beiden Ständen: Nach dem Laden laufen die Holzfäller manchmal anders als im Original. Ohne festen Seed war HEAD in 6 von 45 Läufen rot, neu in 14 von 44 (im letzten Durchgang 2 zu 3 von 15). Mit festem `TileMap.TestSeed` verhalten sich beide auf 40 Karten Lauf für Lauf gleich, nur Seed 17 ist auf beiden rot (je 12 Verstöße). Direkt nach dem Laden stimmen alle Einheiten überein. Vermutete Ursache: Die Karte bekommt beim Laden einen neuen Zufallsgenerator (Schafe, Wild) - offen.. Fotos aus einer Scratchpad-Kopie: drei Boote fischen vor dem Hafen (Traglast 11/15, +45 Nahrung), Ägypten mit und ohne Dünen und Kies.

**README-Bilder und deutsche Menütexte** (2026-12-13) — Wunsch: „das readme mit den Bildern aktualisieren. Da hier die Jahreszeiten nicht zu sehen sind“ und „Unter Einstellung steht noch settings. Hier bitte alles auf Deutsch.“ Neu `docs/bilder/jahreszeiten.jpg` (dieselbe Siedlung in allen vier Jahreszeiten, im Spiel aufgenommen mit Foto-Patch in einer Scratchpad-Kopie), `hauptmenue.jpg` neu (Anzeige statt KI); README-Texte zu Jahreszeiten, ziehendem Nebel, Musik im Spiel und KI unter „Einstellungen“. Einstellungen, Ja/Nein-Fenster und Ladebildschirm deutsch statt der englischen Vorlagentexte. Danach („im readme nach dem Menü das Bild zu einem Herbst Bild austauschen“): `spielszene.jpg` neu als Herbstszene (Langhaus ausgewählt und bildet aus, Ernte an der Mühle, Haus im Bau, Gold, Laub, Rehe, Bären, Wildschweine, Wolf), Bildunterschrift neu.
**Als Nächstes:** Sprachwahl im Hauptmenü (Deutsch Standard, Englisch) - Wunsch „Im Hauptfenster sollte die Sprache auswählbar angezeigt werden. Deutsch (default) und Englisch“; geplant: Übersetzungstabelle mit Deutsch als Schlüssel (`Lang.T`), rund 230 Textstellen, Namen erst bei der Anzeige übersetzen (sie sind auch Kennungen, z. B. `b.Type == "Mühle"`).

**Menü umgebaut, Musik im Spiel** (2026-12-13) — Wunsch: „KI in die Einstellungen verschieben. Kamera pan, Verbands Abstand und Kampfabstand kannst du rausnehmen (auf 0.5 lassen). Display Mode … direkt im Hauptmenu. Dann … Neben Lautstärke, Musiklautstärke einfügen. Ich würde gerne die Menü Musik (solange die andere Musik nicht vertig ist) auch im Spiel laufen lassen. Aber per default mit 50% der Menü Lautstärke.“
**Umgesetzt:** Hauptmenü: Neues Spiel, Karte, Land, Anzeige (Vollbild/Fenster, zeigt den echten Zustand und merkt ihn), Spiel laden, Einstellungen, Beenden (+ Update). Einstellungen: Lautstärke, Musik im Spiel (Prozent der Menümusik, Standard 50), KI, Startkapital, Bevölkerungsgrenze, Einheiten-Tempo, Sammeln, Produktion, Jahreszeiten. Kampf- und Verbands-Abstand fest 0,5 Kachel, Kamera fest 800 px/s; die drei Felder sind aus den Einstellungen entfernt (alte Dateien laden trotzdem). Im Spiel startet `RTSGameplayScreen` das Haupt-Thema neu, blendet in 3 s ein und mit dem Verlassen aus (`MenuMusic.GameVolume`).
**Prüfung:** xUnit 886/886 (neu: GameVolume, Standard 50 und alte Einstellungsdatei); spielablauf `menue update` grün (Hauptmenü-Positionen, Anzeigeeintrag, Einstellungsseite mit Musik und KI); Start mit `--rts`: Log „Menümusik: Sounds/MainTheme läuft“.
**Als Nächstes:** eigene Spielmusik je Karte und Zeitalter (docs/Musikliste.md) ersetzt das Haupt-Thema im Spiel.

**Nebel des Krieges als ziehender Nebel** (2026-12-13) — Wunsch: „Der "Nebel des Krieges" oder halt der Teil der Grossen Karte der Schwarz ist, können wir den Teil als animierten Nebel darstellen?“ Danach: „nein ich dachte wirklich an animierten Nebel. Dieser ist Statisch“, „der Nebel ist normalerweise heller“, „sieht irgendwie nicht wirklich Voluminös aus“, „eventuell sollte es etwas mehr nach rauch ausshen“ → Rauchschleier probiert, „nein das sieht schlechter aus“ → zurück zur Fassung mit Volumen.
**Umgesetzt:** `Content/Effects/Nebel.fx` (in der mgcb) über der Nebelmaske in `DrawFog`: nie Entdecktes deckend unter hellem Nebel aus drei weichen Schichten, die verschieden schnell mit dem Wind ziehen (0,4 bis 0,8 Kacheln je s - „30% langsamer“; Schwaden 1,7-mal so groß und weich - „Nebel grösser und weicher“, dann „leicht verkleinern“, „noch etwas weicher“: Rauschen weichgezeichnet, Licht, Fetzen und Kante sanfter: eigenes Rauschen nur aus groben Oktaven, sanfteres Licht; `TEMPO` und `GROESSE` im Shader) und dabei die Form ändern; die Dichte als Höhe beleuchtet (Licht oben links, Täler dunkler), helle Fetzen obenauf mit Schatten, die Nebelbank wirft Schatten aufs sichtbare Land, die Kante franst aus und zieht mit. Bekanntes, nicht Sichtbares bleibt um `FOG_DARKEN` (0,43) abgedunkelt, darüber treiben dünne Fetzen. Die Maske hat jetzt zwei Kanäle (r nie entdeckt, g nicht sichtbar); ohne den Shader zeichnet `DrawFog` das Schwarz wie früher.
**Prüfung:** DesktopGL-Build ohne Warnungen; Fotos (Scratchpad-Kopie mit `FOTO_NEBEL=1`, Folgen im Abstand von 2 s) zeigen Bewegung und Volumen. Die Windows-Fassung (fxc, ps_4_0) ist auf dem Mac nicht übersetzbar - dort zuerst prüfen.
**Als Nächstes:** Urteil des Nutzers im Spiel; Minikarte zeigt Unentdecktes weiter schwarz.


**Jahreszeiten im Spiel (Block J, JZ0–JZ9), Bilder teils noch in Arbeit** (2026-12-13) — Wunsch: „ich würde noch gerne jahreszeiten einbauen. Heisst wärend dem spiel ändert sich die jahres Zeit und im winter können keine Felder Bestellt werden. Auch die Farben der Bäume und wiesen ändert sich und es fählt schnee.“ Entscheidungen in Block J (20 min je Jahr, der Winter davon 4 min - „mache den Winter 20% Kürzer“, Frühling, Sommer, Herbst je 5:20 min -, Frost vernichtet die Ernte, Ägypten nur Farben, Schnee bremst, Seen frieren zu, Beeren ruhen, im Menü abschalt- und einstellbar).
**Umgesetzt:** Jahresuhr und Regeln in `src/AoE.Core/World/Seasons.cs` (rein aus `GameSeconds`, `SeasonLook` für das Bild), Frost/Saat/Beeren in `TileMap.Jahreszeiten.cs`, Einstellung und Spielstand (`YearSeconds`, 0 = aus), Computergegner (Herbstvorrat +300 Nahrung, keine Farm ab 90 s vor dem Winter). Bild in `RTSGameplayScreen.Jahreszeiten.cs` und `Effects/Jahreszeit.fx` (zweiter Bodendurchgang, weil `Boden.fx` schon an der Grenze ist): Tönung, Laubstreu, Schnee, Matsch auf Pfaden, Eis auf Seen (`FreezingLakeTiles`: nicht am Kartenrand, höchstens 1200 Kacheln); Herbstfarben je Baumart und Schneeauflagen auf der CPU (`SeasonSprites`); kahle Laubbäume mit Schnee, Nadelbäume mit Schneehaube, Schnee auf Dächern und Haufen; Flocken und Laubfall mit dem Wind; Anzeige oben („Winter · Frühling in 1:40“, orange kurz vor dem Frost).
**Bilder (lokal, ComfyUI auf dem Mac, bf16, rund 3 min je Bild):** die 5 kahlen Laubbäume (Ausbesserung über dem Sommerbild, Vorlage und Maske aus `tools/bilder/jahreszeiten_vorlagen.py`) und ihre liegenden Kronen (`faellen.py`) sowie die 3 kahlen Beerenbüsche sind übernommen und eingetragen. dürre Winterbüschel, `Boden/eis`, `Boden/laub` und die 4 Symbole sind ebenfalls übernommen; `Boden/schneematsch` (zweite Fassung, Klumpen und Pfützen ohne Richtung) ebenfalls.
**Nachgebessert nach den Fotos:** Jedes neue Spiel begann verschneit, mit kahlen Bäumen und eine Minute lang gebremsten Einheiten (der Frühling ließ den Schnee eines Winters schmelzen, den es nie gab) - jetzt folgt der erste Frühling auf keinen Winter (`SeasonClock.FirstSpring`). Die Bäume treiben erst aus, wenn der Schnee weg ist (60 s Schmelze, dann 60 s Austrieb). Seen frieren mitten im Winter ganz zu (vorher blieben tiefe Stellen als Löcher offen). Grasbüschel sind schon bei 40 % Schnee weg (vorher grüne Tupfen im halben Schnee). Flocken und Laub treiben mit dem Wind und den Böen. Schnee auch auf Stein- und Goldhaufen; Dächer mit tieferer Kappe. Erfrorenes Getreide steht noch 8 s grau-braun. Winter 20 % kürzer (`SeasonClock.WINTER_SHARE` 0,2, `LengthOf`/`StartOf`; die Jahreslänge bleibt, wie eingestellt). Felder: nur im Winter nicht, in allen anderen Jahreszeiten schon - über zwei Jahre an jedem Jahreszeitbeginn, in der Mitte und am Ende geprüft (Taste und `PlaceBuildingFor`).
**Neu gewünscht:** „soldaten und dorfbewohner müssen sich natürlich den witterungen entsprechend kleiden“ — Entscheidung: erst eine Probe. `jz_winterkleidung_probe` (10 Figuren aus allen Zeitaltern, laufend und arbeitend, dazu Miliz, Bogenschütze, Späher, Pikenier; je 2 Seeds) und `jz_gebaeude_probe` (3 Gebäude: die berechnete Schneekappe liegt nur am Umriss, die sichtbare Dachfläche bleibt Stroh oder Ziegel). Nach der Abnahme alle rund 550 Figurenbilder (etwa ein Tag Grafikkarte).
**Prüfung:** `JahreszeitenTests` 71/71 (neu: erster Frühling, Austrieb nach der Schmelze, tiefe Schneekappe, Winter 20 % kürzer, Felder nur im Winter nicht - sekundengenau für 12, 20 und 40 min), `EconomyAiTests` mit 3 neuen Fällen, `GameSettingsTests` mit dem Menüeintrag; alle Tests 867/867 (der bekannte Wackler `HafenSchiffeTests.Kleine_Wiking_Startinseln_tragen_Holz_Stein_und_Gold` fällt auf HEAD wie neu etwa 1 von 10 aus). Spielablauf `jahreszeit` auf 3 Karten grün, dazu See und Wetter, erfrorenes Getreide und der Weg der Einstellung ins Spiel; Mutanten (Seerand-Prüfung weg, Dauerschneefall, kein Merken vor dem Frost, Einstellung ignoriert, keine Felder im Sommer) gefangen. `ai-pruefung entwicklung 40 --jahreszeiten` übersteht zwei Winter mit allen drei Stufen (Normal, Defense, Sparta). Alle 84 Spielablauf-Gruppen: 14 Fehler, alle schon vorher da oder Wackler (`Updatehilfen` auf dem Mac auch auf HEAD rot; `Spielstand` auf HEAD und neu je 2 von 8). Fotos je Jahreszeit (Europa, Ägypten) aus einer Scratchpad-Kopie mit Foto-Patch.
**Eis trägt** (2026-12-13) — Wunsch: „wenn der See gefroren ist können die Dorfbewohner darüber laufen nehm ich an. Sonst bitte auch noch gleich machen. Bleibt er dort wenns taut stirbt er einfach“ (vorher war das Eis nur Bild). Ab `TileMap.ICE_HOLDS` (Eisdecke 0,5, im Standardjahr 40 s nach Winterbeginn) sind die Kacheln der zufrierenden Seen (`FreezingLakeTiles`) begehbar, die Wegsuche geht darüber, Schiffe darauf frieren fest (`IsNavigable`); 40 s nach Frühlingsbeginn bricht das Eis: jede Landeinheit auf dem See ertrinkt (beide Seiten), die Leiste meldet es; bei Frühlingsbeginn warnt sie, wenn eigene Einheiten auf dem Eis stehen. Ein Spielstand aus dem Winter lädt mit tragendem Eis. Meer, große Gewässer und Ägypten frieren nicht. Prüfung: Spielablauf `jahreszeit` (`EisTraegt`, Europa auf 3 Karten, Ägypten) grün, Mutant (kein Ertrinken) gefangen; Tests 886/886.
**Größere Seen in Europa, Warnungen behoben** (2026-12-13) — Wunsch: „die seen in Europa etwa um 40% jeweils grösser machen“, „die sind normalerweise recht klein“, „und bei gelegenheit die Warnungen fixen“. `MapSettings.LakeScale` (Europa `EUROPA_LAKE_SCALE` 1,4, sonst 1): Seeradius 4,2 bis 7 statt 3 bis 5 Kacheln, gemessen etwa doppelte Fläche (Mittel 44 → 95 Kacheln, Wasser 3,4 → 6,3 % der Standardkarte, keiner über `LAKE_MAX_TILES`); Ägypten und Wiking unverändert, Prüfwerkzeuge mit `MapSettings.Default` auch. Prüfung: `SeenTests`, `kartenpruefung seen` (neu, Mutant Faktor 1 gefangen). Warnungen: Testprojekt 21 → 0 (null-Annotationen dort, wo die Doku null erlaubt: `IWorldState.TownCenter`, `LocatePredator`, `RestoreExplored`, `Deserialize`; `null!` in Tests, die absichtlich null übergeben; `Assert.DoesNotContain` statt `Assert.Empty(...Where)`), dazu zwei alte in `EconomyAi` (ohne Stadtzentrum und Einheiten keine Bedrohung statt NullReferenceException) und 7 in `ai-pruefung` (`Nullable annotations`, unbenutztes `Get`). Alle Projekte ohne Zwischenstände gebaut: 0 Warnungen. Der Wackler `Kleine_Wiking_Startinseln_tragen_Holz_Stein_und_Gold` fällt auf HEAD und neu gleich oft aus (je 4 von 40).
**Winterkleidung:** Probe abgenommen („looks good“). Im Spiel verdrahtet: `WinterClothes` in `SeasonSprites.cs` (Name `_winter` vor der Farbe, Umziehen je Einheit zwischen 25 % und 75 % Schnee, eine Figur wechselt nur mit allen Bildern), `LoadWinterClothes`/`DressedForWeather` in `RTSGameplayScreen.Jahreszeiten.cs`; mit einem eingefärbten Testsatz im Foto geprüft. Die 168 Arbeitsbilder werden gemalt (Gruppe `jz_winterkleidung_arbeit`, ein Seed je Zeitalter und Arbeit). Stand-, Geh- und Schlagbilder brauchen die Rohbilder aus `tools/bilder/ausgabe` (einheiten, soldaten, gang, schlag) vom Windows-Rechner - sie sind nicht im Git.
**Als Nächstes:** Rohbilder vom Windows-Rechner holen, dann Winter-Standbilder malen und `gang.py`/`schlag.py` darauf; Gebäude zweiter Versuch (nur Dach neu malen); restliche `jz_*`-Bilder sichten, übernehmen und in die mgcb; danach die Fotos je Jahreszeit (Europa, Wiking, Ägypten) für `docs/bilder/jahreszeiten.png`.

**Weltgeräusche nach dem Zoom: ganz nah voll, ganz fern 5 % (ZL1)** (2026-12-06) — Wunsch: „zoomt man in die karte sollte die Lautstärke entsprechend lauter werden, zoomt man raus soll sie wieder leiser werden. Die aktuelle Lautstärke sollte nur wenn man ganz rein zoomt so stark sein wie jetzt überall. Zoomt man ganz raus hört man nur noch 10% der lautstärke“, gleich danach: „5% statt 10% wären besser“.
**Umsetzung** (`RTSGameplayScreen.cs`): `EmitSound` multipliziert die Lautstärke aus `SoundMix` mit `ZoomLoudness(cameraZoom, MinZoom, MaxZoom)` = `SOUND_ZOOM_FAR` 0,05 + 0,95 · t, t = ln(zoom / MinZoom) / ln(MaxZoom / MinZoom), auf 0 bis 1 begrenzt. Logarithmisch, weil jede Mausrad-Rastung den Zoom um den festen Faktor `ZOOM_STEP` 1,12 ändert: so macht jede der 18 Rastungen gleich viel (+0,052) lauter. Beim Startzoom (1 · ZoomScale, ein Drittel des Wegs) klingt die Welt mit 37 % der bisherigen Lautstärke. Gilt für alle Fenstergrößen (beide Grenzen wachsen mit `ZoomScale`). Die Angriffswarnung und die Menümusik bleiben unberührt; die Lautstärke-Option wirkt wie bisher obendrauf.
**Lokale KI:** Rumpf und Einbindung schrieb qwen3.8:27b im Scratchpad-Spiegel im ersten Lauf (22 s), gleich meiner Referenz; von Hand entfernt: zwei doppelte Kommentarzeilen nach dem Einbau.
**Prüfung:** neue Spielablauf-Gruppe `zoomklang` (13 Rechenfälle samt Grenzen, Zoom 0, vertauschten Grenzen und ZoomScale 2,5; gleicher Zuwachs je Rastung; im Bildschirm ganz hinein-/herausgezoomt genau 1 bzw. 0,05 bei 768 und 2707 px Höhe; alle Erwartungen folgen aus dem Sollwert `FERN`) und Strukturprüfung `checks/zl1_zoomklang.py` (EmitSound wendet den Faktor einmal nach `SoundMix` und vor dem Abspielen an, Angriffswarnung ohne). Mutantenlauf vorab (noch mit 10 %): 8 von 8 rot.
Abnahme: Build DesktopGL und WindowsDX 0 Fehler, 0 Warnungen · `dotnet test` 789/789 · `spielablauf -- zoomklang klangbrett zoom arbeitsklang` grün, `kampfklang` wackelt vorbestehend (zusätzliche Treffergeräusche bei Bogen/Miliz: mit ZL1 3 von 5 Läufen rot, auf HEAD 3 von 6 – ZL1 ändert nur die Lautstärke nach dem Geräuschprotokoll) · `zl1_zoomklang.py` · Startprobe gl und dx.
**Offen:** im Spiel anhören — ob 5 % ganz fern und 37 % beim Startzoom so passen.

**Dorfbewohner arbeiten mit beiden Armen: sieben Arbeitsbewegungen je Zeitalter (AR1)** (2026-11-27) — Wunsch: „was mich immer noch sehr nervt ist, das die Dorfbewohner ihre Arme sich nicht bewegen sondern nur das werkzeug. Das ist unrealistisch. Hier bitte maximal mühe geben … Er bewegt sich ja anders wenn er steine oder gold abbaut als wenn getreide abgebaut wird oder holz gehackt“.
**Bilder** (neues Werkzeug `tools/bilder/arbeit.py`, Einstellungen `arbeit.json`): je Zeitalter ein Rumpf ohne Arme (`vorfuellen.py` mit neuem Feld `vorfuellen_hintergrund` + `qwen_image.py`, Einträge `dorfbewohner_*ohne_arme`, gewählt 4061/4361/4461/4561, Reste per `rumpf_schnitt`/`rumpf_flicken` entfernt). Der Oberkörper beugt sich weich in der Hüfte, Ober- und Unterarm aus dem hängenden Arm des Standbilds folgen per Zwei-Knochen-IK dem Werkzeug; Schlüsselbilder mit Hermite-Kurven, `aufprall` (beschleunigt, harter Halt) und `ruhe`. Sieben Arbeiten à 12 Bilder: `holz` (Axt über die Schulter, Hieb waagerecht in Hüfthöhe), `abbau` (Spitzhacke über den Kopf, steil in den Boden), `ernte` (tief gebeugt, Halmbündel in der freien Hand, Sichel), `schlachten` (wie Ernte ohne Halme – Schaf und Wild), `pfluecken` (beide Hände abwechselnd mit Beeren), `bauen` (kurze Hammerschläge, `vorn_bilder` 5 und 11: der Hammer verschwand im Durchschwung hinter dem Kopf), `angeln` (Angel mit beiden Händen, Schnur). Leinwand je Arbeit für alle Zeitalter gleich, symmetrisch um die Figurenmitte, Füße an der Unterkante, Maßstab des Standbilds. 672 PNG `Content/Einheiten/[feudal|ritter|imperial/]dorfbewohner_<arbeit>{1..12}_{blau,rot}.png` + mgcb, Katalog `bilder.json` Gruppe `arbeit`.
**Spiel** (`RTSGameplayScreen.Arbeit.cs`): `WorkKind` (Bau → Hämmern, Angriff → Axt, Holz, Stein/Gold → Abbau, Feld → Ernte, Beeren → Pflücken, Fisch → Angeln, Tier → Schlachten), `WorkFor`, `WorkFrame` (Bild 0 genau beim Aufschlag, wo `StrikeLanded` das Werkzeug klingen lässt; Takt weiter `ToolStyles[ToolFor].Rate`), `VillagerWorkCycles` lädt je Zeitalter aus dem Ordner des Standbilds (wie die Gehphasen; fehlt ein Bild, schwingt wie bisher nur das Werkzeug). `DrawVillager` zeigt bei der Arbeit das Arbeitsbild im Maßstab des Standbilds und zeichnet kein Werkzeug dazu.
**Lokale KI:** diesmal nicht – auf Wunsch des Nutzers läuft lokal nur ein Modell zugleich (zwei PC-Abstürze mit Ollama und ComfyUI gleichzeitig), und während der Bildrunde lief ComfyUI. Code, Prüfung und Bilder von Hand.
**Prüfung:** neue Spielablauf-Gruppe `arbeitsbild` (16 Zuordnungsfälle, `WorkFor` erst in der Sammelphase und nur für Dorfbewohner, `WorkFrame`-Werte, Bild 0 bei jedem Aufschlag für 0,4–1,6 Schläge/s, Bilder der Reihe nach und gleich lang). Foto im Spiel (Patch nur in einer Scratchpad-Kopie): alle sieben Arbeiten in allen vier Zeitaltern, blau nach rechts, rot gespiegelt, gleich groß wie der stehende Dorfbewohner.
Abnahme: `dotnet test` 789/789 · Build DesktopGL und WindowsDX 0 Fehler, 0 Warnungen · Startprobe gl und dx · `spielablauf -- arbeitsbild werkzeug arbeitsklang animation gehen schlag schuss blick gang` grün bis auf den vorbestehenden `arbeitsklang`-Wackler („nur der Bauarbeiter arbeitet – trotzdem zu hören: treffer“, je Lauf über 3 Zufallskarten: auf HEAD 1 von 6 Läufen rot, mit AR1 1 von 6 – AR1 ändert keine Spiellogik).
**Neu gemalt mit Qwen-Image (2026-12-06):** Nutzer zu den Puppenbildern: Arm „teilweise nur am Werkzeug und nicht am Dorfbewohner festgemacht“, „so ist es unbrauchbar“ – gewählt: ControlNet, 6 Bilder je Arbeit. Neues Werkzeug `tools/bilder/arbeit_malen.py` (Einstellungen `malen` in `arbeit.json`): das Puppenbild ist img2img-Vorlage (Stärke 0,65) + Canny-ControlNet 0,7 (InstantX Union), danach BiRefNet-Freistellen und zurück auf die Leinwand der Puppe. Neumalen ergänzt keinen Arm, den die Puppe versteckt („wo sind hier die Arme“) → `fern_vorn_bilder` in `arbeit.py`; Prüfbogen je Figur, Arme und Hände je Bild gezählt. **Holz fertig in allen vier Zeitaltern** (Puppenbilder 1, 3, 7, 8, 11, 12; Imperial 1, 3, 8, 8, 11, 12, weil kein Seed in Bild 7 beide Hände malte; Feudal mit Füßen aus der Puppe, sonst stand der hintere Fuß auf einem dazugemalten Baumstumpf). Nutzer zur Dunklen Zeit: „geht so, leider nicht optimal aber können wir so ins game einbauen“. Katalog-Gruppe `arbeit_gemalt`; das Spiel zählt die Bilder je Folge selbst (`WORK_FRAMES_MAX` 12, `WORK_FRAMES_MIN` 2), `arbeitsbild` prüft 12 und 6 Bilder. **Danach alle sieben Arbeiten** (abbau 1, 3, 7, 8, 11, 12 mit `fern_vorn_bilder` 7, 8; ernte/schlachten/pfluecken/angeln 1, 3, 5, 7, 9, 11; bauen 1, 3, 4, 7, 9, 12); je Bild Arme und Hände vergrößert gezählt, neu gemalt: Ernte Feudal 11 und Ritter 7 (Sichel sprang in die andere Hand), Schlachten Ritter 1 (Zeigefinger statt Griff); Bauen Feudal mit Füßen aus der Puppe (zweiter Schuh am hinteren Bein); Angeln holt die dünne Schnur aus dem Rohbild zurück (`schnur_aus_roh`, BiRefNet ließ sie in der Hälfte der Bilder weg). Gruppe `arbeit` ist leer, alle 336 Bilder in `arbeit_gemalt`. Abnahme: Build DesktopGL und WindowsDX 0 Fehler, 0 Warnungen · `dotnet test` 789/789 · `spielablauf arbeitsbild werkzeug arbeitsklang animation gehen schlag schuss blick gang` grün · Spielfotos (Scratchpad-Kopie) aller 7 Arbeiten in 4 Zeitaltern.
**Offen:** die neu gemalten Arbeiten im Spiel des Nutzers noch nicht angesehen; Imperial: dunkles Viereck am Knie (schon in der Puppe); Ritter- und Imperial-Rumpf haben an der Seite einen Ärmelrest (liest sich als Rücken bzw. ferner Ärmel); die Beine bleiben in der Schrittstellung des Standbilds; beim Feld klingt weiter die Hacke (`erde`), obwohl jetzt die Sichel schneidet.

**Angriffsort auf der Minikarte: roter, pulsierender Kreis (AM1)** (2026-11-27) — Wunsch: „Wird man angegriffen sollte auf der Minikarte angezeigt werden wo der Angriff stattfindet. Es muss nicht genau sein und kann mit einem kleinen roten leicht durchsichtigem Kreis dargestellt werden“, nach dem ersten Foto: „darf etwas dicker sein der rote kreis und leicht pulsierend“.
**Umsetzung:** neue Klasse `AoE.Core.Combat.AttackAlerts` (reine Logik): `Report(x, y, now)` merkt den Trefferort in Kacheln; ein Treffer bis `MergeRadiusTiles` 8 Kacheln Luftlinie vom nächsten Ort frischt nur dessen `LastHit` auf (der Kreis springt nicht), sonst entsteht ein neuer — höchstens `MaxSpots` 8, der mit dem ältesten Treffer weicht. `Prune` vergisst einen Ort `HoldSeconds` 6 s nach dem letzten Treffer, `Alpha` blendet in den letzten `FadeSeconds` 1,5 s aus, `Pulse` schwingt den Radius ±`PulseAmplitude` 15 % mit `PulseHz` 1,25 ab dem ersten Treffer. `RegisterDamageTaken(playerId, worldPos)` meldet bei Spieler 0 jeden Treffer mit Ort: Einheitentreffer (`HandleAttack`), Flächenschaden, Schlag aufs Gebäude (Gebäudemitte), Pfeil von Turm/Stadtzentrum, Raubtierbiss; Treffer gegen Spieler 1 nicht. `Update` ruft `Prune`; `DrawMinimap` zeichnet nach den Einheitenpunkten und vor dem Kameraausschnitt `DrawAttackAlerts`: je Ort eine rote Scheibe (`AlertColor` 235/45/35, `ALERT_OPACITY` 0,75, innen 70 % davon, Rand `ALERT_RIM` 4,5 px voll, `ALERT_RADIUS` 11 px, `ALERT_SUPERSAMPLE` 4-fach fein angelegt, damit das Pulsieren glatt skaliert). Nicht im Spielstand — nach dem Laden ist die Minikarte ruhig.
**Lokale KI:** alle Rümpfe und die Einbindung schrieb qwen3.8:27b über `tools/ollama-agent` im Scratchpad-Spiegel, jede Fassung im ersten Lauf richtig: AM1a (`Report`, `Prune`, `Alpha`, 23 s), AM1b (Einbindung, 8 wörtliche Ersetzungen in 3 Dateien, 12 s), AM1c (`AlertDiscTexture`, `DrawAttackAlerts`, Aufruf, 15 s), AM1d (`Pulse`, 15 s), AM1e (beide Zeichenrümpfe dicker und pulsierend, 11 s). AM1b wurde nur am vorbestehenden `angriff`-Wackler abgelehnt — die Fassung war byte-gleich mit meiner Referenz; nach eigenem Lauf der Abnahme übernommen, `angriff` aus deren Liste genommen. Von Hand: Gerüst, Verträge, Tests, Prüfgruppe, Konstanten nach Foto (Deckkraft 0,55 → 0,75: auf Gras wirkte das Rot braun), Umlaute in den Modellkommentaren, `_alertDisc` beim Entladen freigeben.
**Tests:** neue `AttackAlertsTests` (30): erster Treffer, Zusammenfassen ohne Verschieben, Radiusgrenze, Luftlinie schräg und knapp außerhalb, nächster statt erster Ort, Gleichstand, `Prune`-Grenze und Reihenfolge, Dauerbeschuss über `HoldSeconds` hinaus, `Report` vergisst zuerst, `MaxSpots` samt Gleichstand, `Alpha`- und `Pulse`-Verlauf. Neue Spielablauf-Gruppe `angriffsort` (`tools/spielablauf/Angriffsort.cs`): Fernschuss eines Bogenschützen, Schlag aufs eigene Haus (Ort = Hausmitte), Pfeil eines feindlichen Wachturms, Wolfsbiss — je genau ein Ort höchstens 0,5 Kacheln vom Getroffenen; ein Treffer gegen Spieler 1 legt keinen an. Strukturprüfung `checks/am1c_minimap.py`. Mutantenlauf vorab: Kern 16 von 17 rot (der übrige ist gleichwertig), Puls 5 von 5, Einbindung 8 von 8 (Pixel statt Kacheln, X/Y vertauscht, Gebäudeecke, Angreifer statt Getroffener, Turmmitte, Tierkachel, jeder Spieler).
**Foto** (Render-Target-Patch nur in einer Scratchpad-Kopie, zwei echte Überfälle, Gegner-KI und Beschuss aus): beide Kreise am richtigen Ort, kräftig rot mit durchscheinendem Inneren, drei Aufnahmen zeigen das Pulsieren.
Abnahme: `dotnet test` 789/789 · Build DesktopGL und WindowsDX 0 Fehler · `spielablauf -- angriffsort minimap raubtiere angriff flucht beschuss` grün bis auf den `angriff`-Wackler (siehe Offen) · `am1c_minimap.py` · Startprobe gl und dx.
**Geprüft (2026-12-05):** im Spiel des Nutzers angesehen — passt so. Vorbestehende Wackler der Zufallskarten: `angriff` („nach der Zerstörung nicht alle untätig … Dead“, auf HEAD 2 von 30 Läufen, mit AM1 1 von 30), `beschuss` (Turm-Baustelle beschossen, ~2 von 10 auch auf HEAD), `kampfklang` (auch auf HEAD), `flucht` (Aufbau, ~1 von 27).

**Sparta ist ein Kampfvolk: erster Angriff vor der zehnten Minute (KV1)** (2026-11-27) — Wunsch: „bei this is sparta kann der erste angriff bereits in unter 10min statt finden“, „sparta ist eine Kampf Folk“, „Die Kaserne bleibt leer, weil der billigere Dorfbewohner (25 Nahrung) jedes Mal vor der Miliz (60) gebaut wird ... das muss natürlich berücksichtigt werden. Sparta entwickelt sich langsamer .. dafür sind sie "Agresiver"“.
**Befund** (neue Zeitleiste `ai-pruefung stufen … zeitlinie`): nach SA1/SA2 zog die erste Welle im Median nach 16,6 min los, der erste Angriff im feindlichen Gebiet kam nach 18 min, in keinem von 64 Spielen vor der zehnten Minute. Zwei Bremsen: (1) auf manchen Karten stand nach 12 min keine Kaserne — sie braucht 150 Holz und kommt in `PlanBuilding` nach Haus, Farm (Dunkle Zeit: jede neue, solange unter 600 Nahrung) und drei Lagern, die das Holz abzogen; (2) stand sie (0,7 min), ging jede Nahrung an den billigeren Dorfbewohner — Nahrung nie über 50, der sechste Soldat nach 10–16 min, Gold lag ungenutzt (270 nach 15 min).
**Änderungen** (`AiProfile.WarriorPeople`, nur Sparta; `EconomyAi`): `HoldForBarracks` — in der Dunklen Zeit nach dem Haus erst die Kaserne, bis `BarracksWood` 150 wird Holz gespart (findet sich kein Platz, plant die KI normal weiter); `WarriorReserve` — ab `WarriorVillagerFloor` 10 Dorfbewohnern bildet das Stadtzentrum nur aus, wenn die Nahrung für Dorfbewohner und Miliz reicht (`VillagerFoodCost` + `MilitiaFoodCost` 60), solange weniger als `RaidMinSoldiers` + `WarriorArmyExtra` 2 Soldaten (Warteschlange mitgezählt) da sind; Sammler der Dunklen Zeit 65/30/5 (`W_DARK_WARRIOR`, `SendToSources` dafür nicht mehr statisch); Sparta `RaidMinSoldiers` 6 → 4.
**Varianten** (Diagnosekopie, je 32 feste Karten gegen Defense / Normal): nur Vorrang (ab dem ersten Dorfbewohner) + Nahrung: kaum Wirkung, die Kaserne fehlte oft; + Kaserne zuerst: das Dorf blieb bei 6–8 Dorfbewohnern, Feudalzeit in 55 von 64 Spielen nie, Druck 98 / 86 s; + Untergrenze 10 Dorfbewohner: Welle Median 8,8 / 8,0 min; + Welle ab 4: Welle 7,2 / 6,5 min, Druck 238 / 228 s, 0 Verstöße (übernommen); Welle ab 5 statt 4 schwächer; ohne Nahrungs-Sammler (nur Kaserne + Vorrang): Druck 146 / 143 s, Feudalzeit 26 min. Verworfen: Vorrang nur bis zur ersten vollen Welle (Riegel) — gleich im Rauschen, auch die Spiele ohne Feudalzeit blieben.
**Lokale KI:** KV1 (`WarriorReserve`, `HoldForBarracks`) schrieb qwen3.8:27b im Scratchpad-Spiegel im ersten Lauf (33 s), inhaltlich gleich meiner Referenz. Gerüst, Verträge, Einbindung, Tests und Messung von Hand.
**Tests:** neue `KampfvolkTests` (8): Kaserne vor Stadtzentrum bei 70 Nahrung; bei 85 beide; unter 10 Dorfbewohnern wie bisher; ab Wellenstärke + 2 (auch eingereiht) wieder Dorfbewohner; nur Dunkle Zeit und nur mit fertiger Kaserne; Normal/Defense unverändert; Holz für die Kaserne gespart (Normal baut die Farm); Kaserne vor Farm und Lager, steht sie im Bau, plant Sparta normal; Sammler mehr Nahrung, höchstens 1 auf Gold, ab Feudal wie Normal. `ArmyCommanderTests` an Welle ab 4 angepasst (Mindeststärke, Erkundung ohne gezielte Suche, Zuschlag 4 + 4).
**Prüfstand** (`tools/ai-pruefung/Stufen.cs`): Schalter `zeitlinie` (je Minute Dorfbewohner, Soldaten, Bevölkerung, Rohstoffe, Zeitalter, Armeephase, Gebäude); die Spielzeile nennt Kaserne, 1. und 6. Soldat und erste Welle; „Wirkung je Stufe“ nennt den Median der ersten Welle und des ersten Drucks und wie oft er vor der zehnten Minute kam.
Abnahme: `dotnet test` 745/745 (dreimal; ein weiterer Lauf rot nur am bekannten Wackler `HafenSchiffeTests.Kleine_Wiking_Startinseln…`) · Build DesktopGL 0 Fehler · `ai-pruefung stufen 30 duell|sparta karten 8 seed 100/200/300/400` mit dem Arbeitsbaum (je 32 Spiele, Defense / Normal): erste Welle Median 7,4 / 7,0 min (27 / 28 vor 10 min), erster Druck Median 10,1 / 10,1 min (15 / 15 vor 10 min; Wiederholung in der Diagnosekopie 9,2 / 9,2, 18 / 19), Druck 211 / 204 s, Feudal 23,0 / 23,4 min (gegen Normal 9 von 32 nie, Wiederholung 3), getötete feindliche Soldaten 12 / 30, eigene Tote 24 / 24. Rot nur ein Spiel gegen Normal „keinen Stall gebaut / keine Reiter“ (Sparta kam dort nicht aus der Dunklen Zeit).
**Offen:** die Überfälle zu dritt sterben meist an sich wehrenden Dorfbewohnern (sie schlagen auf ein Gebäude, statt die Dorfbewohner zu jagen) — Überfälle der Dunklen Zeit sollten Dorfbewohner angreifen; lange Märsche (Formation, große Karte) verschieben den ersten Angriff auf 11–24 min in rund der Hälfte der Spiele; sterbende Überfälle halten die Feldarmee unter `AgeUpArmy` 6 und damit den Aufstieg auf — gegen Normal 3–9 von 32 Spielen ohne Feudalzeit in 30 min.

**This is Sparta angriffslustiger: frühe Wellen, Nachschub, Wirtschaftsziele, gezielte Erkundung, Kräftevergleich (SA1, SA2)** (2026-11-27) — Wunsch: „prüfe ob die Kampf KI noch weiter verbessern kannst. Es scheint keinen Unterschied zu geben zwischen normal und "this is sparta". Hier müsste this is sparta weit agressiver und taktischer vorgehen.“
**Befund** (neue Messung in `ai-pruefung stufen`, 6 bzw. 32 feste Karten à 30 min): Sparta setzte Normal weniger unter Druck als Normal die Defense-Stufe — erster Druck gegen Defense nach 23 min (Normal gegen Defense: 13 min), 61–119 s Druck in 30 min (Normal: ~550 s). Ursachen: die erste Welle wartete auf `RaidMinSoldiers` 12, die Milizen der Dunklen Zeit waren aber auf 6 gedeckelt — vor dem Aufstieg (~19 min) zog nie eine Welle; jede Niederlage hob die Schwelle um 4; Heimwache 3; neue Soldaten warteten am Sammelpunkt auf die nächste Welle; der Gegner wurde oft erst nach 17–25 min gesehen (Erkundung zur nächsten Nebelkachel, erst ab 12 Soldaten).
**Änderungen** (`src/AoE.Core/Ai/AiProfile.cs`, `ArmyCommander.cs`): Sparta-Profil Soll 30 (statt 20), Welle ab 6 (statt 12), Heimwache 1 (statt 3) und vier neue Schalter, nur bei Sparta an:
- `Reinforce` (**Nachschub**): läuft eine Welle (Marsch, Kampf, Belagerung), stoßen ab `ReinforceMin` 3 Soldaten über der Heimwache zu ihr (`NACHSCHUB`); bis sie `JoinDistance` 3 an ihrem Platz sind (`Joining`), hält der Marschtakt nicht auf sie. Die Heimwache wählt `GuardOf` (aus `TryLaunch` herausgezogen); wer im selben Takt mit der Welle losgezogen ist, zählt nicht doppelt (erste Fassung: Welle doppelt gezählt, Rückzug viel zu früh).
- `EconomyTargets` (**Wirtschaftsziele**): `RememberWork` merkt sich 2 min, wo feindliche Dorfbewohner gesehen wurden; `EconomicBuilding` wertet wie `NearestBuilding`, aber jede Sichtung bis `WorkRadius` 6 zählt `WorkBonus` 4 Kacheln näher (höchstens 5). Auch das nächste Ziel nach einem zerstörten Gebäude kommt jetzt aus `Objective`.
- `AimedScouting` (**gezielte Erkundung**): ohne bekanntes Ziel späht schon der erste Soldat, und zwar zur ersten Nebelkachel auf dem Weg zum gegenüberliegenden Startplatz (`Guess` = eigenes Stadtzentrum am Kartenmittelpunkt gespiegelt, `AimedFog` = kleinste Wegsumme Späher → Kachel → Vermutung). Neu für alle: stehen Feinde im Dorf, späht niemand (`Explore(…, threatened)`, die Eindringlinge werden dafür vor der Erkundung bestimmt) — sonst lief der einzige Soldat bei einem Angriff aufs Dorf zum Erkunden davon.
- `ForceCheck` (**Kräftevergleich**): vor dem Kampf (Marsch/Belagerung) vergleicht `Outmatched` die Kraft (`Strength` = Lebenspunkte × `Power` je Art: Dorfbewohner 0,5, Miliz 4, Speer 3, Bogen 4, Reiter 3, Katapult 2) — ist die Abwehr mehr als `OutmatchedRatio` 1,5-mal stärker, weicht die Welle aus (`AUSWEICHEN`, keine Niederlage), und beide Zielwahlen meiden das Ziel und alles bis `AvoidRadius` 8 daneben `AvoidSeconds` 120 lang (`Avoided`).
**Prüfstand** (`tools/ai-pruefung/Stufen.cs`, `Data/TileMap.cs`): Schalter `seed N` macht die Karten fest (`TileMap.TestSeed` = N + Karte, Standard `null`); neue Paarung `normal` (Normal gegen Defense); Zusammenfassung „Wirkung je Stufe“ (erster Druck, Druck-Sekunden = eigene Soldaten greifen etwas des Gegners an und stehen näher an dessen Stadtzentrum als am eigenen, tote Dorfbewohner/Soldaten/Gebäude beider Seiten); Nachschub auf dem Weg zählt nicht für „in Form“; `NACHSCHUB`/`AUSWEICHEN` in den Armeemeldungen. KI-Spiele sind auch mit fester Karte nicht ganz gleich (±100 s Druck zwischen zwei Läufen) — erst 16–32 Karten je Fassung trennen Wirkung vom Rauschen.
**Varianten** (Diagnosekopie, je 32 feste Karten, Druck gegen Defense / gegen Normal): vorher 119 / 111 s; nur Zahlen 199 / 227 (16 Karten); + Nachschub 299 / 241; + Wirtschaftsziele + gezielte Erkundung 255 / 229; + Kräftevergleich 299 / 226 (übernommen: erster Druck 17,3 / 17,7 min statt 23,4 / 23,3, getötete feindliche Soldaten 10 → 22 / 32 → 36, weniger Verstöße 8 → 3). Den Hauptteil tragen die Zahlen und der Nachschub; die gezielte Erkundung bringt den ersten Angriff 1–2 min früher; Wirtschaftsziele und Kräftevergleich liegen einzeln im Rauschen, schaden aber nicht. Verworfen: Fokusfeuer der Schützen auf den schwächsten Feind (kein Effekt). Der Preis: Sparta verliert mehr Soldaten (gegen Defense 11 → 32 je Spiel).
**Lokale KI:** SA1 (7 Rümpfe: `GuardOf`, `Reinforce`, `Avoided`, `Power`, 2 × `Strength`, `Outmatched`, 49 s) und SA2 (4 Rümpfe: `RememberWork`, `EconomicBuilding`, `Guess`, `AimedFog`, 25 s) schrieb qwen3.8:27b im Scratchpad-Spiegel im ersten Lauf, inhaltlich gleich meiner Referenz. Gerüst, Verträge, Einbindung, Tests und Messung von Hand.
**Tests:** 7 neue `ArmyCommanderTests` (Nachschub stößt zur Welle und zählt die Startwelle nicht doppelt; ohne Nachschub bleibt er daheim; Ausweichen vor 8 Milizen und nächste Welle meidet das Ziel; Kampf gegen schwächere Abwehr; ohne Kräftevergleich Kampf auch gegen die Übermacht; Erkundung Richtung Gegenseite; Wirtschaftsziel vor dem näheren Gebäude), angepasst: Mindeststärke 6, Erkundung ab dem ersten Soldaten, Rückzug/Zuschlag mit den neuen Wellengrößen, `ArmyMixTests` (Miliz-Deckel 8 bei Soll 30; Mindestdeckel weiter mit Soll 20 geprüft).
Abnahme: `dotnet test` 736/736 · Build DesktopGL 0 Fehler · lokale KI-Abnahme SA2 (`ArmyCommanderTests|ArmyMixTests`) grün · `ai-pruefung stufen 30 duell` und `… sparta`, je `karten 8 seed 100/200/300/400` mit dem Arbeitsbaum (je 32 Spiele): Druck gegen Defense 297 s, gegen Normal 249 s; erster Druck 17,5 / 17,6 min; getötete feindliche Soldaten 19,6 / 31,0, eigene Tote 29,6 / 21,0 — im Rauschen gleich der Diagnosekopie. Rot: viermal „beim Marsch nur 39–50 % in Form“ (bekannter Wackler, vorher 8 in 64 Spielen) und im Block Saat 101–108 gegen Normal „Normal hat in keinem von 8 Spielen mit Wellenstärke selbst angegriffen“ — Normal baute dort selbst Druck auf (8/8), kam unter dem Dauerdruck aber nie zu einem Angriff fern vom Dorf (auf denselben Karten schon mit Nachschub allein).
**Offen:** Türme und Stadtzentrum zählen im Kräftevergleich nicht mit (dort hält die Turmleine KK3 die Welle fern); Sparta bricht Defense weiter selten (Wirtschaft: Feudal erst nach ~18 min, Holz knapp); Spielgefühl im echten Spiel nicht angesehen.

**Bogenschuss: acht Schussbilder, Pfeil am Bogen (BS1)** (2026-11-27) — Wunsch: „wie ist der Stand und gibt es noch Fehlende bilder oder animationen“ → „ok, leg los“ (größte Lücke: der Bogenschütze wankte beim Schuss mit der ganzen Figur).
**Bilder** (`tools/bilder/schlag.py`, neuer Modus `bogen`, Eintrag `bogenschuetze` in `schlag.json`): Zugarm aus dem Bild mit voll gespanntem Bogen (`soldaten/bogenschuetze_spannt_14203.png`) über einem Rumpf ohne Arm (`…_spannt_ohne_14211.png`), acht Phasen bereit, viermal ziehen, voll, los, zurück; Sehne und Pfeil neu gezogen. Rumpf gesäubert (`rumpf_weg`, `rumpf_fuellen`, `rumpf_weg_rechtecke`, `rumpf_kopie`, `arm_ohne_bunt`, `ohne_oberarm`) und oberhalb der Hüfte auf das Standbild gestreckt (`oberkoerper_strecken` Faktor 1,26 – am Raster gemessen; die automatische Kopfhöhe fing die Köcherfedern). 16 PNG `Content/Einheiten/bogenschuetze_schlag{1..8}_{blau,rot}.png` (304×251) + mgcb, Katalog `bilder.json` Gruppe `schlag`. Felder in `docs/Bilder-erzeugen.md`.
**Spiel** (`RTSGameplayScreen.Animationen.cs`): `ArrowOrigin` – der Pfeil startet am Bogen (±9, −19) statt in der Brust (±5, −13); `ShotPhase` – Schussbilder im Schlagtakt, aber um die Flugzeit vorgezogen, damit „los“ genau mit dem Abschuss kommt (der Pfeil fliegt bei `RELOAD − Flugzeit` los, nicht beim Treffer). `DrawVillager` nimmt für Fernkämpfer `ShotPhase`. Die Bilder lädt `LoadAttack` über den Namen (`Einheiten/bogenschuetze` + `_schlagN`).
**Lokale KI:** BS1 (zwei Rümpfe, zwei Aufrufstellen) schrieb qwen3.8:27b im ersten Lauf (95 s). Gerüst, Vertrag und Prüfung von Hand.
Abnahme: neue Prüfgruppe `tools/spielablauf schuss` (Ziel rechts 3, links 4, weit rechts 14 Kacheln: Bildfolge 6,7,0,1,2,3,4,5 ab dem Abschuss, Wechsel voll→los beim Abschuss, genau ein Pfeil ab `ArrowOrigin`) – gegen das leere Gerüst rot (NotImplementedException), danach grün; `pfeile` (Toleranz am Schützen 16 → 24 px, der Bogen sitzt weiter vorn) und `schlag` grün, je 3 Karten · Build DesktopGL 0 Fehler · Sichtprüfung im Spiel (Foto-Patch nur in einer Scratchpad-Kopie: je Schussbild ein Foto, blau nach rechts, rot gespiegelt nach links): Zug steigt sichtbar an, „los“ zeigt den frei fliegenden Pfeil am Griff, Kapuze/Gürtel/Füße deckungsgleich.
Offen: Schussbilder für Armbrust, Langbogen, Plänkler, berittenen Schützen (noch nicht in `SoldierSprites`).

**Kampf-KI: Gebäudeschläger wehren sich, Reiter meiden bewachte Ziele, Turmleine (KK1–KK3)** (2026-11-17) — Wunsch: „Die Programmierung kannst du der lokalen KI dann überlassen wenn du nach dem README.md update die Kampf AI noch optimierst.“
**Befund** (Todesprotokoll je Soldat in einer Diagnosekopie von `ai-pruefung stufen`, 32 Duelle Sparta gegen Defense auf festen Karten): von 786 toten Sparta-Soldaten fielen 31 % in der Schussweite von Turm oder Stadtzentrum (Schützen und Milizen jagten nach gewonnener Feldschlacht Dorfbewohnern hinterher), 47 schlugen weiter auf ein Gebäude ein, während Feindsoldaten neben ihnen standen (`Fight` übersprang jede Einheit mit `HasAttack`, auch Gebäudeschläger), und 265 waren Späher — 152 davon starben neben drei und mehr Feindmilizen (der Schwall nimmt Schützen zuerst, auch mitten im Milizhaufen; Späher 45 LP/3 Angriff gegen Miliz 40/4).
**Änderungen** (`src/AoE.Core/Ai/ArmyCommander.cs`):
- **KK1** `DefendsItself`: ein Nahkämpfer, der ein Gebäude angreift, wehrt sich gegen Feindsoldaten höchstens `DefendRadius` 2 neben ihm (Dorfbewohner zählen nicht), ein Schütze gegen jede Einheit in `ArcherReach`; Katapulte und Reiter bleiben dabei. Neues Feld `UnitSnapshot.AttacksBuilding` (`AiBridge.ToUnit`: `AttackTarget` gesetzt, `UnitTarget` nicht).
- **KK2** `Guarded`: Reiter stürmen kein Ziel mit mindestens `GuardLimit` 2 feindlichen Nahkämpfern (Miliz, Speer, Reiter) binnen `GuardRadius` 2 — die Zielwahl `CavalryCycle.Pick` überspringt es.
- **KK3** `UnderFire` (Turmleine): liegt das Wellenziel frei (unbewehrt und außerhalb `ArmedCover` jedes bekannten bewehrten Gebäudes), sind Feinde im Feuer kein Kampfanlass, Dorfbewohner im Feuer keine Reiterbeute (Marsch und Belagerung), und wer von der Welle im Feuer steht, kehrt auf seinen Platz zurück (liegt der selbst im Feuer: zum Anker). Ist das Ziel selbst bewehrt oder im Feuer, gibt es keine Leine.
**Verworfen** (gemessen auf denselben Karten): jeder Gebäudeschläger wechselt auf jede nahe Einheit — gegen Normal 0 zerstörte Gebäude in 24 Spielen, ein sich wehrender Dorfbewohner holte die ganze Welle vom Gebäude; Reiter ohne freies Ziel in den Nahkampf schicken oder hinter die Aufstellung ziehen; Schützen bei der Belagerung auf Einheiten; Rückzug schon bei 50 %; Sparta-Armee 35 statt 20. Alle ohne Wirkung über das Rauschen hinaus.
**Messung** (Diagnosekopie mit festem Karten-Seed, je Fassung 32 Duelle gegen Defense / 24 Spiele gegen Normal): Tote am Gebäude neben Feindsoldaten 47 → 5 / 13 → 1; Tote unter Turm/Stadtzentrum 242 → 180 / 56 → 20; tote Späher 265 → 225 / 188 → 162; Sparta-Tote gesamt −8 % / −19 %; Verlustverhältnis gegen Normal 1,95 → 2,22; zerstörte Defense-Gebäude 11 → 24. „In Form“ beim Marsch unverändert (Mittel 75,9 → 77,2 % bzw. 65,8 → 67,2 %).
**Lokale KI:** KK1, KK2, KK3a (`UnderFire`), KK3b (Einbindung) hat qwen3.8:27b über `tools/ollama-agent` geschrieben — je 18–31 s, alle im ersten Lauf angenommen, Ergebnis byte-gleich mit meiner Referenz im Scratchpad. Gerüst, Verträge, Tests und Messung von Hand. 11 neue `ArmyCommanderTests` (drei Vertragstests, acht Abläufe), `Reiter_greifen_im_Schwall…` angepasst (zweite Miliz 3 statt 2 Kacheln vom Schützen — mit zwei Wachen wäre er jetzt bewacht). Mutantenlauf vorab: 16 von 17 eingebauten Fehlern rot; „Rückruf auch auf einen Platz im Feuer“ deckt kein Test (per Codevergleich geprüft).
Abnahme: Build DesktopGL 0 Fehler · `dotnet test` 729/729 (15 von 16 Läufen; einmal ein Fehlschlag ohne erfassten Namen, die Commander-Tests sind deterministisch) · `tools/spielablauf angriff autoantwort belagerung beschuss verteidigung sichtkontakt zielwechsel soldaten formation turm schlag` grün (3 Karten) · `ai-pruefung stufen 30 sparta defense duell karten 3` zweimal: einmal grün, einmal rot nur am bekannten „in Form“-Wackler (48 % und 42 %; der Lauf vor der Änderung hatte 26 %). **Offen:** Sparta bricht Defense weiter nicht (in 32 Duellen à 35 min fiel kein Stadtzentrum) — Defense nutzt denselben `Fight` für die Heimabwehr, und Sparta kommt erst nach 17–21 min in die Feudalzeit (Holz knapp, 1000+ Nahrung ungenutzt in der Dunklen Zeit) — das ist Wirtschaft (`EconomyAi`), eigener Punkt. `ai-pruefung` hat keinen Karten-Seed; ein Schalter `seed N` (wie in der Diagnosekopie: `TileMap._random`/`_wildRng` je Karte fest) machte Vorher/Nachher-Vergleiche viel ruhiger.

**Bildprüfung** (Stand 2026-11-27, „gibt es noch Fehlende bilder oder animationen“; erste Prüfung 2026-11-17): jede ausbildbare Einheit und jedes baubare Gebäude hat in jedem Zeitalter Bild und Symbol. Seit 2026-11-17 erledigt: Hafen je Zeitalter, leerer Katapultbecher nach dem Wurf, Kamelreiter und berittener Schütze (Stand + Lauf), Armbrust/Langbogen/Leichte Kavallerie/Mönch im Content (4b77d14), Schussbilder des Bogenschützen (BS1, oben). Lücken: keine Todesanimation (`DestroyUnit` nimmt die Einheit sofort weg); Schiffe nur Standbild mit Wippen; Kaninchen, Reh und Schaf nur 2 Laufbilder; Fernkämpfer außer dem Bogenschützen ohne Schussbilder, Kamelreiter ohne Angriffsbilder; Icons `kamelreiter` und `berittener_schuetze` fehlen. Fertig im Content, aber nicht eingebunden (nicht ausbildbar, nicht in `SoldierSprites` – dort nur Miliz, Bogenschütze, Späher): Speer-/Pikenier/Hellebardier, Plänkler, Ritterlinie, Schwertkämpferlinie, Armbrust, Langbogen, Leichte Kavallerie, Mönch, Kamelreiter, berittener Schütze.

**Wählbare Formation bei Truppenauswahl: „Angriff“ / „Verteidigung“** (2026-11-15) — Wunsch: „Werden verschidene truppen bzw Soldaten ausgewählt soll auch die Formation ausgeäwhlt werden können. Beispiel 3 Soldaten und 2 Bogenschützen ausgewählt, soll man Verschiedene Formationen auswählen können, für Verteidigung und für Angriff“.
**Kern** (`src/AoE.Core/Ai/Formation.cs`): neues Enum `FormationLayout { Angriff, Verteidigung }`; `Slots` und `SlotsByPosition` nehmen als 5. Parameter das Layout (optional, Standard `Angriff` — alle bisherigen 4-Argument-Aufrufe der KI-Armee bleiben unverändert): `Verteidigung` tauscht Front- und Rückreihe (Schützen vorn, Nahkampf dahinter), Flankenreiter bleiben an den Flanken; `Angriff` ist die bisherige Aufstellung.
**Spiel** (`RTSGameplayScreen.Formation.cs`, `RTSGameplayScreen.cs`): sind zwei oder mehr Soldaten ausgewählt (Dorfbewohner und Schiffe zählen nicht — wie beim Aufstellungs-Marsch), stehen in der untersten Tastenreihe rechts neben den Typ-Filtern die Tasten „Angriff“ / „Verteidigung“; die gewählte Taste trägt einen 2-px-Goldrahmen (DrawCommandButton), die Auswahl steht in `_selectedFormation` (Standard `Angriff`) und wandert über `FormArmyMove` in `SlotsByPosition`. Eine eigene vierte Reihe (erste Fassung) gibt es nicht: die Leiste hat drei Reihen, die Filterreihe lag sonst auf der zweiten Bautastenreihe, sobald Dorfbewohner mit ausgewählt waren.
**Tastenbilder** (`tools/bilder/bilder.json`, Gruppe `icons_befehle`): `formation_angriff` (Seed 11841 — drei Schwerter oben, zwei Bögen unten) und `formation_verteidigung` (Seed 11832 — zwei Bögen oben, drei Rundschilde unten): oben steht, wer vorn steht. Eigener `stil` (Symbole in zwei Reihen) und `negativ_allein` (die Gruppenliste verbietet „multiple objects“); übernommen mit `uebernehmen.ps1 -Gruppe icons_befehle -Namen formation_angriff,formation_verteidigung`, in der mgcb eingetragen, über `NameIcons` geladen. Die Formationstasten zeichnen keinen Namen über das Bild (er lag quer über der oberen Symbolreihe und ragte in die Nachbartaste) — der Name steht beim Zeigen in der Leiste, ohne das doppelte „Angriff (Angriff)“.
**Prüfungen:** 4 neue `FormationTests` (Verteidigung tauscht Front/Hinter, Flanken bleiben, Standard = Angriff, Anker und Mitte in beiden Layouts identisch); neuer Fall 4 in `tools/spielablauf formation` — 3 Miliz + 2 Bogenschützen: erster Marsch als „Angriff“ (Nahkampf vorn, Schützen hinten), zweiter als „Verteidigung“ (getauscht), beide gemessen nach dem Marsch, die Auswahl bleibt auch bei nahem Feind (LeftClick-`EnemyUnitUnder`-Priorität stört die Wahl nicht).
**Platzsuche der Prüfgruppe** (`FormationMarsch`): der Punkt braucht 7×7 begehbare Kacheln ohne Gebäude (`raumFrei`), Rohstoffe und Wild in diesem Raum räumt die Prüfung selbst ab (`raeume` — ein Reh neben dem Klick machte den Laufbefehl zum Jagdbefehl), und passt eine Zufallskarte nicht, wird bis zu zehnmal neu gewürfelt; findet sich nichts, ist der Lauf rot statt still grün. Die erste Fassung suchte eine von Natur aus leere 7×7-Fläche (`freiRaum`) und übersprang sonst: in drei Läufen liefen so nur 3 von 9 Karten, „Verteidigung“ wurde auf einer einzigen gemessen, ein Lauf prüfte gar nichts und meldete „Alle Abläufe stimmen“. Fehlt ein zweiter Punkt, misst „Verteidigung“ am selben Punkt (die Soldaten stehen noch am Start).
**Harness-Fix** (`tools/spielablauf/Program.cs`): `Linksklick` übergab Weltkoordinaten als Bildschirmkoordinaten — ist der Viewport breiter als die Karte, zentriert `ClampCamera` die Kamera (±179 px ≈ 5,6 Kacheln) und jeder Kartenklick aller Gruppen landete auf der falschen Kachel; jetzt `(welt + cameraPosition) * cameraZoom`.
**BUGFIX (Game-Crash, Log 2026-11-15 19:26 und 21:41):** `FormArmyMove` brach mit `KeyNotFoundException: key '0'` ab, sobald ein Soldat beim Befehl schon auf der Kachel seines Platzes stand. Ursache: `FindPathKnown` liefert nur dann einen leeren Weg, wenn die Einheit bereits auf der besten Kachel steht (ein wirklich unerreichbarer Platz gibt den Weg bis zur nächstliegenden Kachel) — der „Ersatzplatz bei unerreichbarem Platz“-Zweig aus B3 lief also genau dann, wenn nichts zu tun war, und las `slots[0]` (die Ids laufen ab 1). Die erste Korrektur (über die Slots-Einträge iterieren) nahm den Absturz weg, schickte den schon richtig Stehenden aber auf den Platz des Nachbarn: zwei Soldaten auf einer Kachel, und standen beide richtig, tauschten sie die Plätze. Endgültig: der Zweig ist gestrichen — wer auf seinem Platz steht, bleibt (ohne Weg untätig, wie der Vertrag sagt). Fall 5 der Gruppe `formation` stellt das mit festem Blick nach: (a) Nahkämpfer auf seinem Platz, Schütze vier Kacheln dahinter → er bleibt, der Schütze läuft auf den eigenen Platz, zwei verschiedene Kacheln; (b) beide auf ihren Plätzen → keiner rührt sich. Gegen die erste Korrektur rot (beide Meldungen), jetzt grün.
Abnahme (nach der Prüfung der Korrektur): `dotnet build AgeOfEvolutions.slnx` 0 Fehler · `dotnet test` 718/718 (der bekannte Wackler `HafenSchiffeTests.Kleine_Wiking_Startinseln…` fiel in 4 von 30 Läufen) · `tools/spielablauf formation` fünf Läufe = 15 von 15 Karten ganz durchlaufen und grün, beide Aufstellungen auf jeder Karte gemessen · `formation typauswahl leiste linksklick soldaten bewegen hover auswahl angriff schiffsklick` grün; `bewegen` in 13 Läufen einmal rot („verteilen“: drei Dorfbewohner auf einem Punkt — die Dorfbewohner-Verteilung, nicht der Aufstellungs-Marsch) · Sichtprüfung per Spielfoto (Scratchpad-Kopie mit Foto-Patch): 3 Miliz + 2 Bogenschützen, mit und ohne Dorfbewohner — Tasten, Symbole und Goldrahmen stimmen. Aus der ersten Fassung gemeldet und nicht nachgelaufen: `ai-pruefung` (einziger roter Check „Kein Gebäude zerstört“ auch auf HEAD rot) und die Vollregression (rot nur `anlegen`, `kampfklang`, `forschung`). **Offen:** die Filtertasten daneben tragen weiter ihren Namen über dem Bild („Bogensc…“, „Dorfbe…“ abgeschnitten); zweite Bautastenreihe und unterste Reihe überlappen 6 px (beides schon vor dieser Änderung).

**Belagerungsregeln, Bevölkerungsplätze, Tribok-Aufbau und Reparatur; Sparta mit Belagerungswerkstatt (F15)** (2026-11-15) — die offenen Punkte aus F15 (Eintrag Belagerungsbilder: „aus F15 weiter Flächenschaden und Mindestreichweite, Tribok nur gegen Gebäude mit Auf-/Abbauzeit, Bevölkerungsplätze, Reparatur“). Die Ausbildung stand schon in `f5c5764` (Werkstatt Q/W/E, Burg Q Tribok).

**Regelkern** (`src/AoE.Core/Combat/SiegeRules.cs`, reine Logik wie `BuildingCombat`, nach Kern-Typnamen — der Spieltyp „Catapult“ heißt im Kern „Mangonel“, die Umrechnung führt `CoreUnits.PopulationSlots`): Bevölkerungsplätze Rammbock 2, Mangonel 2, Tribok 3 (alles andere 1); **Mindestreichweite** Mangonel 3 Kacheln — in der Zielwahl nimmt er keine Kachel dentro des inneren Rings, und steht das Ziel schon drin, weicht `HandleAttack` nach außen aus (bis Mindestreichweite + Kampfplatz-Abstand) und wirft erst dann; **Fläche** Radius 1 Kachel Luftlinie um den Einschlag, Nebenleute bekommen die Hälfte des Hauptschlags (abwärts gerundet, mindestens 1) — auch der Flächenschaden des Triboks an der Wand trifft Einheiten im Radius; **nur Gebäude**: der Tribok nimmt keine Einheiten an und antwortet nicht automatisch; **nur der Tribok baut auf** (4 s) und ab (2 s); **Rammbock** schlägt gegen Einheiten höchstens 1 (`Unit.Attack` deckelt über `SiegeRules.DamageToUnits`; die 125 wirken weiter nur gegen Gebäude über `BuildingCombat.DamagePerHit`). Die Bockleiter bekommt Bogenrüstung +15 (`UnitTypes`: `AddArmorBonus(UnitClass.Archer, 15)`) — Pfeile prallen am Panzer ab.
**Bevölkerung:** `Player.AddUnit/RemoveUnit` summieren die Plätze (Enfernen nie unter 0); `TrainingQueue.Update` hat eine neue Überladung mit `slotsOf` — die vorderste Einheit bildet sich nur aus, wenn Bevölkerung + ihr Bedarf durch die Kapazität passt (die alte Überladung zählt wie bisher je eins).
**Tribok im Spiel** (`RTSGameplayScreen.Belagerung.cs`, `Unit.Deployed/Deploying/DeployTimer`): Taste **S** gilt nur, wenn ein eigener Tribok ausgewählt ist (sonst schaltet sie wie bisher den Setzmodus des Schießstands); Auf-/Abbau kippt — ein laufender Aufbau wird zum Abbau und umgekehrt. Aufgebaut steht er und feuert; ein Laufbefehl baut erst ab (2 s) und fährt dann. `UnitSave.Deployed` trägt den Zustand über den Spielstand (ältere Stände = abgebaut); ein laufender Auf-/Abbau wird nicht getragen — geladen steht das Gerät abgebaut und baut sich beim nächsten Gebäudeangriff selbst wieder auf.
**Reparatur** (Geräte in `Belagerung.cs`, Spiegel der Gebäude-Reparatur): linksklickt ein Dorfbewohner auf das eigene beschädigte Gerät, entsteht ein Auftrag — Kosten = Ausbildungspreis × fehlender Anteil (je Rohstoff mindestens 1), einmalig vorher abgezogen; Dauer = Ausbildungszeit × Anteil und läuft mit den angekommenen Dorfbewohnern (über `SpeedFactor`); der Auftrag ist einmal da, beigetretene Arbeiter kosten nichts; `UpdateDeviceRepair` hebt die Stärke je Bild über die Ausgangsstärke, Gerät tot oder gefahren → Auftrag weg, Arbeiter untätig. `Unit.RepairTarget` steht bewusst **nicht** im Spielstand — ein geladener Reparaturarbeiter wird untätig.
**Sparta** (`AiProfile.SiegePercent` 15 — Armee 25 % Nahkampf / 35 % Bogen / 25 % Reiter / 15 % Belagerung): `PlanArmyBuildings` stellt ab der **Ritterzeit** die erste Belagerungswerkstatt hin (Reserve 320 Holz, damit Werkstatt und Katapult-Ausbildung nicht um denselben Batzen streiten), `TrainMixedArmy` füllt den Fehlbetrag mit Katapulten (aus der Werkstatt, erst ab Ritterzeit) und der Miliz-Rückfall rechnet den Belagerungsanteil vom Deckel ab. Defense und Normal bleiben `SiegePercent 0` — nie eine Werkstatt.
**Prüfungen:** `SiegeRulesTests` 9 (Plätze, Mindestreichweite, Flächenradius und halber Flächenschaden, nur-gegen-Gebäude, Aufbauschalter, Rammbock-Deckel, Bogenrüstung am Rammbock, Gebäudeboni unverändert), `PopulationSlotsTests` 3 (Spieltyp-Umrechnung, Tribok bildet bei zwei freien Plätzen nicht aus, alte Überladung zählt wie bisher), `ArmyMixTests` um Katapult-Ausbildung und Werkstattbau erweitert (ab Ritterzeit, nicht feudal, nicht ohne Werkstatt, Normal/Defense nie). Neue Prüfgruppe `tools/spielablauf belagerung` → **BelagerungRegeln** je Karte: (1) Rammbock gegen eine Einheit: zwei Schläge in 4 s machen ≤ 2, aber nicht 0 Schaden; (2) Katapult wirft aus 1 Kachel nie, der erste Wurf kommt aus ≥ 2,5 Kacheln und die Fläche trifft den Nachbarn binnen 1 Kachel; (3) Tribok nimmt kein Einheitenziel, wirft nicht vor dem Aufbau, nach 15 s aufs Haus, steht aufgebaut still (Laufbefehl: erst 2 s abbauen, dann fahren); (4) Reparatur: Auftrag angenommen, Holz vorher ab, in 120 s voll hergestellt.
**Zwei Regressionen, die erst das Stufen-Duell showedu (`tools/ai-pruefung stufen 30 sparta defense duell`):**
1. **Sparta steckte in der Dunklen Zeit fest** — der Miliz-Deckel war durch den neuen Belagerungs-Anteil auf 25 % × 20 = 5 gefallen, unter die Aufstieg-Mindestarmee (6): die Armee wartete für immer unterhalb der Mindestruppe, statt aufzusteigen. Fix in `EconomyAi.TrainMixedArmy`: der Deckel bleibt nie unter `AgeUpArmy` (auch Defense/Normal berührt, war dort aber nie betroffen). ArmyMix-Test um die Fälle 5 (bildet weiter aus) und 6 (wartet) erweitert.
2. **Der Katapult bremste die Marschformation aus** — „in Form“ beim Marsch fiel von 74–84 % (2026-11-07) auf 30–63 %: mit 0,5 Tempo gegen Fußvolk 0,9 blieb das Gerät dauerhaft unter dem 80-%-Schritt-Schwellwert, und der Verband schritt immer ohne es weiter. Fix in `ArmyCommander`: der nächste Marschschritt wartet auch auf die nicht kämpfenden Geräte (Frist `StepTimeoutSeconds` 8 → 10 s hält den Marsch hinter Mauern lebendig). Neuer Test `Marsch_wartet_aufs_Katapult_und_geht_nach_der_Frist_weiter` (Mutante erkannt: Schrittschwelle ohne das Warte-Urteil zurückgebaut → rot). Nachher gemessen: 69 / 72 / 77 / 94 %.
Abnahme: `dotnet build AgeOfEvolutions.slnx` 0 Fehler · `dotnet test` **713/713** · `tools/spielablauf belagerung` grün (3 Karten, Regeln und Bilder) · `speichern` dreimal hintereinander grün auf allen Karten (ein früherer „Einheit 3 steht ohne Laden…“ war der bekannte Kartenwackler, nicht diese Änderungen) · `land` grün, dazu fünf frische Zufalls-Ägypten-Karten hintereinander grün (46–53 % Sand, Oasen grün, Palmen 53–91) · `stufen 30 sparta/defense/duell` mehrfach: Sparta steigt in 18–20 min auf, Stall + 7 Bogen + 5 Reiter, 1–2 Wellen; Rest ist der bekannte Normal-Wackler („griff in 0 von 2 Spielen an“, 0–3 von 4 über alle Läufe). **Offen:** der Becher des Katapults zeigt nach dem Wurf weiter seinen Stein (die Phasen 5–8 bräuchten einen leeren Becher — Bildarbeit); Reparaturauftrag und laufender Tribok-Aufbau überleben den Spielstand nicht (bewusst); Sichtprüfung im Spiel (Taste S am Tribok, Klick-Reparatur, Sparta-Welle mit Katapulten).

**Raubtiere lösen Flucht aus: gebissene Dorfbewohner fliehen und arbeiten außerhalb der Bissweite weiter (RF)** (2026-11-13) — Wunsch: „Raubtiere können übrigens auch Flucht auslösen“ (bisher arbeitete ein gebissener Dorfbewohner einfach weiter).
**Auslöser** (`RTSGameplayScreen.Raubtiere.cs`, `UpdatePredators`): beißt ein Bär, Wolf oder Wildschwein einen Dorfbewohner, flieht er (`StartFleeAnimal`) — außer er jagt das Tier (`PreyTarget`), hat ein Wildschwein selbst gereizt (`ProvokedBy`, Locken bleibt möglich) oder **läuft gerade** (Moving/Returning): Bär und Wolf verfolgen niemanden, wer vorbeiläuft, läuft weiter, und ein Laufbefehl — etwa zu einem Bauplatz hinter dem Tier — geht nicht verloren. Ohne diese Ausnahme blieb der Läufer der Gruppe `strassen` stehen (gebissen, geflohen, Befehl vergessen).
**Flucht** (`RTSGameplayScreen.Flucht.cs`): `FleeState.Animal` neben `From`; `FleePoint` heißt intern `FleePointFrom(unit, Vector2)`; `UpdateFlee` beendet die Flucht vor einem Tier, wenn es erlegt, verschwunden oder unsichtbar ist, und flieht neu, wenn es binnen 2 Kacheln steht (Wildschwein, das ihn verfolgt: binnen 7). `ResumeWork`: liegt die gemerkte Quelle in der **Gefahrenzone** eines Raubtiers, nimmt er die nächste gleiche Quelle außerhalb (`FindNearestSource`), sonst bleibt er untätig — vorher wäre er immer wieder in den Biss gelaufen.
**Gefahrenzone** (`TileMap.InPredatorDanger`, `PREDATOR_DANGER_EXTRA_TILES`): lebender Bär oder Wolf binnen Bissweite + 1 Kachel (2,25); Wildschweine zählen nicht (Jagdbeute). `TileMapGatherWorld.FindNearestSource` überspringt sie — auch beim Weitersuchen nach einer erschöpften Quelle und für die KI.
**Prüfungen:** 7 `RaubfluchtTests` (Zone, Bär/erlegter Bär, totes Tier, Wildschwein, Quellensuche mit/ohne Wolf); neue Gruppe `tools/spielablauf raubflucht` (`Raubflucht.cs`, 5 Fälle: Holzfäller flieht und sammelt außerhalb weiter, ohne erneut gebissen zu werden; Wolf erlegt → zurück an den alten Baum; Jäger und Miliz fliehen nicht; Wildschwein: Unbeteiligter flieht, Reizer nicht; Vorbeilaufen: gebissen, läuft weiter und kommt an). Mutantenlauf 8/8 erkannt. Umsetzung und Prüfgruppe schrieb die lokale KI nach Vertrag (RF1–RF4d in `tools/ollama-agent/tasks.json`, je 6–75 s); in RF4 habe ich einen reinen Compilerfehler (CS0136, Schleifenvariablen `x`/`y` gegen ein späteres `var (x, y)`) von Hand behoben (Schleife auf `qx`/`qy`).
**Nachtrag Spielstand (gleicher Tag):** nach der Vollregression war `speichern` in 3 von 5 Läufen rot (einmal mit `ArgumentOutOfRangeException`), auf HEAD nie — seit Raubtiere Flucht auslösen, floh im Speicher-Szenario oft ein Dorfbewohner, und der Fluchtzustand stand ausdrücklich nicht im Spielstand: geladen stand er untätig am Fluchtpunkt und hatte seine Arbeit vergessen. Jetzt trägt `UnitSave` `ResumeJob` (GatherJobState), `ResumeSite` (Gebäudeindex), `Fleeing`, `FleeFrom` (Einheitenindex), `FleeAnimalX/Y` (Kachel des Tiers), `FleePointX/Y` und `FleeCalm`; `SaveGameMapper` speichert/lädt die gemerkte Arbeit, `CaptureSave` ruft `CaptureFlee`, `RestoreWorld` ruft `RestoreFlee` (`RTSGameplayScreen.Flucht.cs`). Ältere Stände ohne die Felder laden ohne Flucht. **Kartenrand:** `FleePointFrom` sortiert Punkte mit negativem X oder Y aus — `WorldToGrid` schneidet mit `(int)` Richtung null ab, ein Fluchtpunkt bei X = −27 galt als Kachel 0 und der Dorfbewohner lief aus der Karte (Ursache der wackelnden Gruppe `flucht`). Prüfungen: 4 `FluchtSpielstandTests` (Ringschluss über JSON, leer ohne Flucht, alter Stand, verschwundenes Gebäude), `raubflucht` Fall 6 „Spielstand“ (geladen flieht er weiter, hat die Arbeit noch und steht nach 30 s an derselben Stelle und Quelle wie ohne Laden); Mutanten 3/3 erkannt (Flucht nicht wiederhergestellt, Arbeit nicht geladen, Tier vergessen). Lokale KI: SV7–SV9 je 15–17 s, alle im ersten Anlauf angenommen. `flucht raubflucht speichern` im Repo 4×, im Spiegel 6× hintereinander grün.
Abnahme: `dotnet build AgeOfEvolutions.slnx` 0 Fehler · `dotnet test` **681** (680 grün, rot nur der bekannte Zufallskarten-Wackler `HafenSchiffeTests.Kleine_Wiking_Startinseln…`, einzeln wiederholt grün) · `tools/spielablauf raubflucht flucht strassen raubtiere jagd speichern` grün · Vollregression (79 Gruppen, 3 Karten) zweimal: rot nur, was auch auf HEAD rot ist oder wackelt (A/B in einer HEAD-Kopie): `neubauten` (Hafen „D“), `zielwechsel` (auf HEAD auf allen Karten rot — der Soldat schaltet nach A nicht auf B um, B-Dorfbewohner flieht), dazu wechselnd `blick`, `anlegen`, `autoantwort`, `sichtkontakt`, `forschung`, `beschuss`, Holzfällerlager (`bauen`), `land`, `strassen`. **Offen:** Türme lösen weiter keine Flucht aus; die Gefahrenzone ist eine Momentaufnahme (wandert der Wolf an die neue Quelle, flieht der Dorfbewohner erneut).

**Gleiches Lauftempo für Fußvolk, nur Reiter schneller** (2026-11-13) — Wunsch: „Ich würde keinen keinen Unterschied machen zwischen Dorfbewohner, Miliz und Bogenschützen was das Tempo angeht. Nur die Reiter sind schneller“. Neu `UnitSpeeds.Foot` (0,9 = bisheriges Dorfbewohner-Tempo, damit Sammelwege und Bauzeiten gleich bleiben) in `src/AoE.Core/Entities/UnitTypes.cs` für Dorfbewohner, Miliz, Speerkämpfer, Bogenschütze, Plänkler und Mönch (vorher 0,8 / 0,75 / 0,7 / 0,75 / 0,85); Späher 2,7, Ritter und Kamelreiter 2,25 bleiben, Belagerung (0,6/0,5/0,4) bleibt langsamer, Schiffe unverändert. Damit holt auch Infanterie einen fliehenden Dorfbewohner ein (die offene Balancefrage aus B2). Test `FootUnits_ShareOneSpeed_OnlyRidersAreFaster` (über `CoreUnits.Create`, also auch Langbogen, Schwertkämpfer usw.). **Hinweis:** `UnitType.CavalryArcher` („Berittener Schütze“) läuft über die Bogenschützen-Klasse und damit im Fußtempo — er ist nicht ausbildbar; wird er es, braucht er eine eigene Kernklasse mit Reitertempo.

**Drei Fehler: Dorfbewohner fliehen und arbeiten weiter, Klick aufs Transportschiff steigt ein, Soldaten laufen in Aufstellung (B1–B3)** (2026-11-08) — Wünsche: „Dorfbewohner hören auf zu Arbeiten nach einem Angriff. Dorfbewohner sollten flüchten nicht angreifen da sie keine Krieger sind. Ist der Angriff vorbei müssen sie wieder die Arbeit aufnehmen wo sie vorher dran waren und das selbständig.“ — „wenn ein oder mehrere Dorfbewohner ausgewählt ist und man ein Transportschiff anklickt, soll nicht das Schiff ausgewählt werden sondern die Dorfbewohner sollen an board gehen. Nur wenn keine Dorfbewohner ausgewählt sind, kann das Schiff mit links klick ausgewählt werden.“ — „Wählt man zum Beispiel Bogenschützen aus und es ist mehr als einer ausgewählt müssten sie immer sich in Formation Bewegen und sich hinstellen. Der Zielpunkt ist nur der Zentrum der Aufstellung. Das Gleich gilt für alle Arten von Soldaten.“ Alle Rümpfe und Prüfgruppen schrieb die lokale KI nach Vertrag (Aufgaben B1a–B3g, B2i in `tools/ollama-agent/tasks.json`).
**B1 Schiffsklick:** `LeftClick` prüft vor der Einheitenauswahl `OwnTransportUnder` (`RTSGameplayScreen.Schiffe.cs`, Trefferrechteck wie `OwnTransportAt` um 10 px geweitet, vorderstes Schiff gewinnt): sind Landeinheiten ausgewählt, steigen sie mit `BoardUnits` ein, statt das Schiff auszuwählen; ohne Landeinheiten wählt der Klick das Schiff wie bisher.
**B2 Flucht:** neue Teildatei `RTSGameplayScreen.Flucht.cs`. Ein getroffener Dorfbewohner ohne eigenes Angriffsziel schlägt nicht mehr zurück (`HandleAttack`), sondern flieht (`StartFlee`): er merkt sich Sammelauftrag bzw. Baustelle (`Unit.ResumeJob`/`ResumeSite`, nur bei der ersten Flucht), läuft 6 Kacheln vom Angreifer weg (`FleePoint`: Fächer von ±150° um die Gegenrichtung, erreichbare Kachel mit dem größten Abstand) und flieht erneut, solange der Angreifer bedroht (2 Kacheln nah oder auf ihn aus und 7 Kacheln nah). Ist der Angreifer tot oder fort, oder war 2,5 s Ruhe am Fluchtpunkt, nimmt er die alte Arbeit selbst wieder auf (`ResumeWork`: Baustelle über `AssignBuilder`, Sammeln über `FollowJob` zur Quelle). Ein neuer Befehl beendet die Flucht; auf Befehl kämpft er weiter; Soldaten wehren sich wie bisher. Nebenbei behoben (vorbestehend, durch die Rückkehr sichtbar): lag der Arbeitsstandpunkt auf einer Kachelecke, fand `FindPath` (Start = Ziel) keinen Weg und der Dorfbewohner blieb untätig — `FollowJob` wertet die Kachel des Standpunkts jetzt als angekommen.
**B3 Aufstellung:** neue Teildatei `RTSGameplayScreen.Formation.cs` und in `AoE.Core/Ai/Formation.cs` `AnchorForCenter` (Anker so, dass die Mitte der Aufstellung auf dem Klick liegt) und `SlotsByPosition` (wer vorn/links steht, bekommt den vorderen/linken Platz — keine Kreuzungen). Ein Laufbefehl für mehrere Soldaten (alles außer Dorfbewohnern und Schiffen) stellt sie wie die KI-Armee auf: Nahkämpfer vorn, Bogenschützen und Belagerung dahinter, Reiter an den Flanken, eine Kachel frei zwischen Nachbarn, Blick vom Schwerpunkt zum Klick; auch der Klick auf Baum, Stein oder Gold ist für Soldaten ein Laufbefehl. Gleichschritt: `SyncMarch` misst je Einheit den wirklich gelaufenen Weg (`PulledLength`, abgekürzt wie `StepAlongPath`) und bremst die Schnellen (`MarchFactor`, mindestens 0,25, `MarchPace` in `StepAlongPath`) — alle kommen zugleich an. Ein einzelner Soldat läuft genau auf den Punkt, Dorfbewohner verteilen sich wie bisher.
**Prüfungen:** neue Gruppen `tools/spielablauf schiffsklick` (Wiking, Klick über `LeftClick` wie im Spiel: zwei Dorfbewohner ausgewählt → beide steigen ein und bleiben ausgewählt, das Schiff nicht; ein Soldat ausgewählt → steigt ein; nichts ausgewählt → das Schiff wird ausgewählt, auch beim zweiten Klick), `flucht` (6 Fälle: Sammeln–Angriff–Flucht–Rückkehr zum selben Baum, Baustelle, auf Befehl kämpfen, neuer Befehl beendet die Flucht, Soldaten wehren sich, Angreifer gibt auf; 24/24 Karten, 9/9 Mutanten) und `formation` (12 Soldaten: verschiedene Zielkacheln mit Abstand 2, Mitte ≤ 1 Kachel vom Klick, Schützen hinten, Reiter außen, Ankunftsspanne ≤ max(3 s, 25 %), jeder auf seinem Platz, einzelner exakt, gemischt mit Dorfbewohnern; 18/18 Karten, Spanne 0,02–0,67 s, 9/9 Mutanten). 7 neue `FormationTests` (Anker, Mitte, Zuordnung nach Lage). `kampfklang` (Zweikampf Miliz–Dorfbewohner: der Dorfbewohner kämpft auf Befehl) und `zielwechsel` (A und B mit 1 LP — fliehende Dorfbewohner holt die Miliz sonst nie ein) angepasst.
Abnahme: `dotnet test` **675/675** · Vollregression am 2026-11-13 nachgeholt (siehe RF oben): rot nur vorbestehende bzw. wackelnde Gruppen, `zielwechsel` schon auf HEAD rot. **Offen / zu entscheiden:** Dorfbewohner (Tempo 0,9) sind schneller als Miliz (0,8) und Bogenschützen (0,7) — fliehende Dorfbewohner holt Infanterie nie ein, nur Reiter (in AoE II ist es umgekehrt). Die KI-Abwehr befiehlt eigenen Dorfbewohnern weiterhin den Angriff (auf Befehl → keine Flucht); Raubtiere und Türme lösen keine Flucht aus (Raubtiere erledigt 2026-11-13, RF); Flucht/Rückkehr wird nicht im Spielstand gespeichert (erledigt 2026-11-13, siehe RF-Nachtrag). Vorbestehend rot (auch ohne B1–B3 gemessen): `neubauten` erwartet die Bauleiste noch ohne Hafen („D“), dazu Flackern in `forschung`, `kampfklang`, `anlegen`, `sichtkontakt`, `schlachten`. Sichtprüfung durch den Nutzer im Spiel.

**Belagerungswaffen im Spiel sichtbar: Stand-, Fahr- und Angriffsbilder, Steinwurf (F15)** (2026-11-08) — Wunsch: „die Belagerungs Waffen werden noch nicht Dargestellt im game. Fehlen da noch die Bilder dazu?“ — ja: Rammbock, Katapult und Tribok hatten weder Bild noch Zeichenweg und erschienen als 12×12-Quadrat; die Entwürfe lagen nur blau in `tools/bilder/ausgabe/belagerung`.
**Bilder:** Standbilder (blau/rot) von Rammbock, Katapult (Mangonel), Tribok und abgebautem Tribok, dazu je acht Angriffsphasen aus `tools/bilder/teilanim.py` (Rammbalken stößt, Wurfarm schnellt hoch, Gegengewicht fällt) — 56 PNG in `Content/Einheiten` + mgcb, Gruppe `teilanim` in `bilder.json`; die Angriffsphasen liegen auf größerer Leinwand im Maßstab des Standbilds, die Räder an derselben Stelle. teilanim.py kann neu `fuellen`, `rumpf_kopie`, `weg`, `kruemel`, `verlaengern_in` und `ohne` in Masken (`docs/Bilder-erzeugen.md`). Die vorhandenen Steinbilder `Effekte/stein`, `stein_gross` stehen jetzt in der mgcb.
**Spiel:** neue Teildatei `RTSGameplayScreen.Belagerung.cs` — `SiegeSprites` (Breite in Welteinheiten: Rammbock 44, Katapult 44, Tribok 72, abgebaut 68; Dorfbewohner 24 hoch), `LoadSiegeSprites`, `DrawSiege`: die Geräte rollen statt zu wippen (leichtes Rumpeln nach der Strecke), spiegeln nach Fahrt- bzw. Zielrichtung, der Tribok fährt abgebaut; beim Angriff die Phase im Schlagtakt (`SiegeAttackFrame`: der Rammbock stößt genau beim Treffer, Katapult und Tribok lassen den Stein so früh los, wie er fliegt); Schlagschatten und Hover wie bei den Figuren. Trefferfläche, Auswahlrahmen und Lebensbalken so groß wie das Bild (`SiegeWorldRect` in `UnitWorldRect`). Katapult und Tribok werfen Steine statt Pfeilen (`Arrow.Stone`, `StoneFlight` 0,45–1,3 s, höherer Bogen `STONE_ARC`, Wurfpunkt Becher/Schlinge am Bild gemessen, `DrawStone` drehend mit Bodenschatten); Treffer und Schaden unverändert.
**Prüfungen:** neue Gruppe `tools/spielablauf belagerung` — von der lokalen KI nach Vertrag geschrieben (F15b, nach zwei Rückmeldungen angenommen; F15c Kartenrand): StoneOf/IsSiegeType/StoneFlight, Trefferfläche je Gerät, Katapult aufs Haus (Stein 1 aus dem Becher, Wurfbild springt beim Loslassen von 3 auf 4, jede Landung beim Treffer, alle acht Bilder), Tribok (großer Stein, Haus fällt), Rammbock (Bild 5 beim Treffer, kein Geschoss). 30 Zufallskarten grün, 10 von 10 Mutanten erkannt. Fotoreihe in einer Scratchpad-Kopie (Wurf, Flug, Einsturz, abgebauter Tribok).
Abnahme: Build WindowsDX 0 Fehler, 0 Warnungen · `dotnet test` **664/664** · Startprobe DX · `tools/spielablauf belagerung werkstatt pfeile beschuss kampfbild zielen autoantwort` grün (3 Karten). **Offen:** der Becher des Katapults zeigt nach dem Wurf weiter seinen Stein (die Phasen 5–8 bräuchten einen leeren Becher); aus F15 weiter Flächenschaden und Mindestreichweite, Tribok nur gegen Gebäude mit Auf-/Abbauzeit, Bevölkerungsplätze, Reparatur; Sichtprüfung durch den Nutzer im Spiel.

**Schlachten & Angriffs-Formationen geprüft: Fußsoldaten vorne, Bogenschützen hinten, koordinierte Angriffe** (2026-11-07) — Wunsch: „Danach könntest du allgemein Schlachten prüfen und ob auch Angriffs Formationen eingehalten werden. Also Fusssoldaten vorne Bogenschützen hinten. Koordinierte Angriffe etc“.
**Ergebnis: alles erfüllt.** `tools/ai-pruefung stufen` (4 Spiele à 30 min, EXIT 0): **This is Sparta** — Welle marschiert und greift an (Wellen 2 und 3, Fernangriffe 68/154), **Schützen hinten 92/92 und 52/52 (100 %**, Abnahme ≥ 70 %), Marsch in Form 75 %/54 % (≥ 50 %), Abstand ≥ 2 Kacheln 254/254 und 409/409 (100 %, ≥ 80 %), Reiter greifen im Schwall an und ziehen sich zurück (24 Schwall/21 Rückzug, 5/4), Stall + Bogenschützen + Reiter aufgebaut. **Defense** — keine Angriffswelle (Wellen 0, Fernangriffe 0), 2 Wachtürme, Bogenschützen, Heimgruppe 92 %/60 % auf dem Platz, Abstand 380/380 und 152/152. **Normal** — griff in 3 von 4 Spielen mit Wellenstärke selbst an (Bilanz-Abnahme erfüllt). `spielablauf` Kampfgruppen 3 Karten grün: Kampfbild (Schlagbilder, Blick zum Gegner links/rechts), Auto-Antwort (naher untätiger Soldat greift den Feind von selbst an, 12 Kacheln fern bleibt er ohne Ziel), Sichtkontakt (Vorbegänger im Vorbeigehen, Späher-Verfolgung nach ~2 s aufgegeben), Zielwechsel (Soldat weicht automatisch auf den nächsten Gegner um), Soldaten, Pfeile, Beschuss, Schlag, Zielen, Verteidigung. `dotnet test`: FormationTests 18, ArmyCommanderTests 30, ArmyMixTests 18 — alle grün (Gesamt 664/664).
**Gefunden (vorbestehend, nicht behoben):** `spielablauf blick` flackert — „Dorfbewohner steht genau über/unter der Quelle, obwohl daneben Platz ist“: 3 von 4 Läufen mit Standpunkt-Patch, 5 von 8 Läufen ohne (A/B, je 1 Karte, neue Zufallsmap pro Lauf) — also unabhängig vom Standpunkt-Patch, kartendependent. `StandCell` bestraft über/unter-Stand (+1e9) und bevorzugt Seitlich, aber auf manchen Karten wird trotzdem die Kachel über/unter der Quelle gewählt, obwohl Seitlich frei ist; Root Cause offen (Walkability-Ansicht von `StandCell` vs. Testmessung). Dazugehörig die vorbestehende Flakiness an „Schlachten“ (Wildschwein-Auftrag verfällt), „Türen Abgabe“, „Holzfällerlager“ — ebenfalls seedabhängig, nicht ursächlich behoben.
**Offen:** ob die vorbestehende Flakiness (Blick/Schlachten/Türen/Holzfällerlager) ursächlich behoben werden soll — alle sind seedabhängige Kartenlayout-Fälle, die isoliert und in den meisten Läufen grün sind.

**Arbeitsstandpunkt: Dorfbewohner arbeitet in halber Kachel an Quelle, in viertel Kachel an der Bauwand** (2026-11-07) — Wünsche: „baut ein Dorfbewohner etwas oder erntet es beeren ist er zu weit entfernt. Er muss näher als ein Kachel sein. Etwa eine halbe kachel wäre besser“ und „und das gleiche gilt dann auch wenn dorfbewohner bäume hacken. Immer mindestens helbe Kachel abstand oder Näher muss der Dorfbewohner dran sein“. Bisher stand der Dorfbewohner im Mittelpunkt der benachbarten Kachel — volle eine Kachel von der Mitte von Beeren, Baum oder Stein und von der Hauswand.
**Kern:** `RTSGameplayScreen.cs` rechnet die Laufzielpunkte neu: `WorkStandPoint` (Ressourcenquelle) nimmt die Mitte zwischen dem Mittelpunkt der Standkachel (aus `StandCell`) und dem Mittelpunkt der Quellkachel — seitlich eine halbe Kachel, diagonal 0.25 × Wurzel 2 ≈ 0.71; liegt der Standpunkt auf einer nicht begehbaren Kachel, bleibt er auf der Standkachel (dann bleibt es die alte volle Kachel, der Dorfbewohner steht trotzdem auf Begehbarem). `BuildStandPoint` (Baustelle) rückt den Standpunkt um eine viertel Kachel von der Kantenmitte der Standkachel in Richtung des Grundflächen-Rechtecks (`Buildings.Rect`) — Seitenstand 0.25, Eckstand 0.25 × Wurzel 2 ≈ 0.35; steht die Kante in die falsche Richtung oder ist die Wand zu nah (unten 0.15), rückt er nicht. `GatherPhase.ToSource` und `AssignBuilder` setzen `unit.TargetPosition` auf den neuen Punkt; steht er bereits in der Standkachel und der Pfad ist leer, geht er direkt auf den Punkt.
**Prüfungen:** neue Gruppe `tools/spielablauf standort` — Beere, Baum, Stein: der Dorfbewohner beginnt mit der Ernte (State Gathering) und steht dabei 0.40–0.78 Kacheln von der Quellenmitte (halbe Kachel seitlich, ~0.71 diagonal, nie die alte volle Kachel); Haus: 0.15–0.41 Kacheln von der Grundfläche (viertel Kachel an der Wand, 0.35 an der Ecke).
Abnahme: `dotnet build AgeOfEvolutions.slnx` 0 Fehler · `dotnet test` **664/664** · `tools/spielablauf standort` 3 Karten grün (Beere/Baum/Stein 0.74–0.76 Kacheln Abstand, Haus 0.35 an der Wand) · große Regression (22 Gruppen, 3 Karten) flackert an „Schlachten“ (Wildschwein-Auftrag verfällt nicht), „Türen Abgabe“ und „Holzfällerlager“ — A/B-Lauf: **die Flakiness ist vorbestehend**, mit ausgedrehtem Standpunkt-Patch fällt derselbe Wildschwein-Test (2 von 6 Läufen) und derselbe Holzfällerlager-Test (2 von 3 Läufen) ebenfalls aus, jede Karte zieht eine neue Zufallsmap, dieselben Gruppen laufen isoliert sonst grün. **Offen:** Sichtprüfung durch den Nutzer im Spiel (Ernte und Bauen: Abstand zur Quelle/Wand); die vorbestehende Regression-Flakiness an Schlachten/Türen/Holzfällerlager ist noch nicht ursächlich behoben (Root Cause offen).

**Dorfbewohner steigen ins Transportschiff ein: Auswahl + Klick, auch aus dem Inselinneren, auch am Schiffsrand** (2026-11-07) — Wunsch: „wird ein oder mehrere dorfbewohner ausgewählt und klickt man auf ein Transportschiff sollen die Dorfbewohner zum Schiff und an board. Das scheint so noch nicht sauber zu gehen“.
**Analyse (Reproduktion `tools/spielablauf anlegen`):** zwei Fehler: (1) die Trefferfläche des Schiffs (ShipWorldRect) war exakt so groß wie das Bild — ein Klick auf Bug, Heck oder Segel (Bildrand) zählte nicht aufs Schiff, sondern fiel durch in einen Laufbefehl (der Dorfbewohner lief ans Wasser, es passierte nichts); (2) `BoardUnits` berechnete eine einzige Anlegestelle aus dem Gehbereich der *ersten* ausgewählten Einheit — Einheiten in einem anderen Waldstück (oder hinter Gebäuden) kamen nicht hin, gaben still auf (BoardShip null, keine Meldung).
**Fix** (`RTSGameplayScreen.Schiffe.cs`): `OwnTransportAt` weitet das Trefferrechteck um 10 px (Bug/Heck/Segel zählen). `BoardUnits` gibt **jede** Einheit ihre eigene Anlegestelle (`TileMap.Landing` an ihrer eigenen Landmasse, nur zu Fuß erreichbar); das Schiff fährt an die Stelle, an der die meisten Einheiten warten (Gleichstand: näher an der Gruppenmitte); eine Einheit ohne erreichbare Anlegestelle behält ihren Auftrag und die Leiste meldet die neue `SHIP_NO_WALK_MESSAGE` („Einige Einheiten erreichen die Anlegestelle nicht“) — auch bei der letzten Aufgabe in `UpdateShips` statt Schweigens.
**Prüfungen:** neue Gruppe `tools/spielablauf anlegen` (Standardkarte Wiking — die Testkarte-Startinsel ist zu klein; Dorfbewohner nur auf Kacheln fern lebender Raubtiere: (1) ein Dorfbewohner aus dem Inselinneren steigt ins Schiff am Hafen ein, (2) drei verstreute (Küste/Mitte/innen) steigen gemeinsam ein, (3) das Schiff fährt mit 4 Passagieren 8–14 Kacheln ins freie Wasser und kommt für den fünften zurück, (4) der Klick auf die Bug-Kachel zählt aufs Schiff — bei vollem Schiff die Meldung „Schiff voll“ statt Leerlauf).
Abnahme: `tools/spielablauf anlegen` grün (5/5 an Bord, 0 Verstöße) · `dotnet test` **664/664** · vollständige Regression (3 Karten, alle Gruppen) grün. **Offen:** Sichtprüfung durch den Nutzer im Spiel (Mehrfachauswahl → Schiff anklicken).

**Wolf- und Wildschwein-Balance: die Angreifer tragen Schaden ab, der Dorfbewohner wehrt sich mindestens doppelt so stark (RT5)** (2026-11-07) — Wünsche: „die wölfe scheinen etwas zu stark zu sein. Sie dürfen keine Dorfbewohner besiegen .. erst ab 4 wölfen“, dann überarbeitet: „Das Problem wenn ein Wolf angreift und zu viel Schaden macht wurde nicht optimal gelöst. Angriffe von einem oder mehreren Wölfe sollen schon noch Schaden verursachen nur nicht so viel. Heisst ein Dorfbewohner macht mindest[d]tens doppelt so viel Schaden am Wolf oder Wildschwein wie umgekehrt.“
**Kern:** neue Regel `Zivilistenschaden` in `TileMap.UpdatePredators` (`TileMap.Raubtiere.cs`): beißt ein **Wolf oder Wildschwein** einen Arbeiter/Zivilisten (Dorfbewohner, Bauer), trägt der Schlag höchstens die Hälfte des eigenen Schlages des Opfers ab (`victim.AttackPower / 2`, mindestens 1) — bei 3 Angriffskraft des Dorfbewohners also **1 je Biss** (Wolf 3→1, Wildschwein 5→1). Der Biss läuft weiterhin (Takt, Animation, Trefferklang, Beschussmeldung) — nur der Schaden ist gedämpft. Gegen **Soldaten** (Miliz, Bogenschütze, Reiter, …) schlagen Wolf, Sau und Bär mit voller Artenschlagstärke zu — die Regel betrifft nur Dorfbewohner. Der **Bär** ist ausgenommen (wie gewünscht der Einzeltöter: 80 LP / 6 Schaden alle 2 s gegen Dorfbewohner mit 25 LP — rechnerisch besiegt er einen einzelnen, gegen zwei verliert er nach etwa 10 Takten; Test simuliert den fairen Kampf). Die am selben Tag eingeführte Rudel-Regel (0 Schaden unter 4 Wölfen; `WolfVillagerPackMin`/`WolfPackRadiusTiles`, `LiveWolvesNear`) ist als nicht optimal wieder entfernt.
**Prüfungen:** 7 `RaubtiereTests` für die Regel (einzelner Wolf beißt den Dorfbewohner nur schwach, mehrere Wölfe ebenso schwach — keine Rudelverstärkung, Wölfe schlagen Soldaten voll zu, Wildschwein beißt den Dorfbewohner nur schwach, Wildschwein schlägt Soldaten voll zu, Bär schlägt den Dorfbewohner allein voll zu, Bär erlegt höchstens etwa zwei Dorfbewohner).
Abnahme: `dotnet test` **664/664** · `tools/spielablauf raubtiere raubtieranim wild schafe jagd` auf 3 Karten grün (Wildschwein wehrt sich: Biss 25→24 LP; Wildschwein locken unverändert; Miliz-Gegenwehr erlegt den Wolf) · vollständige Regression (3 Karten, alle Gruppen) grün. **Offen:** Sichtprüfung durch den Nutzer (Einzelwolf gegen Dorfbewohner im Spiel).

**Landarten: Ägypten- und Wiking-Karten wählbar im Hauptmenü** (2026-11-07) — Wunsch: „Ich würde gerne noch Egypt und Wiking Style der Karte generieren lassen können. Würde ich auch im Menü unter KI typ zur Auswahl anzeigen. Bei Egypt wird es weniger Bäume und weniger Gras haben, dafür mehr "Sand" Flächen und Palmen. Bei Wiking wird es Inseln geben aber das meiste der Karte wird aus Wasser bestehen.“, später (2026-11-07) die Oasen: „auf der Egypt Karte sollte in der nähe von Palmen auch meist etwas Wasser sein“ und „und um das wasser etwas mehr grün drum herum“.
**Kern:** neues Enum `MapStyle` (Europa, Ägypten, Wiking) mit `MapSettings.ForStyle` in `AgeOfEvolutions.Core/Data/MapSettings.cs` — Europa bleibt die alte `ForSize` unverändert, Ägypten setzt Sand-Wahrscheinlichkeit 0,85, wenige Seen ohne Fische (Oasen, `LakesMin/Max` halbiert statt 0), Wiking zusätzlich `IslandsMin/Max` und `IslandRadiusMin/Max` (neue Eigenschaften). `TileMap` trägt die `Style` (neuer Konstruktor; `CreateBlank` und die Spielstand-Übernahme setzen sie) und zweigt in `InitializeRandomMap`: Wiking = `PlaceIslands` (zwei Startinseln in diagonalen Ecken mit Radius `Width/12`, mindestens 5, dazu `IslandsMin..IslandsMax` weitere mit Radius aus `IslandRadiusMin/Max`), `ConnectIslands` verbindet alle Inseln mit 3 Kacheln breiten Sandbrücken per Prim-Algorithmus und `ChooseStartPositionsOnIslands` stellt die Stadtzentren 4 × 4 auf Startinseln (an der Kantenüberhang geklemmt); Ägypten = `GetRandomTileType` liefert Sand und 15 % Wiese, dazu die Oasen: um jeden See wandert `AddGreenBanks` Sand in Chebyshev-Abstand 2 (`GREEN_BANK_DEPTH`) zu Wiese (das grüne Oasenufer), `AddBeaches` baut dort keinen Sandstrand, und `PlacePalmCenters` stellt mindestens die Hälfte der Palmenhaine (Waldklumpen) auf Wiese, die das Wasser in 3 Kacheln (`PALM_WATER_RANGE`) sieht — „meist“ nach dem Wunsch, der Rest rutscht in die Wüste. Holz-, Stein-, Gold- und Schafklumpen suchen auf Wiking zwingend Land (`needLand`), Beerenbüsche und auf Ägypten auch Schafe dulden Sand — sonst gäbe es Karten ohne Nahrung.
**Menü:** neuer Eintrag „Land: Europa/Ägypten/Wiking“ unter „KI: …“ (Index 3, `MainMenuScreen.NextLand`), gespeichert in `AgeOfEvolutionsSettings.MapStyle`. Neues Spiel und Spielstand tragen die Landart weiter (`SaveGame.MapStyle`, ältere Stände = 0 = Europa).
**Bilder:** Palmen (`Baeume/palme` + Fällstufen) werden optional geladen, bei fehlendem Bild bleiben die europäischen Bäume — Generierung mit dem Bildtool ist offen (ComfyUI war offline).
**Prüfungen:** neue Gruppe `tools/spielablauf land` (je Landart Kartenzusammensetzung, TCs auf Land; Ägypten: Oasen da (Wasser > 0), kein Sand direkt am Wasser — das grüne Oasenufer — und mindestens die Hälfte der Palmenhaine in 6 Kacheln am Wasser; auf Wiking Brückenverbindung per BFS zwischen den TCs) und neue Gruppe `tools/ai-pruefung land` (je Landart zwei KIs, 18 min, normaler Startvorrat: um beide START-Dorfzentren innerhalb 30 Kacheln alle vier Rohstoffe — die KI kann das Dorfzentrum aufwerten und verlegen, deshalb Startposition, nicht das Ende; beide KIs aktiv; beide Seiten sammeln nachweislich, gemessen über Sammelzustand und Nettogewinn pro Schritt, denn „Bestand über Start“ allein täuscht, weil Startreserven abgebaut werden; Sieg/zerstörtes Gebäude/Beobachtung eines Angriffs - ohne Kampf nur eine Warnung, denn ob die KIs greifen, ist ihre Angelegenheit; Ägypten: Oasen da und kein Sand direkt am Ufer; Wiking: Hafen und Transportschiffe bauen, Soldatenübersetzen oder Fährdienst der KI - bleibt das Übersetzen aus, ist es nur eine Warnung, denn ob die KI die Fähre fährt, ist ihre Angelegenheit).
Abnahme: `dotnet build AgeOfEvolutions.slnx` 0 Fehler, 0 Warnungen · `dotnet test` **665/665** · `tools/spielablauf land menue karten faellen speichern` grün · `tools/spielablauf land` 10/11 (1 Lauf rot an der Europa-Referenz: „keine Schafe“, vorbestehende Flakiness, Ägypten und Wiking grün) · `tools/spielablauf raubtiere raubtieranim wild schafe speichern kampfklang` grün · `tools/spielablauf angriff zielen verteidigung kampfbild zielwechsel bewegung autoantwort pfeile schatten karten menue zeitalter leiste auswahl` grün (3 Karten) · `tools/ai-pruefung land` grün, „Alle Prüfungen ok“ (Europa 75 % Wiese, Ägypten 74 % Sand / 2 % Wasser mit Oasen am grünen Ufer, Wiking 69 % Wasser; auf Ägypten fiel ein Holzfällerlager, Wiking-Fährdienst nur Warnung — die KI fährt die Fähre nicht). **Offen:** Palmen-Bilder generieren (ComfyUI war offline); in den kurzen 18-min-Läufen fällt nur gelegentlich ein Gebäude — ohne Belagerung (F15) wie im Basisverhalten.

**Fällstufen: Bäume fallen beim Holzschlagen in Stufen, ein Baum nach dem anderen** (2026-11-07) — Wunsch: „was noch fehlt ist beim Abbau der Bäume die Zwischenschritte, also gefällter Baum und 1-2 Stände bis zum kompletten Abbau eines Baumes“. Bisher stand jede Waldkachel voll, bis der letzte Baum weg war.
**Kern:** eine Waldkachel trägt zwei Bäume (TreeSpots), die nacheinander fallen. `Tile.TreeStage(order, trees)` sagt je Baum: 0 steht, 1 gefällt mit Krone, 2 zwei Stammstücke, 3 ein Stammstück, 4 nur der Stumpf — jeder Baum trägt seinen Teil des Startvorrats (120 Vorrat, zwei Bäume: der erste fällt in seinen 60, der zweite in den nächsten 60). `TileMap.WOOD_AMOUNT` (100) ist der Grundvorrat einer Waldkachel, ein Waldklumpen trägt bis zur Hälfte mehr (100–150).
**Bilder:** je Baumart vier Stufen `_gefaellt`, `_stamm2`, `_stamm1`, `_stumpf` in `Content/Baeume` (8 Arten, 32 PNG, mgcb), aus dem stehenden Baum geschnitten, damit Stammfuß und Grund identisch bleiben — neu `tools/bilder/faellen.py`. Fehlt eine Stufe, steht der Baum in dieser Stufe weiter.
**Spiel:** `DrawFelledTree` zeichnet die Stufe in der Größe des stehenden Baums, der Stammfuß (Anker (72, 176) im Bild, `FELL_TEX_SCALE` 0,5) liegt am Stammfuß am Boden, ohne Wind, mit dünnem Konturschatten (0,35); je Kachel fällt derselbe Baum zuerst (`FellOrder` aus der Lage), die Wurfseite nach links oder rechts bleibt fest (`FellsLeft` aus dem Look). Spielstand: `ResourceStart` wie bei Stein und Gold; ältere Spielstände nehmen für Holz `WOOD_AMOUNT`, damit ein unberührter Wald sicher steht.
Prüfungen: neue `FaellstufenTests` (19: Reihenfolge der zwei Bäume durch alle Stufen, nie zurück, der zweite fällt erst bei Stumpf des ersten, unberührt ohne Startvorrat, ungerade Startvorräte); neue Gruppe `tools/spielablauf faellen` (drei Dorfbewohner schlagen 36 Holz an einer Randkachel: Stufen 10 20 30 40 41 42 43, dann Wiese; Reihenfolge und Ankerrechnung).
Abnahme: `dotnet build AgeOfEvolutions.slnx` 0 Fehler, 0 Warnungen · `dotnet test` **640/640** · `tools/spielablauf faellen` 3 Karten grün · `tools/spielablauf speichern hover schatten festerboden` 3 Karten grün · mgcb 32 Stufenbilder, `.xnb` gebaut. **Offen:** Sichtprüfung durch den Nutzer beim echten Fällen (Größe, Lage, Wurfseite der Stufenbilder).

Davor: **Belagerung ausbilden (F15, Teil) + KI-Stufe im Hauptmenü** (2026-11-07) — Wünsche: „das mit "Ausbildung: Die Werkstatt hat keine Tasten und keine Kosten." müssen wir noch einbauen“ und „würde im Menü unter die wählbare weltgrösse die AI einstellung platzieren“.
**Ausbildung:** drei neue Zeilen in `RTSGameplayScreen.Products` - Belagerungswerkstatt `Q` Rammbock (160 Holz + 75 Gold, 36 s) und `W` Katapult (160 Holz + 135 Gold, 46 s) ab der Ritterzeit, `E` Tribok (200 Holz + 200 Gold, 50 s) ab der Imperialzeit, dazu `Q` Tribok in der Burg (Werte wie AoE II). Tasten, Leiste, Kosten, Warteschlange, Abbruch und Ausgang kommen aus der vorhandenen Tabelle; Symbole `Icons/rammbock`, `mangonel`, `trebuchet` über `NameIcons`. Die Einheiten sind im Kern `Ram`, `Mangonel`, `Trebuchet` und kämpfen mit der allgemeinen Kampfschleife.
**KI-Stufe:** neuer Hauptmenü-Eintrag „KI: Defense/Normal/This is Sparta“ direkt unter „Karte: …“ (`MainMenuScreen.AI_ENTRY`, `NextAiLevel`), speichert `AiDifficulty`; der Eintrag „KI-Schwierigkeit“ in Einstellungen ist weg. Lange Eintragstexte werden kleiner gezeichnet statt über die Platte zu ragen.
Prüfungen: neue Gruppe `tools/spielablauf werkstatt` (Tasten je Zeitalter, kein Tribok in der Ritterzeit, Kosten, Dauer, Ausgang am Gebäude, Kern-Typ, Tribok in der Burg; vier Mutanten - Tribok zu früh, falsche Kosten, Burg ohne Tribok, falsche Dauer - alle rot erkannt); `menue` und `update` auf die neuen Indizes und den KI-Eintrag umgestellt.
Abnahme: `dotnet test` **621/621** · Build WindowsDX 0 Fehler, 0 Warnungen (DesktopGL war durch ein laufendes Spiel gesperrt, Core baut) · Startprobe DX mit `--rts` und 8 s Hauptmenü ohne Ausnahme · `tools/spielablauf werkstatt soldaten menue update warteschlange typauswahl leiste speichern auswahl zeitalter` grün; `forschung` wackelt (rot auf 1 von 4 Läufen auch auf 99cafc2). **Offen in F15:** Bilder (Entwürfe in `tools/bilder/ausgabe/belagerung`), Flächenschaden und Mindestreichweite des Katapults, Tribok auf- und abbauen und nur gegen Gebäude, mehrere Bevölkerungsplätze, Reparatur, Geschosse, KI baut keine Belagerung. Das README-Bild `docs/bilder/hauptmenue.jpg` zeigt das Menü noch ohne „KI“.

**KI-Stufen Defense, Normal, This is Sparta (F12)** (2026-11-07) — Wunsch: „Ich würde die 3 Einstallung gerne Umbennenen in Defense (greift nicht direkt an aber bereitet sich auf atteken for und verteidigt sich), Normal (hier greift die KI auch mal selber an, aber nicht mit einzelnen soldaten sonder wie bisher) und "This is Sparta" die schwerste stuffe. Hier den meisten AI effort benutzen (Soldaten greifen in Formation an. Bogenschützen hinten soldaten vorne mit 1 Kachel abstand zu einander. … Berittene soldaten greifen im Schwal an und ziehen sich wieder zurück. Und nicht vergessen, das ganze immer in Formation!“, dazu „Zum Testen kannst du einfach zwei AI instanzen gegeneinander antretten lassen.“
**Stufen:** KI-Schwierigkeit (seit 2026-11-07 im Hauptmenü unter der Karte) hat drei Stufen statt vier (`GameplayOptions.AiNames`, `AiProfile.ForLevel`/`LevelOf`; gespeicherte Stufe 3 „Extrem“ wird Sparta). `AiProfile` bekommt `Raids`, `FormationTactics`, `ArcherPercent`, `CavalryPercent`, `TowerCount` und `AgeUpArmy` (Mindestarmee vor dem Aufstieg, bis dahin hing er an `RaidMinSoldiers`). **Defense**: greift nie an (`Raids = false`), 12 Soldaten mit 40 % Bogenschützen, zwei Wachtürme in der Feudalzeit, Heimgruppe in Aufstellung vor dem Dorf, verteidigt im Heimradius 14 und kehrt jenseits von 32 Kacheln um (Leine). **Normal** ist das alte Standard-Profil, unverändert. **This is Sparta**: 20 Soldaten (35 % Bogen, 25 % Reiter, Stall in der Feudalzeit), Welle ab 12 Soldaten, 3 Nahkämpfer bleiben als Heimwache.
**Aufstellung** (`Formation`, neu): Nahkämpfer in Reihen zu fünf vorn, Schützen in eigenen Reihen dahinter, Reiter an den Flanken, je zwei Plätze mindestens 2 Kacheln auseinander (eine Kachel Lücke, auch schräg); Plätze nach Id, damit eine stehende Aufstellung stehen bleibt; versperrte Plätze weichen auf die nächste freie Kachel mit Abstand aus (`PickTile`). Der Sammelpunkt meidet Häuser und Wald (`ChooseRally`, mit Hysterese).
**Führung** (`ArmyCommander`, neu): Heimgruppe in Aufstellung am Sammelpunkt; Welle sammelt sich, marschiert schrittweise in Aufstellung (wartet auf Nachzügler, höchstens 8 s je Schritt), belagert das Ziel, zieht sich unter 35 % zurück. Im Kampf nach Rollen: Nahkämpfer verteilen sich auf die Feinde und decken bedrängte Schützen, Schützen weichen nahen Nahkämpfern aus und schießen aus der zweiten Reihe, Reiter greifen 6 s im Schwall an (Schützen und Belagerung zuerst, dann Dorfbewohner) und ziehen sich 5 s hinter den Verband zurück. Ein oder zwei Feinde auf dem Marsch erledigen zwei Nahkämpfer (Geplänkel), der Rest zieht weiter; Ziele außerhalb der Schussweite bewaffneter Gebäude zuerst; gemerkte Gebäude bleiben Ziel, bis eine Einheit sieht, dass sie weg sind; drei bewaffnete Feinde im Dorf rufen die Welle heim; nach einer abgeschlagenen Welle wartet die nächste auf 4 Soldaten mehr (bis zum Soll, verfällt nach 5 min); ohne bekanntes Ziel späht ein Reiter zur nächsten Kachel im Nebel (wie K8, ohne Wissen um den Gegner). Die gemischte Armee zählt die Warteschlangen mit (`IWorldState.QueuedSoldiers`), sonst ist das Soll mit Milizen voll, bevor die Feudalzeit Schießstand und Stall freigibt.
**Lokale KI:** `Formation.Slots`/`PickTile` (SP1, SP1b, SP1c) sowie `TrainMixedArmy`/`PlanArmyBuildings` (SP2) hat qwen3.8:27b über `tools/ollama-agent` nach Vertrag und Tests geschrieben (Aufgaben in `tasks.json`); der Rest ist von Hand.
Prüfungen: neu `ArmyCommanderTests` (30), `ArmyMixTests` (18), `FormationTests` (18); `tools/ai-pruefung -- stufen [minuten] [sparta|defense|duell|basis] [karten N] [verlauf]` lässt je Paarung zwei frische Karten (die zweite mit getauschten Startplätzen) KI gegen KI laufen und misst: Defense ohne Fernangriff, mit Turm, Schützen und stehender Aufstellung; Sparta mit Stall, Schützen, Reitern, Welle, Marsch in Form, Schützen hinten, Abstand ≥ 2, Reiter-Schwall und Rückzug; Normal greift über alle Spiele mindestens einmal an.
Abnahme: `dotnet test` **621/621** · Build DesktopGL und WindowsDX 0 Fehler, 0 Warnungen · `stufen 30 sparta defense duell` grün (Sparta-Märsche 74–84 % in Form, Schützen hinten 100 %, Abstand ≥ 2 in allen Proben, Heimgruppen 80–96 % auf dem Platz) · `tools/spielablauf speichern markt verteidigung sichtkontakt soldaten warteschlange` 3 Karten grün · `tools/ai-pruefung` Grundmodus und `gegenwehr` grün. **Offen:** `ai-pruefung entwicklung` ist rot, aber ebenso auf 99cafc2 ohne diese Änderungen (Normal bleibt auf 1–2 von 3 Karten mit Holzmangel in der Dunklen Zeit); Sparta bricht Defense (zwei Türme, Stadtzentrum, 12 Soldaten) in 30 min nicht - ohne Belagerung (F15) erwartbar; Normal greift nur auf manchen Karten an (unverändert); eine Aufstellung je Welle wechseln (F12) ist nicht umgesetzt; Spielgefühl im echten Spiel ungeprüft.

**Markt: Rohstoffe tauschen (F8)** (2026-11-01) — Wunsch: „Ja, setzen wir den Tausch um“ (auf die Frage, wie weit die Marktfunktionen sind: der Markt war nur baubar, ohne jede Funktion). **Kern:** neues `src/AoE.Core/Economy/Market.cs` mit `MarketPrices` – Nahrung, Holz und Stein in Losen zu 100 gegen Gold; Kurs = Goldwert von 100 Stück, anfangs 100; Kaufen kostet Kurs + 30 % (anfangs 130), Verkaufen bringt Kurs − 30 % (anfangs 70); jedes Los verschiebt den Kurs um 3 in die Handelsrichtung (Grenzen 20 bis 1000), ohne Handel kehrt er mit 0,1 je Sekunde zurück (ein Los in 30 s). Ein Kurs für beide Spieler wie in AoE II (`TileMap.Market`), die Spielschleife ruft `Market.Update`. **Spiel:** am ausgewählten eigenen fertigen Markt oben Q/W/E „Nahrung/Holz/Stein kaufen“, direkt darunter Y/X/C „… verkaufen“ (Rohstoffsymbol der oberen Leiste auf dunklem Feld, grüner Pfeil hoch / roter Pfeil runter), gleiche Tastenkürzel; Klick oder Taste ein Los, mit Shift fünf (`TRADE_BATCH`, 500 Stück). Der Hinweis der Taste nennt den aktuellen Preis (`CommandButton.LiveHint`), `BuildingStatus` die Kurse aller drei Güter („je 100 kaufen/verkaufen: Nahrung 130/70 Gold …“). Ohne Gold oder Ware: Meldung „Nicht genug Gold (… Gold für 100 Holz)“ bzw. „Nicht genug Stein (100 zum Verkaufen)“. A bleibt dem Zeitalter (am Markt die übliche Meldung „Erst das Stadtzentrum auswählen“). **Spielstand:** `SaveGame.Market` (`MarketPricesState`), ältere Stände ohne Feld beginnen mit den Startkursen. **KI:** `IWorldActions.Trade(good, buy)`, `IWorldState.MarketBuyCost/MarketSellGain`; `EconomyAi` baut ab der Feudalzeit nach dem Schießstand einen Markt und handelt höchstens alle 5 s ein Los (`TradeAtMarket`): Gold unter max(150, Goldbedarf des nächsten Zeitalters) → verkauft das Gut mit dem größten Überschuss über Bedarf + 300; Nahrung oder Holz unter 100 → kauft, wenn danach noch Goldbedarf + 200 bleibt; Stein kauft sie nie. **Abnahme:** 27 neue Unit-Tests (`MarktTests.cs`, `AI/MarktKiTests.cs`), 531/531 grün; neue Spielablauf-Gruppe `markt` (Tasten und Lage, Kürzel, Shift ×5 mit 70+68+66+64+62 Gold, Meldungen, fremder/unfertiger Markt, Erholung in der Spielschleife, Spielstand, KI über die echte `AiBridge`) auf 3 Karten grün, Gegenprobe mit falscher Erwartung rot; Regression leiste, auswahl, warteschlange, forschung, soldaten, speichern, typauswahl, hover, autoantwort, verteidigung, sichtkontakt, niederlage, neubauten, zeitalter grün; keine Strukturprüfung neu rot. DX-Foto aus der Scratchpad-Kopie: Tasten, Pfeile, Kurse und Live-Hinweis lesbar. **Offen:** Handelskarren (brauchen Teams, F19), Marktforschungen (Gilden).

**Stein- und Goldhaufen werden beim Abbau sichtbar kleiner (R2)** (2026-11-01) — Wunsch: „Resourcen wie gold oder steine müssten sichtbar abnehmen wenn abgebaut wird … ein bild für 75% ein Bild für 50% und eins für 25% wäre vermutlich am besten. Dann sieht man wie es immer weniger wird. Bilder kannst du ja auf der lokalen AI generieren.“ Bisher zeigte jede Stein- und Goldkachel bis zum letzten Stück den vollen Haufen und verschwand dann.
**Bilder:** je Haufenbild (`stein`, `stein2`, `gold`, `gold2`) drei Stufen `_75`, `_50`, `_25` in `Content/Rohstoffe` samt mgcb-Einträgen (12 PNG, 160 px breit wie das volle Bild). Jede Stufe entsteht aus dem vollen Haufen, damit die unteren Steine dieselben bleiben: neues `tools/bilder/abbau.py` (Feld `"abbau": {"von", "ellipse"}`) macht im Rohbild alles außerhalb einer kleineren Hügel-Ellipse weiß und schreibt das als `vorlage`; Qwen-Image malt dann nur den Schnittrand neu (neue Maskenform `"boegen"` in `qwen_image.py`, Dicke 100, `weich` 12). Ellipsen: halbe Breite 92/80/64 %, Höhe 74/52/32 % des vollen Haufens, Unterkante gleich. Volles Bild und Stufen tragen dieselbe `figur` – gleicher Zuschnitt, die vier alten PNG sind byte-gleich geblieben. Je Stufe 2 Seeds, gewählt nach Prüfbogen: Stein 7202/7204/7206, Stein2 7212/7214/7216, Gold 7303/7305/7307 (Seed A hatte grelle Goldflecken oben), Gold2 7312/7314/7316. Anleitung in `docs/Bilder-erzeugen.md`.
**Spiel:** `Tile.ResourceStart` (Startvorrat, gesetzt in `TileMap.StampResource` und im Kachel-Konstruktor), `Tile.PileStage` = das angebrochene Viertel (0 voll bis 3 ein Viertel; bei 100 Start: 76 voll, 75 drei Viertel, 50 halb, 25 ein Viertel; ohne Startvorrat voll). `DrawPile` wählt das Stufenbild, Größe und Lage nach dem vollen Bild – der Haufen schrumpft an seinem Platz, der Schlagschatten folgt dem Stufenbild. Fehlt ein Stufenbild, steht das volle (`LoadPileSprites`). Spielstand: `TileSave.ResourceStart` (int?); ältere Stände ohne den Wert nehmen für Stein `STONE_AMOUNT·5/4` = 100, für Gold `GOLD_AMOUNT·5/4` = 75 (neue Konstanten in `TileMap`, die Erzeugung nutzt sie) – frische Haufen zeigen sich damit voll, angebrochene ungefähr richtig.
Abnahme: `dotnet build AgeOfEvolutions.slnx` 0 Fehler, 0 Warnungen (Content mit den 12 Bildern) · `dotnet test` **504/504** (neu `AbbaustufenTests`, 14: Viertelgrenzen, ohne Startvorrat voll, Abbau durch alle vier Stufen ohne Rücksprung bei ungeradem Vorrat, jede erzeugte Kachel voll mit Startvorrat, Spielstand-Ringschluss, alter Spielstand) · `tools/spielablauf speichern festerboden hover nebelboden` 3 Karten grün · Strukturprüfungen `c17_hover`, `c7r_boden`, `c7_schatten` grün · Fotos im Spiel (Scratchpad-Kopie, Foto-Patch, DX): Start-Steinbruch und Goldklumpen mit allen vier Stufen nebeneinander. **Offen:** Sichtprüfung durch den Nutzer beim echten Abbau; keine eigene spielablauf-Gruppe (die Stufe hängt nur an `ResourceAmount`/`ResourceStart`, die Wahl des Bilds ist ohne Grafik nicht prüfbar).

**Warteschlange abbrechen** (2026-11-01) — Frage: „Zum Beispiel wurden 12 Dorfbewohner in Ausbildung gestellt. Wie kann ich die Anzahl Reduzieren“, danach „ja klingt gut mach das“. Bisher ging das gar nicht: `TrainingQueue.CancelLast` gab es im Kern, aber nichts im Spiel rief es auf, und die Warteschlange stand nur als Text in der Leiste.
Wie in AoE II: Unten im dunklen Infofeld der Leiste steht, solange ein fertiges eigenes Gebäude mit Ausbildung gewählt ist, je Lauf gleicher Einheiten ein Feld (`QueueSlots`, 48 px, schmaler bei Platzmangel) mit Symbol, Anzahl oben rechts und beim vordersten einem Fortschrittsbalken (rot, solange er auf Platz wartet); beim Zeigen heller Rahmen und der Hinweis „Klick bricht eine Ausbildung ab   Shift+Klick 5“. **Klick** auf ein Feld bricht eine ab, **Shift+Klick** fünf (`CANCEL_BATCH`), nur innerhalb des Laufs; **Rechtsklick auf die Ausbildungstaste** (`CommandButton.RightAction`) die zuletzt eingereihte dieser Art, mit Shift fünf. Abgebrochen wird von hinten nach vorn - die gerade ausgebildete zuletzt, erst ihr Abbruch kostet den Fortschritt -, die Kosten kommen voll zurück (`CancelTraining`, nur Spieler 0). Kern: `TrainingQueue.CancelAt(index, pool)`; `CancelLast` ruft es mit der letzten Stelle. Rechtsklicks auf die Leiste werten jetzt beim Loslassen aus (`hudRightPressed`) und wählen nach wie vor nichts ab.
Prüfungen: neue Gruppe `warteschlange` (ohne Nebel, sonst fehlt neben vier Häusern oft der Platz für die Kaserne): zwölf per Klick auf Q, ein Feld Villager[0-11] in der Leiste, nicht unter Tasten oder Minimap; Shift+Klick/Shift+Klick/Klick → 7/2/1 mit voller Erstattung und unverändertem Fortschritt; Rechtsklick ins Infofeld tut nichts; Rechtsklick auf Q nimmt die letzte (die gerade ausgebildete) - Fortschritt 0, Nahrung wie vorher, Auswahl bleibt; leer noch einmal - nichts; Shift+Rechtsklick bei drei - alle weg; danach 30 s kein neuer Dorfbewohner; Kaserne mit Miliz/Miliz/Späher/Miliz - drei Felder, Shift+Klick aufs erste nimmt nur dessen zwei; fremdes Stadtzentrum - keine Felder, `CancelTraining` 0. Neue Einheitentests `AbbrechenAn_*` (Mitte, Vorderste, außerhalb).
Abnahme: `dotnet build AgeOfEvolutions.slnx` (0 Fehler, keine Warnung in den geänderten Dateien) · `dotnet test` **490/490** · `tools/spielablauf warteschlange` 6 × 3 Karten grün · alle 66 Gruppen zweimal, je eine rot, beide ohne Bezug zur Warteschlange: Lauf 1 `autoantwort` Karte 2 „naher Soldat 5.0 Kacheln kein Ziel“ (danach 8 × 3 Karten grün; siehe Sichtkontakt unten), Lauf 2 der bekannte Ausreißer `bewegen`/verteilen „minimale Zweier-Distanz 0 px“ (danach 10 × 3 Karten grün) · Foto im Spiel (Scratchpad-Kopie mit Foto-Patch, DX): Feld mit „12“ und Balken, Hinweistext beim Zeigen, Kaserne mit zwei Läufen · Gegenprobe: Mutant ohne Laufgrenzen in `CancelTraining` scheitert an der Kaserne, Mutant ohne `HandleHudRightClick` an allen Rechtsklick-Prüfungen.

**Felder: je Feldkachel arbeitet ein Bauer** (2026-11-01) — Meldung: „Felder können aktuell von fast unbegrenzter Anzahl an dorfbewohner bearbeitet werden. Eigentlich sollte nur so viele Dorfbewohner wie Anzahl Kacheln das Feld darstellen bearbeitet werden können“. Ursache: jede der 3×3 Feldkacheln ist eine eigene Nahrungsquelle, und keine Stelle, die Sammelaufträge vergibt, fragte nach, ob die Kachel schon jemand bearbeitet - zwölf auf ein Feld geschickte Dorfbewohner ernteten alle dieselbe Kachel, ebenso die Erbauer eines neuen Felds (alle auf die Mitte) und die einer fertigen Mühle.
`TileMap.IsFarmTaken(x, y, except)`: eine Feldkachel gehört dem Dorfbewohner, dessen laufender Nahrungsauftrag (Phase nicht Done) sie als Quelle hat - auch auf dem Weg zur Abgabe und zurück; aus den Aufträgen gerechnet, nichts Neues im Spielstand. `TileMap.FreeFarmTile(x, y, farmer, maxDistance)`: die freie Feldkachel mit Vorrat nächst (x, y), zuerst im selben Feld, dann in Feldern bis `GatherJob.SEARCH_RADIUS` (8). Eingebaut in `IssueCommand` (Klick, auch die KI über `AiBridge.Gather`): jeder Bauer bekommt die angeklickte Kachel oder die nächste freie; ist keine frei, stellt er sich wie bei einem Gruppen-Laufbefehl ans Feld, und Spieler 0 liest „Feld voll - je Feldkachel arbeitet ein Bauer“ (`FIELD_FULL_MESSAGE`). `HarvestFarm` (neues Feld): Mitte zuerst, dann je eine eigene Kachel, Überzählige über `IssueCommand`. `FinishConstruction` (Mühle neben einem Feld): je Erbauer eine eigene Kachel. `TileMapGatherWorld.FindNearestSource` (abgeerntete Kachel → nächste, Lager fertig, KI-`FindSource`) überspringt belegte Feldkacheln.
Prüfungen: neue Gruppe `feldbauern` (ohne Nebel - im erkundeten Startgebiet ist kaum Platz für 3×3-Felder): zwölf aufs Feld - neun auf neun Kacheln, drei ohne Auftrag mit Meldung, die angeklickte Kachel ist dabei; die Quellensuche liefert auf dem vollen Feld nichts; ein Bauer, noch einmal auf seine Kachel geschickt, behält sie; 60 s Ernte nie zwei auf einer Kachel, Nahrung kommt an; abgeerntete Kachel - freie Kachel desselben Felds, keine belegte; neues Feld mit zehn Erbauern - neun Bauern, Meldung; Mühle fertig - je Erbauer eine eigene Kachel (übersprungen mit `--`, wenn Beeren oder Tiere näher an der Mühle liegen).
Abnahme: `dotnet test` **485/485** · `tools/spielablauf feldbauern` 9 von 9 Karten grün · alle Gruppen zweimal (einmal rot: `bewegen`/verteilen „minimale Zweier-Distanz 0 px“ - Laufbefehl ohne Quelle, diesen Pfad berührt die Änderung nicht; danach 30 Läufe von `bewegen` grün) · `tools/ai-pruefung entwicklung 25` 3 Karten ok · Gegenprobe: alter Stand scheitert in `feldbauern` überall (zwölf auf einer Kachel); Mutant ohne Sperre in `FindNearestSource` scheitert an Quellensuche und Abernten, Mutant ohne Verteilung in `FinishConstruction` an der Mühle.

**Sichtkontakt: untätige Soldaten greifen feindliche Soldaten in ihrer Sichtweite an** (2026-11-01) — Meldung: „läuft ein Gegnerischer Soldat zu einem eigenen Soldate, muss er angegriffen werden. Aktuell scheinen meine Soldaten nichts zu machen und der Gegnerisch Soldat läuft einfach vorbei“. Ursache: `AutoRespond` (2026-10-18) reagierte nur auf Feinde im Zustand Attacking, die eine eigene Einheit oder ein eigenes Gebäude *gerade schlagen* - wer anrückte oder vorbeiging, löste nichts aus; gewehrt wurde sich erst nach dem ersten Treffer.
`AutoRespond` kennt jetzt zusätzlich **Eindringlinge**: jeder lebende feindliche Soldat (AttackPower > 0, kein Dorfbewohner), gleich in welchem Zustand, zählt bis zur Sichtweite des Verteidigers (`Core.Stats.VisionRange`, Miliz 4 Kacheln); Angreifer zählen wie bisher bis 6 Kacheln. Verteidiger, Sichtbarkeit und Takt (0,5 s) wie bisher, beide Spieler. Vorbeigehende feindliche Dorfbewohner bleiben unbehelligt. **Verfolgungsgrenze:** von selbst gewählte Ziele tragen `Unit.AutoTarget` (jeder `AttackUnit`-Befehl setzt es zurück, im Spielstand gespeichert); verliert der Besitzer das Ziel aus der Sicht, gibt `HandleAttack` auf (Idle) - sonst liefe eine Miliz einem Späher (Tempo 2,7 gegen 0,8) quer über die Karte nach. **Standpunkt-Fix** `PathToStand`: `FindPath` liefert innerhalb derselben Kachel einen leeren Weg - lag der Angriffs-Standpunkt in der eigenen Kachel (Gegner 1-2 Kacheln daneben), blieb der Soldat untätig stehen (AttackUnit: kein Weg, nicht in Reichweite) oder lief auf der Stelle; jetzt ein direkter Schritt dorthin (AttackUnit, HandleAttack, Weiterkämpfen nach dem Tod des Ziels, Neuplanung im Lauf).
Prüfungen: neue Gruppe `sichtkontakt` (sechs Teile je in eigener Welt, bei unpassender Karte neu gewürfelt: Anmarsch aus 9 Kacheln - Angriff in Sichtweite, vor dem ersten Schlag; Vorbeigehen 2 Kacheln daneben - Angriff im Vorbeigehen, Treffer, Soldat 14 Kacheln fern und eigener Dorfbewohner unberührt; feindlicher Dorfbewohner vorbei - kein Angriff; Späher flieht - Aufgabe außer Sicht, kein Wiederaufnehmen; Gegenseite; Feind 40 px daneben mit Standpunkt in der eigenen Kachel). Sie rechnet auch die Sicht von Spieler 1 (`Lauf`), sonst hält der Gegner im Ablauf unerkundete Bäume für begehbar und verhakt sich. `autoantwort`: der nahe Soldat steht jetzt 5 Kacheln (außer Sicht) und wird erst aufgestellt, wenn der Kampf steht; die Platzwahl beider Gruppen über `Freiraum` (weit weg von beiden Stadtzentren) statt Kartenmitte - die lag auf der 64er-Karte oft zu nah („Karte zu klein für die Mitte“). `verteidigung`: „zu früh“ gilt nur noch für Wachen, die den Gegner nie in Sichtweite hatten. `forschung`: fremde Wertträger stehen beim gegnerischen Dorf, sonst griffen die eigenen Soldaten sie an.
Abnahme: `dotnet build AgeOfEvolutions.slnx` (0 Fehler, 0 Warnungen) · `dotnet test` **485/485** · `tools/spielablauf sichtkontakt` 18 von 18 Karten grün · alle Gruppen zweimal grün · `tools/ai-pruefung gegenwehr` 3 Karten ok · Gegenprobe: alter Stand scheitert in `sichtkontakt` an Anmarsch, Vorbeigehen, Späher und Gegenseite (genau die Meldung); Mutant ohne Verfolgungsgrenze scheitert am Späher, Mutant ohne `PathToStand` an „dicht daneben“. Offen: Feinde, die selbst ein Ziel haben (KI-Welle auf dem Weg zum Gebäude), wehren sich weiter erst, wenn sie kein Ziel haben - getroffene Wellensoldaten laufen also weiter zum Gebäude.

**Bilder der Aufwertungsstufen der F2-Linien (F14)** (2026-10-23) — Wunsch nach Rückfrage, warum nur ein Aussehen je Einheit: „Mach Option 1, die Aufwertungsstufen wie in F14“. Speerkämpfer → Pikenier (Ritterzeit) → Hellebardier (Imperialzeit), Plänkler → Elite-Plänkler, Ritter → Kavalier → Paladin: 154 Bilder in `Content/Einheiten` samt mgcb-Einträgen (`pikenier*`, `hellebardier*`, `elite_plaenkler*`, `kavalier*`, `paladin*`). Jede Stufe ist der Vorgänger, per Inpainting oberhalb des Saums umgekleidet (Stärke 0,85-0,92, Beine und Griff-Faust bleiben stehen) - so gelten die Gelenke der Vorgänger in `gang.json`/`schlag.json` weiter. Zielbreiten: Pikenier 219, Hellebardier 212, Elite-Plänkler 153, Kavalier 148, Paladin 149 (Höhe wie der Vorgänger); Kavalier und Paladin `blau_saettigung` 0,75. Neu: `tools/bilder/vorfuellen.py` (Feld `"vorfuellen"`): Qwen malte beim Kavalier und Paladin ohne Schwertarm 8 von 8 Mal wieder einen Unterarm vor die Brust - mit vorgefüllter Maske (Farben ringsum, weichgezeichnet) und Stärke 0,6 bleibt der Arm weg. `gang.py` `"decke"` hat einen sechsten Wert Helligkeit: die weiß-silberne Karo-Borte des Kavaliers ist unbunt und wanderte sonst mit den Beinen. Im Spiel noch nicht eingebunden - die Stufen brauchen die Forschung aus F14 und einen Bildtausch je Stufe.

**Bilder der Konter-Einheiten: Speerkämpfer, Plänkler, Ritter (F2)** (2026-10-23) — Wunsch: „kannst du F2 · Konter-Einheiten (Speerkämpfer, Plänkler, Ritter) die Bilder dazu generieren“. 86 Bilder in `Content/Einheiten` samt mgcb-Einträgen: je Spielerfarbe Stand und 8 Gehphasen (`gang.py`), Speerkämpfer und Ritter dazu 8 Schlagphasen (`schlag.py`: Speerstoß wie beim Späher, Ritter haut aus dem Ellbogen); der Plänkler bekommt wie der Bogenschütze keine Schlagbilder. Qwen-Einträge in `bilder.json` (Gruppe `soldaten`: `speer*`, `plaenkler*`, `ritter*`), Gelenke in `gang.json`/`schlag.json`. Zielbreiten so, dass die Figuren so viele Pixel hoch sind wie Miliz (216) und Bogenschütze (217): Speerkämpfer 216 breit (der Speer), Plänkler 141; Ritter 149 × 175 für Maßstab 1,4 (Späher 1,35 bei 169). Im Spiel noch nicht eingebunden - `SoldierSprites` braucht `(UnitType.SpearMan, "Einheiten/speerkaempfer", 1f)`, `(UnitType.Skirmisher, "Einheiten/plaenkler", 1f)`, `(UnitType.Cavalry, "Einheiten/ritter", 1.4f)`. Werkzeuge erweitert: `gang.py` `"decke"` (bunte Schabracke über den Pferdebeinen bleibt Rumpf, der Saum darf unter dem Stoff liegen), `schlag.py` `"schaft_fuellen"` (Schaft unter der Faust, sonst wandert beim Gleiten eine Lücke mit) und `"faust_aus_standbild"`. Lehren: Ritterpferd mit langer Schabracke, unter der alle vier Beine hervorkommen - bei halber Decke rissen Schwung und Bauch Löcher; Qwen malt unter einer Schulterplatte immer wieder einen Oberarm (7 Versuche), daher der Hieb aus dem Ellbogen; Rot erst ab Sättigung 0,75 (`blau_saettigung`), sonst wird die bläuliche Rüstung rosa; zwei `qwen_image.py` nie gleichzeitig (`/free` und BiRefNet zwischen fremden Qwen-Läufen).

**Gebäude schießen: Wachturm, Stadtzentrum und Burg beschießen sichtbare Feinde (F1)** (2026-10-23) — Block F abgearbeitet, zuerst die größte Lücke: „Kein Gebäude schießt“. Werte stehen in AoE.Core: Wachturm 5 Angriff / 8 Reichweite (war schon da, tat nichts), **neu Stadtzentrum 5/6** (`CreateTownCenter`), Burg 11/8 (stand schon in der Tabelle); Schusstakt `BuildingCombat.BOMBARD_SECONDS` 2 s wie bei den Einheiten. Der Schaden ist der **allgemeine `DamageCalculator`** (neu `BuildingCombat.DamageToUnit`): Angreifer hat Range > 0, also zählt Fernkampf gegen die Fernkampf-Rüstung des Ziels, mindestens 1 — kein neues Regelwerk. Neue Teildatei `Screens/RTSGameplayScreen.Beschuss.cs`: `UpdateBombard(dt)` hängt in `UpdateUnits` nach `UpdateFallen`; je fertigem Gebäude mit eigenem Angriff (`BuildingCombat.Shoots` = Angriff > 0 und Range > 0 — trifft genau Turm, Zentrum, Burg) das **nächste sichtbare Feindziel** in Reichweite (euklidisch, halbe Kachel Großzügigkeit, Zielkachel muss für den Besitzer `IsTileVisible` sein — der Nebel schützt), Takt auf dem neuen transienten `Building.BombardTimer` (nicht im Spielstand; geladen beginnt er bei 0). Der Pfeil startet wie bei einer Figur eine Flugzeit vor dem Schlag und landet genau beim Treffer (`_arrows`, A3-Bahn, Klang „bogen“ an der Gebäudemitte, `RegisterDamageTaken`); Tote räumt der Aufräumer am Ende von `UpdateUnits`. **Forschungen:** Maurerkunst wirkt auf Gebäude wie zuvor (LP +10 %, Rüstung +1 — betraf Türme schon); **Befiederte Pfeile heben jetzt auch die schießenden Gebäude** (Angriff +1, Reichweite +1 über `TechEffects.Apply` auf `BuildingEntity { Stats.Range: > 0 }` — wie in AoE II die Bogentechnologien die Türme mitnehmen); die Taste zeigt weiter den alten Kurztext (Prüfung fixiert die Zeichenkette — Nebenbefund). **KI:** `EnemyInfo.IsArmed` (neu, Brücke setzt es für fertige schießende Gebäude); die Angriffswelle **meidet bewehrte Gebäude**, solange ein anderes sichtbar ist, und zieht sonst auf das nächste bewehrte („gezielt angreifen oder meiden“). **Prüfwelt-Haken:** `RTSGameplayScreen.TestBombard` (wie `TileMap.TestNoFog`) — `tools/spielablauf` baut jede Welt ohne Beschuss, weil viele Szenarien neben dem Start-Stadtzentrum stehen (ohne den Schalter liefen pfeile/zielwechsel/autoantwort auf 3 Karten rot: das Zentrum erschoss ihre Testopfer); die neue Gruppe `beschuss` schaltet ihn für sich an. Umgesetzt von Hand (Regel: nie auf qwen3.8:27b wechseln, alles selbst — auch die Prüfung auf Auslagerung hat der Nutzer am selben Tag bekräftigt). Abnahme: Builds DesktopGL + WindowsDX 0 Fehler · `dotnet test` **485/485** (+21: `GebaeudeSchussTests` 19 — Werte, Schuss-Regel je Typ, Fernkampf gegen Fernkampf-Rüstung, mindestens 1, Fletching an Turm/Haus/Bogenschütze, Fletching+Maurerkunst kombiniert, Takt 2 s; +2 KI — Welle meidet das bewehrte Zentrum, greift es aber an, wenn nur bewehrte sichtbar sind) · neue Gruppe `tools/spielablauf beschuss` (auf 3 Karten: erster Treffer genau nach einem Takt nicht früher, Miliz in 4 Kacheln in ≤23 s tot und aus der Liste geräumt, Bogenschütze in 11 Kacheln / Miliz am Haus / Miliz an der Turm-Baustelle unverletzt, Stadtzentrum trifft selbst in 3,5 s) · Mutantenlauf 4 von 4 gefunden (Takt +4 s, Stadtzentrum-Angriff 0, `IsComplete`-Wache aus, KI-IsArmed ignoriert) · breite Regression `linksklick auswahl ziele soldaten angriff verteidigung kampfbild raubtiere wild schafe tuer strassen neubauten bauen weiterbauen bauphasen pfeile farm beweg zielwechsel schatten animation autoantwort turm zeitalter speichern beschuss` auf 3 Karten grün · neue Strukturprüfung `checks/f1_beschuss.py` grün und **gegen den Altstand rot** (11 Punkte, Git-Worktree auf 95cf78e) · `u_vertrag.py` auf der neuen Teildatei · `tools/ai-pruefung` alle Prüfungen ok (beide KI-Instanzen, Wirkung weiter beobachtet) · Startprobe GL + DX. **Offen:** Sichtprüfung durch den Nutzer im laufenden Spiel (feindliche Einheiten am eigenen Stadtzentrum: Pfeile von den Zinnen, Klang, Todeszeitpunkt); feindliche Türme stehen der Ernte näher als vor F1 — die KI weicht ihnen aus, der Mensch muss es selbst.

**Abgleich mit `docs/AgeOfEmpires.md` → neuer Block F** (2026-10-23) — Wunsch: „Kannst du AgeOfEmpires.md durchgehen und prüfen was fehlt. Dann die TODO liste auffühlen“. Jedes Kapitel gegen den Code geprüft; 19 Lücken als F1–F19 nach Priorität, dazu die bewussten Abweichungen (Draufsicht statt isometrisch, Linksklick = Befehl). Größte Lücken: kein Gebäude schießt (F1), nur vier ausbildbare Einheiten ohne Konter (F2), Markt, Kloster, Burg, Werkstatt und Wunder ohne Funktion (F8, F9, F15–F17), fremde Gebäude im Nebel werden live statt im letzten bekannten Zustand gezeichnet (F7). Dabei vier alte offene Haken nach Prüfung im Code als erledigt bzw. gegenstandslos markiert (C9, C10, C13 Ausbildungsplatz, C14 KI greift Gebäude an) und die C4-Notiz auf den Stand gebracht.

**Menühintergrund: Dorfplatz auch hinter „Einstellungen“ und „Spiel laden“** (2026-10-23) — Wunsch: „Der Hintergrund in Einstellungen und Spiel laden muss noch Thematisch angepasst werden“. Hinter beiden Untermenüs lag noch `BackgroundScreen` mit `Layer0_2.png` (blaues Gebirge aus der Platformer-Vorlage, ins 800×480-Raster gestreckt, schwarze Ränder); nur das Hauptmenü verdeckte es mit seinem eigenen Bild. Jetzt zeichnet `BackgroundScreen` das Menübild (`Backgrounds/menu`, Dorfplatz) fensterfüllend in Fensterpixeln mit der Abdunklung 0,3, Pergament als Ersatz, falls das Bild fehlt; `MainMenuScreen` zeichnet kein eigenes Bild mehr, und statt der Schwarzblende über den ganzen Schirm blendet nur seine Tafel (`TransitionAlpha`) — sonst blitzte beim Wechsel Schwarz zwischen zwei gleichen Bildern auf. Ausblenden und Rückkehr des Hauptmenüs dauern wie bei den Untermenüs 0,25 s (der erste Start blendet weiter 1,5 s). Die `Layer*.png` sind damit unbenutzt (noch im mgcb). **Abnahme:** `dotnet build` DesktopGL 0 Fehler · `tools/spielablauf -- menue update` grün · Fotos aus Scratchpad-Kopie (DX, Patch `foto_menue_patch.ps1`): Hauptmenü, Überblendung zu Einstellungen (Dorf bleibt, kein Schwarz), Einstellungen, Spiel laden. **Nebenbefund:** Titel „Settings“, „Display Mode : Windowed“ und „Back“ kommen englisch aus `Resources`.

**Schattenprobleme behoben: Baumschatten-Bänder lagen als Rechtecke am linken Bildrand** (2026-10-23) — `errors/Schattenprobleme.png` und `Schattenprobleme2.png`: türkise, achsgerade Rechtecke, Nutzer: „schein immer auf der Linken Seite zu sein“, „es ändert sich auch“. Ursache in `DrawSwayCastShadow` (seit 4d58f1d): `Draw(info.Tex, quelle, ziel, …)` – MonoGame nimmt bei zwei Rechtecken **erst das Ziel, dann die Quelle**. So landete jedes Band eines Baumschattens bei (0, Py0) in Maskengröße am linken Bildrand, und das Bildschirmrechteck wurde als Maskenausschnitt gelesen (riesig vergrößerte Kronenbögen, Dichte 0,85); die Bäume selbst hatten keinen Schatten an ihrem Platz. Jetzt `Draw(info.Tex, ziel, quelle, …)` in beiden Zweigen, Vertrag korrigiert, `checks/c7_schatten.py` verlangt die Reihenfolge. Diagnose: Spielstand 7 des Nutzers (Kopie) im Scratchpad geladen, Protokoll jedes Schattenzugs + Bild von `_shadowTarget` – kein protokolliertes Ziel lag im Rechteck, Abschalten der Bänder ließ es verschwinden. **Abnahme:** Builds GL + DX 0 Fehler · `checks/c7_schatten.py` grün · `tools/spielablauf -- schatten menue` grün · Fotos Spielstand 7 in GL und DX vorher (Rechtecke links) und nachher (keine; Baumschatten am Stamm nach rechts vorn).

**Bären und Wölfe in Bewegung: je acht Lauf- und acht Angriffsphasen (RT4)** (2026-10-23) — Wünsche (aus der RT-Sitzung, dort am Sitzungslimit abgebrochen): „zudem müssen Bären und Wölfe animiert werden. Vorallem bei bewegung und Angriffen“ und „Beim Wolf und Bären sollten es mehr sein als 8 da Beim Angriff auch mindest 8 zustäzlich generiert werden müssen“; heute „kannst du die Animation der Wölfe und Bären noch fertig machen“. Vorher liefen sie mit zwei Qwen-Laufbildern (Wechsel Lauf 1, Stand, Lauf 2, Stand) und zeigten beim Schlag 0,45 s ein einziges Angriffsbild.

Neues Werkzeug `tools/bilder/tieranim.py` (Skelette und Schlüsselposen in `tieranim.json`): wie `gang.py` ein Bein-Skelett über dem freigestellten Standbild, aber für Fell **weich gebogen** statt an Gelenken geschnitten — jeder Bildpunkt dreht wie eine Gliederkette nacheinander um Hüfte, Knie und Knöchel, jeweils nur so weit, wie er dem Gelenk folgt (an Knie und Knöchel nach dem Winkel um das Gelenk, an der Hüfte über `uebergang` Pixel in den Rumpf); so knicken weder Umriss noch Fell, und die Beine werden am gebeugten Gelenk nicht dünner (lineares Mischen schnürte sie ein, Mischen der zwei stärksten Knochen gab Kanten, eine Schnittlinie am Knöchel zog die Pfoten zu Wirbeln). Abgewandte Beine liegen hinter dem Rumpf, die Knick-Seite der Zwei-Knochen-Rechnung liest das Werkzeug aus dem Bild (vorher klappten die Vorderbeine des Bären schon im Stand um), was unter dem Knöchel liegt gehört ganz zur Pfote, verirrte Einzelpixel fallen weg. **Laufen:** Fußbahnen aus `gang.Bein` (Trab beim Wolf, Viertakt beim Bären), der Rumpf bleibt in Standhöhe und sinkt nur, wenn ein Standbein nicht mehr reicht (`mitte_versatz` schiebt den Stand der fast gestreckten Tierbeine nach hinten), dazu leichtes Wippen und beim Bären Nicken; im Schwung hängt die Pfote am Mittelfuß. **Angriff:** acht Schlüsselposen über Stand- und Angriffsbild — Wolf: ducken, tiefer ducken, Sprung mit gehobenen Vorderläufen und offenem Maul, Biss, nachfassen, zurückziehen, zurück in den Stand; Bär: aufrichten, höher, Pranke oben (die erhobene Pranke des Angriffsbilds bleibt beim Rumpf und schlägt mit seiner Neigung, `"fehlt": true`), Hieb nach unten, durchziehen, zurück. Die Angriffsbilder liegen wie bei `schlag.py` auf einer größeren Leinwand im Maßstab des Standbilds (Pfoten an derselben Stelle, Eckpixel mit Deckkraft 9 legen das Rechteck fest). Neue Gruppe `tieranim` in `bilder.json` (64 Bilder, Zielbreiten 268–322 für die Angriffe); die alten Lauf- und Angriffsbilder in `tiere_lauf` haben kein Ziel mehr und sind nur noch Vorlage; `Tiere/<tier>_angriff.png` aus Content und `.mgcb` entfernt, die Bär/Wolf-Einträge aus `gang.json` ebenso (stehen in `tieranim.json`). Zeitlupe: `docs/bilder/raubtiere.gif`.

Spiel (`RTSGameplayScreen.Raubtiere.cs`, `DrawAnimal`): `LoadPredatorSprites` lädt `_lauf1` bis `_lauf8` nach `_animalWalk` und `_angriff1` bis `_angriff8` nach `_animalAttack` (statt `_animalStrike`). `PredatorWalkFrame` wählt die Laufphase nach der weich gegangenen Strecke (`Gait.WalkFrame` mit `BEAR_STRIDE` 6,85 / `WOLF_STRIDE` 6,0 Welteinheiten aus der Ausgabe von tieranim.py, schräg länger) — die Pfoten rutschen nicht, das Code-Wippen entfällt (steckt im Bild). `PredatorAttackFrame` folgt dem Schlagtakt wie die Soldaten: nach dem Schlag Phasen 3 bis 7 über `PREDATOR_STRIKE_SECONDS`, der Biss (3) genau im Bild des Treffers; steht ein Opfer in Reichweite, holt das Tier in den letzten `PREDATOR_WINDUP_SECONDS` 0,3 s vor dem nächsten Schlag mit 0 bis 2 aus — der erste Schlag gegen jemanden, der eben herankommt, kommt ohne Ausholen. Dafür neu `WildAnimal.Engaged` (nur fürs Bild, nicht im Spielstand), gesetzt in `TileMap.UpdatePredators`. Angriffsbilder werden im Maßstab des Standbilds größer gezeichnet, der Lebensbalken bleibt über dem Standbild.
Umgesetzt von Hand (Regel seit 2026-10-23: nie auf qwen3.8:27b wechseln); Bilder ohne Qwen-Image, nur aus den vorhandenen Stand- und Angriffsbildern gerechnet.
Abnahme: Builds DesktopGL + WindowsDX 0 Fehler · `dotnet test` **464/464** (+1 `MitOpferInReichweiteHoltEsAus`) · neue Gruppe `tools/spielablauf raubtieranim` (Zeitplan der Angriffsphasen in zehn Fällen, Wolf gegen Dorfbewohner: erster Biss sofort ohne Ausholen, jeder Biss in Phase 3 genau im Schlagbild, 3 bis 7 danach und 0, 1, 2 davor der Reihe nach, kein Ausholen ohne Opfer; Laufen von Bär und Wolf gerade und schräg: Phase 0 am Schrittanfang, nur Schritte +1, Zahl der Wechsel passend zur Schrittlänge, im Stand Standbild) auf 3 Karten grün · Mutantenlauf 9 von 9 gefunden (Ausholen ohne Opfer, Biss zu früh, Schrittlänge doppelt, schräg wie gerade, Ausholen rückwärts, Engaged nie/immer gesetzt, Laufbild im Stand, nur vier Laufphasen) · `raubtiere wild schafe hover angriff kampfbild zielwechsel kampfklang speichern pfeile schatten animation` auf 3 Karten grün · Strukturprüfung `checks/rt_raubtiere.py rt3a rt3b rt4` grün, `rt4` gegen den Altstand rot · Startprobe GL + DX · Fotos aus dem Spiel (Prüfbogen aller Lauf- und Angriffsphasen der vier Tiere, Foto-Patch nur in der Scratchpad-Kopie) gesichtet: Pfotenlinie, Maßstab, Lebensbalken. **Offen:** Sichtprüfung durch den Nutzer im laufenden Spiel; eigene Geräusche für Bär und Wolf (weiter „treffer“/„tod“).
**Noch offen aus der RT-Sitzung (nicht umgesetzt):** „Wölf und Bären leben meist in der Nähe von Wäldern und in Wäldern. Hier könntest du noch ein wenig optimieren“ (Raubtiere nahe am und im Wald aufstellen) und „Die Wälder würde ich noch ein weniger "luftiger" gestalten und die Abstände der Bäume zu einander etwa um 20% vergrössern“.

**Plätze löschen: der Spielstands-Platz lässt sich löschen (SV7)** (2026-10-23) — Wunsch: „alles drin ausser SV Spielstand-Plätze: Plätze löschen“ — die Listen von SV5/SV6 kannten nur Überschreiben; jetzt löst die Löschtaste auf einem Platz (Entf / Y am Gamepad, neu `InputState.IsMenuDelete`) sein Löschen aus: Ja/Nein-Bestätigung („Spielstand löschen? <Bezeichnung> — Dies lässt sich nicht rückgängig machen.“), bei Ja wird die Platzei gelöscht, die Liste baut an Ort und Stelle frisch auf (die Auswahl bleibt per `ClampSelectedEntry` in Reichweite) und ein Toast meldet „Spielstand gelöscht“; bei Fehler bleibt die Liste offen mit „Löschen fehlgeschlagen: …“. Store: neu die statische `SaveGameStore.DeleteSlot(path)` — Vertrag: nur Plattnamen (SLOT_NAME) **in** `SavesFolder`, sonst `ArgumentException` mit deutscher Meldung (außerhalb des Ordners oder Fremdnamen wie `einstellungen.json` bleiben heil), fehlende Datei gibt `FileNotFoundException`; die Nummer wird mit dem nächsten `NextSavePath` (kleinste freie) wieder frei — dokumentiert. Eintrag: `MenuEntry.Deletable` + `DeleteSelected`-Ereignis; `MenuScreen` leitet `IsMenuDelete` auf den gewählten Eintrag; gelöscht wird nur, was `Deletable` trägt („Neuer Spielstand“ und „Zurück“ bleiben immer an Ort und Stelle). Beide Menüs (`LoadGameScreen`, `SaveGameScreen`) markieren ihre Platz-Einträge als löschtogefähigt und rufen nach dem Löschen `NeuAufbauen()` auf (Liste ersetzen + Auswahl klammern, Vertragskommentare dazu). Tests: +4 `SaveSlotsTests` (Löschen und Nummer-wird-frei, außerorts bleibt heil + `ArgumentException`, Fremddame `ArgumentException`, fehlend `FileNotFoundException`) — sie laufen mit `AOE_SPEICHER_ORDNER` in einem TempOrdner, der echte Ordner neben den Einstellungen bleibt unberührt. **Abnahme:** `dotnet build` 0 Fehler · `dotnet test` **463/463** · Strukturprüfung `checks/sv_plaetze.py` (neu: `DeleteSlot`-Wache, Deletable/DeleteSelected in beiden Menüs, Klammer-Auswahl, `IsMenuDelete`) grün und **gegen den Altstand rot** (in Scratchpad-Kopie nachgewiesen) · Gruppe `tools/spielablauf menue speichern karten` auf 3 Karten grün · `tools/ai-pruefung` ok. **Offen:** Sichtprüfung durch den Nutzer im laufenden Spiel (Entf über einem Platz, Ja/Nein, Liste aktualisiert, „Spielstand gelöscht“).

**Kartengrößen umgebaut (C11, Folge)** (2026-10-23) — Wunsch: „die Kartengröße Standard löschen; der Standard soll die Karte Groß werden, Maximal heißt Kontinent, dazu eine größere World (nochmal doppelt so groß)“. Die frühere Standard 64×64 ist entfernt. Neue Stufen im Menü: **Standard 90×90** (die frühere Groß-Karte), **Kontinent 128×128** (die frühere Maximal-Karte), **World 181×181** (32 761 Kacheln, doppelte Fläche einer Kontinent-Karte — Fortsetzung der Ladder, die jede Stufe die doppelte Fläche hatte). `MapSize { Standard, Continent, World, Test }`; `MapSizes.Name` schreibt Standard/Kontinent/World. **Wichtig:** die Dichte-Referenz ist `MapSizes.BaseSide = 64` fixiert — `ForSize` rechnet relativ dazu, nicht relativ zur neuen Standard 90. Ohne den Fix hätte die neue Standard (90²) nur die halbe Ausbeute der alten Groß-Karte gehabt; so behalten Groß→Standard und Maximal→Kontinent exakt ihren bisherigen Karteninhalt, und World trägt die acht-fache Grundausstattung auf der acht-fachen Fläche (= doppelte Kontinent-Fläche, gleiche Dichte). Test 32² bleibt unverändert (Referenz 64, wie vor dem Umbau). **Migrationspfade (einmalig):** (1) `SaveGameStore.Deserialize` mappt alte Aufzählungs-Namen „Large“→Standard, „Max“→Continent, bevor das JSON geparst wird (die Namen sind serialisiert — ohne Mapping wären frühere Spielstände scheinbar kaputt); (2) Einstellungen: neues Feld `MapSizeVersion` — MainMenuScreen migriert bei `Version < 1` die Zahlen (alte 1 „Groß“ → 0 Standard, alte 2 „Maximal“ → 1 Kontinent, alte 0 „Standard“ → 0, da die 64² nicht mehr angeboten wird); die Version wird beim nächsten Größenwechsel mitgespeichert (keine Schreibzugriffe beim Menüstart), (3) CLI `--karte` akzeptiert jetzt `standard|kontinent|world`, die alten Namen `gross`/`max` heißen dieselben Karten wie heute. **Harnisch:** `tools/spielablauf` `Welt()` baut weiter die 64×64-Basisreferenz (unskalierte `MapSettings`) — alle Gruppen prüfen weiter ihre ursprünglichen Karteninhalte; `Welt(MapSize)` ist die neue Überladung für die Größenprüfung (Standard 90², Kontinent 128², World 181², je nach Format). **Änderungen:** MapSettings.cs (Enum, Side, Name, BaseSide, Dimensions(int,float), ForSize-Doku), SaveGameStore.cs (Name-Mapping), AgeOfEvolutionsSettings.cs (MapSizeVersion), MainMenuScreen.cs (Migration, Doku), AgeOfEvolutionsGame.cs (CLI), spielablauf (Welt-Überladung, karten-Gruppe, menue-Wechsel), kartenpruefung (Test aus dem Dichte-Vergleich — kein Produktformat), c11_karten.py, README. **Abnahme:** `dotnet build` (0 Fehler) · `dotnet test` · `tools/spielablauf -- karten menue` · `tools/kartenpruefung -- groessen` (Test-Karte ist kein Produktformat, ihre Dichte zählt nicht mit) · `python tools/ollama-agent/checks/c11_karten.py` · Breite Regression wie zuletzt. **Offen:** Sichtprüfung der drei Namen + der World-Karte im laufenden Spiel durch den Nutzer; nächster Release (nach v0.4.8) trägt den Umbau.

**Mauszeiger-Hervorhebung: das Klickziel wird leicht heller gezeichnet (C17)** (2026-10-23) — Wunsch: „man sieht nicht immer genau was man mit der Maus gerade auswählen würde. Also ob die Maus jetzt einen Baum auswählen würde oder den Dorfbewohner daneben. Heisst wenn die Maus über einem Objekt ist, müsste das Object leicht hervorgehoben werden. Zum Beispiel etwas heller gemacht werden.“ (Seit heute Regel: alle Programmieraufgaben selbst, kein qwen3.8:27b.)

Teildatei `Screens/RTSGameplayScreen.Hover.cs`. `HoverUnder(Weltpunkt)` prüft jeden Bild, was der Linksklick an der Stelle täte — **dieselbe Reihenfolge wie `LeftClick`**: Setzmodus → nichts; mit Auswahl ein sichtbarer Gegner → er; eigene Figur → sie; ohne Auswahl das Gebäude darunter; mit Auswahl das fremde Gebäude (Angriff); mit Auswahl und Dorfbewohnern das eigene beschädigte Gebäude (Reparatur, C15); mit Auswahl das lebende Raubtier auf der Kachel (RT); mit Dorfbewohner in der Auswahl die erforschte Rohstoffkachel mit Vorrat (dieselbe Bedingung wie `IssueCommand`). `HandleRtsInput` setzt daraus das Feld `_hover` — über der Leiste und im Setzmodus hebt nichts. Gezeichnet wird nicht als Rahmen, sondern **echtes Aufhellen**: ein zweiter Durchgang desselben Bilds im Additivton `HoverLift (40,40,40,0)` — Alpha 0 addiert im vormultiplizierten AlphaBlend (derselbe Trick wie das Schmiedefeuer A5) etwa ein Sechstel der Eigenfarbe darüber; die Umrisse bleiben exakt. Eingebunden in allen Zeichenschichten mit optionalem `bool hover`: Figuren (auch die Bild-Fallbacks), Gebäude (das stehende Bild; die wedelnde Fahne bleibt im Standbild — bei 40/255 unsichtbar anders), Bäume (mitgeschwungen, Streife für Streife), Beerenbüsche, Tiere und Fleisch, Stein- und Goldhaufen. Feldkacheln und Baugerüste heben noch nicht (dokumentierte Grenze).
Umgesetzt von Hand (Regel seit 2026-10-23: nie auf qwen3.8:27b wechseln, alles selbst).
Abnahme: Builds DesktopGL + WindowsDX 0 Fehler (die 2 Warnungen in EconomyAi sind vorbestehend) · `dotnet test` **458/458** · neue Gruppe `tools/spielablauf hover` (acht Abläufe je 3 Karten: eigene Figur auch ohne Auswahl, Gegner nur mit Auswahl, Gebäude ohne / fremdes mit Auswahl, Reparatur nur mit Dorfbewohner, Baum nur mit Dorfbewohner (Soldaten: None), Raubtier nur mit Auswahl, Setzmodus hebt nichts, `HandleRtsInput` pflegt `_hover` (Klick auf die Figur, über der Leiste nichts); dreimal hintereinander grün) · neue Strukturprüfung `tools/ollama-agent/checks/c17_hover.py` (Vertragsbausteine, Additivton Alpha 0, alle sechs Einbindungsstellen) grün und **gegen den Altstand rot** (in Scratchpad-Kopie nachgewiesen) · breite Regression `linksklick auswahl ziele soldaten angriff verteidigung kampfbild raubtiere wild schafe tuer strassen neubauten bauen weiterbauen bauphasen pfeile farm beweg zielwechsel schatten` auf 3 Karten grün (`autoantwort` dabei einmal von vornherein bekannt zufällig rot — im RT-Eintrag dokumentiert, keine Bewegung im Code berührt) · Startprobe GL + DX. **Offen:** Sichtprüfung durch den Nutzer im laufenden Spiel (Schwebe über Figur, Baum, Haufen, Gebäude).

**Raubtiere: Bären und Wölfe greifen an, wer ihnen zu nahe kommt (RT)** (2026-10-23) — Wunsch: „Ich würde gerne noch zwei weitere Wildtiere im Spiel einfügen. Bären und Wölfe in hoher qualität. Kommen Dorfbewohner oder Soldaten den Tieren zu nahe werden sie von ihnen angegriffen. Wie Wildschweine (nur seltener) laufen sie herum aber von Gebäuden halten sie Abstand (mindestens 4-5 Kacheln). Benutze die Lokalen model für die Erstellung“ und „Sie verfolgen aber dann keine Menschen wenn man davon läuft nur wenn man zu nahe zu Ihnen hinläuft“.

Kern (`Data/TileMap.Raubtiere.cs`, `TileMap` ist jetzt `partial`): Bär und Wolf sind Wild wie die Wildschweine (`FoodSource.Bear`/`Wolf`, `IsWild`, neu `IsPredator`), das `WildAnimal` trägt dazu `Health`, `AttackCooldown` und `Strike` (Angriffsbild). Lebend trägt ihre Kachel keine Nahrung — man muss sie erst erlegen. Karte: 2–3 Bären (Einzelgänger) und 2–3 Rudel zu 2–3 Wölfen (`MapSettings`, wachsen mit der Kartenfläche), aufgestellt nach den Stadtzentren (`PlacePredators` am Ende von `InitializeRandomMap`), mindestens 24 Kacheln (Manhattan, `PredatorStartDistance` 12) von beiden Startplätzen — weiter weg als die Start-Rehe — und 5 Kacheln von jedem Gebäude. `UpdatePredators` (jedes Bild aus `UpdateUnits`): steht eine lebende Einheit, egal welches Spielers, höchstens `PredatorReachTiles` 1,25 Kacheln von der Kachelmitte, schlägt das Tier die nächste (Bär 6 Schaden alle 2 s, Wolf 3 alle 1,5 s, minus Rüstung, mindestens 1), blickt zu ihr und wandert nicht; mitten im Schritt schlägt es nicht. **Es verfolgt niemanden** — wer weggeht, ist sicher. Ohne Opfer wandert es seltener als ein Wildschwein (Bär 6–12 s, Wolf 4–9 s, Wildschwein 2–5 s) und nie auf eine Kachel näher als `PredatorBuildingDistance` 5 (Chebyshev zur nächsten Gebäudekachel, auch Baustellen beider Spieler); steht es zu nah (ein neues Gebäude), zieht es sich Schritt für Schritt auf dem kürzesten Weg nach draußen zurück (Breitensuche bis 12 Kacheln, um Wald und Felsen herum). Erlegen (`DamagePredator`): Bär 80 LP → liegt als Fleisch da (400 Nahrung), Wolf 20 LP → verschwindet. Spielstand: `Health` und `AttackCooldown` im `AnimalSave`.
Spielbildschirm (`Screens/RTSGameplayScreen.Raubtiere.cs`): jeder Schlag klingt („treffer“) und löst die Angriffswarnung aus; ein getroffener **Soldat** ohne eigenes Ziel wehrt sich (`AttackAnimal`), Dorfbewohner arbeiten weiter. Klick mit Auswahl auf ein sichtbares Raubtier (auch auf die Kachel darüber oder daneben — das Bild ragt hinein) = Angriffsbefehl (`Unit.PreyTarget`); Nahkämpfer treten auf 0,75 Kacheln heran (und werden gebissen), Schützen schießen aus ihrer Bogenvorlage (`ArrowTarget`) und bleiben unbehelligt. Ist der Bär erlegt, zerlegen ihn die beteiligten Dorfbewohner gleich (`PreyDone`), wie Jäger in AoE. Schlagbilder und Blick wie gegen Einheiten (`IsStriking`, `UpdateUnitMotion`).
Bilder (Qwen-Image-2512 lokal über ComfyUI, `tools/bilder` Gruppen `tiere`, `tiere_lauf`, `fleisch`): je zwei Bären (stehend; schnüffelnd mit gesenktem Kopf) und Wölfe (grau, stehend; dunkel, schleichend), je mit zwei Laufbildern, einem Angriffsbild (Bär brüllend mit erhobener Pranke, Wolf zähnefletschend) und das Fleisch des Bären — in 256 statt 128 px Breite. Gezeichnet mit `BEAR_WIDTH` 1,3 und `WOLF_WIDTH` 1,0 Kacheln, Lauf- und Angriffsbild wie beim übrigen Wild, Schlagschatten wie alle Tiere, roter Lebensbalken über einem verwundeten Raubtier, ein erlegter Wolf sinkt in 0,4 s zu Boden und verblasst in 1,2 s. `qwen_image.py` kann Masken jetzt weich auslaufen lassen (`"weich"`): harte Rechteckkanten hinterließen Nähte und abgeschnittene Beine.
Umgesetzt vom lokalen Modell (`qwen3.8:27b`) nach Vertrag in sechs Aufgaben, je 16–41 s: RT1a (einfache Kernrümpfe, Spielstand), RT3a (Zeichenrümpfe) und RT3b (Einbindung der Bilder) im ersten Lauf angenommen. RT1b scheiterte zweimal am Build (erst `ContainsKey(px, py)` ohne Tupelklammern und `nx`/`ny` doppelt, nach der Rückmeldung eine in einem `if`-Block deklarierte Variable `center`) — die sonst vertragstreue zweite Fassung **von Hand** um eine Zeile korrigiert (Deklaration vor den Block). RT2a scheiterte erst an `GetTile(...).Resource` statt `ResourceType`, im zweiten Lauf nur an den Tests, die RT1b brauchten; RT2b ebenso nur daran — beide abgelehnten Fassungen eingespielt und mit ihren eigenen Verify-Listen abgenommen (Lehre: Verify-Listen nicht an noch offene Aufgaben hängen). Einbindung, Datentypen, Spielstand und `.mgcb` zeichengleich mit der Referenzumsetzung.
Abnahme: Builds DesktopGL + WindowsDX 0 Fehler · `dotnet test` **458/458** (+22 `RaubtiereTests`: Aufstellen, Gebäudeabstand, Zufallskarten fern der Startplätze und Gebäude, sofortiger Schlag in Reichweite, Takt je Art, Abstand halten = unbehelligt, **kein Verfolgen**, nächstes Opfer, Tote nicht, tödlicher Schlag, kein Schlag mitten im Schritt, Rückzug vom neuen Haus auch um einen Waldwinkel herum, Wandern nie in die Zone, Bär → Fleisch, Wolf verschwindet, `LocatePredator`, Spielstand, `RebuildWildAnimals`) · neue Gruppe `tools/spielablauf raubtiere` (annähern und weggehen, Gegenwehr der Miliz gegen einen Wolf, Jagd per Klick mit fünf Dorfbewohnern bis zum Zerlegen, Bogenschütze aus der Ferne unverletzt, Rückzug vor einem neuen Haus) auf **24 Karten in Folge** grün · `angriff zielen verteidigung kampfbild zielwechsel kampfklang wild schafe speichern pfeile schatten` und ein breiter Lauf über 38 weitere Gruppen grün — die Prüfwelt räumt dafür die zufälligen Raubtiere ab; rot bleiben wie vorher `karten` (erwartet Stadtzentren in den Ecken, seit SZ1 überholt) und zufällig `autoantwort` („Karte zu klein für die Mitte“) · `tools/ai-pruefung` (KI gegen KI, `gegenwehr`, `entwicklung 25`) mit Raubtieren auf der Karte ok · `tools/kartenpruefung wild start fisch` · Mutantenlauf 23 von 23 gefunden (u. a. Verfolgen statt Stehenbleiben, doppelte Reichweite, Wandern in die Gebäudezone, keine Gegenwehr, Dorfbewohner wehren sich, Klick nur auf die Kachel, Schütze läuft heran) · `checks/rt_raubtiere.py` (Einbindung, Content), `u_vertrag.py` · Startprobe GL + DX · Fotos im Spiel: Prüfbogen aller 16 Zustände (Stand, Lauf 1, Lauf 2, Angriff je Bär, Bär 2, Wolf, Wolf 2) pixelgleich mit der Referenz, dazu Fleisch, Lebensbalken, umsinkender Wolf und eine Kampfszene. **Offen:** Sichtprüfung durch den Nutzer; eigene Geräusche für Bär und Wolf (bisher „treffer“ und „tod“).

Davor: **Zufällige Startplätze: das Stadtzentrum steht nicht mehr fest in der Ecke (SZ1)** (2026-10-22) — Wunsch: „ich würde gerne zuerst sicherstellen das der Spieler nicht immer in der Linken oberen Ecke anfängt. Das Dorfzentrum soll irgendwo per zufahl hingestellt werden und mindest Abstand zum Gegner haben der die Hälfte der Kartenbreite entspricht".

`TileMap` würfelt beide Startplätze zuerst (`ChooseStartPositions`, vor `AddResourcePatches`): beide unabhängig gleichverteilt in der Randzone x 3…Width-7, y 3…Height-7 (darin passen `ClearStartArea` bis +5 und die Dorfbewohner-Versätze), euklidischer Abstand mindestens die halbe Kartenbreite (`Width / 2,0`), bis 400 Würfe, bei sehr kleinen Karten die gegenüberliegenden Ecken des Bereichs. `StartPosition(owner)` liefert die Plätze nach außen. Alle bisherigen Ecken-Annahmen lesen die Felder `_startP1`/`_startP2`: `NearStartArea` (Seen meidet die Mitten beider Stadtzentren), `TooCloseToStart` (neu symmetrisch, je Manhattan `dist * 2`), `PlaceStartResources` (Stein und Gold zur Kartenmitte hin, Richtung je Achse aus der Lage zur Mitte), `PlaceDeer` (je eine Startjagd-Herde), `PlaceStartingPositions` (Stadtzentren; Dorfbewohner-Versätze gleich). Der Startblick der Kamera (`RTSGameplayScreen.LoadContent`) folgt `StartPosition(0)` statt (3, 3). Die leere Karte (`CreateBlank`) behält (3, 3)/(0, 0) - dort kommen die Stadtzentren aus dem Spielstand.
Umgesetzt von Hand (die GPU war mit 30,7/32,6 GiB belegt, Ollama hätte kein qwen3.8:27b geladen; Nutzer: „du kannst das direkt selber übernehmen"). Die Aufgabe SZ1 steht mit Vertrag und Abnahme in `tasks.json` bereit.
Prüfwerkzeuge von den Ecken gelöst: `tools/spielablauf` `Welt.Bauplatz`/`Welt.FreieKachel` tasten jetzt die ganze Karte ab (vorher 0..39 - bei einem Start rechts unten fand sich kein einziger Bauplatz), `FarmErnte` verlangt für die angeklickte Farm-Mittelkachel `IsTileExplored` (ein Klick in den Nebel war ein Laufbefehl ohne Ernte). Neue Kartenprüfgruppe `startabstand` (Abstand ≥ halbe Breite, Randzone, nicht immer derselbe Platz); neue Strukturprüfung `checks/z1_startplaetze.py` (kein Eck-Anker mehr in den Start-Methoden, Reihenfolge Würfelung vor Klumpen, Kamera folgt).
Abnahme: Builds DesktopGL + WindowsDX 0 Fehler · `dotnet test` **436/436** (+4 `StartplaetzeTests`: Abstand ≥ halbe Breite auf fünf Kartenformaten je 20 Karten, Randzone, Stadtzentrum + vier Dorfbewohner am Platz, über 40 Karten nie derselbe Platz) · `tools/kartenpruefung startabstand start wild beeren fisch` grün — Abstand im Schnitt 42,0, kleinster 32,7 (gefragt ≥ 32), Spieler 1 startet auf 50 von 50 verschiedenen Plätzen, Stein/Gold bleiben in Laufweite (höchstens 10 Kacheln) · `tools/spielablauf strassen wegkarte gebaeudewege nebelboden festerboden pfad bauen weiterbauen bauphasen zeitalter speichern tuer turm neubauten reparatur dunkel animation pfeile farm` auf 3 Karten grün · `checks/z1_startplaetze.py` grün (vorher korrekt rot gegen den Altstand) · Startprobe gl. **Offen:** Sichtprüfung im Spiel (Kamera startet beim eigenen Stadtzentrum, der Gegner ist mindestens eine halbe Kartenbreite weg).

Davor: **Mehrere Spielstand-Plätze: Laden und Speichern als Listen (SV5, SV6)** (2026-10-22) — Wunsch: „I can already save a game. But I want to save many games. So the menü needs also to show all possible load points.“

Plätze sind Dateien im bisherigen Ordner `%APPDATA%\AgeOfEvolutions\`: der erste heißt weiter `spielstand.json` (der Altstand bleibt sichtbar und überschreibbar), jeder weitere `spielstand-2.json`, `-3.json` … die kleinste freie Nummer ab 2. `SaveGameStore` bekommt die Platz-Statik: `SavesFolder` (mit Öffnung `AOE_SPEICHER_ORDNER` für Prüfungen, wie `AOE_SPIELSTAND_DATEI`), `ReadHeader` (liest mit `JsonDocument` nur Speicherzeit, Spieldauer und Zeitalter — die Welt wird für die Liste nicht aufgebaut; die weggesparten Standardwerte `GameSeconds` 0, `Ages.Current` Dark und `Id` 0 sind eingearbeitet), `ListSaves` (nur `spielstand(-Zahl).json`, kaputte Stände übersprungen, neuester zuerst) und `NextSavePath`; `SaveSlot.Label` zeigt „22.10.2026 21:14 · Ritterzeit · 37 min“ (Mittelhochpunkt 183 ist in der Menüschrift 32–254). **Hauptmenü:** „Spiel laden“ öffnet die neue Liste `LoadGameScreen` (Eintrag je Platz + „Zurück“; Klick lädt — `SaveGameMapper.Restore` weiter als Probe —, ein kaputter Stand meldet „Spielstand nicht lesbar“ und die Liste bleibt offen); die Ladeliste gehört zum Hauptmenü, das Pausenmenü speichert nur. **Pausenmenü:** „Spiel speichern“ öffnet `SaveGameScreen`: „Neuer Spielstand“, je Platz einer zum Überschreiben, „Zurück“; gemeldet wird „Spiel gespeichert“ (Liste schließt, Meldung bleibt 1,5 s) oder der Fehlergrund. `--laden` unverändert (Standardort wie bisher).
Umgesetzt von Hand: die Aufgaben SV5 und SV6 standen mit Verträgen, Rümpfen und Abnahme wie immer im `tasks.json` bereit, aber der lokale Agent konnte `qwen3.8:27b` in diesem Fenster nicht laden — die GPU war mit 31/32,6 GiB fremd belegt, Ollama meldete OOM. Die Rumpfumsetzung darum selbst übernommen; abgenommen ist sie über genau die Verify-Listen der beiden Aufgaben. `_cs.py`-Korrektur beim Prüfen: der Methoden-Finder übersah jetzt auch Konstruktoren mit `: base(...)`-Initializer nicht mehr (Falle 7-Verwandter).
Abnahme: Builds DesktopGL + WindowsDX 0 Fehler · `dotnet test` **426/426** (+14 `SaveSlotsTests`: Kopf-Lesung samt Standardwerten und Kaputtheit, Reihenfolge, Fremd-`.tmp`/Ordner/Fremdnamen ignoriert, Groß-/Kleinschreibung, Nummerierung ab 2 ab der kleinsten Lücke, `Label`) · Gruppe `menue` auf die Listen und `AOE_SPEICHER_ORDNER` in %TEMP% umgestellt, mit echtem Mini-Spielstand statt `{}` · `checks/sv_menue.py` der neuen Einbindung angepasst · neue Strukturprüfung `checks/sv_plaetze.py` (Rümpfe gefüllt, beide Listen rufen Vertrag und Menüs öffnen sie) · `sv_laden.py gl|dx` und `start_rts.py gl|dx` grün. **Offen:** Sichtprüfung der beiden Listen durch den Nutzer. (Plätze löschen: oben eigener Eintrag, SV7 — ab 2026-10-23 umgesetzt.)

Davor: **Schlagschatten wie Sonnenschatten (C7)** (2026-10-22) — Wünsche: Schatten „brauch es auch“; dann zu den ersten Ovalen „die Schatten müssen schon alle in die gleiche Richtung zeigen“ und „sie haben die falsche Form“, „sie dürfen keinen Abstand haben“, „prüf doch mal wie reale schatten wirklich geworfen werden“, zu den Bäumen „da geht noch mehr“, zu Gebäuden und Haufen „komplett eine andere Form“ und „nur einen Strich als Schatten“; Vorbild `errors/Schatten.jpg` (Quader in der Sonne: Licht von links hinten, Schatten nach rechts vorn); dann ein Schattenkeil nach oben an einer Dachtraufe (`errors/rot markierter fehler.png`, „diesen Fehler hat fast jedes Gebäude“) und „mach die Schatten kürzer etwa halb so lang“; zuletzt ein unten gerade abgeschnittener Kronenschatten (`errors/Schatten ist hier scharf abgeschnitten.png`).

Teildatei `Screens/RTSGameplayScreen.Schatten.cs`. Jedes stehende Objekt wirft seine eigene Silhouette, nach den Regeln echter Sonnenschatten: **parallele Strahlen** - alle Schatten fallen nach rechts vorn (Licht von links hinten, die Qwen-Bilder sind links hell; `SHADOW_SKEW` 0,38 und `SHADOW_FLATTEN` 0,175 je Bildpunkt Höhe, Sonne etwa 67° hoch) und liegen so ganz sichtbar vor dem Objekt; **am Bodenkontakt** - Gebäude und Haufen je Spalte von ihrer untersten deckenden Zeile aus (jede Wand steht auf ihrer eigenen Unterkante, der äußere Rand ist der Umriss) - die Bodenlinie steigt vom tiefsten Punkt nach außen höchstens einen Punkt je Spalte, so stehen Dachüberstände, Fahnentücher und Erker am Rand auf der Wand statt in der Luft -, die Schattenpunkte benachbarter Spalten werden verbunden, damit der Schatten bei schräger Unterkante geschlossen statt schraffiert ist; Bäume, Büsche, Figuren und Tiere als Körper: jede Bildzeile eine waagerechte Ellipse (Tiefe `SHADOW_DEPTH` 0,5 der Breite) vom tiefsten Punkt aus - so wirft eine Krone einen runden Fleck, mit dem Stamm am Fuß verbunden; **Kernschatten ohne Doppeltdunkel** - alle Masken kommen mit Maximum (`ShadowUnion`) in ein eigenes Render-Target, das einmal über den Boden gelegt wird (`BeginCastShadows`/`EndCastShadows` um `DrawTileMap` und `DrawUnits`), der Bildpuffer behält dafür seinen Inhalt (`RenderTargetUsage.PreserveContents` in `AgeOfEvolutionsGame`); **scharfer Rand** (`SHADOW_SOFT` 1); **kühler Schatten** - im Schatten bleibt das blaue Himmelslicht (`SHADOW_TINT`, die Hälfte des Lichts fehlt), Laub lässt Licht durch (`TREE_SHADOW_DENSITY` 0,85). Die Masken entstehen einmal je Bild in halber Auflösung (`HalfAlpha`, `BakeShadowMask`, `ShadowMaskFor`). Felder sind flach und werfen keinen Schatten mehr; die Ovale (`_shadowTex`, `BuildShadowTexture`) sind weg.
Umgesetzt vom lokalen Modell nach Vertrag in neun Aufgaben (C7sch3a–f, C7sch4, C7sch5, C7sch6, je 10–30 s; C7sch5 - Glättung der Bodenlinie - im ersten Lauf; C7sch6 - die Maske ist unten um die halbe Tiefe der breitesten Krone und den weichen Rand höher - im zweiten, den ersten hatte meine eigene, veraltete Strukturprüfung abgelehnt): 3b erst im zweiten Lauf (LINQ ohne `using System.Linq`), 3f bessert eine Abweichung in `HalfAlpha` nach (bei ungerader Zahl verdeckter Zeilen fiel eine Zeile weg - nur für Bauphasen; der Test prüfte zuerst nur eine gerade Zahl), C7sch4 dreht die Richtung nach vorn: im ersten Lauf nahm das Modell die oberste statt der untersten Zeile als Fuß, im zweiten blieb nur CS1628 (out-Parameter in einer lokalen Funktion) - **von Hand behoben** mit lokalen Kopien `sw`, `sh`. Einbindung zeichengleich mit der Referenz. Davor verworfen: zwei Fassungen mit Ovalen (C7sch, C7sch2) und eine nach rechts hinten (lag großteils hinter dem Gebäude, übrig blieben Striche).
Abnahme: Builds DesktopGL + WindowsDX 0 Fehler, 0 Warnungen · `dotnet test` **412/412** · Gruppe `tools/spielablauf schatten` neu (Maske Punkt für Punkt gegen eine zweite Umsetzung des Vertrags, 10 Formen je mit Kontur und als Körper; Schatten hängt am Fuß, fällt nach rechts vorn; Deckkraft 128/127; Block nicht dunkler als 255; `HalfAlpha` mit Spiegelung und verdeckter Oberkante, auch ungerade; `ShadowDest`) mit `farm feld pfeile bauphasen feuer` grün · Strukturprüfung `checks/c7_schatten.py` in fünf Stufen (Grafikrümpfe nach Vertrag, jeder Schatten direkt vor seinem Bild, keine Ovale mehr) · `u_vertrag.py` · Mutantenläufe 5 von 5 und 4 von 4 gefunden; neuer Fall „Dachüberstand“ (rot ohne Glättung) · Startprobe GL + DX · Fotos im Spiel mit und ohne Schatten · Prüfbogen mit jedem Gebäudebild aller vier Zeitalter, Haufen, Bäumen und Figuren samt Schatten (Nachrechnung in Python) vor der Abnahme durchgesehen. **Grenze:** Figuren und Grasbüschel im Schatten bleiben hell (sie werden nach dem Schattenbild gezeichnet) - nächster Schritt wäre ein Effekt, der sie am Schattenbild abdunkelt.

Davor: **Türweg: die Straße läuft unter dem Gebäude bis an die Tür (T16)** (2026-10-21) — Wunsch: die Straße hält an der Unterkante des Gebäudes an; sie soll noch unter dem Gebäude hindurch bis an die Tür weiterlaufen.

`RTSGameplayScreen`: `DoorColumnOf` (Türspalte = Türanteil der Bauwerksbreite, geclampt auf die Gebäudeweite — `DoorRoadOf` teilt sich jetzt diese Stelle, Türort bleibt gleich) und neu `ConnectDoorRoad` (Vertrag: Mauern, unfertige Gebäude, Dunkle Zeit, keine Wege oder schon Weg an der Tür → nichts; sonst in der Tür-Reihe `b.Y + b.Height` den nächsten Weg in höchstens `DOOR_ROAD_MAX` = 12 Spalten suchen und die Lücke Kachel für Kachel zur Tür ausgleichen — nur über `CanCarryRoad`-Kacheln (Gold, Feld, Gebäude unterbrechen), Wegstufe = max(aktuelle Stufe, Zeitalterstufe); Rückgabe = gezählte Kacheln). Eingehängt in `ConnectToRoads` (Gebäude-Vollendung und Zeitaufstieg) hinter `ConnectBuilding`. Zeichenseite: `DoorRoadRects()` (pure Logik ohne Grafiken, `tools/spielablauf`-tauglich: je Gebäude mit angelegter Tür ein Rechteck in der Türspalte von der Unterkante bis zur Türschwelle, Bandbreite der erreichten Wegstufe: Stufe 1 = 0,24 / Stufe 2 = 0,27 / Stufe ≥ 3 = 0,30 der Kachelkante) und `DrawDoorRoad` (eigener Durchgang nach `DrawRoads`, nur bei Wege: Weg-Texturstück mit Quell-/Zielrechteck im `ROAD_TEXELS`-Maßstab des Shaders — der Kopf setzt sich nahtlos fort — gefärbt wie `DrawRoads`; danach `ReleaseTextureUnits`).
Abnahme: `dotnet build AgeOfEvolutions.slnx` 0 Fehler, keine neuen Warnungen (alle Warnungen in Testdateien, vorbestehend) · `dotnet test` **412/412** · neue Gruppe `tools/spielablauf tuerweg` (8 Pröbungen × 3 Karten: Dunkle Zeit = keine Türwege; Feudalzeit ohne Weg = nichts passiert; Lücke 4 Spalten = 4 Kacheln ausgeglichen, Türkachel gezeichnet, Stufe 1, Türpunkt + Tiefe, Türwege-Rechteck in Türspalte an der Unterkante; Ritterzeit = Ausgleich auf Stufe 2; Palisadenmauer = kein Türweg; Tür schon angebunden = nichts passiert; Distance = 12 Spalten ausgeglichen, 13 nicht; Goldblockade = Halt vor der Goldkachel) grün · `tools/spielablauf strassen wegkarte gebaeudewege nebelboden festerboden pfad bauen weiterbauen bauphasen zeitalter speichern tuer turm neubauten reparatur dunkel animation pfeile farm` auf 3 Karten grün · `tools/ai-pruefung` alle Prüfungen ok (beide KI-Instanzen) · Mutantenlauf 2 von 2 gefunden (`DOOR_ROAD_MAX` 12→5 bricht Distance 12; ohne `CanCarryRoad`-Gate läuft die Goldblockade durch) · `checks/u_vertrag.py` mit `DoorColumnOf ConnectDoorRoad DoorRoadRects DrawDoorRoad` grün · Startprobe GL + DX (je 10 s ohne Absturz). **Offen:** visuelle Sichtprüfung durch den Nutzer (Screenshot mit Türweg im Spiel) — die Headless-Tools zeichnen keine Frames; die Änderung liegt un-committed im Arbeitsbaum.

Davor: **Feuer in der Schmiede und Kaminrauch, je Haus und Schmiede genau ein Kamin (A5, C6f)** (2026-10-20) — Wünsche: „die Animation für die Feuer in der Schmiede fehlt. So wie der Kaminrauch von den häusern“, dann „achte darauf das jedes gebäude nur einen Kamin hat“ und „wo nötig musst du das Bild neu generieren mit einem Kamiin“.

Neuer Abschnitt „A5 Feuer und Rauch“ in `Screens/RTSGameplayScreen.Animationen.cs`, alles zustandslos aus `animationTime` (nichts im Spielstand). **Feuer** (`DrawForgeFire`): über dem gemalten Feuer ein flackernder Lichtschein (`FireFlicker`, drei Sinus in krummen Takten), fünf Flammenzungen (`FlameTongue`, Bild `FlameTexture`: unten breit, oben spitz; außen orange, innen gelb, jede im eigenen Takt, außen kürzer und nach außen geneigt) und sechs Funken (`Spark`), die aufglimmen, steigen und verlöschen. Alle Farben mit Alpha 0 — im vormultiplizierten AlphaBlend des Batches addieren sie sich, das Feuer leuchtet ohne eigenen Batch und bleibt in der Tiefensortierung. Feuerstelle je Bild gemessen (`ForgeFires`: Fuß, Breite, Höhe der gemalten Flammen). **Rauch** (`DrawChimneySmoke`): je Kamin zehn weiche Wolken (`SmokePuff`, `PuffTexture`), gestaffelt alle 0,5 s, 5 s Aufstieg über 220 Bildpunkte; sie wachsen, werden heller und verwehen, der Wind (`Wind.Gust` am Gebäude, dieselben Böen wie Bäume und Weizen) treibt sie nach rechts. Kaminöffnung je Bild gemessen (`ChimneyTops`, ein `Vector2` je Bild). Baustellen brennen und rauchen nicht (nur der fertige Zweig von `DrawBuilding` ruft beides).
**Ein Kamin je Gebäude, Bilder ausgebessert** (Qwen-Image-Inpainting, nur die Maskenfläche neu gemalt, Fahne und Tür bleiben pixelgleich): Häuser der Dunklen Zeit (`haus_kamin` Seed 5091, Feldsteinkamin im Strohdach), Feudalzeit (5191, Feldsteinkamin auf den Schindeln) und Imperialzeit (5357, heller Steinkamin mit dunkler Kappe neben der Gaube — Qwen malte auf der engen Schieferfläche meist gar keinen Kamin oder zerschnitt den First, 11 Seeds versucht); die Imperial-Schmiede (`schmiede_ein_kamin` 5397) hat ihren zweiten, linken Kamin verloren. Die alten Einträge stehen ohne `ziel` weiter in `bilder.json`. Haus-Sprites behalten ihre Größe; die Imperial-Schmiede ist oben 2 px kürzer (371 statt 373), ihr `FlagCloth` rückt von y 92 auf 90, ihre Feuerstelle von 268 auf 266. Ritterzeit-Haus und Feudal-/Ritter-Schmiede hatten schon genau einen Kamin.
Umgesetzt vom lokalen Modell nach Vertrag (A5, 4 Züge, 45 s, im ersten Lauf angenommen; Code zeichengleich mit der Referenz, nur Kommentare anders — „außen rot“ von Hand zu „orange“ berichtigt).
Abnahme: Builds DesktopGL + WindowsDX 0 Fehler · `dotnet test` **412/412** · neue Gruppe `tools/spielablauf feuer` (je Haus und Schmiede genau ein Kamin und das Bild dazu, jede Schmiede eine Feuerstelle; `SmokePuff`, `FireFlicker`, `FlameTongue`, `Spark` genau nach Vertrag; Rauch und Funken stetig von Bild zu Bild, Wolken gestaffelt, Flackern zwischen 0,15 und 0,99) mit `pfeile einsturz bauphasen fahne` grün · neue Strukturprüfung `checks/a5_feuer.py` (Einbindung nach dem Windrad, additive Farben, Bausteine der Zeichenrümpfe), `u_vertrag.py`, `c6a_bewegt.py` (Fahnenrechtecke passen zu den neuen Bildern), `c4g_zeitalter.py` (prüft die Pflichtbilder jetzt nach `ziel` statt nach Namen) · Mutantenlauf 18 von 18 gefunden · Startprobe GL + DX · Fotos im Spiel (Foto-Patch in der Scratchpad-Kopie, alle vier Zeitalter, drei Zeitpunkte): Rauch steigt genau aus jedem Kamin, das Feuer wechselt Form und Helligkeit, Funken steigen. Offen: Sichtprüfung durch den Nutzer.

Davor: **Pfeilbilder: einfacher Pfeil und „Befiederte Pfeile“ (A4)** (2026-10-20) — Wunsch: „kannst du danach noch die Pfeile in high quality generieren. Die zwei verschiedenen typen. Also nach der Weiterentwicklung müssen sie ja etwas anders aussehen“.

Die Weiterentwicklung ist die Schmiede-Forschung „Befiederte Pfeile“ (`Tech.Fletching`). Neue Bildgruppe `pfeile` in `tools/bilder/bilder.json` (Qwen-Image 1664×928, waagrecht, Spitze rechts, freigestellt, 128 px breit), je 3 Seeds erzeugt und gewählt: `Content/Effekte/pfeil.png` (Seed 10102: heller Holzschaft, dunkle Eisenspitze, graubraune Federn) und `Content/Effekte/pfeil_befiedert.png` (Seed 10201: Eschenschaft, lange Stahlspitze, rot-weiße Federn mit roter Wicklung), beide in `AgeOfEvolutions.mgcb` (Mipmaps). `Arrow.Fletched` hält beim Abschuss fest, ob der **Besitzer des Schützen** die Forschung hat (`PlayerOf(unit).Techs`); `DrawArrows` zeichnet das passende Bild um den Flugwinkel gedreht und auf `ArrowLength` skaliert (einfach 14, befiedert 17 Weltpixel); fehlt ein Bild, die Striche aus A3 (Federn graubraun bzw. rot). Umgesetzt vom lokalen Modell (A4, 26 s, Code bis auf Kommentare gleich der Referenz).
Abnahme: Builds DesktopGL + WindowsDX 0 Fehler · `dotnet test` **412/412** · `tools/spielablauf pfeile einsturz bauphasen kampfklang zielen verteidigung soldaten angriff kampfbild` auf 3 Karten grün — `pfeile` prüft neu fünf Fälle (ohne Forschung, Spieler 0 bzw. 1 hat sie, je eigener und fremder Schütze) und die Länge; Mutanten „immer Spieler 1“, „immer/nie befiedert“, „gleiche Länge“ alle gefunden · `checks/u_vertrag.py` (ArrowLength, DrawArrows), `start_rts.py gl|dx` · Foto im Spiel (Foto-Patch in der Scratchpad-Kopie, Zoom 4): beide Typen im Flug steigend, waagrecht, fallend klar zu unterscheiden. Der einfache Pfeil ist auf dunklem Gras eher unauffällig (wie ein echter Holzpfeil).

**Update-System repariert: „Update“ als gewöhnlicher Menüeintrag, das Update ersetzt die laufende Installation an Ort und Stelle** (2026-10-20) — Wünsche: „ich glaube das updaten funktioniert noch nicht ganz wie gedacht. Siehe im errors ordner Update in menu.png“, dann „erstens ist es nicht wie die anderen menüs und zweitens scheint das update nicht richtig zu funktionieren“.

Ursache 1, Aussehen: die Update-Zeile war eine eigene, flache Platte mit 24-px-Text, der lange Angebotstext ragte über Platte und Tafel hinaus. Ursache 2, Ablauf (aus den Logs in `release/publish/v0.4.4/win-x64-windowsdx/`): der Klick lud v0.4.5, aber die **DesktopGL**-Zip (`PlatformZip` kannte unter Windows nur desktopgl) und entpackte sie in den Unterordner `AoE_Evolutions_v0.4.5/win-x64-desktopgl/` der laufenden **WindowsDX**-Installation und startete sie dort; die Installation selbst blieb 0.4.4, beim nächsten Start bot sie das Update erneut an. Dazu: `DefaultDownloadFile` rief `GetAsync` ohne `ResponseHeadersRead` — die ganze Zip lag erst im Speicher, der Fortschritt stand bis zum Schluss auf 0; die alte Version schloss sich nur per weiterem Klick; die Stream-Kopie beim Entpacken verlöre unter macOS/Linux das Ausführungsrecht.
Neu (`UpdateService`): Download nach `<Install>/update/`, SHA256, Entpacken nach `update/neu/`, `StagedRoot` (Top-Ordner der Zip), dann `ReplaceInstallation`: jede alte Datei wird zu `<Name>.update-alt` umbenannt und die neue an ihren Platz verschoben — Windows verbietet Überschreiben und Löschen laufender Exe/DLL, erlaubt aber das Umbenennen (an einer laufenden v0.4.4 nachgemessen: 231 von 231 Dateien, auch die 70 geladenen); scheitert ein Schritt, wird alles zurückgesichert. Danach startet die neue Exe aus demselben Ordner, das Hauptmenü beendet die alte genau einmal regulär (`ExitAfterUpdate` → `Game.Exit()`), der nächste Start räumt `*.update-alt*` und `update/` weg (`CleanupAfterUpdate`, bis 20 Versuche à 0,5 s, solange die alte noch endet). Unter Windows kommt die Zip der laufenden Variante (`WindowsDX` = `SharpDX.Direct3D11.dll` liegt neben der Exe). Spielordner ohne Schreibrecht → Browser auf die Download-Seite. Download mit `ResponseHeadersRead` und 15-min-Frist über Kopf und Inhalt; `ExtractZip` per `ExtractToFile` (Unix-Rechte). Menü (`MainMenuScreen`): „Update auf v0.4.5“ ist ein gewöhnlicher Eintrag unter „Beenden“ (gleiche Platte, Maus, Pfeile, Enter), nur mit Angebot sichtbar; während des Laufs „Lade v0.4.5 … 37 %“ mit Balken in der Platte, „Neues Spiel“ und „Spiel laden“ sind dann gesperrt; darunter die kleine Versionszeile (`VersionLine`, lange Fehlermeldungen werden kleiner gezeichnet). Umgesetzt vom lokalen Modell nach Vertrag: U1a (40 s), U1b (zweiter Lauf, 44 s — der erste scheiterte an `Task.Run` ohne `using System.Threading.Tasks`), U2a (16 s), U2b (22 s). Nachbesserung aus U1a: `ExtractZip` hatte die Stream-Kopie behalten und im Kommentar den Grund umgedreht — unter Windows für keinen Test sichtbar; `updatehilfen` prüft jetzt den Zeitstempel aus der Zip, den nur `ExtractToFile` übernimmt.
Abnahme: Builds DesktopGL + WindowsDX 0 Fehler · `dotnet test` **412/412** · `tools/spielablauf updatehilfen updatedienst update menue` grün (neu: `updatehilfen` und `updatedienst`, `update` neu geschrieben; unter Windows ersetzt der Test eine wirklich laufende Exe — `ping.exe` als Stellvertreter); Mutantenlauf 15 von 15 gefunden · `checks/u2_einbindung.py`, neu `checks/start_menue.py gl|dx` (Startprobe ins Hauptmenü — `start_rts.py` zeichnet das Menü nie) · **echter End-to-End-Test gegen GitHub** mit der angenommenen Fassung: Kopie der offiziellen v0.4.4 (WindowsDX) läuft, das Update lädt das echte v0.4.5-Release (185 MB, Fortschritt live), ersetzt 770 Dateien unter der laufenden Exe, startet v0.4.5 (FileVersion 0.4.5.0) aus demselben Ordner, Aufräumen ohne Reste · Fotos des Menüs in vier Zuständen (aktuell, Angebot, Laden 37 %, Fehler). **Offen:** wirkt erst ab dem nächsten Release (v0.4.6) — Installationen bis v0.4.5 haben noch das alte Update und entpacken v0.4.6 ein letztes Mal verschachtelt (als DesktopGL); von dort aus läuft jedes weitere Update richtig. Wer die alte Verknüpfung behält, lädt v0.4.6 einmal von Hand. (Stand 2026-10-23: v0.4.6 bis v0.4.8 sind ausgeliefert, aktueller Stand 0.4.9 — der Hinweis betrifft nur noch Installationen ≤ v0.4.5.) In `release/publish/v0.4.4/win-x64-windowsdx/` liegt noch `AoE_Evolutions_v0.4.5/` vom alten Update — kann weg.

Davor: **Reiter-Geschwindigkeit: alle Reiter ~2,25× schneller — das 3,1-fache der Fußsoldaten** (2026-10-20) — Wünsche: „die reiter müssen sich etwa 50% schneller bewegen“, „oder etwa doppelt so schnell wie soldaten“, danach „ok er muss noch etwa schneller werden. nochmal etwa 50%“ (weitere Runde +50 % über alle Reiter).

`UnitTypes.cs`: Späher (Scout) 1,2 → 2,7, Ritter 1,0 → 2,25, Kamelreiter 1,0 → 2,25 (Belegungseinheiten/Sekunde; Fußsoldaten liegen bei 0,7–0,8 — die Reiter sind damit gut 3× so schnell wie Miliz/Speer). Test `Scout_HasBetterVision` entsprechend angepasst (1,2f → 2,7f).
Abnahme: `dotnet build AgeOfEvolutions.slnx` gesperrt durch das laufende Spielfenster (AoE.Core.dll wird von AgeOfEvolutions (31860) blockiert, MSB3027) → isolierter Build von `AgeOfEvolutions.Core`: **0 Fehler, 0 Warnungen** · `dotnet test` **412/412** · `tools/ai-pruefung` alle Prüfungen ok (beide KI-Instanzen, Angriff zeigt Wirkung) · `tools/spielablauf bewegen soldaten angreifen` auf 3 Karten grün. **Offen:** voller Solution-Build (Kopie in die DesktopGL/WindowsDX-Bins) erst, wenn das offene Spielfenster des Users geschlossen ist; neue Werte greifen beim nächsten Spielstart.

Davor: **Beerenbüsche: am Waldrand statt um die Waldmitte — die Karte trägt jetzt ~127 statt ~13 Büsche** (2026-10-19) — Wunsch: „Wie ist die verteilung der beerenbüsche. Hier scheint es etwas wenige zu geben“.

Ursache: `PlaceBerryBushes` streute je Wald 9–16 Büsche in der ±2-Kiste um die KlumpenMITTE. Der Wald trägt aber Radius 3–5 (Soft-Kreis von `InSoftCircle`), also lag fast jede Kachel der Kiste im eigenen Wald und wurde als „keine Wiese“ verworfen — Wälder mit Radius 5 trafen garantiert null Büsche, auf der Karte blieben im Schnitt 13,4 von den ~130 gesetzten. Zusätzlich überschrieben gesetzte Büsche still Schaf-/Reh-/Wildschwein-/Kaninchen-Kacheln (Food-Wechsel ohne Prüfung).
Neu: `AddResourcePatches` trägt mit jedem Wald seinen Radius weiter (`List<(int x, int y, int radius)>`); `PlaceBerryBushes` stellt die Büsche in einem Band AM WALDRAND (r+1 bis r+2, sicher außerhalb des Soft-Kreis — dort liegen auch die 70-%-Lichtungen) um jeden Wald, bis 12 Winkelversuche je Busch. Eine Kachel mit Gebäude oder bereits stehendem Wild (`Food != FoodSource.None`) wird nicht überschrieben. `kartenpruefung`: neue Gruppe `beeren` (min. 15 Büsche je Karte, sonst Exit 1).
Abnahme: `dotnet build AgeOfEvolutions.slnx` (0 Fehler, 0 Warnungen) · `dotnet test` **412/412** · `tools/kartenpruefung rohstoffe start wild beeren` grün — Beeren 127,1 je Karte (vorher 13,4), Rehe 71 % der Schafe (bleibt im 60–100-%-Band) · `tools/ai-pruefung` alle 9 Prüfungen ok (beide KI-Instanzen aktiv) · `tools/spielablauf werkzeug arbeitsklang` auf 3 Karten grün — die bisher optionalen Beeren-Abzweige (Sickle-Werkzeug, „rascheln“-Klang) laufen jetzt auf, da jede Karte Beeren trägt. **Vorbestehend, nicht von diesem Fix:** die `groessen`-Gruppe scheitert auf der 32×32-Testkarte an Stein-/Gold-Dichte (182 %/236 % > 160-%-Obergrenze) — git-stash-Nachweis: auch OHNE diesen Fix rot (Gold 231 %). Die festen Startvorräte (Stein + Gold je Stadtzentrum) zählen auf der kleinen Karte zu stark mit; Obergrenze der Prüfung oder die Startvorräte je Fläche gehören angepasst (eigener Task).

Davor: **Update-System: Version im Menü, Angebot auf neue GitHub-Releases + Auto-Download, Installation, Neustart** (2026-10-18) — Wünsche: „update system im spiel eingebaut und auch im menü sichtbar … Kann man von dort automatisch neuere Version laden …“, „es soll wirklich schon automatisch runterladen und installieren. Vorher noch prüfen auf was für einem Computer die software läuft“ (bei Mac die Mac-Version), „auch: eventuell werden dlls und exe während der ausführung geblockt“ und „nehme an das game muss dann neu gestartet werden“.

`UpdateService` (neu, `AgeOfEvolutions.Core/Update/`) prüft gegen die öffentliche GitHub-Release-API (`api.github.com/repos/gyurasan/AoE-Game/releases/latest`, 5-s-Timeout, User-Agent; `CheckLatest()` wirft nie, läuft in einem Task) und vergleicht das `tag_name` mit der AssemblyVersion. **Versionsnummer:** `Directory.Build.props` trägt `<Version>0.4.3</Version>` als Single Source of Truth (ohne Angabe fällt MSBuild auf 1.0.0.0 → Menü „Version 1.0.0“ — fixiert; `release/publish_app.py` + `make_release_zips.py` lesen die props-Version selbst, Publish ohne `-p:Version` verifiziert → 0.4.3.0). **Automatik-Pipeline** (`BeginUpdate`, nach Klick, Task): 1) `PlatformZip` erkennt den Computer (OS + Architektur): Windows→`win-x64-desktopgl`, macOS M→`osx-arm64`, macOS Intel→`osx-x64`, Linux→`linux-x64`, unbekannt → Browser-Fallback auf die Release-Seite; 2) das passende Zip wird heruntergeladen (Fortschritt in MB unter der Menü-Zeile, atomar als `.part` → verschieben, 15-min-Timeout); 3) SHA256-Prüfsumme aus dem Release-Asset `SHA256SUMS`, fehlt das Asset → Prüfung wird übersprungen; 4) Entpacken in ein **neues** Verzeichnis `AoE_Evolutions_v<tag>/` NEBEN der laufenden Installation — Windows sperrt laufende Exe/DLL gegen Überschreiben/Löschen, daher nie in den laufenden Ordner; 5) neue Version wird gestartet (`StartApp`). Phasen Idle→Downloading→Verifying→Extracting→Launching→Done/Failed, Fehler zeigen die Ursache („klicken = erneut“). **Neustart:** die neue Version öffnet automatisch; die ALTE Instanz schließt sich nach „installiert und gestartet“ per Klick auf die Menü-Zeile (`ExitApp`-Hook, Default `Environment.Exit(0)`). Testbarkeit ohne Netz/Browser/Datei: `FetchJson`, `OpenUrl`, `DownloadFile`, `FetchText`, `StartApp`, `ExitApp` sind austauschbare statische Hooks (alle im `update`-Spielablauf ersetzt, im finally wiederhergestellt). **Falle (.NET 10):** `ZipArchiveEntry.Name` liefert nur den Dateinamen OHNE Ordner — der volle Eintragspfad steht in `FullName`; `ExtractZip` nutzt `FullName`, sonst flacht der Top-Ordner des Release-Zips (`win-x64-desktopgl/`) im Ziel ab (2026-10-18 vom Test gefangen, vorher entpackte die Pipeline flach in die Install-Root).

Abnahme: Build AgeOfEvolutions.Core + DesktopGL + WindowsDX 0 Fehler, 0 Warnungen · `dotnet test` **412/412** · `tools/spielablauf update menue` grün — Gruppe `update`: v9.9.9 → Angebot, Klick → Download (Synthese-Zip mit `rid/`-Top-Ordner) → SHA256 korrekt → Entpacken → neue Exe `AoE_Evolutions_v9.9.9/<rid>/` existiert und wird gestartet; **die laufende, gepinnte Installation (`laufende-AgeOfEvolutions.exe` mit offenem Handle) bleibt bytegleich unverändert und die neue Version liegt nebenher**; Klick nach Done → `ExitApp`-Aufruf; falsche SHA256/fehlende Plattform-Zip → sauberer Abbruch ohne Entpacken; fehlende `SHA256SUMS` → Prüfung übersprungen, Update läuft weiter; Browser-Fallback öffnet die Zip-URL; aktuell/älteres Release/offline/kaputte Antwort → kein Angebot, kein Crash; Zeilen-Geometrie in 3 Fenstergrößen; `menue`-Gruppe bleibt grün · Live-API: `releases/latest` antwortet mit `tag_name v0.4.3`.

**Auswahl-Filter: gemischte Auswahl filtert pro Einheitenart** (2026-10-18) — Wunsch: „Was noch ein Problem ist. Wähle ich verschiedene Leute aus, z. B. Soldaten, Dorfbewohner und Bogenschützen, kann ich keine Gruppe selectieren. Hier müssen unten, wo die Buttons sind, Buttons angezeigt werden pro Typ — ein Button für Dorfbewohner, einer für Bogenschützen und einer für Soldaten, damit man in der Gruppe z. B. nur die Soldaten auswählen kann. Die Buttons sollen in einer NEUEN Button-Gruppe angezeigt werden, wenn mehr als nur eine Art ausgewählt ist“.

Wenn die Auswahl zwei oder mehr Einheitenarten mischt, legt `LayoutButtons` (RTSGameplayScreen) unter den Befehlstasten eine eigene Reihe an: eine Taste pro Art (Label=Kürzel 1-9, 0; Name=GermanName — Dorfbewohner, Miliz, Bogenschütze, Späher haben ein Icon aus `NameIcons`, alles andere eine Text-Taste), Reihe auf `screenBounds.Height - 6 - size` (unterste Zeile, passt auch mit Builder-Zeilen). `CommandButton.Hotkey` trägt das sichtbare Kürzel; `HandleRtsInput` verwendet dieselbe `FilterKeys`-Reihenfolge (D1-D9, D0), nur bei einem neuen Tastendruck. Der Klick ruft `SelectOnlyType(typ)`: die aktuelle Auswahl wird auf genau diese Art gefiltert (IsSelected für alle synchron, übrige Einheiten bleiben auf der Karte, Einheiten außerhalb der Auswahl — auch derselben Art — bleiben unberührt). Auswahl mit genau einer Art zeigt die Reihe NICHT (Regel `selectedTypes.Count >= 2`). Der Layout-Cache kennt die Art-Menge als neuen Zustand (`_buttonsLayoutSelectionTypes`, Distinct der Auswahl) — Auswahlwechsel löst das Re-Layout im nächsten Draw aus; bestellte Reihenfolge der Tasten = Enum-Reihenfolge der Art. Neue spielablauf-Gruppe `typauswahl`.
Abnahme (Tastenkürzel am 2026-12-18 ergänzt): `dotnet build AgeOfEvolutions.slnx --no-restore` 0 Fehler/0 Warnungen · `dotnet test tests/AoE.Tests/AoE.Tests.csproj --no-restore --no-build` **978/978** · `tools/spielablauf typauswahl leiste zeitalter neubauten auswahl linksklick ziele soldaten bewegen autoantwort kampfbild niederschlag pfeile verteidigung formation` (15 Gruppen) auf 3 Karten grün; zuvor rot geprüft: Kürzel fehlten als Names und `D3` filterte nicht. Neu sichtbar 1-3 für Dorfbewohner/Miliz/Bogenschütze, `D3` und Klick filtert auf genau den Bogenschützen; Klick-IsSelected und fremde Einheit bleiben synchron. Ursprüngliche Abnahme: `dotnet test` **412/412** · `tools/spielablauf typauswahl`.

**Kampf: Nahkampf erreicht höchstens 1 Kachel, Reiter stärker als Infanterie** (2026-10-18) — Wunsch: „kampf simulation ist noch nicht optimal. Die soldaten müssen näher ran als die Bogenschützen. Teilsweise konnte aber der soldaten den bogenschützen verletzen obwohl er mehr als 1 Kachel entfernt war. Zudem sind die berittenen Soldaten nicht stark genug. Normalerweise sollten die [Reiter] stärker als die Soldaten zu Fuß sein“.

Ursache 1, Reichweite: `InAttackRange` (RTSGameplayScreen) maß die Nahkampfreichweite Chebyshev (max. x/y-Abweichung) — ein Kachel-Diagonale ist 1,41 Kacheln und zählte trotzdem als „in Reichweite“. Nahkämpfer griffen damit sichtbar über eine Kachel an. Ursache 2, Balance: Ritter 10 Angriff / 100 HP, Miliz +12 und Speer +15 gegen Kavallerie — der Ritter schlug kaum härter als die Fußsoldaten und verlor das Duell mit dem Speerkämpfer.
Neu 1: `InAttackRange` misst Euklidisch (pixelgenau) mit 0,25-px-Gleitkomma-Spielraum (der Standpunkt liegt höchstens stop + spacing vom Ziel — er muss immer in Reichweite bleiben, sonst pendelt die Einheit): Nahkampf erreicht höchstens genau 1 Kachel (0,5 Anhalt + 0,5 Abstand), der Bogen einen 4,5-Kachel-Ring — Kreise statt Kachel-Quadrate. Die Stellschrauben `MELEE_STOP_TILES`/`COMBAT_SPACING_TILES` (je 0,5) bleiben unberührt. Neu 2 (`UnitTypes.cs`): Ritter 120 HP / 12 Angriff (vorher 100/10), +5 gegen Bogenschützen bleibt; Speer +15 → +10, Miliz +12 → +6 gegen Kavallerie — der Konter bleibt ein LEICHTER Konter (Speer trifft weiter härter als Miliz), dreht das Duell aber nicht. Alte Speer-Rüstung +1 gegen Kavallerie entfernt: dead code, der Schadens-Berechner liest Rüstung nur pro Verteidiger-Klasse. Resultat der 1-gegen-1 (gleiches Schlagtempo): Ritter schlägt Miliz in 4 Schlägen (dafür 9), Speerkämpfer in 4 (dafür 8), Bogenschützen in 2 (dafür 15 Pfeile, während der Ritter anläuft), Kamelreiter in 5 (dafür 7).
Abnahme: `dotnet build AgeOfEvolutions.slnx` (0 Fehler, keine neuen Warnungen — die 15 vorbestehenden in EconomyAi/EconomyAiTests/SaveGame/GameLog) · `dotnet test` **412/412** (neu `CounterTriangleTests.Ritter_IstStaerkerAlsInfanterie`: weniger-mehr-Schläge-Regel statt fester Zahlen + Konter-Richtung bleibt wahr; `Spearman_HasCavalryBonus` 13, `Knight_HasArcherBonus` 17) · `tools/ai-pruefung` alle 9 Prüfungen ok (beide KI-Instanzen aktiv, Angriff zeigt Wirkung) · `tools/spielablauf angriff ziele soldaten verteidigung kampfbild blick schlag zielwechsel klangbrett kampfklang niederlage pfeile bewegen` auf 3 Karten grün.

**Auto-Antwort: nahe Soldaten greifen angreifende Feinde von selbst an** (2026-10-18) — Wunsch: „Und ich würde auch die logik etwas optimieren. Wenn die Gegner sichtbar sind und sie angreifen, sollten meine Soldaten in der Nähe automatisch angreifen, nicht nur die, die angegriffen werden“.

`AutoRespond` (RTSGameplayScreen, am Anfang von `UpdateUnits` je 0,5 s, gleicher Takt wie K6): sichtbarer Feind greift eine eigene Einheit ODER ein eigenes Gebäude an (State Attacking — NICHT während des Anmarschs) → der eigene untätige Soldat IN DER NÄHE (max. 6 Kacheln, `AUTO_RESPONSE_RADIUS_TILES`), ohne Einheit-/Gebäude-/Sammel-/Bau-Auftrag und keine Dorfbewohner (K6-Regel; Spieler-Befehl Vorrang, Ping-Pong-Schutz), greift den nächsten sichtbaren Angreifer über `AttackUnit` an. Beide Spieler symmetrisch. K6 (15-Kachel-TC-Ring) bleibt als zusätzlicher Pfad; K6-Verteidigung und Auto-Antwort nutzen denselben sauberen Angriffskanal.
Abnahme: `dotnet test` **412/412** · `tools/spielablauf autoantwort` (neu; naher Soldat 3 Kacheln: antwortet erst nach dem ersten Schlag des Feindes und trifft den Angreifer; Soldat 12 Kacheln fern: bleibt ohne Ziel; Szenario in der Kartenmitte, damit K6 nicht mischt) · `tools/spielablauf autoantwort verteidigung zielwechsel soldaten angriff blick schlag kampfklang niederlage pfeile bewegen` auf 3 Karten grün · `tools/ai-pruefung` alle 9 Prüfungen ok (Kämpfe aggressiver: jetzt fällt eine Kaserne statt des Schießstands — beabsichtigt) · isolierte Builds (AoE.Core, AgeOfEvolutions.Core → isoliertes Verzeichnis, spielablauf): 0 Fehler, keine neuen Warnungen. **Offen:** voller DesktopGL/WindowsDX-Build + Startprobe erst, wenn das laufende Spielfenster des Users (lockt bin/Debug: MSB3027) geschlossen ist.

Davor: **Animationen: Bauphasen, Einsturz, Pfeile (A1–A3)** (2026-10-17) — Wunsch: „ich würde noch gerne mehr Animationen im Game haben. Zum Beispiel wenn ein Gebäude zerstört wird soll das animiert werden. Wenn ein Geäude erstellt wird sollten ebenfalls 3-4 Darstellung sich im Bau befindliches Gebäude Dargestellt werden. Zudem soll man die Pfeile der Bogenschützen sehen. Sollte also auch animiert sein“.

Neue Teildatei `Screens/RTSGameplayScreen.Animationen.cs` (die Klasse ist dafür `partial`). **A1 Bauphasen:** `ConstructionStage` teilt den Fortschritt in vier Viertel. `DrawConstructionStages` zeigt zuerst den abgesteckten Platz mit Pflöcken, Schnur, Stämmen und Steinen. Danach wächst das Bild des fertigen Gebäudes (Zeitalter und Farbe des Besitzers) von unten im Gerüst mit Stangen, Brettern und Schrägstreben: Fundament 30 % in rohem Ton, Rohbau 65 %, fast fertig 100 % mit Seitengerüst. Ohne Gebäudebild bleibt der gezeichnete Bauplatz. **A2 Einsturz:** `DestroyBuilding` entfernt das Gebäude aus der Logik wie bisher sofort, `StartCollapse` merkt es sich für die Animation. In 1,4 s wackelt und versinkt der Bau, 3,2 s lang quillt Staub (`PuffTexture`). Danach liegen Mauerreste, Asche, Steine und verkohlte Balken, die nach 45 s in 8 s verblassen; sie stehen in der Tiefenschicht (Kind 7). **A3 Pfeile:** `MaybeLaunchArrow` lässt den Pfeil eines Fernkämpfers so los, dass er genau beim Treffer landet (Flugzeit aus der Strecke, 0,15–0,6 s). Treffer, Schaden und Bogengeräusch bleiben, wo sie waren. Die Flugbahn ist eine Wurfparabel (`ArrowAt`, Scheitel 22 % der Strecke). Gezeichnet werden Schaft, Metallspitze, rote Federn und ein Schatten am Boden; Ziel ist die Brust einer Figur oder die Mitte eines Gebäudes. `UpdateEffects` lässt Pfeile und Einstürze in `UpdateUnits` altern; im Nebel bleibt beides unsichtbar.
Abnahme: Build DesktopGL + WindowsDX · `dotnet test` **411/411** · neue Gruppen `tools/spielablauf bauphasen einsturz pfeile` (Phasengrenzen; Einsturz an der Stelle des Gebäudes, altert mit der Spielschleife, Trümmer 45 s; im Zweikampf landet jeder Pfeil im Bild des Treffers, Miliz ohne Pfeile, Pfeile auf ein Haus in dessen Mitte) auf 30 Karten grün · alle 50 Gruppen grün · Mutantenlauf 8/8 · Startprobe GL + DX · Foto der Fassung des Modells gegen das der Referenz: 0,95 % abweichende Pixel bei 0,99 % Rauschen zwischen zwei Referenzläufen. Prototyp und Fotos im Scratchpad (Foto-Patch mit `AOE_FOTO_ANIM`), Umsetzung vom lokalen Modell (A1 42 s; A2 im zweiten Lauf nach Rückmeldung zu `((h >> 3) % 3) switch` und je einem Schleifendurchlauf zu viel; A3 28 s). Offen: Sichtprüfung im Spiel, Geräusch der Sehne erst beim Treffer statt beim Abschuss.

**Fester Boden: Gras ändert sich nie, Pfade bleiben (G15)** (2026-10-17) — Wunsch: „gras und pfäde dürfen sich nicht mehr ändern wenn sie mal erstelt sind. Über gras kann nur noch der Pfad oder Strassen gelegt werden. Aber Gras in ein anderes Gras nicht“ (nach G14, wo das nur im Nebel galt).

Ursachen: `TallGrassAt` meldete auf jeder Kachel mit Tier 0. Wandernde Schafe, Rehe, Kaninchen und Wildschweine schoben so Löcher durchs hohe Gras, und jeder Tritt drückte das Gras um 10 % herunter. Das Lebendbild zeigte schon den ersten Tritt als niedergetretenes Gras, und `RegrowGrass` ließ jeden Pfad in 15 Minuten wieder zuwachsen. Gefällter Wald verlor den Waldboden (Kleegras, Schatten), und wo Wald, Stein oder Gold abgebaut war, wuchs plötzlich hohes Gras.
Neu: `Tile.GroundType` hält den Boden der Kartenerzeugung fest (`TileMap.RememberGround`, im Spielstand als `TileSave.GroundType`; ältere Spielstände nehmen den Typ). `Tile.IsPath` gilt ab `ROAD_WEAR_MIN` (sechs Tritte). Ein Pfad wächst nie wieder zu; Tritte darunter sieht man nicht, und sie vergehen wie bisher (`RegrowGrass`), damit nur oft begangene Strecken Pfade werden. `TallGrassAt` hängt nur noch an Karte und `GroundType` und ist 0 nur unter Pfad, Weg, Gebäude, Feld und Beerenbusch. Das Lebendbild zeigt rot einen Pfad immer gleich (1, unter einem Weg 0,35) und grün den Waldboden auch nach dem Fällen.
Abnahme: Build DesktopGL + WindowsDX · `dotnet test` **411/411** (neu `FesterBodenTests`, 9 Tests) · neue Gruppe `tools/spielablauf festerboden`: zwei Minuten Spielzeit mit wandernden Tieren, kein Gras ändert sich; fünf Tritte unsichtbar, der sechste ein Pfad, der bleibt; Schaf, Fällen und Abbau ändern nichts; Weg und Beerenbusch verdecken das Gras. Auf 30 Karten grün, dazu `pfad` (angepasst: Pfade bleiben) und `nebelboden strassen gebaeudewege bauen` · Mutantenlauf 12/12 gefunden · Startprobe GL. Umsetzung vom lokalen Modell (Agent G15a 39 s, G15b 137 s), beide im ersten Lauf angenommen, gleich der Referenz. Offen: Sichtprüfung im Spiel.

**Wege von allen Gebäuden zum Dorfzentrum (C16c)** (2026-10-17) — Wunsch: „Weiter wäre gut die Logik anzupassen wie die Strassen erstellt werden. Hier wäre Strassen von allen Geäuden zum Dorfzentrum gut“.

Bisher suchte `TileMap.ConnectBuilding` per Breitensuche den nächsten beliebigen Weg, höchstens 30 Kacheln weit. Ein Gebäude dockte so auch an ein loses Stück Trampelpfad an, das nirgends hinführte. Weiter draußen bekam es gar keinen Weg, und das Stadtzentrum legte sich selbst einen Weg zum nächsten Pfad. In einer Simulation auf generierten Karten blieben 2 von 13 Gebäuden ohne Verbindung zum Stadtzentrum. Neu: Der Weg führt immer bis an den Ring eines eigenen Stadtzentrums (des nächsten, falls es mehrere gibt), ohne Höchstlänge (`ROAD_CONNECT_MAX_TILES` entfällt). Gewählt wird der nach Kosten kürzeste Weg (Dijkstra): Eine vorhandene Wegkachel kostet 1, eine neue `ROAD_NEW_TILE_COST` = 3. So werden vorhandene Wege und Trampelpfade mitbenutzt, wo der Umweg kurz ist, und die Wege bündeln sich zu Straßen. Unter gleich teuren Wegen gewinnt der, dessen Kacheln dem Stadtzentrum am nächsten liegen. Neue Wege laufen deshalb als Treppe (im Wege-Shader schräg) auf das Zentrum zu statt im rechten Winkel. Ein Stadtzentrum bekommt selbst keinen Weg. Der Bildschirm ruft `ConnectToRoads`/`ConnectAllToRoads` unverändert auf, nur die Kommentare sind angepasst.
Abnahme: Build DesktopGL + WindowsDX · `dotnet test` **402/402** (`FeldwegeTests`: 17 statt 12 Tests zu Gebäudewegen, u. a. schräger Verlauf, loser Weg ist kein Ende, langer Umweg wird nicht genommen, weit draußen, nächstes von zwei Zentren) · Mutantenlauf 10/10 gefunden · `tools/spielablauf gebaeudewege` (neu: genau der kürzeste Weg nach dem Aufstieg, Haus weit draußen) auf 30 Karten grün, dazu `strassen bauen neubauten speichern` · 60 Anschlüsse auf der 128er-Karte ≈ 0,1 s. Umsetzung vom lokalen Modell (Agent W4, 326 s). Der erste Lauf scheiterte am Build (`OrderBy(Near)` mit einem Tupel, CS0411); die zwei Aufrufe habe ich von Hand korrigiert, weil ComfyUI die Grafikkarte brauchte. Danach legt die Fassung des Modells dieselben Wege wie die Referenz. Offen: Sichtprüfung im Spiel.

**Fehler-Log (Logger)** (2026-10-17) — Wunsch: „einen logger einbauen, damit Fehler in eine Datei geschrieben werden“, Log im Ordner `logs`, dieser in `.gitignore`.

Neu `AgeOfEvolutions.Core/Diagnostics/GameLog.cs`: `GameLog.Info/Warn/Error` (+ `Error(Exception, Kontext)` mit Stacktrace), thread-sicher, schreibt je Kalendertag in `logs/spiel-jjjj-mm-tt.log` neben der Exe; das Loggen selbst kann nie crashen (Schreibfehler werden geschluckt), Fehler zusätzlich auf `Console.Error`. Fangnetze in `AgeOfEvolutionsGame` (Konstruktor): `AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException` (mit `SetObserved`), `Exiting` → „Spiel beendet“, dazu Start- und Endzeile. Beide Programme (DesktopGL, WindowsDX): `game.Run()` in try/catch → `GameLog.Error` + ExitCode 1. Angezapft: `LoadOptional` (fehlendes Bild → Warn mit Asset-Namen, statt unsichtbar zu verschwinden), `--laden`-Fehler, AI-API-Start. `.gitignore` trägt jetzt `logs/`.
Abnahme: `dotnet build` (0 Fehler, keine neuen Warnungen) · `dotnet test` **397/397** (neu `GameLogTests`, 3 Tests) · `tools/spielablauf bewegen` auf 3 Karten grün · E2E: Testinstanz mit `--laden <fehlender Spielstand>` → `ERROR`-Zeile mit Stacktrace + `WARN: Asset fehlt`-Zeilen in `logs/spiel-…log` neben der Exe → Instanz beendet. **Beifang:** Das Log zeigt 70 fehlende Assets (Gebäude/Soldaten je Zeitalter: `Gebaeude/{dunkel,feudal,ritter,imperial}/*`, `Einheiten/dunkel/dorfbewohner_*`, `_schlag1`-Rahmen, `Gebaeude/{kaserne,markt,palisade,…}_blau|rot`) – nirgends auf Disk (noch nicht via uebernehmen.ps1 übernommen), dafür aber im Code gesucht — Kandidaten für die Bild-Produktion. Windows-Pitfall gelöst: offenes .NET-Handle blockierte hier paralleles .NET-Lesen (bash-Reader ging) – GameLog gibt daher pro Zeile öffnen-schreiben-schließen statt dauerhaft offenem StreamWriter.

**Wege sehen wie Wege aus (C16b)** (2026-10-16) — Feedback: „in der Feudalzeit sehen die "Feldstrassen" nicht wirklich wie strassen aus. Hier muss noch sehr nachbessert werden und auch die anderen epochen prüfen bitte“ und „es muss schon zum rest des games passen und nach "strasse" oder Pfad aussehen“.

Ursache: Der Bodenshader malte die Wegkacheln weich als Fläche, und jede einmal betretene Kachel wurde beim Aufstieg Weg - um das Dorf entstanden Pflaster-, Erd- und Schotterflecken statt Wege. Neu:
- Eigener Durchgang `Effects/Wege.fx` über dem Boden: Linien fester Breite zwischen den Kantenmitten benachbarter Wegkacheln (geradeaus durch, Kurven schräg abgeschnitten, Sackgassen bis zur Mitte, volle 2×2-Blöcke gefüllt) - Treppen aus Kacheln werden Diagonalen, Ecken Kurven, nach oben führt der Weg an die Tür. Ausgewertet werden je Bildpunkt nur die vier Kacheln um die nächste Ecke (passt in ps_3_0).
- Je Zeitalter ein Aussehen (`DrawRoads`): Feudalzeit Pflasterweg mit Randsteinen (Halbbreite 0,24), Ritterzeit ausgefranster Erdweg mit zwei Fahrspuren und Grasnarbe (0,27), Imperialzeit gewölbter Schotterweg (0,30); Farbtöne gedämpft, damit sie zur gemalten Wiese passen; daneben ein halbdurchsichtiger Saum.
- Wegkarte mit Nebel-Gedächtnis (`_roadMapData` in `UpdateGroundMemory`, `RoadDrawnAt`: Wiese/Sand ohne Gebäude, Feld und festen Rohstoff - ein Schaf unterbricht den Weg nicht); `RoadDrawData` füllt schräge Lücken auf, damit der Shader nur gerade Nachbarn braucht; unter Wegen zeigt der Bodenshader nur niedergetretenes Gras (rot ≤ 0,35).
- Weg erst ab sechs Tritten (`TileMap.ROAD_WEAR_MIN` 0,3): beim Aufstieg und für neue Tritte ab der Feudalzeit. Weil das Gras zwischen den Gängen nachwächst, braucht ein Pfad im Test rund acht Gänge.
- Die eigentliche Ursache des schwarzen GL-Bilds (W1d) gefunden: dasselbe Bild an zwei Texture Units, auch über Durchgänge hinweg (das Rauschbild nutzen Boden- und Wege-Shader). `ReleaseTextureUnits` gibt nach jedem eigenen Shader-Durchgang alle Units frei.
Abnahme: `dotnet build` GL und DX (0 Fehler) · `dotnet test` **394/394** (Feldwege-Tests auf sechs Tritte umgestellt, neu `EinzelneSchritteMachenKeinenWeg`) · `tools/spielablauf`: 24 Gruppen auf je 3 Karten grün, neu `wegkarte`, `strassen` geht jetzt bis zur Schwelle, `nebelboden` prüft auch die Wegkarte · `checks/c16b_wege.py karte|daten|zeichnen|shader` · Startprobe GL/DX · Fotos aller vier Zeitalter in GL mit Nebel; das Ergebnis des Modells weicht vom Prototyp im Mittel um 0,005 Farbstufen ab. Umgesetzt vom lokalen Modell nach Verträgen aus einem am Foto abgestimmten Prototyp: W3a, W3b, W3c im ersten Lauf, W3d im zweiten (`n00`/`n10` als float statt float2, X3018).

**Boden im Nebel (G14)** (2026-10-16) — Feedback: „Sichtbares gelende verändert den gras typ obwohl man niemanden dort sieht. Das sollte nicht sein. Auch wenn tiere durchlaufen die man nicht sieht sollte sich das Gras nicht ändern.“

Ursache: `RefreshGroundLive` übertrug alle 0,25 s jede Kachel ins Lebendbild des Bodenshaders, auch im Nebel - Trampelpfade und Wege unsichtbarer Gegner erschienen. Und `TallGrassAt` meldet auf Kacheln mit Tier 0: Die Büschel des hohen Grases wichen jedem unsichtbaren Schaf und Reh aus, ein wanderndes Loch im Gras.
Jetzt merkt sich der Boden, was Spieler 0 zuletzt gesehen hat: `UpdateGroundMemory(all)` zieht nur sichtbare Kacheln nach (Spielbeginn und Laden: alle), `RefreshGroundLive(all)` lädt hoch, die Büschel lesen `SeenTallGrassAt`. Sieht wieder jemand hin, gilt nach spätestens 0,25 s der Ist-Zustand.
Abnahme: Gruppe `nebelboden` in `tools/spielablauf` (3 Karten: Pfad, Tier und Weg im Nebel unsichtbar, Pfad in Sicht sofort, beim Hinsehen nachgezogen, Komplettabgleich nimmt den Nebel mit) · `checks/g14_nebelboden.py` · Startprobe GL und DX. Umgesetzt vom lokalen Modell (145 s). Der Lauf wurde erst abgelehnt, aber nicht wegen G14: `gebaeudewege` hatte auf einer Zufallskarte einen Bauplatz ohne möglichen Weg gewählt. Die Prüfung nimmt jetzt nur anschließbare Plätze (36 Karten in Folge grün), danach lief die Fassung des Modells durch die ganze verify-Liste.

**Wege von Gebäuden und Wegbilder je Zeitalter (C16)** (2026-10-16) — Feedback: „Hier geht es um in der Dunkelzeit wären es wohl Trampelpfad danach Pflasterstraße (Mehrschichtig: Stein, Zement), danach Mittelalter (Erde, Schlamm, Kies) am ende Verdichteter Schotter … Zudem sollten dann auch automatisch von den erstellten Häusern pfade und Strassen erstellt werden (allerdings noch nicht in der ersten epoche).“ und „benutze bitte auch die lokale AI dafür“.

Wegbilder (Qwen-Image, Gruppe `wege` in `tools/bilder/bilder.json`): Feudalzeit Pflasterstraße aus kleinen Steinen in hellem Zement (Seed 5801, auf 664 px verkleinert, Naht per Image Quilting), Ritterzeit Erde mit Schlamm und Kies (5781), Imperialzeit verdichteter Schotter (5761); in der Dunklen Zeit bleibt der Trampelpfad. Die Reihenfolge ist die des Nutzers (historisch Römerstraße → Erdweg des Mittelalters → Makadam), auch wenn der Weg der Ritterzeit schlichter aussieht als das Pflaster davor - ein Tausch wäre nur die Zuordnung der drei `ziel`-Einträge. Gezeichnet im Bodenshader statt als Kachelquadrate: Wegkacheln stehen im Lebendbild rot = 1, `RoadSurface`/`SoilCover` legen das Bild der erreichten Stufe (`RoadTexture`, `RoadOn`, `RoadScale`, `ROAD_TEXELS` 4) mit schärferem Rand als einen Trampelpfad hin, helle Bilder gedämpft.
Wege von Gebäuden: `TileMap.CanCarryRoad`/`ConnectBuilding` - Breitensuche von der Vorderseite (Reihe unter dem Gebäude, sonst der Ring) zum nächsten Weg oder an ein eigenes Stadtzentrum, höchstens 30 Kacheln, um Wasser, Wald, Rohstoffe, Felder und Gebäude herum. Der Bildschirm schließt ab der Feudalzeit des Besitzers jedes fertige Gebäude an (`ConnectToRoads`, Mauern nicht) und beim Aufstieg alle vorhandenen, die dem Stadtzentrum nächsten zuerst (`ConnectAllToRoads`). Nebenbei behoben (Lücke aus C12): nach dem Laden stand `CurrentRoadLevel` auf 0, neue Tritte wurden keine Wege - `SaveGameMapper.Restore` setzt es jetzt aus den Zeitaltern.
Werkzeug: `tools/bilder/naht.py` und `"kachelbar": "naht"` in `uebernehmen.ps1` - Fugenmuster nahtlos ohne die Geistersteine des Überblendens.
Abnahme: `dotnet build` GL und DX (0 Fehler) · `dotnet test` **393/393** (13 neue `FeldwegeTests`) · `tools/spielablauf`: 22 Gruppen auf je 3 Karten grün, darunter neu `gebaeudewege` (Dunkle Zeit kein Weg, Aufstieg verbindet, neues Haus bekommt seinen Weg, Mauer nicht, Gegner erst nach dem eigenen Aufstieg) · `checks/c16_wegbild.py shader|screen|bilder` · Startprobe GL/DX · Fotos aller vier Zeitalter (Scratchpad-Kopie mit Foto-Schaltern, nicht im Arbeitsbaum). Umgesetzt vom lokalen Modell nach Verträgen: W2a, W2a2 (die Rückverfolgung brach an der Kartenecke (0, 0) ab - Test `WegDurchDieKartenecke` nachgelegt), W2b, W1a, W1b, W1c, alle im ersten Lauf angenommen (18-128 s).
Nachtrag W1d (Nutzer: „die GL Variante zeigt kein Bild mehr an wenn das spiel gestartet wird ist die ganze spielfläche schwarz. DX scheint noch zu gehen“): `DrawGroundShaded` gab in der Dunklen Zeit das Sandbild als `RoadTexture` - unter OpenGL hing damit dieselbe Textur an zwei Samplern des Bodenshaders, und der Nebel-Durchgang danach deckte die ganze Spielfläche schwarz. Jetzt immer ein echtes Wegbild (`RoadTextureFor(Math.Max(1, …))`), sichtbar macht es allein `RoadOn`. Durchgerutscht, weil die Startprobe nur die Laufzeit prüft und alle Fotos mit abgeschaltetem Nebel entstanden; eingegrenzt per GL-Fotos (Nebel aus: Bild da; Shader aus HEAD: Bild da; Sandbild durch Wegbild ersetzt: Bild da). `c16_wegbild.py screen` verbietet das Sandbild als Ersatz.

Davor: **Reparatur: beschädigte Gebäude wiederherstellen (C15)** (2026-10-16) — Feedback: „Angegriffene Gebäude sollten repariert werden können. Wenn sie zBs zu 50% angeschlagen sind müssen auch nur 50% der Rohstoffe verwendet werden um sie wieder herzustellen.“

Regel: Kosten und Dauer fallen anteilig zum fehlenden Schadensvolumen (Baupreis × fehlender Anteil, je Rohstoff mindestens 1; unverletzt = 0 Kosten). Dorfbewohner reparieren wie sie bauen: anklicken (eigenes beschädigtes Gebäude mit ausgewählten Dorfbewohnern) schickt sie an den Rand; der Auftrag kostet VOR dem Start einmalig, dazukommende Arbeiter nichts Mehr. Ohne Arbeiter steht er still. Geschwindigkeit wie am Bau: (n+2)/3. Fertig ist bei voller Standfestigkeit, Arbeiter gehen zur nächsten Baustelle oder werden untätig. Sicht & Meldung: Lebensbalken zeigt den Zustand, die Leiste „Reparatur p %“, Meldungen für Auftrag/Kosten/Fehlbeträge.

Umsetzung: `AoE.Core.Economy.Repair` (Auftrag: Sekunden, fehlende LP, Fortschritt; `ToState`/`FromState`), `BuildingRules.MissingFraction/RepairCostOf/RepairSecondsOf`, `Building.Repair` (TileMap-Data), `BuildingSave.Repair` + `SaveGameMapper` beide Wege. Screen: `RepairBuildingFor` (Order + Kosten + Zusenden), `UpdateRepair` (Tick, neben UpdateConstruction), `ReleaseRepairers`; Zustandsmaschine: Ankunfts- und Building-Zweig auch für `IsComplete`-Gebäude mit laufender Reparatur; HUD-Statuszeile.
Abnahme: `dotnet build AgeOfEvolutions.slnx` (0 Fehler, keine neuen Warnungen) · `dotnet test` **380/380** (11 neue `ReparaturTests`) · `tools/spielablauf -- reparatur` — 3 Zufallskarten grün: 50 % Schaden → 13 Holz (Hälfte von 25) und 12,5 s mit 1 Reparateur (halbe Bauzeit), 9,6 s mit 2 (AoE-II-Formel), unverletztes Gebäude weder repariert noch bezahlt.

**Straßen neu gedacht: Wege wachsen mit der Zeit (C12)** (2026-10-16) — erst war die „Straße“ kachelweise gebaut (Taste D, 10 Holz, A*-Kosten-Bevorzugung); der Nutzer hat das verworfen: „ok, das war nicht die idee mit den Strassen. Die Trampelpfade zu Gebäuden aus der Dunklen Zeit werden automatisch zu Feldwegen wenn man in die nächste Zeit wechselt. Mit jedem Aufstieg in eine neue Zeit werden dann die Wege besser und besser. Laufen die leute auf diesen wegen sind sie auch 20% scheller als auf der Wiese.“

Alles Manuelle ist rückbaukig entfernt (`BuildingType.Road`, Taste D, `Unit.RoadCell`, `TileMap.StartRoad/TickRoad/ActiveRoads/IsActiveRoad`, `MovementCost` in `Pathfinding`/`VisibilitySystem`, Straßen-Zweige im Screen und in `neubauten`). Neu: `Tile.RoadLevel` 0–3 ersetzt `IsRoad`/`RoadProgress` (auch im Spielstand: `TileSave.RoadLevel`, Mapper beide Wege). `TileMap.LevelOfAge` mappt Dunkel 0, Feudal 1, Ritter 2, Imperial 3; `TileMap.UpgradeRoads(level)` hebt alle vorhandenen Tritte (`Wear > 0`) und bisherigen Stufen an, es fällt nichts ab; `Trample` gibt neue Tritte ab der Feudalzeit direkt auf der erreichten Stufe, dunkle Zeit bleibt Stufe 0. Der Bildschirm ruft `UpgradeRoads` in `UpdateAges` bei jedem Aufstieg auf (beide Spieler). Laufbonus: `StepAlongPath` gibt 20 % auf, wenn die Kachel unter den Füßen `RoadLevel >= 1` — gemessen, nicht nur behauptet. Sicht: drei prozedurale 32×32-Wege (`Feldweg` mit Kiesel, `befestigt` mit festem Rand, `gepflastert` als Koppelpflaster auf Mörtel), optional `Boden/wege_feld`, `Boden/wege_befestigt`, `Boden/wege_pflaster`; Bodendurchlauf wählt nach `RoadLevel`, hohes Gras wächst auf Wegen nicht mehr.
Abnahme: `dotnet build AgeOfEvolutions.slnx` (0 Fehler; Warnungen nur die vorbestehenden in EconomyAi-/Test-Dateien) · `dotnet test` **369/369** (6 neue `FeldwegeTests`, 5 alte `RoadsTests` entfernt) · `tools/spielablauf -- strassen` — 3 Zufallskarten grün: Dunkle Zeit 10,1/10,0 s gleich schnell, Feudalzeit-Pfad 8,4 s (~20 % schneller: 10,1/1,2), neue Tritte ab Feudal sofort Stufe 1, Stufen 1 → 2 → 3 · `neubauten` grün (D→Straße wieder raus, Stadtzentrum-Sprung bleibt).

Davor: **Forschungswirkungen beweisbar (F2)** (2026-10-16) — Feedback: „sicherstellen das zBs das erstellen des Webstuhles auch auswirkungen hat. Oder wenn man das schmieden weiterentwicklt muss sich das ja auch irgendwie merkabar auswirken“.
Audit der Wirkkette (8/8 Forschungen sind verdrahtet, keine Logik-Lücke): Webstuhl, Schmiedekunst, Befiederte Pfeile, Schuppenpanzer und Maurerkunst ändern `Stats.BaseAttack/HitPoints/Range/BaseArmor` — genau die Werte, die `DamageCalculator` (Kampf Einheit) und `BuildingCombat` (Kampf Gebäude) live lesen; `Unit.AttackPower/Armor/AttackRange` sind Live-Properties auf `Core.Stats`, nichts wird gecacht. Die fertige Forschung wirkt einmal auf alles Bestehende (`UpdateResearch`: `TechEffects.Apply` je Einheit/Gebäude desselben Besitzers, der Gegner ist nicht betroffen) und auf alles Neue über `ApplyAll` (Ausbildung, neue Baustelle, Spielstand laden). Doppelaxt und Goldbergbau laufen als `TechEffects.GatherFactor` (×1,2 / ×1,15) in `GatherJob.Update`, das Pferdekummet als `TechEffects.FarmFood` bei `PlantCrop`.
Zwei echte Abnahme-Lücken gefüllt (Gruppe `forschung` in `tools/spielablauf`):
- **Goldbergbau war nie gemessen** — jetzt wie die Doppelaxt: ein Goldgräber schürft 0,39·1,15 ≈ 0,448 Gold/s; ohne die Forschung wären es 0,390, außerhalb der Toleranz → messbar wirksam.
- **Wirkungen im Kampf mit echten Schadenswerten:** Miliz → fremde Miliz +1 Schaden nach Schmiedekunst, fremde Miliz → eigener Dorfbewohner −1 nach Webstuhl, Miliz → eigenes Haus −1 nach Maurerkunst; jeweils vor und nach der fertigen Forschung gemessen, genau ±1 erwartet (`DamageAgainst`, `BuildingCombat.DamagePerHit`).
Abnahme: `dotnet build AgeOfEvolutions.slnx` (0 Fehler, 0 Warnung(en) zu neuen Stellen) · `dotnet test` **363/363** · `tools/spielablauf -- forschung` — 3 Karten grün: „Webstuhl 25 s, gleichzeitig bis 50 s, Holz 0.468/s, **Gold 0.437/s**, Maurerkunst 50 s; Wirkung nur beim eigenen Spieler, Abbruch erstattet“ (Holz 0,39·1,2, Gold 0,39·1,15).

Davor: **Spielstand speichern und laden (SV1–SV4)** (2026-10-14) — Feedback: „danach würde ich noch gerne das speicher des spieles implementieren“ und „neben Resume und quit was in deutsch angezeigt werden sollte wenn man esc drückt, sollte da auch speichern zu auswahl stehen. Im Hauptmenü braucht es dann noch das Spiel laden“.
Bedienung: Esc-Menü jetzt deutsch — **Fortsetzen / Spiel speichern / Beenden** (Beenden-Abfrage ebenfalls deutsch, mit Hinweis auf ungespeicherten Fortschritt); Speichern zeigt 1,5 s „Spiel gespeichert“ (oder „Speichern fehlgeschlagen: …“), das Menü bleibt offen. Hauptmenü: **„Spiel laden“** ist frei, sobald `%APPDATA%\AgeOfEvolutions\spielstand.json` existiert (ein Platz, neben `settings.json`; ein neuer Stand ersetzt den alten), sonst grau; ein unlesbarer Stand sperrt den Eintrag und meldet es. Startschalter `--laden [pfad]` beginnt direkt mit einem Spielstand (wie `--rts`).
Inhalt (JSON, Aufzählungen als Namen, Standardwerte weggelassen — Standardkarte ~200 KB): jede Kachel (Gelände, Rohstoff, Tier samt Wandertakt, Trampelpfad, Feld samt Nachwachsen), beide Spieler (Rohstoffe, Zeitalter samt laufendem Aufstieg, Forschungen, Erkundung als Maske), Gebäude (Baustelle, Lebenspunkte, Ausbildungsschlange samt Fortschritt und Kosten, laufende Forschung), Einheiten (Lage, Weg, Tempo, Zustand, Lebenspunkte, Sammelauftrag samt Traglast und Bruchteil, Baustelle/Angriffsziel als Index), Spielzeit, Animationstakt, Kamera (Weltpunkt in der Mitte + Zoom relativ zum Fenster — stimmt auch bei anderer Fenstergröße), KI-Stufe. Forschungswirkungen (Webstuhl, Maurerkunst …) werden beim Laden neu angewendet, danach die gespeicherten Lebenspunkte gesetzt.
Bewusst nicht gespeichert: Auswahl, Laufanimation (`_unitMotion`), Angriffswarnung, KI-Gedächtnis (`EconomyAi` startet frisch und plant aus der Welt), alle übrigen Spiel-Optionen (Tempos, Abstände, Lautstärke — gelten aus den aktuellen Einstellungen; nur die KI-Stufe kommt aus dem Stand). Die Tierlisten werden aus den Kacheln neu aufgebaut: der Kartengenerator trägt manche Tiere doppelt ein, nach dem Laden zählt jedes genau einmal.
Aufbau: Kernklassen mit `ToState`/`FromState`/`Restore` (`GatherJob`, `TrainingQueue`, `ResearchSlot`, `TechProgress`, `AgeProgress`, `Construction`); `Data/SaveGame.cs` (Datenklassen), `Data/SaveGameMapper.cs` (Welt ↔ Stand), `Data/SaveGameStore.cs` (Datei, erst `.tmp`, dann ersetzen); `TileMap.CreateBlank/RebuildWildAnimals/ExploredMask/RestoreExplored`; `RTSGameplayScreen(SaveGame)` + `CaptureSave/RestoreWorld/RestoreCamera`. Umgesetzt vom lokalen Modell nach Verträgen (SV1, SV2a, SV2b, SV3, SV4); abgelehnt und nachgebessert: SV1 (`HashSet.AddRange`), SV2 (verlaufen → in 2a/2b geteilt), SV3 (`switch` auf die KI-Profile, die keine Konstanten sind; einmal Spiegel ohne `Program.cs`).
Abnahme: Build DesktopGL und WindowsDX (0 Fehler) · `dotnet test` **363/363** (+53: `SaveStateTests` je Kernklasse mit Negativfällen, `SaveGameTests` mit Ringschluss speichern → JSON → laden → speichern zeichengleich, 25 Läufe auf Zufallskarten grün) · `tools/spielablauf -- menue speichern bauen weiterbauen farm angriff soldaten forschung zeitalter` (neu `speichern`: mitten im Bau speichern, laden, beide Welten 100 s weiterlaufen lassen — Haus zur selben Zeit fertig, Holz und Lage aller Dorfbewohner gleich; Kamera auch im doppelt so großen Fenster; `menue`: „Spiel laden“ nur mit Spielstand) · `checks/sv_menue.py` · `checks/sv_laden.py gl|dx` (Spielstand im echten Spiel per `--laden`) · `start_rts.py gl|dx` · Fotos aus der Scratchpad-Kopie (Speichern über das Esc-Menü, Laden über das Hauptmenü, Spielstand in den Scratchpad umgelenkt): geladenes Spiel deckt sich mit dem Bild vor dem Speichern bis auf Gras- und Figurenanimation.
**Offen:** Maus und Tasten im echten Spiel (die Fotos lösen die Menüpunkte per Reflection aus); mehrere Spielstand-Plätze sind seit SV5/SV6 da (Plätze löschen noch nicht); bei einer künftigen Formatänderung `SaveGame.CURRENT_VERSION` erhöhen und alte Stände übersetzen statt ablehnen.

Davor: **Menüs scharf statt verschwommen** (2026-10-14) — Feedback: „wenn ich im spiel esc drücke ist der Text verschwomen und animiert“ (Bild in `errors/`).
Ursache: `MenuScreen` (Pause, Einstellungen, Über) und `MessageBoxScreen` zeichneten im 800×480-Raster mit der 14-pt-HUD-Schrift, die `GlobalTransformation` auf Fenstergröße streckte (beim Nutzer ×5,6); dazu pulsierte der gewählte Eintrag (`MenuEntry.Draw`, Sinus auf die Skalierung) und das Menü glitt seitlich herein.
Neu: beide zeichnen in echten Fensterpixeln im Stil des Hauptmenüs — Tafel mit Goldrand, Einträge als Platten, gewählter Eintrag gold umrandet, nur noch Einblenden (0,25 s), kein Pulsieren. Gemeinsame Helfer in `Screens/MenuStyle.cs`; `MenuEntry` ist nur noch Text + Enabled + Event. Maus wie im Hauptmenü (Zeigen wählt, Klick startet), Trefferflächen in Fensterpixeln statt über `CurrentCursorLocation` (800×480). Schrift: `ScreenManager.MenuFontFor(pixelHöhe)` wählt 40 pt (`Fonts/Menu`) oder die neue 80 pt (`Fonts/MenuLarge`), damit sie verkleinert statt gestreckt wird; das Hauptmenü nutzt das jetzt auch (sein Titel war auf 4K ebenfalls ×3 gestreckt). Einstellungen: „Sprache“ und „Partikeleffekt“ entfernt (Wunsch des Nutzers); die gespeicherte Sprache gilt beim Start weiter, die Partikelvorschau im Einstellungsbildschirm ist weg.
Abnahme: Build WindowsDX (0 Fehler, `MenuLarge.xnb` gebaut) · Fotos aus einer Scratchpad-Kopie mit Render-Target-Patch bei 4812×2707 (DPI-bewusst wie beim Nutzer) und 2406×1353: Pause, Beenden-Abfrage, Einstellungen (12 Zeilen passen), Hauptmenü — Schrift im 1:1-Ausschnitt scharf. **Offen:** Mausbedienung im echten Spiel (Fotos zeigen nur das Bild).

Davor: **Einstellungen: die 10 wichtigsten Spiel-Optionen** (2026-10-14) — Feedback: „ich würde gerne mehr option in der Einstellungen anbieten die wir auch aktuell als variable im code setzten können. So die 10 wichtigsten“.
Hauptmenü → Einstellungen hat jetzt 10 weitere Einträge; jeder blätter bei Klick durch feste Stufen, der Wert wandert in settings.json (SettingsManager, wie Karte/Sprache). Alle zehn waren bisher hartkodiert; der Default ist exakt der alte Wert, also ändert sich ohne Aktion nichts:
1. **Lautstärke** (0/25/50/75/100 %, Default 60) — war `SoundBoard.VOLUME = 0.6`; neu setzbar `MasterVolume`, `Play` multipliziert damit. Die Alarm-Sound beim Angriff bleibt laut (eigener Pfad) — so gewollt.
2. **KI-Schwierigkeit** (Leicht/Normal/Schwer/Extrem, Default Normal; seit 2026-11-07 Defense/Normal/This is Sparta, siehe Wiederaufnahme) — der Screen aktiviert jetzt `EconomyAi(profile)` statt immer Standard; Mapping Easy→`AiProfile.Easy`, Normal→`Standard`, Hard→`Hard`, Extreme→`Extreme`.
3. **Startkapital** (Arm = 100/100/50/100, Normal = bisher 200/200/100/200, Reich = 400/400/200/400) — neu `AoE.Core.Economy.StartingCapital` + `StartingCapitalRules.Values` + `ResourcePool(food,wood,gold,stone)`; der Player-Konstruktor nimmt die Stufe (Zivilisations-Bonus kommt obendrauf, z. B. Briten +50 Holz).
4. **Bevölkerungsgrenze** (100/200/400, Default 200) — `UpdatePopulationLimits` rechnet `Population.Capacity(..., limit)`.
5. **Einheiten-Tempo** (0.5/1/1.5/2×, Default 1×) — Multiplikator im Lauftakt `MovementSpeed × 40 × Pace`.
6. **Sammeln** (0.5/1/1.5/2×, Default 1×) — Multiplikator vor `GatherJob.Update` (Forschungs-Faktoren bleiben erhalten).
7. **Produktion** (1/1.5/2/4×, Default 1×) — Multiplikator für Bauen, Ausbildung, Forschung UND Aufstieg (alle vier `Update`s im Screen).
8. **Kampf-Abstand** (0.25/0.5/1/1.5 Kachel, Default 0.5) — war `MELEE_STOP_TILES` (Konstante bleibt als Default).
9. **Verbands-Abstand** (0.25/0.5/1 Kachel, Default 0.5) — war `COMBAT_SPACING_TILES` (Konstante bleibt als Default; deckt Verbands-Ausweich, `InAttackRange`, Lauf-Verteilung).
10. **Kamera-Pan** (400/800/1600 px/s, Default 800) — war `CAMERA_PAN_SPEED`.
Übernahme: `RTSGameplayScreen.LoadContent` (beim Welten-Aufbau) → `ApplyStoredGameSettings()` (null-safe: Harness ohne ScreenManager/Dienst bleibt bei den Defaults = exakt dem alten Verhalten) → `ApplyGameSettings(settings)` (internal, per Reflection prüfbar). Stufenlisten + Blätter-Regeln in neuem `AgeOfEvolutions.Core.Settings.GameplayOptions`. SettingsScreen: 10 neue `MenuEntry`-Zeilen (vor Vollbild/Sprache/Partikel); der PropertyChanged-Handler speichert und aktualisiert die Texte; die Erstantexte kommen in `LoadContent` (davor ist settingsManager noch null).
Abnahme: `dotnet build` (0 Fehler) · `dotnet test` **310/310** (+8 neue `GameSettingsTests`: Startkapital-Stufen, Briten-Bonus, Population-Limit, Stufen-Blätter, Defaults im Bereich, SoundBoard-Master) · `tools/ai-pruefung` → alle Prüfungen ok (9) · `tools/spielablauf -- bauen soldaten zeitalter forschung farm angriff verteidigung kampfbild zielen zielwechsel bewegen niederlage weiterbauen` → „Alle Abläufe stimmen" (3 Karten). Nebenbei: `AoE.Tests` referenziert jetzt `AgeOfEvolutions.Core` + `MonoGame.Framework.Native` direkt (ohne PrivateAssets — die Runtime-DLL kommt nur ins Test-Output, nicht in die Games).
**Offen: User-Blick** auf die zehn neuen Menüzeilen (visuell) und das Anhören der Lautstärke-Option — das Menü selbst ist headless unsichtbar.

Davor: **Geräusche aus echten Aufnahmen (S4)** (2026-10-13). Feedback: „die generierten sounds passen nicht zu den handlungen. Beispielsweise wenn ein dorfbewohner einen Baum fält sollten geräusche wie holz hacken mit einer Axt zu hören sein“. Die Zuordnung im Code stimmte (`WorkSoundFor`: Holz → `axt`); falsch klang die Synthese selbst — gedämpfte Sinus-Eigenschwingungen klingen nach Holzblock-Instrument, nicht nach Axt im Stamm.
`tools/klang/klang.py` neu: statt Synthese Einzelschläge aus 26 CC0-Aufnahmen von Freesound (alle per Detailseite als `publicdomain/zero` geprüft) — Axt: „Felling a tree with an axe“ (tomattka) und „Axe chopping wood“ (xkeril); Spitzhacke: „Gathering Stone Resources“ (qubodup, ausdrücklich für RTS-Arbeiter an Stein/Gold) und „Stone hit“; Hammer: Nagel in Brett (CapsLok, aidansamuel); Erde: Schaufel sticht in Erde; Busch: „Harvest Sounds“, „Bush Cut“; Schwert: drei Klingenschläge; Treffer: zwei „Thwack“ und „Basic Melee Hit“; Gebäude: „Axe Hits Wood Door“ (drei Schläge); Bogen: zwei Langbogen-Sehnen und „Bow Release“; Tod: drei Körperfälle; Einsturz: drei einstürzende Holzhäuser (3 s). Schnitt ab Einsatz −4 ms (Schlag sitzt am Dateianfang, also auf dem Aufschlag der Animation), Länge unter dem Schlagabstand (`ToolStyles.Rate`), Hochpass 40 Hz, letztes Drittel ausgeblendet, Lautheit wie die alten Dateien (lauteste 50 ms), Begrenzer bis 6 dB, Spitze −1 dBFS. Dateinamen und Anzahl gleich (11 × 3) — kein C#-Code geändert. Vorschau zum Anhören: `klang.py --vorschau` → `tools/klang/ausgabe/vorschau.wav` (47 s, Zeitplan auf der Konsole).
Abnahme: Build DesktopGL und WindowsDX (0 Fehler) · `checks/s_klang.py` (33 gebaut, beim echten Start alle geladen) · je Datei Länge, Pegel und Lage der Spitze gemessen, Spektrogramme gesichtet, ein Klick am Ende von `bogen_2` weggeschnitten. **Offen: anhören** — ausgewählt nach Beschreibung, Spektrogramm und Pegel; gehört hat die Schnitte noch niemand. Gefällt eine Variante nicht, in `SCHNITTE` eine andere Stelle oder Quelle eintragen und `klang.py` neu laufen lassen.

Davor: **Geräusche eingebaut (S1–S3)** (2026-10-11) — Feedback: „die sound effekte sind scheinbar generiert aber noch nicht eingebaut“. Es gab nur den Generator `tools/klang/klang.py`, keine Dateien im Content und keinen Aufruf im Spiel.
(1) **Dateien:** `klang.py` mit der Python von ComfyUI nach `Content/Sounds` laufen lassen — 11 Geräusche × 3 Varianten (`axt`, `spitzhacke`, `hammer`, `erde`, `rascheln`, `schwert`, `treffer`, `gebaeude`, `bogen`, `tod`, `einsturz`), alle 33 in `AgeOfEvolutions.mgcb` eingetragen.
(2) **`Audio/SoundBoard.cs` (neu, S1):** lädt defensiv (fehlende Datei oder kein Audiogerät = stumm), wählt die Variante zufällig, verstimmt um ±0,08 Oktaven, Lautstärke 0,6; Drossel je Geräusch 0,07 s — dreißig Holzfäller ergeben höchstens 14 Axtschläge je Sekunde statt Matsch.
(3) **Werkzeugschläge (S2):** `RTSGameplayScreen.EmitSound(name, worldPos)` spielt nur, was Spieler 0 sieht (Nebel = still); `SoundMix` macht es im Bild voll laut, über 8 Kacheln daneben ausklingend, Stereo-Lage bis 0,7 nach der Bildschirmseite. `UpdateWorkSounds` (in `Update` nach `UpdateUnitMotion`) lässt jedes Werkzeug genau beim Aufschlag der Animation klingen (`StrikeLanded`, derselbe Takt wie `DrawVillager`): Axt am Holz, Spitzhacke an Stein und Gold, Hacke auf dem Feld (`erde`), Sichel am Beerenbusch (`rascheln`), Hammer am Bau; Angel und Fleisch bleiben still (`WorkSoundFor`). `LoadContent` meldet auf der Konsole `[Klang] 33 von 33 Geräuschvarianten geladen`.
(4) **Kampf (S3):** `UnitHitSound` — Fernkämpfer `bogen` (beim Schützen), zwei bewaffnete Nahkämpfer `schwert`, sonst `treffer` (beim Getroffenen); Schlag an ein Gebäude `gebaeude` beim Angreifer; `tod` in `DestroyUnit`, `einsturz` in `DestroyBuilding` (Mitte der Grundfläche).
Abnahme: Build DesktopGL und WindowsDX (0 Fehler) · neue `spielablauf`-Gruppen `klangbrett arbeitsklang kampfklang` (3 Karten; je Treffer genau ein Geräusch am richtigen Ort, Axt- und Hammerschläge im Takt der Animation) · `angriff zielwechsel kampfbild verteidigung werkzeug bauen` ok · `checks/s_klang.py` (Dateien gebaut, beim echten Start alle 33 geladen) · Startprobe gl. Elf eingebaute Fehler (Drosselreihenfolge, Eckabstand, Takt ohne Versatz, Bogen am Ziel, kein tod …) fand die Abnahme alle. **Offen: anhören** — ob Lautstärke, Drossel und Mischung im Spiel angenehm sind, sieht keine Prüfung.

Davor: **Mehrfach-Lauf-Befehl verteilen sich um den Punkt** (2026-10-11) — Feedback: „selektiere ich mehrere leute und gebe einen Punkt an wohin sie gehen sollen, gehen alle an genau den Punkt und man sieht nur den vordersten … verteilen sie sich nicht ein wenig um den angegebenen Punkt herum" + Klarstellung: „nur wen einer selektiert ist soll er genau an den angegebenen Punkt gehen."
`RTSGameplayScreen.IssueCommand(int ownerId, List<Unit>, Vector2 gridPos)` (die Lauf-Abzweigung): `spread = Laufbefehl && Auswahl > 1`. Eine einzelne läuft weiterhin exakt auf `GridToWorld(gridPos)` (unverändelter Pfad). Bei mehreren: jeder bekommt über `MoveStandPoint(gridTarget, index, assigned)` einen eigenen Standplatz — Sonnenblumen-Spirale (goldener Winkel 137,5°, Radius `√index·spacing·1,4`, `spacing = COMBAT_SPACING_TILES·TileSize` ≈ 0,5 Kachel), dazu 2 Runden Mindest-Abstand zu den bereits vergebenen Standpunkten, dazu Begehbarkeits-Check (sonst Nachbar-Scan im 16er-Ring, Fallback = Klickpunkt → `FindPathKnown` liefert leer → `Idle` statt ewig `Moving`). `Unit.State = Idle` bei leerem Pfad (Klick ins Wasser/Ruin) statt Moving.
Abnahme: `dotnet build` Core (0 Fehler) · `dotnet test` (302/302) · `spielablauf bewegen` (3 Karten, inkl. neue Gruppe `verteilen`: v[0] 2 px, Min-Zweier 21 px) · `spielablauf gehen` (einzelner läuft weiterhin exakt auf den Punkt).

Davor: **Zielwechsel beim Soldaten** (2026-10-11) — Feedback: „in der näheren Umgebung stehen noch weitere gegener müssen diese auch automatisch angegriffen werden. Der Soldat darf dann nicht nach dem ersten einfach aufhören solange noch gegner da sind."
`RTSGameplayScreen.DestroyUnit(victim)`: statt dass alle auf `Idle` fallen, holt jeder Angreifer dessen Ziel gestorben ist `NearestLiveEnemy(unit, 6 Kacheln)` — nächsten lebenden Gegner (anderer OwnerId, nicht Dead). Gibt es einen: neues `UnitTarget`, `TargetPosition`, `Path = FindPath(→AttackStandPoint)`, `State = Moving`/`Attacking`. Gibt es keinen: wie bisher Idle. `NearestLiveEnemy` ist `internal`, damit spielablauf die Regel direkt prüfen kann (ohne sie über `DestroyUnit` zu ziehen).
Abnahme: `dotnet build` Core (0 Fehler) · `dotnet test` (302/302) · neue spielablauf-Gruppe `zielwechsel` (3 Karten, alle ok: „A nach 17 s besiegt, Soldat weicht auf B aus, B nach 16 s ebenfalls besiegt").

Davor: **Kampf-Abstand + Bogenschützen-Haltebereich + Verbunds-Abstand** (2026-10-11) — Feedback: „Die Schlachten sind unübersichtlich, weil alle an der gleichen Stelle stehen. Die Soldaten müssen Abstand halten und zum Angreifer blicken. Abstand nicht nur zu den eigenen Soldaten, sondern auch zu den Gegnern — etwa ein halber Soldat sollte zwischen die beiden passen. Auch müssen die Bogenschützen nicht in die Nähe des Gegners; sie haben ja die Bogen — ab einem Häuser Abstand können sie schon angreifen.
`RTSGameplayScreen`: `AttackStandPoint(unit, target)` — der Anhalts-Punkt auf der Linie Ziel→Einheit in Anhalt-Entfernung: Nahkampf **0,5 Kachel** (16 px — Nutzer 2026-10-11: „mach lieber 0.5 Kacheln", davor 1 Kachel → 0,75), Bogenschützen die volle Bogenvorlage (Range 4 Kacheln). Verbands-Ausweich: radial 2 Pässe gegen ALLE anderen Einheiten (eigene + Gegner) mit Mindest-Abstand 0,5 Kacheln (gleiche Größe wie der Nahkampf-Anhalt); die Abweichung wird auf einen Mindestabstand radial begrenzt, damit die Einheit in der (stop + spacing)-Reichweite bleibt und angreifen kann, statt zu pendeln. `InAttackRange`: pixel-genau (Chebyshev) mit `COMBAT_SPACING_TILES`-Aufschlag, keine Kachelrundung — hält auf dem Punkt, angreift in seiner Reichweite. `AttackUnit`: Endpunkt ist der Standpunkt statt dem Ziel; Fallback: wenn die Standpunktkachel nicht begehbar ist (Kartenrand/Steilkante), halbiert der Abstand bis die Kachel frei wird, sonst wäre `Path` leer und die Einheit würde aufgeben. `HandleAttack`: Neu-Pfad führt auch zum Standpunkt. `StepAlongPath`-Repuls: `AttackStandPoint` statt `uTarget.Position` — läuft nicht ins Leere, wenn das Ziel wegläuft.
Blick zum Angreifer: schon vorher da (K7 `UpdateUnitMotion` `UnitTarget`-Zweig). Nicht geändert.
Abnahme: `dotnet build` Core (0 Fehler, isoliert — dein Spielfenster PID 26588 lockt `Core.dll`, daher **Nächster Schritt: `dotnet build AgeOfEvolutions.slnx` nach Schließen des Spielfensters neu ziehen**) · `dotnet test` (302/302) · `spielablauf -- Angriff Soldaten Schlag Zielen Verteidigung Kampfbild Blick` → alle ok (3 Karten; Zielen Karte 1 war zuerst „1 Einheit ohne Ziel", nachdem der Standpunkt auf einer nicht-begehbaren Kachel lag — mit Fallback gelöst). **Achtung: `spielablauf`-Gruppennamen sind exakte Strings nach `ToLowerInvariant`** — kürzere Namen wie `ang`/`ziele` feuern die Gruppen `ang`/ziele` still NICHT ab („Alle Abläufe stimmen" ist dann ein False-Positive). `dotnet run --project tools/ai-pruefung` läuft.

Davor: **Angegriffener Soldat wehrt sich automatisch** (2026-10-11) — Feedback: „wenn ein Soldat angegriffen wird, muss er sich automatisch wehren."
`RTSGameplayScreen.HandleAttack` (die einzige Stelle, an der Einheit-gegen-Einheit-Schaden durchläuft): direkt nach dem eigenen `unit.Attack(target)` schlägt **der** Getroffene zurück, wenn (a) er zuschlagen kann (`AttackPower > 0` — Soldaten UND Dorfbewohner, wie in AoE) und (b) **kein eigenes Ziel** hat (`UnitTarget` und `AttackTarget` beide null, nicht tot). Dann bricht er aus Sammel- oder Baustellung aus und greift den Angreifer an (über die bestehende `AttackUnit`-Logik wie bei der K6-TZ-Defense). Hat er schon ein eigenes Ziel, bleibt das unverändert — kein Abbrechen beim laufenden Kampf. Der Hook deckt alle Angriffspfade ab: Klick-Auswahl, KI-Befehl, K6-TZ-Defense. Nicht ping-pong: wer selbst schon angreift, reagiert nicht auf Gegenschlag, solange er ein Ziel hat.
Abnahme: `dotnet build` Core (0 Fehler, isoliertes Output-Verzeichnis — dein Spiel-Fenster (PID 26588) lockt `Core.dll`, daher **Nächster Schritt: `dotnet build AgeOfEvolutions.slnx` nach Schließen des Spiel-Fensters erneut laufen lassen**) · `dotnet test` (302/302) · `dotnet run --project tools/spielablauf -- ang soldaten verteidigung kampfbild` → alle ok (3 Karten; Verteidigung zeigt: Angreifer nach 13.0 s besiegt, „der Gegner verteidigt ebenso") · `dotnet run --project tools/ai-pruefung` → alle 9 Prüfungen ok (beide KI aktiv, Haus t=1048 s zerstört).

Davor: **Fehlende Rohstoffe beim Bauen benennen statt „Hier kann nicht gebaut werden"** (2026-10-11) — Feedback: „Die Meldung 'hier kann nicht gebaut werden' macht keinen Sinn wenn einfach bestimmte Resourcen fehlen. Hier die Resourcen nennen die fehlen."
`RTSGameplayScreen.PlaceBuilding` (Mensch-Klick, Owner 0) trennt die Abweisungsfälle jetzt:
(1) **Platz nicht frei** (unbebaubare Kachel, eigenes Gebäude/Einheit im Weg, nicht erkundet) oder **Stadtzentrum** (darf nie gebaut werden — `PlaceBuildingFor` verbietet es, es gibt genau EINES): bleibt „Hier kann nicht gebaut werden".
(2) **Rohstoffe fehlen:** `BuildingRules.CostOf(type)` gegen `player1.Resources.HasEnough(cost)`; jede Ressource, die nicht reicht, wird genannt — Meldung z. B. `Fehlende Rohstoffe: 25 Holz` bzw. `Fehlende Rohstoffe: 100 Gold + 50 Stein` (Namen über die vorhandene `ResourceName`: Nahrung/Holz/Gold/Stein). Der Setzmodus bleibt an wie bisher.
(3) Platz + Rohstoffe ok: weiter an `PlaceBuildingFor` wie vorher. Die KI-Seite (Owner 1) meldet nichts — sie baut nur, was sich leisten kann.
Abnahme: `dotnet build` Core (0 Fehler, isoliertes Output-Verzeichnis) · `dotnet test` (302/302) · kompletter App-Build + spielablauf-Lauf wartet, bis das laufende Spielfenster (PID 26588) die Debug-BINs freigibt — **Nächster Schritt: `dotnet build AgeOfEvolutions.slnx` erneut laufen lassen**, `dotnet run --project tools/spielablauf -- bauen weiterbauen` für den Bauplatz-Lauf.

Davor: **Kartenformat pro Fenster + schwarzer Hintergrund hinter der Karte** (2026-10-11) — Feedback: „beim Karten Format muss noch beachtet werden, dass oben und Unten Menübalken sind… Diese müssen beim Berechnen des Kartenformats berücksichtigt werden. Zudem soll der Hintergrund, der grün ist hinter der Karte, schwarz sein." Finale Klarstellung des Nutzers: **das Kartenformat = Fensterbreite ÷ Fensterhöhe**; die Leisten fliegen NICHT in die Kartenform ein — berücksichtigt werden sie durch die Kameraspannung zwischen ihnen und den schwarzen Rand.
(1) **Kartenformat:** `RTSGameplayScreen.LoadContent` rechnet das Kartenformat aus `screenBounds.Width / screenBounds.Height` (Fenster, Leisten nicht abgezogen). `Kartengrößen` (spielablauf) nutzt dieselbe Formel. Die *Kamerazentrierung* (`ClampCamera`) hält die Karte trotzdem im freien Streifen ZWISCHEN den Leisten: ist sie höher, eingespannt (Kartenoberkante höchstens y=56, Kartenunterkante mindestens y=H−200); ist sie kürzer, vertikal in den Streifen zentriert.
(2) **Schwarzer Hintergrund:** `RTSGameplayScreen.Draw` — `graphicsDevice.Clear(Color.Black)` statt `Clear(new Color(22,79,45))`. Alles außerhalb der Kartenfläche (oben über/unter die obere Leiste, links/rechts neben ihr, die Lücken wenn die Karte kleiner als das Spielfeld ist) bleibt jetzt schwarz. Das Bodenshader-Kontrollbild (`DrawGroundShaded`) zeichnet exakt die Kartenfläche und die `px`/Texturen der HUD-Leisten überstreichen die Leisten — der schwarze Clear hinterlässt nur die Ränder.
Abnahme: `dotnet build` (0 Fehler) · `dotnet test` (302/302; vorherer Stand 278, +24 neue in EconomyAiTests) · `tools/ai-pruefung` → **alle 8 Prüfungen ok** (beide KI aktiv, erkunden, Angriff, Haus bei t≈958 s zerstört) · `tools/spielablauf -- karten zoom minimap linksklick auswahl` → alle ok (3 Karten) · `tools/kartenpruefung -- wild rohstoffe start groessen` meldet einen Gold-Dichte-Verstoß auf der 32×32-Karte, der VOR meiner Änderung existiert und nicht durch sie verursacht ist (das Tool erzeugt Karten direkt mit `TileMap(...)` und berührt weder LoadContent, ClampCamera noch Clear) — abhaken: `Standard: Gold 255% so dicht wie auf der Standardkarte`.

Davor: **Gegenwehr/K8-K9/AiBridge/Feature-Notes/Einzel-Features (K5, K6, K7, Entwicklung)** (2026-10-11) — 15 unstaged + 6 staged Dateien, dokumentiert unter `FEATURENOTES-2026-10-11.md` am Repo-Root. Kurz: (1) KI wehrt sich gegen Angreifer auch fern vom TC (K3), (2) Scout erkennt Gegner-Nebel-Kacheln (K8), (3) Angriffswelle nimmt das erste Gebäude in Sichtweise (K9), (4) Gegner anklicken / TC-Verteidigung / Schlagbild bei Einheiten (K5/K5b/K6/K7) (RTSGameplayScreen), (5) Gold in der Dunklen Zeit + Farm-Schwelle = Aufstieg+100 (EconomyAi), (6) `Directory.Build.props` + `Modelfile` (Build/Infra), (7) `tools/ai-pruefung/Entwicklung.cs` + `Gegenwehr.cs`, `tools/klang/klang.py`.
Abnahme: `dotnet build` (0 Fehler) · `dotnet test` (302/302) · `tools/ai-pruefung` → alle Prüfungen ok · `tools/spielablauf -- zielen verteidigung kampfbild` → ok.

Davor: **Unter-Angriff-Erkennung, automatisch zurückschlagen, Alarm** (2026-10-10) — Feedback: der gegnerische Dorfbewohner marschierte bis ins eigene Dorf, ohne dass die KI reagierte; dazu: Sound + oberer Balken kurz rot bei Angriff auf unsere Seite.
(1) **„Unter Angriff" als Welttatsache:** neue `IWorldState.LastDamageAt` + `WorldTime` (Sekunden) — der Screen merkt sich pro Spieler den letzten Treffer auf eigene Einheiten/Gebäude (`RegisterDamageTaken` an beiden Schlag-Stellen: `Unit.Attack` und `BuildingCombat.Hit`). `AiBridge.WorldTime` = `Screen.GameSeconds`, gleiche Skala. Die Siedlung ist "unter Angriff", wenn ein sichtbarer Feind in `ThreatRadius=8` (Chebyshev) am Dorfzentrum steht ODER frischer Schaden (< 6 s) + sichtbarer Feind.
(2) **Automatische Gegenwehr:** `EconomyAi.SettlementUnderThreat()` → `CounterAttack()`: alle ungebundenen Einheiten (Idle, kein Sammel-/Bau-Auftrag, `!HasAttack`, auch Scout — im Ernstfall zählt jeder) greifen sofort an: ohne Mindestgröße, ohne Cooldown. Neue `UnitSnapshot.HasAttack` (AttackTarget/UnitTarget setzen) verhindert doppeltes Befehlen, das den Schlag-Timer zurücksetzen würde.
(3) **Alarm (nur Seite 0):** `RaiseUnderAttack()` bei jedem Treffer auf Spieler-0-Einheiten/Gebäude: obere Leiste glüht ~2,5 s rot (Puls ~1 Hz, ausklingend), Sound `Sounds/Alarm` (neues WAV: 660→880 Hz, 0,32 s, ffmpeg erzeugt), Cooldown 3 s damit Dauerfeuer nicht piept. Defensive `LoadContent` — fehlt das Asset, bleibt nur das rote Blinken.
(4) **Zieh-Angriff:** `StepAlongPath` plant bei Angriffszielen jetzt per Takt neu auf die aktuelle Ziel-Kachel (Ziele laufen weg — Bogenschützen, Dorfbewohner), sonst läuft man den ersten Weg ins Leere (das "Attack auf (5,5)"-Symptom).
Abnahme: `dotnet build` (0 Fehler) · `dotnet test` (278/278, +3 neue: `VillagersCounterAttackWhenSettlementThreatened`, `NoCounterAttackWhenNoDamageTaken`, `NoCounterAttackWhenDamageIsOld`) · `tools/ai-pruefung` → **alle Prüfungen ok, Sieg t=420 s** (TC fiel). Sound + rotes Blinken nur im spielbaren Window (headless läuft ohne `LoadContent`) — per Augen checken.

Davor: **KI: Mühle/Holzfällerlager an der Ressource, Dorfbewohner verteidigen, Niederlage beim Dorf** (2026-10-10) — drei zusammenhängende KI-/Spiele-Ende-Änderungen, alle drei verifiziert.
(1) **Gebäude-Anchor:** `EconomyAi.cs` holt jetzt für Holzfällerlager→Wood, MiningCamp→Stone/Gold, Farm→Food eine `state.FindSource(res, tcCenterX, tcCenterY, AnchorSearchRadius=20)` und ruft `TryBuildNear(..., anchor)` mit der Quellemitten-Kachel als Ringzentrum; ein Footprint-Guard verhindert, dass ein 2×2-Lager die Quell-Kachel überdeckt. Fehlt die Quelle >20 Kacheln vom TC entfernt (oder existiert keine), baut die KI dort kein Lager mehr — der sinnlose TC-Bauboom ist weg.
(2) **Dorfbewohner-Verteidigung:** neue `Defense()`-Methode, in `Tick` nach `Raid()` aufgerufen; für jeden sichtbaren Feind greifen untätige (nicht sammelnde/bauende/scoutende) Dorfbewohner in `DefenseRadius=8` an, max. `DefenseMax=5` Einheiten/Tick. `IWorldActions.Attack` ist der Kanal; der Screen führt den Angriff wie bei `IssueCommand`.
(3) **Niederlage:** `RTSGameplayScreen.DefeatRule(units, buildings, ownerId)` — statische Kernregel, testbar ohne MonoGame: ein Spieler ist geschlagen, wenn er keinen LEBCNDEN Dorfbewohner UND kein Stadtzentrum (fertig oder im Bau) mehr hat. `CheckDefeat()` wird nach `UpdatePopulationLimits()` im Frame aufgerufen, Guard-Flag `_gameOverShown` stellt sicher, dass die End-Meldung und `ScreenManager.AddScreen(new GameOverScreen(...), null)` einmalig sind. Neuer Screen `AgeOfEvolutions/AgeOfEvolutions.Core/Screens/GameOverScreen.cs`: Titel + Detail, Enter/Klick → `LoadingScreen.Load(..., new MainMenuScreen())`. Headless-Tests ohne ScreenManager werden in `CheckDefeat` in try/catch abgefangen, die Regel selbst bleibt lauffähig.
Abnahme: `dotnet build` (0 Fehler) · `dotnet test` (274/274, +7 neue) · `tools/ai-pruefung` (6/6: beide KI aktiv, Militär, Erkundung, Angriff) · `tools/spielablauf -- niederlage` (3 Karten: Leute+TC ⇒ weiter, nur TC weg ⇒ noch weiter, beides weg ⇒ verloren + HUD-Meldung "P1 hat verloren — P2 gewonnen!").

Davor: **DX ↔ GL Größenangleichung (DPI) und +80 % Rohstoffsymbole**
(2026-10-10) — Der DirectX-Build war still DPI-aware (`GetDpiForWindow=192`
bei System-200 %): Windows hat das Fenster nicht mit-bildvergrößert und die
UI stand auf 1:1 physische Pixel — die GL-Version ist DPI-unaware
(`win_dpi=96`) und wird von Windows bei 200 % 2× bitmap-vergrößert.
Ursache: `System.Windows.Forms.Primitives.dll` (in
`Microsoft.WindowsDesktop.App/10.0.12/shared/`) ruft
`SetProcessDpiAwarenessContext` automatisch auf, weil der WindowsDX-csproj
`<UseWindowsForms>true</UseWindowsForms>` gesetzt hat. Fix: explizit
`<dpiAware>false</dpiAware>` in BEIDEN `app.manifest` (DesktopGL + WindowsDX)
unter `<application>/<windowsSettings>`; das Manifest hat Vorrang vor dem
auto-DPI-Kontext. Danach: beide `win_dpi=96`, pixelgleich.
`RESOURCE_ICON_SIZE` 26 → 47 px (+80 %), `HUD_TOP_HEIGHT` 34 → 56 px damit die
Icons Platz haben; obere Leiste (Füllfarbe, Kante, Rohstoffwerte rechts,
Bev./Zeitalter rechts, Hinweis/Ausbildung Mitte) zieht auf die neue Höhe,
alle Texte von `y=6` auf die Leistenmitte. `IsOverHud` und
Kamera-Randberechnungen nutzen `HUD_TOP_HEIGHT` weiter dynamisch.
**Release-Builds und `release/*.zip` (v0.3.3, 09.10.) sind veraltet** —
vor dem Icons-/Leisten-Feature und vor dem DPI-Fix. Vor Abgabe neu bauen
(siehe aoe-release-builds).
Abnahme: `dotnet build` + `dotnet test` (267), `tools/spielablauf --
leiste menue` (3 Karten), `GetDpiForWindow` für GL und DX = 96
(beide, gemessen mit ctypes/user32).

Davor: **KI: beide Seiten spielen, erkunden, militärisch, aggressiv** (2026-10-10) —
zwei KI-Instanzen (Owner 0 und 1) laufen gleichzeitig
(`BothSidesAi` an der Screen, `AiAgent` pro Owner). Jede KI führt einen
festen Erkundungs-Scout (Dorfbewohner, aus dem Bau-/Ernte-Pool
herausgenommen) zur gegenüberliegenden Kartecke, bis die gegnerische
Basis sichtbar ist; Kaserne + Schießstand werden ab 150/175 Holz gebaut;
Soldaten (Milizen/Bogenschützen) werden in der Kaserne/Schießstand
ausgebildet und greifen sichtbar feindliche **Einheiten oder Gebäude**
an. **Einheiten-Gegen-Einheiten-Kampf ist neu:** `Unit.Attack(defender)`
existierte schon, aber es gab kein Angriffszugriff, keine Zielzuweisung
und keinen Aufräumer. Neu: `EnemyUnitAt()`, `AttackUnit()`,
`DestroyUnit()` (Pop + Listen), `HandleAttack()` (Schlagtakt,
Reichweiten-Check, Nachlaufen). `IssueCommand` greift sichtbare
feindliche Einheiten auf der Zielkachel an. Tote Einheiten werden am
Ende von `UpdateUnits` entfernt (nicht während der Iteration).
Abnahme: `tools/ai-pruefung` (6 Prüfungen), `tools/spielablauf
-- soldaten linksklick` (3 Karten).

Davor: **Wiese in drei Höhen, Beerenbüsche, Rohstoffsymbole** (2026-10-10, G12, G13, R1) —
fünf Grassorten von kurzem Kleegras bis hüfthohem Gras plus ausgedörrte Erde, im hohen Gras
stehende Büschel, in denen Figuren bis zur Hüfte stecken; Beerenbüsche und die vier
Rohstoffsymbole oben als Bilder. Davor **Bäume, Gras und Leisten** (2026-10-09, T1b, G11, H1) — acht Baumarten mit
offener Krone, einzeln in der Tiefenschicht und etwas größer; feineres Gras; die Leisten im Stoff
des Zeitalters. Dazu die **Durchsicht der Tiefenschicht** (T1a). Davor **Schwertschlag und
Speerstoß** (C4n) — die Miliz holt beim Angriff
aus und schlägt über den Kopf zu, der Späher stößt mit gesenktem Speer; der Treffer im Bild fällt
genau auf den Abzug der Stärke. Davor **Natürliches Gehen** (C4l, C4m) — alle Figuren gehen in
acht Phasen je Doppelschritt, ohne dass die Füße rutschen. Davor **Forschungen** (2026-10-09, P2) — ein ausgewähltes Gebäude forscht: Webstuhl im
Stadtzentrum (W), Pferdekummet, Doppelaxt und Goldbergbau in den Lagern (Q), drei Forschungen in
der Schmiede (Q, W, E), Maurerkunst in der Universität (Q) —, **Soldaten** (P1; committet mit
`ad2ca62`) und **Gebäude auswählen und angreifen** (2026-10-06, B1, K1, K2). Handel fehlt noch.
G12, G13 und R1 sind uncommittet im Arbeitsbaum; Commit macht der Nutzer.

Alles baut und läuft: `dotnet build AgeOfEvolutions.slnx` (0 Fehler; Warnungen: NU1902/NU1903
zu SixLabors.ImageSharp, das MonoGame 3.8.6 mitbringt, dazu CS8766 und xUnit2029 in
`tests/AoE.Tests/AI/EconomyAiTests.cs`), `dotnet test tests/AoE.Tests` → **267/267 grün**.

Der Stand vom 2026-09-23 ist mit `4cb57d4` committet, alles bis zu den Gebäude-Sprites
mit `4f85314` (2026-10-03). Commits macht der Nutzer selbst.

Zuletzt fertiggestellt:

- **Wiese in drei Höhen, ausgedörrte Stellen, Beerenbüsche, Rohstoffsymbole (2026-10-10)** —
  Der Nutzer fand das Gras nach G11 zu eintönig, wie frisch gemäht: Gras sei zwischen kurz und
  hüfthoch (etwa ein Drittel eines Dorfbewohners), drei bis vier Arten wären gut, manche Stellen
  ausgedörrt kahl; dazu die Beerenbüsche in hoher Qualität und die Rohstoffsymbole oben als
  Bilder, doppelt so groß. Boden: sechs Flächen per Qwen-Image (1328 px, 50 Schritte, je zwei
  Seeds): ungemähte Wiese, kurzes Kleegras, hohes Gras, hohes trockenes Gras, Blumenwiese und
  rissige Erde (`Boden/gras_hoch`, `Boden/erde_trocken` neu); `Meadow` überblendet sie in einem
  schmalen Fenster nach Halmhöhe, das hohe Gras wächst, wo `TallGrassAt` es sagt (Flecken aus
  Wertrauschen, nur auf freier Wiese, auf Trampelpfaden niedergetreten; Alphakanal des
  Lebendbilds). Höhe: im hohen Gras stehen Büschel als eigene Einträge der Tiefenschicht (bis 16
  je Kachel, 8 Welteinheiten hoch, im Wind; `TuftSpot`, `DrawTuftAt`, `Gras/bueschel_*`), und eine
  Figur im hohen Gras bekommt drei Büschel vor die Füße (`DrawGrassAroundFeet`) - sie steckt bis
  zur Hüfte darin. Unter 10 Bildpunkten Büschelhöhe nur die Textur. Gemessen (Release, 3008 x 1692):
  60 Bilder je Sekunde, `DrawUnits` 4,3 ms bei Zoom 1,5 statt 0,6 ms ohne Büschel. Beerenbüsche:
  Beerenstrauch, Johannisbeere, Brombeere (`Nahrung/beerenbusch*`, `DrawBerryBush`), stehend in der
  Tiefenschicht statt der gezeichneten Kachel. Rohstoffsymbole: Keule mit Brot und Beeren, Holzstapel,
  Goldhaufen, Steinhaufen (`Icons/rohstoff_*`, `ResourceIcons`, 26 statt 12 px). Code vom lokalen
  Modell: R1 im ersten Lauf, G12 im zweiten (zwei Typen namens `Tile`; die Startprobe brach einmal
  ohne Fehler ab, die Fassung lief danach zweimal 10 s), G13 im dritten (falscher Listenname,
  überzähliges Argument); die Läufe in einer Spiegelkopie, weil das Spiel aus Rider die Exe
  sperrte. Abnahme `g12_wiese.py`, `g13_bueschel.py`, `r1_rohstoffe.py` *(G12, G13, R1)*
- **Bäume mit offener Krone, feineres Gras, Leisten je Zeitalter (2026-10-09)** — Wunsch des
  Nutzers: die Bäume in hoher Qualität neu, so offen wie die Tannen, damit sie nicht alles
  dahinter verdecken, und etwas größer; das Gras feiner und im Verhältnis zu den Bäumen kleiner;
  die untere Leiste im Stoff der Epoche. Acht Baumarten (zwei Eichen, Ahorn, Buche, Birke,
  Fichte, Tanne, Kiefer) per Qwen-Image in 1104 x 1472 mit 50 Schritten, je Art drei Seeds zur
  Wahl, freigestellt und 512 Pixel breit; weiße Lücken in der Krone macht `uebernehmen.ps1`
  (Option `loecher`) ohne hellen Saum durchsichtig. Im Spiel ist jeder Baum ein eigener Eintrag
  der Tiefenschicht mit seinem Stammfuß als Sohle (`TreeSpot`, `DrawTree`), zwei je Waldkachel
  statt drei, 58 bis 86 Welteinheiten hoch (`TreeAssets`; ein Dorfbewohner ist 24), Laub- und
  Nadelbäume in Hainen von etwa 6 x 5 Kacheln. Gras: die vier Sorten neu in 1328 Pixeln mit viel
  feineren Halmen, je Farbkanal großflächig ausgeglichen (Option `ausgleichen`, sonst zeigte das
  gekachelte Bild ein Raster), im Bodenshader mit eigenem Maßstab `GRASS_TEXELS` = 7 statt 4
  (`GrassScale`), Sand und Wasser unverändert; die Mittelwerte der Sorten liegen auf den alten,
  die Abstimmung aus G10 gilt weiter. Leisten: rohe Holzbohlen, Eichenbohlen, Quadermauer, grüner
  Marmor mit Goldkante (`Leiste/*`, `DrawPanel`, `PanelEdge`) oben, unten und hinter der Minimap;
  ein dunkles Feld hält den Hilfetext auf Stein und Marmor lesbar. Code vom lokalen Modell (je
  10 bis 31 s, T1b im zweiten Lauf); Abnahme `t1b_baeume.py`, `g11_gras.py`, `h1_leiste.py`
  *(T1b, G11, H1)*
- **Durchsicht der Tiefenschicht (2026-10-09)** — fünf Befunde am Umbau `6def1ec` behoben: die
  Lebensbalken der Gebäude lagen unter Bäumen und Gebäuden (jetzt in `DrawUnits` über allen
  Bildern); `List.Sort` ist nicht stabil, überlappende Bäume einer Zeile konnten von Bild zu Bild
  tauschen (Eintragsindex `Seq`); Tiere wurden nach der Zielkachel statt nach den Hufen sortiert
  (`AnimalFoot`, auch mitten im Schritt); `OwnUnitAt` nahm die letzte statt der vordersten Figur;
  `DrawUnits` lief je Bild über die ganze Karte (jetzt nur Kacheln nahe am Fenster). Außerdem
  hing `d21_doku.py` stundenlang (Regex mit exponentiellem Backtracking), und `c7r_boden.py` hatte
  die Prüfung verloren, dass `DrawTileMap` keine Bodenkacheln mehr zeichnet. Abnahme
  `t1a_tiefe.py` *(T1a)*
- **Bäume verdecken Gebäude, Gebäude Bäume (2026-10-09)** — die Zeilenordnung
  beim Zeichnen war bisher: alle Bäume, dann alle Haufen, dann alle Gebäude,
  zuletzt alle Figuren; ein Baum weiter unten im Bild konnte deshalb ein
  Gebäude weiter oben überdecken, und umgekehrt nicht. Jetzt stehen Bäume,
  lebende Tiere, Gebäude und Figuren in einer gemeinsamen Tiefenschicht
  (`DrawUnits`): jedes Objekt trägt die Bildschirm-y seiner Sohle (Bäume
  Stammfuß, Tiere Hufe, Gebäude untere Grundflächenkante, Figuren die Füße),
  die Liste wird sortiert und in dieser Reihenfolge gezeichnet — wer weiter
  unten steht, verdeckt, was weiter oben steht, in beide Richtungen. Stein-
  und Goldhaufen, Felder und das Fleisch erlegter Tiere sind flach am Boden
  und man läuft darüber, deshalb bleiben sie im Bodendurchlauf (`DrawTileMap`)
  und nehmen nicht an der Tiefenordnung teil; sie verdecken nichts, was
  dahinter steht. Nebel, Auswahlrahmen, Lebensbalken und Leiste liegen wie
  zuvor darüber bzw. darunter. Abnahme `c7r_boden.py`, `g3_kronen.py`,
  `c7t_tiere.py`, `c7s_fleisch.py` *(Tiefenschicht)*
- **Schwertschlag und Speerstoß (2026-10-09)** — greift die Miliz ein Gebäude an, zeigt sie acht
  Schlagphasen statt des Kippelns der ganzen Figur: bereit, ausholen, die Klinge hinter dem Kopf,
  über den Kopf, Hieb, Treffer, durchziehen, zurücknehmen; der Späher senkt seinen Speer und
  stößt ihn durch die Faust nach vorn. `tools/bilder/schlag.py` schneidet Waffenarm (Miliz) bzw.
  Speer (Späher) aus dem Standbild und dreht sie um Schulter, Ellbogen oder Faust über einem
  Rumpf ohne Waffe, den Qwen-Image einmal neu gemalt hat; die Schulterkappe liegt über dem Arm,
  über dem Kopf geht er hinter dem Helm durch. Die Schlagbilder haben eine größere Leinwand im
  Maßstab des Standbilds, die Füße stehen an derselben Stelle. Im Spiel wählt `AttackPhase` das
  Bild nach `AttackTimer` (Tabelle `AttackTimeline`), das Trefferbild steht genau, wenn
  `BuildingCombat` die Stärke senkt. `docs/bilder/schlag.gif` zeigt beide in Zeitlupe; Abnahme
  `c4n_schlag.py`, Gruppe `schlag` in `tools/spielablauf` *(C4n)*
- **Natürliches Gehen (2026-10-09)** — Dorfbewohner aller Zeitalter, Miliz, Bogenschütze und
  Späher gehen in acht Phasen je Doppelschritt statt in zwei Laufbildern mit dem Standbild
  dazwischen. `tools/bilder/gang.py` schneidet die Beine des Standbilds in Oberschenkel,
  Unterschenkel und Fuß und stellt sie nach Fußbahnen: der Standfuß ruht und wandert unter dem
  Körper nach hinten, setzt mit der Ferse auf und rollt über die Zehen ab, der Schwungfuß zieht
  im Bogen nach vorn, das Knie ergibt sich aus den Knochenlängen, der Körper wippt dabei mit.
  Das Pferd des Spähers geht im Viertakt, die Sprunggelenke knicken nach hinten. Rumpf,
  Kleidung und Waffe bleiben Pixel für Pixel; Gelenkscheiben halten Knie und Knöchel bei jedem
  Winkel geschlossen. Dafür wurden die Beine der Imperialzeit neu gemalt (die Hose endete neben
  dem Stiefel, C4l) und Miliz und Bogenschütze in Schrittstellung gestellt, beides per
  Qwen-Image nur unter einer Beinmaske. Im Spiel wählt `Gait.WalkFrame` die Phase nach der
  gelaufenen Strecke, `Gait.VILLAGER_STRIDE` (5,06 Welteinheiten) ist die Schrittlänge der
  Bilder; Werkzeug und Traglast gehen mit dem Wippen (`VillagerWalkHub`). Ausbessern der
  Gelenke mit Qwen-Image war verworfen: es malte die Stiefel von Phase zu Phase anders.
  `docs/bilder/gang.gif` zeigt alle Figuren in Zeitlupe; Abnahme `c4m_gang.py`, Gruppen `gang`
  und `gehen` in `tools/spielablauf` *(C4l, C4m)*
- **Forschungen (2026-10-09)** — ein ausgewähltes eigenes Gebäude forscht mit der Taste aus
  der Tabelle `Researches`: das Stadtzentrum den Webstuhl (W, 50 Gold, 25 s; Dorfbewohner +15 LP,
  Rüstung +1), die Mühle das Pferdekummet (neue Felder 250 statt 175 Nahrung), das
  Holzfällerlager die Doppelaxt (Holz 20 % schneller), das Bergbaulager den Goldbergbau (Gold
  15 % schneller), die Schmiede Schmiedekunst, Befiederte Pfeile und Schuppenpanzer (Q, W, E;
  Angriff, Reichweite, Rüstung von Miliz, Späher und Bogenschütze), die Universität die
  Maurerkunst (Gebäude +10 % LP, Rüstung +1). Kosten, Dauer, Zeitalter und Wirkung nach AoE II
  stehen in AoE.Core (`Economy/Research.cs`: `TechRules`, `TechProgress`, `ResearchSlot`,
  `TechEffects`); der alte, nie benutzte `TechTree` ist weg. Bezahlt wird beim Start, ein Gebäude
  forscht eine zur Zeit und bildet so lange nicht aus, verschiedene Gebäude forschen
  gleichzeitig; die fertige Forschung wirkt auf alles, was der Spieler hat und noch bekommt.
  Die Leiste zeigt „forscht: Name %“; wird ein forschendes Gebäude zerstört, kommen die Kosten
  zurück. 43 neue Tests (`ResearchTests`), Gruppe `forschung` in `tools/spielablauf`, Abnahme
  `p2_forschung.py` *(P2a, P2b)*
- **Soldaten (2026-10-09)** — ein ausgewähltes eigenes Gebäude bildet aus, was die Tabelle
  `Products` sagt: das Stadtzentrum Dorfbewohner, die Kaserne die Miliz (60 Nahrung, 20 Gold,
  21 s), ab der Feudalzeit der Schießstand den Bogenschützen (25 Holz, 45 Gold, 35 s) und der
  Stall den Späher (80 Nahrung, 30 s) - je mit Taste Q in der Leiste und auf der Tastatur,
  Kosten und Zeiten nach AoE II. Die Soldaten erscheinen am Gebäude, gehen wie Dorfbewohner
  und tragen ihre Waffe im Bild (Qwen-Image, Stand und zwei Laufbilder je Spielerfarbe, der
  Späher zu Pferd etwas größer); sie sammeln nicht, greifen aber fremde Gebäude an. Solange ein
  Gebäude ausgewählt ist, schalten die Bautasten nicht in den Setzmodus. Gruppe `soldaten` in
  `tools/spielablauf`, Abnahme `p1_soldaten.py` *(P1)*
- **Gebäude angreifen (2026-10-06)** — ein Linksklick mit eigenen Einheiten auf ein erkundetes
  fremdes Gebäude schickt sie zum Angriff: sie stellen sich an die Gebäudekante (`AttackStand`)
  und schlagen alle 2 s zu. Die Stärke sinkt nach `BuildingCombat` in AoE.Core (Nahkampf gegen
  die Rüstung, Pfeile prallen fast ganz ab), bei 0 ist das Gebäude zerstört und seine Kacheln
  sind frei (`TileMap.RemoveBuilding`). Jeder andere Befehl bricht den Angriff ab, eigene
  Gebäude greift ein Klick nicht an; die KI greift noch nicht an. Gruppe `angriff`, Abnahme
  `k2_angriff.py` *(K1, K2)*
- **Gebäude auswählen (2026-10-06)** — ein Klick wählt ein Gebäude aus: Rahmen, Lebensbalken
  und in der Leiste der Status (Stärke, Ausbildung, Aufstieg oder Baufortschritt; fremde
  Gebäude nur, wenn erkundet). Q und A wirken auf das ausgewählte Stadtzentrum, ein zweites
  bildet selbst aus. Gruppe `auswahl`, Abnahme `b1_auswahl.py` *(B1)*
- **README-Bilder (2026-10-06)** — Spielszene, Karte und Zeitalter neu aufgenommen, mit der Wiese
  aus vier Grassorten und einem ausgewählten Stadtzentrum samt Status; neu `docs/bilder/gebaeude.jpg`:
  alle Gebäude der Imperialzeit mit Mauerreihen und beiden Tastenreihen. Aufgenommen im Spiel selbst
  (Render-Target), für Szene und Zeitalter mit aufgedecktem Umkreis um die Siedlung *(D27)*
- **Abliefern an der Tür (2026-10-06)** — `FollowJob` stellte die Dorfbewohner beim
  Abliefern per `StandCell` neben die Ringkachel, die der Sammelauftrag gewählt hatte: bis
  zu vier Kacheln neben der Tür und bis zu zwei vom Gebäude. Jetzt läuft jeder zu
  `DropOffStand`: die Kachel direkt unter der Tür, die Füße an der Gebäudekante, mehrere
  leicht nebeneinander; ist sie verstellt, die freie Ringkachel, die der Tür am nächsten
  liegt. Die Türmitte ist je Bild gemessen (`DoorCenters`, Stadtzentrum, Mühle, Holzfäller-
  und Bergbaulager je Zeitalter). Wer die Tür nicht erreicht, liefert nicht ab. Gruppe
  `tuer` in `tools/spielablauf`, Abnahme `t1_tueren.py` *(T1)*
- **Wiese aus vier Grassorten (2026-10-06)** — Grundgras, trockenes Gras mit Erdflecken,
  dunkles Gras mit Klee und eine Blumenwiese (Qwen-Image, Gruppe `gras`, im
  handgemalten Stil der Gebäude statt der bisherigen Pixelkunst). `Boden.fx` blendet sie in
  `Meadow` nach Halmhöhe: je Bildpunkt gewinnt die Sorte mit dem größten Gewicht plus
  Helligkeit, an den Grenzen greifen die Halme ineinander. Trockene und satte Gegenden
  folgen großflächigem Rauschen, Blumen wachsen nur in Flecken von zwei bis vier Kacheln,
  am Wald das dunkle Gras. Das Grundgras liegt zweimal, um 90 Grad gedreht, darüber -
  es wiederholt sich nicht sichtbar. Abnahme `g10_wiese.py`, dazu Fotos *(G10)*
- **Die übrigen Gebäude (2026-10-06)** — Kaserne und Palisadenmauer ab der Dunklen Zeit,
  Schießstand, Stall, Schmiede, Markt und Steinmauer ab der Feudalzeit, ein weiteres
  Stadtzentrum, Belagerungswerkstatt, Universität, Kloster und Burg ab der Ritterzeit, das
  Wunder in der Imperialzeit. Kosten laut Spezifikation, Bauzeit, Grundfläche (Mauerstück
  1×1 bis Wunder 5×5) und Werte nach AoE II in `BuildingRules` und `BuildingEntity.Create`
  *(L1)*. Im Spiel eine zweite Tastenreihe (K, P, S, L, E, R, W, Z, X, U, O, C, N) mit
  eigenen Symbolen und Bildern je Zeitalter (Qwen-Image, Gruppen `gebaeude2_*`); nach einem
  Mauerstück bleibt der Setzmodus an, so legt man eine Mauerreihe. Die Kaserne kommt wie in
  AoE II schon in der Dunklen Zeit. Neue Gruppe `neubauten` in `tools/spielablauf` *(L2)*
- **Boden aus einem Guss (2026-10-05)** — Gras, Sand und Wasser zeichnet ein Shader
  (`Content/Effects/Boden.fx`) in einem Durchgang: weiche, unregelmäßige Ufer und Strände
  statt Kachelkanten, nasser Sand am Wasser, Wasser mit Tiefe, Wellen, Glanz, Schaum und
  Fischschwärmen unter der Oberfläche, Gras mit großflächigen Farbschwankungen und dunkler
  unter Bäumen. Wo Figuren oft laufen, entstehen Trampelpfade, die ohne Verkehr wieder
  zuwachsen (`Tile.Wear`, `TileMap.Trample`, `TileMap.RegrowGrass`; Gruppe `pfad` in
  `tools/spielablauf`). Seen liegen nicht mehr in den Startzonen - das Räumen schnitt
  sonst gerade Ufer hinein *(G5)*
- **README-Bilder (2026-10-04)** — Hauptmenü, Spielszene und Karte neu aufgenommen, dazu
  `docs/bilder/zeitalter.jpg`: dieselbe Siedlung in allen vier Zeitaltern. Aufgenommen im
  Fenstermodus - im Vollbild liefert `checks/_fenster.ps1` nur ein eingefrorenes, fast
  schwarzes erstes Bild *(D23)*
- **Baustellen ohne Sicht (2026-10-04)** — eine Baustelle deckte den Nebel sofort mit der
  vollen Sichtweite des fertigen Gebäudes auf, ein Wachturm-Fundament also 10 Kacheln weit
  (Hinweis des Nutzers). Jetzt spendet erst das fertige Gebäude Sicht:
  `BuildingEntity.IsUnderConstruction` in AoE.Core, abgeglichen vor jeder Sichtrechnung
  (`TileMap.UpdateFogOfWarForPlayer`). Zwei Tests in `FogOfWarTests`, dazu prüft die Gruppe
  `turm` in `tools/spielablauf` den halb gebauten Turm *(C7b)*
- **Dorfbewohner je Zeitalter (2026-10-04)** — dieselbe Figur, je Zeitalter umgekleidet:
  Kittel und Strohhut, dann Tunika mit Lederwams, Gürteltasche und Filzkappe, dann
  gepolstertes Wams mit grauer Gugel, zuletzt Wams mit Puffärmeln, weißem Kragen und
  Federbarett; das Blau der Spielerfarbe bleibt das Hauptkleidungsstück. Qwen-Image malte
  über dem Bild der Dunklen Zeit alles neu außer Gesicht, erhobenem Unterarm samt Faust und
  Schuhen (Gruppe `einheiten`, `dorfbewohner_zeit_*`) — so sitzt das Werkzeug ohne neue
  Messung in der Faust. Nur die Faust stehen zu lassen reichte nicht: das Modell malte
  daneben eine zweite, und rechts unter dem Arm eine dritte Hand. Laufbilder je Zeitalter
  wie bisher über die Beine (`einheiten_lauf`). Abnahme `c4h_dorfbewohner.py` *(C4h)*
- **Gebäude je Zeitalter (2026-10-04)** — Stadtzentrum, Haus, Mühle, Holzfäller- und
  Bergbaulager in vier Fassungen, der Wachturm ab der Feudalzeit in drei: Langhaus und
  Hütten aus Holz, Flechtwerk und Stroh, dann Bretter und Schindeln auf Bruchstein, dann
  Burg und Steinbau mit Ziegeldach, zuletzt Haustein mit Schiefer, Kupfer und Gold
  (`tools/bilder/bilder.json`, Gruppen `gebaeude_dunkel` bis `gebaeude_imperial`, Bilder in
  `Content/Gebaeude/<zeitalter>/`). Fahnentuch und Mühlennabe sind je Bild gemessen
  (`FlagCloth`, `MillHubs`); fehlt ein Bild, gilt das des Zeitalters davor. Lange
  Materialbeschreibungen im Prompt kippten Qwen-Image ins Gemalte, die Prompts sind deshalb
  knapp. Für Rot umgefärbt wird hier nur Blau ab Sättigung 0,6 (`blau_saettigung` in
  `uebernehmen.ps1`), sonst färben sich Schieferdächer und Steinschatten mit. Abnahme
  `c4g_zeitalter.py`; `c6g` zählt seither Strohgold statt Ziegelrot *(C4g)*
- **Kartengrößen (2026-10-04)** — im Hauptmenü wählt „Karte“ zwischen Standard (64×64),
  Groß (90×90, fast die doppelte Fläche) und Maximal (128×128, die vierfache); die Wahl
  bleibt gespeichert. Wälder, Steinbrüche, Goldadern, Seen und alle Herden wachsen mit der
  Fläche (`MapSettings.ForSize`), die Minimap bleibt gleich groß. Schnellstart:
  `--rts --karte gross` bzw. `--karte max`. Prüfung: `tools/kartenpruefung -- groessen`,
  `tools/spielablauf -- karten menue` *(C11)*
- **Farm und Tiere (2026-10-04)** — `Felder/weizen.png` zeigt das ganze 3×3-Feld mit
  Weizenreihen und Holzzaun, `Felder/acker.png` dasselbe Feld nach der Ernte: Qwen-Image
  hat dafür nur die Weizenreihen neu gemalt (Rechteckmaske), Furchen und Zaun blieben
  Pixel für Pixel. Jede Kachel zeigt ihren Teil (`FieldPart`), erntet und wächst für sich.
  Schafe und Rehe kommen als freigestellte Sprites (`Tiere/`), je zwei Varianten. Jedes
  Tier trägt ein `WildAnimal` mit eigenem Wandertakt — vorher zog je Art immer nur das
  letzte Tier der Liste —, läuft einen Schritt sichtbar in einer Sekunde
  (`WILD_STEP_SECONDS`) und blickt in Laufrichtung. Neue Gruppe `herde` in
  `tools/spielablauf`
- **Grafik aus dem Bildgenerator (2026-10-03)** — ComfyUI mit Qwen-Image-2512 läuft lokal
  unter `D:\Apps\ComfyUI`; `tools/bilder` erzeugt daraus die Spielgrafik (Prompts und Seeds
  in `bilder.json`, wiederholbar) und bereitet sie für `Content/` auf. Neu: Menübild,
  Symbole der Befehlstasten, Gebäude als Sprites in Spielerfarbe (C6i, C6g), Dorfbewohner
  als Sprite mit Bewegung aus dem Code (C6v), kachelbares Gras und fünf Baumarten (C7g),
  Sand, treibendes Wasser sowie Stein- und Goldhaufen (C7r).
  Das Hauptmenü ist mit der Maus bedienbar und wächst mit dem Fenster (E12), der Zoom
  folgt der Fensterhöhe (C10s). Bilder des Spiels in `docs/bilder/` und im README
- **2026-10-03** — die DX-Fassung startet wieder (E11, Grafikprofil HiDef); die Minimap
  sitzt rechts unten in derselben Draufsicht wie die Spielkarte, ein Klick rückt die
  Kamera (C6m, C6d); die Zoomgrenzen wachsen mit der Fensterhöhe (C10z); die
  Befehlstasten reagieren auf Klicks, Bautasten gibt es nur mit ausgewähltem
  Dorfbewohner, und jede Taste ist so breit wie ihr Name (C8c, C8d)
- **C4 Zeitalter** — Taste A steigt im Stadtzentrum auf: Feudalzeit 500 Nahrung, 130 s;
  Ritterzeit 800 Nahrung + 200 Gold, 160 s; Imperialzeit 1000 Nahrung + 800 Gold, 190 s.
  Solange der Aufstieg läuft, bildet das Stadtzentrum nicht aus. Erstes Gebäude der
  Feudalzeit ist der **Wachturm** (Taste T, 50 Holz + 125 Stein, sieht 10 Kacheln weit).
  Logik als `AgeRules` und `AgeProgress` in AoE.Core (`Economy/Ages.cs`, 46 Tests);
  neue Gruppen `minimap`, `zoom`, `leiste`, `zeitalter` und `turm` in `tools/spielablauf`,
  dazu ein Bildschirmfoto-Test (`checks/c6m_minimap.py` mit `checks/_fenster.ps1`)
- **C1 Dorfbewohner-Loop** — Linksklick auf eine Ressource schickt Dorfbewohner
  sammeln: Traglast 10, Abgabe am Stadtzentrum, selbstständig zurück, bei
  erschöpfter Quelle zur nächsten gleichen. Logik als `GatherJob` in AoE.Core
  (15 Tests), im Spiel über `TileMapGatherWorld`
- **Kartengenerator reichlicher** — jede Karte trägt jetzt mehr: 9–13 Waldklumpen
  (vorher 7–10), 3–6 Steinbrüche und 2–5 Goldminen (je um 25 % gesenkt, weil
  Gold und Stein zu viel generiert wurden), mehr Fische, mehr
  Beerenbüsche. Alle Werte stecken im neuen `MapSettings` — das Menü kann sie
  ändern und daraus direkt eine neue Karte bauen (`TileMap(w,h,t,s)`), ohne die
  Generatoren anzugreifen. `MapSettings.Default` = die reichere Grundausstattung.
- **Schaf-Wanderung** — Schafe laufen frei über die Wiese (ein Schaf pro Kachel,
  100 Nahrung). Reserviert sind sie, während ein Dörfler sie erntet: das Schaf
  bleibt am Platz, die Wanderung überspringt es, und `FindNearestSource` lässt
  es für andere Dorfbewohner wegfallen, damit zwei nicht auf dasselbe Schaf
  laufen. Neue Gruppe `schafe` in `tools/spielablauf` prüft Reservierung und
  Wanderung ohne Grafik.
- **C5f Farm** — Getreidefeld (Taste G, 3×3, 175 Nahrung/Kachel, Regrow 100 s),
  neue `farm`-Gruppe in `tools/spielablauf` als Abnahme
- **C5d, C8b** nach dem Screenshot vom 2026-10-01: Wer ein Gebäude fertig hat und nichts
  zu sammeln bekommt, baut an der nächsten unfertigen eigenen Baustelle im Umkreis von
  8 Kacheln weiter; ein Linksklick auf eine eigene Einheit wählt sie aus, statt sie
  wegzuschicken. Neues Werkzeug `tools/spielablauf` prüft solche Abläufe ohne Grafik
- **C5 Bauen** — Dorfbewohner wählen, Taste H (Haus), M (Mühle), F (Holzfällerlager)
  oder B (Bergbaulager), dann den Bauplatz anklicken: die Baustelle wird bezahlt, die
  gewählten Dorfbewohner gehen hin und bauen. Bauzeiten aus AoE II (Haus 25 s, Mühle und
  Lager 35 s); mehrere Arbeiter mit abnehmendem Ertrag — jeder weitere baut ein Drittel
  so schnell wie der erste, vier brauchen die halbe Zeit. Baustellen zählen weder als
  Wohnraum noch als Abgabestelle; wer ein Lager gebaut hat, sammelt gleich daneben.
  Logik als `BuildingRules` und `Construction` in AoE.Core (`Economy/Construction.cs`,
  36 Tests)
- **C2 Bevölkerungslimit** — die Grenze ergibt sich aus den Gebäuden (Stadtzentrum und
  Haus je 5, höchstens 200). Taste Q bildet im Stadtzentrum einen Dorfbewohner aus
  (25 Nahrung, 25 s); bei erreichter Grenze steht die Ausbildung still, „Bev." wird rot
  und die obere Leiste sagt es. Logik als `Population` und `TrainingQueue` in AoE.Core
  (`Economy/Training.cs`, 22 Tests)
- **Häuser** — mit gewähltem Dorfbewohner Taste H, dann Linksklick: 2×2 Kacheln für
  25 Holz; eine grüne oder rote Fläche zeigt, ob das Haus passt. Seit C5 eine Baustelle
  mit 25 s Bauzeit
- **C1t** ein beladener Dorfbewohner behält seine Traglast, wenn man ihn an eine andere
  Quelle derselben Ressource schickt
- **E10** Stein und Gold waren nie abbaubar: `StampResource` setzte nie die Ressource.
  Ein Prüfprogramm über 20 Karten fand Stein 0 von 557 Kacheln abbaubar, Gold 0 von 235;
  die grauen Deko-Felsen ohne Ressource sind weg
- **C1r** Startrohstoffe: Steinbruch und Goldmine liegen 7–10 Kacheln vom Stadtzentrum
  statt im Schnitt 33
- **C1f** Fischen: Schwärme an der Küste mit 200 Nahrung, gefangen vom Ufer aus
- **G1–G4** Wald als Blätterdach mit überlappenden Kronen, ruhigeres Wasser mit Uferlinie
- **E8, E9** nach dem Screenshot vom 2026-09-30: Auswahl, Auswahlrahmen und
  Lebensbalken beziehen sich auf die ganze Figur; das Stadtzentrum wächst beim
  Zoomen im Ganzen mit
- **Nebel des Krieges (C7n)** — nie Gesehenes schwarz, einmal Gesehenes abgedunkelt,
  fremde Einheiten nur in Sicht; die Sicht wird viermal pro Sekunde gerechnet
- **Maussteuerung (C8a)** — rechts markieren (Klick oder Rahmen), links gedrückt
  halten und ziehen verschiebt die Karte, ein kurzer Linksklick ist der Befehl
- **B6 Gebäude** — `Building.Core` hält eine `BuildingEntity`; Gebäude spenden Sicht,
  das Stadtzentrum 5 Kacheln weit
- **Leerlauf** — Zähler „Untätig" in der unteren Leiste, Taste „." springt zum
  nächsten untätigen Dorfbewohner; eine einzeln gewählte Einheit zeigt LP und Traglast
- **C10** Kantenscrollen; die Pfeiltasten schwenken jetzt in Pfeilrichtung (E6)
- **E5** Startplatz: die Dorfbewohner von Spieler 1 standen im Stadtzentrum
- **E7** die Karte lag eine halbe Kachel neben Maus und Einheiten und wuchs beim Zoomen nicht mit
- Nahrung laut Spezifikation: Schaf 100, Beerenbusch 125

Die Screenshots in `docs/Screenshot 2026-09-23 *.png` zeigen den Stand davor
und haben drei der vier Fehler aufgedeckt. Sie sind als Referenz nützlich.

`docs/Screenshot 2026-09-30 224900.png` bestätigt Nebel, Sammelkreislauf (Nahrung 220,
Holz 300), Startplatz und Kachelraster — und hat E8 und E9 aufgedeckt.
`docs/Screenshot 2026-09-30 230012.png` zeigt den Auswahlrahmen um die ganze Figur (E8).
`docs/Screenshot 2026-10-01 225150.png` bestätigt im Spiel: Stein wird abgebaut
(Stein 210, E10), Steinbruch und Goldmine liegen nah am Stadtzentrum (C1r), Baumkronen
ragen über die Kachelgrenzen (G1, G3), „Bev. 4/5" kommt aus den Gebäuden (C2b), das
Baumenü steht in der unteren Leiste (C5b), und Auswahl und Sammelbefehl wirken
(Untätig: 0). Gebaut und ausgebildet wurde darauf noch nichts.
`docs/Screenshot 2026-10-01 225659.png` bestätigt Ausbildung und Limit („Bev. 5/5" rot,
Hinweis oben), ein fertiges Holzfällerlager mit Sammeln danach und die Baustellen-Grafik.
Zwei Baustellen standen bei rund 5 %: ihre Bauarbeiter waren abgezogen worden — per
Linksklick, der hier ein Befehl ist, oder per neuem Bauauftrag. Die Nachstellung in
`tools/spielablauf` hat das bestätigt; daraus wurden C5d und C8b.

Nächste sinnvolle Schritte, in dieser Reihenfolge:

1. **Sichtprüfung durch den Nutzer** — die neuen Bäume, das feinere Gras und die Leisten je
   Zeitalter (T1b, G11, H1) im Spiel; dazu Gehen (C4l, C4m) und Schwertschlag
   (C4n) sind fertig; in Zeitlupe in `docs/bilder/gang.gif` und `docs/bilder/schlag.gif`. Der
   Bogenschütze schießt beim Angriff noch nicht sichtbar (Bogen spannen, Pfeil) - siehe C4n.
2. ~~**Feuer in der Schmiede animieren**~~ — erledigt (A5, 2026-10-20): Feuer flackert, Funken,
   Kaminrauch aus Haus und Schmiede. Siehe C6f.
3. **Rechteckige Karte** (Hinweis des Nutzers, 2026-10-07) — die Karte ist quadratisch
   (`TileMap(side, side, …)`), sie sollte ungefähr das Seitenverhältnis des Bildschirms
   haben. Siehe C11r.
4. **Sichtprüfung im Spiel** — offen: Aufstieg in die Feudalzeit und Bau eines Wachturms,
   Bauen von Mühle und Bergbaulager, Fischen, Kantenscrollen, die Hinweise beim Zeigen
   auf eine Befehlstaste und der Klick in die Minimap. C5d, C8b, die Farm, die Leiste und
   die Zeitalter prüft `tools/spielablauf` bereits ohne Grafik. Bestätigt sind Wald, Stein,
   Gold, die Maussteuerung, Ausbildung mit Q, die rote Bevölkerungsanzeige, das
   Holzfällerlager und die Baustellen-Grafik (Screenshots vom 2026-10-01), dazu per
   Bildschirmfoto Menü, Leiste mit Symbolen, Minimap, Gebäude, Dorfbewohner, Gras und
   Wald (2026-10-03).
5. **Restliche Grafik im neuen Stil** — Beerenbüsche, Fische und Baustelle zeichnet noch
   der Code; neben den Sprites wirken sie flach. Echte Laufbilder für die
   Dorfbewohner bräuchten Qwen-Image-Edit (dieselbe Figur in mehreren Posen).
6. **Bedienoberfläche mit der Auflösung skalieren** — Leisten, Schrift, Tasten und Minimap
   haben feste Pixelmaße und wirken in der DX-Fassung (2707 px hoch) halb so groß; dazu
   ein Infokästchen am Mauszeiger statt des Hinweises in der Leistenmitte.
7. **Die neuen Gebäude mit Leben füllen** — seit L1/L2 sind alle Gebäude baubar; Kaserne,
   Schießstand und Stall bilden seit P1 Miliz, Bogenschütze und Späher aus. Offen:
   Einheiten für Belagerungswerkstatt und Burg, die Kampfschleife, der Markt den Handel,
   das Kloster Mönche; Schmiede, Universität, Lager und Stadtzentrum forschen seit P2 (C14).
   Dorfkern, Mauern und Krieger siehe C13.
8. **Kampfschleife** — `Unit.Attack()` existiert seit B2 und wird nirgends aufgerufen;
   Gebäude angreifen geht seit K2 (`BuildingCombat`), Einheiten gegeneinander noch nicht.
   Auf Wunsch des Nutzers zurückgestellt (2026-09-30).
9. **Veraltete Abnahmen** — `c1n`, `c1c` und `c8a` prüfen Schreibweisen von früher (die
   Schaf-Nahrung als Zahl, „Untätig" in `DrawUI`, „Links ziehen" im Hilfetext) und sind
   deshalb rot, obwohl das Verhalten stimmt; auf Verhalten umstellen.
10. **Wild (Rehe)** — fertig: 5–8 Herden je 3–9 Rehe (seither ~70 % der Schaf-Dichte
    statt ~100 %), je Spieler eine Herde 12–20 Kacheln vom Stadtzentrum (C7d), 150 Nahrung,
    reserviert wie die Schafe, solange ein Dorfbewohner jagt (Gruppe `wild` in
    `tools/spielablauf`, Bestand in `tools/kartenpruefung -- wild`); Sprites und Bewegung seit
    C7t. Offen nur die Sichtprüfung, dass zwei Dörfler nicht auf dasselbe Reh laufen.
    Seit C7k dazu **Kaninchen** (4–6 Gruppen je 3–6, 50 Nahrung, hoppeln flink) und
    **Wildschweine** (3–5 Rotten je 1–3, 300 Nahrung, gemächlich) mit Stand-, Lauf- und
    Fleischbildern; noch ohne Gegenwehr, die bräuchte die Kampfschleife.
    Seit RT (2026-10-23) dazu **Bären** (2–3, Einzelgänger, 80 LP, erlegt 400 Nahrung) und
    **Wolfsrudel** (2–3 je 2–3, 20 LP, ohne Nahrung): sie greifen an, wer ihnen zu nahe kommt,
    verfolgen niemanden und halten 5 Kacheln Abstand zu Gebäuden (Gruppe `raubtiere`).

11. **Gebäude je Zeitalter** — fertig seit C4g (2026-10-04): je Gebäude ein Bildsatz pro
    Zeitalter aus Qwen-Image, gewählt nach dem Zeitalter des Besitzers. Offen nur die
    Sichtprüfung im echten Aufstieg und im Rot des zweiten Spielers. Die Vorgabe des
    Nutzers, nach der die Bilder entstanden sind:
    - **Dunkle Zeit:** Die Siedlungen wirken wie provisorische Lager oder ärmliche,
      frühmittelalterliche Dörfer. Aussehen: klein, flach, asymmetrisch, meist unebene Formen;
      noch keine befestigten Strassen oder Fundamente. Materialien: fast ausschliesslich
      Holzstämme, Lehm, Flechtwerk und einfache Strohdächer.
    - **Feudalzeit:** Die Siedlung verwandelt sich in ein organisiertes, handwerklich
      entwickeltes Dorf. Aussehen: rechteckiger, stabiler und höher; erste kleine Holztürme
      und Palisadenwälle. Materialien: weiterhin primär Holz, aber deutlich sauberer
      verarbeitet (z. B. gehobelte Bretter); Dächer oft aus Holzschindeln oder dickerem Reet,
      erste Fundamente aus Bruchstein oder Lehmziegeln.
    - **Ritterzeit:** Das Stadtbild wandelt sich radikal in eine wehrhafte, hochmittelalterliche
      Festung. Aussehen: deutlich grösser, oft mehrere Stockwerke, massiv; mächtige Burgen,
      dicke Mauern und befestigte Stadttore. Materialien: grauer oder sandfarbener Stein
      (Mauerwerk); Dächer vermehrt mit roten oder blauen Tonziegeln, Holz nur noch für
      Dachstühle, Stege oder sekundäre Bauteile.
    - **Imperialzeit:** Die Gebäude erreichen die Stufe einer prachtvollen, spätmittelalterlichen
      oder frühneuzeitlichen Metropole. Aussehen: elegant und repräsentativ; Zierelemente, hohe
      Bögen, filigrane Fensterkonstruktionen und monumentale Ausmasse (wie das Weltwunder).
      Materialien: hochwertiger, feiner Haustein und Marmor; Dächer in kräftigen Farben
      (Schiefer- oder Kupferstrukturen), Metallelemente, Flaggen und edle Verzierungen.

Farm (C5f) ist fertig: Dorfbewohner wählen, Taste G (Getreide) drücken, Bauplatz
anklicken — 3×3-Feld von 175 Nahrung. Die ausgewählten Dorfbewohner ernten die
Getreidekacheln direkt wie jede andere Nahrungsquelle (Traglast bleibt erhalten) und
liefern an Mühle oder Stadtzentrum; nach der Ernte wächst jede Kachel in rund
100 s wieder nach. Die Grafik wechselt von hellem Getreide zu dunkler Erde, und
`tools/spielablauf` prüft das ohne Grafik. Siehe Block C, C5f.

Werkzeuge: `tools/ollama-agent/` verteilt `[L]`- und `[R]`-Punkte an ein lokales
Ollama-Modell (`qwen3.8:27b`, 256K Kontext) und nimmt sie per Build, Test und
Prüfskript aus `tools/ollama-agent/checks/` ab (`py run_tasks.py --list`).
`[X]`-Punkte gehören nicht dorthin — bei C1, C2 und C5 kamen Entwurf und Tests von
Claude, die Implementierung von `GatherJob`, `Population`, `TrainingQueue` und
`Construction` vom lokalen Modell.
Die 256K stehen seit 2026-10-01 als `num_ctx` im Modell selbst; das unveränderte
Original liegt als `qwen3.8:27b-orig` daneben.

Spielgrafik: `py tools/bilder/qwen_image.py <gruppe>` erzeugt Bilder über ComfyUI (Server
starten mit `D:\Apps\ComfyUI\ComfyUI_windows_portable\run_nvidia_gpu.bat`; Modelle
Qwen-Image-2512 fp8, Qwen2.5-VL-7B als Text-Encoder, BiRefNet zum Freistellen), und
`pwsh -File tools/bilder/uebernehmen.ps1` übernimmt die in `bilder.json` gewählten Seeds
nach `Content/` (zuschneiden, Spielerfarben Blau/Rot, kachelbar). ComfyUI und das
Ollama-Modell passen nicht zugleich in die 32 GB der Grafikkarte: vor einem Agent-Lauf
`POST /free` an ComfyUI, vor Bildern `ollama stop qwen3.8:27b`. Fehlt eine Grafik,
zeichnet das Spiel wie früher selbst.

Kartenfehler sehen die Unit-Tests nicht – sie kennen das Spielprojekt nicht. Dafür gibt
es `tools/kartenpruefung`: `dotnet run --project tools/kartenpruefung -- rohstoffe start fisch`
erzeugt 50 Karten und prüft Regeln des Kartengenerators; bei einem Verstoß endet es mit
Fehlercode und taugt so als Abnahme.

Ähnlich für den Spielbildschirm: `dotnet run --project tools/spielablauf -- bauen weiterbauen linksklick`
lässt die Spielschleife ohne Grafik auf echten Karten laufen und prüft, wer baut, wer
stehen bleibt und was ein Klick bewirkt. Den Bildschirm erreicht es per Reflection —
benennt jemand eine Methode um, meldet es das, statt still falsch zu prüfen.

## Verifizierter Ist-Zustand

| Projekt | Framework | Build | Bemerkung |
|---|---|---|---|
| `src/AoE.Core` | net10.0 | OK, 0 Fehler | Reine Logik, keine MonoGame-Abhängigkeit |
| `tests/AoE.Tests` | net10.0 | **531/531 grün** (2026-11-01) | Einheiten und Ressourcen (15), Sammelauftrag (21), Ausbildung und Bevölkerung (22), Bauen (74), Zeitalter (46), Forschungen (43), Konter-Dreieck (5), Gebäudekampf (9), Wegfindung (3), Nebel (8), Wirtschafts-KI (20), Fehlersuche (1) - so weit Stand 267; seither u. a. Einstellungen, Spielstand, Reparatur (11), Wege (20), Abbaustufen (14) und Markt (27) |
| `demo/DemoApp` | net10.0 | OK | referenziert AoE.Core |
| `AgeOfEvolutions.Core` | net10.0 | OK, 0 Fehler | Dateiname seit H2 kanonisch |
| `AgeOfEvolutions.DesktopGL` | net10.0 | OK, 0 Fehler / 0 Warnungen | startbar |
| `AgeOfEvolutions.WindowsDX` | net10.0-windows | OK, 0 Fehler | nur Windows |

**Die .NET-10-Migration und der Build sind erledigt.** Der eigentliche Engpass ist ein
anderer, siehe Block B.

## Zielplattformen

**PC und Mac.** `DesktopGL` ist der plattformübergreifende Pfad (Windows, macOS, Linux) und
deklariert `win-x64;osx-x64;osx-arm64;linux-x64` — `osx-arm64` ist für Apple Silicon zwingend.
`WindowsDX` bleibt als zusätzliche reine Windows-Variante.

**Mobile ist kein Ziel.** Die Android- und iOS-Projekte der MonoGame-Vorlage wurden am
2026-09-23 gelöscht; das deckt sich mit `game_plan.md` („Windows, macOS, Linux only — no
mobile"). Die 84 Dateien sind entfernt, die Löschung ist mit `4cb57d4` committet.

## Eignung für Delegation

- **[L] lokal delegierbar** — mechanisch, eng umrissen, durch Build/Test abnehmbar
- **[R] lokal mit Review** — eine Datei, klares Ziel, Ergebnis muss gesichtet werden
- **[X] nicht delegieren** — schneidet quer durch die Architektur, braucht Entwurfsentscheidungen

**Abnahmekriterium für jeden Punkt**, sofern nicht anders genannt:

```
dotnet build AgeOfEvolutions/AgeOfEvolutions.DesktopGL/AgeOfEvolutions.DesktopGL.csproj
dotnet test  tests/AoE.Tests/AoE.Tests.csproj
```

beide fehlerfrei.

---

# Block A — Hygiene & Build (blockiert alles andere)

### H1 · `.gitignore` anlegen, Build-Artefakte aus dem Index nehmen [L]

Die `.gitignore` existiert, wirkt aber nicht auf Dateien, die bereits getrackt sind:
485 Dateien unter `bin/` und `obj/` sowie 16 unter `.vs/` liegen weiterhin im Index.
Deshalb meldet `git status` nach jedem Build geänderte `.dll`-, `.pdb`- und
`.cache`-Dateien (am 2026-09-30: 32 Stück).

- [x] `.gitignore` für .NET + MonoGame + Visual Studio anlegen *(Agent H1)*
- [x] `git rm -r --cached` für `bin/`, `obj/`, `.vs/`, `Content/obj/`, `Content/bin/`
      — vom Nutzer ausgeführt (geprüft 2026-10-23: `git ls-files` kennt keine
      `bin/`- oder `obj`-Datei mehr)
      — **bewusst nicht automatisiert.** Das stellt 501 Löschungen in den Index;
      dieser Schritt gehört dir, nicht einem Agent. Per Trockenlauf geprüft, erfasst
      genau diese 501 Dateien und keine Quelldatei, in PowerShell wie in der Git-Bash:
      `git rm -r --cached -- ':(glob)**/bin/**' ':(glob)**/obj/**' ':(glob)**/.vs/**'`
      Der früher hier notierte Befehl mit `AgeOfEvolutions/*/bin` erfasste `src/`,
      `tests/`, `demo/` und `Content/` nicht und bricht in der Git-Bash mit
      „pathspec did not match" ganz ab.
- [x] Abnahme: `git status --short` zeigt nur noch echte Quelldateien (geprüft 2026-10-23)

### H2 · csproj-Dateinamen begradigen [L]

Die Datei hieß auf der Platte `AgeofempiresClone.Core.csproj`, während Git und alle
verweisenden Projekte die kanonische Schreibweise nutzten. Unter Windows fiel das nicht auf —
**auf Linux und macOS hätte es den Build gebrochen**, und genau die sind jetzt Zielplattform.

- [x] Auf die kanonische Schreibweise `AgeOfEvolutions.Core.csproj` umbenannt *(Agent H2)*

### H3 · Doppelten `ProjectReference` entfernen [L]

`AgeOfEvolutions.Core.csproj` verwies **zweimal** auf AoE.Core — zwei ItemGroups,
einmal mit `/`, einmal mit `\`.

- [x] Eine der beiden ItemGroups löschen *(Agent H3 — Build grün)*

### H4 · Solution vervollständigen [R]

Die alte `AgeOfEvolutions.sln` enthielt nur Core + DesktopGL; `src/`, `tests/` und `demo/`
lagen in gar keiner Solution.

- [x] Root-Solution `AgeOfEmpire.slnx` mit allen sechs Projekten *(Agent H4)* — XML-Format
      von .NET 10, keine GUIDs; `dotnet restore AgeOfEmpire.slnx` läuft durch
- [ ] Offen: die alte `AgeOfEvolutions/AgeOfEvolutions.sln` liegt noch neben der `AgeOfEmpire.slnx` und kennt nur Core und DesktopGL — löschen oder bewusst behalten

### H5 · Platformer-Reste entfernen [R]

Aus dem MonoGame-Beispiel übrig, vom Menü nicht mehr erreichbar
(`MainMenuScreen.cs:99` führt korrekt zu `RTSGameplayScreen`):
`Game/Level.cs`, `Game/Player.cs`, `Game/Gem.cs`, `Game/GemState.cs`, `Game/Enemy.cs`,
`Screens/GameplayScreen.cs`, `Content/Levels/`

- [x] 6 Quelldateien + 7 `Content/Levels/*.txt` gelöscht, `Levels/`-Einträge aus der
      `.mgcb` entfernt *(Agent H5)* — `Data/Player.cs` und `Data/Tile.cs` blieben unangetastet

### H6 · Android/iOS auf net10 ziehen [L] — erledigt, danach gegenstandslos

- [x] Auf `net10.0-android` / `net10.0-ios` gezogen *(Agent H6)*
- [x] Projekte anschließend gelöscht, weil Mobile kein Ziel ist — siehe Zielplattformen oben

### H7 · DesktopGL für PC und Mac veröffentlichbar machen [L]

- [x] `RuntimeIdentifiers` = `win-x64;osx-x64;osx-arm64;linux-x64` ergänzt *(Agent H7)*
- [x] Abnahme: `dotnet restore -r osx-arm64` läuft durch
- [x] `dotnet build AgeOfEvolutions.slnx` auf macOS: brach mit NETSDK1100 an `WindowsDX`
      (`net10.0-windows`) ab. `WindowsDX.csproj` setzt jetzt außerhalb von Windows
      `EnableWindowsTargeting`; unter Windows ändert sich nichts *(2026-10-04)*
- [x] Auf echter macOS-Hardware spielen — auf Apple Silicon (osx-arm64) startet `--rts`
      und läuft ohne Ausnahme; das Spielen selbst bestätigt *(Nutzer, 2026-10-22)*

---

# Block E — Fehler aus dem Spielbetrieb

E1–E4 gefunden am 2026-09-23 beim Ausprobieren des laufenden Spiels, E5 bis E7 am
2026-09-30 bei der Code-Durchsicht, E8 und E9 am selben Tag im Screenshot, E10 durch
ein Kartenprüfprogramm — keiner davon durch Tests. Alle behoben.

### E1 · ESC führte in ein schwarzes Nichts [L] — behoben

`RTSGameplayScreen.HandleInput` rief bei ESC nur `ExitScreen()` auf. Das Spiel
wird aber über `LoadingScreen.Load(...)` gestartet, und das beendet **alle**
vorhandenen Screens — das Hauptmenü existierte danach nicht mehr. Der Stack war
nach dem Schließen leer: kein Bild, kein Rückweg.

- [x] Stattdessen `ScreenManager.AddScreen(new PauseScreen(), ...)`.
      `PauseScreen` gab es bereits und führt über „Beenden" sauber ins Hauptmenü.

### E2 · Fast die halbe Karte war Wald [L] — behoben

In `GetRandomTileType` lief `x * 73856093` ab **x ≥ 30** über `int.MaxValue` und
wurde negativ. In C# liefert `%` bei negativem Dividenden ein negatives Ergebnis,
womit `rand < 4` (Wald) immer zutraf.

Nachgerechnet über die ganze 64×64-Karte:

| | vorher | nachher | beabsichtigt |
|---|---|---|---|
| Wald | **47,8 %** | 4,8 % | ~4 % |
| Fels | 2,0 % | 3,5 % | ~3 % |
| Gras | 50,2 % | 91,7 % | ~93 % |

Die Spalten x = 30…58 waren zu **100 %** Wald — eine massive Waldwand über 45 %
der Kartenbreite. Gut im zweiten Screenshot zu sehen.

- [x] `unchecked` plus Ausmaskieren des Vorzeichenbits (`& 0x7FFFFFFF`);
      die Karte bleibt dabei reproduzierbar

### E3 · Kamera zeigte überwiegend Fläche außerhalb der Karte [L] — behoben

Siehe C10. Der erste Screenshot zeigt es deutlich: die Karte klebte im unteren
rechten Viertel, der Rest war leerer Hintergrund.

- [x] `ClampCamera()` in `RTSGameplayScreen`

### E4 · Fenster fest auf 1280×768 [L] — behoben

Auf einer hochauflösenden Anzeige winzig.

- [x] Fenstergröße auf 80 % der Bildschirmfläche, nach unten auf 1280×768 begrenzt
- [x] `Window.AllowUserResizing = true` plus `ClientSizeChanged`-Behandlung, die
      den Bildpuffer nachzieht (mit Wiedereintrittsschutz — `ApplyChanges()` löst
      das Ereignis selbst wieder aus)

### E5 · Dorfbewohner im Stadtzentrum, Startplatz im See [L] — behoben

Die vier Dorfbewohner von Spieler 1 entstanden *innerhalb* des Stadtzentrums
(4 × 4 Kacheln, nicht begehbar). Der auf der inneren Kachel hatte nur gesperrte
Nachbarn — die Wegsuche kennt vier Richtungen — und kam nie heraus. Außerdem
konnten Seen und verstreute Wald- oder Felskacheln auf dem Startplatz landen.

- [x] Dorfbewohner von Spieler 1 rechts unterhalb des Stadtzentrums, spiegelbildlich
      zu Spieler 2 *(Agent E5)*
- [x] `ClearStartArea` räumt Stadtzentrum plus zwei Kacheln Rand zu Wiese frei *(Agent E5)*

### E6 · Pfeiltasten verkehrt herum [L] — behoben

Links schob den Ausschnitt nach rechts, und die Geschwindigkeit hing an der Bildrate
(feste 10 Einheiten pro Frame).

- [x] Richtung korrigiert, 800 Bildschirmpixel pro Sekunde unabhängig von Bildrate
      und Zoom — zusammen mit dem Kantenscrollen *(Agent C10)*

### E7 · Karte um eine halbe Kachel versetzt, ohne Zoom gezeichnet [R] — behoben

`DrawTileMap` setzte die linke obere Ecke jeder Kachel auf ihren *Mittelpunkt*
(`GridToWorld`) und zeichnete sie fest 32 × 32 Pixel groß. Die Karte lag damit
eine halbe Kachel rechts unterhalb der Welt, in der Maus und Einheiten rechnen —
ein Klick auf die rechte untere Hälfte einer Goldmine traf die Nachbarkachel.
Bei Zoom 2 klafften Lücken zwischen den Kacheln, bei 0,5 überlappten sie.

- [x] `TileScreenRect` rechnet das Bildschirmrechteck aus den Weltecken; Kacheln,
      Nahrungsobjekte und die Grundfläche der Gebäude nutzen es *(Agent E7)*

### E8 · Auswahl traf nur die Füße [R] — behoben

Trefferfläche und Auswahlrahmen waren ein Kästchen um die *Füße* einer Einheit, die
Figur reicht aber 24 Einheiten nach oben. Ein Klick auf Kopf oder Oberkörper wählte
nichts aus, der Rahmen umfasste die untere Körperhälfte und das Schaf darunter, der
Lebensbalken lag quer über der Brust (Screenshot vom 2026-09-30).

- [x] `UnitWorldRect` beschreibt die Figur; Klick- und Rahmenauswahl prüfen dagegen,
      Rahmen und Lebensbalken sitzen an der Figur und wachsen mit dem Zoom *(Agent E8)*

### E9 · Stadtzentrum wuchs beim Zoomen nur als Grundplatte [R] — behoben

Haus, Dach, Tür, Fenster und Ecktürme hatten feste Pixelmaße. Bei Zoom 2 blieb das
Haus ein kleiner Fleck im großen Erdplatz. Der Pfad vor der Tür wurde nie gezeichnet —
seine Höhe kam negativ heraus.

- [x] `BuildingPart` rechnet den 128 × 128-Entwurf auf die tatsächliche Größe um *(Agent E9)*

### E10 · Stein und Gold waren nie abbaubar [L] — behoben

`StampResource` setzte bei den Rohstoffklumpen Kacheltyp und Menge, aber nie
`ResourceType`. Die Ressource einer Kachel stammte damit aus ihrem Konstruktor: Wiese
keine, zufälliger Einzelbaum Holz. Ein Prüfprogramm über 20 erzeugte Karten fand Stein
0 von 557 Kacheln abbaubar, Gold 0 von 235, Wald aus Klumpen zu einem Drittel nicht —
und 35 Stein- und Goldkacheln, die Holz lieferten. Dazu kamen rund 3 % graue
Deko-Felsen, die wie Stein aussahen, aber nie etwas hergaben.

- [x] `StampResource` setzt die Ressource des Klumpens *(Agent E10)*
- [x] Deko-Felsen entfernt *(Agent E10)*
- [x] Abnahme: `tools/kartenpruefung` — alle Stein-, Gold- und Waldkacheln abbaubar

### E11 · DX-Fassung stürzte beim Start ab [L] — behoben

`CreateSwapChain` meldete `E_INVALIDARG`: Mit dem Standardprofil Reach legt MonoGame unter
DirectX ein Gerät mit Feature Level 9_3 an, dessen Bildpuffer höchstens 4096 Pixel breit sein
darf. Mit der Windows-Einstellung „Hohe DPI-Skalierung überschreiben: Anwendung" rechnet die
DX-Fassung in physischen Pixeln, und 80 % des 6K-Bildschirms sind 4812.

- [x] Grafikprofil HiDef (Feature Level 11_0, bis 16384 Pixel) *(Agent E11)*; die Abnahme
      `checks/e11_dx_start.py` startet die DX-Fassung mit `__COMPAT_LAYER=HIGHDPIAWARE`

### E12 · Hauptmenü nur mit Enter bedienbar [R] — behoben

Screenshot `docs/Menu noch Fehlerhaft.png`: `MainMenuScreen` wertete nur die Tastatur aus,
und Titel und Einträge standen in festen Pixeln — bei hoher Auflösung ein kleiner Fleck oben
in der Mitte, über einer Hintergrundgrafik mit eigenen, nur aufgemalten Schaltflächen.

- [x] Maus: Zeigen wählt, Klick startet; Tafel in der Bildmitte, für 1080 px entworfen und
      mit der Fensterhöhe skaliert, Hintergrund abgedunkelt; eigene Menüschrift (40 pt);
      „Spiel laden" grau, bis es das gibt *(Agent E12)*
- [x] Einstellungen und Pause (`MenuScreen`): die Klickfläche lag eine halbe Zeile unter
      dem Text *(Agent E12)*
- [x] Neue Hintergrundgrafik, erzeugt mit Qwen-Image (`tools/bilder`) — die alte enthielt
      fremde Logos (Age of Empires IV, Xbox Game Studios, Relic, MSN Games) *(Agent C6i)*

### Kein Fehler, nur zur Beruhigung

Die grünen Textfragmente am linken Bildrand der ersten beiden Screenshots waren
der **Visual-Studio-Editor hinter dem Spielfenster** — die sichtbare Zeile war
ein XML-Kommentar aus `Unit.cs` („…mindestens 1."). Kein Renderfehler.

---

# Block B — AoE.Core tatsächlich verwenden (der eigentliche Engpass) [X]

**Erledigt am 2026-09-23.** Das Spiel verwendet jetzt durchgehend `AoE.Core`;
die parallelen Implementierungen sind entfernt. Vorher lief in beiden Projekten
dasselbe Konzept doppelt — und die getestete Variante war die, die im Spiel
*nicht* lief:

| Konzept | vorher im Spiel | jetzt |
|---|---|---|
| Ressourcen | `Resource`-struct + `Dictionary` | `AoE.Core.Economy.ResourcePool` |
| Einheitenwerte | eigene Werttabelle | `UnitEntity` über `Data/CoreUnits.cs` |
| Schaden | `AttackPower` + Faktor 2 | `DamageCalculator` mit Angriffs-/Rüstungsklassen |
| Zustand | eigene `UnitState`-Enum | `AoE.Core.Entities.UnitState` |
| Wegfindung | Luftlinie | `AoE.Core.Pathfinding` (A*) |
| Sicht | `FogOfWar` (ungenutzt) | `AoE.Core.Map.VisibilitySystem` |

Gelöscht: `Data/Resource.cs`, `Data/FogOfWar.cs` (172 Zeilen), die Werttabelle in
`Data/Unit.cs` und die doppelte `UnitState`-Enum.

**Der Entwurf:** das Spiel *hält eine Referenz* auf die Core-Einheit
(`Unit.Core`) und reicht Kampfwerte, Lebenspunkte und Zustand durch. Rendering-State
(`Vector2 Position`, `IsSelected`, `Path`) bleibt im Spiel — Core hat bewusst keine
MonoGame-Abhängigkeit.

### B1 · `ResourcePool` verdrahten [X]

Kleinster Einstieg, weil der Typ isoliert ist und Tests hat.

- [x] `Player.Resources` → `AoE.Core.Economy.ResourcePool`
- [x] `Data/Resource.cs` entfernt — der struct war toter Code, genutzt wurde nur
      die verschachtelte `Type`-Enum (42 Stellen), jetzt `AoE.Core.Entities.Resource`
- [x] Ressourcenanzeige liest aus dem Pool
- [x] **Verhaltensänderung:** Startkapital kommt jetzt aus `ResourcePool`
      (200/200/100/**200**). Das Spiel begann vorher mit 100 Stein. Falls du die
      alten 100 willst, muss `ResourcePool.START_STONE` geändert werden.
      (angenommen 2026-10-23: 200 sind durch `GameSettingsTests` fixiert)

### B2 · `DamageCalculator` verdrahten [X]

- [x] `Unit.DamageAgainst()` und `Unit.Attack()` rechnen über `DamageCalculator`
- [x] Konter-Dreieck steckt jetzt in den Klassenboni statt im pauschalen Faktor 2
- [x] Abnahme: `tests/AoE.Tests/CounterTriangleTests.cs`, 5 Tests
- [x] Nebenbefund behoben: die Werttabelle deckte nur 8 der 17 Einheitentypen ab —
      die übrigen 9 kamen mit **0 Lebenspunkten** zur Welt. `CoreUnits.Create`
      bildet jetzt alle 17 ab.
- [x] Gegenstandslos (geprüft 2026-10-23): die Kampfschleife existiert — Einheiten
      greifen über `AttackUnit` an (Klickbefehl, K6-Verteidigung, Auto-Antwort,
      KI-Welle), Gebäude über `BuildingCombat.Hit`

### B3 · Einheitentypen vereinen [X]

Die größte Einzeländerung — hier zuerst einen Entwurf, dann Code.

- [x] Entschieden: **Referenz statt Vererbung** — `Unit.Core` hält die Core-Einheit,
      `Health`, `MaxHealth`, `AttackPower`, `Armor`, `AttackRange`, `MovementSpeed`
      und `State` werden durchgereicht
- [x] Doppelte `UnitState`-Enum entfernt; `Returning` und `Dead` sind dafür nach
      `AoE.Core` gewandert, weil das Spiel sie braucht und sie dort hingehören

### B4 · A* statt Luftlinie [X]

- [x] Luftlinie durch A* aus `AoE.Core.Pathfinding` ersetzt
- [x] `TileMap` spiegelt die Begehbarkeit in ein `MapGrid`; es wird nur
      aufgefrischt, wenn ein Gebäude gesetzt wurde (`InvalidateNavigation()`)
- [x] Abnahme: `tests/AoE.Tests/PathfindingTests.cs` — läuft um eine Mauer herum,
      und ein eingemauertes Ziel liefert sauber *keinen* Weg statt eines Absturzes

### B5 · Fog of War vereinen [X]

- [x] `Data/FogOfWar.cs` gelöscht, `AoE.Core.Map.VisibilitySystem` verdrahtet
- [x] **Fehler in AoE.Core gefunden und behoben:** `UpdateTileVisibility` setzte
      Kacheln nur auf `Visible` und stufte nie zurück. Einmal Gesehenes wäre für
      immer hell geblieben — der Zustand „erforscht, aber veraltet" kam damit
      *nie* vor. Aufgefallen ist es erst durch den Test.
- [x] Abnahme: `tests/AoE.Tests/FogOfWarTests.cs`, 3 Tests
- [x] Seit C7n aufgerufen: `RTSGameplayScreen` rechnet die Sicht viermal pro Sekunde
      und zeichnet den Nebel *(Agent C7n)*

### B6 · Gebäude auf `AoE.Core.Entities.Buildings` umstellen [X] — erledigt

Beim Aufräumen von Block B übrig geblieben: die `Building`-Klasse in
`TileMap.cs` führt eigene Werte (`MaxHealth = 1000`), während `AoE.Core`
mit `Buildings.cs` (419 Zeilen) und `BuildingEntity` eine eigene Fassung hat.
Dasselbe Muster wie B1–B5, nur für Gebäude.

- [x] `Building` auf `BuildingEntity` umstellen, analog zu `Unit.Core` — `Building.Core`,
      erzeugt von `CoreBuildings.Create`; die Lebenspunkte kommen von dort
- [x] `MapGrid.AddBuilding` nutzen, damit Gebäude Sicht und Wegfindung beeinflussen —
      `TileMap.AddBuilding` meldet das Gebäude an, `VisibilitySystem` zählt Gebäude
      als Sichtquelle (3 neue Tests); Gebäudekacheln sperrte die Wegfindung schon
      über `TileMap.IsWalkable`

---

# Block C — Gameplay (Spec-Reihenfolge, `docs/AgeOfEmpires.md` Kap. „Relevanz")

Die Spec priorisiert nach Spielgefühl, nicht nach Aufwand. C1 ist der Punkt, ohne den sich
nichts nach AoE anfühlt.

### C1 · Dorfbewohner-Loop [X] — höchste Priorität

laufen → sammeln → Traglast 10 → Abgabestelle → zurück → **automatisch fortsetzen**

- [x] Automatische Ressourcensuche und -sammlung — Linksklick auf eine Ressource (seit C8a);
      ist die Quelle erschöpft, sucht der Dorfbewohner im Umkreis von 8 Kacheln
      die nächste gleiche
- [x] Abgabe an nächstgelegene Stelle — Stadtzentrum, seit C5 auch Mühle,
      Holzfällerlager und Bergbaulager, sobald sie fertig gebaut sind
- [x] Automatischer Neustart derselben Ressource nach Abgabe
- [x] Leerlauf-Erkennung: untätig heißt Zustand Idle ohne Sammelauftrag; Zähler in
      der unteren Leiste, Taste „." *(Agent C1c)*
- [x] Startrohstoffe: je Spieler ein Steinbruch und eine Goldmine 7–10 Kacheln vom
      Stadtzentrum, zur Kartenmitte hin *(Agent C1r)*
- [x] Fischen: Schwärme an der Küste, 200 Nahrung; der Dorfbewohner stellt sich auf
      eine begehbare Nachbarkachel und fängt vom Ufer aus *(Agent C1f)*
- [ ] Offen: Sichtprüfung im laufenden Spiel — Holz, Stein und Nahrung (Schafe) sind
      auf den Screenshots vom 2026-09-30 und 2026-10-01 bestätigt, Fischen fehlt noch
- [x] Schickt man einen beladenen Dorfbewohner an eine andere Quelle derselben
      Ressource, behält er seine Traglast — wie in AoE *(Agent C1t)*

Aufbau: die Logik ist ein Zustandsautomat `GatherJob` in AoE.Core
(`Economy/GatherJob.cs`, 15 Tests); das Spiel übersetzt ihn über
`Data/TileMapGatherWorld.cs` auf die Kachelkarte. Vorher war Sammeln im Spiel
unerreichbar: kein Befehl setzte den Zustand `Gathering`, `Returning` hatte keine
Behandlung, alle Einheiten teilten sich einen Sammel-Timer, und abgeliefert wurden
nur 70 %.

### C2 · Bevölkerungslimit [R] — erledigt

- [x] Gemeinsame Obergrenze (default 200) für Wirtschaft **und** Armee — `Population.Capacity`
      zählt die Gebäude, jede Einheit belegt einen Platz *(Agent C2a, C2b)*
- [x] Haus = +5 Plätze, Kosten 25 Holz — Taste H, Linksklick, 2×2 Kacheln; seit C5 eine
      Baustelle mit 25 s Bauzeit, erst das fertige Haus zählt *(Agent C2c, C5b)*
- [x] Bei vollem Limit Produktion stoppen — mit sichtbarem UI-Hinweis: „Bev." rot, oben
      „Bevölkerungslimit erreicht" *(Agent C2b)*
- [x] Ausbildung im Stadtzentrum: Taste Q reiht einen Dorfbewohner ein (25 Nahrung, 25 s,
      bis zu 15 in der Warteschlange) *(Agent C2b)*

Achtung: die Spezifikation nennt 25 Nahrung je Dorfbewohner, im Original kostet er 50.
Übernommen ist der Wert der Spezifikation (`VillagerCost` in `RTSGameplayScreen`).

### C3 · Endliche Vorkommen [L]

Laut Spec Punkt 6: ohne das hat eine Partie kein natürliches Ende.

- [x] Abbau reduziert den Vorrat (`tile.ResourceAmount--`) statt zu regenerieren *(Agent C3)*
- [x] Erschöpfte Quelle verschwindet bzw. wird zu Normalgelände *(Agent C3)*
- [x] Folge davon geschlossen durch C1: der Dorfbewohner sucht die nächste gleiche
      Quelle, die erschöpfte Kachel wird zu Wiese

### C4 · Zeitalter als Gate [X]

- [x] Stadtzentrum: Upgrade nach Feudal-/Ritter-/Imperialzeit — Taste A oder „Zeit." in der
      Leiste; solange der Aufstieg läuft, bildet das Stadtzentrum nicht aus *(Agent C4b)*
- [x] Kosten 500N · 800N+200G · 1000N+800G, Dauer 130 / 160 / 190 s — `AgeRules` und
      `AgeProgress` in AoE.Core (`Economy/Ages.cs`, 46 Tests) *(Agent C4a)*
- [ ] Jedes Zeitalter schaltet Gebäude und Einheiten frei — die Regel steht
      (`AgeRules.RequiredAgeOf`, Baumenü und Tasten richten sich danach). Erstes
      Gebäude der Feudalzeit: **Wachturm** (Taste T, 50 Holz + 125 Stein, 80 s, sieht
      10 Kacheln weit) *(Agent C4c)*. Offen: weitere Gebäude und die Einheiten — die
      brauchen die zurückgestellte Kampfschleife. Stand 2026-10-23: alle Gebäude stehen nach
      Zeitalter im Baumenü (L2); offen sind die Einheiten - siehe F2, F14, F15
- [x] Gebäude sehen in jedem Zeitalter anders aus: ein Bildsatz je Zeitalter unter
      `Content/Gebaeude/<zeitalter>/`, gezeichnet im Zeitalter des Besitzers *(Agent C4g)*
- [x] Dorfbewohner kleiden sich nach dem Zeitalter ihres Besitzers: Stand- und Laufbilder je
      Zeitalter unter `Content/Einheiten/<zeitalter>/` *(Agent C4h)*
- [x] **C4l Laufbilder der Imperialzeit** (Hinweis des Nutzers, 2026-10-07): die
      Dorfbewohner der Imperialzeit laufen merkwürdig und brauchen neue Laufbilder.
      Genauer (2026-10-09): beim Gehen sind die Beine nicht mit dem Körper verbunden.
      Ausdrücklicher Wunsch: hier wirklich den High-Def-Builder verwenden.
      `Content/Einheiten/imperial/dorfbewohner_lauf1_*` und `_lauf2_*` neu erzeugen (Gruppe
      `einheiten_lauf`, wie bei C7v nur die Beine neu malen, Rumpf und Faust bleiben). Mit
      dem Standbild abgleichen: gleicher Zuschnitt (Feld „figur“ in `uebernehmen.ps1`), Füße
      auf derselben Höhe, keine Puffärmel oder Kragen, die zwischen den Bildern springen.
      Abnahme: Sichtprüfung im Spiel neben den Laufbildern der übrigen Zeitalter, dazu
      `c4h_dorfbewohner.py` *(erledigt 2026-10-09: Hose und Stiefel neu gemalt, Gehphasen aus C4m)*
- [x] **C4m Natürliche Gehbewegung für alle Figuren** (Wunsch des Nutzers, 2026-10-09): alle
      Beinbewegungen kontrollieren, hier mit maximalem Aufwand, damit Soldaten und
      Dorfbewohner natürlich gehen. Umfasst C4l. Betroffen: Dorfbewohner in allen vier
      Zeitaltern, Miliz, Bogenschütze und Späher samt Pferd (Gangart der vier Pferdebeine).
      Bisher besteht ein Schritt aus nur vier Phasen (`lauf1`, Stand, `lauf2`, Stand in
      `_villagerWalk` und `_unitWalk`); das wirkt hölzern. Zu prüfen und zu erneuern:
      - mehr Phasen je Doppelschritt (Aufsetzen, Abfedern, Durchschwingen, Abdruck je Bein),
        die Beine in jeder Phase sichtbar an der Hüfte, Füße auf derselben Bodenlinie,
        gegengleich schwingende Arme, leichtes Auf und Ab des Rumpfs
      - Schrittlänge passend zur Laufgeschwindigkeit, damit die Füße nicht über den Boden
        rutschen (`VillagerWalkPhase(motion.Walked)` taktet nach der gelaufenen Strecke)
      - gleicher Zuschnitt, gleiche Kleidung und Waffe in allen Phasen, nichts springt
      Erzeugen mit dem High-Def-Builder (Wunsch des Nutzers wie bei C4l). Abnahme: Fotoserie
      jeder Figur im Gehen (Render-Target in der Scratchpad-Kopie), Phasen nebeneinander und
      als Bewegung geprüft, dazu eine Pixelprüfung, dass Fußlinie und Zuschnitt über alle
      Phasen gleich bleiben; zuletzt Sichtprüfung durch den Nutzer *(erledigt 2026-10-09:
      `tools/bilder/gang.py`, acht Phasen je Figur, `c4m_gang.py`; Sichtprüfung durch den
      Nutzer offen, Zeitlupe in `docs/bilder/gang.gif`)*
- [x] **C4n Natürlicher Schwertschlag der Soldaten** (Wunsch des Nutzers, 2026-10-09): die
      Soldaten sollen ihre Schwerter natürlich schwingen, auch hier mit maximalem Aufwand in
      der Animation. Bisher ist die Waffe ins Bild der Miliz und des Spähers gemalt und
      bewegt sich beim Angriff gar nicht; nur das Werkzeug der Dorfbewohner schwingt
      (`SwingAngle`, als gedrehtes Einzelbild). Nötig ist ein eigener Schlagablauf je
      Soldat: Ausholen mit Gewichtsverlagerung, Hieb mit Hüft- und Schulterdrehung, Treffer
      im Takt von `BuildingCombat.RELOAD_SECONDS` (alle 2 s), Zurücknehmen in die Grundstellung;
      der Späher schlägt vom Pferd aus, das dabei ruhig steht. Mehrere Phasenbilder statt
      eines gedrehten Schwerts, Waffe fest in der Hand, Treffpunkt an der Gebäudekante.
      Erzeugen mit dem High-Def-Builder wie bei C4m, Abnahme ebenso: Fotoserie jeder Phase
      und als Bewegung, Treffer im Bild genau beim Abzug der Stärke, Sichtprüfung durch den
      Nutzer *(erledigt 2026-10-09 mit `tools/bilder/schlag.py`: Miliz-Hieb und Speerstoß des
      Spähers, `c4n_schlag.py`; offen: der Bogenschütze spannt beim Angriff noch nicht den Bogen;
      Sichtprüfung durch den Nutzer, Zeitlupe in `docs/bilder/schlag.gif`)*

### C5 · Bauen [X] — erledigt

- [x] Bauzeiten je Gebäude — Richtwerte aus AoE II, die Spezifikation nennt keine: Haus
      25 s, Mühle und Lager 35 s, Farm 15 s, Kaserne 50 s, Stadtzentrum 150 s *(Agent C5a)*
- [x] Bauplatz-Logik: Kollision, freie Fläche — `TileMap.CanPlaceBuilding`, dazu Nebel und
      Einheiten; seit C5b für jedes Gebäude des Baumenüs *(Agent C2c, C5b)*
- [x] Mehrere Arbeiter mit abnehmendem Ertrag — Formel aus AoE II: n Arbeiter bauen
      (n + 2) / 3-mal so schnell wie einer, vier also doppelt so schnell *(Agent C5a)*
- [x] Baumenü: H Haus, M Mühle, F Holzfällerlager, B Bergbaulager; ein Linksklick mit
      Dorfbewohnern auf eine eigene Baustelle schickt sie zum Mitbauen *(Agent C5b)*
- [x] Lager als Abgabestellen, sobald sie fertig sind; ihre Erbauer sammeln danach gleich
      die passende Ressource in der Nähe *(Agent C5b)*
- [x] Eigene Grafik für Baustelle (mit Fortschrittsbalken), Mühle, Holzfällerlager und
      Bergbaulager *(Agent C5c)*
- [x] Liegengebliebene Baustellen: wer ein Gebäude fertig hat und nichts zu sammeln
  bekommt, baut an der nächsten unfertigen eigenen Baustelle im Umkreis von 8 Kacheln
  weiter *(Agent C5d)*
- [ ] Offen: Ein beladener Dorfbewohner, den man bauen schickt, verliert seine Traglast —
  AoE behält sie
- [x] **C5f Farm** — Dorfbewohner wählen, Taste G (Getreide) drücken, einen freien
  3×3-Platz anklicken: 60 Holz, 9 Kacheln je 175 Nahrung, alle begehbar (wie ein
  Beerenbusch). Die Ernte geht an Mühle oder Stadtzentrum, nach der Ernte wächst jede
  Kachel in ~100 s wieder nach. Logik in `TileMap.PlantCrop` und `TileMap.RegrowCrop`;
  Abnahme als `farm`-Gruppe in `tools/spielablauf` *(2026-10-03)*

### C6 · HUD dreiteilig [R]

- [x] Ressourcenleiste oben: `[Holz] [Nahrung] [Gold] [Stein] [Bev. 37/45] « Feudalzeit »` *(erledigt, bestätigt 2026-10-16)*
- [x] Bevölkerung rot bei erreichtem Limit *(Agent C2b)*
- [x] Kommandoleiste unten: Aktionssymbole – Einheiteninfo – Minimap *(erledigt, bestätigt 2026-10-16)*
- [x] Befehlstasten mit Symbolen (Qwen-Image, `tools/bilder`); Name, Kürzel und Kosten
      nennt die Leiste, solange die Maus auf einer Taste steht *(Agent C6i)*
- [x] Leisten im Stoff des Zeitalters: rohe Holzbohlen, Eichenbohlen, Quadermauer, grüner
      Marmor mit Goldkante (`PanelAssets`, `DrawPanel`); dunkles Feld hinter dem Hilfetext
      *(Agent H1)*
- [x] Rohstoffsymbole oben als Bilder, doppelt so groß (`ResourceIcons`) *(Agent R1)*
- [x] Minimap: kleine Karte rechts unten in der Kommandoleiste, in derselben Ansicht wie
  die Spielkarte (zurzeit Draufsicht, Norden oben; Entscheidung 2026-10-03, statt
  der Raute aus dem AoE-II-HUD) — Farben nach dem Referenzbild `docs/overview.jpg`:
  Grün Land, Braun Wald, Blau Wasser, weiße Punkte eigene Einheiten, dunkler Rahmen.
  Feinde rot, Kameraausschnitt als Rechteck *(Agent C6m, C6d; bestätigt 2026-10-16)*

### C7 · Terrain-Rendering vervollständigen [R]

- [x] Nebel des Krieges: unerforscht schwarz, erforscht abgedunkelt, fremde Einheiten
      nur in Sicht; ein Klick in den Nebel ist ein Laufbefehl *(Agent C7n)*
- [x] Baustellen decken keinen Nebel auf, Sicht spendet erst das fertige Gebäude
      (`BuildingEntity.IsUnderConstruction`) *(Agent C7b)*
- [x] Bäume als prozedurale Pixel-Art — bestand schon (`BuildForestTexture`, `DrawTree`)
- [x] Beeren, Stein, Goldminen als Textur statt Farbfläche — bestand schon
      (`BuildBerryTexture`, `BuildMountainTexture`, `BuildGoldTexture`)
- [x] **Schatten** — Schlagschatten wie Sonnenschatten: jedes stehende Objekt wirft seine
      Silhouette nach rechts vorn, direkt vom Bodenkontakt aus, geschlossen, ohne Doppeltdunkel,
      kühl getönt; Bäume, Figuren und Tiere als Körper (`RTSGameplayScreen.Schatten.cs`, Gruppe
      `schatten`, `checks/c7_schatten.py`, Vorbild `errors/Schatten.jpg`) *(Agent C7sch3a–f, C7sch4, 2026-10-22)*
- [ ] Figuren und Grasbüschel im Schatten abdunkeln (sie liegen über dem Schattenbild)
      **Beleuchtung: bewusst nicht gemacht** — die Qwen-Bilder haben ihr Licht eingebrannt,
      eine eigene Richtungsschattierung oder ein Tag-Nacht-Ton würde dem widersprechen
      (wie in AoE 1/2); Ausnahme höchstens ein globaler Farbton, und der erst nach Sichtprüfung.
- [x] Stadtzentrum skaliert im Ganzen mit dem Zoom *(Agent E9)*
- [x] Gebäude als Sprites aus Qwen-Image (`tools/bilder`, freigestellt mit BiRefNet), Fahnen
      und Banner in Spielerfarbe; Baustellen und die Farm zeichnet weiter der Code *(Agent C6g)*
- [x] Gebäude bewegen sich: das Windrad der Mühle dreht sich (Qwen-Image hat die gemalten
      Flügel aus dem Mühlenbild entfernt, Gebaeude/muehle_ohne, das Flügelkreuz
      Gebaeude/muehle_fluegel dreht der Code um die Nabe), und die Fahnen auf Haus, Mühle,
      Wachturm und den Lagern wehen - das Tuch in Streifen, die eine Welle hebt und
      senkt (DrawWavingFlag, FlagWave) *(Agent C6a)*
- [x] **C6f Feuer in der Schmiede** — erledigt als A5 (2026-10-20, siehe oben), dazu Kaminrauch
      aus Haus und Schmiede, je Gebäude genau ein Kamin *(Agent A5)*. Ursprünglicher Hinweis
      (Nutzer, 2026-10-07): das Feuer der
      Schmiede ist nur ins Bild gemalt und steht still. Es soll flackern und glühen, wie die
      Mühle sich dreht und die Fahnen wehen. Die Feuerstelle je Bild messen (wie
      `DoorCenters`, `MillHubs`), für die Schmiede in Feudal-, Ritter- und Imperialzeit
      (`Content/Gebaeude/<zeitalter>/schmiede_*`). Darüber Flammen, Glut und Funken, entweder
      aus dem Code oder als Shader wie `Weizen.fx`, eventuell dazu etwas Rauch aus der Esse.
      Baustellen brennen nicht
- [x] Dorfbewohner als Sprite (Qwen-Image) mit Bewegung aus dem Code: wippt beim Gehen, holt
      beim Sammeln und Bauen aus, atmet im Stehen, blickt in Laufrichtung, Schatten und
      Traglast-Bündel *(Agent C6v)*
- [x] Dorfbewohner gehen: zwei Laufbilder je Spielerfarbe (Einheiten/dorfbewohner_lauf1,
      _lauf2), für die Qwen-Image nur die Beine neu gemalt hat - Rumpf und Faust bleiben, das
      Werkzeug sitzt weiter richtig; im Takt des Wippens Schritt, Stand, Gegenschritt,
      Stand (VillagerWalkPhase) *(Agent C7v)*
- [x] Werkzeuge als eigene Sprites in der Faust: Axt, Spitzhacke, Hammer, Sichel, Hacke und
      Angel je nach Arbeit; beim Arbeiten holt das Werkzeug aus und schlägt zu, die Figur
      steht still. Die Hacke hat Qwen-Image per Inpainting aus dem Dorfbewohner-Bild
      entfernt *(Agent C6t)*
- [x] Gras aus einem großen, kachelbar gemachten Grasbild (Qwen-Image), vier Bildpixel je
      Welteinheit, wiederholt alle acht Kacheln; Schaf und Beerenbusch auf durchsichtigem
      Grund darüber; Wald mit fünf Baumarten als Sprites mit Stamm statt runder
      Kronen *(Agent C7g)*
- [x] Sand und Wasser aus kachelbaren Bodenbildern (Qwen-Image), das Wasser in zwei
      gegeneinander treibenden Lagen; Stein und Gold als freigestellte Haufen auf Gras,
      zwei Varianten je Rohstoff; Gras statt dunkler Kacheln unter den Bäumen; der Boden
      in einem eigenen Durchgang mit wiederholender Abtastung (`DrawGround`) *(Agent C7r)*
- [x] Felder aus Acker und Weizen statt der gezeichneten Farmtextur: beide kachelbar
      (Boden/acker, Boden/weizen), die Kante des Felds als dunkler Erdstreifen, und der
      Weizen wächst sichtbar beim Nachwachsen (WheatLook aus Vorrat und FarmRegrow);
      FARM_FOOD und FARM_REGROW_SECONDS als Konstanten in TileMap *(C7f)*
- [x] Farm als ein Bild über das ganze Feld: Weizenreihen mit Holzzaun (Felder/weizen) und
      dasselbe Feld abgeerntet (Felder/acker, per Rechteckmaske aus dem Weizenbild
      ausgebessert, damit Reihen und Zaun deckungsgleich bleiben); jede Kachel zeigt ihren
      Teil (FarmCol, FarmRow, FieldPart), der Zaun ersetzt die gezeichnete Feldkante *(Agent C7h)*
- [x] Schafe und Rehe als freigestellte Sprites (Tiere/, je zwei Varianten) in der
      Zeilenschicht; jedes Tier mit eigenem Wandertakt (WildAnimal), einem sichtbaren
      Schritt von Kachel zu Kachel, Blickrichtung und Schatten *(Agent C7t)*
- [x] Tiere gehen: je Tier zwei Laufbilder (Tiere/<name>_lauf1, _lauf2), für die Qwen-Image
      nur die Beine neu gemalt hat; uebernehmen.ps1 schneidet alle Bilder einer Figur auf
      dasselbe Rechteck (Feld "figur"), und solange ein Schritt läuft, wechseln Schritt,
      Stand, Gegenschritt, Stand (WalkPhase) *(Agent C7u, C7w)*
- [x] Geschlachtete Tiere: sobald ein Dorfbewohner an einem Schaf oder Reh sammelt, ist es
      geschlachtet (WildAnimal.Slaughtered) - es zeigt nur noch sein Fleisch
      (Tiere/fleisch_schaf, fleisch_reh) und bleibt liegen, auch wenn der Dorfbewohner
      abliefert oder abgezogen wird *(Agent C7s)*
- [x] Wald als Blätterdach: dunkler Boden als Kachel, Baumkronen als eigene Figuren
      über Kachelgrenzen hinweg *(Agent G1, G3)*
- [x] Wasser: zwei überlagerte Wellen in drei Varianten, festes Rauschen ohne Flimmern,
      Uferlinie mit Schaumstrich *(Agent G2, G4)*
- [x] Boden aus einem Shader: weiche Ufer und Strände, Wassertiefe, Wellen, Schaum und
      Fische unter der Oberfläche, Gras mit Farbschwankungen, Trampelpfade *(Agent G5)*
- [x] Fische, die man als Fische erkennt: Körper, gegabelte Schwanzflosse, Brustflossen
      und Schwanzschlag, jeder auf seiner eigenen Bahn, mit Schatten auf dem Grund und
      Ringen an der Oberfläche (`FishPath`, `FishMask`, `FishRing` in Boden.fx) *(Agent G6)*
- [x] Weizen im Wind: die Ähren neigen sich, Böen laufen als helle Bänder über die Felder,
      der Zaun steht still (`Content/Effects/Weizen.fx`, `WheatWind`, `DrawWheat`)
      *(Agent G7, G7f)*; die Felder zeigen ihr Bild ohne den hellen Grasrand außerhalb
      des Zauns (`FieldPart`) *(Agent G8)*
- [x] Bäume im Wind: jeder Baum wiegt sich, der Stammfuß steht, die Krone schwingt aus -
      in denselben Böen wie der Weizen (`Wind.Gust`, `Wind.TreeSway`, `Wind.SwayStrips`;
      Gruppe `wind` in `tools/spielablauf`) *(Agent G9)*
- [x] Natürlicheres Gehen: Laufbilder und Wippen nach der gelaufenen Strecke statt nach der
      Uhr (keine rutschenden Füße), leichte Vorlage statt Kippeln von Seite zu Seite,
      Anfahren und Abbremsen, gerade Wege über freies Land statt Kachel-Zickzack
      (`Gait`, `TileMap.IsSegmentWalkable`, `Unit.Pace`); Schafe und Wild gleiten weich von
      Kachel zu Kachel und wippen nur, solange sie Fahrt haben. Gruppen `gang` und `gehen`
      in `tools/spielablauf` *(Agent H1, H2, H3)*
- [x] Blickrichtung in Seitenansicht: Dorfbewohner blicken zur Seite, in die sie gehen - fast
      senkrecht zur Seite ihres Ziels -, bei der Arbeit zu Baum, Stein, Gold oder Baustelle,
      und stehen dafür bevorzugt seitlich daneben statt darüber, darunter oder mitten im
      Haufen (`Gait.FacingLeft`, `StandCell`, `SiteStandCell`); Schafe und Wild machen kaum
      rein senkrechte Schritte (`WanderStep`). Gruppe `blick` in `tools/spielablauf` *(Agent J)*
- [x] Ein Klick ins Schwarze wirkt immer: Laufbefehle planen nur mit dem, was der Spieler weiß
      (`TileMap.FindPathKnown`, nie gesehene Kacheln gelten als begehbar) - vorher blieb die
      Einheit stehen, wenn darunter Wasser oder ein fremdes Gebäude lag, und verriet es so.
      Stößt sie unterwegs auf ein Hindernis, plant sie neu, statt es zu betreten; ist das Ziel
      gesperrt, hält sie so nah wie möglich. Gruppe `dunkel` in `tools/spielablauf` *(Agent K)*
- [x] Bäume mit offener Krone in acht Arten, jeder Baum einzeln nach seinem Stammfuß in der
      Tiefenschicht, zwei je Waldkachel, Höhe je Art, Laub- und Nadelbäume in Hainen
      (`TreeAssets`, `TreeSpot`, `DrawTree`) *(Agent T1a, T1b)*
- [x] Gras feiner: vier neue Sorten mit feinen Halmen, im Shader mit eigenem Maßstab
      (`GRASS_TEXELS`, `GrassScale`) *(Agent G11)*
- [x] Wiese in drei Höhen: kurzes Kleegras, ungemähte Wiese, hohes und hohes trockenes Gras,
      Blumen und ausgedörrte Erde (`Meadow`, `TallGrassAt`); im hohen Gras stehende Büschel, in
      denen Figuren bis zur Hüfte stecken (`DrawGrassTuft`, `DrawGrassAroundFeet`) *(Agent G12, G13)*
- [x] Beerenbüsche als Sprites in drei Arten statt der gezeichneten Kachel (`DrawBerryBush`)
      *(Agent G13)*
- [x] Boden im Nebel: Lebendbild und Grasbüschel zeigen den zuletzt gesehenen Stand - ein
      unsichtbarer Gegner, sein Weg oder ein Tier ändert dort nichts, bis wieder jemand
      hinsieht (`UpdateGroundMemory`, `SeenTallGrassAt`; Gruppe `nebelboden`) *(Agent G14)*

### C10 · Kamera [R]

- [x] Zoomen mit dem Mausrad, **auf den Cursor zu** statt auf die Bildmitte
      (RTSGameplayScreen, multiplikativer Schritt 1,12; Grenzen MIN_ZOOM 0,5 / MAX_ZOOM 2,0
      bis 1080 px Fensterhöhe, darüber wachsen sie und der Startzoom mit *(Agent C10z)*)
- [x] Der Zoom folgt der Fensterhöhe, der Ausschnitt bleibt gleich groß — vorher begann das
      Spiel mitunter mit Zoom 1 statt 1,25, wenn das Fenster seine Größe erst nach dem
      Laden bekam *(Agent C10s)*
- [x] Falle umgangen: ``ScrollWheelValue`` zählt seit Programmstart kumuliert —
      ohne Startwert springt der erste Frame auf Maximalzoom
- [x] Kamera an den Kartenrand geklemmt (`ClampCamera()`) — vorher zeigte der
      Startausschnitt überwiegend Fläche außerhalb der Karte, siehe Screenshot
      vom 2026-09-23 in `docs/`
- [x] *Gegenstandslos seit C11r und den Kartengrößen vom 2026-10-23 (Standard 90×90 bis
      World 181×181, im Seitenverhältnis des Bildschirms):*
      **Offene Entwurfsfrage:** die Karte ist 64×64 Kacheln à 32 px = 2048 px,
      ein typisches Fenster ist breiter. Bei Zoom 1 passt die ganze Karte ins
      Bild und wird jetzt zentriert — links und rechts bleibt Rand. Entweder
      größere Karte, oder MIN_ZOOM dynamisch so setzen, dass die Karte das
      Fenster immer füllt (schließt dann aber die Gesamtübersicht aus)
- [x] **C11r Rechteckige Karte** (Hinweis des Nutzers, 2026-10-07) — erledigt, bestätigt 2026-10-16:
  die Karte hat Breite und Höhe je Kartengröße im Seitenverhältnis des Bildschirms bei
  gleicher Fläche wie die quadratische Referenz (`MapSizes.Dimensions`); Startplätze,
  Kartengenerator, Minimap und Kamera funktionieren damit. Abnahme: `tools/kartenpruefung -- groessen`,
  `tools/spielablauf -- kartengrößen`
- [x] Kantenscrollen mit der Maus, 8 Pixel Randstreifen *(Agent C10)*
- [x] Karte mit gedrückter linker Maustaste ziehen, ab 6 Pixeln Weg *(Agent C8a)*

### C8 · Auswahl & Steuerung [R]

- [x] Selektion zeigt HP/Status — für eine einzeln gewählte Einheit: Name, LP und
      bei Dorfbewohnern die Traglast *(Agent C1c)*
- [x] Befehl → Bewegung oder Sammeln — seit C8a per kurzem Linksklick, einmal pro Klick
- [x] Lasso-Auswahl per Mauszug — seit C8a mit der rechten Taste (bestand schon als Rechteck)
- [x] Maussteuerung auf Wunsch des Nutzers umgestellt: rechts markieren, links ziehen
      verschiebt die Karte, kurzer Linksklick befiehlt *(Agent C8a)*
- [x] Ein Linksklick auf eine eigene Einheit wählt sie aus, statt sie wegzuschicken —
      vorher zog ein Klick zum Auswählen einen Bauarbeiter vom Bau ab *(Agent C8b)*
- [x] Befehlstasten und Minimap reagieren auf Klicks — vorher kam kein Klick in die
      untere Leiste an. Bautasten nur, solange ein Dorfbewohner ausgewählt ist; Q und
      „." immer *(Agent C8c)*
- [x] Befehlstasten so breit wie ihr Name, der Name sitzt in der Taste — „Bergbaulager" und
      „Untätig" liefen in die Nachbartaste, alle Namen unten aus der Taste *(Agent C8d)*

### C9 · Basis-KI [X]

- [x] Einheit sucht nächste Ressourcenquelle und sammelt - Dorfbewohner setzen selbst fort
      (C1), die Wirtschafts-KI verteilt ihre Sammler (`EconomyAi`, K3-K9; geprüft 2026-10-23)

### C12 · Wege: Trampelpfade werden beim Zeitaufstieg besser [R]

Konzept (Korrektur des Nutzers): keine manuellen Straßen. Die Trampelpfade der
Dunklen Zeit werden beim Aufstieg automatisch zu Wegen, mit jeder Zeit besser,
und Einheiten laufen darauf 20 % schneller.

- [x] `Tile.RoadLevel` (0–3) statt `IsRoad`/`RoadProgress`; `TileMap.LevelOfAge`
  (Dunkel 0, Feudal 1, Ritter 2, Imperial 3) und `TileMap.UpgradeRoads(level)`:
  alle vorhandenen Tritte (`Wear > 0`) und früheren Stufen steigen auf, nichts fällt ab
- [x] Neue Tritte (je Kachel-Betritt in `StepAlongPath`, `TileMap.Trample`)
  entstehen ab der Feudalzeit direkt auf der erreichten Stufe
- [x] 20 % Laufbonus auf Kacheln mit `RoadLevel >= 1` (`StepAlongPath`), in der
  Dunklen Zeit (Stufe 0) gleich schnell wie die Wiese
- [x] Bildschirm: `UpdateAges` ruft beim Aufstieg `UpgradeRoads` auf (beide Spieler)
- [x] Drei prozedurale 32×32-Wegetexturen je Stufe (Feldweg mit Kiesel, befestigt mit
  festem Rand, Koppelpflaster auf Mörtel), optional `Boden/wege_feld`,
  `Boden/wege_befestigt`, `Boden/wege_pflaster`; Bodendurchlauf wählt nach `RoadLevel`
- [x] Weg-Stufe in Spielstand (`TileSave.RoadLevel`, Mapper beide Wege)
- [x] Abnahme: Gruppe `strassen` in `tools/spielablauf` — Läufer auf drei parallelen
  11er-Reihen: Dunkle Zeit gleich schnell (10,1/10,0 s), nach Aufstieg auf die
  Feudalzeit der Pfad ~20 % schneller (8,4 s), neue Tritte ab Feudal sofort Stufe 1,
  Stufen steigen 1 → 2 → 3; dazu 6 neue Tests in `tests/AoE.Tests/FeldwegeTests.cs`
- [x] Aufräumen: `BuildingType.Road`, Taste D, `Unit.RoadCell`,
  `TileMap.StartRoad/TickRoad/ActiveRoads/IsActiveRoad`, `MovementCost`-A*-Kosten und
  das kachelweise Straßenbauen sind wieder entfernt
- [x] Seit C16: die Wege kommen aus dem Bodenshader mit Qwen-Image-Bildern je Zeitalter
  (`Boden/weg_feudal`, `weg_ritter`, `weg_imperial`); die prozeduralen 32×32-Bilder sind nur
  noch Ersatz, und Gebäude bekommen ab der Feudalzeit ihren Weg selbst (siehe C16)

### C13 · Dorfkern, Kaserne, Mauern und Krieger (Feudalzeit) [X]

- [ ] **Dorfkern** ab der Feudalzeit neu baubar: ein zweiter (weiteres) Dorfzentrum,
  in dem Dorfbewohner — also auch Krieger — ausgebildet werden; **teuer** wie im AoE II:
  400 Holz, Bauzeit 150 s (Richtwerte sind bereits in AoE-II-Tabelle eingeplant)
  *(Agent C5a)*. `AgeRules.RequiredAgeOf`, Baumenü, Taste, eigene Grafik je Zeitalter
  wie Wachturm. Platz wie jedes andere Gebäude (`TileMap.CanPlaceBuilding`).
  Stand L2: ein weiteres Stadtzentrum ist wie in AoE II ab der Ritterzeit baubar (Taste Z,
  275 Holz und 100 Stein); früher und teurer wie oben beschrieben ist noch offen
- [x] **Kaserne** baubar - wie in AoE II und `AgeRules` schon ab der Dunklen Zeit, nicht
  erst ab der Feudalzeit: Taste K in der zweiten Tastenreihe, eigene Grafik je Zeitalter unter
  `Content/Gebaeude/<zeitalter>/`, Bauzeit 50 s *(Agent C5a, L1, L2)*
- [x] Dorfkerne und Kasernen sind wie das Start-Stadtzentrum auswählbar (Klick) und
  bilden Dorfbewohner aus. Stand B1/P1: jedes eigene Stadtzentrum ist auswählbar und bildet
  Dorfbewohner aus, die Kaserne die Miliz (gegenstandslos geprüft 2026-10-23:
  `Products` bildet je Stadtzentrum Dorfbewohner aus, Kaserne Miliz)
- [ ] **Mauern** ab der Feudalzeit baubar: `StoneWall` (Bau `PalisadeWall` ist im
  `BuildingType`-Enum schon da, aber nicht verdrahtet), mit **Stein** kachelweise bauen
  wie Straßen (C12: `AgeRules.RequiredAgeOf`, Baumenü, Taste). Mauern sind für
  **jeden** unpassierbar — Dorf- wie Feindbewohner laufen nur drum herum.
  Stand L2: Palisadenmauer (Taste P, ab der Dunklen Zeit, 2 Holz) und Steinmauer (W, ab der
  Feudalzeit, 5 Stein) stehen im Baumenü, je Kachel ein Stück; nach einem Stück bleibt der
  Setzmodus an. Offen ist die Abnahme `mauern` (Umlaufen, Abreißen)
  — Regel Teil erledigt (geprüft 2026-10-23: beide Typen im Baumenü, Kosten und
  Zeitalter in `AgeRules`/`Construction`; Abnahme bleibt den beiden Kästen darunter
  vorbehalten)
- [ ] Mauer ist zerstörbare Struktur (wie Gebäude HP aus dem `BuildingType`-Werten):
  nur ein angreifender Feind, der ein Stück Mauer **zerstört**, kommt durch; nach
  Zerstörung ist die Kachel wieder begehbar
- [ ] Abbauen eigener Mauern: ein eigener Dorfbewohner kann (wie bei Gebäuden)
  ein eigenes Mauerstück **zerstören** — Taste/Befehl auf das Mauerstück, dann
  wird es Stück für Stück abgerissen und die Kachel ist wieder frei; die eigene
  Mauer ist danach für niemanden mehr eine Barriere. Abnahme in `tools/spielablauf`,
  Gruppe `mauern` (bauen, Feind läuft an → muss umlaufen; eigener Dorfbewohner
  reißt ein Stück ab → die Lücke ist für beide Seiten frei durchgängig)
- [x] Ausgebildete Dorfbewohner stehen **neben dem ausgebildeten Gebäude**, nicht auf
  ihm - `SpawnCell` in `UpdateTraining` (geprüft 2026-10-23)
- [ ] **Krieger** als neue Einheit, ab dem **Feudalzeitalter** in Dorfzentrums/Kern
  auszubildbar (Kaserne optional):
  - können nichts abbauen/sammeln (reine Kämpfer)
  - kämpfen besser als Dorfbewohner (`DamageCalculator`/Stats in AoE.Core),
    Ausbildung teurer als ein Dorfbewohner
  - eigenes Sprite (Stand + Lauf), Färbung wie Dorfbewohner
  - zählt gegen das Bevölkerungslimit (C2)
  - Abnahme: `krieger`-Gruppe in `tools/spielablauf` — zweiter Dorfkern bauen,
    Krieger bilden, stehen neben dem Dorfzentrum, kämpfen stärker als ein Dorfbewohner

### C14 · Gebäude auswählen, angreifen, ausbilden und forschen [X]

Wunsch des Nutzers (2026-10-06): ein Gebäude auswählen, dort Dinge herstellen, seinen Status
sehen; unter Angriff sinkt seine Stärke. Gewählter Umfang: die bestehende Ausbildung ans
Gebäude, erste Soldaten, Forschungen; angreifen nur eigene Einheiten per Befehl.

- [x] Gebäude auswählen: Rahmen, Lebensbalken, Status in der Leiste; Q und A am ausgewählten
      Stadtzentrum *(Agent B1)*
- [x] Gebäude angreifen: eigene Einheiten auf Befehl, Schaden je Schlag nach `BuildingCombat`
      in AoE.Core, Zerstörung gibt die Kacheln frei *(Agent K1, K2)*
- [x] Soldaten: Kaserne Miliz, Schießstand Bogenschütze, Stall Späher, je Taste Q, Kosten und
      Zeiten nach AoE II (`Products`) *(Agent P1)*
- [x] **P2 Forschungen** — Webstuhl (Stadtzentrum, W), Pferdekummet (Mühle), Doppelaxt
      (Holzfällerlager), Goldbergbau (Bergbaulager), Schmiedekunst, Befiederte Pfeile und
      Schuppenpanzer (Schmiede, Q W E), Maurerkunst (Universität); Regeln und Wirkung in
      AoE.Core (`Economy/Research.cs`), Tasten nach `Researches` *(Agent P2a, P2b)*
- [x] Die KI greift Gebäude an - ihre Welle zieht auf das nächste sichtbare feindliche
      Gebäude (`EconomyAi.Raid`, K9; geprüft 2026-10-23)

### C15 · Reparatur: beschädigte Gebäude wiederherstellen [R]

Wunsch des Nutzers (2026-10-16): „Angegriffene gebäude sollten repariert werden können.
Wenn sie zBs zu 50% angeschlagen sind müssen auch nur 50% der Rohstoffe verwendet werden
um sie wieder herzustellen.“

- [x] Kosten anteilig zum fehlenden Schadensvolumen: `BuildingRules.RepairCostOf`
  (Baupreis × fehlender Anteil, je Rohstoff mindestens 1; unverletzt = 0)
- [x] Dauer anteilig: `BuildingRules.RepairSecondsOf` (Bauzeit × fehlender Anteil)
- [x] `AoE.Core.Economy.Repair` — Auftrag mit Sekunden, fehlenden LP und Fortschritt,
  SpeedFactor(n) wie am Bau; `ToState`/`FromState` für den Spielstand
- [x] `Building.Repair` (Data), `BuildingSave.Repair`, `SaveGameMapper` beide Wege
- [x] Befehl: Linksklick auf ein eigenes, beschädigtes, fertiges Gebäude mit
  ausgewählten Dorfbewohnern schickt sie zur Reparatur; Kosten einmalig vor dem Start,
  Dazukommende frei; ohne Arbeiter steht der Auftrag still
- [x] `UpdateRepair` im Tick; fertig bei voller Standfestigkeit, Arbeiter weiter oder untätig
- [x] Zustandsmaschine: Ankunft und `Building`-Zweig auch für `IsComplete`-Gebäude
  mit laufender Reparatur (vorher: Arbeiter wurden sofort wieder abgewiesen)
- [x] Leiste zeigt „Reparatur p %"; Meldungen für Auftrag, Kosten und Fehlbeträge
- [x] Abnahme: `reparatur` in `tools/spielablauf` — 3 Zufallskarten grün: 50 %
  → 13 Holz und 12,5 s (1 Arbeiter), 9,6 s (2 Arbeiter), unverletzt nichts
  (geprüft 2026-10-23: Gruppe erneut ausgeführt, 3 Karten grün)

### C16 · Wege von Gebäuden und Wegbilder je Zeitalter [R]

Wunsch des Nutzers (2026-10-16): Trampelpfad in der Dunklen Zeit, danach Pflasterstraße
(Stein, Zement), dann Erde, Schlamm und Kies, am Ende verdichteter Schotter - als Bilder
in hoher Qualität; ab der zweiten Epoche führen von den Häusern automatisch Wege weg.

- [x] Wegbilder aus Qwen-Image (Gruppe `wege`): `Boden/weg_feudal` (Seed 5801, 664 px,
  `"kachelbar": "naht"`), `Boden/weg_ritter` (5781), `Boden/weg_imperial` (5761)
- [x] `tools/bilder/naht.py`: nahtlos kachelbar per Image Quilting, Schnitt in den Fugen
- [x] Bodenshader: `RoadSurface`, `SoilCover`, `RoadTexture`/`RoadOn`/`RoadScale`; Wege
  ausgefranst statt als Kachelquadrate, schärferer Rand als ein Trampelpfad *(Agent W1a, W1b)*
- [x] Neue Bildnamen, Ersatzbilder in der Reihenfolge der Zeitalter ohne Gitterrand *(Agent W1c)*
- [x] GL-Fassung zeigte eine schwarze Spielfläche (Sandbild an zwei Samplern, danach Nebel) -
  immer ein echtes Wegbild binden *(Agent W1d)*; eigentliche Ursache und allgemeine Abhilfe
  in C16b: `ReleaseTextureUnits` nach jedem eigenen Shader-Durchgang *(Agent W3c)*
- [x] C16b: Wege als Linien in eigenem Shader `Effects/Wege.fx` statt Flecken im Bodenshader,
  je Zeitalter Pflaster mit Randsteinen, Erdweg mit Fahrspuren, gewölbter Schotter *(Agent W3c, W3d)*
- [x] C16b: Wegkarte mit Nebel-Gedächtnis, schräge Lücken aufgefüllt (`RoadDrawnAt`,
  `RoadDrawData`) *(Agent W3b)*; Weg erst ab sechs Tritten (`ROAD_WEAR_MIN`) *(Agent W3a)*
- [x] `TileMap.CanCarryRoad`, `TileMap.ConnectBuilding` (höchstens `ROAD_CONNECT_MAX_TILES`
  = 30 Kacheln, seit C16c ohne Höchstlänge) *(Agent W2a, W2a2)*
- [x] Anschluss beim Fertigbau ab der Feudalzeit des Besitzers und beim Aufstieg für alle
  vorhandenen Gebäude; Mauern ohne Weg *(Agent W2b)*
- [x] `CurrentRoadLevel` nach dem Laden aus den Zeitaltern (vorher 0 - Lücke aus C12) *(Agent W2a)*
- [x] C16c: Wege von allen Gebäuden bis ans Stadtzentrum, ohne Höchstlänge; vorhandene Wege
  mitbenutzt (`ROAD_NEW_TILE_COST`), schräg auf das Zentrum zu; Stadtzentrum ohne Weg *(Agent W4)*
- [x] Abnahme: 13 neue `FeldwegeTests`, Gruppe `gebaeudewege`, `checks/c16_wegbild.py`, Fotos
- [ ] Sichtprüfung durch den Nutzer im echten Spiel (Maßstab der Steine, Helligkeit, Wegbreite)

---

# Block F — Lücken gegenüber `docs/AgeOfEmpires.md` (Abgleich 2026-10-23)

Kapitel für Kapitel gegen den **Code** abgeglichen (nicht gegen frühere Doku): was die Spec
beschreibt und im Spiel fehlt oder nur als Hülle existiert. Reihenfolge = Priorität fürs
Spielgefühl - zuerst, was schon baubare Gebäude und vorhandene Tasten mit Sinn füllt.

**Schon da und hier nicht aufgeführt:** Dorfbewohner-Loop mit Traglast, Abgabestellen und
Leerlauf-Taste (`.`); vier Ressourcen, Gold und Stein endlich; Bevölkerungslimit mit Häusern
(100/200/400 wählbar), Produktion stoppt am Limit; vier Zeitalter mit Kosten und Dauer nach
AoE II; alle 19 Gebäudetypen baubar (L1/L2); Bauen mit abnehmendem Ertrag `(n + 2) / 3`;
Reparatur; Schadensformel mit Angriffs- und Rüstungsklassen (`DamageCalculator`); Nebel mit
drei Zuständen und Boden-Gedächtnis (G14); A*-Wegfindung, Verband verteilt sich ums Ziel;
dreigeteiltes HUD mit Minimap; faire Startressourcen je Spieler (`PlaceStartResources`);
Wirtschafts-KI mit Angriffswellen auf sichtbare Gebäude (K9).

### F1 · Türme, Stadtzentrum und Burg schießen [X] — umgesetzt 2026-10-23 (oben)

Stand: Kein Gebäude schießt. Der Wachturm (50 Holz + 125 Stein) bringt nur Sicht, das
Stadtzentrum ruft bei Angriff nur Soldaten herbei (K6, `DefendTownCenters`), die Burg tut nichts.

- [x] Pfeilangriff für Wachturm, Stadtzentrum und Burg: Reichweite, Takt, Schaden über
      `DamageCalculator` (Fernkampf gegen Fernkampf-Rüstung), Ziel = nächster sichtbarer Feind
- [x] Pfeile mit der Flugbahn aus A3 (`MaybeLaunchArrow`) zeichnen, Geräusch wie beim Bogen
- [x] Befiederte Pfeile und Maurerkunst wirken mit; KI greift Türme gezielt an oder meidet sie
      (gemieden: `EnemyInfo.IsArmed`; die Welle zieht auf bewehrte nur, wenn nichts anderes sichtbar ist)
- [x] Abnahme: neue Gruppe in `tools/spielablauf` (Feind im Radius nimmt Schaden, außerhalb nicht)
      — Gruppe `beschuss`

### F2 · Konter-Einheiten: Speerkämpfer, Plänkler, Ritter [X]

Stand: ausbildbar sind nur Dorfbewohner, Miliz, Bogenschütze und Späher (`Products`).
`UnitType` kennt SpearMan, Skirmisher, Cavalry, CamelRider, CavalryArcher u. a., aber ohne
Ausbildung und ohne Bilder. Ohne sie läuft das Konter-Dreieck der Spec ins Leere, und die
goldfreien Einheiten fürs Endspiel fehlen.

- [x] Werte und Boni in AoE.Core - bleiben, wie der Nutzer sie 2026-10-18 abgestimmt hat (Ritter
      120 LP / 12 Angriff, Speer +10 gegen Reiter: ein Ritter schlägt einen Speerkämpfer allein,
      drei Speere fällen ihn; Plänkler +3 gegen und +3 Rüstung gegen Bogenschützen), nicht die
      Richtwerte der Spec (Speer +15, Ritter 100/10, 2/2 Rüstung) *(`CounterTriangleTests`)*
- [x] Ausbildung mit Taste W: Kaserne Speerkämpfer (35 Nahrung + 25 Holz, 22 s, Feudal), Schießstand
      Plänkler (25 Nahrung + 35 Holz, 22 s, Feudal), Stall Ritter (60 Nahrung + 75 Gold, 30 s,
      Ritterzeit); Bilder in `SoldierSprites` (Ritter 1,4), Symbole in `NameIcons`
      *(2026-12-17: Aufgabe KO1 der lokalen KI, `qwen4:35b-a3b-mlx-8bit`, 94 s; Spielablauf `konter`)*
- [x] Bilder je Spielerfarbe und Zeitalter: Stand, Lauf, Schlag (Qwen-Image, `tools/bilder`, Seitenansicht)
      — `Einheiten/speerkaempfer`, `plaenkler`, `ritter` (je Stand + 8 Lauf, Speer und Ritter + 8 Schlag);
      ein Aussehen je Einheit wie bei Miliz und Bogenschütze; Wurfbilder des Plänklers seit 2026-12-18.
      Seit 2026-12-17 in `SoldierSprites` (Maßstab Ritter 1,4)
- [ ] KI stellt ihre Wellen nach dem zusammen, was sie vom Gegner sieht
- [ ] Bewegungen des Plänklers im Kampf anpassen (Hinweis des Nutzers 2026-12-17; was genau nicht
      stimmt, ist noch nicht beschrieben - vor der Arbeit nachfragen). Zur Lage: seit 2026-12-18 holt er
      beim Wurf aus (`plaenkler_schlag1` bis `8`, ebenso der Elite-Plänkler) - ob der Hinweis damit
      erledigt ist, entscheidet der Nutzer
- [x] Abnahme: Gruppe `konter` in `tools/spielablauf` - Plänkler schlägt Bogenschützen, Ritter schlägt
      Bogenschützen und Miliz, Speer trifft Reiter am härtesten, drei Speere fällen einen Ritter.
      „Miliz schlägt Speer“ ist mit den Werten von 2026-10-18 knapp (12 gegen 14 Schläge) und
      deshalb nicht verlangt
- [x] KI bildet Speerkämpfer, Plänkler und Ritter aus: jeder Ausbildungswunsch der `EconomyAi` geht über
      `CounterChoice.For` - gegen gesehene Reiter (mindestens 2 und ein Drittel des zuletzt gesehenen Heers)
      ab der Feudalzeit Speerkämpfer statt Miliz, gegen Schützen ebenso Plänkler statt Bogenschütze, ab der
      Ritterzeit Ritter statt Späher, wenn 60 Nahrung und 75 Gold da sind; `AiBridge` kennt `UnitKind.Skirmisher`
      und `Knight` *(2026-12-17: Aufgaben KI1 und KI2 der lokalen KI, `qwen4:35b-a3b-mlx-8bit`; `CounterChoiceTests`,
      `KonterKiTests`, Spielablauf `konterki`)*

### F3 · Aufstieg braucht zwei Gebäude des laufenden Zeitalters [R]

Stand: der Aufstieg kostet nur Rohstoffe und Zeit (`AgeRules.CostOf`). AoE II verlangt dazu
zwei fertige Gebäude des laufenden Zeitalters (Dunkle Zeit z. B. Mühle, Lager, Kaserne).

- [ ] Regel in `AgeRules` (AoE.Core) mit Tests; welche Gebäude zählen, je Zeitalter
- [ ] Taste A gesperrt mit Hinweis in der Leiste, was noch fehlt
- [ ] KI (`EconomyAi`) baut die Voraussetzungen vor dem Aufstieg; Spielstände bleiben ladbar

### F4 · Auswahl wie in AoE: Kontrollgruppen und Doppelklick [R]

Stand: Rechteck-Auswahl und Leerlauf-Taste gibt es; Strg+Zahl und Doppelklick fehlen ganz.

- [ ] Strg+1…9 legt eine Gruppe an, 1…9 wählt sie, zweimal drücken holt die Kamera hin
- [ ] Doppelklick wählt alle sichtbaren eigenen Einheiten desselben Typs
- [ ] Vorher prüfen, dass die Zifferntasten nirgends belegt sind (Baumenü nutzt Buchstaben)

### F5 · Wirtschaftstechnologien vervollständigen [R]

Stand: von den Wirtschaftsforschungen der Spec gibt es Webstuhl, Pferdekummet, Doppelaxt und
Goldbergbau. Es fehlen Schubkarre und Handkarren (Stadtzentrum: schneller laufen und arbeiten,
mehr tragen), Schwerer Pflug und Fruchtwechsel (Mühle, Farmertrag stufenweise), Bogensäge,
Goldschacht sowie Steinbergbau. Die KI forscht seit 2026-12-18 (`ResearchChoice`).

- [ ] `Tech`, `TechRules` (Kosten, Dauer, Zeitalter, Gebäude, Vorgänger) und `TechEffects` mit Tests
- [ ] Tasten im jeweiligen Gebäude, Symbole (Qwen, wie die vorhandenen `Icons/`)
- [ ] `IWorldActions.Research` und eine Forschungsreihenfolge in `EconomyAi`

### F6 · Schmiede in drei Stufen und fünf Linien [R]

Stand: je eine Stufe für Nahkampf-Angriff (Schmiedekunst), Fernkampf-Angriff (Befiederte
Pfeile) und Infanterie-Rüstung (Schuppenpanzer). Es fehlen die Stufen 2 und 3 sowie die Linien
Rüstung Kavallerie und Rüstung Fernkämpfer. Spec: +3 Rüstung nimmt 75 % des Schadens.

- [ ] Ketten mit Vorgänger (Stufe 2 Ritterzeit, Stufe 3 Imperialzeit), Wirkung über die
      vorhandenen Angriffs-/Rüstungsklassen, Tests
- [ ] Tastenbelegung der Schmiede bei 15 Forschungen (zweite Reihe oder Blättern)

### F7 · Fremde Gebäude im Nebel im letzten bekannten Zustand [R]

Stand: der Boden zeigt im Nebel den zuletzt gesehenen Stand (G14), Gebäude nicht - alle
Gebäude werden immer live gezeichnet. Ein Gegnerbau im erkundeten Nebel erscheint dadurch
sofort, ein zerstörter verschwindet; genau die Unsicherheit der Spec fehlt, und es verrät Wissen.

- [ ] Je Spieler eine Erinnerung an gesehene fremde Gebäude (Typ, Lage, Bauphase, Zeitalter,
      Besitzer), gezeichnet statt des echten Gebäudes, solange keine Kachel davon sichtbar ist
- [ ] Minimap und Auswahl folgen derselben Erinnerung; Spielstand speichert sie

### F8 · Markt: Rohstoffe tauschen [R]

Stand (2026-11-01): Tausch fertig, siehe Wiederaufnahme. Spec: Tausch zu schlechtem Kurs, der sich
je Handel in dieselbe Richtung verschlechtert - die Notlösung, wenn Gold oder Stein ausgeht.

- [x] Kurse in AoE.Core (Kauf/Verkauf je 100 gegen Gold, Kursänderung je Handel, langsame
      Erholung) mit Tests *(2026-11-01: `Economy/Market.cs`, `MarktTests.cs`)*
- [x] Tasten am ausgewählten Markt, Kurse in der Leiste; Spielstand speichert die Kurse
      *(Q/W/E kaufen, Y/X/C verkaufen, Shift fünf Lose; `SaveGame.Market`)*
- [x] KI handelt, wenn ihr eine Ressource ausgeht *(baut ab Feudalzeit einen Markt;
      `EconomyAi.TradeAtMarket`, `AI/MarktKiTests.cs`, Spielablauf `markt`)*
- Handelskarren brauchen einen verbündeten Markt - erst mit Teams (F19)

### F9 · Wunder-Sieg und Aufgeben [R]

Stand: einzige Siegbedingung ist ein zerstörtes Stadtzentrum, für das kein neues mehr baubar
ist (`DefeatRule`). Das Wunder ist ab der Imperialzeit baubar, hat aber keine Wirkung.

- [ ] Fertiges Wunder startet eine für beide sichtbare Uhr; steht es bis zum Ablauf, ist das
      Spiel gewonnen; die KI greift ein gegnerisches Wunder vorrangig an
- [ ] „Aufgeben" im Pausenmenü
- [ ] Entscheidung: bleibt „Stadtzentrum weg = verloren", oder wie in der Spec erst, wenn
      keine Gebäude und Einheiten mehr stehen
- [x] **Hübscherer Sieg- und Niederlagebildschirm** (Nutzer 2026-12-18): je ein lokal gemaltes Bild
      für Sieg und Niederlage *(2026-12-19, `GameOverScreen`, Spielablauf `endbild`)*
- [ ] Vorschlag dazu: Auswertung der Partie auf dem Endbildschirm (Dauer, Zeitalter beider Seiten,
      Gefallene, zerstörte Gebäude, gesammelte Rohstoffe)

### F10 · Garnison [X]

Stand: es gibt keine Garnison. Spec: Einheiten ziehen sich in Gebäude zurück, Türme und Burgen
schießen mit mehr Pfeilen, je mehr drin sind; das Stadtzentrum schützt Dorfbewohner.

- [ ] Befehl „betreten" für Stadtzentrum, Wachturm und Burg (Plätze je Gebäude), Taste zum Entlassen
- [ ] Mehr Pfeile je Insasse (setzt F1 voraus), Insassen heilen langsam; Spielstand speichert sie
- [ ] Alarm: alle Dorfbewohner in der Nähe gehen ins Stadtzentrum

### F11 · Jagd wie in AoE: Hirsch flieht, Wildschwein wehrt sich, Fleisch verdirbt [R]

Stand: Bären und Wölfe greifen an (RT), Rehe fliehen und wollen erst erlegt sein, Wildschweine
beißen zurück und folgen ihren Angreifern, und Aas verdirbt (2026-11-04, Gruppe jagd).

- [x] Reh flieht vor Dorfbewohnern und muss erst erlegt werden: unverletzt flieht es in 6
      Kacheln Umkreis (Fluchtschritt alle 1,1 s - knapp langsamer als ein Dorfbewohner), verletzt
      steht es; erst Angriffe erlegen es, der Klick aufs lebende Wild jagd statt ernten
- [x] Wildschwein greift den Jäger an (Raubtier-Logik aus RT) und lässt sich zum Stadtzentrum
      locken: Biß in Reichweite, 6 s lange Verfolgung des Angreifers (8 Kacheln weit, Gebäude
      halten es nicht auf)
- [x] Wildschwein halb so widerstandsfähig: 30 statt 60 Lebenspunkte, ein Dorfbewohner erlegt es
      allein mit 10 Schlägen *(2026-12-17, Nutzer: „die Wildschweine sind übrigens zu stark“;
      Aufgabe WS1 der lokalen KI; `WildschweinStaerkeTests`, Spielablauf `jagd`)*
- [x] Erlegtes Wild verliert langsam Nahrung (0,4 je Sekunde, Aasstufen 75/50/25 wie R2);
      Schafe und Kaninchen verderben nicht
- [x] Bilder (2026-11-04): `Tiere/reh_flucht1`, `_flucht2` (Sprung, eigene Leinwand im Maßstab
      des Rehs: Rumpf an derselben Stelle, Hufe in der Luft - `figur_basis` in `uebernehmen.ps1`);
      Fleisch je Tier in drei Stufen `Tiere/fleisch_<tier>_75`, `_50`, `_25` (schrumpft an Ort und
      Stelle, gemeinsame `figur`); Reh, Wildschwein und alles Fleisch jetzt 320 px breit (Bär 448)
- [x] Wildschwein in acht Lauf- und acht Angriffsphasen wie Bär und Wolf (2026-11-05): Bilder
      `wildschwein(_2)_lauf3-8` und `_angriff1-8` in `Content/Tiere` (tieranim-Gruppen
      `wildschwein`/`wildschwein2`, `ziel` in `bilder.json`), `LoadPredatorSprites` verdrängt
      den alten Zweier-Laufwechsel erst, wenn alle acht Phasen da sind, `BOAR_STRIDE` 3,9 aus
      der tieranim-Ausgabe

### F12 · Haltungen, Formationen, gemeinsames Tempo [R]

Stand: Gruppen verteilen sich ums Ziel (`FormationMovement`, Verbands-Abstand in den
Einstellungen), untätige Soldaten greifen sichtbare Angreifer in der Nähe von selbst an.

- [ ] Haltungen aggressiv / defensiv / Stellung halten / kein Angriff, Taste in der Leiste
- [ ] Ein Verband läuft so schnell wie seine langsamste Einheit (der Späher läuft heute voraus)
- [ ] Formationen Linie, Kasten, gestaffelt, Flanke: Nahkämpfer vorn, Fernkämpfer dahinter
- [x] **KI greift koordiniert an, je nach Schwierigkeit** (Wunsch 2026-11-05: „Wird AI im Menü auf
      hoch gestellt sollte auch die AI entsprechend Koordinierter Angreiffen. Zum Beispiel die
      Soldaten sollten entsprechend mit Verschidener Aufstellung Angreifen, die Bogenschützen
      bleiben etwas im Hintergrund mit entsprechender Verteilung (zBs eine Kachel Abstand zu
      einander und in einer Linie. etc“): ab Schwer sammelt sich die Welle, marschiert in
      Aufstellung (Nahkämpfer vorn, Fernkämpfer als Linie mit einer Kachel Abstand dahinter),
      Schützen halten Abstand zum Feind; die Aufstellung je Welle wechselt; Leicht/Normal wie heute
      — erledigt 2026-11-07 als Stufe „This is Sparta“ (Defense hält die Aufstellung daheim),
      siehe Wiederaufnahme
- [ ] Aufstellung je Welle wechseln (Linie, Kasten, gestaffelt) — heute eine Form: Reihen zu fünf

### F13 · HUD-Mitte: Angriff, Rüstung, Bild der Auswahl [R]

Stand: für eine einzelne Einheit stehen Name und Lebenspunkte als Text in der Leiste. Spec:
Name, Porträt, Lebensbalken, Angriff/Rüstung, bei Gebäuden die Warteschlange.

- [ ] Porträt (das Standbild der Figur), Lebensbalken, Angriff und Rüstung (Nah/Fern) mit Boni
- [ ] Bei Gruppen: kleine Bilder je Einheit statt nur der Anzahl
- [x] Bei Gebäuden die Warteschlange: je Lauf gleicher Einheiten ein Feld mit Symbol, Anzahl und
      Fortschritt; Klick bricht eine ab, Shift+Klick fünf, Rechtsklick auf die Ausbildungstaste
      die zuletzt eingereihte (2026-11-01, siehe Wiederaufnahme)

### F14 · Elite-Upgrades [R]

Miliz → Schwertkämpfer → Langschwertkämpfer, Bogenschütze → Armbrustschütze, Späher → Leichte
Kavallerie; Forschung im Ausbildungsgebäude, hebt Werte und tauscht Bild und Namen aller schon
vorhandenen Einheiten. Bilder je Stufe (Qwen). Weitere Linien nach F2.

- [x] Bilder der F2-Linien (2026-10-23): Pikenier, Hellebardier, Elite-Plänkler, Kavalier, Paladin in
      `Content/Einheiten` (je Stand + 8 Lauf, außer Elite-Plänkler + 8 Schlag, blau/rot, 154 Bilder)
- [x] Bilder Krieger, Schwertkämpfer, Langschwertkämpfer (2026-11-07): je Stand + 8 Lauf + 8 Schlag,
      blau/rot, 102 Bilder in `Content/Einheiten` samt mgcb
- [x] Miliz-Linie (2026-12-18): Krieger, Schwertkämpfer, Langschwertkämpfer mit `E` in der Kaserne -
      Forschung mit Vorgänger, Werte, Name, Bild und Symbol je Stufe *(Aufgaben ML1 und ML2 der lokalen KI;
      `MilitiaLineTests`, Spielablauf `milizlinie`)*
- [x] Der Computergegner forscht (2026-12-18): ab der Feudalzeit Wirtschaft, dann was den meisten Soldaten
      hilft, auch die Linien *(Aufgaben KF1 und KF2 der lokalen KI; `ResearchChoice`, `ForschungKiTests`,
      Spielablauf `kiforschung`)*
- [x] Übrige Linien (2026-12-18): Pikenier und Hellebardier mit `R` in der Kaserne, Leichte Kavallerie mit `E`
      sowie Kavalier und Paladin mit `R` im Stall, Schwerer Armbrustschütze mit `E` im Schießstand *(Aufgaben
      SL4 und SL5; `UnitLinesTests`, Spielablauf `einheitenlinien`)*
- [x] Wurfbilder Plänkler und Elite-Plänkler, alle Bilder des Schweren Armbrustschützen (2026-12-18)
- [ ] Husar (dritte Stufe des Spähers, Imperialzeit): hat noch keine Bilder
- [ ] Gesperrte Einheiten in der Leiste grau mit „Erst ab der …“ zeigen (zurückgestellt, Nutzer 2026-12-18)
- [x] Bilder Armbrustschütze, Langbogenschütze (je Stand + 8 Lauf) und Leichte Kavallerie (dazu 8 Schlag),
      blau/rot, seit 2026-11-17 in `Content/Einheiten` samt mgcb
- [x] Schützen-Linien (2026-12-18): Armbrustschütze mit `E`, Elite-Plänkler mit `R` im Schießstand ab der
      Ritterzeit *(Aufgaben SL0 bis SL3 der lokalen KI; `ArcherLineTests`, Spielablauf `schuetzenlinie`)*
- [x] Schussbilder Armbrustschütze (2026-12-18): 8 Phasen, blau/rot; Symbol neu
- [x] Schussbilder für den Langbogenschützen (2026-12-20): 8 Phasen, blau/rot

### F15 · Belagerung: Rammbock, Mangonel, Trebuchet [X]

Stand 2026-11-08: die Belagerungswerkstatt (Ritterzeit) bildet Rammbock, Katapult und Tribok aus,
die Burg den Tribok; die Geräte haben Bilder und werfen Steine, kämpfen aber noch wie gewöhnliche
Einheiten.

- [x] Ausbildung: Werkstatt `Q` Rammbock 160 Holz + 75 Gold 36 s, `W` Katapult 160 Holz + 135 Gold
      46 s (Ritterzeit); Tribok 200 Holz + 200 Gold 50 s (Imperialzeit), seit F17 nur Burg `W`;
      Prüfung `tools/spielablauf werkstatt`
- [ ] Rammbock: +125 gegen Gebäude, gegen Einheiten fast nichts, hohe Fernkampf-Rüstung
- [ ] Mangonel: Flächenschaden mit Mindestreichweite; Trebuchet (Imperialzeit, auch Burg):
      auf- und abbauen, Reichweite 16, nur gegen Gebäude
- [x] Bilder und Geschosse: Stand-, Fahr- (Tribok abgebaut) und acht Angriffsphasen je Gerät,
      Steine aus Becher und Schlinge (`RTSGameplayScreen.Belagerung.cs`); Prüfung
      `tools/spielablauf belagerung`
- [ ] Mehrere Bevölkerungsplätze, Reparatur durch Dorfbewohner

### F16 · Kloster: Mönche, Bekehrung, Reliquien [X]

Spec zählt das zu „bewusst nicht nötig fürs Grundgerüst" - das Kloster war aber schon baubar
und tat nichts. Seit 2026-12-17 bildet es Mönche aus, die heilen.

- [x] Mönch im Kloster (Taste Q, Ritterzeit, 100 Gold, 51 s) heilt eigene Verwundete: Reichweite 4,
      1 LP/s, von selbst bis 6 Kacheln, auf Linksklick gezielt, folgt dem Patienten; keine Geräte,
      Schiffe, Gebäude, nicht sich selbst *(2026-12-17: `HealRules`, `RTSGameplayScreen.Kloster.cs`,
      `HealRulesTests`, Spielablauf `kloster`; Rümpfe von der lokalen KI, Aufgaben MO1/MO2)*
- [x] Mönch bekehrt fremde Einheiten (Zeit, Zufall, Reichweite 9; Gebäude und Belagerung immun);
      Forschung Glaube *(2026-12-19)*
- [x] KI bildet Mönche aus und lässt ihre Armee heilen *(2026-12-19)*
- [x] Reliquien auf der Karte; ein Mönch trägt sie ins Kloster, jede bringt laufend Gold
      *(2026-12-19)*; der Reliquien-Sieg gehört zu F9

Nutzer 2026-12-06: „wofür kann ein Kloster gebaut werden. Hier muss noch ein Sinn dazu“ - gewählt:
alle vier Teile (Mönch heilt, Reliquien bringen Gold, Mönch bekehrt, Forschungen).

Abgleich 2026-12-19 (Nutzer: „wir übernehmen das aus github“): Heilen allein über `HealRules`
(MO1/MO2), Heilkunde als `HealRules.HpPerSecond`; Bekehren bis 9 Kacheln, Mönch sieht 10.

Plan (Werte sind begründete Annahmen, im Spiel nachjustieren):

- [x] **KL1 Regeln** (`src/AoE.Core/Combat/MonkRules.cs`, `Economy/Relics.cs`, `Research.cs`, Tests):
      Mönch 100 Gold, 51 s, Ritterzeit, Sicht 10. Heilen nach `HealRules` (Heilkunde 2 LP/s).
      Bekehren bis 9 Kacheln, Dauer gleichverteilt
      4–10 s (Ziel mit Glaube ×1,5); danach 30 s Erholung; nicht bekehrbar: Gebäude, Belagerung,
      Schiffe, Mönche. Reliquien je Karte: Standard 5, Kontinent 7, World 10, Test 2; ≥ 15 Kacheln von
      beiden Startplätzen, ≥ 8 untereinander, Abstandsunterschied zu den Startplätzen ≤ 20 %;
      0,5 Gold/s je Reliquie im Kloster. Forschungen im Kloster: Glaube (W, 300 Nahrung + 250 Gold,
      60 s), Heilkunde (E, 150 Gold, 35 s), Heiligkeit (R, 120 Gold, 60 s, Mönche +15 LP).
- [x] **KL2 Einbau** (`RTSGameplayScreen.Kloster.cs`, `.Bekehren.cs`, `.Reliquien.cs`): Heilkunde ins Heilen (`HealRules.Tick` mit
      `HpPerSecond`); Befehl auf
      Feindeinheit = Bekehren (Soldaten der Auswahl greifen an); untätige Mönche heilen Verwundete
      und bekehren Feinde in Reichweite von selbst; Besitzerwechsel samt Bevölkerung, Auswahl,
      Zielen; Klick auf Reliquie = aufheben, dann von selbst ins nächste eigene Kloster; Reliquie
      fällt beim Tod des Trägers und beim Fall des Klosters; Gold je Reliquie; Bauplatz nicht auf
      einer Reliquie.
- [x] **KL3 Bilder** (`RTSGameplayScreen.KlosterBilder.cs`): Mönch (Stand, Lauf, Segensgeste beim Heilen/Bekehren, mit Reliquie im Arm),
      Reliquie am Boden und auf der Minikarte, goldene Kreuze über dem Bekehrungsziel (statt Ring), Funken beim Heilen,
      Glaubensbalken, Leiste des Klosters (Reliquien, Gold je Minute), Symbole Heilkunde/Heiligkeit.
- [x] **KL4 Spielstand**: Reliquien (Kachel, Träger, Kloster), Erholung der Mönche.
- [x] **KL5 Computergegner** (`MonkCommander`): Kloster in der Ritterzeit, Mönche je Stufe, Reliquien einsammeln,
      Mönche begleiten die Armee; Mönche zählen nicht als Soldaten.
- [x] **KL6 Prüfung**: Spielablauf-Gruppen `kloster`, `bekehren`, `reliquien`, `kloster_spielstand`,
      `kloster_ki`, `kloster_bild`; KI gegen KI (`ai-pruefung -- kloster`); Fotos.
- [ ] Später: Reliquien-Sieg zu F9

### F17 · Burg mit eigener Einheit [X]

Stand 2026-12-20: Die Burg schießt (F1) und hat eigene Aufgaben.

- [x] Langbogenschütze `Q` (Ritterzeit), Tribok `W` nur noch in der Burg, Wehrpflicht `E` (Imperialzeit)
- [x] Universität: Baukunst nach der Maurerkunst, Tretkran, Chemie, Belagerungsingenieure
- [x] Der Computergegner baut und nutzt die Burg; Prüfung `tools/spielablauf burg universitaet`
- [ ] Später: Wehrturm und Bergfried, Einheiten in Burg und Turm unterbringen

### F18 · Farm neu bestellen kostet Holz [R] - Entscheidung des Nutzers

Stand: eine leere Farm wächst nach 100 s kostenlos nach (`FARM_REGROW_SECONDS`). Spec: eine
Neubestellung kostet 60 Holz - das ist der Holzbedarf des späten Spiels. Optional die
vorbestellte Warteschlange in der Mühle wie in AoE II DE.

### F19 · Karte, Startaufstellung, Spielmodi [X]

- [ ] Startaufstellung wie AoE II: 3 Dorfbewohner und 1 Späher (heute 4 Dorfbewohner, kein Späher)
- [ ] Gelände: Schnee und Fels stehen in `TileType`, werden aber nie erzeugt; Untiefen
      (begehbares Flachwasser) fehlen; Erhöhungen mit Angriffs- und Sichtvorteil fehlen
- [x] Bodenbilder (2026-11-04): `Boden/schnee`, `Boden/fels`, `Boden/untiefe` (kachelbar, Gruppe
      `boden2`, in der mgcb) - noch nicht im Bodenshader
- [ ] Kartentypen im Menü neben der Größe: offen (Arabia), Schwarzwald, Nomade; Inseln erst mit Schiffen
- [ ] Spielmodi Todesmatch und Königsmord; mehr als zwei Spieler, Teams, Rohstoffe an Verbündete

### Bewusste Abweichungen von der Spec - nur auf ausdrücklichen Wunsch ändern

- **Isometrische Darstellung** (Spec, Relevanz Punkt 7): das Spiel bleibt in Draufsicht mit
  Figuren in Seitenansicht (Nutzer 2026-10-05, keine Front-/Rückansichten). Ein Umstieg auf
  Rauten berührt Karte, Shader, Wege, Schatten und jedes Gebäudebild.
- **Maus:** Spec Rechtsklick = Befehl; hier Linksklick = Befehl, Rechtsklick = Auswahl (C8b).
- **Zivilisationen, Seekampf (Hafen, Schiffe), Kampagnen:** laut Spec kein Teil des Grundgerüsts.
- **Bären und Wölfe** (RT) gehen über die Spec hinaus.

---

# Block J — Jahreszeiten (Plan 2026-12-13)

Wunsch: „ich würde noch gerne jahreszeiten einbauen. Heisst wärend dem spiel ändert sich die jahres
Zeit und im winter können keine Felder Bestellt werden. Auch die Farben der Bäume und wiesen ändert
sich und es fählt schnee.“ Dazu: „die Bilder wie immer bitte lokal generieren und wenn nötig die
tools installieren“.

**Entscheidungen des Nutzers (2026-12-13):**
- Ein Jahr dauert **20 min**, also 5 min je Jahreszeit (Frühling, Sommer, Herbst, Winter). Das Spiel
  beginnt im Frühling.
- **Frost vernichtet die Ernte:** Bei Winterbeginn ist alles stehende Getreide verloren. Im Winter
  wird nicht gesät: keine neuen Farmen, kein Nachwachsen. Ab dem Frühling wachsen die Felder wieder.
- **Ägypten:** nur Farben, kein Schnee; Felder gehen dort das ganze Jahr.
- **Dazu im Winter** (Europa, Wiking): Schnee bremst Einheiten, Seen frieren zu (nur Bild), Beeren
  tragen nicht.
- **In den Einstellungen** sind die Jahreszeiten abschaltbar und einstellbar.

**Reihenfolge:** Die Spielregeln (JZ1–JZ5) brauchen keine Bilder und gehen zuerst. JZ0 (Bildwerkzeuge
auf dem Mac) läuft daneben. Danach JZ6 (Boden), JZ8 (Bilder), JZ7 (Bäume und Gebäude), JZ9
(Schneefall, Anzeige).

### JZ0 · Bildwerkzeuge auf dem Mac einrichten [L]

Stand: Die Bilderzeugung lief bisher nur unter Windows (`D:\Apps\ComfyUI`, RTX 5090, fp8-Modelle).
Auf dem Mac Studio (Apple M5 Ultra, 96 GB gemeinsamer Speicher) gibt es noch kein ComfyUI; Ollama ist
da (`qwen4:35b-a3b-dflash2-nvfp4`, 36 GB).

- [x] ComfyUI aus Git unter `~/Apps/ComfyUI`, eigene venv (Python 3.12 über Homebrew), PyTorch mit
      MPS; Startskript `tools/bilder/comfyui_mac.sh`
- [x] Modelle in **bf16 statt fp8** (MPS rechnet kein float8): Qwen-Image-2512, Text-Encoder
      `qwen_2.5_vl_7b`, `qwen_image_vae`, BiRefNet für `LoadBackgroundRemovalModel`/`RemoveBackground`
      (prüfen, ob Kern-ComfyUI oder Zusatzknoten). Rund 60 GB Download
- [x] `qwen_image.py`: Modellnamen je Plattform oder über Umgebungsvariable statt fest (`MODELL`,
      `TEXT_ENCODER`); Aufruf mit `python3` statt `py`
- [x] `uebernehmen.ps1`: PowerShell 7 (`brew install powershell`), Windows-Pfade ersetzen;
      `naht.py` und Co. mit dem Python der ComfyUI-venv (numpy, Pillow). Umgesetzt als Python-Port
      `tools/bilder/uebernehmen.py` (dazu `ausschnitt` für Ausbesserungen); kein PowerShell nötig
- [x] Speicherregel wie unter Windows: nie Ollama und ComfyUI zugleich (`ollama stop` vorher)
- [ ] Abnahme: ein Bild der Gruppe `gras` und ein freigestelltes Sprite erzeugen und übernehmen,
      Zeit je Bild messen; Mac-Abschnitt in `docs/Bilder-erzeugen.md`. Stand: freigestellte Sprites
      laufen (kahle Bäume übernommen), rund 3 min je Bild bei 50 Schritten; der Mac-Abschnitt in
      `docs/Bilder-erzeugen.md` steht. Offen: ein kachelbares Bild (`jz_boden` läuft)
- Hinweis: Dieselben Seeds ergeben auf MPS/bf16 nicht dieselben Bilder wie unter Windows/fp8. Die
  vorhandenen Bilder bleiben, neue Bilder werden auf dem Mac neu ausgesucht und ihre Seeds eingetragen.

### JZ1 · Jahresuhr in AoE.Core [R]

- [x] `src/AoE.Core/World/Seasons.cs`: `Season` (Frühling, Sommer, Herbst, Winter) und `SeasonClock`
      (Jahreslänge, 0 = aus), rein aus der Spielzeit (`GameSeconds`): aktuelle Jahreszeit, Anteil
      0–1, Sekunden bis zur nächsten. Kein eigener Zustand, darum nichts zusätzlich zu speichern
- [x] Winter 20 % kürzer als ein Viertel (Nutzer 2026-12-13): `WINTER_SHARE` 0,2, die anderen drei
      teilen sich den Rest; `LengthOf`, `StartOf`; Übergänge höchstens ein Drittel des Winters
- [x] Weiche Übergänge als Kurven: `SnowCover` (in den ersten 60 s des Winters von 0 auf 1, in den
      ersten 60 s des Frühlings zurück), `AutumnColour` (Laub färbt sich über die erste Hälfte des
      Herbsts), `LeafLoss` (letztes Drittel Herbst), `SpringGreen`
- [x] `SeasonRules` je Kartenstil: `CanSow`, `FrostAtWinterStart`, `BerriesBear`,
      `SnowSpeedFactor` (0,85), `HasSnow`; Ägypten nur Farben
- [x] Tests `SeasonTests` (Grenzen, aus, Jahreswechsel, Ägypten)

### JZ2 · Einstellung und Spielstand [L]

- [x] Einstellungen (`SettingsScreen`, `GameplayOptions`): „Jahreszeiten: 20 min / 12 min / 40 min /
      aus“, Standard 20 min
- [x] Spielstand: `YearSeconds`, wobei 0 = aus gilt. So laden ältere Stände ohne Jahreszeiten
      unverändert. Ein neues Spiel übernimmt die Einstellung, ein geladener Stand behält seine eigene
- [x] `tools/spielablauf` (Gruppen `menue`, `update`) an den neuen Eintrag anpassen. Nicht nötig: der
      Eintrag steht im Einstellungsmenü, nicht im Hauptmenü; `menue` und `update` bleiben grün.
      Geprüft sind dafür der Eintrag selbst (`GameSettingsTests`: Standard 20, Stufen, Blättern,
      Beschriftung, alte Einstellungsdatei behält den Standard), sein Weg in den Spielbildschirm
      (`Einstellung` in der Gruppe `jahreszeit`, Mutant gefangen) und der Spielstand (Laden mitten
      im Winter)

### JZ3 · Felder, Frost und Beeren [X]

- [x] Winterbeginn (Europa, Wiking): Frost. Jede Feldkachel verliert ihr stehendes Getreide
      (`ResourceAmount` 0), Meldung „Frost – die Ernte ist erfroren“. Bauern suchen wie bei einer
      leeren Quelle die nächste Nahrung oder werden untätig
- [x] Winter: `RegrowCrop` ruht; Farm im Baumenü gesperrt mit Hinweis „Im Winter wird nicht gesät –
      Frühling in m:ss“. Eine Farm, die im Winter fertig wird, bleibt bis zum Frühling brach
- [x] Frühling: Die Felder wachsen ab Frühlingsbeginn nach (`FARM_REGROW_SECONDS`). F18 (Neubestellung
      kostet Holz) bleibt eine eigene Entscheidung
- [x] Beeren: Im Winter sind sie keine Quelle (`TileMapGatherWorld`), der Vorrat bleibt; ab dem
      Frühling wieder sammelbar
- [x] Ägypten: keine dieser Regeln
- [x] Prüfung: Spielablauf-Gruppe `jahreszeit` (Frost, Sperre, Nachwachsen, Beeren, Laden mitten im
      Winter, Ägypten unberührt)

### JZ4 · Schnee bremst [R]

- [x] Einheiten auf verschneitem Boden laufen um bis zu 15 % langsamer (`SnowSpeedFactor` ×
      `SnowCover`). Nicht auf Trampelpfaden und Wegen, nicht Schiffe; ein Verband wartet wie heute
      auf die langsamste Einheit
- [x] Prüfung: dieselbe Strecke im Sommer, im Winter und auf dem Weg messen (`SchneeBremst` in der
      Spielablauf-Gruppe `jahreszeit`, 12 Wiesenkacheln; dazu `SeasonRules.SpeedFactor` in
      `JahreszeitenTests`: 0, halb, voll, Weg, Ägypten)

### JZ5 · Computergegner kennt die Jahreszeit [X]

- [x] `IWorldState`: Jahreszeit und Sekunden bis zum Winter
- [x] Herbst: Nahrung für den Winter vorhalten (Schwelle für neue Felder anheben), Felder vor dem Frost
      abernten; ab 60 s vor dem Winter keine neue Farm
- [x] Winter: Bauern auf Jagd, Fisch, Holz und Gold; Beeren meiden. Frühling: Felder wieder nutzen
      (über die Welt: Beeren und Felder liefern im Winter nichts, die KI sucht wie bei leeren Quellen)
- [x] Prüfung: `tools/ai-pruefung` über zwei Jahre, alle drei Stufen. Stand: `entwicklung 40
      --jahreszeiten` (Standardprofil) übersteht zwei Winter auf allen drei Karten; Defense und
      Sparta mit `--profil defense|sparta` ebenso (Defense nach 40 min überall Imperialzeit,
      Sparta Ritter- oder Imperialzeit mit 29–30 Soldaten; Sparta ist bei Minute 20 auf zwei
      Karten noch in der Dunklen Zeit - laut `AiProfile.Sparta` kommt es auch ohne
      Jahreszeiten erst um Minute 23 in die Feudalzeit). Kein Stillstand im Winter (vor
      allem bei Sparta: Milizgrenze und Aufstieg), dazu Tests in `EconomyAiTests`

### JZ6 · Boden im Wechsel der Jahreszeiten [X]

- [x] `Boden.fx`: Tönung des Grases je Jahreszeit (Frühling saftig hell, Sommer wie heute, Herbst
      gelber mit mehr trockenem Gras, Winter braun unter dem Schnee); Laubstreu unter Bäumen im Herbst
      (`live.g` Wald)
- [x] Schneedecke nach `SnowCover` mit Rauschen: erst Flecken, dann geschlossen; unter Kronen weniger;
      Trampelpfade bleiben als dunkler Matsch sichtbar; schmilzt im Frühling fleckig weg; Strand dünn
      verschneit
- [x] Seen frieren zu (nur Bild): Eis im Flachen und an den Ufern, tiefes Wasser bleibt offen, kein
      Schaum, Fischschwärme unter dem Eis gedämpft. Schiffe und Wegfindung bleiben unverändert
- [x] Ägypten: Sommer dürr (mehr `erde_trocken`), Winter grüner, kein Schnee, kein Eis
- [x] Minimap folgt der Jahreszeit; Acker und Weizen (`Weizen.fx`) verschneit, erfrorenes Getreide
      wird vor dem Verschwinden kurz grau-braun (`FrostWither`: 1,5 s bis grau-braun, ab 2 s schwindend,
      nach 8 s weg; geprüft in der Gruppe `jahreszeit`, Mutant ohne Merken vor dem Frost gefangen)
- [ ] Texturen: `Boden/schnee` (vorhanden aus F19, auf Eignung prüfen), neu `Boden/eis`, `Boden/laub`,
      `Boden/schneematsch`
- Risiko: Der Bodenshader ist schon groß (Befehlsgrenze von ps_3_0 unter OpenGL). Wird er zu groß,
  kommen Schnee und Eis in einen zweiten Durchgang.

### JZ7 · Bäume, Büsche und Gebäude im Wechsel [X]

- [x] Laubbäume (`laubbaum`, `laubbaum2`, `buschbaum`, `buche`, `birke`): im Frühling hellgrün; im
      Herbst gelb, orange und rot, jeder Baum mit eigenem Takt und Ton aus seinem Look; Ende Herbst
      fallen die Blätter (Überblendung aufs kahle Bild); im Winter kahl mit Schnee auf den Ästen
- [x] Nadelbäume (`nadelbaum`, `nadelbaum2`, `kiefer`): Schneehaube im Winter. Palmen bleiben
- [x] Fällstufen: `gefaellt` bekommt eine kahle Fassung, Stämme und Stumpf nur Schnee
- [x] Grasbüschel im Herbst gelb, im Winter verschneit; Beerenbüsche im Winter kahl (dazu dürre Büschel `Gras/bueschel_winter*` von Blattfall bis Austrieb)
- [x] Gebäude, Stein- und Goldhaufen, Zäune: Schneekappe an den Oberkanten (`SeasonSprites.SnowOverlay`,
      Tiefe je Art: Bäume 1, Haufen 1,6, Dächer 3,2 Welteinheiten). Trägt auf Dächern nur am Umriss,
      die sichtbare Dachfläche bleibt frei; Probe mit gemalten Winterbildern: `jz_gebaeude_probe`
- [ ] Winterkleidung der Figuren (Nutzer 2026-12-13: „soldaten und dorfbewohner müssen sich
      natürlich den witterungen entsprechend kleiden“). Entscheidung: erst eine Probe
      (`jz_winterkleidung_probe`, 10 Figuren), nach der Abnahme alle rund 550 Figurenbilder als
      `<bild>_winter` (Inpainting über dem Sommerbild, Figurmaske aus `jahreszeiten_vorlagen.py`).
      Das Spiel blendet im Winter (Europa, Wiking) auf die Winterbilder über
- Technik: ein Sprite-Effekt `Jahreszeit.fx` (Laubfärbung nach Farbton, Schneekappe an Oberkanten).
  Bäume, Gebäude und Figuren stehen in einer sortierten Tiefenschicht (`DrawUnits`). Deshalb gehen
  die Steuerwerte über die Vertexfarbe statt über einen Effektwechsel je Sprite. Trägt die
  Schneekappe auf Dächern nicht, werden Winterbilder für Stadtzentrum und Haus nachgemalt.

### JZ8 · Bilder, lokal mit Qwen-Image (nach JZ0) [R]

Neue Gruppe `jahreszeiten` in `bilder.json`. Fehlt ein Bild, bleibt das Sommerbild (`LoadOptional`).

- [x] 5 kahle Laubbäume `<baum>_kahl`, als Ausbesserung (`vorlage` + `maske`) über dem Sommerbild,
      damit Stamm, Größe und Fuß gleich bleiben
- [x] 5 kahle Fällstufen, als `<baum>_kahl_gefaellt` aus `faellen.py` (nur die liegende Krone;
      Stamm und Stumpf bleiben)
- [ ] Boden, kachelbar: `eis`, `laub` (übernommen; Laubbild 3-mal dichter, `LEAF_TEX_REPEAT`), `schneematsch` (erste Fassung mit Fahrspuren verworfen, zweite ohne Richtung übernommen)
- [x] `beerenbusch_kahl` (zu den drei Beerenbüschen), `bueschel_winter`, `bueschel_winter2`
- [x] 4 Symbole: `fruehling`, `sommer`, `herbst`, `winter`
- [ ] Nur falls die Farbverschiebung flach wirkt: 5 Herbstbäume als eigene Bilder
- Zusammen rund 20 Bilder, dazu 5 optionale; alle in die mgcb eintragen.

### JZ9 · Schneefall, fallendes Laub, Anzeige [R]

- [x] Schneeflocken über der Welt und unter den Leisten. Zu Winterbeginn dicht, danach in Schauern;
      sie treiben mit `Wind.Direction` und den Böen und werden beim Herauszoomen kleiner
- [x] Herbst: Blätter lösen sich von sichtbaren Laubbäumen (umgesetzt als Laubfall über dem ganzen
      Bild im späten Herbst, nicht an einzelne Bäume gebunden)
- [x] Anzeige oben in der Leiste: Symbol der Jahreszeit und Zeit bis zur nächsten („Winter in 0:45“).
      Sie ist nötig, weil der Frost sonst ohne Vorwarnung die Ernte nimmt
- [ ] Prüfung: Fotos je Jahreszeit auf Europa, Wiking und Ägypten (`docs/bilder/jahreszeiten.png`)

---

# Block D — Doku

### W23 · Wünsche vom 2026-12-23: Felder, Markt, Gruppenauswahl [X]
- [x] KI baut nur so viele Felder, wie ihre Bauern füllen, neun je Feld (`EconomyAi.NeedsFarm`,
      `IWorldState.FarmTiles`). Gemessen nach 40 min: rund 3 Felder statt bis zu 40.
- [x] KI tauscht großen Überschuss am Markt gegen fehlende Nahrung oder Holz (`BarterBelow`, `BarterSurplus`), alle Stufen.
- [x] Marktplatz früh freihalten (`ReserveMarketSpot`), auf Inseln Markt zuerst (`HoldForMarket`).
- [x] Gruppenauswahl: Gruppe gelb, nächster Befehl nur für sie, danach wieder alle (`SelectOnlyType`,
      `RestoreSelection`; Gruppe `typauswahl` in `tools/spielablauf`).
- [x] Feldbilder je Karte, für Europa und Wikinger auch verschneit (`tools/bilder`, Gruppe `felder_karten`).
- [x] Obere Leiste je Karte verziert (LZ2): Borte und Wappen für Europa, Ägypten, Wiking (`tools/bilder/leiste_zuschnitt.py`
      aus den Gruppen `leiste_borte`, `leiste_wappen`); der Hinweis steht neben, im schmalen Fenster unter dem Wappen.
- [x] Feuer in den ägyptischen Schmieden (SF1).
- [x] Stein- und Goldhaufen (HG1, HG2): Goldadern schimmern, Lichtblitze, Splitter und Staub beim Abbau, kein Gras auf Haufen.
- [x] Auswahl (GA1–GA3): D nimmt die gewählte (gelbe) Gruppe aus der Auswahl, Umschalt nimmt weitere Einheiten dazu.
- [x] Stein und Gold neu und sehr realistisch (Bildgruppe `haufen`, 384 statt 160 Punkte breit, mit Abbaustufen).
- [x] Flotte und Inseleroberung fest im Skript-Spieler (tools/partie/flotte.py, FL1–FL5).
- [x] Geladene Spielstände behalten ihre Landart - auf Ägypten lag nach dem Laden Schnee (LS1).
- [x] Siegesbild neu: Bogenschützen halten gespannte Bögen mit einer Hand (Nutzer 2026-12-23).

### W24 · Buglisten vom 2026-12-23 abgearbeitet [X]
- [x] Armee wächst auch ohne Belagerungswerkstatt, deren Platz wird auf Inseln früh freigehalten (BU1, BU2).
- [x] Keine neuen Dorfbewohner, solange zehn untätig sind (BU3); ohne Gold Speerkämpfer statt Miliz (BU4).
- [x] Die KI verlässt das tauende Eis (`IAiWorld.OnThawingIce`, BU5, BU6; Abnahme in `jahreszeit`).
- [x] Beladenes Transportschiff fährt auch beim Klick auf ein feindliches Gebäude (BU7, Abnahme in `schiffsklick`).
- [x] Angriffsleiste durchsichtig rot statt rosa (BU8); keine Dreiecke auf breiten Wegen, alle Wegstufen (BU9).
- [x] Winterwald: ein Zeichenaufruf je Schicht statt je Streifen (BU10), 21,5 → 10,4 ms im selben Bild.
- [x] Inselerweiterung (IE2–IE6), siehe oben.
- [x] Bildrate (FP1–FP4): Nebelmaske nur bei neuer Sicht, Tierflucht günstiger, kein Schlaf ohne Fokus, Testpartien mit Release.
- [x] Bäume 80 % weiter auseinander (BA1, BA2): `TileMap.TreePoint`, ein Baum je Waldkachel, 62 % der Kacheln, 160 statt 100
      Holz - das Holz je Wald bleibt gleich. Gilt für neue Karten; alte Spielstände behalten ihre Waldkacheln.
- [x] Oasen in Ägypten doppelt so groß (OA1): `EGYPT_LAKE_SCALE`, Ufersaum 4 statt 2 Kacheln.
- [x] Transportschiffe der KI bleiben nicht mehr mit Leuten an Bord liegen (`AiFerry.SailStranded`, BU11, Abnahme in
      `aussenposten`); Außenposten probiert bis zu acht Quellen, bevor er eine Insel sperrt (BU12).
- [ ] Sind die bekannten Rohstoffe aufgebraucht (spät, Ägypten und Wikinger), stehen weiter Dorfbewohner untätig herum.

### D1 · `docs/PROJEKT_STRUKTUR.md` reparieren [R]

Die Datei ist **ab „Wichtige Dateien" textuell zerschossen** — sieht nach einem
fehlgeschlagenen Patch aus:

- Pfade, die nicht existieren: `src/AfempireCore/core.Pathfinding.cs`,
  `AgeofempiresClone.Core.Screens/TSGameplaScreen.ccsproj`, `src/AoE.Map/VisibilitySystem.Vsible.cs`
- Mermaid-Diagramm mit kaputter Syntax (`Combat[DamageCalc]<br/>Schaden:::src`)
- Build-Status-Tabelle mit zerbrochener Zeile
- Verweist auf `AoE1-Readme.md` und das `.webp` im Root — beide gelöscht
- `MapGrid.cs` als eigene Datei gelistet — liegt tatsächlich in `VisibilitySystem.cs:241`

- [x] Komplett neu geschrieben *(Agent D1)* — erfundene Pfade raus, Build-Tabelle gegen den
      echten Stand, kein Mermaid mehr, Stand 2026-09-23

### D4 · Zielplattformen in den MD-Dateien festhalten [L]

- [x] `README.md`: Abschnitt „Zielplattformen"; Android/iOS als nicht unterstützt vermerkt *(Agent D4)*
- [x] `AgeOfEvolutions/game_plan.md`: Hinweis auf die Entfernung der Mobile-Projekte *(Agent D4)*
- [x] `docs/PROJEKT_STRUKTUR.md`: im Kopf vermerkt *(Agent D1)*

### D2 · `README.md` im Root [L]

Existiert nicht.

- [x] Kurzbeschreibung, Build-Anleitung, wie man das Spiel startet *(Agent D2)*

### D3 · `.github/copilot-instructions.md` [L]

Enthält reines Azure-Boilerplate ohne jeden Bezug zum Projekt.

- [x] Durch projektbezogene Hinweise ersetzt *(Agent D3)*

---

# Erledigt

- [x] Projektstruktur konsolidiert, MD-Dateien zentral in `docs/`
- [x] .NET-10-Migration: AoE.Core, Tests, Demo, Spiel-Core, DesktopGL, WindowsDX
- [x] Build läuft fehlerfrei durch (AoE.Core + DesktopGL, 0 Warnungen)
- [x] AoE.Core als Projektverweis eingebunden *(seit Block B im Spiel genutzt)*
- [x] 531 Unit-Tests grün (2026-11-01)
- [x] Kartengenerierung `TileMap.cs`: Seen mit Falloff, Beeren, Schafe, Wildschweine,
      Stein/Gold, PvP-Startpositionen
- [x] Wasser-Animation
- [x] Menü führt zu `RTSGameplayScreen`
- [x] Platformer-Reste des MonoGame-Beispiels entfernt
- [x] Root-Solution `AgeOfEmpire.slnx`, `.gitignore`, `README.md`
- [x] Zielplattformen auf PC + Mac festgelegt, Mobile-Projekte entfernt
- [x] Endliche Ressourcenvorkommen (C3)
- [x] Dorfbewohner-Loop (C1), Kantenscrollen (C10), Startplatz (E5)
- [x] Nebel des Krieges (C7n), Maussteuerung (C8a), Gebäude aus AoE.Core (B6)
- [x] Auswahl an der ganzen Figur (E8), Stadtzentrum skaliert mit dem Zoom (E9)
- [x] Stein und Gold abbaubar (E10), Startrohstoffe (C1r), Fischen (C1f), Wald und Wasser (G1–G4)
- [x] Bevölkerungslimit, Ausbildung und Häuser (C2), Traglast bleibt erhalten (C1t)
- [x] Bauen mit Bauzeit, Bauarbeitern, Lagern und eigener Grafik (C5)
- [x] Weiterbauen an liegengebliebenen Baustellen (C5d), Linksklick-Auswahl (C8b),
  Werkzeug `tools/spielablauf`
- [x] **C5f Farm** — Getreidefeld (Taste G, 3×3, 175 Nahrung/Kachel, Regrow ~100 s),
  neue `farm`-Gruppe in `tools/spielablauf` als Abnahme *(2026-10-03)*
- [x] **L1, L2 Die übrigen Gebäude** — Kosten, Bauzeit, Größe und Werte für jeden
  Gebäudetyp (L1), zweite Tastenreihe mit Symbolen und Bildern je Zeitalter, Mauerreihen,
  Gruppe `neubauten` in `tools/spielablauf` (L2) *(2026-10-06)*
- [x] **B1, K1, K2, P1, P2** — Gebäude auswählen und angreifen *(2026-10-06)*, Soldaten aus
  Kaserne, Schießstand und Stall, acht Forschungen in sechs Gebäudearten *(2026-10-09)*

---

## Notizen

- **Lokale Agents:** `tools/ollama-agent/` verteilt Punkte von hier an ein Ollama-Modell
  (`qwen3.8:27b`, 256K Kontext) und nimmt sie per Build, Test und Prüfskript ab
  (`py run_tasks.py --list`). Die IDs sind dieselben. Sinnvoll für `[L]` und mit
  Sichtung für `[R]`; `[X]` gehört nicht dorthin.
- Priorisierung folgt `docs/AgeOfEmpires.md`, Kap. „Relevanz für dieses Projekt" (Z. 672–715)
- **Grafik-Engpass der Spec ist überholt** (Stand 2026-10-23): Gebäude je Zeitalter, Figuren,
  Tiere, Bäume, Boden, Wege und Symbole kommen aus Qwen-Image (`tools/bilder`). Neue Einheiten
  aus Block F brauchen je Stand-, Lauf- und Schlagbilder - das ist dort der eigentliche Aufwand.
- **Bewusst nicht nötig** fürs Grundgerüst: Zivilisationsboni, Reliquien, Mönche, Handel,
  Seekampf, Formationen, Kampagnen.
