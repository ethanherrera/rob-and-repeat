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
