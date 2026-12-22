# Royale Reserve

Standalone room asset. The 7.6 × 3.7 m footprint is two office bays wide.
The front-centre origin connects to a 2 m opening named vault. The interior
cutaway hides the entrance and roof.

When connecting the room, bind the Wheel to VaultDoor, retaining world pose.
Rotate the wheel around its face normal. Move both parts 0.55 m into the room
to clear the jamb before travelling 2.2 m left. The host supplies the moving
collider and interaction. The JSON solids describe fixed geometry only.

Each cart has 49 individually named cash meshes. Use cashWest and cashEast for
the two collection points. Consume each side in descending numerical order so
upper layers disappear first. Fixtures identify meshes already in the FBX.
Use the existing cash item, icon and bag capacity rules when integrating.
Assign values from the job budget at that point.

Rebuild from the project root with Blender LTS.

    blender -b -t 2 -P ArtSource/Vault/build.py
    blender -b ArtSource/Vault/RoyaleVault.blend -t 4 -P ArtSource/Vault/preview.py
