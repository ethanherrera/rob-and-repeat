# ROB-17 gameplay captures

Store customers keep their seeded cash and stop receiving lockpicks. Both Royale staff draws still run independently, so a single employee can carry both credentials.

These unedited Game View PNGs, recording harness and tab-separated traces are separate from the game change. Compare [the original source](https://github.com/ethanherrera/rob-and-repeat/blob/f6ec7a95b4817fbdecc435b3ee2fcf474b3f0739/Assets/Robbery/Store.Pockets.cs) with [the tested source](https://github.com/ethanherrera/rob-and-repeat/blob/224fd4bef40ec309169517af62958968c36b2179/Assets/Robbery/Store.Pockets.cs).

## Check the recordings

Run `python3 compare.py` in this evidence directory. It checks the original PNG dimensions, recorded camera, frame, witness, cells and items. It compares the two traces for all seeds 0–127 across three standalone and three district rosters. All 3,072 witness rows match after removing 542 lockpicks. Across 256 Royale visits, 136 put both credentials on the same employee and 120 split them.

Each `screens.tsv` names the PNG and includes the seed, zero-based witness index, actual camera and held items. Each `pockets.tsv` records the full store roster at stocking time and the next value from the same random generator. The traces exclude subsequent resistance equipment. No save data is included.

## Run the same Play Mode test

Use a clean checkout at `224fd4bef40ec309169517af62958968c36b2179` with LFS assets, the base commit available, Unity 6000.7.1f1, a graphical desktop, a 1920 × 1080 Game View preset, Python 3.11 and sufficient space for an isolated import. Run `make setup` and `make verify` with the Editor closed. Set `UNITY_EDITOR_BIN` to the pinned executable and `PROOF` to a separate copy of this evidence directory. In the game root, run the following in one shell. Use a new temp folder on each pass through both stages.

```sh
set -eu
test -x "$UNITY_EDITOR_BIN"
test "$(git rev-parse HEAD)" = 224fd4bef40ec309169517af62958968c36b2179
git diff --exit-code HEAD -- Assets Packages ProjectSettings
work=$(mktemp -d)
runner="$work/Runner"
mkdir "$runner" "$work/saves" "$work/before" "$work/after"
cp -R Assets Packages ProjectSettings "$runner/"
sed 's/^  productName:.*/  productName: RobAndRepeatRegression/' ProjectSettings/ProjectSettings.asset > "$runner/ProjectSettings/ProjectSettings.asset"
grep -qx '  productName: RobAndRepeatRegression' "$runner/ProjectSettings/ProjectSettings.asset"
cp "$PROOF/Rob17Capture.cs" "$runner/Assets/Robbery/Tests/PlayMode/"
cp "$PROOF/compare.py" "$work/"
export RR17_FIXTURE="$work/saves"
for stage in before after
do
  export RR17_STAGE="$stage" RR17_OUT="$work/$stage"
  revision=224fd4bef40ec309169517af62958968c36b2179
  if test "$stage" = before
  then
    revision=f6ec7a95b4817fbdecc435b3ee2fcf474b3f0739
  fi
  git show "${revision}:Assets/Robbery/Store.Pockets.cs" > "$runner/Assets/Robbery/Store.Pockets.cs"
  "$UNITY_EDITOR_BIN" -projectPath "$runner" -runTests -testPlatform PlayMode \
    -testFilter RobAndRepeat.Tests.Rob17Capture.PocketScreens \
    -testResults "$RR17_OUT/PlayMode.xml" -logFile "$RR17_OUT/PlayMode.log"
  grep '<test-run ' "$RR17_OUT/PlayMode.xml" | grep 'result="Passed"' | grep 'skipped="0"'
done
python3 "$work/compare.py"
printf 'Results in %s\n' "$work"
```

The only game source that differs is `Store.Pockets.cs`. The harness loads Prototype with a fresh career and uses the real witnesses. It reseeds the store immediately before `StockPockets`, after the actor rolls. For San Rosario it visits the matching shop through the game’s test teleport. It positions the witness and player, checks targeting and drives the normal input handler with a simulated keyboard and mouse. It presses F behind the witness, captures the rendered frame three frames later, closes with Escape and reopens with F to check that the same grid and items survived cancellation. The camera matches across pairs. Parts of the blurred background differ between runs.

The first stage also writes a synthetic career in the new disposable folder. The second loads it without writing, saves and reloads it, comparing inventory, equipment, progress, health and nine owned picks. Keep generated saves and logs private. The hardware keyboard, controller and installed player were outside the recording pass.
