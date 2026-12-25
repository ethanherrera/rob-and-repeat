# Private Mac alpha

Keep releases local by default. `make release` sends a signed ZIP to Apple
for notarization and saves the verified result locally. It never contacts
itch.io. For a local build without Apple notarization, use `make package-mac`.
Keep account credentials out of the repository, builds, logs and chat.

## Drag-to-Applications DMG

Run from the project root on macOS with the prerequisites below. Use these
targets whenever preparing a disk image. They never invoke Butler or create ZIPs.

- `make dmg-mac` builds a new universal app and packages a local test image.
- `make dmg-existing` packages the existing app for the current version without
  starting Unity. It may predate current source changes.
- `make release-dmg` builds a new app, signs a copy and its disk image, submits
  the DMG to Apple, staples the ticket and verifies the result locally.
- `make notarize-dmg` uses the existing app for the same Apple flow. Verify
  the build and developer account first. Use this for retries.

Find the verified DMG and its SHA-256 in `~/Downloads/`. The app stays in
`Builds/MacAlpha/<version>/`. Local images use `-mac-local.dmg` and release
images use `-mac.dmg`. If a name is taken, the script adds a number before
`.dmg` and prints the new path. The script mounts the image
read-only, checks the app and Applications link and ejects it. On a test Mac,
open the release DMG, drag the app to Applications, eject and launch the copy.
Check the terminal output, `Logs/MacAlpha.log` for fresh builds and
`Logs/MacNotary-*.json` for Apple submissions. On failure correct the reported
issue and retry or restore the previous verified image and checksum.
The separate `publish-alpha` command still publishes the ZIP only.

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

The build runs in an isolated project with a copy of the current working
tree, including uncommitted assets. Use `make build-mac` for just the app.
The first scene must be MainMenu. The build installs the starter duffle from
`ArtSource/AppIcon.icns` as `PlayerIcon.icns` before signing. Package checks
compare the embedded icon with that source after extraction. A change to the
icon requires a fresh signature and notarization. The packaging step checks the app before
and after ZIP extraction for version, Intel and Apple Silicon executables,
signature integrity and stray career files. Find the app, ZIP and SHA-256
under `Builds/MacAlpha/<version>/`. Launch the extracted copy on a test Mac.
Check New Game on a clean profile, save at the typewriter, and confirm
Load Game appears after restart. Never clear an existing player's saves.
An ad hoc signature does not provide Developer ID notarization.

## Local verification

`make release` checks credentials, builds, packages, signs the native code
and app with hardened runtime, waits for Apple, staples the ticket and
verifies the extracted ZIP with Gatekeeper. The Mono player uses the JIT
entitlement. Use the verified `*-mac-notarized.zip` for testing. The original
ad hoc package stays separate. To notarize an existing local package, use
`make notarize-mac`. After an interruption check `xcrun notarytool history
-p RobAndRepeat` or the submission record in `Logs/MacNotary-*.json`.
Check status with `xcrun notarytool info ID -p RobAndRepeat` or fetch
rejection details with `xcrun notarytool log ID -p RobAndRepeat`.
Correct signing errors before retrying.

## Optional publishing

Only after explicit approval for that upload, check **Restricted** on
[Rob & Repeat](https://ethanherrera.itch.io/rob-and-repeat). Install the
[official Butler client](https://itch.io/docs/butler/installing) on PATH
or at `~/.local/share/rob-and-repeat/butler/butler`. Run `make itch-login`
once, then `make publish-alpha` to upload the existing verified ZIP to
mac-alpha. Verify the new download before hiding any previous manual upload.
Confirm the page remains Restricted and test a fresh download.

For a requested DMG upload, use the creator dashboard instead of the ZIP
command. Sign in as the project owner, verify Restricted visibility and open
Edit game → Upload files. Select the verified installer from `make release-dmg`
in Downloads. Mark it as a macOS executable, label it with the version and
short Git commit, save and view the project. Leave older downloads intact
until the new one is verified. Download the DMG from the restricted page
and compare its SHA-256 with the local release. If verification fails, hide
the new download and retain the previous working one. Do this only for an
explicitly requested release.

Track the version and upload in the creator dashboard. Build and test logs
are in Logs/MacAlpha.log, Logs/EditMode.log and Logs/PlayMode.log alongside
the test XML. Keep the previous known-good ZIP and checksum.

If checks fail, stop before uploading. Resolve the error and repackage.
If a bad version goes live, hide its download and restore the last tested
ZIP via the same dashboard or push that ZIP to the same Butler channel
with its original version. Verify again before inviting testers.
