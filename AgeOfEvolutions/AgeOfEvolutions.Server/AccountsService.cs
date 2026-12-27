using System.Net;
using System.Text;
using AgeOfEvolutions.Net;
using Microsoft.AspNetCore.Http.Features;

namespace AgeOfEvolutions.Server;

/// <summary>
/// Keys und Konten verwaltet der Anmeldedienst am Eingang, bedient werden sie auf der Admin-Seite dieses Servers. Er reicht die
/// Anfragen eines angemeldeten Admins durch den Tunnel weiter und weist sich dort mit dem Geheimnis des Eingangs aus.
/// </summary>
public sealed class AccountsService(ServerOptions options, ILogger<AccountsService> log) : IDisposable
{
    private const int MAX_BODY = 1024;

    private readonly HttpClient _http = new(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(3) })
    {
        Timeout = TimeSpan.FromSeconds(10),
    };

    public bool IsEnabled => options.AccountsUrl != null && options.GateSecret.Length > 0;

    /// <summary>Dieselbe Adresse und derselbe Inhalt beim Anmeldedienst. 502, wenn er nicht antwortet.</summary>
    public async Task<IResult> ForwardAsync(HttpContext http)
    {
        if (!IsEnabled)
            return Results.NotFound();
        using var request = new HttpRequestMessage(new HttpMethod(http.Request.Method), new Uri(options.AccountsUrl!, http.Request.Path.Value));
        request.Headers.Add(Protocol.SECRET_HEADER, options.GateSecret);
        if (HttpMethods.IsPost(http.Request.Method))
        {
            // Ein fremdes Formular kann kein JSON schicken
            if (!http.Request.HasJsonContentType())
                return Results.BadRequest();
            http.Features.GetRequiredFeature<IHttpMaxRequestBodySizeFeature>().MaxRequestBodySize = MAX_BODY;
            using var reader = new StreamReader(http.Request.Body, Encoding.UTF8);
            request.Content = new StringContent(await reader.ReadToEndAsync(http.RequestAborted), Encoding.UTF8, "application/json");
        }
        try
        {
            using var answer = await _http.SendAsync(request, http.RequestAborted);
            if (answer.StatusCode == HttpStatusCode.Unauthorized)
            {
                // Nicht der Admin ist unbekannt, sondern dieser Server
                log.LogWarning("Der Anmeldedienst lehnt das Geheimnis dieses Servers ab");
                return Results.StatusCode(StatusCodes.Status502BadGateway);
            }
            string body = await answer.Content.ReadAsStringAsync(http.RequestAborted);
            return body.Length == 0 ? Results.StatusCode((int)answer.StatusCode)
                : Results.Content(body, "application/json", Encoding.UTF8, (int)answer.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return Results.StatusCode(StatusCodes.Status502BadGateway);
        }
    }

    public void Dispose() => _http.Dispose();
}