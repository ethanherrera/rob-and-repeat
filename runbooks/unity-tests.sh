#!/bin/sh
set -eu
editor=$1
suite=$2
test -x "$editor" || { echo "Unity Editor missing at $editor. Set UNITY_EDITOR_BIN to the pinned Unity executable."; exit 1; }
case "$suite" in EditMode|PlayMode) ;; *) exit 2 ;; esac
mkdir -p Logs
free=$(df -Pk "${TMPDIR:-/tmp}" | awk 'END { print $4 }')
required=3145728
if [ "$(uname)" = Darwin ] && [ -e Library/ArtifactDB ] ; then required=1048576; fi
if [ "$free" -lt "$required" ]; then echo "Insufficient free space for isolated Unity import ($required KiB required)."; exit 1; fi
project=$(mktemp -d "${TMPDIR:-/tmp}/rob-repeat-tests.XXXXXXXX")
trap 'rm -rf "$project"' EXIT
cp -R Assets Packages ProjectSettings "$project/"
if [ "$required" = 1048576 ]; then
    # APFS copy-on-write avoids a second full shader and asset import.
    mkdir "$project/Library"
    for cache in ArtifactDB SourceAssetDB DataStore Artifacts ShaderCache ShaderCache.db PackageCache; do
        if [ -e "Library/$cache" ]; then cp -cR "Library/$cache" "$project/Library/"; fi
    done
fi
sed 's/^  productName:.*/  productName: RobAndRepeatRegression/' ProjectSettings/ProjectSettings.asset > "$project/ProjectSettings/ProjectSettings.asset"
grep -q '^  productName: RobAndRepeatRegression$' "$project/ProjectSettings/ProjectSettings.asset"
result="$PWD/Logs/$suite.xml"
log="$PWD/Logs/$suite.log"
rm -f "$result"
echo "Running $suite in an isolated copy. See $log"
"$editor" -batchmode -projectPath "$project" -runTests -testPlatform "$suite" -testResults "$result" -logFile "$log"
grep '<test-run ' "$result" | grep 'result="Passed"' | grep 'skipped="0"' | grep -E 'passed="[1-9][0-9]*"'
