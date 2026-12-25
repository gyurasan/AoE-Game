# Fotografiert das Spielfenster (nur dessen Inhalt, nicht den übrigen Bildschirm) nach lauf/<Name>.png,
# dazu in voller Größe nach lauf/<Name>-voll.png. Liegt es nicht vorn, gibt es kein Foto, damit nichts
# Fremdes aufs Bild kommt; -Nachvorn holt es - das nimmt aber dem Nutzer die Tastatur weg.
param([string]$Name = "bild", [int]$Breite = 1600, [switch]$Nachvorn)
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class W {
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L,T,Re,B; }
  [StructLayout(LayoutKind.Sequential)] public struct P { public int X,Y; }
  [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref P p);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
}
"@
[void][W]::SetProcessDPIAware()
$lauf = "$PSScriptRoot\lauf"
$h = (Get-Process -Id ([int](Get-Content "$lauf\pid.txt")) -ErrorAction Stop).MainWindowHandle
if ($Nachvorn) {
    if ([W]::IsIconic($h)) { [void][W]::ShowWindow($h, 9) }
    # kurz obenauf und gleich wieder normal: hebt das Fenster, ohne es festzunageln
    [void][W]::SetWindowPos($h, [IntPtr](-1), 0, 0, 0, 0, 0x53); [void][W]::SetWindowPos($h, [IntPtr](-2), 0, 0, 0, 0, 0x53)
    [void][W]::SetForegroundWindow($h); Start-Sleep -Milliseconds 400
}
if ([W]::GetForegroundWindow() -ne $h) { "Fenster liegt nicht vorn - kein Foto"; return }
$r = New-Object W+R; [void][W]::GetClientRect($h, [ref]$r)
$pt = New-Object W+P; [void][W]::ClientToScreen($h, [ref]$pt)
$voll = New-Object Drawing.Bitmap $r.Re, $r.B
$g = [Drawing.Graphics]::FromImage($voll)
$g.CopyFromScreen($pt.X, $pt.Y, 0, 0, (New-Object Drawing.Size $r.Re, $r.B))
$klein = New-Object Drawing.Bitmap $Breite, ([int]($r.B * $Breite / $r.Re))
$g2 = [Drawing.Graphics]::FromImage($klein); $g2.InterpolationMode = 'HighQualityBicubic'
$g2.DrawImage($voll, 0, 0, $klein.Width, $klein.Height)
$klein.Save("$lauf\$Name.png"); $voll.Save("$lauf\$Name-voll.png")
"$lauf\$Name.png ($($r.Re)x$($r.B))"
