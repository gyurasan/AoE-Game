using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Gate;

/// <summary>Eine Person, wie Google oder Microsoft sie kennen. <paramref name="Login"/> bleibt immer gleich, die Adresse kann sich ändern.</summary>
/// <param name="Verified">Der Anbieter hat geprüft, dass ihr die Adresse gehört.</param>
public sealed record Identity(string Login, string Email, bool Verified);

/// <summary>
/// Tauscht das, was der Browser dem Spiel gegeben hat, bei Google oder Microsoft gegen die Person ein. Wer noch kein Konto hat, den
/// merkt es sich eine Weile, bis Key und Name da sind.
/// </summary>
public sealed class ExternalLogins : IDisposable
{
    public static readonly TimeSpan Patience = TimeSpan.FromMinutes(15);
    private const int MAX_PENDING = 1000;

    private sealed record Provider(string ClientId, string Secret, Uri Exchange, params string[] Issuers);
    private sealed record Exchanged([property: JsonPropertyName("id_token")] string? IdToken);
    private sealed record Refused([property: JsonPropertyName("error")] string? Error);
    private sealed record Claims(
        [property: JsonPropertyName("iss")] string? Issuer,
        [property: JsonPropertyName("aud")] string? Audience,
        [property: JsonPropertyName("sub")] string? Subject,
        [property: JsonPropertyName("exp")] long Expires,
        [property: JsonPropertyName("email")] string? Email,
        [property: JsonPropertyName("email_verified")] JsonElement Verified);

    private readonly HttpClient _http = new(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = 64 * 1024 };
    private readonly Dictionary<string, Provider> _providers = [];
    private readonly Dictionary<string, (Identity Who, DateTime Until)> _pending = [];
    private readonly ILogger _log;
    private readonly Func<DateTime> _now;

    public ExternalLogins(GateOptions options, ILogger log, Func<DateTime>? now = null)
    {
        (_log, _now) = (log, now ?? (() => DateTime.UtcNow));
        if (options.GoogleId.Length > 0)
            _providers[SignInWays.GOOGLE] = new Provider(options.GoogleId, options.GoogleSecret, options.GoogleExchange, "https://accounts.google.com", "accounts.google.com");
        if (options.MicrosoftId.Length > 0)
            _providers[SignInWays.MICROSOFT] = new Provider(options.MicrosoftId, "", options.MicrosoftExchange, "https://login.microsoftonline.com/9188040d-6c67-4c5b-b112-36a304b66dad/v2.0");
    }

    public SignInWays Ways => new(_providers.GetValueOrDefault(SignInWays.GOOGLE)?.ClientId, _providers.GetValueOrDefault(SignInWays.MICROSOFT)?.ClientId);

    /// <summary>Wer sich im Browser angemeldet hat, oder null: Der Anbieter bestätigt es nicht.</summary>
    public async Task<Identity?> IdentifyAsync(ExternalLogin sent, CancellationToken cancel)
    {
        if (!_providers.TryGetValue(sent.Provider ?? "", out var provider) || sent is not { Code.Length: > 0, Verifier.Length: > 0, Redirect.Length: > 0 })
            return null;
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = provider.ClientId,
            ["code"] = sent.Code,
            ["code_verifier"] = sent.Verifier,
            ["redirect_uri"] = sent.Redirect,
        };
        if (provider.Secret.Length > 0)
            form["client_secret"] = provider.Secret;
        try
        {
            using var answer = await _http.PostAsync(provider.Exchange, new FormUrlEncodedContent(form), cancel);
            if (!answer.IsSuccessStatusCode)
            {
                _log.LogWarning("{Provider} lehnt ab: {Error}", sent.Provider, (await answer.Content.ReadFromJsonAsync<Refused>(cancel))?.Error);
                return null;
            }
            // Der Ausweis kommt über TLS direkt vom Anbieter, darum genügt der Inhalt ohne Unterschrift (OpenID Connect Core, 3.1.3.7)
            string[] parts = ((await answer.Content.ReadFromJsonAsync<Exchanged>(cancel))?.IdToken ?? "").Split('.');
            var claims = parts.Length == 3 ? JsonSerializer.Deserialize<Claims>(Base64Url.DecodeFromChars(parts[1])) : null;
            if (claims is not { Subject.Length: > 0 } || claims.Audience != provider.ClientId || !provider.Issuers.Contains(claims.Issuer)
                || DateTimeOffset.FromUnixTimeSeconds(claims.Expires) <= _now())
            {
                _log.LogWarning("Der Ausweis von {Provider} gilt nicht", sent.Provider);
                return null;
            }
            // Microsoft sagt selbst, dass auf die Adresse kein Verlass ist
            bool verified = sent.Provider == SignInWays.GOOGLE && claims.Verified.ValueKind == JsonValueKind.True;
            return new Identity($"{sent.Provider}:{claims.Subject}", claims.Email?.Trim() ?? "", verified);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or FormatException or ArgumentOutOfRangeException)
        {
            _log.LogWarning("{Provider} antwortet nicht richtig: {Error}", sent.Provider, ex.GetType().Name);
            return null;
        }
    }

    /// <summary>Merkt sich die Person; wer den Rückgabewert schickt, ist sie.</summary>
    public string Remember(Identity who)
    {
        string pending = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        lock (_pending)
        {
            foreach (string old in _pending.Where(p => p.Value.Until <= _now()).Select(p => p.Key).ToArray())
                _pending.Remove(old);
            if (_pending.Count >= MAX_PENDING)
                _pending.Remove(_pending.MinBy(p => p.Value.Until).Key);
            _pending[pending] = (who, _now() + Patience);
        }
        return pending;
    }

    public Identity? Find(string pending)
    {
        lock (_pending)
            return _pending.TryGetValue(pending, out var found) && found.Until > _now() ? found.Who : null;
    }

    public void Forget(string pending)
    {
        lock (_pending)
            _pending.Remove(pending);
    }

    public void Dispose() => _http.Dispose();
}
