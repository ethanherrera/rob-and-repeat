# Familiar cop reactions

The player needs time to read a threat while deciding whether to keep looting
or escape. Judge the response by whether the player can explain what caused it.
Keep shared burst permission and existing damage while Heat falls in steps.
Treat timings below as local choices.

## Evidence and scope

- [Mafia III, sections 2–3](https://www.gameaipro.com/GameAIProOnlineEdition2021/GameAIProOnlineEdition2021_Chapter16_Open-world_Enemy_AI_in_Mafia_III.pdf)
  describes separate hearing and sight, cover candidates and position scoring.
  Our small rooms already have collision and authored cover. Score reachable
  faces and existing radial probes when a threat changes. A full new navigation
  system would duplicate the current map.
- [Valve's Combine schedules](https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/server/hl2/npc_combine.cpp#L2018-L2041)
  use squad slots and hide-and-reload behavior. Keep our existing shared firing
  turn and individual magazines. Expose the cop before firing so a player can
  answer a peek. Blind shots remain outside this version.
- [Dynamic Guard Patrol in Stealth Games](https://ojs.aaai.org/index.php/AIIDE/article/view/7425)
  discusses uncertainty and search coverage. For the short escape window,
  use an observed direction and existing layout searches. Revisit occupancy
  maps if larger levels and longer searches make this too predictable.
- [Investigating the Influence of Behaviors and Dialogs on Player Enjoyment in Stealth Games](https://ojs.aaai.org/index.php/AIIDE/article/view/27512)
  motivates checking what the player perceives. Its study cannot set our
  timings or prove that a Rob & Repeat encounter feels fair.

## Implementation

[Pressure](../../../Assets/Robbery/Store.Reactions.cs) uses the clipped hitscan
segment. Multiple close misses, damage or seeing a fallen partner can interrupt
a burst. A lower release threshold prevents repeated starts and stops.
[Position choice](../../../Assets/Robbery/Store.Lethal.cs) rewards a reachable
peek and increases the value of gaining distance after two body hits. A cop
can give ground when no protected retreat exists. The player's cover component
supplies low faces. Tall geometry can still support a side step.

[Search](../../../Assets/Robbery/Store.Response.cs) separates the last sighting
from a sound clue. A clear route allows a short prediction from observed speed
for the supporting cop or a solo searcher. Hearing cannot authorize a shot.
Retire this memory with the response. No new career fields or audio assets.
Existing impact, weapon, movement and reload sounds remain in use.

## Heat and reinforcements

[Valve’s Left 4 Dead talk](https://www.valvesoftware.com/en/publications) describes
pacing encounters and placing threats outside the player's view. Here a fixed
delay after the last cop falls gives the player room to loot or hide. There is
no adaptive difficulty. The first pair responds after 10 seconds. Surviving
cops stay on patrol at zero Heat and respond locally to fresh reports.

| Heat at wipe | Seconds hidden to lose this level | Backup delay in seconds | Next wave |
| --- | ---: | ---: | ---: |
| 1 | 6 | 45 | 2 |
| 2 | 8 | 45 | 2 |
| 3 | 12 | 35 | 2 |
| 4 | 16 | 25 | 3 |
| 5 | 20 | 20 | 4 |

One cop lost raises Heat to at least 3. Two losses in an incident trigger 4,
and four trigger 5. A wipe commits the wave size and delay. Hiding can still
reduce Heat before arrival and clearing it cancels pending backup. Only the
highest active segment pulses while hiding advances. Check that a fresh
sighting stops the pulse and that losing a level moves it one segment left.

## Playtest questions

Can a player tell when a cop is pinned, distinguish a reload from a peek,
and use the opening to move without a new HUD cue? Check the checkout, both
sides of the doorway, a moving player behind shelving, and the street. Watch
for feet sliding, guns intersecting low furniture and repeated retreats.

## Regression evidence · 2026-12-21

On macOS with Unity 6000.7.1f1, `make combat-baseline` before and after
produced identical output for nine COMBAT summaries (500 trials each) and
50,000 SWARM trial rows. The harness isolates firing cadence, slot ownership,
aim and damage. It excludes live reactions and navigation. These results
only rule out drift in the firing model. See the
[benchmark runbook](../../../runbooks/combat-baseline.md).

The standard isolated runs passed 237 Edit Mode and 26 Play Mode tests.
[CopReactionTests](../../../Assets/Robbery/Tests/PlayMode/CopReactionTests.cs)
exercises clipped misses, pressure decay, the Corner checkout duck and peek,
shared shooting turns, one-time partner loss, street retreat and prediction
when the player reverses after leaving view. A diagnostic run showed the
checkout cop had regained sight by 1.8 s while the partner still held the
firing turn. Test sight acquisition separately from permission to shoot.
Further human playtesting is needed to judge feel.

## Sound and restricted rooms

A shot from behind the patrol used to produce a search clue even after an
officer was hit. The new rule uses the same visual confirmation cue for a
known gunshot source. Indoor shots alert the entire shop and every on-scene cop, regardless of distance.
For outdoor shots, a cop within 26 m shares the source with the patrol before damage resolves. Another player shot resets hiding progress for the current Heat level. The point stays fixed until new information arrives. Hearing cannot
grant a firing solution. The existing three-second player alert cooldown still
applies. Cop shots can frighten civilians without reporting the player again.

These are local balance choices in metres. Walking, crouching, reloading and
melee swings emit no AI hearing event. Sight, damage and breaking glass still
apply independently. Sprint strides and landings carry 3 m. Ordinary door
and safe movements carry 2.5 m, registers
3.5 m, hard impacts 8 m and shattered glass 14 m. These use distance without
wall attenuation. Civilian reactions to player gunfire remain shop-wide.
A glance or search clue does not automatically add Heat.

Civilians use the existing sight cone, occlusion and suspicion meter for
active lockpicking, cutting bank wires, dialing the vault and trespassing.
Minigame cues and the opening animation on lockpick completion play for the
player. Witnesses can still see the opening, and security circuits can report
independently. Trespassing takes 1.6 times the normal
notice time. A room's placed footprint defines its restricted area. Every
office and supply closet is private, plus Royale's entire back corridor and
restroom. Market's hall and restroom remain public. Hearing glass break can
cause panic without seeing the player. Existing alarms and explicit cashier
reactions to staff-door and register opening still apply independently.

Changed runtime files under `Assets/Robbery` for this pass are
`PlayerMotion.cs`, `PoliceDispatch.cs`, `Robbery.cs`, `Robbery.Lockpicking.cs`,
`WeaponView.cs` and `Store.{Cashier,CivilianLife,Combat,Lethal,Market,Office,Reactions,Response,Royale,Witnesses}.cs`.
Checks are in `Tests/PlayMode/CivilianLifeTests.cs` and
`Tests/PlayMode/CopReactionTests.cs`. All sound clues, awareness and room
access checks are job-only. No career data or additional recordings are needed.

## Royale security and shop activity

A quiet shop needs movement players can observe and learn. A guard who
immediately knows about every crime would make the backrooms feel unfair.
[How to Catch a Ninja, sections 32.2–32.3](https://www.gameaipro.com/GameAIPro/GameAIPro_Chapter32_How_to_Catch_a_Ninja_NPC_Awareness_in_a_2D_Stealth_Platformer.pdf)
describes points of interest and detection tests. The separate senses in
[Mafia III, sections 2–3](https://www.gameaipro.com/GameAIProOnlineEdition2021/GameAIProOnlineEdition2021_Chapter16_Open-world_Enemy_AI_in_Mafia_III.pdf)
fit the existing hearing events and occlusion tests. No external code or new
navigation package is needed. Local tuning gives three seconds to leave a
restricted area and six seconds of searching after loss of sight. Security
responds locally on detection. The old 1.5 second timer and immediate body
report made the guard feel like police. Royale and bank security now use
the fastest civilian call timing (0.35 seconds to reach and 2.75 to dial).
A guard can retaliate while reporting. Incapacitation stops the call.
A separate alarm, completed witness report or direct police observation
can still raise Heat. Guard sight and guard-only arrest progress do not
count as police contact.

The guard shares movement, sight checks, taser ownership, arrest progress,
hit reactions and audio with cops. A distinct roster slot keeps guard deaths
out of squad loss counts. The guard always uses a taser. A guard and two
associates can swing doors temporarily without solving locks. Following one
through an open door is possible and exposes the player to trespass checks.
Room doors always allow exit from the interior without solving the entry lock.
The team uses limited response slots, drawing on the squad scheduling and
perception references above. A sighting stays local for six seconds. At most
two guards investigate and two cover exits. Other guards keep their posts.
A single radio call records the incident location. Another available guard
restarts an interrupted call from zero. A later sighting changes the local
search point without moving the original report. The same sight checks and
weapon handling still apply to each actor.

Standalone police arriving at an occupied site hold outside for 12 seconds
once near the entrance. Officers already inside can respond. San Rosario
retains its district perimeter. In both modes, pistol officers with a clear shot
can fire during containment, including through breakable shop glass.
These timings are local tuning. Review the exit lane, guard crowding and
whether players can read an interrupted call before increasing staffing.

For ordinary shopping, a single pair takes turns talking. This keeps the
store readable and limits simultaneous route searches. Small mouth marks,
gestures and listening nods are silent. Check whether customers linger too
long on approach or interrupt a cashier interaction. Reconsider simultaneous
pairs for a larger space. Staff trips to the hallway and office are specific
to Royale. Other cashiers remain close to the till.

Isolated Unity 6000.7.1f1 before this pass ran 250 Edit Mode and 54 Play
Mode tests. Afterward 250 Edit Mode and 60 Play Mode tests passed, including
eight civilian seeds per scenario. The nine COMBAT and 500 SWARM summary
lines matched byte for byte after sorting. This compares the existing firing
model only. The new Play Mode checks exercise a guard reaching the office,
both associates returning to sales, trespass warnings, interrupted
conversations, hostile guard arrest and taser ownership. In testing a guard
initially stopped outside the door and an associate stalled near its hinge.
Use the passage center and wait for the door swing before crossing.
Rendered mouth marks and subjective audio balance still need player review.
