#!/usr/bin/env sh
# UPDRAFT booth mode on macOS / Linux: relay + the browser booth screen + dashboard on this machine. Phones join over
# the booth's own Wi-Fi or a hotspot. Only the first start downloads the WebGL build; after that it runs offline.
#   ./start-booth.sh            room BOOTH        ROOM=HALL2 ./start-booth.sh   another screen
set -e
cd "$(dirname "$0")"
ROOM=${ROOM:-BOOTH}
RELAY=http://localhost:5080
command -v dotnet >/dev/null || { echo "The relay needs the .NET 10 SDK: https://dotnet.microsoft.com/download"; exit 1; }

if [ ! -f relay/wwwroot/play/index.html ]; then
  echo "Downloading the browser build once..."
  curl -fL --retry 2 -o /tmp/updraft-webgl.zip "$(head -n1 relay/webgl-release-url.txt)"
  mkdir -p relay/wwwroot/play && unzip -oq /tmp/updraft-webgl.zip -d relay/wwwroot/play
fi

if ! curl -fs -o /dev/null "$RELAY/stats"; then
  (cd relay && dotnet run -c Release --urls http://0.0.0.0:5080) &
  i=0; until curl -fs -o /dev/null "$RELAY/stats"; do i=$((i + 1)); [ $i -gt 180 ] && { echo "The relay did not start."; exit 1; }; sleep 1; done
fi

open_url() { command -v open >/dev/null && open "$1" || xdg-open "$1"; }
open_url "$RELAY/play/?room=$ROOM"
open_url "$RELAY/dashboard?room=$ROOM"
echo "Second monitor for the line: $RELAY/stage?room=$ROOM  Staff guide: docs/BOOTH.md"
echo "UPDRAFT booth is up: room $ROOM. Phones scan the QR on the game screen. Staff PIN: printed above. Ctrl+C stops it."
wait
