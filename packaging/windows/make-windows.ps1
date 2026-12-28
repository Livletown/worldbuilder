# make-windows.ps1
#
# WHAT: builds the Windows installer (Worldbuilder-<version>-Windows-Setup.exe),
# a light installer without the music, with which the app updates itself
# (Worldbuilder-<version>-Windows-Update-Music<number>.exe), and a portable
# zip (unzip anywhere and run Worldbuilder.exe, no install).
# USAGE: pwsh packaging/windows/make-windows.ps1 -Version 0.0.1 -OutputDir out
#
# WHY an installer and a zip: the installer adds a Start-menu entry and an uninstaller; the zip
# is a fallback if a friend's computer blocks installers.

param(
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$OutputDir
)
$ErrorActionPreference = "Stop"

$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$Publish = Join-Path ([System.IO.Path]::GetTempPath()) ("worldbuilder-publish-" + [guid]::NewGuid())
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$OutputDir = Resolve-Path $OutputDir

# 1. Compile and publish, bundling .NET so friends install nothing else.
dotnet publish (Join-Path $RepoRoot "src\4-AppHost\Worldbuilder.AppHost.csproj") `
    -c Release -r win-x64 --self-contained true -o $Publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

# Native debug files of the drawing libraries are about 100 MB and useless to users.
Remove-Item (Join-Path $Publish "lib*.pdb") -ErrorAction SilentlyContinue

# 2. Portable zip.
Compress-Archive -Path (Join-Path $Publish "*") `
    -DestinationPath (Join-Path $OutputDir "Worldbuilder-$Version-Windows-Portable.zip") -Force

# 3. Installer, with Inno Setup's compiler (ISCC.exe).
$Iscc = (Get-Command iscc -ErrorAction SilentlyContinue).Source
if (-not $Iscc) {
    $Candidate = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
    if (Test-Path $Candidate) { $Iscc = $Candidate }
}
if (-not $Iscc) { throw "Inno Setup (ISCC.exe) not found. Install Inno Setup 6." }

& $Iscc "/DAppVersion=$Version" "/DPublishDir=$Publish" "/DOutputDir=$OutputDir" `
    (Join-Path $RepoRoot "packaging\windows\Worldbuilder.iss")
if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed" }

# 4. The light installer. Its name says which music library it counts on.
$Music = (Get-Content (Join-Path $Publish "music\library-number.txt") -Raw).Trim()
& $Iscc "/DAppVersion=$Version" "/DPublishDir=$Publish" "/DOutputDir=$OutputDir" "/DWithoutMusic=$Music" `
    (Join-Path $RepoRoot "packaging\windows\Worldbuilder.iss")
if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed for the light installer" }

Write-Host "Created the installers and the zip in $OutputDir"
