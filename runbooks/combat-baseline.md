# Combat baseline

Use before and after changes to damage, shooting cadence, targeting or squad
coordination. Follow [Unity regression prerequisites](unity-tests.md) for
a licensed pinned Editor and isolated test project. No live save, network
credentials or production permissions are required.

From the project root run these sequentially.

```sh
make setup
df -h . "${TMPDIR:-/tmp}"
memory_pressure -Q
make combat-baseline
make test-play
```

Expect a passing Edit Mode suite and nine historical COMBAT rows, 500 trials each.
These preserve the earlier comparison. The current game uses the SWARM normal policy.
Check that the two-cop cases pair each range and movement flag with both slot
values. The one-cop row has no slot. Confirm no skipped tests in either suite.
Review Logs/EditMode.log and Logs/PlayMode.log and their matching XML files.
Copy results to a dated comparison before the next run replaces logs.

Use [the baseline method](../Docs/Research/AI/Benchmarks.md) for interpretation.
Keep seeds, frame rate, version and scenarios fixed. Changing the harness
requires rerunning both sides. If the live firing model changes, update the
harness and label old results as historical. Never tune by editing expected
output. A successful benchmark does not replace an interactive escape test.

If a row is missing, search the Edit Mode log for COMBAT and compiler errors.
If an import fails, confirm disk space and follow the isolation and recovery
steps in the Unity runbook. The experiment runs only in a test assembly.
Discard an invalid comparison and rerun. No career restoration is needed.


## Archive the current swarm measurements

The Edit Mode suite also runs SwarmBenchmarks. Before overwriting the log,
use Python 3 with Matplotlib (verified with 3.8.2). Choose a new unused
directory for every changed configuration. The third argument labels the
tracking time constant in ms and must match CopAim.Lag. For this revision run

```sh
python3 runbooks/combat-report.py Logs/EditMode.log Builds/Reviews/CombatRepeat 77
cmp Docs/Research/AI/2026-12-21/balanced/summary.csv Builds/Reviews/CombatRepeat/summary.csv
```

The extractor rejects incomplete batches. Expect 100 scenario rows, 50,000
trials in the gzipped CSV and three PNG charts. An unchanged repeat on the
pinned editor should match. If results differ, check the game revision,
seed order, Unity version, timing constants and route definitions. Never
overwrite a reviewed snapshot to hide a difference. For an intentional change
save the new report under a dated Docs/Research/AI directory, document any
harness changes and link it from the research index. Record the suite counts
and failures separately. Keep raw Unity logs outside version control as they
can include local identifiers. Only export the numeric trial data.
