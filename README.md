# Age of Evolutions

Ein Age-of-Empires-I-artiges Echtzeitstrategiespiel, implementiert in C# mit MonoGame unter .NET 11.

![Hauptmenü vor einem Dorfplatz: Neues Spiel, Karte, Land, Anzeige, Spiel laden, Einstellungen, Beenden](docs/bilder/hauptmenue.jpg)

*Das Hauptmenü: direkt unter „Neues Spiel“ stehen Kartengröße und Land (Europa, Ägypten, Wiking),
darunter „Anzeige“ für Vollbild oder Fenster. Unter „Einstellungen“ liegen FX Lautstärke, Musik im
Spiel, die Stufe des Computergegners, Startkapital, Tempo und die Länge eines Jahres; unten zeigt
das Menü die Version und ob ein Update bereitliegt.*

![Herbst in der Dunklen Zeit: das ausgewählte Langhaus bildet Dorfbewohner aus, Bauern ernten die drei Felder an der Mühle, zwei Dorfbewohner bauen ein Haus, zwei schürfen Gold; die Laubbäume gelb, orange und rot, Laub auf der Wiese, am Waldrand Rehe, Bären, Wildschweine und ein Wolf](docs/bilder/spielszene.jpg)

*Herbst in der Dunklen Zeit. Das Stadtzentrum ist ein strohgedecktes Langhaus, hier ausgewählt:
grüner Rahmen, Lebensbalken und unten in der Leiste sein Status - es bildet gerade Dorfbewohner
aus, einer wartet noch. Bauern ernten die drei Felder an der Mühle, zwei Dorfbewohner bauen ein
weiteres Haus (Gerüst und Baubalken), zwei schürfen Gold. Die Laubbäume färben sich gelb, orange
und rot, Blätter fallen und bleiben auf der Wiese liegen; oben rechts steht die Jahreszeit und wie
lange es noch bis zum Winter dauert. Am Waldrand streifen Rehe, Bären, Wildschweine und ein Wolf.
Jedes Gebäude, jeder Baum und jede Figur wirft seinen Schatten in seiner eigenen Form, alle in
dieselbe Richtung.*

![Gefecht in der Ritterzeit: die blaue Armee in Aufstellung mit Katapult dahinter, die rote Miliz stürmt in ihre Reihe, an den Flanken kämpfen die Späher, rechts die rote Kaserne](docs/bilder/kampf.jpg)

*Ein Gefecht in der Ritterzeit, für die Aufnahme aufgestellt, blau gegen rot: die blaue Armee ist in
Aufstellung marschiert - Nahkämpfer vorn, Bogenschützen dahinter, das Katapult hinten, die Späher an
den Flanken. Die rote Miliz stürmt in die Reihe, an beiden Flanken treffen die Reiter aufeinander,
dahinter warten die roten Bogenschützen vor ihrer Kaserne. Nahkämpfer halten einen halben Schritt
Abstand zum Gegner und blicken ihn an; wer getroffen wird, wehrt sich von selbst.*

![Kartenausschnitt ohne Nebel](docs/bilder/karte.jpg)

*Ein Kartenausschnitt, für die Aufnahme ohne Nebel: das Stadtzentrum mit den ersten Dorfbewohnern,
Goldadern, eine Schafherde, Steinbrüche, Wald, drei Seen mit Strand - am rechten steht ein Bär - und
dazwischen die Wiese aus kurzem, hohem und trockenem Gras, Klee und Blumen.*

![Links die Wiking-Karte: das Dorf auf seiner Insel mit Hafen und zwei Schiffen; rechts Ägypten: Wüste mit Oasen und Palmen](docs/bilder/landarten.jpg)

*Die beiden anderen Länder, ebenfalls ohne Nebel: links **Wiking** - das Dorf auf seiner Insel mit
Wald, Steinbrüchen, Gold und Rehen, am Ufer der Hafen mit Transport- und Kriegsschiff; rechts
**Ägypten** - Wüste mit Grasbüscheln, das Dorf auf einem grünen Fleck im Sand, daneben zwei Oasen
mit Palmen.*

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

