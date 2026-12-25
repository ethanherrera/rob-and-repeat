# Difficulty and pacing

> Historical note before the first balance pass. See [the implementation, trial data and follow-up decisions](../AI/2026-12-21/README.md) for current behavior.

**2026-12-21 · Design constraints**

[Valve's Left 4 Dead presentation, slides 78–86](https://cdn.akamai.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf#page=78)
describes varying enemy population across periods of rising and falling
intensity. [Robin Hunicke's paper on dynamic difficulty](https://www.researchgate.net/publication/220982524_The_case_for_dynamic_difficulty_adjustment_in_games)
discusses the player experience of adaptation and preliminary evaluation.
Neither supplies a damage table for this game.

Use predictable rules while the team is small. Heat selects the response.
A difficulty profile could tune timing and precision. Squad coordination
sets simultaneous pressure. Keep these independently testable. Avoid silently
changing damage after a player gets hurt.

[Choosing Effective Utility-Based Considerations](https://www.gameaipro.com/GameAIPro3/GameAIPro3_Chapter13_Choosing_Effective_Utility-Based_Considerations.pdf)
provides a framework for scoring alternatives. Use route cost, available
cover and partner spacing only after disqualifying illegal options. A high
score must never override blocked sight or an empty magazine.

Prioritize early deaths, median exposure time and successful escapes with
deliberate cover use. Compare the [measured baseline](Benchmarks.md) before
changing one variable. Proposed survival targets are hypotheses until tested
by players. Review both the fastest deaths and typical outcomes.

## Arrest coverage

ROB-8 keeps the solo two-second window and each eligible actor’s unobstructed 1.5 m radius. Multiple contacts formerly shortened that window to 1.33 seconds with two and one second with three. Use the union of contacts and a single clock so the difficulty increase comes from coverage. A handoff preserves progress. A clear gap resets it. Surface the meter over live puzzles. Keep existing pause, hostility and Heat rules. These values are local tuning. Compare player reaction time and readability during Royale lockpicking before considering a different duration.
