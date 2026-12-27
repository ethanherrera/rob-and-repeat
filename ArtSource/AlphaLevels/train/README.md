# Copperlark at rest

[ROB-112](https://linear.app/rob-and-repeat/issue/ROB-112/unity-alpha-train-copperlark) brings the approved Studio train into the alpha explorer. [ROB-116](https://linear.app/rob-and-repeat/issue/ROB-116/open-doors-and-containers-in-the-five-alpha-maps-and-simplify) adds working doors and empty storage. The [floor plan](../../FloorPlans/AlphaTrain.png) shows the passage doors open and marks the [ROB-119](https://linear.app/rob-and-repeat/issue/ROB-119/give-every-copperlark-seat-row-usable-crouch-space-and-cover) crouch spots with blue shields. The markings appear only on the plan.

Start at Bellwick facing Dining. Walk aft to Observation or forward through the three Sleeper cabins, Parlor, Baggage and the E-17 service aisle. Blue 7 sits by the Parlor window. Bellwick spans two platform bays, followed by Pine Arch, Glasswater and Crown Pass. Five sliding boarding doors connect the train to the continuous platform. All 13 passage doors start closed and work from either side. The five paired gangway doors use `autoClose` for [ROB-122](https://linear.app/rob-and-repeat/issue/ROB-122/close-powered-alpha-doors-after-the-visitor-passes). The boarding doors and three cabin sliders stay where the visitor leaves them. Each stairway ends at a guarded landing.

Each coach has a ladder to the roof. Four bridges connect the five coach roofs. The striped stop before the engine fan deck is intentional. Reach the cab through Baggage. The train stays parked. Open the cases, duffle, parcels and pantry doors, or pull out the two berth drawers and the central valise on each rack. The remaining strapped luggage stays fixed. The shared explorer handles movement, prompts, sounds and reset. There are no people, pickups, inventory or career save changes.

## Seating and clearance

Enter each bay from the aisle. The 28 walks named `Cover …` end between seats or adjacent backs. There are five in Observation, twelve in Dining, one in the Sleeper day suite and ten in Parlor. Open the first cabin door to reach the day suite. The last dining approach begins 12 cm toward the window to clear the open pantry.

`seating.py` reshapes the Studio upholstery and dining tables in memory. The same row positions drive the furniture, collision boxes and approach points. Keep at least 0.75 m of clear width along each approach. From the final point, check along Unity +X toward the engine and −X toward Observation, holding Z constant. A level 1.20 m ray should hit a `Seat back` within 1.4 m in either direction. The brass cap reaches Y = 1.45 m. At 1.62 m the sight line should pass above it.

For the Sleeper landings, check both sides 85 cm from each open doorway with storage shut. The narrower berths leave room in cabins 2 and 3. The shortened third cabin screen, its partition and the silk trunk move together during fitting to leave room by the gangway. Check the drawer pulls and the open trunk lid against nearby furniture.

## Export from the editable scene

Run these commands from the alpha checkout root. The Studio wrapper runs Blender in the background with two threads and serializes access to the train study. Only the wrapper subprocess changes directory.

```sh
src="$PWD/ArtSource/AlphaLevels/train"
studio="$HOME/projects/Rob and Repeat Studio"
study="$studio/studies/train"
export PYTHONDONTWRITEBYTECODE=1
copperlark_blender() (
    cd "$study" && "$studio/tools/blender" --python-exit-code 1 "$@"
)

copperlark_blender -P "$src/walkthrough.py"
python3 -B "$src/check.py"
```

`Copperlark.blend` is the parked source. Its `Measured geometry.json` text block holds the measured coach, hatch, cabin and obstacle positions. Keep these anchors and the matching geometry in `walkthrough.py` aligned when moving features. Before export, `fittings.py` works on an in-memory copy. It fits the doors, hollows the storage, separates the moving parts, trims overlapping surfaces and removes obsolete lettering. It uses the Studio font `fonts/Barlow-SemiBold.ttf` for station boards and the locomotive plate. The script passes the static meshes and 50 named moving parts to the shared `../alpha_export.py`. It writes only `Assets/Resources/AlphaLevels/train/World.fbx` and `Layout.json`. Unity metadata and the menu capture belong to the shared integration.

The layout uses metres and maps Blender (X, Y, Z) to Unity (X, Z, Y). The deck is at 0.01 m and the catwalk at 3.006 m. Feet start 3 cm above support. The checker samples routes at most 4 cm apart, validates footing, stairs and clearance for the 0.28 m radius and 1.8 m height, and checks connectivity, sight lines, inspection range and return trips. It also checks that closed leaves block a route, open leaves clear it, and the handles work from both sides. Expect 408 static boxes including 38 seat backs, 13 doors, 26 storage actions, 48 walks, 10 links and 11 views plus spawn. Keep the 20 source inspections in order because actions refer to them by one-based index. The integration lead runs the Play Mode checks.

## Review the fittings

Use the same shell function to reproduce specific eye-level views. Omit the names after `review` for every open and closed angle. These renders stay in `.stills/` and can be discarded after review.

```sh
copperlark_blender -P "$src/render.py" -- review Boardclosed Boardopen Berthclosed Berthopen Blue7closed Blue7open
copperlark_blender -P "$src/render.py" -- review BoothAisleclosed BoothLowclosed BoothHighclosed BetweenLowclosed BetweenHighclosed
copperlark_blender -P "$src/render.py" -- review LoungeAisleclosed VelvetAisleclosed SuiteAisleopen Bedopen
```

## Recreate the plan

Use Python with Pillow and the Barlow fonts already in Studio. These commands render the roof, cutaway and Blue 7 inset from the saved scene, then annotate them using the exported layout.

```sh
copperlark_blender -P "$src/render.py" -- plan
copperlark_blender -P "$src/render.py" -- Blue7
python3 -B "$src/plan.py"
```

Review `ArtSource/FloorPlans/AlphaTrain.png`. The intermediate PNGs in `train/.stills/` are disposable. Run `render.py` with no view arguments to review all 11 poses in Blender.

## Refresh from Studio only when needed

`copperlark_blender -P "$src/prepare.py"` **replaces the local editable scene**. Preserve any direct edits first. This optional step reads the approved study’s `Copperlark.blend` and `assets/layout.js`, freezes the train at its first frame, removes actors and loose items, joins the platform bays, opens the sliders, adds sills and landings, and clears the cab sight line. Run the export, checks and plan steps again after a refresh. The Studio files stay untouched. The study evolves independently. Use the parked scene supplied here for an exact visual match to this export. A newer study may bring in additional details such as coach names on the roof.
