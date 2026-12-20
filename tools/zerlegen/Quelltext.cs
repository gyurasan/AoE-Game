using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

/// <summary>
/// Ein Teil der Quelldatei, Zeilen Von bis Bis (ab 1, beide eingeschlossen, mit den Kommentaren darüber). Typ: Name der
/// umgebenden Klasse, "" für die oberste Ebene. Art: methode, konstruktor, eigenschaft, feld, lokal oder typ. Name:
/// bei methode und lokal $"{Modifiers} {ReturnType} {Identifier}{ParameterList}", bei konstruktor $"{Identifier}{ParameterList}",
/// jeder Leerraum auf ein Leerzeichen gekürzt; bei feld die Namen der Variablen mit "," ohne Leerzeichen; bei eigenschaft
/// der Name; bei typ der Name, bei einem inneren Typ "Aussen.Innen".
/// </summary>
record Teil(string Typ, string Art, string Name, int Von, int Bis);

/// <summary>Eine gelesene Quelldatei: ihre Zeilen, using-Zeilen, Namensraum und alle Teile.</summary>
class Quelltext
{
    /// <summary>Die Zeilen ohne Zeilenende; Zeilen[0] ist Zeile 1.</summary>
    public string[] Zeilen { get; private set; }

    /// <summary>Alle Zeilen, die mit "using " beginnen, in ihrer Reihenfolge.</summary>
    public List<string> Usings { get; private set; }

    /// <summary>Die Zeile "namespace …;" oder null.</summary>
    public string Namensraum { get; private set; }

    /// <summary>
    /// Teile der obersten Ebene (Typen, lokale Funktionen) und die Mitglieder jeder Klasse und jedes Structs der obersten
    /// Ebene, in der Reihenfolge der Datei. In innere Typen geht es nicht hinein.
    /// </summary>
    public List<Teil> Teile { get; } = new();

