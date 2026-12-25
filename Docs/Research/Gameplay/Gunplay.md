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
Leg knockdowns, job-long unconsciousness and 1.45 m reach are local
design choices. They give players a nonlethal option with the current weapons.
A witness can report assault on seeing the unconscious victim.

Use [Unity rigidbody acceleration](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rigidbody.AddForce.html)
on the torso each physics step. This keeps the existing joint limits and
furniture collisions while allowing some lag. Parenting the body to the player
would bypass those collisions. Revisit the pull strength if bodies snag in
doorways or lift off the ground. The existing grunt, flesh impact and cloth
rustle provide feedback without a kill confirmation. See ActorHealthTests
and PocketTests for the finishing hit, rear arc, obstruction and drag checks.

## NPC injuries

The player wants aimed hits to affect a fight with moderate visible injury.
Use the [Mafia III discussion of attack permission](https://www.gameaipro.com/GameAIProOnlineEdition2021/GameAIProOnlineEdition2021_Chapter16_Open-world_Enemy_AI_in_Mafia_III.pdf#page=13)
as the design precedent for checking the ability to shoot separately from
noticing a target. Interrupt the pending attack and deny subsequent attempts.
The individual injury thresholds are local playtest decisions.

[Valve's 2010 presentation on rendering wounds](https://www.valvesoftware.com/en/publications)
is a reference for separating wound presentation from combat. Our rigs already
have individual meshes. Reuse their existing ragdoll joints instead of cutting
animated meshes at runtime. The original finishing-hit check prevented any
pistol separation before death. Count each hit once against six HP and
accumulate the same damage locally. Four damage on one limb removes it in
Full gore. Using the same threshold for both weapons allows mixed hits.
A wounded arm blocks shooting. A lost leg causes a fall even with HP left.
A later hit can kill the downed NPC on the existing rig. A blunt takedown
preserves HP. These thresholds are local tuning for the first playtest.

A live actor keeps its animated skeleton. A short-lived physics copy of
the arm travels outward while the original chain is hidden. Falling actors
use their existing physics joints. The approved Blender comparison favored
intact knife separation and a partial pistol break. A knife releases the neck
joint with a lateral impulse. The pistol leaves the lower section attached,
sends two larger pieces outward and emits 30 droplets. The two pieces use
the actual character mesh and materials, including the officer's headwear.
All current character FBXs keep CPU-readable mesh data for this one-time cut.
That costs additional memory. Revisit pre-cut assets if profiling shows a
spike on the first impact or memory pressure with larger crowds. Other sprays use 15 droplets or 26 on death. Pool radius increased from 0.24 to 0.38 metres. These are
local visual settings. No extra damage, sound event, witness report or collectible is
created by separation. Keep existing flesh, voice and kill sounds. Droplets
are silent. They use gravity and surface tests, with bounded stain meshes
instead of a fluid solver. Check the edges of counters, rugs and doorways
for hovering marks during manual review.

Use the existing combat console preset for repeatable officer encounters.
Shoot either arm during aim, then change Heat and check the officer cannot
resume fire. Compare both legs against an uninjured chase. The initial speed
factor is 0.65 and never stacks. If aimed shots trivialize escape, revisit the
slowdown with playtest data. Graphics settings affect subsequent impacts only.
All nine baseline combat rows matched after the injury changes. This checks
ordinary shooting, not the difficulty of escaping wounded pursuers.

## Controller aim and feedback

The player needs to settle the crosshair on a moving threat without fighting
the camera when a civilian crosses the sightline. Bungie describes the
difference between [reticle friction and projectile magnetism](https://www.bungie.net/7/en-us/News/article/51319).
We use only friction. Keep shot direction, collision, damage and mouse look
unchanged. A resting stick never steers the camera. Test an unalerted guard,
the same guard attacking, and an intervening wall before tuning the strength.

The following numbers are our initial tuning. At full stick the defaults are
230 degrees per second horizontally and about 157 vertically. The pistol
slows deliberate stick motion by up to 28% near a visible active threat within
32 metres. The player can disable this or adjust either look axis separately.
Compare small corrections and full turns on physical pads at 30, 60 and 120
frames per second. Reduce friction if crossing targets catch the camera.

Use [Unity Gamepad controls](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.19/manual/Gamepad.html)
for physical positions and device changes. Follow [Xbox input guidance](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/107)
for independent adjustments and toggles. Fixed bindings and Unity's stick
processing are the current scope. The standalone player draws original glyphs
for both families. An icon override handles pads reported as generic devices.
[Steam Input glyphs](https://partner.steamgames.com/doc/api/isteaminput)
would require a Steam client integration. No platform SDK or third-party art
is bundled. Keep the existing sound and career statistics paths shared across
devices. Do not record inputs or controller identities.
