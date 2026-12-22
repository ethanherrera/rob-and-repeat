# Heat 3 combat baseline · 2026-12-21

> Historical note before the first balance pass. See [the implementation, trial data and follow-up decisions](../AI/2026-12-21/README.md) for current behavior.

**At five meters, overlapping bursts produced 200 deaths within two seconds
in 500 trials. Reserving one burst at a time produced none.** This is a
controlled weapon simulation. It does not measure the chance of escaping a job.

[Reproduce the run](../../../runbooks/combat-baseline.md) ·
[Test source](../../../Assets/Robbery/Tests/CombatBenchmarks.cs) ·
[Design decision](Combat.md)

## Results

Time runs from the first clear aim opportunity to zero health. P10, median
and P90 are the times by which 10%, 50% and 90% of trials ended. Each row
has 500 trials. Moving describes the shooters. Shots are summed over the row.

| Cops | Range | Cops moving | Policy | P10 s | Median s | P90 s | Dead by 2 s | Shots |
|---:|---:|:---:|---|---:|---:|---:|---:|---:|
| 1 | 5 m | No | Current | 3.25 | 5.45 | 7.65 | 0% | 3072 |
| 2 | 5 m | No | Current | 1.45 | 2.95 | 3.65 | 40% | 3093 |
| 2 | 5 m | No | One slot | 2.48 | 3.53 | 4.68 | 0% | 3072 |
| 2 | 5 m | Yes | Current | 1.45 | 3.35 | 5.45 | 19.8% | 3907 |
| 2 | 5 m | Yes | One slot | 2.78 | 3.83 | 6.03 | 0% | 3866 |
| 2 | 12 m | No | Current | 1.75 | 3.55 | 5.85 | 14.4% | 4382 |
| 2 | 12 m | No | One slot | 2.78 | 4.43 | 6.63 | 0% | 4331 |
| 2 | 12 m | Yes | Current | 2.95 | 4.25 | 7.95 | 8.2% | 5503 |
| 2 | 12 m | Yes | One slot | 3.53 | 5.47 | 8.53 | 0% | 5391 |

## Method and limitations

Unity 6000.7.1f1, isolated Edit Mode, working tree based on 322e068 with
local changes. Seeds 0–499 per row, fixed 60 Hz, 30 s cap. All trials ended
before the cap, with 2,000 damaging hits per row. The test restores Unity's
random state. It runs the production pistol state machine, hit probability,
initial delay, damage and max health. Each cop has 15 rounds and unlimited
reloads. It omits random draws for cosmetic miss placement and other systems,
so individual seeds cannot reproduce a scene frame by frame.

The experimental slot covers aiming and firing. Recovery and reloading may
overlap. Current damage requires four hits and a burst has at most three
shots. A second wind-up therefore puts the fourth shot beyond two seconds
under the single-slot policy. Zero early deaths here follows from timing,
not an estimate of a universal safety guarantee.

Both scenarios assume uninterrupted exposure, constant range and a stationary
player. No spawn delay, sight acquisition, traversal, animation, return fire,
audio or cover. The moving flag applies only the current accuracy penalty.
The separate Play Mode tests exercise moving shots, occlusion, reload and
death. Neither test suite estimates actual human escape rates. Treat capped
values as lower bounds if future trials survive 30 seconds.