    /// <summary>
    /// Liest die Datei (UTF-8, ein BOM fällt weg, \r\n wird \n) und füllt alles. Geparst wird mit
    /// new CSharpParseOptions(LanguageVersion.Preview). Von ist die Zeile von node.FullSpan.Start, Bis die von node.Span.End.
    /// Lokale Funktionen sind GlobalStatementSyntax mit einem LocalFunctionStatementSyntax; andere Anweisungen der obersten
    /// Ebene sind keine Teile. Der Namensraum (BaseNamespaceDeclarationSyntax) wird durchlaufen und zählt nicht zum Typ.
    /// </summary>
    public static Quelltext Lies(string pfad)
    {
        string text = File.ReadAllText(pfad, System.Text.Encoding.UTF8);
        if (text.Length > 0 && text[0] == '\uFEFF')
        {
            text = text.Substring(1);
        }

        text = text.Replace("\r\n", "\n");
        string[] zeilen = text.Split('\n');
        SyntaxTree tree = CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Preview));
        CompilationUnitSyntax root = (CompilationUnitSyntax)tree.GetRoot();
        Quelltext quelle = new()
        {
            Zeilen = zeilen,
            Usings = zeilen.Where(zeile => zeile.StartsWith("using ", StringComparison.Ordinal)).ToList(),
        };

        BaseNamespaceDeclarationSyntax? namensraum = root.DescendantNodes()
            .OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault();
        if (namensraum != null)
        {
            quelle.Namensraum = zeilen[Zeile(tree, namensraum.Span.Start) - 1];
        }

        foreach (MemberDeclarationSyntax member in root.Members)
        {
            quelle.ObereEbeneHinzufuegen(tree, member);
        }

        return quelle;
    }

    /// <summary>Die Zeilen des Teils, mit \n verbunden, ohne Leerzeilen am Anfang und am Ende.</summary>
    public string Text(Teil teil)
    {
        int von = teil.Von - 1;
        int bis = teil.Bis;
        while (von < bis && string.IsNullOrWhiteSpace(Zeilen[von]))
        {
            von++;
        }

        while (bis > von && string.IsNullOrWhiteSpace(Zeilen[bis - 1]))
        {
            bis--;
        }

        return string.Join("\n", Zeilen.Skip(von).Take(bis - von));
    }

    void ObereEbeneHinzufuegen(SyntaxTree tree, MemberDeclarationSyntax node)
    {
        switch (node)
        {
            case BaseNamespaceDeclarationSyntax ns:
                foreach (MemberDeclarationSyntax member in ns.Members)
                {
                    ObereEbeneHinzufuegen(tree, member);
                }

                break;
            case BaseTypeDeclarationSyntax type:
                TypHinzufuegen(tree, type, "", true);
                break;
            case GlobalStatementSyntax global when global.Statement is LocalFunctionStatementSyntax lokal:
                Teile.Add(TeilErstellen(tree, "", "lokal", LokaleFunktionName(lokal), lokal));
                break;
            case GlobalStatementSyntax:
                break;
            default:
                string? name = AndererName(node);
                if (name == null)
                {
                    throw new ZerlegeFehler($"Zeile {Zeile(tree, node.Span.Start)}: Mitglied ohne Namen.");
                }

                Teile.Add(TeilErstellen(tree, "", "typ", name, node));
                break;
        }
    }

    void TypHinzufuegen(SyntaxTree tree, BaseTypeDeclarationSyntax type, string aussen, bool oberste)
    {
        string name = oberste ? type.Identifier.Text : $"{aussen}.{type.Identifier.Text}";
        string typ = oberste ? "" : aussen;
        Teile.Add(TeilErstellen(tree, typ, "typ", name, type));
        if (oberste && type is TypeDeclarationSyntax declaration)
        {
            foreach (MemberDeclarationSyntax member in declaration.Members)
            {
                MitgliedHinzufuegen(tree, member, type.Identifier.Text);
            }
        }
    }

    void MitgliedHinzufuegen(SyntaxTree tree, MemberDeclarationSyntax node, string typ)
    {
        switch (node)
        {
            case MethodDeclarationSyntax methode:
                Teile.Add(TeilErstellen(tree, typ, "methode", MethodeName(methode), methode));
                break;
            case ConstructorDeclarationSyntax konstructor:
                Teile.Add(TeilErstellen(tree, typ, "konstruktor", KonstruktorName(konstructor), konstructor));
                break;
            case PropertyDeclarationSyntax eigenschaft:
                Teile.Add(TeilErstellen(tree, typ, "eigenschaft", eigenschaft.Identifier.Text, eigenschaft));
                break;
            case FieldDeclarationSyntax feld:
                string feldName = string.Join(",", feld.Declaration.Variables.Select(variable => variable.Identifier.Text));
                Teile.Add(TeilErstellen(tree, typ, "feld", feldName, feld));
                break;
            case BaseTypeDeclarationSyntax inner:
                TypHinzufuegen(tree, inner, typ, false);
                break;
            default:
                string? name = AndererName(node);
                if (name == null)
                {
                    throw new ZerlegeFehler($"Zeile {Zeile(tree, node.Span.Start)}: Mitglied ohne Namen.");
                }

                Teile.Add(TeilErstellen(tree, typ, "typ", name, node));
                break;
        }
    }

    static string? AndererName(MemberDeclarationSyntax node) => node switch
    {
        DelegateDeclarationSyntax del => del.Identifier.Text,
        EventDeclarationSyntax ereignis => ereignis.Identifier.Text,
        EventFieldDeclarationSyntax ereignisFeld =>
            string.Join(",", ereignisFeld.Declaration.Variables.Select(variable => variable.Identifier.Text)),
        IndexerDeclarationSyntax indexer => Kompakt("this" + indexer.ParameterList),
        OperatorDeclarationSyntax operation => Kompakt("operator " + operation.OperatorToken + operation.ParameterList),
        EnumMemberDeclarationSyntax enumMitglied => enumMitglied.Identifier.Text,
        DestructorDeclarationSyntax destruktor => destruktor.Identifier.Text,
        _ => null,
    };

    static Teil TeilErstellen(SyntaxTree tree, string typ, string art, string name, SyntaxNode node) =>
        new(typ, art, name, Zeile(tree, node.FullSpan.Start), Zeile(tree, node.Span.End));

    static int Zeile(SyntaxTree tree, int position) =>
        tree.GetLineSpan(new TextSpan(position, 0)).StartLinePosition.Line + 1;

    static string Kompakt(string text) => Regex.Replace(text, @"\s+", " ").Trim();

    static string MethodeName(MethodDeclarationSyntax node) =>
        Kompakt($"{node.Modifiers.ToString()} {node.ReturnType.ToString()} {node.Identifier}{node.ParameterList.ToString()}");

    static string LokaleFunktionName(LocalFunctionStatementSyntax node) =>
        Kompakt($"{node.Modifiers.ToString()} {node.ReturnType.ToString()} {node.Identifier}{node.ParameterList.ToString()}");

    static string KonstruktorName(ConstructorDeclarationSyntax node) =>
        Kompakt($"{node.Identifier}{node.ParameterList.ToString()}");
}
