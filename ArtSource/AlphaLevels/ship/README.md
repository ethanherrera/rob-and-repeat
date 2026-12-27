# Sundog at Pier 07

[ROB-113](https://linear.app/rob-and-repeat/issue/ROB-113/unity-alpha-ship-sundog)
adapts the [Studio ship](https://linear.app/rob-and-repeat/issue/ROB-96/container-ship-heist-build-a-playable-map-and-editable-asset-kit)
for the separate alpha tour. The [floor plan](../../FloorPlans/AlphaShip.png)
shows the weather deck, both routes through the hold, the roof crossing and the
wheelhouse. Mint dashes follow walking paths. Gold dots mark inspection points.

Start on Pier 07. Cross the gangway and take either deck lane to the bow. The
two open stairwells connect through the lower hold. Walk up the exterior
stairs for the wheelhouse. Use E on the mint ladders to cross the container
roofs in either direction. Each of the five working bays has a clear central
aisle and a lockbox at the back.

[ROB-116](https://linear.app/rob-and-repeat/issue/ROB-116) adds eight pairs
of working doors and 21 storage actions, including separate bridge locker pulls. Use E to open or close the cargo
doors, wheelhouse entrance and both passages through the hold. The freight
drawers, produce bin, lockboxes, chart chest, locker and helm drawers open
onto empty interiors. The taped A1 parcel stack remains inspectable.

## Source

- `AlphaShip.blend` is the editable local master. It retains linked freight
  meshes, packed Barlow fonts, studio cameras and named collections. All 40
  shells keep their authored placements. The 35 sealed shells remain solid.
- `ship.py` prepares the scene and passes the selected art to the shared
  exporter. The crew, coast guard, loose items, fruit, animation and old raid
  annotations are excluded. The threshold chests move to the rear and a short
  grated return leads into U3.
- `fittings.py` refits the local master in memory on each export. It separates
  moving hardware from the linked meshes, builds hollow storage, adds the
  overhead liner, and passes closed parts and their pivots or slides to the
  shared exporter. All ten cargo leaves swing out onto the approach.
  Only the transom name and four small freight plates keep lettering.
- `cargo.py` trims the linked shell panels to the floor, posts and roof.
  It removes buried rib faces and roof details under matching full tiers,
  fits the U3 rails and keeps the racks behind the entrance.
  The cases rest on feet, the cartons meet their supports and the sliding
  trays have runners. The original Blender file stays editable.
- `sundog.py` defines collision, paired ladder landings, inspections, views
  and routes. Blender XY is the plan and Z is elevation. The deck sits at
  0 m, the hold at −3.20 m, the roof run at +5.24 m and the bridge at +5.42 m.
  Smooth collision slopes follow the visible gangway and stair flights.
  Perimeter guards extend above the exposed rails to contain jumps.
- `plan.py` draws the annotated sheet from the local master and exported
  layout. Its cutaways and route marks exist only in the render session.

## Rebuild and check

From the alpha worktree root on the Studio Mac, run the queued wrapper in the
ship study directory. Only the wrapper subshells change directory. No Studio
scene is saved. The default export reads the local master and writes
`Assets/Resources/AlphaLevels/ship/World.fbx` and `Layout.json`. It leaves the Unity
preview and metadata alone.

```sh
ship="$PWD/ArtSource/AlphaLevels/ship"
study="$HOME/projects/Rob and Repeat Studio/studies/ship"
wrapper="$HOME/projects/Rob and Repeat Studio/tools/blender"
(cd "$study" && "$wrapper" -t 2 --python-exit-code 1 --factory-startup -P "$ship/ship.py")
python3 -B "$ship/check.py"
(cd "$study" && "$wrapper" -t 2 --python-exit-code 1 --factory-startup -P "$ship/check_geometry.py" -- --open)
# Optional, only to redraw the original annotated plan.
(cd "$study" && "$wrapper" -t 2 --python-exit-code 1 --factory-startup -P "$ship/plan.py")
```

To replace the local master from the approved Studio `Sundog.blend`, append
`-- --from-studio` to the first Blender invocation. This replaces local art
edits. Use `-- --from-studio --source-only` to skip the runtime export.
The annotated plan uses the original inspection positions and walking routes.

`check.py` checks floor support, steps, clearance, spawn, landing and camera
positions, then checks for an unobstructed view of each handle from a walk.
It samples routes at most 5 cm apart with the doors open, confirms each
closed pair blocks a crossing and checks for a usable position on each
side clear of the moving leaves.
The integration lead runs the actual controller and inspection checks with
`AlphaLevelTests` in isolated Unity Play Mode. The tour has no NPCs, pickups,
inventory, raid state, career statistics or save changes.

## Outward cargo doors

[ROB-126](https://linear.app/rob-and-repeat/issue/ROB-126) keeps the closed
FBX and moves the pivots into the exterior hinge straps. Approach along
Unity +X, face the handle and open both leaves together. They always swing
toward −X, including when operated from inside. A1 folds back 140° to leave
0.90 m past the stair rail. U3 stops at 80° beside the crossover. C7, D9
and H2 open 90°. All three sliders keep their original travel.

Use the two feet positions printed by `check.py` to test each pair from
outside and inside. Walk across the sill and back, then follow Starboard
passage both ways with A1 open. The check tests the leaf boxes every 0.25°
with a travel margin, including both operating positions. Collision follows
the panel and rods. The short pull projects up to 6 cm past that box.
`check_geometry.py --open` also sweeps the FBX including pulls every 0.5°.
Each panel must stay on its three hinge straps and clear other surfaces.
Only the flexible centre seal may cross the joint between the leaves.

## Cargo motion regression

[ROB-120](https://linear.app/rob-and-repeat/issue/ROB-120) exposed a dark
floor edge sharing the painted rear panel on every tier. The original eight
cameras missed the worst angle. Keep the following zero-based views in the
[Unity camera sweep](../../../runbooks/alpha-levels.md).

| View | Unity feet (x, y, z) | Yaw, pitch | Surface |
| --- | --- | --- | --- |
| 8 | 11.42, 0.03, −3.93 | −67, −10 | Rear panels by the forward stairs |
| 9 | 13, 0.03, −7.4 | 23, −10 | Port lane, left edge |
| 10 | 13, 0.03, 7.84 | 158, −15 | Starboard lane, right edge |

`check_geometry.py` imports the actual FBX with its adjacent layout, checks
the moving nodes and palette UVs, then compares triangles around the 40
shells, roof rails and wheelhouse furniture. It checks for nearly parallel
faces pointing the same way within 0.5 mm. Projected edges must overlap
by more than 0.02 mm. Opposing faces and shared edges are ordinary joins.
The closed pose must pass. To measure an earlier export, replace
`--open` above with `--report "/absolute/path/to/ship"` pointing to that
export's directory. The report prints the conflicts without enforcing a pass.

The original export had 228,813 triangles and 8,116 flagged pairs including
buried and same-colour surfaces. The revised export has 208,409 triangles
and zero flagged pairs in the closed pose. The optional `--open` report
also moves all 37 parts to their endpoints. The open hold slider near H2
also clears the check after fitting the inset between the two stiles.
This check covers geometry only. Use the camera sweep to measure visible
reversals during a pan and the player test to assess frame pacing.