## Spielstand

Spielbar sind Wirtschaft, Aufstieg durch die Zeitalter und Kampf gegen einen Computergegner:

- Dorfbewohner sammeln Nahrung, Holz, Gold und Stein und liefern selbstständig ab
- Bauen: Haus, Mühle, Holzfällerlager, Bergbaulager, Farm, Kaserne und Palisadenmauer; ab der
  Feudalzeit Wachturm, Schießstand, Stall, Schmiede, Markt und Steinmauer; ab der Ritterzeit ein
  weiteres Stadtzentrum, Belagerungswerkstatt, Universität, Kloster und Burg; in der Imperialzeit
  das Wunder. Mauern zieht man mit gedrückter Maustaste; die Stücke verbinden sich zu einer Mauer. Fehlen Rohstoffe, nennt das Spiel,
  welche und wie viele
- Ausbildung im ausgewählten Gebäude: Dorfbewohner im Stadtzentrum, Miliz in der Kaserne, ab der
  Feudalzeit Bogenschützen im Schießstand und Späher im Stall. Mit `W` dazu die Konter-Einheiten:
  ab der Feudalzeit Speerkämpfer in der Kaserne (stark gegen Reiter) und Plänkler im Schießstand
  (stark gegen Bogenschützen), ab der Ritterzeit Ritter im Stall (stark gegen Bogenschützen und
  Fußvolk; drei Speerkämpfer bringen ihn zu Fall). Die Bevölkerungsgrenze ergibt sich aus den
  Gebäuden
- Forschungen: Webstuhl im Stadtzentrum, Pferdekummet in der Mühle, Doppelaxt im Holzfällerlager,
  Goldbergbau im Bergbaulager, Schmiedekunst, Befiederte Pfeile und Schuppenpanzer in der Schmiede,
  Maurerkunst in der Universität
- Universität (Ritterzeit): `Q` Maurerkunst, ab der Imperialzeit darauf aufbauend die Baukunst (Gebäude
  noch einmal +10 % Lebenspunkte und +1 Rüstung), `W` Tretkran (Dorfbewohner bauen 20 % schneller), ab
  der Imperialzeit `E` Chemie (Schützen +1 Angriff, schießende Gebäude +2) und `R`
  Belagerungsingenieure (Katapult und Tribok +1 Reichweite, Geräte gegen Gebäude +20 %)
- Burg (Ritterzeit, 650 Stein): Nur sie bildet mit `Q` den Langbogenschützen aus (35 Holz, 40 Gold,
  18 s, 35 HP, Angriff 6) - er schießt sechs Kacheln weit, weiter als jeder andere Schütze. Ab der
  Imperialzeit baut sie mit `W` den Tribok und forscht mit `E` die Wehrpflicht: Kaserne, Schießstand,
  Stall und Burg bilden ein Drittel schneller aus. Auch der Computergegner baut eine Burg, sobald er
  650 Stein hat und seine Wachtürme stehen, und holt dort Langbogenschützen
- Die Miliz entwickelt sich mit `E` in der Kaserne weiter: ab der Feudalzeit zum Krieger, ab der
  Ritterzeit zum Schwertkämpfer, ab der Imperialzeit zum Langschwertkämpfer. Jede Stufe setzt die
  vorige voraus und gilt sofort für alle eigenen Milizen - mehr Lebenspunkte und Angriff, neues
  Bild und neuer Name. Gegen Reiter bleibt der Speerkämpfer die bessere Wahl: mit `R` wird er ab der
  Ritterzeit zum Pikenier, ab der Imperialzeit zum Hellebardier
- Ebenso im Schießstand: `E` macht aus Bogenschützen ab der Ritterzeit Armbrustschützen und ab der
  Imperialzeit Schwere Armbrustschützen, `R` aus Plänklern Elite-Plänkler. Der Plänkler bleibt der
  Konter gegen Schützen
- Und im Stall: `E` macht ab der Ritterzeit aus Spähern Leichte Kavallerie, `R` ab der Imperialzeit
  aus Rittern Kavaliere und dann Paladine
