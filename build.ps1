param([string]$Destination = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'Se necesita .NET Framework 4.8 de 64 bits.' }
$dir = [IO.Directory]::CreateDirectory($Destination).FullName
Push-Location $PSScriptRoot
try {
    $target = Join-Path $dir 'EstudioCases-RE4-Vita.exe'
    $flags = @(
        '/nologo', '/platform:x64', '/codepage:65001', '/optimize+', '/target:winexe', "/out:$target",
        '/win32manifest:assets\app.manifest', '/win32icon:assets\app.ico',
        '/r:System.Drawing.dll', '/r:System.IO.Compression.dll', '/r:System.Windows.Forms.dll',
        '/r:System.Xaml.dll', "/r:$framework\WPF\WindowsBase.dll",
        "/r:$framework\WPF\PresentationFramework.dll", "/r:$framework\WPF\PresentationCore.dll",
        '/resource:assets\portada.png,EC.Portada', '/resource:vpk\estudio.png,EC.Logo', '/resource:vpk\menu.ec,EC.Menu', '/resource:vpk\botones.ec,EC.Botones',
        '/resource:assets\files.txt,files.txt','/resource:assets\patches.txt,patches.txt',
        '/resource:assets\discs.txt,discs.txt','/resource:assets\main.xaml,main.xaml',
        '*.cs','vpk\*.cs'
    )
    & $csc @flags
    if ($LASTEXITCODE) {throw 'Error de compilación.'}
    Get-FileHash -LiteralPath $target -Algorithm SHA256
} finally {
    Pop-Location
}
