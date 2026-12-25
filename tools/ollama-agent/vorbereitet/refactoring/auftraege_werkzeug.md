## RF0a Werkzeug zerlegen: Plan lesen und Ablauf
schreibt: tools/zerlegen/Plan.cs tools/zerlegen/Program.cs
prüft: dotnet build tools/zerlegen --nologo -v q
Aufgabe RF0a: Fülle in tools/zerlegen zwei Dateien aus. Die Verträge stehen in den Kommentaren des Gerüsts, die Signaturen bleiben genau so. Schreibe beide Dateien mit write_file vollständig neu, danach sofort finish. Überlege kurz, die Aufgabe ist einfach.

1) Plan.cs: nur den Rumpf von Plan.Lies, der Rest bleibt wörtlich stehen. Nimm JsonDocument. klasse kann null sein.

2) Program.cs: oberste Anweisungen, der Kopfkommentar bleibt stehen. Ablauf in einem try, das ZerlegeFehler, IOException und JsonException fängt, die Meldung auf Console.Error schreibt und 1 zurückgibt:
- Ist args[0] "--liste": Quelltext.Lies(args[1]), je Teil eine Zeile Von, Bis, Typ, Art, Name mit Tabulator getrennt, Ende 0.
- Sonst: args[0] ist der Plan, dazu --wurzel <ordner> (Pflicht, sonst Aufruf zeigen und 1) und wahlweise --schritt <zahl>.
- Für jede PlanQuelle: pfad = Wurzel + Quelle, Quelltext.Lies(pfad), Zerleger.Zerlege(q, quelltext, Path.GetFileName(pfad), hinweise). Die Ergebnisse mit vollem Pfad in einem Dictionary sammeln. Gibt es eine Zieldatei schon und ist sie nicht die Quelle selbst, ist das ein ZerlegeFehler.
- Erst wenn alle Quellen fertig sind, schreiben: File.WriteAllText mit new UTF8Encoding(false), null heißt File.Delete.
- Dann Putzer.Putze(wurzel, Pfade der geschriebenen Dateien relativ zur Wurzel mit "/").
- Zum Schluss jeden Hinweis ausgeben und je Quelle eine Zeile: Quelle, Zahl der Dateien, Zeilen der größten Datei. Ende 0.

## RF0b Werkzeug zerlegen: Teile einer Datei finden
schreibt: tools/zerlegen/Quelltext.cs
prüft: dotnet build tools/zerlegen --nologo -v q | py tools/ollama-agent/vorbereitet/refactoring/pruefe_teile.py
Aufgabe RF0b: Fülle in tools/zerlegen/Quelltext.cs die Rümpfe von Quelltext.Lies und Quelltext.Text aus. Der Vertrag steht in den Kommentaren des Gerüsts, alles andere bleibt wörtlich stehen; private Hilfsmethoden sind erlaubt. Schreibe die Datei mit write_file vollständig neu, danach sofort finish. Überlege kurz.

Hinweise:
- Zeilennummer einer Position: tree.GetLineSpan(new TextSpan(pos, 0)).StartLinePosition.Line + 1 (using Microsoft.CodeAnalysis.Text).
- Die Mitglieder: MethodDeclarationSyntax, ConstructorDeclarationSyntax, PropertyDeclarationSyntax, FieldDeclarationSyntax (Declaration.Variables), BaseTypeDeclarationSyntax (Klasse, Struct, Record, Interface, Enum). Delegates und anderes: Art "typ" mit ihrem Namen, wenn sie einen haben, sonst ZerlegeFehler mit Zeile.
- Für einen Typ der obersten Ebene erst der Teil selbst (Typ "", Art typ), dann, wenn er ein TypeDeclarationSyntax ist, seine Mitglieder mit Typ = sein Name. Ein innerer Typ ist nur ein Teil (Art typ, Name "Aussen.Innen").
- Modifiers, ReturnType, ParameterList als Text: ToString(), danach Regex.Replace(text, @"\s+", " ").Trim().

## RF0c Werkzeug zerlegen: using-Zeilen putzen
schreibt: tools/zerlegen/Putzer.cs
prüft: dotnet build tools/zerlegen --nologo -v q
Aufgabe RF0c: Fülle in tools/zerlegen/Putzer.cs den Rumpf von Putzer.Putze aus. Der Vertrag steht im Kommentar des Gerüsts, alles andere bleibt wörtlich stehen; private Hilfsmethoden sind erlaubt. Schreibe die Datei mit write_file vollständig neu, danach sofort finish. Überlege kurz.

- Inhalt von .globalconfig: zwei Zeilen, `is_global = true` und `dotnet_diagnostic.IDE0005.severity = warning`.
- Ein Projekt ist betroffen, wenn mindestens eine Datei im Ordner des Projekts liegt (Pfad des Projekts ohne den Dateinamen, mit "/" am Ende).
- Je betroffenem Projekt zwei Aufrufe mit Arbeitsordner wurzel: `dotnet restore <projekt>`, dann `dotnet format style <projekt> --diagnostics IDE0005 --severity warn --no-restore --include <nur die Dateien dieses Projekts, jede ein eigenes Argument>`. Niemals ohne --include.
- Aufrufe mit ProcessStartInfo.ArgumentList, Ausgabe umleiten und beide Ströme lesen, ohne dass sich der Prozess aufhängt. Endet ein Aufruf nicht mit 0: ZerlegeFehler mit Befehl und Ausgabe.
- Löschen von .globalconfig in finally.

