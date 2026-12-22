# Cover selection

> Historical note before the first balance pass. See [the implementation, trial data and follow-up decisions](../AI/2026-12-21/README.md) for current behavior.

**2026-12-21 · Audit and proposal**

[Mafia III, §§3.2–3.3](https://www.gameaipro.com/GameAIProOnlineEdition2021/GameAIProOnlineEdition2021_Chapter16_Open-world_Enemy_AI_in_Mafia_III.pdf#page=6)
accounts for teammates' destinations as well as current positions. Its authored
cover data trades level preparation for control. [Tactical Position Selection](https://www.gameaipro.com/GameAIPro/GameAIPro_Chapter26_Tactical_Position_Selection.pdf)
describes generating and evaluating candidate positions.

[MoveToCover](../../../Assets/Robbery/Store.Lethal.cs) already probes 16 points
after a hit or reload, checks the route, partner spacing and occlusion, then
scores travel and distance to the last sighting. Keep the bounded search. A
blocked ray alone can select a dead end with no useful return angle.

First test a checkout, doorway and narrow aisle in each shop. Record time to
cover, duplicate destinations and time until a clear shot returns. If cops get
stuck, reject door swings and unreachable positions before scoring. Reward
a reachable peek point and account for the partner's planned flank. Retain
the current choice until invalidated or substantially outscored. Add authored
points only at repeatable problem locations. Do not query every point each frame.
