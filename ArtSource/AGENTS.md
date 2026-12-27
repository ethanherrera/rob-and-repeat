# Store models

Use Blender LTS with its bundled Python. Run `blender -b -t 2 -P ArtSource/store.py`
from the repository root. Keep sources here, export only the FBX to Resources,
and preserve its Unity metadata. No external assets or credentials are needed.
Check dimensions, drawer travel, collision and colors in the Prototype scene.

## In-world signs and lettering

Treat each sign as something a particular person would commission, install and read. Start with no text. Let architecture, lighting, props and sightlines identify the space. Keep map annotations, directions for a heist and reviewer captions in the plan or review tool.

- Use references from the same kind of building. Identify who needs the information, where they would look and how far away they would read it. Place a direction sign on a real support at a decision point, a small room number by the latch or a rating plate on the equipment. Leave ordinary rooms unlabelled. A departure board, a cabin plaque and a shipping stencil have different typography, size and materials.
- Avoid decorative word pairs such as “Tide / Pulse”, generic title and subtitle pairs, a name over every opening, giant numbers on beds or furniture, and floor headings like “FREIGHT” across a whole room. Floor paint needs an actual operational purpose. Keep genuine safety signs, addresses, bay IDs and functional controls where the real facility would need them.
- Choose letterforms for the actual maker and fabrication method. Reserve the game display face for interface elements. Avoid a universal cartoon typeface, stretching a label to fill a wall and enlarging text to make an overhead screenshot readable. Check physical letter height, fixing, backing, lighting, contrast and clearance at eye level. Remove obsolete panels, shadows and mounts with the lettering.
- Review every visible word and numeral from both approaches at walking speed. Check for floating type, reversed faces, repeated filler, impossible placement, z-fighting and the same slogan across unrelated sites. Prefer removing unnecessary copy over rewriting it. Verify the route is still legible without labels.
- When Ethan flags a recurring art problem, add the concrete example, the real-world alternative and a check to this guide. Apply it to the current map and check nearby assets that use the same generator.

## Working fixtures

Follow the closest existing asset and its movement. Keep the two canvas edges
and brass pull of a duffle available for the zip animation. Never hinge the
entire top like a chest. Export glazing separately from opaque frames using
the shared glass swatch. Verify individual panes can break without removing
the frame, the door handle or the collision that protects the player.
Check every entrance in both directions at standing height after decoration.
Include lightboxes, signs and inset panels in the clearance pass along with art.

## Level floor plans

For each new level, keep the approved annotated overhead PNG in
`ArtSource/FloorPlans/<LevelId>.png` alongside the model source. Update it when
the layout changes. Include the entrance, room names, connections, dimensions,
loot locations and initial NPC positions. Check the plan against the playable
building in Unity. Keep these source assets out of Resources unless a screen
actually uses them.

Rebuild 8/12 Market with `blender -b -t 2 -P ArtSource/eight_twelve.py`.
The office, safe, actors and cameras are placed at runtime. The checkout parts
and street exit share Corner Shop's source geometry and runtime setup.

## Room library

Use the existing room size types and retain each branch's authored layout.
Pair each room model with a Unity TextAsset in Assets/Resources/Rooms named
<id>.room.json. RoomDefinition defines accepted dimensions in metres. X is
right and Z is into the room. The origin is at the centre of the front edge,
except the centre-pivot garage and CornerSales. The front field records that
offset. Do not resize meshes to fit. Office dimensions include the side and
rear walls around 3.6 m square clear space. Both office variants use the same
threshold, with a 10 cm jamb. The large safe stays on the floor.

Keep openings, solids, interaction points and customer stops local. Each shared
wall belongs to one module. The hall owns the sales-to-hall wall. Restroom owns
the divider beside Janitor. The office owns its doorway. The site owns the
street, markers and moving till parts. Garage scene colliders and moving office
parts retain their authored bindings. Room assembly uses matching opening roles,
widths and fixed offsets. Keep 0.8 m clear at the threshold and at least 0.9 m
of clear width. Leave at least 0.28 m on either side of customer route lines.

Re-export the corresponding shop with its Blender script after geometry edits.
room_export.py writes the room FBXs and the remaining site separately. Preserve
all GUIDs. Run make test-edit and make test-play, check the assembled models
against the approved plans and verify both sides of every connection.

## Inventory items

Deliver the world model and a transparent inventory thumbnail together for every
item a player can carry. Follow Assets/AGENTS.md for variants, export locations
and UI checks. Preserve the editable source for both.

JewelryLoot.wav is the hold-E jewelry collection loop. In the jewelry gameplay
pass, play one source at the target during active collection. Stop on release,
interruption, lost focus, invalid target, full inventory or completion.

JewelryDrop.wav is the shared jewelry drop one-shot. Play it once at the new
world object's position after a successful inventory drop. Skip internal moves,
stash transfers, discards, rejected drops and restored items.


## Specialized bags

Run `blender -b -t 3 --python-exit-code 1 -P ArtSource/bags.py` from the project
root to regenerate the five additional FBXs and matching transparent thumbnails.
The compact duffle keeps its original art. Match model extents in X, Y, Z order
to the drop collider size in Assets/Resources/Loot/Bags.json. Verify the
storefront, both inventory grids and physical drops in Play Mode.

## Player cover

Plan solid cover near primary loot and along the exit route of each robbery
level. Mark usable faces on new or revised overhead plans. Leave a clear player
approach on the protected side and check access from a second direction.
Prefer solid counters near 1.09 m with room to stand and peek. For displays
measure the permanent plinth separately from breakable glass. Keep collision
and visible heights aligned. Mark the base with `"cover": true` in the room
solid or collision part (for example `{"path": "Desk", "cover": true}`).
For generated rooms set the flag in the generator and check the exported JSON.
Follow Assets/AGENTS.md for the C-key and shot
tests before accepting a layout.

Keep freestanding aisle shelves, endcaps, counters and display cases low enough
for standing cop vision and upper-body shots from both sides. Include stock,
signs and intact glass when checking the top against the 1.46 m muzzle.
Use 1.25 m for stocked aisles and read the height from the sales room JSON
when generating the mesh. Mark those shelves for both browsing and cover.
Full-height wall fixtures and separate equipment can still block sight.

## Blender mockups

Build mockups in Blender with existing project models, materials, fonts and
construction helpers. Append the actual room and prop assets at authored scale.
A render used as a style reference alone does not count as asset reuse. Model
missing fixtures in the same style. Preserve the originals and keep previews
separate from Unity exports. Follow the [mockup approval rule](../AGENTS.md#mockups-and-ui-copy)
and its task-specific exceptions before production or export. Deliver an
editable .blend and inspected renders, including a cutaway and a player-height
view for interiors. Identify reused assets, new geometry and untested gameplay.
Only use a generated illustration or canvas substitute on explicit request.

## Asset consistency

Before modeling a familiar item, check the existing gameplay mesh, materials
and inventory icon. Reuse those assets at their authored scale in previews
and in-game. Fit the surrounding furniture to the item. Keep repeated
fixtures linked to one source and model new variants only for intentional
differences in appearance or function.
