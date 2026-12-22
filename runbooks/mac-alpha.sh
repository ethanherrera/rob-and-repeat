#!/bin/sh
set -eu
version=$(awk '/^  bundleVersion: / {print $2; exit}' ProjectSettings/ProjectSettings.asset)
case "$version" in ''|*[!0-9A-Za-z.-]*) echo 'Invalid Unity bundleVersion' >&2; exit 1;; esac
dir="$PWD/Builds/MacAlpha/$version"
app="$dir/Rob and Repeat.app"
archive="Rob-and-Repeat-$version-mac.zip"
target=ethanherrera/rob-and-repeat:mac-alpha
mkdir -p "$dir" Logs
cleanup() {
    case "$temp" in
        "${TMPDIR:-/tmp}"/rob-repeat-mac.????????|"$dir"/.package.????????)
            if ! pgrep -f -- "$temp/" >/dev/null; then
                find "$temp" -depth -delete
            fi;;
    esac
}
icon=ArtSource/AppIcon.icns
install_icon() {
    plutil -replace CFBundleIconFile -string PlayerIcon.icns "$1/Contents/Info.plist"
    cp "$icon" "$1/Contents/Resources/PlayerIcon.icns"
}
check_app() {
    icon_name=$(plutil -extract CFBundleIconFile raw "$1/Contents/Info.plist")
    cmp "$icon" "$1/Contents/Resources/$icon_name" || {
        echo 'The Mac app icon is missing or outdated. Rebuild with make package-mac.' >&2
        exit 1
    }
    bin=$(plutil -extract CFBundleExecutable raw "$1/Contents/Info.plist")
    test "$(plutil -extract CFBundleShortVersionString raw "$1/Contents/Info.plist")" = "$version"
    test -x "$1/Contents/MacOS/$bin"
    lipo "$1/Contents/MacOS/$bin" -verify_arch arm64 x86_64
    codesign --verify --deep --strict "$1"
    if find "$1" \( -name Saves -o -name '*.sav' -o -name 'career*.json' -o -name '.env' -o -name butler_creds \) -print | grep -q .; then
        echo 'Unexpected player data or credentials in build' >&2
        exit 1
    fi
}
signed="Rob-and-Repeat-$version-mac-notarized.zip"
profile=RobAndRepeat
team=2GZDYB5XCG
check_credentials() {
    identities=$(security find-identity -v -p codesigning | awk -v team="$team" '/"Developer ID Application: / && index($0, "(" team ")") {print $2}')
    identity=${MAC_SIGN_IDENTITY:-$identities}
    if [ "$(printf '%s\n' "$identity" | wc -l)" -ne 1 ] || [ -z "$identity" ] ||
       ! printf '%s\n' "$identities" | grep -Fxq -- "$identity"; then
        echo "Need one Developer ID Application identity. For multiple certificates set MAC_SIGN_IDENTITY to its SHA-1 fingerprint." >&2
        exit 1
    fi
    xcrun notarytool history --keychain-profile "$profile" --output-format json >/dev/null || {
        echo "Configure the RobAndRepeat profile with make mac-notary-login." >&2
        exit 1
    }
}
check_signer() {
    details=$(codesign -dv --verbose=4 "$1" 2>&1)
    printf '%s\n' "$details" | grep -q '^Authority=Developer ID Application:' || return 1
    printf '%s\n' "$details" | grep -Fxq "TeamIdentifier=$team"
}
verify_release() {
    ditto -xk "$1" "$temp/check"
    candidate="$temp/check/Rob and Repeat.app"
    check_app "$candidate"
    check_signer "$candidate"
    xcrun stapler validate "$candidate"
    spctl --assess --type execute --verbose=2 "$candidate"
}
submit_to_apple() {
    receipt="$PWD/Logs/MacNotary-$version-$(date -u +%Y%m%dT%H%M%SZ).json"
    echo "Waiting for Apple. Submission record at $receipt"
    xcrun notarytool submit "$1" --keychain-profile "$profile" --wait --output-format json > "$receipt"
    if [ "$(plutil -extract status raw "$receipt")" != Accepted ]; then
        echo "Apple did not accept this submission. Review $receipt." >&2
        exit 1
    fi
}
deliver_dmg() {
    downloads="$HOME/Downloads"
    mkdir -p "$downloads"
    name="$image"
    n=1
    while [ -e "$downloads/$name" ] || [ -L "$downloads/$name" ] ||
          [ -e "$downloads/$name.sha256" ] || [ -L "$downloads/$name.sha256" ]; do
        name="${image%.dmg} ($n).dmg"
        n=$((n+1))
    done
    mv -n "$disk" "$downloads/$name"
    test ! -e "$disk"
    (cd "$downloads" && set -C && shasum -a 256 "$name" > "$name.sha256")
    echo "$downloads/$name"
}
cleanup_image() {
    if [ "$mounted" = yes ]; then
        hdiutil detach "$temp/mount" || { echo "Detach $temp/mount before cleanup" >&2; return 1; }
    fi
    cleanup
}
case "$1" in
dmg|notarize-dmg)
    check_app "$app"
    temp=$(mktemp -d "$dir/.package.XXXXXXXX")
    mounted=no
    trap cleanup_image EXIT
    mkdir "$temp/source" "$temp/mount"
    candidate="$temp/source/Rob and Repeat.app"
    ditto "$app" "$candidate"
    ln -s /Applications "$temp/source/Applications"
    image="Rob-and-Repeat-$version-mac-local.dmg"
    if [ "$1" = notarize-dmg ]; then
        check_credentials
        sh runbooks/mac-sign.sh "$candidate" "$identity"
        check_signer "$candidate"
        image="Rob-and-Repeat-$version-mac.dmg"
    fi
    disk="$temp/$image"
    hdiutil create -volname "Rob and Repeat" -fs HFS+ -format UDZO -srcfolder "$temp/source" "$disk"
    if [ "$1" = notarize-dmg ]; then
        codesign --sign "$identity" --timestamp --identifier com.ethanherrera.RobAndRepeat.diskimage "$disk"
        submit_to_apple "$disk"
        xcrun stapler staple "$disk"
        xcrun stapler validate "$disk"
        codesign --verify --strict "$disk"
        spctl --assess --type open --context context:primary-signature -v "$disk"
    fi
    hdiutil verify "$disk"
    hdiutil attach -readonly -nobrowse -mountpoint "$temp/mount" "$disk"
    mounted=yes
    test "$(readlink "$temp/mount/Applications")" = /Applications
    check_app "$temp/mount/Rob and Repeat.app"
    if [ "$1" = notarize-dmg ]; then
        check_signer "$temp/mount/Rob and Repeat.app"
        spctl --assess --type execute -v "$temp/mount/Rob and Repeat.app"
    fi
    hdiutil detach "$temp/mount"
    mounted=no
    deliver_dmg
    ;;
