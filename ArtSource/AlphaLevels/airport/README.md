# Kitefin Cay

[ROB-110](https://linear.app/rob-and-repeat/issue/ROB-110/unity-alpha-airport-kitefin-cay)
adapts the approved [ROB-98 study](https://linear.app/rob-and-repeat/issue/ROB-98)
as an exploration-only airport. See the [annotated plan](../../FloorPlans/AlphaAirport.png).

Start on the Palm Drive crossing facing the executive club. Take the west
door for Salt, Citrus and the crew rooms. Go north for the carousel and
through the loading bay to Skimmer. The east club door opens onto the apron
and Sunfish. Manta Works is beyond the hangar. Cross the service lane to
Pomelo Cargo and open the archive door.

The two jets have separate furnished cabins. Walk up and back down the south
stairs. Both use continuous slopes under the original seven treads and a
1.465 m deck. There are no teleports. The perimeter follows the Studio
promenade. The offshore strip and distant islands remain scenery.

## West pier

[ROB-124](https://linear.app/rob-and-repeat/issue/ROB-124/prevent-falling-through-kitefin-cay-docks-on-the-way-to-the-boats)
opens a 2.7 m passage in the west seawall. From the galley, leave through
the pier door, bear right onto the promenade, then turn west toward Finch.
Walk to the last planks and turn back. Finch stays moored across the water.
Its canopy leaves only 1.42 m of standing room.

`pier.py` fits the original 14 planks and two sloping collision boxes at
export time. The centreline is Z 24.688 m. The promenade is 0.0365 m high.
The first board starts at X −32.7835 m and Y 0.083 m. At the stone shelf
edge the two slopes meet at X −35.335 m and Y 0.006 m. The water end is at
X −36.3505 m and Y −0.242 m. The approach overlaps the first board by 4 cm.
Perimeter collision extends from below the waterline to above jump height,
including both sides of the pier, its tip and the two seawall returns.

## Source and scope

- `Kitefin-Cay.blend` contains the editable, static scene, packed Barlow fonts
  and the original non-actor floor footprints in the text block
  `Kitefin Cay footprints.json`. No linked Blender libraries are required.
- [ROB-116](https://linear.app/rob-and-repeat/issue/ROB-116) adds the moving
  parts at export time. `airport.py` loads the local blend, runs `fit` in
  memory and calls the common exporter. The editable scene stays intact.
  The annotated plan uses the fitted export. Studio stays read-only.
- `cay.py` defines the static footprints, inspection order and routes.
  Coordinates are east, north and up in metres. The JSON uses Unity X, Y
  and Z for east, up and north respectively.
- `environment.py` removes study signage and loose props, adjusts fixture
  clearances and fits ceiling collision to the roof spans and jet cabins.
  The mounted flight display carries the only text.
- [ROB-117](https://linear.app/rob-and-repeat/issue/ROB-117) fits the
  thresholds to the aisles. The pier opens into the galley. Closing the
  washroom door separates the showers. Both crew locker banks face the
  open aisle, and the freight entrance clears the office return.
- `doors.py` fits 18 hinged pairs, 11 sliding pairs and two curved aircraft
  hatches. Nine powered passenger doors close once the threshold is clear.
  Quay and loading sliders and both cabin hatches stay manual.
  The three wide service bays stay open. `storage.py` builds empty cases,
  compartments and drawers for the original 66 inspection targets.
  Each of the 32 lockers and six galley compartments opens separately.
  `fittings.py` groups the moving meshes with their hardware and converts
  hinge axes, travel distances and leaf boxes to Unity coordinates.
- The shared player handles movement, interaction and sound. The empty tour has
  no characters or pickups. Job.json adds patrols and inventory to jobs only.

## Rebuild from the alpha worktree root

Use Studio's Blender 5.2 LTS wrapper. It starts background Blender with two
threads and manages shared slots. Run the wrapper in the airport study via a
subshell. All file outputs stay in this worktree.

```sh
studio="$HOME/projects/Rob and Repeat Studio"
study="$studio/studies/airport"
src="$PWD/ArtSource/AlphaLevels/airport"
airport_blender() (
    cd "$study" || exit 1
    "$studio/tools/blender" --factory-startup --disable-autoexec --python-exit-code 1 "$@"
)
airport_blender -P "$src/airport.py"
```

The shared `../alpha_export.py` writes `World.fbx` and `Layout.json` under
`Assets/Resources/AlphaLevels/airport/`. The lead owns the Unity metadata and in-game
menu preview. The ordinary export preserves the editable scene.

To reconstruct the local blend **from scratch**, use the command below in
place of the ordinary export. This overwrites local edits to the blend. It reads
`Kitefin-Cay.blend` and `game/field.js` in the approved Studio study and never
executes its builder or browser code.

```sh
airport_blender -P "$src/airport.py" -- prepare
```

## Verify

```sh
python3 -B "$src/check.py"
airport_blender -P "$src/airport.py" -- check
```

The first check tests supports and clearance along 20 walks, spawn and
16 view poses. A 10 cm grid checks connectivity from spawn through all
32 marked passages with 75 cm clear width. It checks the open centre of
each door, both approaches, all 125 controls and the 66 inspection targets.
Door boxes rotate or slide into the open pose. Check both landing areas,
panel symmetry, the length of each pocket and the backs of eight locker
banks. Flood the three private rooms again with their doors closed to
detect a walkable path through a gap in the wall.
The waterfront check tests the full perimeter at the edges of the exported
boxes and checks both lanes and the turning space against the connected grid.
`Pier to mooring` and `Pier return` follow the centreline. `Pier door to dock`
walks out and back on different sides through the galley door.

The Blender check verifies that the saved layout matches the source and
probes body and head clearance along routes and through doors. It then
reimports the FBX in an empty background scene, compares all 14 planks and
the promenade to their collision heights within 1 mm, and checks the wall
on both sides of the opening. For a local eye-height render, use the
`Cedar pier` view with the render command below.
The lead verifies real controller movement, focus selection and map switching
in isolated Unity Play Mode.

## Regenerate the plan

The overhead render uses an orthographic 120 m frame at 25 pixels per metre.
`plan.py` uses the existing game fonts and `rsvg-convert` from librsvg for
the labels. No network or global font installation is needed.

```sh
airport_blender "$src/Kitefin-Cay.blend" -P "$src/render.py" -- plan
python3 -B "$src/plan.py" && rm "$src/.cutaway.png"
```

To examine the cabin views separately, pass `"Sunfish cabin" "Skimmer cabin"`
instead of `plan`. These optional reference JPEGs are local to this source folder.
