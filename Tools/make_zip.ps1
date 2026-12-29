# Screw Club - packs the delivery zip (project + docs + tool sources). Built programs are left out;
# rebuild them with Tools/build_tools.ps1.
param([string]$Name = "ScrewClub_Stage1")
$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "..")
$outDir = Join-Path $root "Delivery"
New-Item -ItemType Directory -Force $outDir | Out-Null
$zip = Join-Path $outDir "$Name.zip"
if (Test-Path $zip) { Remove-Item $zip }
Push-Location $root
try {
    & "$env:SystemRoot\System32\tar.exe" -a -c -f $zip `
        --exclude "Tools/bin" --exclude "ScrewClub/Library" --exclude "ScrewClub/Temp" --exclude "ScrewClub/Logs" `
        --exclude "ScrewClub/UserSettings" --exclude "*.exe" --exclude "*.dll" --exclude "*.pdb" `
        README.md ScrewClub Docs Tools
    if ($LASTEXITCODE -ne 0) { throw "tar failed" }
} finally { Pop-Location }
$size = (Get-Item $zip).Length / 1MB
Write-Host ("Created {0} ({1:0.0} MB)" -f $zip, $size)
