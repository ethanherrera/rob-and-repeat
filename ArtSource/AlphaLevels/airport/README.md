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
promenade. The offshore strip, boat and distant islands remain scenery.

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
  `fittings.py` groups the moving meshes with their hardware and converts
  hinge axes, travel distances and leaf boxes to Unity coordinates.
- The shared player handles movement, interaction and sound. The airport has
  no characters, loose loot, pickups, inventory, statistics or career state.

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
`Assets/AlphaLevels/airport/`. The lead owns the Unity metadata and in-game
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

The first check tests supports and clearance along 17 walks, spawn and
15 view poses. A 10 cm grid checks connectivity from spawn through all
32 marked passages with 75 cm clear width. It checks the open centre of
each door, both approaches, all 97 controls and the 66 inspection targets.
Door boxes rotate or slide into the open pose. Check both landing areas,
panel symmetry, the length of each pocket and the backs of eight locker
banks. Flood the three private rooms again with their doors closed to
detect a walkable path through a gap in the wall.
The Blender check also verifies that the saved layout matches the source
and probes visible body and head clearance along routes and through doors.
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
