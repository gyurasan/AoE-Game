using System;
using System.Buffers.Text;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Core.Online;

/// <summary>
/// Meldet im Browser bei Google oder Microsoft an. Der Browser kommt danach zu einer Tür zurück, die nur auf diesem Rechner offen ist,
/// und bringt einen Code mit. Allein nützt er niemandem: Einlösen kann ihn nur, wer auch die Gegenprobe (PKCE) kennt.
/// </summary>
public static class BrowserSignIn
{
    private const int MAX_REQUEST = 16 * 1024;
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(10);

    /// <param name="open">Öffnet eine Adresse im Browser.</param>
    /// <returns>Null: abgebrochen, abgelehnt oder zu lange gewartet.</returns>
    public static async Task<ExternalLogin> RunAsync(string provider, string clientId, Action<string> open, CancellationToken cancel)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        stop.CancelAfter(Patience);
        var door = new TcpListener(IPAddress.Loopback, 0);
        try
        {
            door.Start();
            int port = ((IPEndPoint)door.LocalEndpoint).Port;
            // Google empfiehlt die Zahl, Microsoft lässt nur beim Namen jeden Port zu
            string redirect = provider == SignInWays.GOOGLE ? $"http://127.0.0.1:{port}" : $"http://localhost:{port}";
            string state = Dice(), verifier = Dice();
            var found = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            _ = AcceptAsync(door, state, found, stop.Token);
            open(AddressOf(provider, clientId, redirect, state, verifier));
            string code = await found.Task.WaitAsync(stop.Token).ConfigureAwait(false);
            return code.Length > 0 ? new ExternalLogin(provider, code, verifier, redirect) : null;
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or Win32Exception or InvalidOperationException or IOException)
        {
            return null;
        }
        finally
        {
            stop.Cancel();
            door.Stop();
        }
    }

    private static string AddressOf(string provider, string clientId, string redirect, string state, string verifier)
    {
        string page = provider == SignInWays.GOOGLE ? "https://accounts.google.com/o/oauth2/v2/auth" : "https://login.microsoftonline.com/consumers/oauth2/v2.0/authorize";
        string challenge = Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        return $"{page}?response_type=code&client_id={Uri.EscapeDataString(clientId)}&redirect_uri={Uri.EscapeDataString(redirect)}"
            + $"&scope=openid%20email&prompt=select_account&state={state}&code_challenge={challenge}&code_challenge_method=S256";
    }

    private static string Dice() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    private static async Task AcceptAsync(TcpListener door, string state, TaskCompletionSource<string> found, CancellationToken stop)
    {
        try
        {
            // Jeden für sich: Browser öffnen auch Verbindungen auf Vorrat, die lange nichts sagen
            while (true)
                _ = ServeAsync(await door.AcceptTcpClientAsync(stop).ConfigureAwait(false), state, found, stop);
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
            // Die Tür ist zu
        }
    }

    private static async Task ServeAsync(TcpClient visitor, string state, TaskCompletionSource<string> found, CancellationToken stop)
    {
        using var _ = visitor;
        try
        {
            var stream = visitor.GetStream();
            var request = new StringBuilder();
            var buffer = new byte[4096];
            while (!request.ToString().Contains("\r\n\r\n"))
            {
                int read = await stream.ReadAsync(buffer, stop).ConfigureAwait(false);
                if (read == 0 || request.Length > MAX_REQUEST)
                    return;
                request.Append(Encoding.ASCII.GetString(buffer, 0, read));
            }
            string code = CodeIn(request.ToString(), state);
            string page = code == null ? "" : PageFor(code.Length > 0);
            byte[] content = Encoding.UTF8.GetBytes(page);
            string head = $"HTTP/1.1 {(code == null ? "404 Not Found" : "200 OK")}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {content.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(head), stop).ConfigureAwait(false);
            await stream.WriteAsync(content, stop).ConfigureAwait(false);
            if (code != null)
                found.TrySetResult(code);
        }
        catch (Exception ex) when (ex is OperationCanceledException or IOException or SocketException or ObjectDisposedException)
        {
            // Der Browser hat aufgelegt
        }
    }

    /// <summary>Der Code aus der Anfrage; leer: Die Anmeldung wurde abgelehnt; null: Die Anfrage gehört nicht zu dieser Anmeldung.</summary>
    private static string CodeIn(string request, string state)
    {
        string[] line = request[..request.IndexOf("\r\n", StringComparison.Ordinal)].Split(' ');
        int question = line.Length == 3 && line[0] == "GET" ? line[1].IndexOf('?') : -1;
        if (question < 0)
            return null;
        var sent = HttpUtility.ParseQueryString(line[1][question..]);
        return sent["state"] != state ? null : sent["error"] != null ? "" : sent["code"];
    }

    private static string PageFor(bool good)
    {
        string title = good ? Lang.T("Fertig") : Lang.T("Nicht angemeldet");
        string text = good ? Lang.T("Du kannst dieses Fenster schließen. Im Spiel geht es von selbst weiter.") : Lang.T("Du kannst dieses Fenster schließen und es im Spiel noch einmal versuchen.");
        return "<!doctype html><meta charset=utf-8><meta name=viewport content=\"width=device-width\"><title>Age of Evolutions</title>"
            + "<body style=\"margin:0;min-height:100vh;display:grid;place-items:center;background:#1e140a;color:#ddd;font:18px/1.5 system-ui,sans-serif\">"
            + "<main style=\"max-width:26em;padding:2em 2.5em;border:2px solid #b48c3c\">"
            + $"<h1 style=\"margin:0 0 .4em;color:#ffd700;font-size:1.7em\">{WebUtility.HtmlEncode(title)}</h1><p style=\"margin:0\">{WebUtility.HtmlEncode(text)}</p></main>";
    }
}
