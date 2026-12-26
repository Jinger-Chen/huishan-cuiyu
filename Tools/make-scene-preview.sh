#!/bin/bash
# Usage: Tools/make-scene-preview.sh /path/to/the-built-game.app poetry|cave
set -eu
game="${1:?Pass a built Mac game.app}"
test -d "$game/Contents/MacOS"
case "${2:-}" in
    poetry) label="直达第三景·寻诗径" ;;
    cave) label="直达第四景·涵光洞" ;;
    *) echo "Choose poetry or cave" >&2; exit 1 ;;
esac
app="$(dirname "$game")/$label.app"
if [ -e "$app" ]; then echo "Already exists: $app" >&2; exit 1; fi
mkdir -p "$app/Contents/MacOS"
info="$app/Contents/Info.plist"
/usr/bin/plutil -create xml1 "$info"
/usr/bin/plutil -insert CFBundleIdentifier -string "cn.huishan.preview.$2" "$info"
/usr/bin/plutil -insert CFBundleName -string "$label" "$info"
/usr/bin/plutil -insert CFBundleVersion -string 1 "$info"
/usr/bin/plutil -insert CFBundlePackageType -string APPL "$info"
/usr/bin/plutil -insert CFBundleExecutable -string ScenePreview "$info"
/usr/bin/plutil -insert GardenPreviewScene -string "$2" "$info"
/usr/bin/plutil -insert GardenPlayerName -string "$(basename "$game")" "$info"
/usr/bin/clang -fobjc-arc -Os -framework Foundation "$(dirname "$0")/ScenePreview.m" -o "$app/Contents/MacOS/ScenePreview"
/usr/bin/codesign -s - "$app"
/usr/bin/codesign --verify --strict "$app"
