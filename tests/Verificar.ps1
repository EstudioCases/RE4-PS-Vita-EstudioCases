param(
    [Parameter(Mandatory=$true)][string]$Carpeta,
    [ValidateSet('Completa','Datos','VPK')][string]$Modo='Completa'
)
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath $Carpeta).FullName
$manifest = Join-Path $PSScriptRoot '..\assets\files.txt'
$verified = 0
$bytes = 0L
foreach ($line in Get-Content -LiteralPath $manifest) {
    $relative, $length, $hash = $line.Split('|')
    if ($Modo -eq 'VPK' -and !$relative.StartsWith('VPK/')) { continue }
    if ($Modo -eq 'Datos' -and !$relative.StartsWith('data/')) { continue }
    $f = Get-Item -LiteralPath (Join-Path $root $relative)
    if ($f.Length -ne [long]$length -or (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash -ne $hash) {
        throw "Diferencia en $relative"
    }
    $bytes += $f.Length
    $verified++
}
if ($verified -ne @{Completa=36;Datos=35;VPK=1}[$Modo]) { throw 'Manifiesto incompleto' }
Write-Output "Correcto. $verified archivos y $bytes bytes verificados por SHA-256."
