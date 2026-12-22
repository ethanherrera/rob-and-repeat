#!/bin/sh
# Sign nested native code before sealing the Unity application.
set -eu
app=$1
identity=$2
sign() {
    codesign --force --options runtime --timestamp --sign "$identity" "$@"
}
for folder in "$app/Contents/Frameworks" "$app/Contents/PlugIns"; do
    [ -d "$folder" ] || continue
    find "$folder" -depth \( -name '*.dylib' -o -name '*.bundle' -o -name '*.framework' \) -print |
    while IFS= read -r component; do
        sign "$component"
    done
done
sign --entitlements runbooks/mac-mono.entitlements "$app"
codesign --verify --deep --strict "$app"
