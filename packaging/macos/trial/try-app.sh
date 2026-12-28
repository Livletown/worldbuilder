#!/bin/bash
# TEMPORARY: installs, starts and uses the app; pictures are written in the log as text.
# Usage: try-app.sh <folder of the zip> <folder of a zip with an old version number>
sw_vers -productVersion; uname -m
HERE="$(cd "$(dirname "$0")" && pwd)"
swiftc -O -o /tmp/ui "$HERE/ui.swift" 2>&1 | grep error
ui() { /tmp/ui "$@"; }
shot() { sleep 0.8; screencapture -x /tmp/s.png; sips -s format jpeg -s formatOptions 50 -Z 1100 /tmp/s.png --out /tmp/s.jpg >/dev/null
  echo "PICTURE-START $1"; base64 -i /tmp/s.jpg | fold -w 4000; echo "PICTURE-END"; pgrep -x Worldbuilder >/dev/null || echo "FAULT not running: $1"; }
clickon() { local p; p=$(ui find "$1" "${2:-0}") && ui click $p; sleep 1.2; }
menu() { clickon "$1"; clickon "$2"; sleep 1.5; }
APP=/Applications/Worldbuilder.app
appear() { open "$APP"; for i in $(seq 1 60); do sleep 0.25; [ -n "$(ui wins)" ] && break; done; }
stop() { pkill -x Worldbuilder; sleep 1.5; rm -rf "$HOME/Library/Application Support/Worldbuilder/Recovery"; }
begin() { stop; appear; sleep 6; }
# at <x> <y>: a place in the front window, in the units of the wiki's pictures at 1000 dots wide
at() { local x y w h; read -r x y w h < <(ui front); awk -v x=$x -v y=$y -v a=$1 -v b=$2 'BEGIN { printf "%d %d", x + a * 1.24, y + 28 + b * 1.24 }'; }
ditto -x -k "$1"/*.zip /Applications
codesign --verify --deep --strict "$APP"; echo "codesign: $?"

echo "== splash: nothing pressed, key, click"
appear; ui wins; sleep 1; echo "nothing: $(ui wins)"; sleep 3; echo "after 4 s: $(ui wins)"; stop
appear; ui key 49; sleep 1; echo "key: $(ui wins)"; stop
appear; read -r SW SH < <(system_profiler SPDisplaysDataType | awk '/Resolution/{print $2, $4; exit}'); echo "screen $SW $SH"; C=$(osascript -e 'tell application "Finder" to get bounds of window of desktop' | tr -d ','); set -- "$@" $C; ui click $(( $5 / 2 )) $(( $6 / 2 )); sleep 1; echo "click: $(ui wins)"; stop

echo "== select tool"
begin; shot start; clickon Select
read -r X Y W H < <(ui front); P="$((X + W * 30 / 100)) $((Y + H * 57 / 100))"
ui click $P; shot select-click
ui click $P cmd; shot select-cmd-click
ui right $P cmd; shot select-cmd-right
ui click $P ctrl; shot select-ctrl-click
ui click $P; ui key 6 cmd

echo "== elections: parties and chart"
menu World "Elections..."; clickon "Modern democracy"; sleep 3; shot modern
ui click $(at 149 62); sleep 1; ui dump | sed '/Untitled map/,$d'; shot parties
ui drag $(at 222 327) $(at 246 327); shot parties-dragged
ui click $(at 640 200); shot chart-click
ui wheel $(at 680 180) 3; shot chart-wheel
ui drag $(at 760 180) $(at 640 180); shot chart-drag
echo "== elections: who can vote"
ui click $(at 205 62); sleep 1; ui dump | sed '/Untitled map/,$d'; shot laws
V=$(ui find "Who can vote"); set -- "$1" "$2" $V; VY=$4; read -r FX FY FW FH < <(ui front)
ui drag $((FX + 105)) $((VY + 33)) $((FX + 210)) $((VY + 85)); shot block-in
ui drag $((FX + 360)) $((VY + 33)) $((FX + 210)) $((VY + 85)); shot block-not-in
ui drag $((FX + 60)) $((VY + 85)) $((FX + 500)) $((VY + 280)); shot rule-pulled
ui drag $((FX + 210)) $((VY + 85)) $((FX + 500)) $((VY + 280)); shot block-out
ui click $((FX + 75)) $((VY + 33)); shot list-open
ui click $((FX + 500)) $((VY + 280)); shot list-closed

echo "== historical model"
begin; menu World "Elections..."; clickon "A historical model"; sleep 2; ui dump | sed '/Untitled map/,$d'; shot models
clickon "Read more in Wikipedia"; sleep 4; pgrep -x Safari >/dev/null && echo "OK browser opened" || echo "browser NOT opened"; shot browser; pkill -x Safari

echo "== houses"
begin; menu World "Generate people..."; clickon Houses; sleep 1; ui dump | sed '/Untitled map/,$d'; shot houses
ui drag $(at 640 180) $(at 870 180); shot house-drawn
ui click $(at 760 180) ctrl; shot house-ctrl-click; ui key 53
ui right $(at 760 180); shot house-right-click; ui key 53
ui key 6 cmd; shot house-undone
echo "== link two people"
begin; ui click $(ui find World); shot world-menu; ui dump | grep AXMenuItem; ui key 53

echo "== a copy that believes it is 0.81.0"
stop; rm -rf "$APP"; ditto -x -k "$2"/*.zip /Applications; begin; sleep 3
clickon "Version 0.82.0 available"; sleep 1; ui dump | sed '/Untitled map/,$d'; shot update-window
clickon "Open the download page"; sleep 4; pgrep -x Safari >/dev/null && echo "OK browser opened" || echo "browser NOT opened"; shot update-page
ls ~/Library/Logs/DiagnosticReports 2>/dev/null
exit 0
