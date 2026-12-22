# Heat 3 · first playable balance

**Decision on 2026-12-21.** Use one shared burst, a 600 ms handoff and a
77 ms tracking time constant. Keep 25 damage, 15 rounds, independent two-second
reloads, unlimited reserve and two cops in a live Heat 3 response. This
configuration targets an escape window for attentive players while preserving
the danger of standing still. Human playtesting is still needed.

![Survival across routes](balanced/routes.png)

## What changed

At five meters, two stationary cops previously killed an exposed player within
two seconds in 200 of 500 trials. The new policy did so in zero. Four hits are
required. A single burst contains at most three rounds, so early protection is
a consequence of timing. This is not an invulnerability window. An injured
player can die to the first shot.

| Two cops at 60 Hz | Previous median | Selected median | Selected P10–P90 |
|---|---:|---:|---:|
| Stationary at 5 m | 2.95 s | 4.32 s | 2.68–6.25 s |
| Moving cops at 5 m | 3.35 s | 4.62 s | 2.98–7.88 s |
| Player crossing at walk speed | 2.95 s | 4.62 s | 2.98–7.28 s |
| Player crossing at sprint speed | 2.95 s | 6.55 s | 4.32–11.15 s |
| Alternating exposure and cover | 4.73 s | 8.73 s | 5.03–12.73 s |
| Stationary at 12 m | 3.55 s | 5.95 s | 2.98–9.52 s |

A single stationary cop at 5 m still has a median of 5.45 seconds. The main
change is a reduction in overlapping fire. The additional gain for sprinting
comes from aiming at a filtered position. Running toward a shooter does not
produce the same effect as crossing their field of view.

## Swarm stress test

![Pressure across squad sizes](balanced/pressure.png)

The old model scales independent weapons, with alternating 0 and 400 ms
initial delays for synthetic squads above two. It kills in a median of 0.75 s
with 16 shooters. The selected model holds at 4.32 s for 2, 4, 8 and 16.
Those equal results are expected. The simulated cops share identical sight,
distance and angle, and the next weapon is ready by the handoff. The test
checks simultaneous damage pressure, not pathfinding, crowd performance or
a realistic encirclement. Live squads still have two actors. A separate test
uses 16 weapon states, interrupts the owner, blocks a second candidate and
checks that all eligible shooters eventually fire without two active warnings.

## Tuning and decision history

![Survival curves](balanced/tuning.png)

Each comparison changes one parameter within its own run. The three runs
reuse the same seeds. They are 150,000 executions, not independent samples
of 150,000 different encounters.

1. [Pilot](pilot/summary.csv) used 320 ms handoff and 85 ms tracking. The
   median against a stationary pair was 3.78 s. A 600 ms handoff gave 4.32 s,
   inside our provisional 4–6 s design range. [Raw trials](pilot/trials.csv.gz)
2. [Intermediate](intermediate/summary.csv) kept 600 ms and tested the first
   exponential filter. Sprint medians at 30, 60 and 120 Hz were 6.10, 6.55
   and 6.83 s. The filter treated the newest position as if it were present
   throughout the frame. [Raw trials](intermediate/trials.csv.gz)
3. [Selected](balanced/summary.csv) integrates linear motion between samples
   with a 77 ms time constant. Sprint medians are 6.43, 6.55 and 6.53 s.
   A 45 ms constant gave 4.62 s at 60 Hz and 130 ms gave 11.75 s. The latter
   produced four survivors at the 30 s cap. The middle setting rewards
   deliberate movement without making continuous strafing too effective.
   [Raw trials](balanced/trials.csv.gz)

## How to read the logs

Each archive has 100 scenarios × 500 seeds. Trials use a 30 s cap, 100 health,
and 60 Hz unless indicated. The clock starts at the first clear aim opportunity.
Percentiles are nearest-rank and include capped observations at 30 seconds.
The last raw column distinguishes a survivor from a death at the cap.
Seeds 0–499 repeat for each scenario. Policies consume different random draws.
Do not treat a given seed as a replay of the same individual shots.

- **legacy** runs independent guns and distance-based hit rolls. **slot**
  runs the new fire controller and triangular lateral dispersion with tracking
  delay disabled. **normal** adds the selected tracking filter for that run.
- **short** sets handoff to zero. **long** in the pilot means 600 ms.
  **medium** in later runs means 320 ms. **fast** and **slow** use 45 and
  130 ms tracking respectively.
- **still** fixes the player at 5 m. **far** uses 12 m. **movingCops**
  applies the existing moving accuracy penalty without changing position.
  **strafe** and **sprint** traverse a repeating four-meter path at 3.1 and
  5.6 m/s. **cover** blocks sight for two seconds every four seconds.
  The simulation has no doors, animation, spawning, return fire, player
  decisions, stamina depletion or navigation. Sprint is a controlled speed
  input. Survival time is not a measured escape probability.

## What the sources support

| Evidence | Adaptation for Rob & Repeat |
|---|---|
| [Valve Combine code, lines 1418–1428](https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/server/hl2/npc_combine.cpp#L1418-L1428) checks two attack slots and an overwatch option. | One shared permission suits our two-cop squad. A waiting cop can reposition. |
| [Game AI Pro 3, ch. 33](https://www.gameaipro.com/GameAIPro3/GameAIPro3_Chapter33_Using_Your_Combat_AI_Accuracy_to_Balance_Difficulty.pdf#page=6) discusses shot permissions and assignment history. | Rotate eligibility after a burst. Permission allows an attempt, never a guaranteed hit. |
| [Mafia III, §§3.2–3.3](https://www.gameaipro.com/GameAIProOnlineEdition2021/GameAIProOnlineEdition2021_Chapter16_Open-world_Enemy_AI_in_Mafia_III.pdf#page=6) accounts for planned teammate positions. [§3.6](https://www.gameaipro.com/GameAIProOnlineEdition2021/GameAIProOnlineEdition2021_Chapter16_Open-world_Enemy_AI_in_Mafia_III.pdf#page=13) separates first-shot timing and ally checks. | Reserve flank and cover destinations. Prefer positions with a way to peek. Recheck actual obstructions at shot time. |
| [Halo 3 AI Objectives](https://www.gdcvault.com/play/497/Building-a-Better-Battle-HALO) separates group objectives from individual execution. | Keep squad permission separate from each weapon's recovery and reload. |

These sources describe mechanisms. They do not supply a comparable five-meter,
100-health, two-cop survival dataset. All numbers in the charts come from
Rob & Repeat. No external game code or assets were imported.

## Playtest next

Try sprinting past a checkout, breaking sight at a doorway, returning fire
during a warning, and retreating while the other cop reloads. Repeat in all
three shops. Check whether turn-taking is too conspicuous and whether moving
to a new angle makes actual escapes harder than the shared-angle simulation.
Record human results separately and use the [runbook](../../../../runbooks/combat-baseline.md)
to compare the next revision.
