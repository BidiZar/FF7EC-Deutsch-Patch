# Baut den Deutsch-Patch komplett: Patcher kompilieren -> Bilder -> (optional) Daten -> Installer
#   powershell -ExecutionPolicy Bypass -File build.ps1            (Daten aus data\ verwenden)
#   powershell -ExecutionPolicy Bypass -File build.ps1 -MakeData  (data\ neu aus ..\_translation erzeugen)
param([switch]$MakeData)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

if ($MakeData) { & "$root\tools\makedata.ps1" }

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory "$root\build" -Force | Out-Null
& $csc -nologo -optimize+ -platform:x64 -target:exe "-out:$root\build\Patcher.exe" "$root\src\*.cs"
if ($LASTEXITCODE) { throw 'Patcher konnte nicht kompiliert werden.' }
if (-not (Test-Path "$root\build\liblzma-5.dll")) { throw 'build\liblzma-5.dll fehlt (aus XZ Utils, z. B. Git for Windows: ucrt64\bin\liblzma-5.dll).' }

& "$root\tools\makeimages.ps1"

$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 nicht gefunden (https://jrsoftware.org/isdl.php).' }
& $iscc /Q "$root\installer\FF7EC_DE_Patch.iss"
if ($LASTEXITCODE) { throw 'Installer konnte nicht gebaut werden.' }
Get-ChildItem "$root\release" | Select-Object Name, Length
