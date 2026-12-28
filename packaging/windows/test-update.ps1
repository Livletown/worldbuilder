# test-update.ps1
#
# WHAT: checks the two installers for real: installs the app, opens it,
# starts the light installer as the app does (AppUpdates.cs, subset 4.4), and
# checks that it waits, replaces the program, keeps the music and opens the
# app again with its map.
# USAGE: pwsh packaging/windows/test-update.ps1 -Folder out
#
# WHY A SCRIPT: "dotnet test" cannot see the installer, and an update that
# fails would leave people without the app. ONLY FOR A TEST MACHINE: it
# removes the installed app at the end.

param([Parameter(Mandatory = $true)][string]$Folder)
$ErrorActionPreference = "Stop"

$Setup = (Get-Item (Join-Path $Folder "*-Windows-Setup.exe")).FullName
$Update = (Get-Item (Join-Path $Folder "*-Windows-Update-Music*.exe")).FullName
$App = Join-Path $env:LOCALAPPDATA "Programs\Worldbuilder"
$Program = Join-Path $App "Worldbuilder.exe"
$Log = Join-Path ([System.IO.Path]::GetTempPath()) "worldbuilder-update.log"

function Check([bool]$Good, [string]$Words) {
    if ($Good) { Write-Host "OK: $Words"; return }
    if (Test-Path $Log) { Get-Content $Log -Tail 60 | Write-Host }
    throw "FAILED: $Words"
}

# Waits up to some seconds for something to become true.
function WaitFor([scriptblock]$Question, [int]$Seconds) {
    for ($i = 0; $i -lt $Seconds; $i++) {
        if (& $Question) { return $true }
        Start-Sleep -Seconds 1
    }
    return $false
}

# 1. Without the app, the light installer must refuse.
$refused = Start-Process $Update "/VERYSILENT", "/SUPPRESSMSGBOXES" -Wait -PassThru
Check ($refused.ExitCode -ne 0 -and -not (Test-Path $Program)) "the light installer refuses to work without the app"

# 2. A usual install.
$installed = Start-Process $Setup "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART" -Wait -PassThru
Check ($installed.ExitCode -eq 0 -and (Test-Path $Program)) "the app is installed"
$tracks = (Get-ChildItem (Join-Path $App "music\*.mp3")).Count
Check ($tracks -gt 0) "the music is installed ($tracks tracks)"

# 3. An old file, to see whether the update replaces it.
$Mark = Join-Path $App "THIRD-PARTY-NOTICES.md"
Set-Content $Mark "old"

# 4. The app is open; the update starts and must wait.
$MapFolder = Join-Path ([System.IO.Path]::GetTempPath()) "my maps"
New-Item -ItemType Directory -Force $MapFolder | Out-Null
$Map = Join-Path $MapFolder "small world.map.json"
Copy-Item (Get-ChildItem (Join-Path $PSScriptRoot "..\..\samples\*.map.json") | Select-Object -First 1) $Map
$running = Start-Process $Program -PassThru
Start-Sleep -Seconds 10
Check (-not $running.HasExited) "the installed app starts"
$updating = Start-Process $Update "/SILENT", "/NORESTART", "/update=yes", "`"/map=$Map`"", "`"/LOG=$Log`"" -PassThru
Start-Sleep -Seconds 8
Check ((Get-Content $Mark -Raw).Trim() -eq "old") "the update waits while the app is open"

# 5. The app closes; the update goes on.
Stop-Process $running
Check ($updating.WaitForExit(180000) -and $updating.ExitCode -eq 0) "the update ends well"
Check ((Get-Content $Mark -Raw).Trim() -ne "old") "the program files are replaced"
Check ((Get-ChildItem (Join-Path $App "music\*.mp3")).Count -eq $tracks) "the music is still there"
$again = { Get-CimInstance Win32_Process -Filter "Name='Worldbuilder.exe'" | Where-Object { $_.CommandLine -like "*$Map*" } }
Check (WaitFor $again 30) "the app is open again with its map"

# 6. Removing the app also removes the music that the update did not carry.
Get-Process Worldbuilder | Stop-Process
Start-Sleep -Seconds 2
Start-Process (Join-Path $App "unins000.exe") "/VERYSILENT", "/SUPPRESSMSGBOXES" -Wait
Check (WaitFor { -not (Test-Path (Join-Path $App "music")) } 60) "removing the app removes the music too"
