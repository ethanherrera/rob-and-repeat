# Unity regression checks

Run after each group of gameplay changes and before merging. These checks exercise the current working tree, including uncommitted work. No network service credentials or live career are needed. Use a licensed Unity Editor matching ProjectSettings/ProjectVersion.txt, Git LFS assets, a desktop session, make and a POSIX shell. On macOS run `make setup` first.

From the repository root, run `make test-edit` for rule and asset checks or `make test-play` for the scene regression. Run `make test` to run both in order. For a nonstandard editor path pass `UNITY_EDITOR_BIN="/absolute/path/to/Unity"` to make.

Each suite uses a fresh temporary project, a separate product name and an isolated import with a copy-on-write Library cache on macOS when available. The original project may stay open. Allow at least 1 GiB free for a cached run and 3 GiB for a cold import. Avoid overlapping test commands. Play Mode simulates input after the focus and camera readiness gates, invokes a new career and triggers a report directly. It simulates a casualty through health and collider state. Check the actual ragdoll and witness call separately when changing those systems.

A successful run prints a passing test-run with no skipped tests. Inspect Logs/EditMode.xml, Logs/PlayMode.xml and the corresponding .log files. The next invocation replaces that suite's logs. The script removes its temporary copy on exit. If interrupted, close only the isolated test process before removing its abandoned rob-repeat-tests directory. Fix the first compilation or test failure and rerun that suite. No player data rollback is required.
