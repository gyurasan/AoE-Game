using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Gate;

/// <summary>Die Spielserver hinter dem Tunnel. Fragt sie nur, wenn jemand in der Lobby steht, und dann höchstens einmal je
/// <see cref="Fresh"/> für alle zusammen.</summary>
public sealed partial class GameServers(IReadOnlyDictionary<string, Uri> servers, string secret) : IDisposable
{
    public static readonly TimeSpan Fresh = TimeSpan.FromSeconds(1.5), Timeout = TimeSpan.FromSeconds(2);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly HttpClient _http = new(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, ConnectTimeout = Timeout })
    {
        Timeout = Timeout,
        MaxResponseContentBufferSize = 1024 * 1024,
    };
    private readonly SemaphoreSlim _asking = new(1);
    private SharedLobby _last = new([], null, []);
    private long? _askedAt;

    /// <summary>Liest <c>s1=http://adresse:8092,s2=http://…</c>. Der Name steht auch in der öffentlichen Adresse.</summary>
    public static Dictionary<string, Uri> Parse(string? text)
    {
        var found = new Dictionary<string, Uri>();
        foreach (string entry in (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int equals = entry.IndexOf('=');
            string id = equals > 0 ? entry[..equals] : "";
            if (!IdPattern().IsMatch(id) || !Uri.TryCreate(entry[(equals + 1)..].TrimEnd('/') + "/", UriKind.Absolute, out var address)
                || address.Scheme is not ("http" or "https") || !found.TryAdd(id, address))
                throw new InvalidOperationException($"GAME_SERVERS: „{entry}“ ist nicht lesbar, erwartet z. B. s1=http://adresse:8092");
        }
        return found;
    }

    public async Task<SharedLobby> LobbyAsync()
    {
        await _asking.WaitAsync();
        try
        {
            if (_askedAt is { } at && Stopwatch.GetElapsedTime(at) < Fresh)
                return _last;
            var answers = await Task.WhenAll(servers.OrderBy(s => s.Key, StringComparer.Ordinal).Select(async s => (Id: s.Key, View: await AskAsync(s.Value))));
            _last = new SharedLobby(
                answers.Where(a => a.View != null).SelectMany(a => a.View!.Rooms.Select(r => new SharedRoom(a.Id, r))).ToArray(),
                Best(answers.Where(a => a.View != null).Select(a => (a.Id, a.View!))),
                answers.Where(a => a.View == null).Select(a => a.Id).ToArray());
            _askedAt = Stopwatch.GetTimestamp();
            return _last;
        }
        finally
        {
            _asking.Release();
        }
    }

    /// <summary>Der Server mit der meisten Luft: Rechenzeit oder belegte Räume, was knapper ist. Räume, die noch auf Spieler warten,
    /// rechnen nicht, kommen aber bald dazu.</summary>
    public static string? Best(IEnumerable<(string Id, ServerView View)> servers)
        => servers.Where(s => s.View.Rooms.Length < s.View.MaxRooms)
            .OrderBy(s => Math.Max(s.View.Load, (double)s.View.Rooms.Length / s.View.MaxRooms))
            .Select(s => s.Id).FirstOrDefault();

    /// <summary>Trennt ein gesperrtes Konto auf allen Servern und nennt die, die nicht geantwortet haben.</summary>
    public async Task<string[]> KickAsync(string account)
    {
        var done = await Task.WhenAll(servers.Select(async s =>
        {
            using var request = Request(HttpMethod.Post, s.Value, "gate/kick");
            request.Headers.Add(Protocol.USER_HEADER, Uri.EscapeDataString(account));
            try
            {
                using var answer = await _http.SendAsync(request);
                return (s.Key, Ok: answer.IsSuccessStatusCode);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return (s.Key, Ok: false);
            }
        }));
        return done.Where(d => !d.Ok).Select(d => d.Key).ToArray();
    }

    private async Task<ServerView?> AskAsync(Uri server)
    {
        try
        {
            using var request = Request(HttpMethod.Get, server, "gate/lobby");
            using var answer = await _http.SendAsync(request);
            return answer.IsSuccessStatusCode ? await answer.Content.ReadFromJsonAsync<ServerView>(Json) : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    private HttpRequestMessage Request(HttpMethod method, Uri server, string path)
    {
        var request = new HttpRequestMessage(method, new Uri(server, path));
        request.Headers.Add(Protocol.SECRET_HEADER, secret);
        return request;
    }

    public void Dispose() => _http.Dispose();

    [GeneratedRegex("^[a-z][a-z0-9]{0,15}$")]
    private static partial Regex IdPattern();
}