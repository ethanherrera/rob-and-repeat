# Copperlark at rest

[ROB-112](https://linear.app/rob-and-repeat/issue/ROB-112/unity-alpha-train-copperlark) brings the approved Studio train into the alpha explorer. The [floor plan](../../FloorPlans/AlphaTrain.png) marks the walking routes, doors, ladder pairs and 20 inspection points.

Start at Bellwick facing Dining. Walk aft to Observation or forward through the three Sleeper cabins, Parlor, Baggage and the E-17 service aisle. Blue 7 sits by the Parlor window. Bellwick spans two platform bays, followed by Pine Arch, Glasswater and Crown Pass. Five open doors connect the train to the continuous platform. Each stairway ends at a guarded landing.

Each coach has a ladder to the roof. Four bridges connect the five coach roofs. The striped stop before the engine fan deck is intentional. Reach the cab through Baggage. The train stays parked. All cases, racks, drawers, cupboards and parcel stands are fixed scenery with read-only descriptions. There are no people, pickups, inventory, audio triggers or career save changes.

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

`Copperlark.blend` is the parked source. Its `Measured geometry.json` text block holds the measured coach, hatch, cabin and obstacle positions. Keep these anchors and the matching geometry in `walkthrough.py` aligned when moving features. The script passes every mesh, text object and curve to the shared `../alpha_export.py`. It writes only `Assets/AlphaLevels/train/World.fbx` and `Layout.json`. Unity metadata and the menu capture belong to the shared integration.

The layout uses metres and maps Blender (X, Y, Z) to Unity (X, Z, Y). The deck is at 0.01 m and the catwalk at 3.006 m. Feet start 3 cm above support. The checker samples routes at most 4 cm apart, validates footing, stairs and clearance for the 0.28 m radius and 1.8 m height, and checks connectivity, sight lines, inspection range and return trips. Expect 254 boxes, 20 walks, 10 links, 20 inspections and 11 views plus spawn. The integration lead runs the Play Mode checks.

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
