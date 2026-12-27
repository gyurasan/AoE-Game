namespace AgeOfEvolutions.Net;

public enum AccountResult { Ok, BadKey, BadName, NameTaken, BadPassword, WrongLogin, TooMany }

/// <summary>Anmelden mit Name und Passwort. <paramref name="Key"/> nur, um ein Konto anzulegen.</summary>
public sealed record Credentials(string? Name, string? Password, string? Key = null);

/// <summary>Angemeldet. <paramref name="Ticket"/> weist jede weitere Anfrage aus und ersetzt das Passwort.</summary>
public sealed record SignedIn(string Name, string Ticket);

public sealed record Refusal(AccountResult Error);