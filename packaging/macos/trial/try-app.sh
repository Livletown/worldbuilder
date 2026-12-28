#!/bin/bash
# TEMPORARY: installs, starts and uses the app; pictures are written in the log as text.
# Usage: try-app.sh <folder of the zip> [<folder of a zip with an old version number>]
sw_vers -productVersion; uname -m
HERE="$(cd "$(dirname "$0")" && pwd)"
swiftc -O -o /tmp/ui "$HERE/ui.swift" 2>&1 | grep error
ui() { /tmp/ui "$@"; }
shot() { screencapture -x /tmp/s.png; sips -s format jpeg -s formatOptions 55 -Z 1100 /tmp/s.png --out /tmp/s.jpg >/dev/null
  echo "PICTURE-START $1"; base64 -i /tmp/s.jpg | fold -w 4000; echo "PICTURE-END"; }
alive() { pgrep -x Worldbuilder >/dev/null && echo "OK running: $1" || echo "FAULT not running: $1"; }
clickon() { local p; p=$(ui find "$1" "${2:-0}") && ui click $p; sleep 1.2; }
menu() { clickon "$1"; clickon "$2"; sleep 1.5; }
stop() { pkill -x Worldbuilder; sleep 2; }
ditto -x -k "$1"/*.zip /Applications
APP=/Applications/Worldbuilder.app
codesign --verify --deep --strict "$APP"; echo "codesign: $?"
echo "== splash closed by a key"
open "$APP"; for i in 1 2 3 4 5 6; do sleep 0.5; pgrep -x Worldbuilder >/dev/null && [ "$(osascript -e 'tell application "System Events" to count windows of process "Worldbuilder"' 2>/dev/null)" = 1 ] && break; done
osascript -e 'tell application "System Events" to tell process "Worldbuilder" to get {name, size} of windows'
ui key 49; sleep 1; osascript -e 'tell application "System Events" to tell process "Worldbuilder" to get {name, size} of windows'
sleep 9; alive main; shot main; ui dump | head -150
osascript -e 'tell application "System Events" to tell process "Worldbuilder" to get name of menu bar items of menu bar 1'
echo "== map clicks"
read -r W H < <(osascript -e 'tell application "System Events" to tell process "Worldbuilder" to get size of window 1' | tr -d ','); read -r X Y < <(osascript -e 'tell application "System Events" to tell process "Worldbuilder" to get position of window 1' | tr -d ',')
MX=$((X + W * 30 / 100)); MY=$((Y + H * 57 / 100)); echo "map point $MX $MY"
ui click $MX $MY; sleep 1; shot click
ui click $MX $MY cmd; sleep 1; shot cmd-click
ui right $MX $MY cmd; sleep 1; shot cmd-right-click
ui click $MX $MY ctrl; sleep 1; shot ctrl-click
echo "== windows"
menu World "Elections..."; shot elections; ui dump | head -170; alive elections
ui key 13 cmd; sleep 1
menu World "Generate people..."; clickon Houses; shot houses; ui dump | tail -90; alive houses
ui key 13 cmd; sleep 1
menu Help "Check for updates..."; sleep 3; shot updates; ui key 13 cmd; sleep 1
osascript -e 'tell application "Worldbuilder" to quit'; sleep 4; pgrep -x Worldbuilder && { echo "still open after Quit"; shot quit; }; stop
if [ -n "${2:-}" ]; then
  echo "== a copy that believes it is 0.81.0"
  rm -rf "$APP"; ditto -x -k "$2"/*.zip /Applications; open "$APP"; sleep 16; shot old-start; ui dump | tail -40; stop
fi
ls ~/Library/Logs/DiagnosticReports 2>/dev/null
exit 0
