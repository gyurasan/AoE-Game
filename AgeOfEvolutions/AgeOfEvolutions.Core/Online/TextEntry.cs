namespace AgeOfEvolutions.Core.Online;

/// <summary>
/// Inhalt eines Menü-Eingabefelds (Adresse, Passwort), ohne Zeichnen.
/// </summary>
public sealed class TextEntry
{
    private readonly int _maxLength;

    /// <summary>
    /// Erzeugt ein Eingabefeld mit Maximallänge und optionalem Geheimmodus.
    /// </summary>
    public TextEntry(int maxLength, bool secret = false, string text = "")
    {
        _maxLength = maxLength;
        IsSecret = secret;
        string initial = text ?? "";
        Text = initial.Length <= maxLength ? initial : initial.Substring(0, maxLength);
    }

    /// <summary>
    /// Aktueller Text des Felds.
    /// </summary>
    public string Text { get; private set; }

    /// <summary>
    /// Ob das Feld als Passwort (Sterne) angezeigt wird.
    /// </summary>
    public bool IsSecret { get; set; }

    /// <summary>
    /// Angezeigter Text: bei Geheimmodus Sterne, sonst der Klartext.
    /// </summary>
    public string Shown
    {
        get { return IsSecret ? new string('*', Text.Length) : Text; }
    }

    /// <summary>
    /// Ein Zeichen eingeben: Rücktaste löscht, Steuerzeichen werden ignoriert.
    /// </summary>
    public void Type(char c)
    {
        if (c == '\b')
        {
            if (Text.Length > 0)
            {
                Text = Text.Substring(0, Text.Length - 1);
            }
            return;
        }
        if (char.IsControl(c))
        {
            return;
        }
        if (Text.Length < _maxLength)
        {
            Text += c;
        }
    }

    /// <summary>
    /// Text einfügen: erste nicht leere Zeile, getrimmt, zeichenweise über Type.
    /// </summary>
    public void Paste(string text)
    {
        if (text == null)
        {
            return;
        }
        string[] lines = text.Split('\r', '\n');
        foreach (string line in lines)
        {
            if (line.Length > 0)
            {
                string trimmed = line.Trim();
                foreach (char c in trimmed)
                {
                    Type(c);
                }
                return;
            }
        }
    }

    /// <summary>
    /// Feld leeren.
    /// </summary>
    public void Clear()
    {
        Text = "";
    }
}
