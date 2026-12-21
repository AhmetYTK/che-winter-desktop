#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p ../dist
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
app="$work/image/che Winter.app"
mkdir -p "$app/Contents/"{MacOS,Resources}
sips -s format png ../app/Winter.ico --out "$work/icon.png"
sips -z 512 512 "$work/icon.png" --out "$work/large.png"
sips -s format icns "$work/large.png" --out "$app/Contents/Resources/Winter.icns"
cp Info.plist "$app/Contents/"
cp ../LICENSE "$app/Contents/Resources/"
plutil -lint "$app/Contents/Info.plist"
xcrun swiftc -swift-version 5 -D FIXTURE Sources/*.swift Tests.swift -o "$work/tests"
"$work/tests"
for arch in arm64 x86_64; do
    xcrun swiftc -swift-version 5 -target "$arch-apple-macos13.0" -O Sources/*.swift -o "$work/$arch"
done
exe="$app/Contents/MacOS/Winter"
lipo -create "$work/arm64" "$work/x86_64" -output "$exe"
lipo "$exe" -verify_arch arm64 x86_64
codesign --force --sign - "$app"
codesign --verify --strict --verbose "$app"
"$exe" &
pid=$!
sleep 4
kill -0 "$pid"
"$exe" &
second=$!
sleep 2
if kill -0 "$second" 2>/dev/null; then
    kill "$second" "$pid"
    echo "Duplicate instance still running"
    exit 1
fi
wait "$second"
kill -0 "$pid"
echo "Single instance launch passed"
kill "$pid"
wait "$pid" || true
ln -s /Applications "$work/image/Applications"
out=../dist/che-Winter-macOS.dmg
hdiutil create -ov -volname 'che Winter' -srcfolder "$work/image" -format UDZO "$out"
hdiutil verify "$out"
(cd ../dist && shasum -a 256 che-Winter-macOS.dmg > che-Winter-macOS.dmg.sha256)
