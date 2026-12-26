#!/bin/bash
# Usage: Tools/make-poetry-preview.sh /path/to/the-built-game.app
set -eu
game="${1:?Pass a built Mac game.app}"
test -d "$game/Contents/MacOS"
app="$(dirname "$game")/直达第三景·寻诗径.app"
if [ -e "$app" ]; then echo "Already exists: $app" >&2; exit 1; fi
mkdir -p "$app/Contents/MacOS"
info="$app/Contents/Info.plist"
/usr/bin/plutil -create xml1 "$info"
/usr/bin/plutil -insert CFBundleIdentifier -string cn.huishan.preview.poetry "$info"
/usr/bin/plutil -insert CFBundleName -string '直达第三景·寻诗径' "$info"
/usr/bin/plutil -insert CFBundleVersion -string 1 "$info"
/usr/bin/plutil -insert CFBundlePackageType -string APPL "$info"
/usr/bin/plutil -insert CFBundleExecutable -string PoetryPreview "$info"
/usr/bin/plutil -insert GardenPlayerName -string "$(basename "$game")" "$info"
/usr/bin/clang -fobjc-arc -Os -framework Foundation "$(dirname "$0")/PoetryPreview.m" -o "$app/Contents/MacOS/PoetryPreview"
/usr/bin/codesign -s - "$app"
/usr/bin/codesign --verify --strict "$app"
