# Age of Evolutions

Ein Age-of-Empires-I-artiges Echtzeitstrategiespiel, implementiert in C# mit MonoGame unter .NET 11.

![Hauptmenü vor einem Dorfplatz: Neues Spiel, Karte, Land, Anzeige, Sprache, Spiel laden, Einstellungen, Beenden](docs/bilder/hauptmenue.jpg)

*Das Hauptmenü: direkt unter „Neues Spiel“ stehen Kartengröße und Land (Europa, Ägypten, Wiking),
darunter „Anzeige“ für Vollbild oder Fenster und die Sprache, Deutsch oder Englisch. Unter „Einstellungen“ liegen FX Lautstärke, Musik im
Spiel, die Stufe des Computergegners, Startkapital, Tempo und die Länge eines Jahres; unten zeigt
das Menü die Version und ob ein Update bereitliegt.*

![Herbst in der Dunklen Zeit: das ausgewählte Langhaus bildet Dorfbewohner aus, Bauern ernten die drei Felder an der Mühle, zwei Dorfbewohner bauen ein Haus, zwei schürfen Gold; die Laubbäume gelb, orange und rot, Laub auf der Wiese, am Waldrand Schafe, Rehe, ein Wildschwein und ein Wolf](docs/bilder/spielszene.jpg)

*Herbst in der Dunklen Zeit. Das Stadtzentrum ist ein strohgedecktes Langhaus, hier ausgewählt:
grüner Rahmen und unten in der Leiste sein Status - es bildet gerade Dorfbewohner aus, einer wartet
noch. Bauern ernten die drei Felder an der Mühle, zwei Dorfbewohner bauen ein
weiteres Haus (Gerüst und Baubalken), zwei schürfen Gold. Die Laubbäume färben sich gelb, orange
und rot, Blätter fallen und bleiben auf der Wiese liegen; oben rechts steht die Jahreszeit und wie
lange es noch bis zum Winter dauert. Am Gold weiden Schafe, am Waldrand streifen Rehe, ein
Wildschwein und ein Wolf.
Jedes Gebäude, jeder Baum und jede Figur wirft seinen Schatten in seiner eigenen Form, alle in
dieselbe Richtung.*

![Gefecht in der Ritterzeit: die blaue Armee in Aufstellung mit Katapult dahinter, die rote Miliz stürmt in ihre Reihe, an den Flanken kämpfen die Reiter, rechts die rote Kaserne](docs/bilder/kampf.jpg)

*Ein Gefecht in der Ritterzeit, für die Aufnahme aufgestellt, blau gegen rot: die blaue Armee ist in
Aufstellung marschiert - Nahkämpfer vorn, Bogenschützen dahinter, das Katapult hinten, Ritter an
den Flanken. Die rote Miliz stürmt in die Reihe, an beiden Flanken treffen die Reiter aufeinander,
dahinter stehen die roten Schützen vor ihrer Kaserne. Nahkämpfer halten einen halben Schritt
Abstand zum Gegner und blicken ihn an; wer getroffen wird, wehrt sich von selbst.*

![Spielbeginn im Nebel des Krieges: frei sind nur das Stadtzentrum mit seiner Umgebung und die Spur eines Dorfbewohners, ringsum ziehender Nebel](docs/bilder/karte.jpg)

*Spielbeginn im Nebel des Krieges: frei liegt nur, was das Stadtzentrum und die Dorfbewohner sehen,
und die Spur des Dorfbewohners, der zum Erkunden losgezogen ist. Was einmal gesehen wurde, bleibt
aufgedeckt und zeigt abgedunkelt den zuletzt bekannten Stand; alles andere liegt unter ziehenden
Nebelbänken. Die übrigen Bilder sind für die Aufnahme ohne Nebel entstanden.*

![Links die Wiking-Karte: das Dorf auf seiner Insel mit Hafen und zwei Schiffen; rechts Ägypten: Lehmbauten mit flachen Dächern zwischen Wüste und Oasen mit Palmen](docs/bilder/landarten.jpg)