check)
    check_credentials
    ;;
notarize)
    check_credentials
    (cd "$dir" && shasum -a 256 -c "$archive.sha256")
    temp=$(mktemp -d "$dir/.package.XXXXXXXX")
    trap 'cleanup' EXIT
    ditto -xk "$dir/$archive" "$temp/input"
    candidate="$temp/input/Rob and Repeat.app"
    check_app "$candidate"
    sh runbooks/mac-sign.sh "$candidate" "$identity"
    check_signer "$candidate"
    ditto -c -k --keepParent "$candidate" "$temp/submit.zip"
    submit_to_apple "$temp/submit.zip"
    xcrun stapler staple "$candidate"
    ditto -c -k --keepParent "$candidate" "$temp/$signed"
    verify_release "$temp/$signed"
    mv "$temp/$signed" "$dir/$signed"
    (cd "$dir" && shasum -a 256 "$signed" "$archive" > "$signed.sha256")
    ;;
build)
    df -h . "${TMPDIR:-/tmp}"
    memory_pressure -Q
    if pgrep -f '^/Applications/Unity/.*/MacOS/Unity -batchmode' >/dev/null; then
        echo 'Another Unity batch job is active. Wait for it to finish.' >&2
        exit 1
    fi
    test "$(awk '/path: / {print $2; exit}' ProjectSettings/EditorBuildSettings.asset)" = Assets/Scenes/MainMenu.unity
    temp=$(mktemp -d "${TMPDIR:-/tmp}/rob-repeat-mac.XXXXXXXX")
    trap 'cleanup' EXIT
    cp -cR Assets Packages ProjectSettings "$temp/"
    mkdir "$temp/Library"
    for cache in ArtifactDB SourceAssetDB DataStore Artifacts ShaderCache ShaderCache.db PackageCache PackageManager; do
        if test -e "Library/$cache"; then cp -cR "Library/$cache" "$temp/Library/"; fi
    done
    mkdir -p "$temp/Assets/Editor"
    cp runbooks/MacAlpha.cs "$temp/Assets/Editor/"
    echo "Building Universal Mac $version. See Logs/MacAlpha.log"
    "$2" -batchmode -quit -projectPath "$temp" -buildTarget osxuniversal \
        -executeMethod RobAndRepeat.MacAlpha.Build -logFile "$PWD/Logs/MacAlpha.log"
    built="$temp/Rob and Repeat.app"
    install_icon "$built"
    codesign --force --deep --sign - "$built"
    check_app "$built"
    if test -e "$app"; then mv "$app" "$temp/previous.app"; fi
    mv "$built" "$app"
    echo "$app"
    ;;
package)
    check_app "$app"
    temp=$(mktemp -d "$dir/.package.XXXXXXXX")
    trap 'cleanup' EXIT
    ditto -c -k --norsrc --noextattr --keepParent "$app" "$temp/$archive"
    ditto -xk "$temp/$archive" "$temp/check"
    check_app "$temp/check/Rob and Repeat.app"
    mv "$temp/$archive" "$dir/$archive"
    (cd "$dir" && shasum -a 256 "$archive" > "$archive.sha256")
    echo "$dir/$archive"
    ;;
publish)
    test -x "$2" || { echo 'Install Butler as described in runbooks/mac-alpha.md' >&2; exit 1; }
    (cd "$dir" && shasum -a 256 -c "$signed.sha256")
    temp=$(mktemp -d "$dir/.package.XXXXXXXX")
    trap 'cleanup' EXIT
    verify_release "$dir/$signed"
    "$2" push "$dir/$signed" "$target" --userversion "$version" --if-changed
    "$2" status ethanherrera/rob-and-repeat
    ;;
*) exit 2;;
esac
