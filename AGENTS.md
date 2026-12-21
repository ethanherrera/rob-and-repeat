# Rob and Repeat

This repository is the Unity project root. Use Rob & Repeat for player-facing
branding and RobAndRepeat for the C# namespace. The editor version is pinned in
ProjectSettings/ProjectVersion.txt. Use the Universal Render Pipeline and the
Unity Input System. Keep one project for macOS and Windows.

## Working here

- Stay within the requested milestone. Environment setup does not authorize
  gameplay, builds, publishing or cloud services.
- Work on a focused branch. Preserve unrelated changes and review generated
  diffs before staging. Keep local planning files out of commits.
- Read the guidance in Assets, Packages or ProjectSettings before changing that
  area. Keep package changes explicit and commit the resolved lockfile.
- On macOS, run `make setup` to check prerequisites. Use `make open` for the
  Editor or `make verify` for a batch import with the Editor closed. Check the
  Console and report anything that still needs interactive verification.
- Never commit license files, tokens, signing material or local environment
  settings. Keep credentials out of the Unity project and player builds.

## Career persistence

- Read PERSISTENCE.md before changing game state. Classify new state as persistent,
  session-only, job-only, settings or derived and update the ownership table.
- Persistent features need capture, restoration, validation, a migration decision
  and a round-trip test. Preserve existing item UUIDs across every ownership change.
  Only the garage typewriter commits a career. Use isolated paths for tests.
