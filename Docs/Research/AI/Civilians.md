# Civilian behavior

**2026-12-21 · Rob & Repeat**

A shopper should have something to do before the robbery, react to what they
can perceive, and have a reason to stay or leave once the danger passes.
GTA is a reference for the desired feel. We have no access to Rockstar's
internal behavior rules. The sources below informed independent decisions.

## Sources and tradeoffs

- David Graham's [Breathing Life into Your Background Characters, sections 36.3–5](https://www.gameaipro.com/GameAIPro/GameAIPro_Chapter36_Breathing_Life_into_Your_Background_Characters.pdf)
  describes reusable schedules. We use the existing aisle and service routes,
  plus short, interruptible activities. A daily calendar has little value during
  a short robbery.
- Ubisoft Toronto's [Watch Dogs Legion group behavior presentation](https://toronto.ubisoft.com/ubisoft-toronto-programmers-2021-game-developers-conference/)
  describes per-character action tracks and reactions. We separate individual
  actions from a shared incident. A call, threat, register order and escape
  cannot all own the same character at once.
- [ACUMEN, Activity-Centric Crowd Authoring](https://people.cs.rutgers.edu/~kb572/pubs/acumen_casa_2016.pdf)
  motivates choosing destinations by purpose. Our small cast can share a single
  routing grid and use local spacing near the exit. A full crowd solver would
  need a larger crowd or evidence of recurring jams.
- [The Royal Corgi, CHI 2015](https://collaborative-ai.org/publications/vidal15_chi/)
  explores responsive gaze in games. Here, short looks are driven by proximity,
  visibility and the actor's own task. No eye tracking or new dialogue.

## Incident ownership

[WitnessCall](../../../Assets/Robbery/WitnessCall.cs) distinguishes a covered
report from a more serious pending one. The former expires when the pursuit
ends. [Civilian life](../../../Assets/Robbery/Store.CivilianLife.cs) keeps its
own timing for looking around and recovering. An old reaction cannot keep
spreading panic through the room. [Flight](../../../Assets/Robbery/Store.Rescue.cs)
shares the route used by people freed from zip ties.

Timing and roles are game-specific hypotheses. Watch whether players can tell
the difference between a customer trying to stay safe and a person complying
with a threat. In particular, check for blocked doorways, coordinated-looking
crowds, gaze through shelving, and repeat calls with no fresh crime.

## Measured in Unity 6000.7.1f1 on macOS

The earlier implementation left both the call and animation panic flags set
for the remainder of the visit. The dispatcher alone retired the pursuit.
[Play Mode scenarios](../../../Assets/Robbery/Tests/PlayMode/CivilianLifeTests.cs)
now simulate an incident and a later gunshot using the live routes, colliders,
animators and call timers. In the first scenario the player is clear of the
doorway. The test advances the sight-break clock to just before expiry, then
runs the normal encounter update. Seed 176 produced these outcomes.

| Shop | Customers who left | Staff who settled | New incident reported |
|---|---:|---:|---|
| Corner | 2 | 1 | Yes |
| Market | 3 | 1 | Yes |
| Royale | 3 | 2 | Yes |

Uninjured staff who did not witness a killing wait 3.5–6.5 seconds before
resuming work. Customers, injured staff and staff who witnessed a killing
start leaving after 0.65–2.75 seconds. Standing up, active orders, compliance
and suspicion can extend these waits. These are local defaults. Keep them
independent of the three-second cop escape timer.

Run `make test-edit` and `make test-play` sequentially. Repeat a job manually
with a blocked door and a second threat. The table describes a scripted case,
not an estimate of how often players escape. No save migration or new audio
is needed. The existing phone, footsteps and nonverbal reactions remain.

## Five civilian personalities · 2026-12-21

The original response skipped the whole decision while a witness had an
outstanding report. In the matched uncommanded encounters every civilian
reached for a phone, and nobody moved half a meter in the first five seconds.

[Ubisoft's Watch Dogs 2 crowd session](https://www.gdcvault.com/play/1024426/Helping-It-All-Emerge-Managing)
motivates individual variation. [Richard Evans on The Sims 3, traits and adverbs](https://media.gdcvault.com/gdc10/slides/Evans_Richard_ModelingIndividualPersonalitiesInTheSims3.pdf)
motivates variations in how a task is expressed. [IO Interactive's Hitman crowd talk, behavior selection](https://media.gdcvault.com/gdceurope2012/Presentations/Programming/Kasper_Fauerby_Programming_CrowdsInHitman.pdf)
informs priority overrides. [Durupınar et al. on personality and crowd simulation](https://www.cs.bilkent.edu.tr/~gudukbay/publications/papers/journal_articles/durupinar_ieee_cga.pdf)
informs separation of changing emotion from stable preferences. These are
design references. The five presets, thresholds and timings are local choices.
We imported no external implementation or assets.

[CivilianMind](../../../Assets/Robbery/CivilianMind.cs) samples one preset per
visit using existing independent rolls. The intended mix is 30% Coward, 25%
Runner, 20% Snitch, 15% Freezer and 10% Composed. Role owns service duties.
The mind scores hiding, leaving and reporting, with short commitments and
bounded shock. Orders and restraints override decisions. An observed gaze
expires quickly and a sound supplies a location, never continuous tracking.
A civilian with a pending assault or killing prioritizes the report over
early evacuation. Existing reach and dial durations apply once a call starts.
The last caller still owns the shared loop. No new HUD, voice lines, weapons
or career save fields. State belongs to one loaded encounter.

[Refuge selection](../../../Assets/Robbery/Store.CivilianMovement.cs) favors
short clear moves to unoccupied positions and tests low sightlines against
solid cover. Staff stay within their service routes until recovery. Customers
use the shared navigation grid to leave. A threatened runner can be stopped,
and a failed dash falls back to shelter. A local retreat avoids a long route
around an obstacle, at the cost of sometimes staying put in tight spots.
Body cues layer onto the current animated rig, including protective hands,
head checks, crouched looks and a startle response. The backpedal reuses the
walk cycle. Check foot sliding and hand placement when reviewing in person.

### Play Mode measurements

![Before and after, plus Runner behavior](CivilianTrials/behavior.png)

[Reproduction](../../../runbooks/civilian-replays.md) ·
[Baseline rows](CivilianTrials/baseline.csv) ·
[Full trials](CivilianTrials/trials.csv) · [Summary](CivilianTrials/summary.csv)

The baseline and matched set use seeds 231–234, three shops and three
conditions, 36 scenes per version. The left chart excludes direct orders
and compares 96 actor observations per version. Movement means crossing
0.5 m from the initial position within five seconds. Dial and shelter count
any occurrence in 14 seconds. These overlap. The full run used seeds 231–262,
288 scene loads and 1,152 actor observations including repeats. Each scenario
reuses the same seed in a shop, so these are paired trials, not independent
human playthroughs. A simulated gunshot starts each run. The player stands
outside, guards the doorway, or orders everyone down at 1.5 and 7.5 seconds.
The harness steps animators, perception, navigation, calls and drawer logic at
50 ms. It does not replay human aiming or measure frame time.

| Condition | Moved by 5 s | Began call | Exited by 14 s | Reports by 14 s | Median first report |
|---|---:|---:|---:|---:|---:|
| Clear | 79.9% | 68.2% | 65 | 94/96 | 10.03 s |
| Guarded | 58.3% | 78.4% | 0 | 87/96 | 10.62 s |
| Repeated orders | 71.1% | 0% | 0 | 0/96 | — |

If no report arrived by 14 seconds without orders, the test continued to
22 seconds to distinguish late calls from deadlocks. Every such run reported
by 15.15 seconds. All 320 non-register witnesses were surrendered at the
orders checkpoint. Both convenience stores' cashiers opened their drawers
in all 64 ordered runs. The first two cases show a sharp split for the same
65 Runner shoppers. Test moving players and partial obstructions before
tuning the exit threshold. This benchmark does not establish human-like
behavior, performance on a crowded map, or perceived audio quality.

### Phase verification

The isolated baseline passed 31 Play Mode tests. The profile pass passed 32,
and perception passed 33. Movement initially exposed a missing navigation
map before dispatch and a lost escalation. Both were corrected and all 33
passed. The pose pass passed 33 with isolated capture hooks. Role integration
passed 35 after extending observation for a late Royale report. A fresh
isolated project passed all 35 with the full seed set and 244 Edit Mode tests
passed afterward. The Editor had stopped at startup on the first large-run
attempt, before any tests ran. Two existing static lifecycle warnings remain
in Robbery.Awareness and Robbery.Menus.

### Files for review

- Decisions and movement — `Assets/Robbery/CivilianMind.cs`,
  `Store.CivilianLife.cs`, `Store.CivilianMovement.cs`, `Store.Witnesses.cs`,
  `Store.Rescue.cs`, `Store.Police.cs`, `Store.Lethal.cs`, `WitnessCall.cs`
  and `Cashier/CashierReactions.cs` under the same directory.
- Tests — `Assets/Robbery/Tests/PlayMode/CivilianBenchmark.cs` and
  `CivilianMindTests.cs`. New C# assets include their Unity metadata.
- Evidence — this note, the four linked files under `CivilianTrials`,
  `runbooks/README.md`, `runbooks/civilian-replays.md` and
  `runbooks/civilian-report.py`. Local pose captures are under
  `Builds/Reviews/CivilianPersonas`.

## Unfolding incidents and dispatch

A visit gives each civilian one stable primary persona, a secondary disposition
and individual tendencies to flee, report and resist. The primary weights are
30% Coward, 25% Runner, 20% Snitch, 15% Freezer and 10% Composed. A role
limits which actions are possible. The choice changes with sight, proximity,
gunfire, bystanders, recent orders and a safe route out. No civilian fights.

The crowd settings in ActorProfiles reserve at most one difficult slot per
shop, filled with a 63% chance. Defiant, deceptive and opportunistic behavior
share that budget. A shopper can separately be cast as a protector instead.
Only one person dials at a time. Ordinary escape attempts start at least
1.65 seconds apart. These settings and resistance scale are tuning points
for future difficulty levels. They apply to this visit and require no save change.

A frightened shopper crossing the shop threshold disappears and reports
Heat 1 if Heat is zero. A peaceful evacuation after an incident is exempt.
An existing dispatch keeps its severity and its original ten-second clock.
The last three seconds include the visible approach. A fresh dispatch
after Heat clears gets the full ten seconds again.

A distant order may need repeating once. Keeping someone in sight with a
gun can hold them down. Turning away gives them an opening to stand up,
help a nearby restrained peer or take loose valuables from the floor.
Stopping a thief returns the original item. A difficult cashier can pause
after placing half the money. Watching them again or renewing the order
can resume the transfer. A deceptive cashier can press the silent alarm
if ignored. Abandoned register money remains available for manual looting.

![Incident replay comparison](IncidentTrials/behavior.png)

[Replay data](IncidentTrials/trials.csv) · [Summary](IncidentTrials/summary.csv)
· [Prior run](CivilianTrials/trials.csv)

The same 96 casts produced 60 difficult civilians in total, with zero shops
over budget. With an open door 161 people exited by 14 seconds, including
64 of 65 Runner shoppers. Guarding the door prevented every exit. Median
time to first Heat fell from 10.03 to 7.25 seconds with an open door and
stayed at 10.62 seconds when guarded. These times precede the dispatch delay.
Repeated orders prevented dialing in every run, but four shops still raised
Heat. The harness gives orders from offsite and does not maintain aim.
These are synthetic outcomes, not an estimate of human win rates.

### Incident change inventory

- Tuning and decisions in `Assets/Resources/ActorProfiles.asset` and
  `Assets/Robbery/{ActorProfiles,CivilianMind,Store.Crowd,Store.Cooperation}.cs`.
  The two new Store partials have corresponding Unity .meta files.
- Runtime under `Assets/Robbery` in `Store.Witnesses.cs`, `Store.CivilianLife.cs`,
  `Store.CivilianMovement.cs`, `Store.Rescue.cs`, `Store.Combat.cs`,
  `Store.Cashier.cs`, `Cashier/CashierReactions.cs`, `WitnessCall.cs`,
  `PursuitMap.cs` and `PoliceDispatch.cs`.
- Tests under `Assets/Robbery/Tests` in `PoliceDispatchTests.cs` and
  `PlayMode/{AudioPlaybackTests,BuildingAlarmTests,CivilianBenchmark,CivilianLifeTests,CopReactionTests,JobRegressionTests}.cs`.
- Evidence in this document, `IncidentTrials/{behavior.png,summary.csv,trials.csv}`,
  `runbooks/civilian-replays.md` and `runbooks/civilian-report.py`.

## Body discovery and incident zones

[How to Catch a Ninja, section 32.3](https://www.gameaipro.com/GameAIPro/GameAIPro_Chapter32_How_to_Catch_a_Ninja_NPC_Awareness_in_a_2D_Stealth_Platformer.pdf#page=3)
informs the use of separate perception and reaction checks. The existing cone,
occlusion test and suspicion meter let a civilian approach a last seen position
without tracking someone behind a wall. Seeing the act itself skips inspection.
A guard or cop can report a visible victim without identifying the player.

The 40 metre horizontal radius is local tuning. Snapshot existing victims at
the first report, including victims across district site boundaries. A group
can escalate for higher severity until Heat clears. Each victim keeps the
same group after moving. A fixed area cooldown would exempt new victims.
A per-body cooldown would repeatedly restart Heat in the same room.
Revisit the radius if separate robberies frequently overlap. Previously
reported bodies can still startle a new observer. Reuse the gasp, footsteps,
awareness and dial effects. No search containers or waking unconscious NPCs.

## Access during staff routines

ROB-10 applies the routine constraints discussed above to required credentials. A route that starts on the sales floor can trap the only key behind its own door. Checking the spawn alone misses later patrols, conversations and panic. Keep the employee on the accessible sales floor while their actual inventory contains any location credential. Filter destinations and movement, including evacuation. Removing one of two credentials keeps the restriction. Removing the last lets normal routines resume.

This is a local level rule. It trades some patrol variety for reachable credentials without a free duplicate or an unlocked door. Exercise both randomized assignments, an extended patrol and transfers. A future layout with multiple public rooms will need its own designated accessible room bounds.
