# Screw Club - compile check of the Unity scripts WITHOUT Unity.
# Compiles every game script against simple stand-ins for Unity (StubsEngine/UI/Editor.cs) with the
# C# 5 compiler that ships with Windows. Two passes cover the different code paths:
#   Pass A: Android device code + new Input System
#   Pass B: iOS device code + editor scripts + tests + old Input Manager
# Passing means: no C# mistakes against the stand-ins. It does NOT prove the game works in Unity.

$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Resolve-Path (Join-Path $here "..\..")
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$scripts = Join-Path $root "ScrewClub\Assets\ScrewClub"
$out = Join-Path $root "Tools\bin"
New-Item -ItemType Directory -Force $out | Out-Null

$stubs = @("$here\StubsEngine.cs", "$here\StubsEngine3D.cs", "$here\StubsUI.cs")
$runtime = Get-ChildItem -Recurse -Filter *.cs (Join-Path $scripts "Scripts") | ForEach-Object { $_.FullName }
$editor = Get-ChildItem -Recurse -Filter *.cs (Join-Path $scripts "Editor") | ForEach-Object { $_.FullName }
$tests = Get-ChildItem -Recurse -Filter *.cs (Join-Path $scripts "Tests") | ForEach-Object { $_.FullName }

$failed = $false
function Invoke-Pass($name, $defines, $files) {
    Write-Host "== $name =="
    $cscArgs = @("-nologo", "-target:library", "-warn:4", "-langversion:5", "-out:$out\StubCheck_$name.dll", "-define:$defines") + $files
    Write-Host ("  " + $files.Count + " files")
    & $csc $cscArgs
    if ($LASTEXITCODE -ne 0) { Write-Host "$name FAILED"; $script:failed = $true } else { Write-Host "$name OK" }
}

Invoke-Pass "A_Android_InputSystem" "UNITY_ANDROID;ENABLE_INPUT_SYSTEM" ($stubs + $runtime)
Invoke-Pass "B_iOS_Editor_Tests" "UNITY_IOS;UNITY_EDITOR;ENABLE_LEGACY_INPUT_MANAGER;UNITY_INCLUDE_TESTS" ($stubs + @("$here\StubsEditor.cs") + $runtime + $editor + $tests)
Remove-Item "$out\StubCheck_*.dll" -ErrorAction SilentlyContinue
if ($failed) { exit 1 } else { Write-Host "Unity script compile check: all passes OK"; exit 0 }

