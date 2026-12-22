# Civilian replays

Run after changing civilian decisions, calls, room navigation or reactions. Use
a licensed pinned Unity Editor, macOS, Python 3 and matplotlib. Check free space
and memory per AGENTS.md. Run sequentially from the project root, with no
other agent using the batch runner. No credentials or player saves are needed.

```sh
RR_CIVILIAN_SEEDS=32 make test-play
python3 runbooks/civilian-report.py Logs/PlayMode.log Builds/Reviews/CivilianReplay Docs/Research/AI/CivilianTrials/trials.csv
make test-edit
```

Require green XML results in Logs for both suites. Check the exported CSV and
chart against Docs/Research/AI/IncidentTrials. Expect 288 shop loads and 1,152
actor rows. Compare the same 32 seeds with the previous persona run,
check whether guards discourage exits, and inspect any nonzero dialing under
orders. Heat can also come from an escape or a silent alarm. The report rejects missing or duplicate rows. Use all 32 seeds with the supplied CSV. Omit the last argument for the older four-seed baseline. The default test run samples one seed for speed.

If a run fails, keep the XML and log locally, resolve the first error and rerun
into a new review directory. Revert only the specific experimental changes if
behavior regresses. The runner removes its disposable project on exit. Do not
publish raw Unity logs. Preserve the original baseline when recording new data.
