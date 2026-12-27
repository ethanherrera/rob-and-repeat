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
of working doors and 20 storage actions. Use E to open or close the cargo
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
  shared exporter. Cargo doors swing into the free space before the racks.
  Only the transom name and four small freight plates keep lettering.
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
`Assets/AlphaLevels/ship/World.fbx` and `Layout.json`. It leaves the Unity
preview and metadata alone.

```sh
ship="$PWD/ArtSource/AlphaLevels/ship"
study="$HOME/projects/Rob and Repeat Studio/studies/ship"
wrapper="$HOME/projects/Rob and Repeat Studio/tools/blender"
(cd "$study" && "$wrapper" -t 2 --python-exit-code 1 --factory-startup -P "$ship/ship.py")
python3 -B "$ship/check.py"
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
