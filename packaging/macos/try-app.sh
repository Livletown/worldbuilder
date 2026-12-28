#!/bin/bash
# TEMPORARY first exploration: install, start, photograph.
APPS="$1"; mkdir -p "$2"; OUT="$(cd "$2" && pwd)"
exec > >(tee "$OUT/log.txt") 2>&1
n=0
shot() { n=$((n+1)); screencapture -x "$OUT/$(printf %02d $n)-$1.png" || echo "NO PICTURE $1"; }
alive() { pgrep -x Worldbuilder >/dev/null && echo "OK running: $1" || echo "FAULT not running: $1"; }
sw_vers; uname -m
ditto -x -k "$APPS"/*.zip /Applications
APP=/Applications/Worldbuilder.app
codesign --verify --deep --strict --verbose=2 "$APP"; echo "codesign: $?"
spctl -a -vv "$APP"; echo "gatekeeper (a refusal is expected): $?"
echo "--- oldest macOS wanted by each library"
for f in "$APP"/Contents/MacOS/*.dylib "$APP/Contents/MacOS/Worldbuilder"; do echo "$(basename "$f") $(otool -l "$f" | awk '/LC_BUILD_VERSION/{b=1} b&&/minos/{print $2;b=0} /LC_VERSION_MIN_MACOSX/{v=1} v&&/version/{print $2;v=0}' | tr '\n' ' ')"; done
lipo -archs "$APP/Contents/MacOS/Worldbuilder"
which cliclick || brew install cliclick 2>&1 | tail -2
shot desktop
open "$APP"; sleep 2; shot splash; alive splash
sleep 14; shot main; alive main
mkdir -p ~/maps; cp tests/Storage.Tests/TestFiles/old-versions/one-file-0.65.0.worldmap ~/maps/Europe.worldmap
mdls -name kMDItemKind -name kMDItemContentType ~/maps/Europe.worldmap
osascript -e 'tell application "Finder" to get kind of (POSIX file "'$HOME'/maps/Europe.worldmap" as alias)'
open ~/maps/Europe.worldmap; sleep 5; shot opened-while-open; alive opened-while-open
osascript -e 'tell application "System Events" to tell process "Worldbuilder" to get {name, position, size} of windows'
osascript -e 'tell application "System Events" to tell process "Worldbuilder" to get name of menu bar items of menu bar 1'
cliclick p
osascript -e 'tell application "Worldbuilder" to quit'; sleep 4
pgrep -x Worldbuilder && { echo "still open after Quit"; shot after-quit; pkill -x Worldbuilder; sleep 2; }
open ~/maps/Europe.worldmap; sleep 16; shot opened-while-closed; alive opened-while-closed
osascript -e 'tell application "System Events" to tell process "Worldbuilder" to get name of windows'
ls -R "$HOME/Library/Application Support/Worldbuilder"
ls ~/Library/Logs/DiagnosticReports 2>/dev/null
cp ~/Library/Logs/DiagnosticReports/Worldbuilder* "$OUT" 2>/dev/null
lsof -p "$(pgrep -x Worldbuilder)" | grep -iE "miniaudio|\.mp3|CoreAudio" | head
system_profiler SPAudioDataType
exit 0
