# Rob and Repeat

This repository is the Unity project root. Use Rob and Repeat for the Unity
product name, files, application bundle and executable. Reserve Rob & Repeat
for freeform display text in game and on websites. Keep RobAndRepeat for the
C# namespace and existing identifiers. The editor version is pinned in
ProjectSettings/ProjectVersion.txt. Use the Universal Render Pipeline and the
Unity Input System. Keep one project for macOS and Windows.

## Working here

- Test routine changes in Unity. When Ethan requests a rebuild or asks to test
  changes in the installed Mac app, run `make build-mac` from the current
  workspace. Replace `/Applications/Rob and Repeat.app` with the verified build.
  Preserve player saves and launch the installed copy to verify the main menu.
- Keep releases local by default. Publish to itch.io only when Ethan explicitly
  requests that upload. Building or notarizing a release never implies publishing.

- Use only the dedicated developer Gmail account for Apple development. Never
  use the personal iCloud account. Verify the account and team before issuing
  credentials. See [Mac releases](runbooks/mac-alpha.md).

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

## Keep shared behavior in sync

When a rule applies to multiple types, scenes or input paths, look for an
existing implementation to extend before adding another. Consolidate common
logic in one component or service. Use an interface when different types need
to expose the same capability, and use data for intentional differences.
Avoid parallel name lists and duplicated rules. When changing shared behavior,
check every consumer and add a regression test that exercises the shared rule
across representative types.

## Developer console

For gameplay changes, consider how to reproduce and inspect the behavior in the
[developer console](Docs/DeveloperConsole.md). Register commands only in
`Assets/Robbery/Robbery.Console.cs` so execution, help and completion agree.
Mark gameplay changes as save-blocking. Keep debug hooks behind the same
Editor/debug guard. Run `python3 runbooks/console-reference.py` after editing
the registry and `python3 runbooks/console-reference.py --check` to verify it.
Exercise input and gameplay in isolated Play Mode and verify release exclusion.

## Coordinate across Codex threads

- Rename the current Codex chat whenever you start a task or the conversation
  clearly shifts topics. Use two to five words that describe the current work.

- Multiple agents may share this checkout, Git index, Unity Editor and disk.
  Check active project threads, the current branch and working tree before
  starting. Use thread status to follow work without interrupting it.
- When authorized, use Codex thread messages to check in before overlapping
  edits, branch changes or heavy Unity runs. Say which files or systems you
  own, what you need from Unity and when you are done. Update the other
  thread if scope changes. Avoid repeated messages for routine status checks.
- Wait for a handoff or confirmed completion before using a busy resource.
  Continue independent work meanwhile. Never stop another agent's Editor,
  tests or build. If messaging is unavailable, check status and wait or
  isolate the work instead of assuming silence means the resource is free.
- Re-read shared files and check the diff after a handoff. If a compile
  failure looks like a partial edit, check with the owner and retry once
  their changes settle. Preserve their edits and stage only your own work.

## Memory and disk use

- Before large imports, builds or tests, check disk space on both the project
  and temporary volumes (`df -h . "${TMPDIR:-/tmp}"`). On macOS check RAM
  pressure with `memory_pressure -Q`. Distinguish disk exhaustion from RAM
  pressure. Allow room for peak usage during compilation and for other work.
- Run heavy Unity jobs sequentially. Prefer the project's isolated test runner.
  When space is tight, reuse an idle, agent-owned isolated project with the
  pinned Editor, current sources and separate save data. Report any difference
  from a fresh run. Never retry a failed import unchanged while space is low.
- Track temporary projects, captures and processes created for the task.
  On success or failure, keep requested evidence and clean up disposable
  artifacts after verifying ownership and that no process still uses them.
  Never clear the working project's Library, shared caches, user files or
  another thread's work to reclaim space. Recheck available space afterward.
- In gameplay, avoid repeated allocations in hot paths, bound retained effects
  and caches, and release owned runtime resources when their owner goes away.
  Use the Unity Profiler to verify suspected leaks or allocation spikes.

## Career persistence

- For every feature, fix or refactor, ask what should survive saving, quitting
  and reloading. Review new, changed and removed state, including changes to
  existing items or rules that introduce no new fields.
- Read PERSISTENCE.md before changing game state. Classify affected state as
  persistent, session-only, job-only, settings or derived and update the
  ownership table when the decision changes or a new kind of state is added.
- Before finishing, report whether the save file needed changes and why.
  If it did, explain how existing saves are handled and what was verified.
- Persistent features need capture, restoration, validation, a migration decision
  and a round-trip test. Preserve existing item UUIDs across every ownership change.
  Only the garage typewriter commits a career. Use isolated paths for tests.

## Gameplay audio

When adding or changing an interaction, check the Sound design section in
Assets/AGENTS.md. Extend the shared action so every input path, scene and actor
inherits its audio. Identify intentional silence and any recording still needed.
Keep clips and Unity metadata in the repository. Keep audio out of career data
and independent of AI perception. Run the isolated audio and gameplay tests and
report listening checks separately from automated results.

## Research before substantial gameplay changes

Ethan owns game design. Keep combat familiar and readable while the player
manages a robbery. Preserve the agreed Heat, escape, inventory and job rules
unless Ethan asks to change them. Stealth is a future direction. Keep perception
separate from knowledge and engagement so enemies can be fooled.

Start combat and AI work from shipped games with developer write-ups, licensed
source or published research. Reuse established approaches that fit this game.
Explain any departure, distinguish local tuning from published findings, and
compare what the player can see and hear. More accurate or lethal enemies are
not by themselves a success criterion.

Use [the research library](Docs/Research/README.md) for new systems, major
behavior changes and balance passes. Keep routine fixes and cosmetic edits light.

1. State the player problem and inspect the closest current implementation.
2. Look for developer accounts, published source, technical papers and relevant
   libraries. Prefer original authors. Label observations and hypotheses clearly.
3. Check licensing, supported Unity versions, runtime cost, maintenance and fit
   before adopting code. Publicly readable code alone grants no reuse rights.
4. Update the matching research note with links, sections, evidence, alternatives,
   chosen approach, tradeoffs and what would change the decision. Keep proposals
   distinct from shipped behavior. Record project-specific tuning as our own.
5. Prefer existing abstractions and configurable rules. Introduce a dependency
   only when it solves a measured problem better than the current implementation.
6. Capture a repeatable baseline before changing behavior. Compare the same
   scenarios after each group of changes, exercise them in Play Mode, and record
   regressions, audio/save impact and remaining playtest questions. For cop
   combat follow [the benchmark runbook](runbooks/combat-baseline.md).
7. Use player feedback to evaluate the result. A passing test or another game's
   settings alone cannot establish that a mechanic feels good.

## Mockups and UI copy

When Ethan asks for a mock, keep it outside Unity until he approves integration.
Use real game assets, including the existing fonts, icons, inventory art and
gameplay captures. Model new props, characters and environments in Blender
and show renders from the editable scene. Follow ArtSource/AGENTS.md.
Do not substitute generated concept art or placeholder drawings.

Keep UI copy conversational. Skip redundant subheadings and avoid joining
phrases with dots or bullets. Let placement, spacing and the visuals carry
information when they can.
