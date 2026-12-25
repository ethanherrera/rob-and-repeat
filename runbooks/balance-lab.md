# Local balance review

Use this after loot, prices, location difficulty or mission changes, and before
a playtest build. Run from the project root with Python 3.10+, local Unity
sources and Git LFS assets present. No Unity Editor, signing or secrets needed.

1. Run `make lab-test`. All tests should pass. Tests use temporary SQLite files.
2. New and changed FBX files render automatically. For another Blender
   location use `BLENDER=/path/to/blender make lab`. A manual `make lab-models` refreshes
   ignored thumbnails under `BalanceLab/.local/models`.
3. Run `make lab` and open [the dashboard](http://127.0.0.1:8742/).
   To avoid a busy port use `make lab LAB_PORT=8743` and open that port instead.
4. Check Overview, compare a changed scenario, search Inventory, preview an
   asset and review the saved experiment. Watch the sync indicator after game edits. Refresh data retries failed jobs.
   See BalanceLab/.local/models.log and studies.log for worker output.
   Restart the process for Python changes.
5. On Playtests, verify a typewriter save refreshes its slot. For isolated
   checks use `RR_LAB_SAVES="$(mktemp -d)" make lab` and synthetic careers.
   Drop the same test JSON twice and check one summary. Use Forget import
   to remove the local copy after review. A live slot still appears separately
   if the imported summary is removed. For missing data check the directory,
   checksum, schema and whether a typewriter save was made after tracking began.
   Never repair a tester file in place. Review imported summaries after each
   playtest and remove them when the review ends.
6. For an intentional reference update run `make lab-baseline`, inspect both
   outputs and update the interpretation in BalanceLab/README.md. Re-run
   `make lab-test`. Review diffs before committing. Keep the old reference
   until the new experiment is approved.

Stop with Ctrl+C. Request diagnostics go to the terminal. The input hash,
configuration and summary are in each saved experiment. Back up
`BalanceLab/.local/lab.sqlite3` with the server stopped before moving it.
Restore that copy with the server stopped if necessary. Remove an incorrect
record through the UI. Restore a previous approved baseline from Git only
after preserving any local edits. Regenerate missing previews with Blender.
Neither the server nor the tests write to player saves.
