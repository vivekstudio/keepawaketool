#!/usr/bin/env bash
# Wraps a self-contained osx-arm64 publish folder into KeepAwake.app and zips it.
# Usage: packaging/macos/make-app.sh <publish-dir> <version> <output-zip>
# Runs on macOS (needs codesign and ditto). The app is ad-hoc signed, not notarized.
set -euo pipefail

publish_dir="$1"
version="$2"
out_zip="$3"
here="$(cd "$(dirname "$0")" && pwd)"
work="$(mktemp -d)"
app="$work/KeepAwake.app"

mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
cp -R "$publish_dir"/. "$app/Contents/MacOS/"
sed "s/__VERSION__/$version/g" "$here/Info.plist" > "$app/Contents/Info.plist"
cp "$here/KeepAwake.icns" "$app/Contents/Resources/KeepAwake.icns"
chmod +x "$app/Contents/MacOS/KeepAwakeTool"

# Apple Silicon refuses to run unsigned code, so sign ad hoc. Accessibility permission is
# tied to this signature, so each new build may need the permission granted again.
codesign --force --deep --sign - "$app"
codesign --verify --deep --strict "$app"

rm -f "$out_zip"
ditto -c -k --keepParent "$app" "$out_zip"
echo "Wrote $out_zip"
