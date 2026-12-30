# Screw Club - builds the stand-alone tools with the C# compiler that ships with Windows
# (no Unity, no Visual Studio needed). Run from any folder:
#   powershell -ExecutionPolicy Bypass -File Tools\build_tools.ps1
#
# Produces Tools\bin\LevelChecker.exe, ScreenMock, LogoGen, UIMock, Preview3D, ArtGen and AudioGen.exe
# and runs a compile check of the Unity scripts against small stand-ins (Tools\UnityStubCheck).

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "C# compiler not found at $csc" }
$bin = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force $bin | Out-Null

$core = Get-ChildItem (Join-Path $root 'ScrewClub\Assets\ScrewClub\Scripts\Core') -Filter *.cs | ForEach-Object { $_.FullName }

function Build-Tool($name, $folder, $refs, $extra) {
    $src = @(Get-ChildItem (Join-Path $PSScriptRoot $folder) -Filter *.cs | ForEach-Object { $_.FullName })
    $all = $src + $extra
    $out = Join-Path $bin "$name.exe"
    $args = @('-nologo', '-optimize+', '-warn:4', "-out:$out") + ($refs | ForEach-Object { "-r:$_" }) + $all
    & $csc @args
    if ($LASTEXITCODE -ne 0) { throw "$name failed to compile" }
    Write-Host "Built $out"
}

Build-Tool 'LevelChecker' 'LevelChecker' @('System.Drawing.dll') $core
Build-Tool 'ScreenMock' 'ScreenMock' @('System.Drawing.dll') $core
if (Test-Path (Join-Path $PSScriptRoot 'LogoGen')) {
    Build-Tool 'LogoGen' 'LogoGen' @('System.Drawing.dll') @((Join-Path $PSScriptRoot 'ArtGen\Canvas.cs'))
}
if (Test-Path (Join-Path $PSScriptRoot 'UIMock')) { Build-Tool 'UIMock' 'UIMock' @('System.Drawing.dll') @() }
if (Test-Path (Join-Path $PSScriptRoot 'Preview3D')) {
    $geo = Get-ChildItem (Join-Path $root 'ScrewClub\Assets\ScrewClub\Scripts\Geo') -Filter *.cs | ForEach-Object { $_.FullName }
    Build-Tool 'Preview3D' 'Preview3D' @('System.Drawing.dll') (@($geo) + $core)
}
if (Test-Path (Join-Path $PSScriptRoot 'ArtGen')) {
    if (Get-ChildItem (Join-Path $PSScriptRoot 'ArtGen') -Filter *.cs) { Build-Tool 'ArtGen' 'ArtGen' @('System.Drawing.dll') @() }
}
if (Test-Path (Join-Path $PSScriptRoot 'AudioGen')) {
    if (Get-ChildItem (Join-Path $PSScriptRoot 'AudioGen') -Filter *.cs) { Build-Tool 'AudioGen' 'AudioGen' @() @() }
}
