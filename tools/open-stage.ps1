# Opens the stage screen (join QR, live board) full screen on the second monitor. With one monitor it opens nothing
# and says so. Used by start-booth.bat; by hand: powershell -ExecutionPolicy Bypass -File tools\open-stage.ps1 <url>
# -WhatIf prints the command instead of starting the browser.
param([Parameter(Mandatory)][string]$Url, [switch]$WhatIf)

Add-Type -AssemblyName System.Windows.Forms
$second = [System.Windows.Forms.Screen]::AllScreens | Where-Object { -not $_.Primary } | Select-Object -First 1
if (-not $second -and -not $WhatIf) { Write-Output "  One monitor found. Stage screen for a second one: $Url"; exit 0 }

$browser = @("$env:ProgramFiles\Google\Chrome\Application\chrome.exe", "${env:ProgramFiles(x86)}\Google\Chrome\Application\chrome.exe",
    "$env:LOCALAPPDATA\Google\Chrome\Application\chrome.exe", "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $browser) { Write-Output "  No Chrome or Edge found. Open the stage screen by hand: $Url"; exit 0 }

# A profile of its own: otherwise a browser that is already open takes the page and ignores the position.
$at = if ($second) { $second.Bounds } else { [System.Windows.Forms.Screen]::PrimaryScreen.Bounds }
$arguments = @("--app=$Url", "--window-position=$($at.X),$($at.Y)", "--window-size=$($at.Width),$($at.Height)", '--start-fullscreen',
    "--user-data-dir=`"$env:TEMP\updraft-stage`"", '--no-first-run', '--no-default-browser-check')
if ($WhatIf) { Write-Output "$browser $arguments"; exit 0 }
Start-Process $browser $arguments
Write-Output "  Stage screen: open on the second monitor."
