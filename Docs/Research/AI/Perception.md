# Perception and shared knowledge

**2026-12-21 · Current behavior and review criteria**

[How to Catch a Ninja, §32.3](https://www.gameaipro.com/GameAIPro/GameAIPro_Chapter32_How_to_Catch_a_Ninja_NPC_Awareness_in_a_2D_Stealth_Platformer.pdf#page=3)
describes several tests for noticing an object, including vision cones and light.
Our shop uses three-dimensional occlusion. Lighting is outside this decision.

[ActorVision](../../../Assets/Robbery/ActorVision.cs) checks a 55° half-angle,
12 m initial range and occlusion. [Patrol observation](../../../Assets/Robbery/Store.Police.cs)
removes that distance limit during a confirmed lethal chase. The cone and
obstructions remain. [Dispatch](../../../Assets/Robbery/PoliceDispatch.cs) owns
the three-second escape window. The team can share a last known position.
A shot still requires that particular cop to see the player and have a clear ray.

Keep detection, knowledge and permission to shoot separate. Check a player
behind one cop but visible to the other, a closing door and a player reappearing
just before and just after three seconds. A radio update should redirect a
search without letting the blind partner shoot. Check alarm and gunshot
reports independently of the listener's volume settings.

## Alpha Levels local security

The test problem is whether the visitor can tell what gave them away. A report,
a camera sighting and permission to fire are separate decisions. The bank rigs
already have personal sight, search pockets and weapon handling. Keep those and
[the civilian response rules](Civilians.md) for the five jobs. A district dispatch
call would import Heat and police, which would obscure this comparison.

A linked contact can call a local guard without seeing the visitor. Cutting
power prevents that contact and the cameras from reporting. A civilian can
still witness a theft. A guard investigates the reported place for six seconds
and needs their own sight to attack. Test this with the same closed door,
open door and retreat on either side of the alarm. A center ray saw through
an 8 mm seam between two closed museum leaves. The shared sight probe uses a
12 mm radius to close that gap. This tolerates the measured paired-door seams,
but can also hide a sliver of a real opening. Retest the widest seam after a
door export. The radius and timer are local tuning choices.

For review, compare a quiet take, a live contact and a witnessed take after
cutting power. Check the alert badge and direction of guard travel with sound
muted and again with sound on. Player comprehension and the mix still need a
listening playtest. These visits never write a career or Balance Lab event.
