# Garage

Enter Play Mode and select New Game or load a slot to enter the garage. Walk with WASD and look with the mouse. Aim at the orange personnel door within 2.35 m and press E to preview the job. Enter starts the job and Esc cancels. At the street exit, Enter returns home and R replays the job. Aim at the Hard Co. chest on the left and press E for storage. Drag items, press R to rotate cash, Shift-click for quick transfer or use Stash All. Esc cancels a drag or closes storage. Tab opens the same backpack in both locations. The knife and R19 use slots 1 and 2. Press 3 to put both away. Esc opens pause and settings. Stash and backpack support E to withdraw or deposit $100, R to rotate cash, G to drop and Q to confirm a discard. Leaving either location with dropped gear prompts for confirmation. Escape lets you recover it. Confirming discards the drops and their contents from the session. The shutter and other furnishings are scenery. MainMenu is the first scene in builds and the Editor Play Mode starting scene. Press Esc and choose Main Menu to return.

The clear interior measures 6.4 × 7.6 m, with a 3.6 m ceiling. The floor centre is the origin. The camera starts 1.63 m above the player's feet. The door mesh has its origin on the right hinge.

With Blender LTS on PATH, run from the project root:

```sh
blender -b -t 4 --factory-startup --python-exit-code 1 -P ArtSource/Garage/build.py
blender -b -t 4 --factory-startup --python-exit-code 1 -P ArtSource/Garage/preview.py
```

The generator writes the FBX into Assets/Resources and the native file into Builds/Garage. Copy the latter into ArtSource/Garage after approving changes. Keep mesh names and the FBX metadata stable so the scene keeps its collider and door references. After changing dimensions, recheck collider bounds in Unity. The preview lighting and cutaway are for review only.


## Hard Co. stash

Run `blender -b -t 2 --python-exit-code 1 -P ArtSource/Garage/stash.py` from the root to regenerate the standalone chest source and FBX. The garage spawns it at runtime. Check the front plaque, collider and E prompt in Play Mode. Stash changes and extraction update the current session. Use the typewriter to save. New players get a duffle in the backpack and a spare in the stash. Replay uses the current backpack, so return home to unload first if it is full.

The Hard Co. badge uses shared outlines in `hardco.py`. Run `(cd ArtSource/Garage/Brand && python3 ../hardco.py)` to refresh the standalone SVGs. Use the hexagonal mark on small parts and the complete badge on equipment. Run `blender -b -t 2 --python-exit-code 1 -P ArtSource/Garage/stash.py` to rebuild the chest with the same artwork.

## Royale writing desk

The desk sits against the rear wall between the cartons. Aim at the typewriter or its paper within 2.35 m and press E. Pick one of three slots with the mouse or arrow keys and Enter. Empty slots save immediately. Overwriting, deleting via the trash icon, and loading require confirmation. Tab toggles Save and Load. Escape cancels or returns to play. See [career persistence](../../PERSISTENCE.md) for save coverage.

Run `blender -b -t 2 --python-exit-code 1 -P ArtSource/Garage/desk.py` at the project root to rebuild the Blender source and standalone FBX. The badge uses the macOS Brush Script font, converted to geometry on export. The dialog header uses the approved close-up in `Assets/Resources/JobUI/RoyaleDesk.png`.