- Markt (ab der Feudalzeit): Nahrung, Holz und Stein je 100 gegen Gold kaufen und verkaufen, mit
  Shift 500. Der Kurs gilt für beide Spieler, wird mit jedem Handel in dieselbe Richtung
  ungünstiger und erholt sich ohne Handel langsam; die Leiste nennt ihn. Auch der Computergegner
  baut einen Markt und tauscht, wenn ihm Gold, Nahrung oder Holz ausgeht
- Zeitalter: Feudal-, Ritter- und Imperialzeit, je mit Kosten und Forschungszeit; Gebäude,
  Dorfbewohner und Leisten sehen in jedem Zeitalter anders aus
- Jahreszeiten: ein Jahr dauert 20 Minuten - Frühling, Sommer und Herbst je 5:20, der Winter 4
  Minuten; unter „Einstellungen“ auch 12 oder 40 Minuten oder ganz aus. Bei Winterbeginn erfriert
  die Ernte auf allen Feldern, im Winter wird nicht gesät und Beeren tragen nicht, im Frühling
  wachsen die Felder wieder nach. Auf Schnee laufen Einheiten bis zu 15 % langsamer, auf Wegen und
  Trampelpfaden nicht. Wiese und Laubbäume wechseln die Farbe, im Herbst fällt Laub, im Winter
  Schnee mit dem Wind, Laubbäume stehen kahl, Nadelbäume tragen eine Schneehaube. Seen frieren zu:
  sobald das Eis trägt, laufen Dorfbewohner und Soldaten darüber und Schiffe frieren fest; bei
  Frühlingsbeginn warnt die Leiste, wer noch auf dem Eis steht - bricht es, ertrinkt er. Der Computergegner legt im
  Herbst Vorrat an und baut kurz vor dem Winter keine Felder mehr. In Ägypten wechseln nur die
  Farben
- Kampf: ein Linksklick auf einen Gegner oder ein fremdes Gebäude schickt die Auswahl hin. Nahkämpfer
  halten einen halben Schritt Abstand und blicken zum Gegner, Bogenschützen schießen aus vier Kacheln
  Entfernung. Getroffene Soldaten wehren sich von selbst, und wer seinen Gegner besiegt hat, greift
  den nächsten in der Nähe an. Dorfbewohner sind keine Krieger: getroffen fliehen sie sechs Kacheln
  vom Angreifer weg und nehmen ihre Arbeit von selbst wieder auf - dasselbe Feld, denselben Baum,
  dieselbe Baustelle -, sobald der Angreifer tot ist oder abgezogen; auf Befehl kämpfen sie trotzdem.
  Mehrere Soldaten laufen in Aufstellung: der Klick ist ihre Mitte, Nahkämpfer stehen vorn,
  Bogenschützen und Belagerung dahinter, Reiter an den Flanken, eine Kachel frei zwischen Nachbarn,
  Blick in Marschrichtung; die Schnellen gehen im Takt der Langsamen, alle kommen zugleich an.
  Dorfbewohner verteilen sich um den Zielpunkt. Auch Gebäude nehmen Schaden und lassen sich
  zerstören
