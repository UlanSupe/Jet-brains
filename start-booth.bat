@echo off
rem UPDRAFT booth mode: relay + booth screen + dashboard on this PC, and the stage screen on a second monitor. Phones join over the booth's own Wi-Fi router
rem or a phone hotspot; nothing goes to the internet. Only the very first start may download the game (if this
rem folder has no build); after that it runs offline.
rem   start-booth.bat               the booth, room BOOTH (the printed QR / join link stays valid across restarts)
rem   start-booth.bat -autopilot    extra arguments go to the game (-autopilot, -democrowd, ...)
rem   set ROOM=HALL2 ^& start-booth.bat   a second booth screen on the same relay
rem   set ONLINE=1 ^& start-booth.bat     online sky: the booth plays on the public relay, so fans watching the stream
rem                                      or at home play the same flight as the line (needs internet)
setlocal
cd /d "%~dp0"
if defined ONLINE goto online
if not defined ROOM set ROOM=BOOTH
set RELAY=http://localhost:5080

where dotnet >nul 2>nul || (echo The relay needs the .NET 10 SDK: https://dotnet.microsoft.com/download & pause & exit /b 1)

rem 1. Relay, in its own window (it prints the staff PIN). Already running? Reuse it.
curl -fs -o nul %RELAY%/stats && goto relay_up
start "UPDRAFT relay - close this window to stop the booth" cmd /k "cd /d relay && dotnet run -c Release --urls http://0.0.0.0:5080"
echo Starting the relay (the first start also builds it, up to a minute)...
for /l %%i in (1,1,180) do (
  curl -fs -o nul %RELAY%/stats && goto relay_up
  ping -n 2 127.0.0.1 >nul
)
echo The relay did not start: see its window.
pause
exit /b 1
:relay_up

goto game

:online
rem A room of its own on the public relay: a fixed public code could be taken over by any other screen.
if not defined ROOM set ROOM=C9%RANDOM%
set RELAY=https://updraft-relay.onrender.com
echo Waking the public relay (a free host can take up to a minute)...
curl -fs -o nul --retry 6 --retry-delay 10 --retry-all-errors --max-time 90 %RELAY%/stats || (echo The public relay is unreachable: run start-booth.bat without ONLINE for an offline booth. & pause & exit /b 1)
start "" "%RELAY%/overlay?room=%ROOM%&bg=1"

:game
rem 2. The booth screen: this repo's build, else the release unpacked into booth-game\, else the browser build.
set GAME=
if exist "Updraft\Builds\Windows\UPDRAFT.exe" set "GAME=Updraft\Builds\Windows\UPDRAFT.exe"
if not defined GAME if exist "booth-game\UPDRAFT.exe" set "GAME=booth-game\UPDRAFT.exe"
if not defined GAME call :download
if defined GAME (start "" "%GAME%" -relay %RELAY% -room %ROOM% %*) else (start "" "%RELAY%/play/?room=%ROOM%")

rem 3. The events team's dashboard for this screen.
start "" "%RELAY%/dashboard?room=%ROOM%"
echo.
echo   UPDRAFT booth is up: room %ROOM%. Phones scan the QR on the game screen.

rem 4. The stage screen (join QR, live board) full screen on the second monitor, if there is one.
powershell -NoProfile -ExecutionPolicy Bypass -File tools\open-stage.ps1 "%RELAY%/stage?room=%ROOM%"
echo   Staff guide, one page: docs\BOOTH.md
if defined ONLINE (
  echo   Online sky: anyone can play this flight at %RELAY%/?room=%ROOM%
  echo   Stream overlay for OBS ^(browser source, 1920x1080^): %RELAY%/overlay?room=%ROOM%
  echo   Staff PIN: the public relay's ADMIN_PIN.
) else (
  echo   Staff PIN: in the relay window. Stop the booth: close the relay window.
  echo   First start: if Windows asks, allow dotnet on PRIVATE networks so phones can reach port 5080.
)
exit /b 0

:download
set /p URL=<relay\webgl-release-url.txt
set "URL=%URL:updraft-webgl.zip=UPDRAFT-windows.zip%"
echo No game build in this folder: downloading it once from %URL%
curl -fL --retry 2 -o "%TEMP%\updraft-windows.zip" "%URL%" || (echo No internet and no game build: opening the browser build instead. & exit /b 0)
if not exist booth-game mkdir booth-game
tar -xf "%TEMP%\updraft-windows.zip" -C booth-game && set "GAME=booth-game\UPDRAFT.exe"
exit /b 0
