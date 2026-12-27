using System.Text.RegularExpressions;

namespace AgeOfEvolutions.Net;

public enum AccountResult { Ok, BadKey, BadName, NameTaken, BadPassword, WrongLogin, TooMany, BadEmail, EmailTaken, External, Expired, Locked }

/// <summary>Anmelden mit E-Mail-Adresse und Passwort. <paramref name="Key"/> und <paramref name="Name"/> nur, um ein Konto anzulegen; der
/// Name ist der, den die anderen sehen. <paramref name="Pending"/> steht statt Adresse und neuem Passwort: Google oder Microsoft haben die
/// Person schon erkannt, siehe <see cref="ExternalAnswer"/>.</summary>
public sealed record Credentials(string? Email, string? Password, string? Key = null, string? Name = null, string? Pending = null);

/// <summary>Ob es zu einer E-Mail-Adresse schon ein Konto gibt.</summary>
/// <param name="HasPassword">Falsch: Das Konto meldet sich nur mit Google oder Microsoft an.</param>
public sealed record AccountCheck(bool Known, bool HasPassword = true);

/// <summary>Womit man sich außer mit einem Passwort anmelden kann: die Kennung des Spiels beim jeweiligen Anbieter, null: gar nicht.</summary>
public sealed record SignInWays(string? Google, string? Microsoft)
{
    public const string GOOGLE = "google", MICROSOFT = "microsoft";
}

/// <summary>Was der Browser dem Spiel nach der Anmeldung bei Google oder Microsoft gibt. Erst der Eingang tauscht es dort gegen die Person ein.</summary>
public sealed record ExternalLogin(string? Provider, string? Code, string? Verifier, string? Redirect);

/// <summary>Mit <paramref name="Account"/> ist man angemeldet. Sonst fehlt noch etwas, und <paramref name="Pending"/> merkt sich so lange, wer
/// es ist: das Passwort, um ein vorhandenes Konto zu verknüpfen (<paramref name="Known"/>), nur ein Name (<paramref name="Invited"/>) oder ein Key.</summary>
public sealed record ExternalAnswer(SignedIn? Account, string? Pending, string Email, bool Known, bool HasPassword, bool Invited);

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