- Computergegner: eine eingebaute KI spielt die Gegenseite. Sie wirtschaftet, baut Lager an den
  Rohstoffen, schickt einen Kundschafter aus, steigt auf, bildet Soldaten aus, greift in Wellen an
  und verteidigt ihr Dorf. Wird die eigene Seite getroffen, glüht die obere Leiste rot und ein
  Warnton erklingt. Drei Stufen (Einstellungen, Eintrag „KI“): **Defense** greift nie selbst an,
  baut zwei Wachtürme und hält Nahkämpfer und Bogenschützen in Aufstellung vor dem Dorf; **Normal**
  greift in Wellen an; **This is Sparta** zieht in Aufstellung los - Nahkämpfer vorn, Bogenschützen
  dahinter, je eine Kachel Abstand -, Reiter greifen im Schwall an und ziehen sich hinter den Verband
  zurück; sie greift schon in der Dunklen Zeit an, schickt Nachschub zur laufenden Welle, sucht den
  Gegner gezielt, zieht dorthin, wo seine Dorfbewohner arbeiten, und weicht klar stärkerer Abwehr aus. Alle
  Stufen kontern, was sie vom Gegner gesehen haben: gegen Reiter bilden sie ab der Feudalzeit Speerkämpfer
  statt Milizen aus; Defense und This is Sparta stellen gegen Bogenschützen Plänkler auf, und This is Sparta
  holt ab der Ritterzeit Ritter statt Späher aus dem Stall, solange das Gold reicht. Ab der Feudalzeit
  forscht der Computergegner: erst für die Wirtschaft, dann das, was den meisten seiner Soldaten hilft -
  auch die Aufstiegslinien; dafür baut er Schmiede und Universität. Der nächste Aufstieg geht vor. Als
  Kampfvolk baut sie zuerst die Kaserne, bildet Milizen vor Dorfbewohnern aus und überfällt den Gegner oft
  schon vor der zehnten Minute - dafür steigt sie später auf. Wie sie im Vergleich zum Original arbeitet, steht in
  [Der Computergegner](docs/AoE-Computergegner.md)
- Wilde Tiere: Schafe, Rehe, Kaninchen und Wildschweine zum Jagen, dazu Bären und Wolfsrudel.
  Rehe laufen vor näherenden Einheiten davon und müssen mit einem Angriff erlegt werden; ein
  getroffenes Wildschwein wehrt sich und jagt seinen Angreifer 6 s lang bis zu 8 Kacheln - so lockt
  man es in das Dorf. Mit 30 Lebenspunkten erlegt es ein Dorfbewohner auch allein, mit zehn Schlägen.
  Ein einzelner Wolf oder ein einzelnes Wildschwein richtet an Dorfbewohnern nur
  halb so viel Schaden an wie diese an ihm - vier oder mehr können einen besiegen, Soldaten und Bären
  bleiben davon unberührt. Von Gebäuden halten Raubtiere fünf Kacheln Abstand und ziehen sich vor
  neuen zurück. Getroffene Soldaten wehren sich, ein Klick setzt die Auswahl auf ein Raubtier an -
  Bogenschützen schießen aus sicherer Entfernung. Ein erlegtes Tier liefert Fleisch, das in drei
  sichtbaren Stufen verdirbt; die Jäger zerlegen einen Bären gleich. Bären und Wölfe laufen in acht
  Phasen und greifen in acht an: der Wolf duckt sich, springt und beißt zu, der Bär richtet sich auf
  und schlägt mit der Pranke - der Biss trifft genau mit dem Schaden
  ([Zeitlupe](docs/bilder/raubtiere.gif))
- Niederlage: wer sein Stadtzentrum verliert, hat verloren. Ebenso, wer keine Einheit mehr hat und auch
  keine mehr bekommen kann - nichts in Ausbildung, nichts bezahlbar, auch nicht über den Markt oder das
  Gold einer Reliquie; ein Endbildschirm nennt den Sieger
- Geräusche: Axt, Spitzhacke, Hacke, Sichel und Hammer klingen im Takt der Arbeit, dazu Schwerter,
  Bogen, Treffer, Tod und einstürzende Gebäude. Zu hören ist nur, was man sieht - im Bild voll,
  daneben ausklingend, links und rechts nach der Lage auf dem Bildschirm. Die Einstellung
  „FX Lautstärke“ ist das Maximum aller Geräusche - Dorfbewohner, Soldaten, Menüklick,
  Angriffswarnung -, nicht der Musik; sie wirkt sofort, auch über Pause → Einstellungen im laufenden
  Spiel, und beim Umstellen spielt eine Hörprobe
- Musik: das Haupt-Thema läuft im Menü und, bis es eigene Spielmusik gibt, auch im Spiel - dort
  leiser, allein nach der Einstellung „Musik im Spiel“ (Standard 50 % der Menümusik, sofort wirksam);
  die Menümusik spielt in festem Pegel
