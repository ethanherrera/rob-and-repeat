# Combat AI audit and proposal

> Historical note before the first balance pass. See [the implementation, trial data and follow-up decisions](../AI/2026-12-21/README.md) for current behavior.

**2026-12-21 · Recommendation for playtesting. Live combat remains unchanged.**

Start by limiting overlapping bursts. Keep the independent movement and
pivoting that fixed unreliable shooting. At five meters the first two seconds
of a two-cop encounter are the biggest measured problem. [The comparison](Benchmarks.md)
shows a large improvement in that window with a smaller change to median
survival. Changing damage, accuracy and reaction speed together would make
it hard to identify the cause.

## Current architecture

| Owner | Finding | Decision |
|---|---|---|
| [Dispatch](../../../Assets/Robbery/PoliceDispatch.cs) | Heat determines response size. Three seconds unseen clears pursuit. | Keep Heat separate from difficulty. |
| [Perception](Perception.md) | The team shares sightings. Individual shots require a clear line. | Preserve sight and obstruction checks for every shot. |
| [Squad](SquadCoordination.md) | Guard and flank assignments coexist with independent burst timing. | Test a single permission for one aim and burst. |
| [Weapon](../../../Assets/Robbery/CopPistol.cs) | First aim 0.72 s, second cop initially delayed 0.4 s, 2–3 shots at 0.30 s intervals, recovery 1.15 s, reload 2 s. | Keep those values for the first comparison. |
| [Hitscan](../Gameplay/Gunplay.md) | Shooter motion affects accuracy. Target motion has no direct penalty. | Test tracking lag separately. |
| [Cover](CoverSelection.md) | Local probes help during reloads and damage. | Measure blocked positions before adding complexity. |
| [Audio](../Audio/README.md) | The default spatial falloff can silence distant gunfire. | Check audibility at the same ranges as the benchmarks. |

## Proposed change order

1. **Expose one Normal profile.** Keep defaults identical. Share combat timing,
   delay, damage and distance bands between game and tests. Validate ordered
   ranges and positive durations. Leave magazine capacity on the R-19 definition.
   Keep active timers and rounds on each officer. No difficulty menu yet.
2. **Compare one slot against current fire.** Let the squad grant permission
   before wind-up. Preserve independent motion, reloading and cover selection.
   Release on interruption. Test that two cops can still maintain pressure.
3. **Test delayed tracking.** Measure lateral crossing, standing and sprinting
   before choosing the delay. Use the same perceived aim direction for visuals
   and the hitscan ray. Remove redundant random penalties when comparing models.
4. **Score tactics selectively.** Keep weapon phases explicit. If movement
   oscillates, score only legal positions and actions, track why a choice won,
   and apply a short commitment unless the choice becomes unsafe.
5. **Defer a director.** Revisit pacing when reinforcements or larger squads
   exist. Keep the current fixed, understandable escape rule.

## Playtest decision

Compare the same loadout, route and Heat trigger in Corner Shop, Eight Twelve
and Royale. Alternate the current and candidate policy. Include a stationary
exposure, sprint across the entrance, counter peek, lockpick interruption,
return fire, partner obstruction, reload and escape behind a solid wall.
Record first warning, first damage, time to cover, remaining health, escape
or death, and whether the player could explain the outcome.

Reject shots through cover, overlapping permissions, stuck idle cops, stale
warning icons or lost reloads. Prefer the version where a prompt response can
reach cover and sustained exposure remains dangerous. Reconsider the slot if
players can reliably exploit a rigid turn order. No player playtest has yet
established a preferred difficulty.

No save migration or audio asset change for this study. Future permissions,
aim history and cooldowns are job-only. A future user-selected difficulty
would need an explicit persistence decision.
