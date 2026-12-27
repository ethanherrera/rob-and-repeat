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
adds 19 passage doors and 28 storage interactions. Press E to open or close a
door, lift a lid or pull out a drawer. Lift doors start open because a car
waits at each landing. The linen cart, key cubbies and towel shelves remain
open for inspection. The pool is a landmark with a walkable surround.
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
original study model or browser data. Keep metres unchanged. When moving a
fixture, update the plan solids in the text block and any hand-authored
interaction, view and route in `layout.py`.

For each export, `fixtures.py` adapts the packed scene in memory. It splits
moving parts from the fixed furniture, cuts recesses, closes the doors and
registers their travel and collision. It also separates stair and balcony
finishes, clears the rooftop cabinet from the stair pier, and keeps only
the marquee and lift button labels. The master and overhead plan retain
the original static arrangement. To check the adaptation without replacing
the Unity assets, append `-- --check` to the local master export command.

The common `../alpha_export.py` writes `World.fbx` and `Layout.json` under
`Assets/AlphaLevels/hotel/`. The project lead manages the Unity preview,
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
directory. Route lines and numbered fixture pins come from the exported JSON.

```sh
maravelle_blender "$hotel/Maravelle.blend" -P "$hotel/render.py"
"$paint_python" -B "$hotel/plan.py"
```

For one floor, append `-- 1` to the render command, substituting 0 to 3 as
needed. All four plates are required to regenerate the PNG. For optional
eye-level Blender checks, append `-- eyes 1 3 6 7 9` instead. Temporary frames
go in `.plates/` next to the script. Remove the generated frames after review.
Leave the annotated PNG outside Unity.

## Verify

`check.py` samples all 22 walks at intervals up to 3.5 cm. It checks support,
headroom, clearance, the spawn, 10 review cameras and all 12 lift arrivals.
It also floods each floor from the crossing or lift on a 5 cm grid, reserving
75 cm of passage. It checks the 69 moving nodes, both approaches to all 19
doors and access to every action, inspection and lift key. The 3D walks
include the six ramps and three landings with all 28 door leaves parked.

The offline checks approximate clearance. Use the lead's isolated Unity
`AlphaLevelTests` for CharacterController travel, line of sight, E selection,
lift arrivals and level switching. Review the street approach, lift labels,
both newly opened bedside routes, the penthouse safe and pool loop at player
height. The shared input test includes a gamepad ride in the hotel.
