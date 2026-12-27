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

## Pull requests

Use a focused branch from current `main` and a pull request for every change.
Do not push directly to `main` or merge without Ethan's explicit approval.
Open a draft using the [PR template](.github/pull_request_template.md), even
when creating the PR from the CLI. Follow the [review steps](runbooks/pull-requests.md).

Lead with the outcome. Explain what went wrong, why it happened, what changed
and which players, maps or inputs are affected. Link the Linear issue. Give
repeatable checks, actual results, save impact and any remaining risks. Keep
the description and evidence current as the diff changes. For documentation
alone, describe how you verified the change and omit gameplay screenshots.

## Track work in Linear

Use the [Rob and Repeat project](https://linear.app/rob-and-repeat/project/rob-and-repeat-c8b24a0cb9da)
in the ROB team as the source of truth for feature planning, epics, bugs and
progress. Use the Linear plugin and verify the workspace before writing.
Never put game work in Tuno.

- Before planning or starting work, read the relevant milestone, issues and
  recent comments. Reuse existing issues. Create a missing issue with the
  agreed scope and acceptance criteria. Group related work under an epic
  milestone. Label bugs and record impact, reproduction steps, expected
  behavior and actual behavior.
- Keep ideas in Backlog and agreed next tasks in Todo. Move work to In Progress
  when it starts and In Review when ready for review. Use the team's equivalent
  states. Mark Done only when the agreed scope is complete and verified.
- Update Linear as work unfolds. Record decisions and reasons, scope changes,
  blockers and handoffs as issue comments. Link relevant commits, PRs, builds
  and evidence. Keep milestone progress current across chats.
- Before handing off, record what changed, checks and results, remaining work
  and linked follow-ups. Include the issue link in the handoff. If Linear is
  unavailable, disclose the gap, keep a temporary note and backfill it when
  access returns.

## Gameplay PR evidence

Every PR that changes gameplay must include **Before** and **After**
screenshots in the PR description for each affected behavior. Capture the
same scenario in Unity Play Mode or a running build on the base revision
and the proposed revision. Match the camera, resolution and timing as
closely as possible. Caption each pair with the action and visible result.

Include reproduction steps and test results alongside the screenshots.
For timing, input or audio changes, add a recording or test evidence that
demonstrates what the screenshots cannot show. Keep the PR in draft until
both screenshots are visible to reviewers.

## Keep shared behavior in sync

When a rule applies to multiple types, scenes or input paths, look for an
existing implementation to extend before adding another. Consolidate common
logic in one component or service. Use an interface when different types need
to expose the same capability, and use data for intentional differences.
Avoid parallel name lists and duplicated rules. When changing shared behavior,
check every consumer and add a regression test that exercises the shared rule
across representative types.

### Consistency across maps and jobs

A map request authorizes level design with existing mechanics. Do not invent
new verbs, quests, hints, permanent HUD labels, auto-selected destinations
or access steps. A request for a keycard means the normal lock checks the
card. It does not authorize presenting it to an NPC. Keep new mechanics and
UI as proposals in chat until Ethan explicitly approves those changes.
Leave discovery to the player. Do not reveal who has an item, point out
loot, mark the solution, or guide a player to an exit they did not pin.
Existing camera props stay passive. Check that each item has a purpose
in the current mode before placing it.

All six destinations are regular career jobs. The AlphaLevels folder and
Alpha class names are internal identifiers. Reuse the same travel, Heat,
police, settlement and save paths on each map.
Before editing, identify the closest working regular job and trace actual
input through the shared state change, feedback, cancellation and cleanup.
Check outcomes as well as appearance. Trace each regular rule from the job
setup to every surface that shows or acts on it. For example, each visit
has one extraction opposite its arrival. Test both directions, including
what the player cannot do at the arrival point.
Read [the gameplay checklist](Assets/AGENTS.md#consistency-across-jobs).
Reuse the working controls, HUD, inventory, item identities, NPC animation,
combat, Gore settings, audio and body interactions. Use existing catalog
items and names unless Ethan explicitly approves new ones.

- Keep the shared implementation responsible for rules. Give each map data
  and small hooks for what differs. State any intentional exception.
- Review for drift before handoff. Check other consumers, remove redundant
  paths and stale state, and cover the shared behavior in a regular job and
  the affected maps. Include failed actions, retry and visiting again.
- Name the code reused and the evidence from the playable game. Call out
  untested paths. A matching screenshot alone cannot prove behavior.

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

- Treat format 4 and every subsequent released save format as player data
  we must keep loading. The retirement of formats 1–3 was a one-time decision.
  Never make a supported slot appear empty, reset a career or discard progress
  to accommodate a change. Any exception needs Ethan's explicit approval.
- Keep saved item and mission IDs stable. Apply starter gear changes only to
  new careers. Check inventory limits, barter rules and mission changes against
  items already owned, completed objectives and rewards already claimed.
- Prefer backward-compatible defaults. When a layout or rule changes, retain
  the old reader and migrate in memory before validation as needed. If loading
  fails, protect the slot and its backup. Never write a migration on load.
- For changes that could affect existing careers, test a populated pre-change
  fixture through load, manual save and reload. Verify item UUIDs, quantities,
  stash and equipment, health and mission progress. Isolate automated tests
  and build smoke checks from live saves. Never commit personal saves as fixtures.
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

## Career statistics and Balance Lab

- For each gameplay change, review what a playtest should tell us. Check the
  shared success, failure and settlement paths for missions, stores, loot,
  gear, trades, puzzles and encounters. Extend existing counters first. Explain
  intentional gaps in the handoff. Never infer gameplay outcomes from audio,
  polling UI draws, or attempted actions that did not take effect.
- Keep career statistics in progress.statistics inside the typewriter save.
  Use Robbery.Tracking or RaidFacts.statistics during play. Keep the working
  raid isolated and settle once on every outcome. Use stable catalog keys,
  active seconds and bounded histories. Retain lifetime totals independently.
  Never record names, free text, raw inputs, exact movement trails or device IDs.
  No automatic writes, separate player logs, cloud telemetry or live-save tests.
- When changing tracked fields or definitions, update PERSISTENCE.md,
  validation, older-save defaults, BalanceLab/careers.py, charts, labels and
  synthetic tests together. Check the 90-minute target against the chapter
  catalog. Keep incomplete careers separate from finishes and simulated runs.
  Verify an isolated save round trip, Play Mode settlement and make lab-test.
  Check local refresh and duplicate imports when changing the reader.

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

Before creating or redesigning game assets or UI, make a mockup outside Unity,
show it to Ethan in chat and ask for approval. Wait for explicit approval
before producing final assets, implementing UI or integrating either into Unity.
If Ethan requests revisions, show the revised mockup for approval. Reuse an
existing approval when the design and scope are unchanged.

For a task started with `/goal` or when Ethan says "just go", "don't ask for
feedback" or otherwise directs autonomous execution, proceed without pausing
for approval. This exception applies only to that task. Still mock first
unless Ethan explicitly skips mockups. Respect any review step he requests.

Use real game assets, including the existing fonts, icons, inventory art and
gameplay captures. Model new props, characters and environments in Blender
and show renders from the editable scene. Follow ArtSource/AGENTS.md.
Do not substitute generated concept art or placeholder drawings.

Keep UI copy conversational. Skip redundant subheadings and avoid joining
phrases with dots or bullets. Let placement, spacing and the visuals carry
information when they can.
