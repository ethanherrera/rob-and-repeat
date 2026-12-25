# Rob & Repeat research library

Start with [the playable balance and charts](AI/2026-12-21/README.md), [the original combat audit](AI/Combat.md) and [the pre-change baseline](AI/Benchmarks.md).
Only descriptions labelled current or measured describe the game. Proposals need
a separate implementation decision.

| Question | Evidence and decision |
|---|---|
| How should quick sort make room for loot? | [Inventory packing](Gameplay/InventoryPacking.md) |
| Why would I return to a particular store? | [Missions, loot and barter](Gameplay/MissionProgression.md) · [Raid balance](Gameplay/RaidBalance.md) · [San Rosario simulations](Gameplay/Economy/README.md) |
| How does the bank branch work? | [Royale Bank](Bank.md) |
| When can a civilian fight back? | [Civilian resistance](AI/CivilianResistance.md) |
| How do civilians respond and recover? | [Civilian behavior](AI/Civilians.md) |
| Can this actor see or remember me? | [Perception](AI/Perception.md) |
| Why do both cops fire together? | [Squad coordination](AI/SquadCoordination.md) |
| How do cops react to incoming fire? | [Familiar cop reactions](AI/Responses.md) |
| Which positions are useful? | [Cover selection](AI/CoverSelection.md) |
| How does San Rosario dispatch officers across shops? | [District police](Gameplay/CityPolice.md) |
| How do we make escape learnable? | [Difficulty](AI/Difficulty.md) |
| Can I dodge a shot? | [Gunplay](Gameplay/Gunplay.md) |
| What makes a jump reliable? | [Movement](Gameplay/Movement.md) |
| What belongs to a player or a job? | [Inventory](Gameplay/Inventory.md) |
| Can I hear incoming fire? | [Audio](Audio/README.md) |
| Do hands, weapons and movement agree? | [Animation](Animation/README.md) |

## How to maintain a note

Record the date, decision status, player problem and current code. Cite the
original author and section. Explain what the source establishes, where our
case differs, what we adopted or deferred, and why. Include a reproducible
scenario, results, limitations and the next decision. Revisit notes when code
changes invalidate them. Keep raw logs and third-party documents out of Git.

## Reuse decisions

- Valve's [Source SDK](https://github.com/ValveSoftware/source-sdk-2013#license)
  is a noncommercial reference. Study the concept and implement independently.
- [CrashKonijn GOAP](https://github.com/crashkonijn/GOAP) is a Unity planner
  with an [Apache 2.0 license](https://github.com/crashkonijn/GOAP/blob/master/LICENSE).
  Defer it. Two cops already have routing and weapon states. Planning adds
  integration, debugging and profiling work without addressing overlapping fire.
  Before adoption check a pinned release against our Editor, dependencies,
  license and notice obligations and measure allocations in a crowded scene.
- Treat GTA pursuit, Metal Gear awareness and Tarkov inventory as experiential
  references. Observable behavior does not establish internal algorithms.
  No third-party implementation or package was imported for this pass.
