# Gunplay and movement

> Historical note before the first balance pass. See [the implementation, trial data and follow-up decisions](../AI/2026-12-21/README.md) for current behavior.

**2026-12-21 · Current behavior and next experiment**

[Mafia III, §3.6](https://www.gameaipro.com/GameAIProOnlineEdition2021/GameAIProOnlineEdition2021_Chapter16_Open-world_Enemy_AI_in_Mafia_III.pdf#page=13)
separates the decision to attack from checks such as shot timing and ally
protection. Use that distinction when adjusting [cop fire](../../../Assets/Robbery/Store.Lethal.cs).

Current accuracy at distances through 3, 8, 15 and 25 meters is 85%, 65%,
45% and 25%, then 10%. Moving cops multiply the probability by 0.8. A
successful roll deals 25 damage after a clear trace to the live capsule.
The player moving sideways does not directly alter the roll. A blocked
wind-up pauses for less than 0.15 s. A blocked burst ends immediately.

After the squad experiment, compare delayed tracking with the current model.
Sample observed positions only while visible. Reset old samples on sight loss.
Test whether crossing perpendicular to the muzzle changes hits more than
running directly away. Trace the first collision and keep visible cover solid.
Test 30, 60 and 120 Hz, close sidesteps, jumps and changes in crouch height.
Do not add a hidden bullet speed to the R-19.

## Knockouts and dragging · 2026-12-22

The [Hitman Absolution manual](https://www.feralinteractive.com/en/manuals/hitmanabsolution/latest/steam/)
describes a rear subdue action and a separate body drag. Here the same key
works in either context so the player can still search with F. Recheck the
original target at contact to let a turn or an obstacle interrupt a takedown.
The finishing limb shot, job-long unconsciousness and 1.45 m reach are local
design choices. They give players a nonlethal option with the current weapons.
A witness can report assault on seeing the unconscious victim.

Use [Unity rigidbody acceleration](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rigidbody.AddForce.html)
on the torso each physics step. This keeps the existing joint limits and
furniture collisions while allowing some lag. Parenting the body to the player
would bypass those collisions. Revisit the pull strength if bodies snag in
doorways or lift off the ground. The existing grunt, flesh impact and cloth
rustle provide feedback without a kill confirmation. See ActorHealthTests
and PocketTests for the finishing hit, rear arc, obstruction and drag checks.
