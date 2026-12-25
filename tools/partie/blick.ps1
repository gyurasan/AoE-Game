# Wartet, fotografiert auf Wunsch und zeigt die seit dem letzten Aufruf neuen Protokollzeilen.
param([int]$Warte = 60, [string]$Foto = "", [int]$Zeilen = 10)
Start-Sleep $Warte
$lauf = "$PSScriptRoot\lauf"
if ($Foto) { & "$PSScriptRoot\bild.ps1" -Name $Foto }
foreach ($f in 'verlauf', 'auffaellig', 'treffer', 'gegner', 'spieler-fehler') {
    $p = "$lauf\$f.log"; if (-not (Test-Path $p)) { continue }
    $z = @(Get-Content $p -Encoding utf8); $m = "$lauf\.$f.stand"
    $n = if (Test-Path $m) { [int](Get-Content $m) } else { 0 }
    $neu = @($z | Select-Object -Skip $n); Set-Content $m $z.Count
    if (-not $neu.Count) { continue }
    "== $f (+$($neu.Count))"
    $neu | Select-Object -Last $(if ($f -eq 'verlauf') { $Zeilen * 2 } elseif ($f -eq 'gegner') { 1 } else { $Zeilen }) |
        ForEach-Object { $_.Substring(0, [Math]::Min(330, $_.Length)) }
}
$l = Get-ChildItem "$lauf\spiel\logs" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1
if ($l) { "== Spiel-Log:"; Get-Content $l.FullName -Encoding utf8 | Where-Object { $_ -notmatch 'Asset fehlt|Spielmusik' } | Select-Object -Last 3 }
exit 0
