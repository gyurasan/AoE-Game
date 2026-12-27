using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Core.Online;

/// <summary>
/// Der Eingang im Internet: anmelden, Konto erstellen und die gemeinsame Lobby der Spielserver dahinter. Wirft nie, wenn er nicht
/// antwortet, sondern meldet es im Ergebnis.
/// </summary>
public sealed class GateClient : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    // Ohne Umleitungen: Der Schein geht nur an die eingegebene Adresse
    private readonly HttpClient _http = new(new SocketsHttpHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(10),
        MaxResponseContentBufferSize = 1024 * 1024,
    };
    private readonly Uri _address;

    /// <param name="address">Wie von <see cref="ServerAddress"/>, also mit ws oder wss.</param>
    public GateClient(Uri address)
    {
        _address = address;
        _http.BaseAddress = new UriBuilder(address) { Scheme = address.Scheme == "wss" ? "https" : "http", Path = "/" }.Uri;
    }

    /// <summary>Verschlüsselt oder im eigenen Netz. Sonst dürfen weder Passwort noch Schein hinaus.</summary>
    public bool IsSafe => _address.Scheme == "wss" || ServerAddress.IsLocal(_address.Host);

    /// <summary>Ob dort ein Eingang steht: Er verlangt für die Lobby eine Anmeldung, ein einzelner Spielserver kennt sie nicht.</summary>
    public async Task<bool> IsGateAsync()
    {
        try
        {
            using var answer = await _http.GetAsync("api/lobby", HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
            return answer.StatusCode == HttpStatusCode.Unauthorized;
        }
        catch (Exception ex) when (IsFailure(ex))
        {
            return false;
        }
    }

    /// <summary>Ob es zu der Adresse schon ein Konto gibt; mit <paramref name="key"/> auch, ob er noch gilt. Result ist null, wenn der
    /// Eingang nicht antwortet.</summary>
    public Task<(AccountResult? Result, AccountCheck Check)> CheckAsync(string email, string key = null)
        => AskAsync<Credentials, AccountCheck>("api/check", new Credentials(email, null, key));

    /// <summary>Womit man sich dort außer mit einem Passwort anmelden kann, oder null: Der Eingang antwortet nicht.</summary>
    public async Task<SignInWays> WaysAsync()
    {
        try
        {
            using var answer = await _http.GetAsync("api/ways").ConfigureAwait(false);
            return answer.IsSuccessStatusCode ? await answer.Content.ReadFromJsonAsync<SignInWays>(Json).ConfigureAwait(false) : null;
        }
        catch (Exception ex) when (IsFailure(ex))
        {
            return null;
        }
    }

    /// <summary>Meldet mit dem an, was der Browser von Google oder Microsoft gebracht hat.</summary>
    public Task<(AccountResult? Result, ExternalAnswer Answer)> SignInExternalAsync(ExternalLogin login) => AskAsync<ExternalLogin, ExternalAnswer>("api/external", login);

    /// <summary>Meldet sich an; mit <paramref name="name"/> legt es ein Konto an. Result ist null, wenn der Eingang nicht antwortet.</summary>
    /// <param name="pending">Aus <see cref="ExternalAnswer"/>: Google oder Microsoft haben die Person schon erkannt.</param>
    public async Task<(AccountResult? Result, SignedIn Account)> SignInAsync(string email, string password, string key = null, string name = null, string pending = null)
    {
        var (result, account) = await AskAsync<Credentials, SignedIn>(name == null ? "api/login" : "api/register", new Credentials(email, password, key, name, pending)).ConfigureAwait(false);
        return result == AccountResult.Ok && account is not { Ticket.Length: > 0 } ? (null, null) : (result, account);
    }

    private async Task<(AccountResult? Result, T Answer)> AskAsync<TSent, T>(string path, TSent sent) where T : class
    {
        if (!IsSafe)
            return (null, null);
        try
        {
            using var answer = await _http.PostAsJsonAsync(path, sent, Json).ConfigureAwait(false);
            if (answer.IsSuccessStatusCode)
                return await answer.Content.ReadFromJsonAsync<T>(Json).ConfigureAwait(false) is { } content ? (AccountResult.Ok, content) : (null, null);
            // Auch Traefik bremst mit dieser Antwort, dann ohne Inhalt
            if (answer.StatusCode == HttpStatusCode.TooManyRequests)
                return (AccountResult.TooMany, null);
            return ((await answer.Content.ReadFromJsonAsync<Refusal>(Json).ConfigureAwait(false))?.Error, null);
        }
        catch (Exception ex) when (IsFailure(ex))
        {
            return (null, null);
        }
    }

    /// <summary>Die Spiele aller Server. SignedOut: Der Schein gilt nicht mehr. Beides leer: Der Eingang antwortet nicht.</summary>
    public async Task<(SharedLobby Lobby, bool SignedOut)> LobbyAsync(string ticket)
    {
        if (!IsSafe)
            return (null, false);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/lobby");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ticket);
            using var answer = await _http.SendAsync(request).ConfigureAwait(false);
            if (answer.StatusCode == HttpStatusCode.Unauthorized)
                return (null, true);
            var lobby = answer.IsSuccessStatusCode ? await answer.Content.ReadFromJsonAsync<SharedLobby>(Json).ConfigureAwait(false) : null;
            return (lobby is { Rooms: not null, Down: not null } && lobby.Rooms.All(r => r.Room != null && IsServer(r.Server)) && (lobby.Best == null || IsServer(lobby.Best)) ? lobby : null, false);
        }
        catch (Exception ex) when (IsFailure(ex))
        {
            return (null, false);
        }
    }

    public async Task SignOutAsync(string ticket)
    {
        if (!IsSafe)
            return;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/logout");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ticket);
            using var answer = await _http.SendAsync(request).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsFailure(ex))
        {
            // Der Schein läuft dann von selbst ab
        }
    }

    /// <summary>Die Adresse eines Spielservers hinter dem Eingang.</summary>
    public Uri AddressOf(string server) => new UriBuilder(_address) { Path = $"/{server}{Protocol.PATH}" }.Uri;

    // Der Name landet in der Adresse
    private static bool IsServer(string id) => id is { Length: > 0 and <= 16 } && id.All(char.IsAsciiLetterOrDigit);

    private static bool IsFailure(Exception ex) => ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException or ObjectDisposedException;

    public void Dispose() => _http.Dispose();
}