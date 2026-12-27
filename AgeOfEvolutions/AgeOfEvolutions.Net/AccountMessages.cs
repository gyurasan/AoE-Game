using System.Text.RegularExpressions;

namespace AgeOfEvolutions.Net;

public enum AccountResult { Ok, BadKey, BadName, NameTaken, BadPassword, WrongLogin, TooMany, BadEmail, EmailTaken }

/// <summary>Anmelden mit E-Mail-Adresse und Passwort. <paramref name="Key"/> und <paramref name="Name"/> nur, um ein Konto anzulegen; der
/// Name ist der, den die anderen sehen.</summary>
public sealed record Credentials(string? Email, string? Password, string? Key = null, string? Name = null);

/// <summary>Ob es zu einer E-Mail-Adresse schon ein Konto gibt.</summary>
public sealed record AccountCheck(bool Known);

/// <summary>Angemeldet. <paramref name="Ticket"/> weist jede weitere Anfrage aus und ersetzt das Passwort.</summary>
public sealed record SignedIn(string Name, string Ticket);

public sealed record Refusal(AccountResult Error);

public static partial class AccountRules
{
    public const int MAX_EMAIL = 254;

    /// <summary>Ob es wie eine E-Mail-Adresse aussieht. Ob es sie gibt, prüft niemand: Es wird nichts dorthin geschickt.</summary>
    public static bool IsEmail(string? text) => text is { Length: <= MAX_EMAIL } && EmailPattern().IsMatch(text);

    [GeneratedRegex(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$")]
    private static partial Regex EmailPattern();
}
