#!/bin/bash
# Construit l'application puis le fichier .dmg dans dist/.
# Usage : ./build.sh            les deux versions
#         ./build.sh intel      Intel seulement
#         ./build.sh silicon    Apple Silicon seulement
set -euo pipefail
cd "$(dirname "$0")"
for f in yt-dlp/yt-dlp_macos deno-aarch64/deno deno-x86_64/deno \
         ffmpeg-aarch64/ffmpeg ffmpeg-aarch64/ffprobe ffmpeg-x86_64/ffmpeg ffmpeg-x86_64/ffprobe; do
  [ -x "vendor/$f" ] || { ./fetch-vendor.sh; break; }
done
mkdir -p dist

icone() { # <fichier .icns> : l'icône de l'appli, à partir du logo, dans toutes les tailles de macOS
  local set="build/AppIcon.iconset"
  rm -rf "$set" && mkdir -p "$set"
  for t in 16 32 128 256 512; do
    sips -z "$t" "$t" assets/logo.png --out "$set/icon_${t}x${t}.png" >/dev/null
    sips -z $((t * 2)) $((t * 2)) assets/logo.png --out "$set/icon_${t}x${t}@2x.png" >/dev/null
  done
  iconutil -c icns "$set" -o "$1"
}

build() { # <architecture Swift> <architecture Deno> <nom du .dmg>
  local root="build/$1" app="build/$1/YouTube Music Grabber.app"
  rm -rf "$root" "dist/$3"
  mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources/deno"
  swiftc -O -parse-as-library -target "$1-apple-macos15.0" \
    Sources/*.swift -o "$app/Contents/MacOS/YouTubeMusicGrabber"
  cp Info.plist "$app/Contents/"
  cp THIRD-PARTY-LICENSES.md "$app/Contents/Resources/"
  cp assets/logo.png "$app/Contents/Resources/logo.png"
  cp assets/polices/Pacifico-Regular.ttf "$app/Contents/Resources/"
  icone "$app/Contents/Resources/AppIcon.icns"
  cp -R vendor/yt-dlp "$app/Contents/Resources/"
  cp "vendor/deno-$2/deno" "$app/Contents/Resources/deno/"
  cp -R "vendor/ffmpeg-$2" "$app/Contents/Resources/ffmpeg"
  codesign --force --sign - "$app"
  codesign --verify --strict "$app"
  ln -s /Applications "$root/Applications"
  hdiutil create -quiet -volname "YouTube Music Grabber" -srcfolder "$root" \
    -format UDZO "dist/$3"
}

target="${1:-all}"
case "$target" in
  silicon|intel|all) ;;
  *) echo "Usage : $0 [silicon|intel]" >&2; exit 1 ;;
esac
[ "$target" = intel ] || build arm64 aarch64 YouTubeMusicGrabber-Silicon.dmg
[ "$target" = silicon ] || build x86_64 x86_64 YouTubeMusicGrabber-Intel.dmg
ls -lh dist
