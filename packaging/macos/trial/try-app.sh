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
menu() { clickon "$1"; clickon "$2"; sleep 1.5; }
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

echo "== splash on a slow Mac"
appear; for i in $(seq 1 12); do echo "$i: $(ui wins)"; sleep 1; done
echo "== parties and chart"
begin; menu World "Elections..."; clickon "Modern democracy"; sleep 3
clickon Parties; read -r WX WY _ < <(line Workers); read -r GX _ < <(line Greens); echo "cell $GX $WY"
ui drag $GX $WY $((GX + 16)) $WY; shot parties-dragged
read -r FX FY FW FH < <(ui front); elected
CX=$((FX + FW * 62 / 100)); CY=$((FY + FH * 38 / 100))
ui click $CX $CY; sleep 1; elected; ui click $((CX + 60)) $CY; sleep 1; elected; shot chart-click
ui wheel $CX $CY 3; sleep 1; ui click $CX $CY; sleep 1; elected; shot chart-wheel-click
ui drag $CX $CY $((CX + 90)) $CY; sleep 1; elected; shot chart-drag

echo "== who can vote"
begin; menu World "Elections..."; clickon "Modern democracy"; sleep 3
read -r TX TY _ < <(line Opinion); read -r PX _ < <(line Parties); ui click $(( (TX + PX) / 2 )) $TY; sleep 1
read -r VX VY _ < <(line "Who can vote"); read -r FX FY FW FH < <(ui front)
ui drag $((FX + 105)) $((VY + 33)) $((FX + 210)) $((VY + 74)); sleep 1
ui click $((FX + 420)) $((VY - 140)); shot values-closed-elsewhere
ui drag $((FX + 32)) $((VY + 82)) $((FX + 420)) $((VY - 140)); shot rule-dragged
ui drag $((FX + 225)) $((VY + 78)) $((FX + 420)) $((VY - 140)); shot block-dragged-out
ui drag $((FX + 325)) $((VY + 33)) $((FX + 170)) $((VY + 74)); shot not-dragged-in

echo "== historical models"
begin; menu World "Elections..."; clickon "A historical model"; sleep 2
read -r AX AY AW _ < <(line "Ancient world"); ui click $((AX - AW / 2 - 19)) $AY; shot branch-closed
ui click $((AX - AW / 2 - 19)) $AY; shot branch-open

echo "== houses"
begin; menu World "Generate people..."; clickon Houses; sleep 1; read -r FX FY FW FH < <(ui front)
NY=$(line "3 new houses" | cut -d' ' -f2); BX=$((FX + FW * 80 / 100)); echo "band $BX $NY"
ui click $BX $((NY + 35)) ctrl; shot house-ctrl-menu
ui click $((FX + FW * 25 / 100)) $NY; sleep 1
ui right $BX $((NY + 35)); shot house-right-menu
ui click $((FX + FW * 25 / 100)) $NY; sleep 1
ui drag $BX $((NY + 35)) $BX $((NY + 67)); sleep 1; shot house-wedding
ui drag $BX $((NY + 67)) $BX $((NY + 131)); sleep 1; shot house-branch
ui key 6 cmd; sleep 1; ui key 6 cmd; sleep 1; shot house-undone-twice
exit 0
