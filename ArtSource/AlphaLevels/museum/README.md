# Vesper on the Quay

[Floor plan](../../FloorPlans/AlphaMuseum.png) · [Cutaway](Cutaway.jpg) · [Meridian Hall](Meridian.jpg) · [Editable Blender scene](Vesper%20on%20the%20Quay.blend)

Start at South Wharf facing the Eclipse Engine. Soundings and the coral chapel are west. The Glasshouse and orchid room are east. Follow the west aisle around the clock to Conservation, or enter Receiving directly from the quay. The viewing window faces the metals bench. The staff kitchen connects the labs, curator’s office and registry.

The 63.4 × 41.4 m quay and all 23 rooms share one floor. The museum covers 1,402.5 m². This tour has no people, collectible items, inventories, travel links or save writes. Common interaction audio and visit resets come from the alpha player.

## Doors and exhibits

[ROB-114](https://linear.app/rob-and-repeat/issue/ROB-114/unity-alpha-museum-vesper-on-the-quay) established the approved opening-night layout. [ROB-116](https://linear.app/rob-and-repeat/issue/ROB-116/open-doors-and-containers-in-the-five-alpha-maps-and-simplify) added working doors and empty storage. The 47 inspection records retain their original order. Working storage replaces 42 of them. Five coral displays remain read-only.

[ROB-121](https://linear.app/rob-and-repeat/issue/ROB-121/museum-alpha-has-misplaced-partitions-mismatched-doors-and-obstructed) refits the room bays, furnishings and art. The 40 openings have 35 paired sliders and five single doors swinging into private rooms. All four Loading doors use 1.50 m bays, 2.34 m heads and equal 0.674 × 2.285 m leaves. The adjacent east openings at Receiving are centred on the 3 m and 4 m bays. The two powered vestibule pairs, Portal1 and Portal3, are the only doors marked for automatic closing under [ROB-122](https://linear.app/rob-and-repeat/issue/ROB-122). All doors start closed.

The 159 storage controls include all 56 archive trays. Moving the preparation crate freed the two former reserve sleeves. The Collections case sits on a shallow plinth against the east wall. Its two short doors open away from the centre pull. The floor plan marks fixture locations, checked routes, private door swings and powered entrances. Those annotations stay off the museum floor.

## Reproduce the export

Use Blender 5.2 LTS through the Studio wrapper. Start in the alpha checkout. Only the wrapper subprocess uses the study directory for admission control. The editable scene is local and self-contained.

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
  "$wrapper" --factory-startup -t 2 --python-exit-code 1 "$@"
)
museum_blender -P "$museum/vesper.py"
museum_blender -P "$museum/vesper.py" -- --check
```

The first call writes only `Assets/Resources/AlphaLevels/museum/World.fbx` and `Layout.json` through the common exporter. For a read-only check of an existing payload, use only the second call. The lead manages Unity tests, metadata, menu captures and builds.

The scene keeps linked furniture kits, cameras and packed fonts. The text block `Museum survey.json` contains the room polygons, openings, wall runs and fixture positions. Update it alongside geometry. Plan coordinates run east and north in metres. North becomes Unity +Z and height becomes +Y. Collections 05 and 06 show the full building. For the section plate, hide those collections and enable 04 and 10.

`museum_rooms.py` holds the original study conversion, wall bays and furniture placement. The local scene already contains that refit. `museum_layout.py` defines collision, views, routes and inspection order. `museum_motion.py` realizes the linked kits in memory, fits the joints, strips unused signs and markers, and builds the moving panels, drawers, hardware and empty interiors. The south façade keeps the VESPER marquee.

To reconstruct the source from the original read-only study, first preserve any local scene edits. The optional command below replaces the local scene and regenerates both runtime files. It reads the opening-night study and venue survey, removes people and loose stock, welds repeated mosaic vertices and applies the museum refit.

```sh
museum_blender -P "$museum/vesper.py" -- --studio "$study"
```

## Review from player height

```sh
museum_blender -P "$museum/museum_review.py" --
museum_blender -P "$museum/museum_review.py" -- --open
museum_blender -P "$museum/museum_review.py" -- --open 7 8 9 10 11 15 31
```

These commands read the exported FBX and layout. The first two render all 34 views to `.work/closed` and `.work/open`. The last renders a subset. Workbench uses the exported palette UVs and displays glass as solid cyan. Check transparency, lighting, moving-camera flicker, focus and input in the lead’s Unity pass.

| Zero-based view | What to inspect |
| --- | --- |
| 0–3, 6, 26, 27, 33 | Quay entrances, main exhibits, vestibule tracks and ticket desk |
| 4, 32 | Conservation in both directions, window and room-side finishes |
| 7, 8, 15, 30 | Loading pairs, prints, benches and Soundings wall studies |
| 9, 10, 23, 31 | Chart drawers, north side of Meridian Hall and Small clocks |
| 11, 16 | Collections latch and the approach from the room entrance |
| 12–14, 28, 29 | Shop, café, cloakroom and restroom door swings |
| 5, 17–22 | Lab worktops, archive trays, kitchen, offices and registry |
| 24, 25 | Orchid room and coral chapel |

View 11, **Collections latch**, faces the **Travel case** mechanism from feet at (−7.48, 0.03, 16.50), yaw 90°, pitch 22° down. Open and close from the same stance. Inspection 30 owns the mechanism.

## Rebuild the plan and source renders

```sh
museum_blender -P "$museum/vesper.py" -- --render clock plate world
node "$museum/floor_plan.mjs"
```

Node and `rsvg-convert` typeset the orthographic plate with the game’s Barlow fonts and macOS Georgia. The floor plan checks each drawn door centre against its exported leaves. Keep the two renders, plan, source scene and scripts. The review frames, plate, survey copy and font cache in `.work/` are disposable after inspection.

## Readback checks

The source audit checks the 128 wall spans, 40 thresholds, header widths and separation, 101 furniture instances, opposing wall finishes and 12 supported frames. `check_walks.py` checks ceiling coverage, paired sizes, the five swing directions and full containment of all 70 sliding leaves in their wall pockets. It floods a 10 cm grid from the wharf and verifies all rooms, 34 views and six connected routes totalling 154.3 m. The landing test reserves a straight 75 cm channel through each centreline.

The FBX check verifies palette UVs, 243 moving nodes and door dimensions. It samples floor and headroom along the centre and both edges of the walks, at intervals up to 15 cm, for 3,341 probes including views and spawn. Each action must have moving hardware within 13 cm and each inspection a visible surface within 16 cm.

`museum_review.py` sweeps the imported storage bounds in steps up to 5° and checks both sides of all 40 landings. It reruns route clearance with all storage open, finds a connected standing position in front of each control and casts from eye height toward the closed hardware. It also checks the direct Collections stance before and after the 3 cm placement drop.
