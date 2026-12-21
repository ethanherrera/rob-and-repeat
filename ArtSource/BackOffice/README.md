# Corner shop back office

This standalone room has 31 named mesh objects in one FBX. Its origin is the floor at the middle of the threshold. The model extends along local +Z in Unity. The interior is 3.6 m square, with a 3.3 m ceiling. The door rotates about its hinge and the three desk drawers have separate pivots. The monitor screens, paperwork, clocks and lights are visual props.

The review uses the original SafeSmall as a separate resource. Set it at (1.02, 0.45, 3.08) relative to the room in Unity, with no additional rotation. The stand surface is 45 cm above the floor. No safe mesh is baked into BackOffice.fbx.

## Preview placement

The proposed door is beside the last cooler. Place the room origin at (4.08, 0, 4.90) for this layout. The room extends 1.08 m beyond the east interior line. The preview temporarily replaces part of the store back wall. Integration still requires fitting the wall and trim around the opening, splitting the continuous back collider, extending the floor collider, adding room and furniture collisions, lighting, and wiring the hinges to game actions. Keep the central approach clear. Check the player radius and camera in the final scene.

## Rebuild

Run Blender LTS from the art checkout. The first command replaces the generated office FBX and Blender file. The review scripts read independent copies of CornerShop.fbx and SafeSmall.fbx in Builds/BackOffice/Checks. The boards use rsvg-convert. The lighting in these Blender previews is illustrative.

```sh
blender -b --factory-startup --python-exit-code 1 -P ArtSource/BackOffice/office.py
blender -b --factory-startup --python-exit-code 1 -P ArtSource/BackOffice/preview.py -- --verify
blender -b --factory-startup --python-exit-code 1 -P ArtSource/BackOffice/preview.py -- --final
blender -b --factory-startup --python-exit-code 1 -P ArtSource/BackOffice/preview.py -- Scale
python3 ArtSource/BackOffice/boards.py
```