*Die beiden anderen Länder: links **Wiking** - das Dorf auf seiner Insel mit Wald, Steinbrüchen,
Gold und Rehen, am Ufer der Hafen mit Transport- und Kriegsschiff; rechts **Ägypten** - das Dorf
aus Lehmbauten mit flachen Dächern, Mühle und Feld auf einem grünen Fleck im Sand, dazu Oasen mit
Palmen, Steine und Gold, Schafe und Rinder.*

![Dieselbe Siedlung in den vier Zeitaltern](docs/bilder/zeitalter.jpg)

*Dieselbe Siedlung in allen vier Zeitaltern: Gebäude, Kleidung der Dorfbewohner und die Leiste
wechseln mit dem Aufstieg — vom Langhaus mit Strohdach über Holzbau und Burg bis zum Rathaus aus
hellem Haustein, die Leiste von dunklem Holz über helles Holz und Mauerwerk bis Marmor.*

![Dieselbe Siedlung im Frühling, Sommer, Herbst und Winter: grüne Wiese, trockene Flecken, buntes Laub, Schnee mit zugefrorenem See](docs/bilder/jahreszeiten.jpg)

*Dieselbe Siedlung durch die vier Jahreszeiten, oben links beginnend: im **Frühling** ist die
Wiese satt grün, im **Sommer** trocknet sie fleckig aus, im **Herbst** färben sich die Laubbäume je
Art gelb, orange und rot und Laub liegt im Gras, im **Winter** liegt Schnee auf Land und Bäumen, die
Laubbäume stehen kahl, der See ist zugefroren und die Felder liegen nach dem Frost leer. Oben
rechts nennt die Leiste die Jahreszeit und wie lange sie noch dauert.*

![Alle Gebäude der Imperialzeit mit Mauerreihen, Hafen und Belagerungsgeräten, unten die zwei Tastenreihen der Dorfbewohner](docs/bilder/gebaeude.jpg)

*In der Imperialzeit steht jedes Gebäude bereit - oben Stadtzentrum, Kaserne, Schießstand, Stall,
Schmiede, Markt und die Belagerungswerkstatt mit Rammbock, Katapult und Tribok davor; darunter
Universität, Kloster, Burg, das Wunder, Wachturm, Haus, Mühle, Holzfäller- und Bergbaulager. Davor
je eine Mauer aus Palisaden und aus Stein, am See der Hafen mit Transport- und Kriegsschiff. Mit
ausgewählten Dorfbewohnern zeigt die Leiste beide Tastenreihen.*

![Alle Gebäude der Imperialzeit auf der Ägypten-Karte: Lehm- und Kalksteinbauten mit flachen Dächern, das Wunder als Pyramide](docs/bilder/gebaeude_aegypten.jpg)

*Dieselben Gebäude auf der Ägypten-Karte, ebenfalls in der Imperialzeit: oben das Stadtzentrum
mit seinen Pylonen, Kaserne, Schießstand, Stall, Schmiede, Markt und die Belagerungswerkstatt mit
Rammbock, Katapult und Tribok; darunter die Universität als Säulenhalle, Kloster, Burg, als Wunder
eine Pyramide, Wachturm, Haus, Mühle, Holzfäller- und Bergbaulager - aus hellem Stein und Lehm mit
flachen Dächern. Nur Mauern und Hafen sehen aus wie in Europa.*

## Spielstand

