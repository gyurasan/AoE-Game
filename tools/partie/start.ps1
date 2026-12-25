# Startet eine Partie „Skript gegen Spiel-KI" sichtbar auf dem Bildschirm (docs/KI-Partie.md).
#   pwsh tools/partie/start.ps1                  nur das Spiel starten
#   pwsh tools/partie/start.ps1 -Spieler         und gleich spielen, bis die Partie entschieden ist
# Das Spiel läuft aus einer Kopie des Debug-Builds, damit Rider daneben weiter bauen kann,
# und mit eigenem Spielstand-Ordner, damit die Spielstände des Nutzers unberührt bleiben.
param([int]$Port = 8091, [string]$Land = "", [string]$Karte = "", [switch]$Bauen, [switch]$Spieler,
      [string]$Quelle = "", [switch]$Maximiert)
$ErrorActionPreference = 'Stop'
$projekt = (Resolve-Path "$PSScriptRoot\..\..").Path
$lauf = "$PSScriptRoot\lauf"
if ($Bauen) {
    dotnet build "$projekt\AgeOfEvolutions\AgeOfEvolutions.DesktopGL" -c Debug -v q
    if ($LASTEXITCODE) { throw "Build fehlgeschlagen" }
}
if (-not $Quelle) {
    # der neueste Build, gleich für welches .NET
    $exe = Get-ChildItem "$projekt\AgeOfEvolutions\AgeOfEvolutions.DesktopGL\bin\Debug\net*\AgeOfEvolutions.dll" -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime | Select-Object -Last 1
    if (-not $exe) { throw "Kein Debug-Build gefunden - mit -Bauen aufrufen" }
    $Quelle = $exe.DirectoryName
}
if (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) {
    throw "Port $Port ist belegt - läuft noch eine Partie? Sonst -Port angeben"
}

# Die Protokolle und Fotos der vorigen Partie beiseitelegen
New-Item -ItemType Directory -Force "$lauf\spielstaende" | Out-Null
$alt = @(Get-ChildItem $lauf -File -Force)
if ($alt.Count) {
    $ziel = "$lauf\alt-$(Get-Date -Format yyyyMMdd-HHmmss)"
    New-Item -ItemType Directory $ziel | Out-Null
    $alt | Move-Item -Destination $ziel
}
Copy-Item "$PSScriptRoot\plan-vorlage.json" "$lauf\plan.json"
robocopy $Quelle "$lauf\spiel" /MIR /XD logs /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "Kopieren fehlgeschlagen ($LASTEXITCODE)" }
$global:LASTEXITCODE = 0   # robocopy meldet mit 1 bis 7 nur, was es kopiert hat

Add-Type @"
using System; using System.Runtime.InteropServices;
public static class Wach {
  [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint f);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
}
"@
$env:AOE_SPEICHER_ORDNER = "$lauf\spielstaende"
$argumente = @('--rts', '--api', "$Port")
if ($Land) { $argumente += '--land', $Land }
if ($Karte) { $argumente += '--karte', $Karte }
$p = Start-Process "$lauf\spiel\AgeOfEvolutions.exe" -ArgumentList $argumente -WorkingDirectory "$lauf\spiel" -PassThru
Set-Content "$lauf\pid.txt" $p.Id
Set-Content "$lauf\port.txt" $Port
Set-Content "$lauf\land.txt" $(if ($Land) { $Land } else { 'europa' })   # auf wiking baut der Spieler eine Flotte (flotte.py)
$bereit = $false
for ($i = 0; $i -lt 90 -and -not $bereit; $i++) {
    Start-Sleep 1
    if ($p.HasExited) { throw "Das Spiel hat sich beendet - siehe $lauf\spiel\logs" }
    try { $s = Invoke-RestMethod "http://127.0.0.1:$Port/state?owner=0" -TimeoutSec 3; $bereit = $s.running } catch { }
}
if (-not $bereit) { throw "Die Schnittstelle antwortet nicht" }
if ($Maximiert) { $p.Refresh(); [void][Wach]::ShowWindow($p.MainWindowHandle, 3) }
"Spiel läuft: Prozess $($p.Id), Port $Port, Karte $($s.width)x$($s.height), Stadtzentrum ($($s.townCenter.x),$($s.townCenter.y))"

if ($Spieler) {
    # Den Monitor anlassen, solange gespielt wird - ein schwarzer Bildschirm lässt sich weder
    # verfolgen noch fotografieren. Ein Mausstupser um einen Punkt weckt ihn.
    [void][Wach]::SetThreadExecutionState([uint32]"0x80000003")
    [Wach]::mouse_event(1, 1, 0, 0, [UIntPtr]::Zero); [Wach]::mouse_event(1, -1, 0, 0, [UIntPtr]::Zero)
    try { py "$PSScriptRoot\lauf.py" } finally { [void][Wach]::SetThreadExecutionState([uint32]"0x80000000") }
}
