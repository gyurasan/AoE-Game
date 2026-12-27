using System;
using System.Net;
using System.Text.RegularExpressions;

namespace AgeOfEvolutions.Core.Online;

/// <summary>
/// Wandelt eingegebene Serveradressen in WebSocket-Adressen um.
/// </summary>
public static class ServerAddress
{
    /// <summary>Der Eingang im Internet; steht bei jedem Spielstart als Vorgabe da.</summary>
    public const string DEFAULT = "aoegame.germanywestcentral.cloudapp.azure.com";

    private static readonly Regex ExplicitPortRegex = new Regex(@":[0-9]+$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Versucht, eine Serveradresse zu parsen und als WebSocket-Adresse zurückzugeben.
    /// </summary>
    public static bool TryParse(string text, out Uri address)
    {
        address = null;

        if (text == null)
        {
            return false;
        }

        text = text.Trim();
        if (text.Length == 0)
        {
            return false;
        }

        string scheme = null;
        string parseText = text;
        int schemeSeparator = text.IndexOf("://", StringComparison.Ordinal);

        if (schemeSeparator >= 0)
        {
            string originalScheme = text.Substring(0, schemeSeparator);
            if (originalScheme.Equals("http", StringComparison.OrdinalIgnoreCase) ||
                originalScheme.Equals("ws", StringComparison.OrdinalIgnoreCase))
            {
                scheme = "ws";
            }
            else if (originalScheme.Equals("https", StringComparison.OrdinalIgnoreCase) ||
                     originalScheme.Equals("wss", StringComparison.OrdinalIgnoreCase))
            {
                scheme = "wss";
            }
            else
            {
                return false;
            }
        }
        else
        {
            parseText = "ws://" + text;
        }

        Uri uri;
        if (!Uri.TryCreate(parseText, UriKind.Absolute, out uri) ||
            string.IsNullOrEmpty(uri.Host) ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            return false;
        }

        // Ohne Schema wird ein lokaler Host unverschlüsselt, alle anderen verschlüsselt erreicht.
        if (scheme == null)
        {
            scheme = IsLocal(uri.Host) ? "ws" : "wss";
        }

        int port = HasExplicitPort(text)
            ? uri.Port
            : scheme == "ws" ? AgeOfEvolutions.Net.Protocol.DEFAULT_PORT : 443;

        if (port < 0)
        {
            return false;
        }

        UriBuilder builder = new UriBuilder(uri);
        builder.Scheme = scheme;
        builder.Port = port;
        builder.Path = AgeOfEvolutions.Net.Protocol.PATH;
        builder.Query = string.Empty;
        builder.Fragment = string.Empty;

        address = builder.Uri;
        return true;
    }

    /// <summary>
    /// Prüft, ob ein Host lokal oder in einem privaten Netz liegt.
    /// </summary>
    internal static bool IsLocal(string host)
    {
        if (string.IsNullOrEmpty(host))
        {
            return false;
        }

        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".lan", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (host.IndexOf('.') < 0 && host.IndexOf(':') < 0)
        {
            return true;
        }

        string ipText = host;
        if (ipText.Length >= 2 && ipText[0] == '[' && ipText[ipText.Length - 1] == ']')
        {
            ipText = ipText.Substring(1, ipText.Length - 2);
        }

        IPAddress ip;
        if (!IPAddress.TryParse(ipText, out ip))
        {
            return false;
        }

        if (IPAddress.IsLoopback(ip) || ip.IsIPv6LinkLocal)
        {
            return true;
        }

        byte[] bytes = ip.GetAddressBytes();
        if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
        {
            // Unique Local Addresses: fc00::/7
            return (bytes[0] & 0xFE) == 0xFC;
        }

        if (ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            return false;
        }

        // Private IPv4-Netze: 10/8, 172.16/12 und 192.168/16.
        return bytes[0] == 10 ||
               (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
               (bytes[0] == 192 && bytes[1] == 168);
    }

    private static bool HasExplicitPort(string text)
    {
        int start = 0;
        int schemeSeparator = text.IndexOf("://", StringComparison.Ordinal);
        if (schemeSeparator >= 0)
        {
            start = schemeSeparator + 3;
        }

        int end = text.Length;
        for (int i = start; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '/' || c == '?' || c == '#')
            {
                end = i;
                break;
            }
        }

        string authority = text.Substring(start, end - start);
        return ExplicitPortRegex.IsMatch(authority);
    }
}
