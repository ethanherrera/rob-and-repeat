# The Maravelle

[ROB-111](https://linear.app/rob-and-repeat/issue/ROB-111/unity-alpha-hotel-maravelle)
adapts the approved [Studio hotel](https://linear.app/rob-and-repeat/issue/ROB-99/luxury-hotel-playable-top-down-map-and-blender-asset-kit)
for the exploration alpha. The [floor plan](../../FloorPlans/AlphaHotel.png)
shows both street entrances, the two routes between floors and every inspection.

## Explore

Start on the crossing. The red carpet leads to reception, the luggage trolley
and the glass lift. Enter the cab, face a destination button and press E to
arrive facing out. Each of the four stops has a direct connection to the other
three. The green carpet leads to housekeeping and the service stair. Walk up
the left flight, turn on the landing and come back along the right flight.
The reverse path leads down. The stairs require no button press.

| Floor | Height | Spaces |
| --- | ---: | --- |
| G | 0 m | Waterfront promenade, lobby, reception, porter, coat check and housekeeping |
| 1 | 3.6 m | Palm 101, Hibiscus 102, Blue 103, laundry and reading lounge |
| P | 7.2 m | Library, bedroom, safe, pantry, spa and private lounge |
| R | 10.8 m | Cabana, towels, sun deck and the path around all four sides of the pool |

[ROB-116](https://linear.app/rob-and-repeat/issue/ROB-116/open-doors-and-containers-in-the-five-alpha-maps-and-simplify)
adds 19 passage doors and 35 storage interactions, including both drawers of each nightstand. Press E to open or close a
door, lift a lid or pull out a drawer. Lift doors start open because a car
waits at each landing. The linen cart, key cubbies and towel shelves remain
open for inspection. The pool is a landmark with a walkable surround.

[ROB-118](https://linear.app/rob-and-repeat/issue/ROB-118/use-hinged-doors-in-the-maravelle-hotel-alpha)
gives seven openings a single hinged door and seven a pair. The three guest
doors swing into their rooms. The adjoining door opens into Palm 101. The
service pair swings out under the awning. Only the main entrance and the
four lift stops slide. Those five openings use `autoClose` for
[ROB-122](https://linear.app/rob-and-repeat/issue/ROB-122/close-powered-alpha-doors-after-the-visitor-passes).
The four lifts also use `startOpen`. The visitor controls the timing and
threshold checks. Manual doors and storage stay where the visitor leaves them.

This map contains no people, separate loot items, pickups, inventory, mission,
save state or audio logic. Movement and interaction belong to the shared
visitor. The map has no package, account or credential requirements.

## Rebuild

Run these commands from the alpha worktree. The Studio wrapper changes into
the hotel study in a subshell for queue admission. It supplies background mode
and two CPU threads. It reads Studio files and puts the generated assets in
the alpha worktree. Check free space and memory before running it.

```sh
cd "$HOME/projects/rob-and-repeat-alpha"
hotel="$PWD/ArtSource/AlphaLevels/hotel"
study="$HOME/projects/Rob and Repeat Studio/studies/hotel"
paint_python="$HOME/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/bin/python3"
df -h . "${TMPDIR:-/tmp}"
memory_pressure -Q
maravelle_blender() (
  cd "$study" || exit 1
  PYTHONDONTWRITEBYTECODE=1 VECLIB_MAXIMUM_THREADS=1 \
    "$study/../../tools/blender" --factory-startup --python-exit-code 1 "$@"
)
maravelle_blender "$hotel/Maravelle.blend" -P "$hotel/hotel.py"
python3 -B "$hotel/check.py"
```

The packed, editable `Maravelle.blend` includes the four floor collections,
the facade, the waterfront, linked room furniture, the original safe and
stand, packed Barlow lettering and the Blender text block
`Maravelle floor measurements.json`. Re-exporting it does not need the
original study model or browser data. Keep metres unchanged. Both the export
and the plan adapt this master in memory.

`placement.py` turns and moves the furniture before splitting the meshes.
Edit `PLACEMENTS` for alpha adjustments in degrees and metres east and north.
The script updates the corresponding solids, fits the palm crowns to their
surroundings, seats the remaining screen at the Room 103 shower and rebuilds
the ten cases around their original book spines. Recheck the interaction,
view and route positions in `layout.py` after moving a fixture.

`fixtures.py` cuts storage recesses and separates moving parts. The handing
table in `room_doors` selects the hinge and swing side in the local wall
axes. The hinged doors share a 2.193 m head and a 1.06 m interaction height.
Single leaves measure 1.056 m across, interior pairs use 713 mm per leaf and
the street service pair uses 968 mm per leaf. Keep the brass returns proud
of the dark backing on the jambs and lintels. The script also separates
stair and balcony finishes and keeps only the marquee and lift labels.

To run all pre-export checks without replacing the Unity assets, use

```sh
maravelle_blender "$hotel/Maravelle.blend" -P "$hotel/hotel.py" -- --check
```

The common `../alpha_export.py` writes `World.fbx` and `Layout.json` under
`Assets/Resources/AlphaLevels/hotel/`. The project lead manages the Unity preview,
metadata, isolated Play Mode runs and build. Preserve those files.

To reconstruct the editable master from Studio, run the following **only
when intentionally replacing the local master**. This reads the approved
`Maravelle.blend` and the measured floor records in `game/floors.js` from the
study. It also re-exports the two Unity assets.

```sh
maravelle_blender "$study/Maravelle.blend" -P "$hotel/hotel.py"
python3 -B "$hotel/check.py"
```

The conversion freezes the door pose at frame 41, removes the cast, loose
jewelry and wallet, and retains the two stationary service carts. It places
a linked copy of the cab at each landing and adds brass destination keys
using the hotel's own palette and lettering. It guards the space under
the ground-floor return flight. The guest trunks face the aisle. The Palm
trunk moves 22 cm west and the Hibiscus trunk 55 cm north to open the bedside
approaches. Three potted palms move slightly away from the pool corners.
The same offsets apply to collision and inspection positions.

## Update the plan

Use the same shell variables and wrapper. The plan uses the actual overhead
Blender renders. The lettering uses the Studio Barlow fonts and the existing
Python environment with Pillow. Set `MARAVELLE_FONTS` to override the font
directory. The cutaways show the open doors. The exported JSON supplies the
walks, swing arcs, 25 numbered fixtures and six additional storage markers.

```sh
maravelle_blender "$hotel/Maravelle.blend" -P "$hotel/render.py"
"$paint_python" -B "$hotel/plan.py"
```

For one floor, append `-- 1` to the render command, substituting 0 to 3 as
needed. All four plates are required to regenerate the PNG. For player-height
Blender views, append `-- eyes 5 10 11 12 13 14 15` instead. Add `open` after
`eyes` to park all passage doors. Temporary frames go in `.plates/` next to
the script. Remove the generated frames after review. Leave the annotated
PNG outside Unity.

## Verify

Before every export, `hotel.py` reads the front of each piece from its
Blender transform. `placement.check_placement` checks 137 footprints against
nearby solids and tests access on the usable side of desks, beds, cabinets,
bookcases and other furniture. Seats face their tables with knee space or look
into the bedroom or gallery. A blocked approach or a reversed seat fails the
export. Run the Blender command with `-- --check` to repeat this check.

`check.py` can also read the exported layout alone. It checks the 72 moving
nodes, both approaches to all 19 doors, frame alignment, automatic closing
flags and access to every action, inspection and lift key. It sweeps each of
the 21 hinged leaves in one-degree steps. All 31 door leaves park open for
the 22 walk tests, including six ramps and three landings. Samples at most
3.5 cm apart check support, headroom and clearance. A 5 cm grid reserves
75 cm of passage and checks connectivity to the spawn, 16 review cameras
and 12 lift arrivals.

For visual review, view 5 looks down the guest corridor. Views 10 and 11
face the west and south library shelves. Views 12 and 13 show the Room 103
shower screen and the clear approach to the suite desk. Views 14 and 15 show
the library and lobby seating groups.

The offline checks approximate clearance. Use the lead's isolated Unity
`AlphaLevelTests` for CharacterController travel, line of sight, E selection,
lift arrivals and level switching. Review the street approach, lift labels,
both newly opened bedside routes, the penthouse safe and pool loop at player
height. The shared input test includes a gamepad ride in the hotel.
