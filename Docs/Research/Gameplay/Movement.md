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

## San Rosario free roam

On 2026-12-22, the first [district plan](../../../ArtSource/FloorPlans/MissionBend.png)
tested whether a player could cross a neighborhood on foot using the existing
controller. The [Mission District street toolkit](https://archives.sfplanning.org/CDG/docs/missionstreets/MSP_draft_design_toolkit.pdf#page=5)
describes alleys as an alternate pedestrian network. The [GTA V design interview](https://www.gamesradar.com/games/grand-theft-auto/the-making-of-gta-5-how-the-gta-6-predecessor-helped-rockstar-pave-the-way-for-its-return-to-vice-city-with-jason-and-lucia/)
describes testing roads and landmarks early. We kept a fixed bend and a passage
behind the shops instead of rolling a street grid. The flat terrain, 1.7 m
exit radius and repeated closed storefronts are local prototype choices.

In isolated macOS Unity 6000.7.1f1 Play Mode, move the character controller
from the diner along the following plan coordinates in metres east and south.
Use 0.095 m horizontal steps, with 0.02 m down per step, stopping within
0.11 m of each point. The two paths cleared collision in the preview.

- Parking via Vine Street: (18,73.6), (27,73.6), (30,79), (30,116), (51.6,116).
- Garden via the passage: (18,73.6), (27,73.6), (30,79), (68,79), (81,76),
  (96.6,64), (88,42), (133,22), (152,22), (184,26), (208.6,26.3).

[Play Mode regression](../../../Assets/Robbery/Tests/PlayMode/MissionBendTests.cs)
checks selection, both exits at positive and zero Heat, confirmed abandonment
and the district result. [Police tests](../../../Assets/Robbery/Tests/PlayMode/CityPoliceTests.cs)
exercise routes, sight loss, reinforcements and Heat decay. Check whether
players recognize the passage and fountain without instructions.

All three stores occupy their original San Rosario lots. The Corner Shop
doorway is at (46,72). The 8/12 doorway is at (164.5,56.6), facing north.
Royale follows the angled storefronts on the bend. The district loads each
room once per visit and uses the nearby shop's coordinate frame for AI,
interaction and navigation. At 21 m from a new shop origin the street,
sun and player change frames together. Use MissionBend.CityPoint and WorldPoint
to convert positions for the map and exits. Coordinates in the plan stay fixed.
The active shop runs its encounter. Other shops retain their state and advance
safe alarms and pending calls. A single district roster navigates all three
sites in stable city coordinates. Standalone jobs still own their exterior and exits.
