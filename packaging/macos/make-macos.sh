#!/usr/bin/env bash
# make-macos.sh
#
# WHAT: builds "Worldbuilder.app" for one kind of Mac and zips it.
# USAGE: packaging/macos/make-macos.sh <osx-arm64|osx-x64> <version> <output folder>
#   osx-arm64 = Apple Silicon Macs (M1 and later); osx-x64 = Intel Macs.
#
# WHY each step:
#   1. "dotnet publish --self-contained" bundles .NET itself, so friends install nothing else.
#   2. A macOS app is a folder with a fixed layout: Contents/MacOS holds the
#      program, Contents/Info.plist describes it.
#   3. "codesign -s -" adds an ad-hoc signature (free, no Apple account). Apple
#      Silicon Macs refuse to run unsigned code at all; ad-hoc signed code runs
#      after the one-time "Open Anyway" step described in docs/INSTALL.md.
#   4. "ditto" zips the app while keeping macOS file attributes intact.
set -euo pipefail

RID="$1"
VERSION="$2"
OUT="$(mkdir -p "$3" && cd "$3" && pwd)"   # made absolute, so later "cd" cannot misplace the zip

case "$RID" in
  osx-arm64) LABEL="AppleSilicon" ;;
  osx-x64)   LABEL="Intel" ;;
  *) echo "Unknown runtime identifier: $RID" >&2; exit 1 ;;
esac

REPO_ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT   # delete the temporary folder however the script ends
APP="$WORK/Worldbuilder.app"

# 1. Compile and publish.
dotnet publish "$REPO_ROOT/src/4-AppHost/Worldbuilder.AppHost.csproj" \
  -c Release -r "$RID" --self-contained true -o "$WORK/publish"

# Native debug files of the drawing libraries are about 100 MB and useless to users.
rm -f "$WORK"/publish/lib*.pdb

# 2. Assemble the .app folder.
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$WORK/publish/." "$APP/Contents/MacOS/"
# The music and the notices are not programs: their place is Resources (AppFolders.cs looks for the music there).
mv "$APP/Contents/MacOS/music" "$APP/Contents/Resources/music"
mv "$APP/Contents/MacOS/THIRD-PARTY-NOTICES.md" "$APP/Contents/Resources/"
sed "s/__VERSION__/$VERSION/g" "$REPO_ROOT/packaging/macos/Info.plist" > "$APP/Contents/Info.plist"
cp "$REPO_ROOT/packaging/icon/worldbuilder.icns" "$APP/Contents/Resources/worldbuilder.icns"   # the icon Info.plist names
chmod +x "$APP/Contents/MacOS/Worldbuilder"

# 3. Ad-hoc signature (only possible on a Mac).
if command -v codesign >/dev/null 2>&1; then
  codesign --force --deep --sign - "$APP"
else
  echo "codesign not found (not on macOS): app left unsigned." >&2
fi

# 4. Zip.
ZIP="$OUT/Worldbuilder-$VERSION-macOS-$LABEL.zip"
if command -v ditto >/dev/null 2>&1; then
  ditto -c -k --keepParent "$APP" "$ZIP"
else
  (cd "$WORK" && zip -qr "$ZIP" "Worldbuilder.app")
fi
echo "Created $ZIP"