- Nebel des Krieges als ziehender Nebel: nie Erkundetes liegt unter hellen, weichen Nebelbänken,
  die mit dem Wind treiben und dabei ihre Form ändern, ihr Rand franst aus und wirft einen Schatten
  aufs Land; was man kennt, aber gerade nicht sieht, ist abgedunkelt. Dazu Minimap, Zoom und
  Kamera; ein Klick in den Nebel wirkt immer - die Wegsuche plant nur mit dem, was der Spieler
  schon gesehen hat
- Angriffswarnung: wird man angegriffen, glüht die obere Leiste rot, ein Warnsignal erklingt, und auf
  der Minimap pulsiert ein roter Kreis, wo der Angriff stattfindet - er verblasst einige Sekunden
  nach dem letzten Treffer
- Lebendige Landschaft: weiche Ufer und Sandstrände, im Sand Flecken mit Dünenrippeln und Kies, Wasser mit Tiefe, Wellen, Schaum und
  Fischschwärmen; eine Wiese aus fünf Grassorten von kurzem Klee bis hüfthohem Gras, dazu Blumen
  und ausgedörrte Erde, im hohen Gras stecken die Figuren bis zur Hüfte; Beerenbüsche und
  Trampelpfade, wo oft jemand läuft; Weizen und Bäume wiegen sich in denselben Windböen; Waldkacheln
  tragen zwei Bäume, die beim Hacken nacheinander in fünf Stufen fallen - stehend, umgefallen mit
  Krone, zwei Stämme, ein Stamm, Stock
- Dorfbewohner, Soldaten, Schafe und Wild gehen natürlich: Schritte nach der gelaufenen Strecke,
  Anfahren und Abbremsen, gerade Wege über freies Land, Blick in Laufrichtung und zur Arbeit; die
  Miliz holt zum Schwertschlag aus, der Späher stößt mit dem Speer, der Armbrustschütze legt an und
  schießt, der Langbogenschütze spannt seinen Bogen, der Plänkler holt aus und wirft
- Drei Kartengrößen, im Hauptmenü wählbar: Standard (90×90), Kontinent (128×128) und
  World (181×181, die doppelte Fläche einer Kontinent-Karte); die Karte nimmt das
  Seitenverhältnis des Fensters an. Direkt darunter wählt der Eintrag „Land" den Kartentyp:
  **Europa** mit Wiesen, Wald und Seen (Radius 4 bis 7 Kacheln), **Ägypten** als Wüste mit Oasen (Seen ohne Fische, 50 % mehr Schafe,
  grüne Ufer rund um das Wasser) und Palmen am Wasser, und **Wiking** als Inselgruppe, auf der die
  Startpositionen auf verschiedenen Inseln stehen und nur Schiffe hinüberbringen. Die Stufe des
  Computergegners (Defense, Normal, This is Sparta) steht unter „Einstellungen“; alles bleibt
  gespeichert
- Schiffe (Hafen, Wiking-Karte): Der Hafen bildet Transportschiffe (bis zu fünf Einheiten, 100 HP)
  und Kriegsschiffe (120 HP) aus; Schiffe fahren nur auf Wasser. Eine oder mehrere Dorfbewohner
  (oder andere Landeinheiten) auswählen und aufs eigene Transportschiff klicken - sie laufen ans
  Wasser und steigen ein, statt das Schiff auszuwählen; auswählen lässt es sich mit dem Linksklick
  nur, solange keine Landeinheit ausgewählt ist. Das Schiff wartet an
  der Stelle, an der die meisten Einheiten warten; eine Einheit ohne erreichbare Anlegestelle
  behält ihren Auftrag, und die Leiste meldet es. Die KI-Armee überquert die Inseln ebenfalls mit
  Schiffen: die Welle setzt in Gruppen zu je fünf über, sammelt sich am Brückenkopf und marschiert
  weiter mit denen, die drüben sind
