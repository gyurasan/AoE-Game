using System.Collections.Generic;
using System.Globalization;

namespace AgeOfEvolutions.Core.Localization;

/// <summary>Sprache der Oberfläche (Einstellung UiLanguage): Deutsch ist der Standard.</summary>
public enum UiLanguage
{
    Deutsch = 0,
    English = 1,
}

/// <summary>
/// Sprachwahl der Oberfläche (Nutzer 2026-12-13: „Im Hauptfenster sollte die Sprache auswählbar
/// angezeigt werden. Deutsch (default) und Englisch“).
///
/// Der Spielcode bleibt deutsch: Texte stehen auf Deutsch im Code, und deutsche Namen dienen
/// zugleich als Kennungen (<c>b.Type == "Mühle"</c>, Bilder je Name). Übersetzt wird erst bei der
/// Anzeige: <see cref="T"/> für einen festen Text oder Namen, <see cref="F"/> für einen Text mit
/// Platzhaltern ({0}, {1:00} wie string.Format). Auf Deutsch geben beide den Text unverändert
/// zurück; auf Englisch die Übersetzung aus <see cref="EnglishTexts"/> (Lang.En.cs).
///
/// VERTRAG:
/// - Current == Deutsch: T(text) == text, F(format, args) == string.Format(format, args).
/// - Current == English: T(text) ist die englische Übersetzung, fehlt sie, der deutsche Text
///   (und er landet in <see cref="Missing"/>); ein Text, der schon Englisch ist (ein Wert des
///   Wörterbuchs), bleibt ohne Vermerk, wie er ist. F formatiert T(format).
/// - null bleibt null.
/// Die Prüfung LangTests liest den Quelltext: jeder Text in Lang.T("…") und Lang.F("…") muss im
/// Wörterbuch stehen, und kein deutscher Anzeigetext darf ohne Lang im Spielcode stehen.
/// </summary>
public static partial class Lang
{
    /// <summary>Die Sprache der Oberfläche; das Spiel stellt sie beim Start aus den Einstellungen ein.</summary>
    public static UiLanguage Current { get; set; } = UiLanguage.Deutsch;

    /// <summary>Ob die Oberfläche englisch ist.</summary>
    public static bool IsEnglish => Current == UiLanguage.English;

    private static readonly HashSet<string> _missing = new();
    private static HashSet<string> _englishValues;

    /// <summary>Die Übersetzungen Deutsch → Englisch.</summary>
    public static IReadOnlyDictionary<string, string> EnglishTexts => EN;

    /// <summary>Texte, die auf Englisch angefragt wurden und keine Übersetzung haben.</summary>
    public static IReadOnlyCollection<string> Missing
    {
        get { lock (_missing) return new List<string>(_missing); }
    }

    /// <summary>Der Text <paramref name="german"/> in der eingestellten Sprache.</summary>
    public static string T(string german)
    {
        if (german is null || Current == UiLanguage.Deutsch)
            return german;
        if (EN.TryGetValue(german, out var english))
            return english;
        _englishValues ??= new HashSet<string>(EN.Values);
        if (!_englishValues.Contains(german))
            lock (_missing) _missing.Add(german);
        return german;
    }

    /// <summary>
    /// Markiert einen Text, der erst später über <see cref="T"/> angezeigt wird (Tabellen,
    /// Konstanten): gibt ihn unverändert zurück; die Prüfung verlangt seine Übersetzung.
    /// </summary>
    public static string N(string german) => german;

    /// <summary>Der Text mit Platzhaltern <paramref name="germanFormat"/> in der eingestellten Sprache, ausgefüllt.</summary>
    public static string F(string germanFormat, params object[] args)
        => string.Format(CultureInfo.CurrentCulture, T(germanFormat), args);

    /// <summary>„Sprache: Deutsch“ bzw. „Language: English“ - der Eintrag im Hauptmenü.</summary>
    public static string MenuEntry => IsEnglish ? "Language: English" : "Sprache: Deutsch";
}
