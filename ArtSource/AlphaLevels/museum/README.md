# Vesper on the Quay

[ROB-114](https://linear.app/rob-and-repeat/issue/ROB-114/unity-alpha-museum-vesper-on-the-quay) brings the revised **Opening night** museum to the local exploration alpha. The [floor plan](../../FloorPlans/AlphaMuseum.png) marks the 40 openings and original inspection surfaces. [Cutaway](Cutaway.jpg) and [Meridian Hall](Meridian.jpg) are Blender renders from the [editable scene](Vesper%20on%20the%20Quay.blend). The shared alpha uses its own lighting.

Start at South Wharf facing the Eclipse Engine. Soundings and the coral chapel are west. The Glasshouse and orchid room are east. Go around the clock to the conservation walk or enter Receiving from the west quay. A viewing window faces the metals bench. The lab entrance is farther west. The staff kitchen connects the labs, the curator’s office and the registry.

The 63.4 × 41.4 m quay and all 23 rooms share one floor. The museum covers 1,402.5 m². Paired pocket doors start closed in all 40 openings, including the four exterior entrances. The three boats sit beyond the seawall. No travel links or keys are needed. The 47 original inspection points keep their order. [ROB-116](https://linear.app/rob-and-repeat/issue/ROB-116/open-doors-and-containers-in-the-five-alpha-maps-and-simplify) replaces 42 of them with working storage. The five coral displays remain read-only. In total the player can open and close 40 pairs of doors and 157 storage fixtures. All storage is empty. The tour has no people, raid logic, audio overrides, career state or save writes.

## Rebuild from the local scene

Use the Studio Blender wrapper with Blender 5.2 LTS. Run this block in the alpha checkout. Only the wrapper subprocess uses the Studio study directory for admission control. Source, outputs and temporary work stay in the alpha checkout.

```sh
cd "/Users/ethan/projects/rob-and-repeat-alpha"
museum="$PWD/ArtSource/AlphaLevels/museum"
study="$HOME/projects/Rob and Repeat Studio/studies/museum"
wrapper="$HOME/projects/Rob and Repeat Studio/tools/blender"
mkdir -p "$museum/.work"
df -h . "$museum/.work"
memory_pressure -Q
museum_blender() (
  export PYTHONDONTWRITEBYTECODE=1 TMPDIR="$museum/.work"
  cd "$study" || exit 1
  "$wrapper" --factory-startup -t 2 --python-exit-code 1 -P "$museum/vesper.py" "$@"
)
museum_blender
museum_blender -- --check
```

The first call writes only `Assets/AlphaLevels/museum/World.fbx` and `Layout.json` through the shared exporter. The second reopens the source, compares its generated layout with the on-disk JSON and checks the fixture kits. It then reimports the FBX into an empty Blender scene to check the exported shapes and materials. The lead manages the menu preview, Unity metadata and Play Mode runs.

The first command also runs `museum_motion.py` in memory after realizing the linked fixtures. It fits the doors to the architraves, builds empty interiors, separates the moving hardware and strips the old wayfinding. The south façade keeps its VESPER marquee. Room labels, floor markers and empty sign panels are removed from the export. The two reserve boxes behind the preparation crate stay fixed to avoid pulling through the crate. The original Blender scene, plan and source renders show the approved base layout before this export pass.

To rebuild the base renders and annotated plan, use the same shell with Node and `rsvg-convert` available. The plan uses the game’s Barlow fonts and macOS Georgia.

```sh
museum_blender -- --render world clock plate
node "$museum/floor_plan.mjs"
```

The working plate, survey copy and font cache live under `.work/`. Remove these disposable files once generation has finished. Keep the two renders, scene, scripts and floor plan.

## Editing

The source contains the original Studio mesh collections, cameras and packed Barlow font. Enable collections 05 and 06 for full-height walls and roofs. For the plate or cutaway, hide 05 and 06 and enable 04 and 10. Repeated exhibit cases and furniture remain linked inside the file. The export realizes nested instances in memory. The text block `Museum survey.json` records the authored room polygons, openings, wall runs and fixture locations. Update it alongside geometry. Coordinates run east and north in metres. The layout maps north to Unity +Z and height to +Y.

**To rebuild from Studio**, save any local edits you need first. The following command replaces the local scene. Run `museum_blender -- --studio "$study"`. This reads `Vesper on the Quay.blend` and the first plan in `heist/venue.js`. It removes the cast, loose stock, sample rings, coins and optional gates and faces the east-wall lockers, key cabinet and indicator into their rooms. It retains the glass, mounts, fixed displays, workbenches and the rest of the building. When a diagonal boundary passes through a tile corner, the conversion welds coincident vertices and checks each mosaic’s area, winding and material assignments. This keeps Unity from dropping the clipped tiles in Soundings, Coral chapel and the Glasshouse. Regenerate both renders and the plan after a layout change.

## Verification

The script compares the 131 wall spans, 40 openings and 101 furniture placements against the Blender scene. The layout check verifies room ceiling coverage and the closed door spans, then slides each leaf into its pocket. It checks 80 door approaches and every storage control. It floods a 10 cm grid from the wharf, checks the seawall, finds a straight 75 cm passage at each doorway, and tests an eye-level approach to every inspection. It checks the spawn, seven camera poses and six connected walks totalling 153.7 m against the oriented boxes. The paths include the gallery forks, the loading door and the laboratory route through to the registry. The player radius is 28 cm and the nominal eye height is 1.62 m. The flat collision slab spans the shallow paving, rugs and inlaid thresholds.

The FBX check casts down from head height every 15 cm or less along each walk, both on the centreline and 28 cm either side. It also checks the spawn and views, for 3,302 probes in total. It verifies the 245 moving node names, closed door dimensions, palette UVs and transparent glass. Each action must be within 13 cm of its moving mesh. Each original inspection anchor must lie within 16 cm of a surface. These checks complement the lead’s Unity Play Mode walks and first-person captures.
