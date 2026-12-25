# Balance Lab

Run `make lab` at the project root, then open [the desktop dashboard](http://127.0.0.1:8742/).
The dashboard builds model thumbnails automatically when Blender is available. See the
[runbook](../runbooks/balance-lab.md) for verification and recovery.

## Automatic updates

An open, visible dashboard checks the workspace about every four seconds.
Switching back to the tab triggers another check. It watches Assets, Git HEAD,
scenario defaults, local records, the baseline and study sources. It reads the
catalog and simulation again on change. Saved runs and the checked-in reference
remain fixed. The Saved runs page compares six fresh scenarios against current
game data. Active unsaved simulations retain their settings when recalculated.
Filters and scroll position survive updates. Finish editing a form or close a
detail dialog to apply pending changes. A partial file write leaves the previous
data visible while the dashboard retries.

When loot inputs change, the server runs the repository's existing study in an
isolated local directory. Locations labels reference CSVs while recalculation is
pending. New or modified FBX files generate Blender previews in the background.
The server serializes these two tasks. Only ignored cache files change. To
retry a failed job use Refresh data. Restart for changes to Python code.

## Demo pacing

The target in [targets.json](targets.json) is 90 minutes for a focused fresh
career through every contract in MissionCareer.Chapter. Include preparation
and retries. Saved completions include all active play before the last required
award, including detours. Use manual entries only for separate timed attempts
or early stops. Avoid entering the same career manually and importing it. Early stops appear separately and never lower the
completion median. Runs with different chapter membership stay in history
and are excluded from the current chart. Saved and manual observations are independent
of the simulator’s first vault haul. The target is a design goal,
not an in-game limit.

## The first decision

Does getting a ring, trading it for cutters and escaping the reserve feel
worthwhile compared with repeatedly selling jewelry? First measure the choice
players make, their earnings, and how often they lose the kit. The current
model suggests testing jewelry capacity and actual carry rates before
changing payouts. A single percentage for every store is a particularly
strong assumption for a showroom with 66 pieces.

1. Start in Overview. Save the current experiment, then choose it as the reference.
2. In Simulator keep the seed, number of careers and raid horizon fixed. Change
   one assumption, such as bank escape probability or Royale loot value.
3. Compare the reach rate alongside the time distribution. A lower median can
   be bad news if only the fastest players still finish.
4. Play the two competing routes from comparable loadouts. Include failed runs.
   Log real single-site attempts under Playtests, including garage time and net
   cash after replacement costs. For the standalone bank comparison include the
   foregone ring price and exclude the preceding jewelry raid. Keep test batches
   consistent. The table pools all observations and shows sample counts.
5. Review the outcome with the player. Ask which item they deliberately kept,
   why they extracted, and whether they would risk another store. Choose one
   game change, review its diff and run the matching Unity tests before retesting.

## Reproducible first pass

[Baseline](baseline.json) holds the reference trajectory and milestone percentiles.
[Policy comparison](comparison.csv) runs four policies and two bank escape
variants with the same [assumptions](scenario.json). Each row represents 1,000
careers with 20 attempts each. The starting seed is 4724.

| Policy | Median session total | Median net | First successful vault, median | Reach |
|---|---:|---:|---:|---:|
| Vault progression | 232 min | $40,879 | 88 min | 85.2% |
| Store circuit | 200 min | $24,774 | 80 min | 54.9% |
| 8/12 only | 160 min | $19,434 | — | 0% |
| Royale only | 220 min | $51,072 | — | 0% |

These are forecasts for fixed policies, never a claim about actual game length.
The vault route needs a Corner escape, then a Market escape, then cycles
between Royale and the bank. These first two steps belong to the simulated
player's strategy. The game allows direct bank entry. The circuit visits
all four in order. A failed bank attempt loses the kit. Under the default
policy, changing only bank escape from 30% to 65% moves vault reach from
71.9% to 95.7%. Treat that sensitivity as a reason to measure escape first.

## What each number means

- The experiment creates 1,400 sample stocks per location and resamples them
  for attempts. Store cash follows configured $50 steps. Merchandise and
  jewelry use weighted draws from the game tables. The forced premium ring
  has its own discovery roll. Other rings stay in the general loot pool.
- The model applies a 70%–130% fence roll to goods, then a carry fraction and
  optional location payout multiplier to cash and goods. The guaranteed ring
  either funds the next kit or sells separately. Per-attempt expenses apply on
  failure. Negative balances quantify uncovered costs. No bankruptcy lockout.
- Bank fixtures mirror MissionBend.Bank.cs. Six drawers and seven other
  non-reserve stacks are available. Ten reserve stacks and four gold bars
  require a kit and a successful opening. All bars share a $1,000–1,500 roll.
  Standalone bank returns deduct a $125 ring at current base value. Career
  earnings already account for giving up that sale during the preceding raid.
- A raid costs its configured minutes plus garage time. First attempt is timed
  at the end of the bank visit before garage time. Reached milestones use
  conditional P10, P50 and P90. Non-completers still count in reach.
- The dashboard also reads the [separate loot studies](../Docs/Research/Gameplay/Economy/README.md).
  Those saved CSVs have their own seeds and assumptions. They do not change
  with the simulator controls.
- Real movement, shooting, AI, early extraction, stash placement, carry grids,
  mission reward chains, other barters and multi-stop raids are outside this
  model. Net earnings are a cash flow estimate, not net worth. No completion
  time for all missions is inferred from these five milestones.

## Data ownership

Git holds model code, scenario defaults, reference JSON and comparison CSV.
The live view reads the workspace on refresh, including uncommitted inputs.
The input fingerprint covers the model, defaults, loot JSON and selected C#
rules. It flags drift but does not execute C#. Bank counts, some item mappings,
tool prices and trade parsing depend on current source conventions. Inspect
them after changing those rules. The asset browser lists files under Assets
except metadata sidecars and hidden files. Blender renders source geometry
without Unity's runtime paint or lighting. Audio previews play source clips.

Playtests reads the three local macOS typewriter slots in
`~/Library/Application Support/ethanherrera/Rob and Repeat/Saves` on refresh.
Set RR_LAB_SAVES to point at a different slot folder. Backups, staging files,
invalid envelopes and pre-tracking slots are skipped. Older careers appear
after their next typewriter save and are excluded from fresh-start pacing.

Choose or drop a tester JSON on Playtests. The loopback server checks the
checksum and retains only summary fields, save time and a hashed career key
in local SQLite. Latest save per career wins, even across slots. Forget import
removes that summary. Live slots are read directly and remain visible.
Do not commit tester files. The game sends nothing. Saved experiments and
manual observations stay local until deleted.

Active time excludes title, loading, pause, exit confirmation, typewriter,
results, unfocused frames, stalls over two seconds and inactivity after two
minutes. Inventory, shopping and planning overlap the garage or raid clock.
Mission times run from eligibility to award and can overlap. The observed
net-income comparison uses manual single-location runs because multi-site
loot totals omit supply costs. Recent robberies show secured gross value.
The map aggregates time in five-metre cells with no ordered trail.
Use Export results to share an experiment deliberately. The local database
and preview cache stay outside Git. Only game changes need career save review.

## Further calibration

Next compare an aggressive clear, a restrained robbery and a quick register
exit using the same starting kit. Track recovery after consecutive losses.
Once real sessions establish durations and success rates, consider a separate
opt-in Unity summary export and inventory-aware simulator. Keep any future
player data separate from reproducible synthetic benchmarks.