- Fischerboot: Der Hafen bildet es schon in der Dunklen Zeit aus (Taste E, 75 Holz, 40 s, 60 HP).
  Es fährt von selbst zum nächsten Fischschwarm im selben Gewässer, fängt anderthalbmal so schnell
  wie ein Dorfbewohner am Ufer, lädt bis zu 15 Nahrung und bringt sie zum eigenen Hafen; ist ein
  Schwarm leer, sucht es den nächsten. Mit dem Linksklick auf einen Schwarm schickt man es gezielt
  dorthin. Die KI baut bis zu drei Fischerboote, wenn vor ihrem Hafen Fisch schwimmt
- Belagerung: die Belagerungswerkstatt bildet ab der Ritterzeit Rammbock (160 Holz, 75 Gold,
  36 s) und Katapult (160 Holz, 135 Gold, 46 s) aus, die Burg ab der Imperialzeit den Tribok
  (200 Holz, 200 Gold, 50 s). Die Geräte rollen über die Karte, der Tribok abgebaut
  auf seinem Karren; im Angriff stößt der Rammbalken genau beim Treffer zu, Katapult und Tribok
  schleudern Steine im hohen Bogen, die beim Treffer einschlagen und auch Gegner bis eine Kachel
  daneben mit halbem Schaden treffen. Das Katapult wirft erst ab drei Kacheln und weicht zurück,
  wenn ein Gegner näher kommt; der Tribok schießt nur auf Gebäude und muss dafür aufgebaut werden
  (`S`, 4 s, Abbauen 2 s); der Rammbock richtet gegen Einheiten fast nichts aus. Rammbock und
  Katapult belegen zwei Plätze der Bevölkerung, der Tribok drei. Beschädigte Geräte reparieren
  Dorfbewohner per Klick
- Kloster und Mönche: Das Kloster bildet ab der Ritterzeit Mönche aus (Taste Q, 100 Gold, 51 s,
  30 HP). Ein Mönch heilt eigene verwundete Einheiten in bis zu vier Kacheln Abstand, einen
  Lebenspunkt je Sekunde; mehrere Mönche heilen zusammen schneller, über dem Geheilten steigen grüne
  Kreuze auf. Steht er untätig, sucht er sich Verwundete in der Nähe von selbst; mit ausgewählten
  Mönchen schickt ein Linksklick auf eine eigene verwundete Einheit sie gezielt hin, und sie folgen
  ihr, wenn sie weitergeht. Belagerungsgeräte, Schiffe, Gebäude und sich selbst heilt ein Mönch
  nicht, kämpfen kann er nicht
- Bekehren: Ein Linksklick auf eine feindliche Einheit schickt die ausgewählten Mönche sie bekehren
  (Soldaten der Auswahl greifen an). Aus bis zu neun Kacheln dauert das vier bis zehn Sekunden, dann
  gehört sie mit dem Forschungsstand des neuen Besitzers dir; danach erholt sich der Mönch 30
  Sekunden, der goldene Balken über ihm zeigt es. Untätig bekehrt er feindliche Soldaten in
  Reichweite von selbst. Gebäude, Belagerungsgeräte, Schiffe und Mönche lassen sich nicht bekehren
- Reliquien: Auf jeder neuen Karte liegen goldene Schreine (zwei bis zehn, je nach Kartengröße),
  auf der Minikarte goldene Punkte, sobald man sie gesehen hat. Ein Linksklick mit ausgewähltem Mönch
  holt eine, er trägt sie von selbst ins nächste eigene Kloster; jede bringt dort 30 Gold je Minute.
  Stirbt der Träger oder fällt das Kloster, liegt sie wieder am Boden. Auch der Computergegner
  sammelt Reliquien, und seine Mönche begleiten die Armee
- Forschungen im Kloster: Glaube (`W`, eigene Einheiten widerstehen der Bekehrung anderthalbmal so
  lange), Heilkunde (`E`, Mönche heilen doppelt so schnell), Heiligkeit (`R`, Mönche +15 HP)
