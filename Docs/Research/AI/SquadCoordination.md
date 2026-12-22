# Squad coordination

> Historical note before the first balance pass. See [the implementation, trial data and follow-up decisions](../AI/2026-12-21/README.md) for current behavior.

**2026-12-21 · Proposed experiment**

[Damian Isla's Halo 3 talk](https://www.gdcvault.com/play/497/Building-a-Better-Battle-HALO)
describes assigning groups to objectives. Valve's [Combine AI](https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/server/hl2/npc_combine.cpp#L358-L370)
reserves available attack slots. [Beyond the Kung-Fu Circle](https://www.gameaipro.com/GameAIPro/GameAIPro_Chapter28_Beyond_the_Kung-Fu_Circle_A_Flexible_System_for_Managing_NPC_Attacks.pdf#page=5)
explores rotating attack opportunities in melee. Ranged fire needs its own
sight and cover rules. A single slot is our experiment, not Valve's slot count.

[CopTactics](../../../Assets/Robbery/CopTactics.cs) assigns a guard temporarily.
[Store.Response](../../../Assets/Robbery/Store.Response.cs) assigns chase,
investigation or flanking. [CopPistol](../../../Assets/Robbery/CopPistol.cs)
independently schedules bursts. The second cop's 0.4 s initial delay expires
once and cannot prevent later overlap.

**Trial design.** Select from living, ready cops with their own clear sight.
Prefer the one waiting longest, with a stable tie break. One permission covers
aim through the last shot of one burst. Release on death, damage interruption,
loss of aim, reload, retreat or heat reset. Preserve a brief blocked wind-up
without permitting a blocked shot. Never reserve during cooldown. The other
cop keeps moving and seeking a better position. Only the owner shows a firing
warning. Never force a handoff to a blind cop.

The [comparison](Benchmarks.md) uses fixed iteration order with continuously
eligible targets. Live fairness still needs a test where the lead cop repeatedly
loses sight, the backup is reloading, and then one cop dies. Check for idle
time, starvation, overlapping warnings and alternating shots that feel scripted.