Spielbar sind Wirtschaft, Aufstieg durch vier Zeitalter und Kampf gegen einen Computergegner. Kosten,
Reichweiten und alle Forschungen stehen in [Spielregeln im Einzelnen](docs/Spielregeln.md), die Tasten
unter [Steuerung](#steuerung).

- **Wirtschaft:** Dorfbewohner sammeln Nahrung, Holz, Gold und Stein und liefern selbst ab,
  Fischerboote fangen Fisch. Am Markt tauscht man Waren gegen Gold - der Kurs gilt für beide Spieler.
- **Bauen:** vom Haus bis zum Wunder, dazu Universität, Kloster und Burg. Mauern zieht man mit
  gedrückter Maustaste. Fehlen Rohstoffe, nennt das Spiel, welche.
- **Zeitalter:** Dunkle Zeit, Feudal-, Ritter- und Imperialzeit; Gebäude, Kleidung und Leiste sehen
  in jedem anders aus.
- **Einheiten:** Miliz, Bogenschützen und Späher, die Konter-Einheiten Speerkämpfer, Plänkler und
  Ritter, der Langbogenschütze der Burg, Rammbock, Katapult und Tribok, Schiffe und Mönche. Jede
  Linie steigt über Forschungen auf, etwa die Miliz bis zum Langschwertkämpfer.
- **Kampf:** Ein Linksklick auf einen Gegner oder ein fremdes Gebäude greift an. Mehrere Soldaten
  marschieren in Aufstellung, Getroffene wehren sich. Dorfbewohner fliehen und arbeiten danach von
  selbst weiter. Bei einem Angriff glüht die Leiste rot, die Minikarte zeigt den Ort.
- **Kloster:** Mönche heilen, bekehren Gegner und bringen Reliquien ins Kloster - jede bringt Gold.
- **Computergegner** in drei Stufen: *Defense* greift nie an, *Normal* in Wellen, *This is Sparta*
  früh und in Aufstellung. Alle kontern, was sie sehen, forschen und handeln
  ([Der Computergegner](docs/AoE-Computergegner.md)).
- **Karten:** drei Größen und drei Länder - **Europa** mit Wiesen, Wald und Seen, **Ägypten** als
  Wüste mit Oasen, eigenen Gebäuden und Kleidung, **Wiking** als Inselgruppe, auf der nur Schiffe
  hinüberbringen.
- **Jahreszeiten:** Ein Jahr dauert 20 Minuten (einstellbar). Im Winter erfriert die Ernte, Schnee
  bremst, Seen frieren zu und tragen.
- **Tiere:** Schafe, Rehe, Kaninchen und Wildschweine zum Jagen, Bären und Wolfsrudel als Gefahr
  ([Zeitlupe](docs/bilder/raubtiere.gif)); in Ägypten Rinder, Leoparden, Krokodile und Schlangen.
- **Bild und Klang:** Nebel des Krieges als treibende Nebelbänke, Wiese aus fünf Grassorten, Wind in
  Gras, Weizen und Bäumen, Schatten in der Form jedes Gegenstands. Arbeit und Kampf klingen im Takt,
  Musik je Land und Zeitalter; Oberfläche auf Deutsch oder Englisch.
- **Niederlage:** Wer sein letztes Stadtzentrum verliert oder keine Dorfbewohner mehr bekommen kann, hat verloren.
- **Spielstände:** mehrere Plätze, Laden im Hauptmenü, Speichern im Pausenmenü.

Noch nicht da sind Handelskarren, ein Sieg durch Reliquien und Einheiten, die sich in Gebäude
zurückziehen, siehe [TODO](TODO.md).

## Steuerung

| Eingabe | Wirkung |
|---|---|
| Rechtsklick, Rahmen mit der rechten Taste | Einheiten auswählen |
| Linksklick | Befehl: hingehen (mehrere Soldaten in Aufstellung um den Klick), sammeln, bauen, angreifen, mit Mönchen heilen, bekehren und Reliquien holen; mit Landeinheiten in der Auswahl auf ein eigenes Transportschiff: einsteigen; auf eine eigene Einheit: auswählen; ohne Auswahl auf ein Gebäude: das Gebäude auswählen |
| Linke Taste gedrückt ziehen | Karte verschieben |
| Mausrad, `+` / `-` | Zoomen |
| Pfeiltasten, Bildrand | Kamera schwenken |
| Klick in die Minimap | Kamera dorthin |
| `Q` | Im ausgewählten Gebäude ausbilden oder forschen; ohne Auswahl Dorfbewohner im Stadtzentrum |
| `W` `E` | Weitere Forschungen: Webstuhl im Stadtzentrum, Befiederte Pfeile und Schuppenpanzer in der Schmiede; `W` Speerkämpfer in der Kaserne, Plänkler im Schießstand, Ritter im Stall; `E` in der Kaserne die nächste Stufe der Miliz (Krieger, Schwertkämpfer, Langschwertkämpfer) und mit `R` die des Speerkämpfers (Pikenier, Hellebardier), im Schießstand `E` (Schwerer) Armbrustschütze und `R` Elite-Plänkler, im Stall `E` Leichte Kavallerie und `R` Kavalier, Paladin; im Kloster Glaube, Heilkunde (`E`) und Heiligkeit (`R`); in der Belagerungswerkstatt `W` Katapult (`Q` Rammbock); in der Burg `W` Tribok und `E` Wehrpflicht (`Q` Langbogenschütze); in der Universität Tretkran, Chemie (`E`) und Belagerungsingenieure (`R`) |
| `A` | Aufstieg ins nächste Zeitalter |
| `S` | Mit Triboks in der Auswahl: aufbauen bzw. abbauen (sonst Schießstand bauen) |
| `Q` `W` `E` / `Y` `X` `C` | Am ausgewählten Markt: 100 Nahrung, Holz, Stein kaufen / verkaufen, mit `Shift` 500 |
| `H` `M` `F` `B` `G` `T` | Haus, Mühle, Holzfällerlager, Bergbaulager, Farm, Wachturm |
| `K` `P` `S` `L` `E` `R` `W` | Zweite Tastenreihe: Kaserne, Palisadenmauer, Schießstand, Stall, Schmiede, Markt, Steinmauer |
| `Z` `X` `U` `O` `C` `N` | Stadtzentrum, Belagerungswerkstatt, Universität, Kloster, Burg, Wunder |
| `.` | Nächster untätiger Dorfbewohner |
| `Enter` / `Tab` | Online mit Verbündeten: Nachricht an das Team / Rohstoffe schicken |
| `Esc` | Pause und Menü |

Die Befehlstasten in der unteren Leiste tun dasselbe; zeigt die Maus auf eine Taste,
nennt die Leiste Name und Kosten. Ist ein Gebäude ausgewählt, gehören die Buchstaben seinen
Ausbildungs- und Forschungstasten; Bautasten gibt es nur ohne ausgewähltes Gebäude und nur für
Gebäude, die das Zeitalter schon freischaltet. Nach einem Mauerstück bleibt der Setzmodus an, bis
man die Taste noch einmal drückt; ein Rechtsklick bricht das Setzen ab.

## Projektstruktur

- **src/AoE.Core**: MonoGame-unabhängige Spiellogik (Kampf, Wirtschaft, Forschung, Zeitalter,
  Karte, Wegfindung, KI)
- **AgeOfEvolutions/**: MonoGame-Spiel mit den Plattformprojekten DesktopGL und WindowsDX; dazu der Spielserver
  (`AgeOfEvolutions.Server`) und sein Netzprotokoll (`AgeOfEvolutions.Net`), siehe [Der Spielserver](docs/Server.md)
- **tests/AoE.Tests**: Unit-Tests
- **demo/**: Kleine Konsolen-Testapp
- **docs/**: Dokumentation
- **tools/**: Hilfswerkzeuge — Prüfprogramme für Karte (`kartenpruefung`), Spielablauf
  (`spielablauf`) und KI (`ai-pruefung`), Test-Clients für den Server (`netz-bot`), der Harness für lokale Ollama-Agents, `tools/bilder`
  für die Spielgrafik und `tools/klang` für die Geräusche

## Zielplattformen

- **DesktopGL**: Plattformübergreifender Pfad für Windows, macOS und Linux
- **WindowsDX**: Zusätzliche reine Windows-Variante
- Android und iOS werden nicht unterstützt (die entsprechenden Projekte der MonoGame-Vorlage wurden am 2026-09-23 entfernt)

## Herunterladen und Starten

Fertige Pakete für Windows, macOS (Apple Silicon `osx-arm64`, Intel `osx-x64`) und Linux (`linux-x64`, Raspberry Pi `linux-arm64`) liegen unter
[Releases](https://github.com/gyurasan/AoE-Game/releases); .NET muss dafür nicht installiert sein.
Ist eine neuere Version erschienen, bietet das Hauptmenü sie unter „Update“ an und ersetzt die
Installation an Ort und Stelle.

### Windows

Für Windows gibt es dasselbe Spiel in zwei Fassungen:

| Paket | Grafik |
|---|---|
| `AoE_Evolutions_<Version>_win-x64-desktopgl.zip` | OpenGL - dieselbe Fassung wie auf macOS und Linux |
| `AoE_Evolutions_<Version>_win-x64-windowsdx.zip` | DirectX 11 - falls OpenGL auf dem Rechner Probleme macht |

Zip entpacken und im Ordner `win-x64-desktopgl` (bzw. `win-x64-windowsdx`) `AgeOfEvolutions.exe`
starten. Das Spiel ist nicht signiert, deshalb hält Windows SmartScreen den ersten Start an („Der
Computer wurde durch Windows geschützt“): auf „Weitere Informationen“ klicken, dann auf „Trotzdem
ausführen“. Wer das vermeiden will, nimmt der Zip vor dem Entpacken in PowerShell die
Download-Markierung:

```powershell
Unblock-File "$HOME\Downloads\AoE_Evolutions_*_win-x64-desktopgl.zip"
```

### macOS

Auf einem anderen Mac blockiert macOS das heruntergeladene Spiel zunächst, weil es nicht mit einer
Apple Developer ID signiert und nicht notarisiert ist, und meldet, es sei beschädigt oder könne nicht
geöffnet werden. So lässt es sich trotzdem starten:

1. Das Archiv entpacken und den Ordner `osx-arm64` **im Finder aus „Downloads“ in den Benutzerordner
   (Home) verschieben**. Downloads, Schreibtisch und Dokumente schützt macOS vor Zugriffen aus dem
   Terminal; dort können die folgenden Befehle fehlschlagen.
2. Im Terminal einmalig die Quarantäne-Markierung vom ganzen Ordner entfernen:

   ```bash
   xattr -cr ~/osx-arm64
   ```

3. Das Spiel starten:

   ```bash
   cd ~/osx-arm64 && ./AgeOfEvolutions
   ```

Liegt der Ordner woanders, den Pfad anpassen - oder den Ordner ins Terminal ziehen. Wer im Terminal
mit `unzip` statt im Finder entpackt, muss das Programm zusätzlich ausführbar machen:
`chmod +x ~/osx-arm64/AgeOfEvolutions`.

Meldet das Terminal `Operation not permitted` oder `Failed to resolve full path of the current
executable`, liegt der Ordner noch an einem geschützten Ort: verschieben wie in Schritt 1, oder dem
Terminal unter Systemeinstellungen → Datenschutz & Sicherheit → Dateien & Ordner den Zugriff erlauben
und es danach neu starten.

### Linux und Raspberry Pi

`linux-x64` ist für gewöhnliche Rechner, `linux-arm64` für den Raspberry Pi (64-Bit-System mit Desktop). Entpacken und starten:

```bash
unzip AoE_Evolutions_*_linux-arm64.zip
./linux-arm64/AgeOfEvolutions
```

## Online spielen

„Neues Spiel“ → „Online“. Für den Server im Internet braucht es eine Einladung: Wer das erste Mal kommt, gibt seine
E-Mail-Adresse und den Key ein, den er bekommen hat, oder meldet sich im Browser mit Google oder Microsoft an.
Danach zeigt die Lobby alle offenen Spiele. Spiel und Server müssen zusammenpassen, online geht es ab Version 0.7.0.
Man kann gegeneinander spielen oder als Team, zum Beispiel alle Menschen gegen die Computergegner.
Einen eigenen Server beschreibt [Der Spielserver](docs/Server.md).

## Bauen und Starten

```bash
dotnet build AgeOfEvolutions/AgeOfEvolutions.DesktopGL/AgeOfEvolutions.DesktopGL.csproj
dotnet run --project AgeOfEvolutions/AgeOfEvolutions.DesktopGL
```

Ohne Menü direkt ins Spiel:

```bash
dotnet run --project AgeOfEvolutions/AgeOfEvolutions.DesktopGL -- --rts
```

Weitere Schalter, zusammen mit `--rts`:

| Schalter | Wirkung |
|---|---|
| `--karte standard` / `kontinent` / `world` | Die Kartengröße für `--rts` |
| `--land europa` / `aegypten` / `wiking` | Die Landart für `--rts` (ohne Angabe Europa) |
| `--gegner 1` bis `7` | So viele Gegner für `--rts` (ohne Angabe 1); ab 4 mindestens die Karte „Kontinent“ |
| `--both` | Beide Seiten spielt die KI, KI gegen KI |
| `--test` | Ganze Karte ohne Nebel, Gegner rot auf der Minimap |
| `--api [port]` | Lokale HTTP-Schnittstelle zum Spielen per Skript oder Sprachmodell (Standard 8080); das Spiel läuft dann auch weiter, wenn sein Fenster nicht vorn ist |
| `--tempo n` | Spieltempo 1 bis 10, zum Testen |

### Über die Schnittstelle spielen

`owner=0` ist der Spieler am Fenster, `owner=1` der Gegner. Nur auf `127.0.0.1` erreichbar.

| Aufruf | Antwort |
|---|---|
| `GET /state?owner=0` | Vorräte, Zeitalter, Einheiten, Gebäude, sichtbare Gegner, Schiffe mit Besatzung, mögliche Forschungen, Marktkurse, Sieger, Bildrate und Rechenzeit |
| `GET /map?owner=0` | Die erkundete Karte als Textzeilen mit Legende |
| `GET /place?owner=0&type=House&x=10&y=20&radius=15` | Der nächste freie Bauplatz |
| `POST /order?owner=0` | Ein Befehl oder eine Liste von bis zu 200 Befehlen |

```bash
curl 'http://127.0.0.1:8080/order?owner=0' -d '{"action":"gather","units":[12,15],"x":10,"y":22}'
curl 'http://127.0.0.1:8080/order?owner=0' -d '{"action":"build","type":"Farm","x":30,"y":33,"builders":[12]}'
curl 'http://127.0.0.1:8080/order?owner=0' -d '{"action":"trainsoldier","type":"Militia","count":3}'
curl 'http://127.0.0.1:8080/order?owner=0' -d '[{"action":"research","tech":"ManAtArms"},{"action":"age"}]'
```

Befehle: `gather`, `move`, `attack`, `build`, `assign`, `train`, `trainsoldier`, `research`, `trade`, `age`, `tempo`, `camera`, `ai-enable`, `ai-disable`; die Felder zeigt `GET /`. Antwort 200 heißt ausgeführt, 400 falsche Eingabe, 409 vom Spiel abgelehnt (mit Grund), 503 das Spiel steht.

Schiffe (Wiking-Karte, `--land wiking`): `move` der Soldaten auf die Kachel des eigenen Transportschiffs lässt sie einsteigen, `move` des Schiffs auf Land setzt sie dort ab.

Mönche: `attack` auf die Kachel einer feindlichen Einheit bekehrt sie, `move` auf die Kachel einer Reliquie (`relics` in `GET /state`) holt sie und bringt sie ins eigene Kloster.

## Tests

```bash
dotnet test tests/AoE.Tests/AoE.Tests.csproj
```

Im echten Spiel testen: Claude spielt über die Schnittstelle eine sichtbare Partie gegen den
Computergegner und schreibt eine Bugliste - wie man das startet, unter Windows und auf dem Mac, steht in
[Claude gegen die Spiel-KI](docs/KI-Partie.md).

Die Prüfprogramme lassen das Spiel ohne Grafik laufen:

```bash
dotnet run --project tools/spielablauf -- angriff soldaten forschung   # Abläufe nach Gruppen
dotnet run --project tools/spielablauf -- saat=100 burg universitaet  # dasselbe auf festen Karten, wiederholbar
dotnet run --project tools/ai-pruefung                                # KI gegen KI: Wirtschaft, Erkunden, Angriff
dotnet run --project tools/ai-pruefung -- viele 25 spieler 8              # bis zu acht KIs auf einer Karte, jede Landart
dotnet run --project tools/kartenpruefung -- wild rohstoffe start    # Kartengenerierung, 50 Karten
dotnet run --project tools/spielablauf -- dt=0.05 gehen farm          # im Takt des Servers (20 je Sekunde), ebenso ai-pruefung
```

## Grafik und Klang

Programmsymbol, Menübild, Tastensymbole, Leisten, Rohstoffsymbole, Gebäude, Dorfbewohner und
Soldaten je Zeitalter, Boden, Gras, Felder, Bäume, Beerenbüsche, Stein, Gold, Schafe, Rehe,
Kaninchen, Wildschweine, Bären und Wölfe sind mit Qwen-Image erzeugt, lokal über ComfyUI. Prompts,
Seeds und die Werkzeuge dafür liegen in `tools/bilder`, jedes Bild lässt sich damit genau so wieder
erzeugen; Einzelheiten in der [Projektstruktur](docs/PROJEKT_STRUKTUR.md#grafik). Gras, Sand und
Wasser setzt ein Shader (`Content/Effects/Boden.fx`) aus diesen Bildern zusammen - das Gras aus fünf
Sorten, die er nach Halmhöhe ineinander blendet, der Weizen wiegt sich in
`Content/Effects/Weizen.fx`. Die Jahreszeiten legt `Content/Effects/Jahreszeit.fx` als zweiten
Durchgang über den Boden (Tönung, Laub, Schnee, Matsch, Eis), Herbstlaub und Schnee auf Bäumen,
Dächern und Haufen färbt das Spiel aus den gemalten Bildern, die kahlen Laubbäume und der Matsch
sind eigene Bilder; den ziehenden Nebel zeichnet `Content/Effects/Nebel.fx`. Gehen, Schlagen, Wind
und Fische rechnet das Spiel selbst.

Die Geräusche sind echte Aufnahmen von [Freesound](https://freesound.org), alle unter CC0
(gemeinfrei): eine Axt im Stamm eines Baums, eine Spitzhacke auf Stein, ein Hammer auf Nagel und
Brett, Schwerter, eine Bogensehne, ein einstürzendes Holzhaus. `tools/klang/klang.py` lädt sie,
schneidet je Geräusch drei Einzelschläge heraus und gleicht die Lautstärke an; Urheber und Schnitte
stehen dort, Einzelheiten in der [Projektstruktur](docs/PROJEKT_STRUKTUR.md#geräusche).

## Dokumentation

- [Spielspezifikation](docs/AgeOfEmpires.md)
- [Spielregeln im Einzelnen](docs/Spielregeln.md) — Kosten, Reichweiten, Forschungen
- [Der Computergegner in Age of Empires](docs/AoE-Computergegner.md) — und wie unsere KI dazu steht
- [Claude gegen die Spiel-KI](docs/KI-Partie.md) — das Spiel im Spiel testen
- [Projektstruktur](docs/PROJEKT_STRUKTUR.md)
- [TODO](TODO.md)