- Spielstände: mehrere Plätze (Spielstand 1, 2, 3, …), im Hauptmenü laden, im Pausenmenü
  speichern oder überschreiben; einen Platz löscht man in der Liste mit der Löschtaste
  (Entf, am Gamepad Y) — einmal Ja/Nein bestätigen, und der Platz ist weg,
  die Nummer wird beim nächsten Speichern wieder frei

Noch nicht da sind Handelskarren, ein Sieg durch Reliquien und Einheiten, die sich in Gebäude zurückziehen, siehe
[TODO](TODO.md).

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
| `Esc` | Pause und Menü |

Die Befehlstasten in der unteren Leiste tun dasselbe; zeigt die Maus auf eine Taste,
nennt die Leiste Name und Kosten. Ist ein Gebäude ausgewählt, gehören die Buchstaben seinen
Ausbildungs- und Forschungstasten; Bautasten gibt es nur ohne ausgewähltes Gebäude und nur für
Gebäude, die das Zeitalter schon freischaltet. Nach einem Mauerstück bleibt der Setzmodus an, bis
man die Taste noch einmal drückt; ein Rechtsklick bricht das Setzen ab.

## Projektstruktur

- **src/AoE.Core**: MonoGame-unabhängige Spiellogik (Kampf, Wirtschaft, Forschung, Zeitalter,
  Karte, Wegfindung, KI)
- **AgeOfEvolutions/**: MonoGame-Spiel mit den Plattformprojekten DesktopGL und WindowsDX
- **tests/AoE.Tests**: Unit-Tests
- **demo/**: Kleine Konsolen-Testapp
- **docs/**: Dokumentation
- **tools/**: Hilfswerkzeuge — Prüfprogramme für Karte (`kartenpruefung`), Spielablauf
  (`spielablauf`) und KI (`ai-pruefung`), der Harness für lokale Ollama-Agents, `tools/bilder`
  für die Spielgrafik und `tools/klang` für die Geräusche

## Zielplattformen

- **DesktopGL**: Plattformübergreifender Pfad für Windows, macOS und Linux
- **WindowsDX**: Zusätzliche reine Windows-Variante
- Android und iOS werden nicht unterstützt (die entsprechenden Projekte der MonoGame-Vorlage wurden am 2026-09-23 entfernt)

## Herunterladen und Starten

Fertige Pakete für Windows, macOS (Apple Silicon `osx-arm64`, Intel `osx-x64`) und Linux liegen unter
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

Auf einem anderen Mac blockiert macOS das heruntergeladene Spiel zunächst, weil es nicht signiert
ist, und meldet, es sei beschädigt oder könne nicht geöffnet werden. Nach dem Entpacken deshalb
einmal im Terminal die Quarantäne-Markierung vom ganzen Ordner entfernen, dann starten:

```bash
xattr -cr ~/Downloads/osx-arm64
cd ~/Downloads/osx-arm64 && ./AgeOfEvolutions
```

Liegt der Ordner woanders, den Pfad anpassen - oder den Ordner ins Terminal ziehen. Wer im Terminal
mit `unzip` statt im Finder entpackt, muss das Programm zusätzlich ausführbar machen:
`chmod +x osx-arm64/AgeOfEvolutions`.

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
| `--both` | Beide Seiten spielt die KI, KI gegen KI |
| `--test` | Ganze Karte ohne Nebel, Gegner rot auf der Minimap |
| `--api [port]` | Lokale HTTP-Schnittstelle zum Spielen per Skript oder Sprachmodell (Standard 8080); das Spiel läuft dann auch weiter, wenn sein Fenster nicht vorn ist |
| `--tempo n` | Spieltempo 1 bis 8, zum Testen |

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
dotnet run --project tools/kartenpruefung -- wild rohstoffe start    # Kartengenerierung, 50 Karten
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
- [Der Computergegner in Age of Empires](docs/AoE-Computergegner.md) — und wie unsere KI dazu steht
- [Claude gegen die Spiel-KI](docs/KI-Partie.md) — das Spiel im Spiel testen
- [Projektstruktur](docs/PROJEKT_STRUKTUR.md)
- [TODO](TODO.md)
