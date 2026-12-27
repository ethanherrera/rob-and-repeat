# Walkable Studio levels
These are static tours outside the career. No people, NPC logic, police, pickup items, inventories, saves or credentials. Preserve approved architecture and recognizable physical containers and lootable fixtures. Doors may stand open. Keep all worthwhile spaces accessible. Don't add player or graphics code per map. Use the common player, physics and inspection service. No secrets or new packages.

In a map script, after preparing the Blender scene, use
    sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
    from alpha_export import export
    export('airport', objects, layout)
where objects is your explicit iterable of Blender objects (meshes, text or curves, regardless of visibility, final evaluated transforms in current view layer). Lead supplies alpha_export.py which bakes and combines geometry, preserves swatches and converts Blender WORLD (x,y,z) to Unity (x,z,y) automatically. Don't flip axes yourself unless needed to pose the art. Your layout must already be in Unity (x,z,y of Blender), metres. Y is up, yaw 0 faces +Z, yaw 90 faces +X. Capsule radius .28 height 1.8, step .18, eyes 1.62. Minimum clear width .75 m. Set feet just .03 above support. No auto collision. Author simple boxes aligned to the geometry, include floors, walls, large furniture, unobtrusive barriers to avoid falling through/out. Inspect across floors carefully. Use walkable slopes or paired links for climbs. Everything is static except traveller. A link moves the visitor directly to a clear landing when they use E nearby. An inspection gives a short read-only detail, no inventory. Keep inspection points close to visible surface and reachable, above floor. No debug props.

layout is a Python dict serialized as Layout.json alongside World.fbx in Assets/AlphaLevels/<slug> by the exporter. Example shape, all vectors are dicts, not arrays.
    v = lambda x,y,z: dict(x=x,y=y,z=z)
    layout = dict(spawn=v(0,.03,0), yaw=0, boxes=[
      dict(name="Floor",center=v(0,-.1,0),size=v(12,.2,9),yaw=0,pitch=0,roll=0)],
      links=[dict(label="Ride to roof",at=v(-2,1,1),to=v(2,8.03,1),yaw=90,radius=1.6)],
      inspections=[dict(label="Cabin locker",at=v(1,1,1),detail="A brass catch holds the numbered door shut.",radius=2)],
      views=[dict(name="Boarding",at=v(0,.03,0),yaw=0,pitch=0)],
      walks=[dict(name="Entry",points=[v(0,.03,0),v(0,.03,2)])])
Rotations optional, degrees, positive pitch looks down. Link at is handle height (~1m), to is feet. Radius measures from chest at feet +1m. Include at least 4 distinctive view poses, real several-step connected walk segments to prove key traversals, spawn to first feature and landings through spaces. Keep walks level or up ramps, no jumps, divide walks at links. Test for collision and support, no overlapping spawns.
Keep your own script, editable source and README with reconstruction instructions in ArtSource/AlphaLevels/<slug>/, annotated plan in ArtSource/FloorPlans/Alpha<TitlecaseSlug>.png. Run Blender background with -t 2 --python-exit-code 1 via the Studio tools/blender wrapper from your Studio study cwd, using absolute filenames. Source Studio scenes read only. Lead imports, generates metadata and verifies via Unity Play Mode and local Mac player. Do not run Unity jobs yourself.
