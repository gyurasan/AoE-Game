using System;
using System.ComponentModel;
using System.Diagnostics;

namespace AgeOfEvolutions.Core.Online;

/// <summary>Liest Text aus der Zwischenablage. MonoGame kann das nicht, die Bordmittel jedes Systems schon.</summary>
internal static class Clipboard
{
    private const int TIMEOUT_MS = 3000;

    /// <summary>Der Text, oder "" - auch wenn das Programm dafür fehlt.</summary>
    public static string Read()
    {
        var (program, arguments) = OperatingSystem.IsMacOS() ? ("pbpaste", "")
            : OperatingSystem.IsWindows() ? ("powershell", "-NoProfile -Command Get-Clipboard")
            : ("wl-paste", "--no-newline");
        try
        {
            using var process = Process.Start(new ProcessStartInfo(program, arguments) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
            var text = process.StandardOutput.ReadToEndAsync();
            if (text.Wait(TIMEOUT_MS))
                return text.Result;
            process.Kill();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or AggregateException)
        {
            // ohne Zwischenablage: von Hand tippen
        }
        return "";
    }
}
