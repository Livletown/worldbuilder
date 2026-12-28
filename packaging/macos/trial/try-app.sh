#!/bin/bash
# TEMPORARY: installs, starts and uses the app; pictures are written in the log as text.
# Usage: try-app.sh <folder of the zip> <folder of a zip with an old version number>
sw_vers -productVersion; uname -m
HERE="$(cd "$(dirname "$0")" && pwd)"
swiftc -O -o /tmp/ui "$HERE/ui.swift" 2>&1 | grep error
ui() { /tmp/ui "$@"; }
shot() { sleep 0.8; screencapture -x /tmp/s.png; sips -s format jpeg -s formatOptions 50 -Z 1100 /tmp/s.png --out /tmp/s.jpg >/dev/null
  echo "PICTURE-START $1"; base64 -i /tmp/s.jpg | fold -w 4000; echo "PICTURE-END"; pgrep -x Worldbuilder >/dev/null || echo "FAULT not running: $1"; }
clickon() { local p i; for i in $(seq 1 30); do p=$(ui find "$1" 2>/dev/null) && break; sleep 0.5; done; [ -n "$p" ] && ui click $p || echo "NOT FOUND $1"; sleep 1.5; }
count() { ui dump | grep -c AXWindow; }
nwin() { ui wins | wc -w; }
# opens a window from the app's menu and waits for a word of it; says how long it took, and tries again with a picture
menu() { local t i; for t in 1 2 3; do
    clickon "$1"; sleep 1; shot "menu-open-$t"; clickon "$2"
    for i in $(seq 1 60); do ui find "$3" >/dev/null 2>&1 && { echo "opened $2 at try $t after ~$i halves"; sleep 1.5; return; }; sleep 0.5; done
    echo "FAULT? $2 not open, try $t, windows: $(ui wins)"; shot "not-open-$t"
  done; }
APP=/Applications/Worldbuilder.app
appear() { open "$APP"; for i in $(seq 1 60); do sleep 0.25; [ -n "$(ui wins)" ] && break; done; }
stop() { pkill -x Worldbuilder; sleep 1.5; rm -rf "$HOME/Library/Application Support/Worldbuilder/Recovery"; }
begin() { stop; appear; for i in $(seq 1 80); do ui find "Demo map" >/dev/null 2>&1 && break; sleep 0.5; done; sleep 1; }
# at <x> <y>: a place in the front window, in the units of the wiki's pictures at 1000 dots wide
at() { local x y w h; read -r x y w h < <(ui front); awk -v x=$x -v y=$y -v a=$1 -v b=$2 'BEGIN { printf "%d %d", x + a * 1.24, y + 28 + b * 1.24 }'; }
ditto -x -k "$1"/*.zip /Applications
codesign --verify --deep --strict "$APP"; echo "codesign: $?"


# line <name>: "x y width height" of a named thing (x y = its middle)
line() { for i in $(seq 1 20); do ui dump | grep -qF "[$1" && break; sleep 0.5; done; ui dump | grep -F "[$1" | head -1 | sed -E 's/.*\] (-?[0-9]+),(-?[0-9]+) ([0-9]+)x([0-9]+)$/\1 \2 \3 \4/'; }
elected() { ui dump | grep -E "AXStaticText \[(Parliament|President), " | head -1; }

echo "== houses"
begin; menu World "Generate people..." Houses; clickon Houses; sleep 1; read -r FX FY FW FH < <(ui front)
NY=$(line "3 new houses" | cut -d' ' -f2); BX=$((FX + FW * 80 / 100)); echo "band $BX $NY"
made() { ui dump | grep -E "[0-9]+ marriages to add" | head -1; }
ui right $BX $((NY + 35)); shot house-right-menu
ui key 53; sleep 1; echo "before: $(made)"
ui drag $BX $((NY + 35)) $BX $((NY + 67)); sleep 3; echo "wedding: $(made)"; shot house-wedding
ui right $BX $((NY + 35)); shot house-right-menu-2; ui key 53; sleep 1
ui key 6 cmd; sleep 3; echo "undone: $(made)"; shot house-undone
exit 0