## RF0d Werkzeug zerlegen: Teile verteilen
schreibt: tools/zerlegen/Zerleger.cs
prüft: dotnet build tools/zerlegen --nologo -v q | py tools/ollama-agent/vorbereitet/refactoring/pruefe_werkzeug.py
Aufgabe RF0d: Fülle in tools/zerlegen/Zerleger.cs den Rumpf von Zerleger.Zerlege aus. Der Vertrag steht im Kommentar des Gerüsts, die Signatur bleibt; private Hilfsmethoden sind erwünscht. Schreibe die Datei mit write_file vollständig neu, höchstens 200 Zeilen, danach sofort finish. Überlege kurz, der Ablauf steht hier vollständig.

KOPF jeder neuen Datei: die Usings der Quelle, je eine Zeile, Leerzeile, dann der Namensraum und eine Leerzeile, wenn es einen gibt. Gibt es keine Usings, beginnt die Datei mit dem Namensraum.

TEIL ZUM PLAN FINDEN: über den Namen (PlanTeil.Name == Teil.Name) unter den Kandidaten. Kandidaten einer PlanDatei:
- beginnt die Art aller ihrer Teile mit "typ" und hat keiner einen Punkt im Namen: Teile mit Typ "" und Art typ. Das ist eine TYPDATEI: Kopf, dann die Texte der Typen, keine Klasse darum.
- sonst bei Art "partial": Teile mit Typ == plan.Klasse. Bei "lokale Funktionen in Klasse": Teile mit Typ "" und Art lokal.
Die Teile stehen in der neuen Datei in der Reihenfolge der Quelle (nach Von), mit einer Leerzeile dazwischen.

ART "partial":
- Klassenzeile der Quelle: die Zeile, auf die ^(public|internal)[a-z ]* class NAME\b passt (NAME = plan.Klasse). Modifizierer = der Text vor " class ", dazu " partial", falls das Wort fehlt.
- Neue Datei: Kopf, "{Modifizierer} class {Klasse}" ohne Basisklasse, "{", Teile, "}".
- Die PlanDatei, deren Name gleich name ist, ist der Rest: Ihre Teile bleiben in der Quelle. Prüfe nur, ob es sie gibt.
- Rest der Quelle: alle Zeilen außer denen der verschobenen Teile, in der Klassenzeile " class " durch " partial class " ersetzt, falls partial fehlt.

ART "lokale Funktionen in Klasse":
- Neue Datei: Kopf, "static partial class {Klasse}", "{", Teile, "}".
- Im Text jedes Teils wird nur beim ersten Vorkommen von ^( *)static  (Regex mit Multiline) aus static internal static.
- Danach rückt jede nicht leere Zeile des Teils vier Leerzeichen ein, außer wenn die Zeile mit static schon eingerückt war.
- Rest der Quelle wie oben, aber ohne Klassenzeile; dafür kommt hinter die letzte Zeile, die mit "using " beginnt, die Zeile "using static {Klasse};".

ART "je Typ": nur Typdateien. Enthält der Plan keine Datei mit dem Namen name, ist das Ergebnis für name null. Jeder Typ der Quelle (Typ "", Art typ) muss im Plan stehen.

HINWEISE: Bei "partial" jeder Teil mit Typ == plan.Klasse, bei "lokale Funktionen in Klasse" jeder Teil mit Typ "" und Art lokal, der in keiner PlanDatei steht: "{Quelle}: {Name} steht nicht im Plan und bleibt".

INHALT FERTIG MACHEN: drei oder mehr \n hintereinander werden zu zwei, am Ende genau ein \n.

## RF0e Werkzeug zerlegen: drei Nachbesserungen
schreibt: tools/zerlegen/Program.cs tools/zerlegen/Quelltext.cs
prüft: dotnet build tools/zerlegen --nologo -v q | py tools/ollama-agent/vorbereitet/refactoring/pruefe_teile.py | py tools/ollama-agent/vorbereitet/refactoring/pruefe_werkzeug.py
Aufgabe RF0e: Drei kleine Ersetzungen mit replace_in_file. Jeder SUCHTEXT kommt genau einmal vor. Nichts anderes ändern, jede Ersetzung nur einmal, danach sofort finish.

1) tools/zerlegen/Program.cs. SUCHTEXT: Math.Max(großte,
ERSATZ: derselbe Text mit dem richtig geschriebenen Namen der Variable, größte.

2) tools/zerlegen/Program.cs. SUCHTEXT: string zielPfad = Path.Combine(wurzel, ergebnis.Key);
ERSATZ: Die Zieldatei liegt im Ordner der Quelldatei, nicht in der Wurzel: statt wurzel der Ordner von quellPfad (Path.GetDirectoryName).

3) tools/zerlegen/Quelltext.cs. SUCHTEXT:
        EnumMemberDeclarationSyntax enumMitglied => enumMitglied.Identifier.Text,
ERSATZ: davor zwei neue Zeilen, der SUCHTEXT bleibt dahinter stehen: für IndexerDeclarationSyntax der Name "this" mit der Parameterliste, für OperatorDeclarationSyntax der Name "operator " mit OperatorToken und Parameterliste; beide Texte durch die vorhandene Methode Kompakt.
