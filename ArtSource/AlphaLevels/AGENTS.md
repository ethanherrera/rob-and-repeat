# Career maps
All five exported maps are regular destinations alongside San Rosario. Keep people, loot and alarms out of the FBX. Use the shared job systems for their behavior, including police, Heat and settlement. Test floors, ramps and doors against the player and the responding patrols. Mark boundaries in the source, keep roof crews on the ground and test sprint jumps from the highest reachable edge.

Job.json owns cast, routes, gate indices, alarms, exits and stock. Match every action to the original Layout node and check the moving tray or lid against the measured rest point. Use the existing inventory catalog, shared prompts and person rigs. Keep opportunities available together, preserve an ungated exit and test the intended source of each credential. After changing a route, run the isolated job tests and refresh its development map with actual player-height captures. Keep proposals separate. See [the build and checks](../../runbooks/alpha-levels.md).

 Preserve approved architecture and recognizable physical containers and lootable fixtures. Doors, drawers and lids move during a visit and reset on restart. Keep all worthwhile spaces accessible. Don't add player or graphics code per map. Use the common player, physics and inspection service. No secrets or new packages.

Read [the world lettering guide](../AGENTS.md#in-world-signs-and-lettering) first. An annotated map is reviewer information. Never bake it onto the floor or attach a label to each room. Keep physical identification at believable size and inspect the final player height views.

## Geometry and export

In a map script, after preparing the Blender scene, use
    sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
    from alpha_export import export
    export('airport', objects, layout)
where objects is your explicit iterable of Blender objects (meshes, text or curves, regardless of visibility, final evaluated transforms in current view layer). Lead supplies alpha_export.py which bakes and combines geometry, preserves swatches and converts Blender WORLD (x,y,z) to Unity (x,z,y) automatically. Don't flip axes yourself unless needed to pose the art. Your layout must already be in Unity (x,z,y of Blender), metres. Y is up, yaw 0 faces +Z, yaw 90 faces +X. Capsule radius .28 height 1.8, step .18, eyes 1.62. Minimum clear width .75 m. Set feet just .03 above support. No auto collision. Author simple boxes aligned to the geometry, include floors, walls, large furniture, unobtrusive barriers to avoid falling through/out. Inspect across floors carefully. Use walkable slopes or paired links for climbs. Do not duplicate moving pieces in static boxes. A link moves the visitor directly to a clear landing when they use E nearby. An inspection gives a short read-only detail, no inventory. Keep inspection points close to visible surface and reachable, above floor. No debug props.

layout is a Python dict serialized as Layout.json alongside World.fbx in Assets/Resources/AlphaLevels/<slug> by the exporter. Example shape, all vectors are dicts, not arrays.
    v = lambda x,y,z: dict(x=x,y=y,z=z)
    layout = dict(spawn=v(0,.03,0), yaw=0, boxes=[
      dict(name="Floor",center=v(0,-.1,0),size=v(12,.2,9),yaw=0,pitch=0,roll=0)],
      links=[dict(label="Ride to roof",at=v(-2,1,1),to=v(2,8.03,1),yaw=90,radius=1.6)],
      inspections=[dict(label="Cabin locker",at=v(1,1,1),detail="A brass catch holds the numbered door shut.",radius=2)],
      views=[dict(name="Boarding",at=v(0,.03,0),yaw=0,pitch=0)],
      walks=[dict(name="Entry",points=[v(0,.03,0),v(0,.03,2)])])
Rotations optional, degrees, positive pitch looks down. Link at is handle height (~1m), to is feet. Radius measures from chest at feet +1m. Include at least 4 distinctive view poses, real several-step connected walk segments to prove key traversals, spawn to first feature and landings through spaces. Keep walks level or up ramps, no jumps, divide walks at links. Test for collision and support, no overlapping spawns.
Keep your own script, editable source and README with reconstruction instructions in ArtSource/AlphaLevels/<slug>/, annotated plan in ArtSource/FloorPlans/Alpha<TitlecaseSlug>.png. Run Blender background with -t 2 --python-exit-code 1 via the Studio tools/blender wrapper from your Studio study cwd, using absolute filenames. Source Studio scenes read only. Lead imports, generates metadata and verifies via Unity Play Mode and local Mac player. Do not run Unity jobs yourself.


## Doors and storage

Give each separately accessible locker and drawer its own moving part,
handle, stock and inventory. Doors that share one interior can move as a
pair. Check each handle at player height with adjacent leaves open and
closed. Check that cash is visible over the drawer lip before taking it.
Keep existing action indices stable when adding compartments. Check patrol
clearance with all storage shut and open, and check both arrival directions.

Use the shared exporter with `export(slug, objects, layout, moving=groups)`. Author the parts in their closed pose. In `groups`, map a unique alphanumeric node name to the Blender objects that move together, including the handle, trim and fasteners. Keep the cavity empty. The exporter excludes these objects from the static mesh, groups the rest by physical centre and writes face colours to the palette UVs. Check colour, glass and emission in Unity.

Each entry in `layout['actions']` uses a short noun in `label`, a physical handle position in `at`, a reach in metres in `radius`, a `kind` of `door`, `lid` or `drawer`, and a list of `parts`. Pass a one-based `inspection` when replacing a previous inspection. Keep the original inspection records in order. Mark `startOpen` only for doors intended to start open. Set `autoClose` only for powered doors. Sliding hardware alone does not make a door automatic. Check both sides while occupied and during re-entry. Leave manual doors and storage under player control.

Each part has a `node` from the group dictionary. Use a `slide` displacement or a `pivot` and single-axis `turn` in degrees, all in Unity world coordinates. A passage requires a `box` per leaf at the closed pose. Storage defaults to the moving mesh bounds. Verify that the physical panel and collision travel together, the full arc is clear and every doorway has a usable control on each side. Recheck the visitor standing in the sweep. Travelling by lift or ladder must preserve the other fixtures.

## Room layout

- Walk each room from the entrance. Check what belongs there, which way a person would face and how they get to the next door. Leave a clear path with drawers, lids and doors open. Verify a comfortable standing place at each handle from the connected floor.
- Center each opening on its approach. Match the heads, widths and hardware of neighboring doors serving the same purpose. Pair equal leaves. Use hinged doors into private rooms where space permits, with travel appropriate to the room. Reserve sliders for plausible mechanisms such as lifts, public entrances and train compartments. Test both approaches, the full swing or pocket and the room boundary with the door closed.
- Put paintings on continuous walls clear of doors. Match the finish to the room on each side. Keep a partition only when it serves the space. Anchor a privacy screen beside the fixture it shields. Check the backs of lockers against the wall, shelf contents facing the aisle and seats grouped around a focal point. Place a handled case on a support with its latch facing a clear approach.
- Check the exported room at eye height from both directions. A reachable handle alone cannot prove a comfortable layout. Include adjacent rooms, entrance sightlines, moving panels and any new problem view in the repeatable audit.

## Before handoff

- Model the underside as well as the top. Include ceiling slabs, canopies, lintels, both sides of walls, solid furniture, aircraft skins and overhead machinery wherever a visitor can reach. Keep slopes smooth. Check the player jumping and crouching under them. Test both directions on each flight and every door in both positions.
- Inspect moving camera views as well as stills. Trim hidden surfaces at joins and avoid coincident finish faces on treads, slab edges, window beads, shipping-container fittings and signs. Never hide a conflict by changing global quality or shadow preferences.
- Run the map-specific Blender checks in the source README. The lead runs the [alpha regression and camera sweep](../../runbooks/alpha-levels.md) on the integrated export. Record exceptions and update these checks when more issues are identified.
