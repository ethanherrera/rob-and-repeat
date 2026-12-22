# Movement

**2026-12-21 · Regression reference**

[Unity's CharacterController.Move](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/CharacterController.Move.html)
takes a displacement and leaves gravity to the caller. [PlayerMotion](../../../Assets/Robbery/PlayerMotion.cs)
owns vertical speed, 0.10 s of jump buffering and 0.08 s of ground grace.
Walk and sprint are 3.1 and 5.6 meters per second. These are local choices.

Keep the same controller in the garage and jobs. For combat comparisons
record actual crossing distance, time exposed and sight breaks. Use real
controller motion and compare against a stationary control. A moving shooter
flag alone cannot test dodging. Recheck counter clearance, collision with
actors and sprint exhaustion whenever changing player or pursuit speeds.

## Player cover

On 2026-12-21, in isolated Unity 6000.7.1f1 Play Mode on macOS, the
[cover test](../../../Assets/Robbery/Tests/PlayMode/PlayerCoverTests.cs)
checked both broad sides of 24 fixtures across Corner (3), Market (6) and
Royale (15). From 3 m away at a muzzle height of 1.46 m, the fixture
intercepted the crouched aim ray and cleared the standing aim ray. One
checkout in each shop also passed a live cop weapon check with detection
forced on. For the five 1.25 m stocked aisles, the test also places a cop
and player on opposite sides and checks the actual vision and pistol traces
standing and crouched. Intact Royale display panes must clear the 1.46 m
muzzle line. This samples frontal protection. Side angles remain exposed.

The [room setup](../../../Assets/Robbery/Store.Market.cs) attaches
[CoverSurface](../../../Assets/Robbery/CoverSurface.cs) to marked solid bases.
Scene and prefab authors can attach the same component directly. The [controller](../../../Assets/Robbery/Robbery.cs) lowers the
crouched body near it. The player center enters at 0.58 m from the face and
leaves at 0.70 m to avoid flicker. With C toggled in Play Mode, eye height
went from 1.69 m to about 0.77 m at the Corner and Market counters and
0.56 m at a Royale display, then returned to 1.69 m. Repeat this check
when changing the layout, player capsule or cop aim height.
