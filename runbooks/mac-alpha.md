# Private Mac alpha

Produce a signed, notarized universal drag-to-Applications DMG for every Mac
release. Release commands keep the installer local. Upload to the restricted
itch.io project only on explicit request. Keep credentials out of source,
builds, logs and chat.

## One-time setup

Use the developer Gmail account on team `2GZDYB5XCG`. Verify the email in
[Apple Developer](https://developer.apple.com/account/) before issuing a
certificate. Xcode may display Admin even for the Account Holder. If Xcode
rejects the request, use the [certificate portal](https://developer.apple.com/account/resources/certificates/list)
with a Keychain-generated CSR. Verify the team and public key before import.
Keep the private key in Keychain and out of the repository.
Use Manage Certificates to create a Developer ID Application identity only
if a usable one is missing. Check with `security find-identity -v -p codesigning`.
If multiple identities match, set MAC_SIGN_IDENTITY to the desired fingerprint.
Run `make mac-notary-login` in an interactive terminal and use Apple's secure
prompt with that team's ID and an app-specific password. Never pass passwords
on the command line. Use the Rob and Repeat release environment in 1Password
for durable credential storage and Keychain for local use. Protect signing
key backups with a separate password. Confirm both stores before releasing.

Run `make mac-signing-check` to verify the identity and Keychain profile.

## Preparation

Use macOS with the pinned Unity Editor, Mac Mono support, a valid license
and the command line developer tools for lipo and codesign. Check disk and
memory, coordinate with other chats and run one Unity job at a time.
The app version comes from Unity's bundleVersion. Set it before building.

```sh
make setup
df -h . "${TMPDIR:-/tmp}"
memory_pressure -Q
make test
make release
```

The isolated build copies the current workspace including uncommitted assets.
Confirm the expected commit and working tree first. The release installs
ArtSource/AppIcon.icns and verifies the app version, signature, architectures,
icon and absence of player data. The script signs native code and the app with
Developer ID and hardened runtime, signs the DMG and submits it to Apple.
It staples and validates the ticket, mounts the image read-only and checks
the app, Gatekeeper acceptance and Applications link.

- `make release`, `make package-mac` and `make release-dmg` are equivalent.
- `make notarize-mac` and `make notarize-dmg` sign an existing app. Use only
  after confirming the current app is the intended build.
- `make build-mac` builds the development app alone. For local tests only,
  `make dmg-mac` packages a fresh local build and `make dmg-existing` packages
  an existing one. These images end in -mac-local.dmg.

The release file is Rob-and-Repeat-<version>-mac.dmg. Keep the verified image
and checksum in Builds/MacAlpha/<version>/ and copy only the installer to
~/Downloads, adding a number there if the name is taken. Review Logs/MacAlpha.log,
Logs/EditMode.xml, Logs/PlayMode.xml and Logs/MacNotary-*.json. For interrupted
submissions run `xcrun notarytool history -p RobAndRepeat` and inspect errors
with `xcrun notarytool log ID -p RobAndRepeat`. Resolve failures before uploading.
Test the mounted app on an isolated profile and confirm a typewriter save loads
after restart. Never clear live player data.

## Restricted itch.io distribution

Install [Butler](https://itch.io/docs/butler/installing) on PATH or at
`~/.local/share/rob-and-repeat/butler/butler`. Run `make itch-login` once
and approve the official CLI in the owner account. Keep its sign-in private.
Confirm Restricted visibility on the [project](https://ethanherrera.itch.io/rob-and-repeat)
and check the intended version and build before publishing.

After explicit approval run `make publish-alpha`. It verifies the release
checksum, Developer ID signature, team, stapled ticket and Gatekeeper status.
It passes the [single DMG file](https://itch.io/docs/butler/single-files.html)
directly to Butler on `ethanherrera/rob-and-repeat:mac-alpha` and prints the
channel status. It never rebuilds. Wait for processing before verifying.

```sh
BUTLER=$(command -v butler || echo "$HOME/.local/share/rob-and-repeat/butler/butler")
version=$(awk '/^  bundleVersion: / {print $2; exit}' ProjectSettings/ProjectSettings.asset)
image="Rob-and-Repeat-$version-mac.dmg"
verify=$(mktemp -d)
"$BUTLER" fetch ethanherrera/rob-and-repeat:mac-alpha "$verify"
cmp "$verify/$image" "Builds/MacAlpha/$version/$image"
```

Confirm the DMG is visible on the restricted page before hiding an older
manual upload. Keep the previous verified DMG for rollback. On failure,
check channel status before retrying, hide a defective upload and restore
the previous working download in the dashboard. Record the build ID and
checks in the release handoff. Never publish on a routine local rebuild.
