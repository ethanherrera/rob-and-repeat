# Walk the alpha maps

This local Mac preview opens directly on Alpha Levels. It uses the game's title scene, movement, input, materials, footsteps and prompts. Tours have no NPCs, weapons, pickups or inventory transfers. They do not start a job or read or write a career. Returning to the regular main menu restores the normal game, including its usual slot access.

## Build and launch

Use the licensed editor pinned in ProjectSettings, Git LFS, the Mac standalone module and a desktop session. No service credentials are needed. Check for other batch jobs before starting and keep Unity runs sequential. From the alpha checkout run

```sh
df -h . "${TMPDIR:-/tmp}"
memory_pressure -Q
make setup
make verify
make test-edit
RR_WALK_MOTION=1 RR_WALK_PROOF="$PWD/Logs/proof" make test-play
make alpha-levels
open -n "$PWD/Builds/AlphaLevels/Rob and Repeat.app"
```

Only the temporary project created by this target moves the five FBXs, layouts and previews from Assets/AlphaLevels into Resources and enables RR_ALPHA_LEVELS. The build uses a distinct app identifier. Regular builds omit the selector, data and walkthrough code. In the Editor, open the main menu in Play Mode and select Alpha Levels. Never copy this preview over the installed game or publish it as a release.

## Check each revision

Choose a map with the mouse or arrows and Enter. Walk with WASD, look with the mouse, toggle sprint with Shift, crouch with C and jump with Space. Aim at a door, drawer or lid and press E to open or close it. Powered passenger entrances, train gangways, lifts and the museum vestibule close after two clear seconds. Step back into the threshold during closing to check that they reopen. Try the same wait at a manual door, cabinet and lid. Each should stay as placed. Step out of the way if a panel would hit you. A few fixed displays and open fixtures still offer a description. Look away to dismiss it. Use E at a lift button, ladder or roof hatch. R resets the moving parts and returns to the entrance. Esc returns to the picker. On a pad, use the sticks, west face button to interact, north face button to restart and Menu to leave.

- At Kitefin Cay, open the luggage. Use the hinged crew and freight doors from each side. Check the pier entrance with the washroom shut. Board both aircraft and jump under the cabin ceiling.
- At Maravelle, try the lift buttons, open the guest rooms, pull out a bottom drawer, then walk up and down all three stair flights. Check book spines from the library seating and the screen at the shower in 103.
- On Copperlark, step from the aisle into the seating gaps and crouch. Stand to check the sightline along the coach. Walk the parked train and use the roof hatches.
- At Pier 07, cross the gangway, go below deck and open C7 and its empty lockbox. Check the lower hold from both directions.
- At Vesper, walk both gallery corridors and check the approaches to Receiving. Open the Collections travel case from the front.

Review Logs/import.log, Logs/EditMode.xml, Logs/PlayMode.xml, Logs/proof and Logs/MacAlpha.log. Check the final signature with `codesign --verify --deep --strict "Builds/AlphaLevels/Rob and Repeat.app"`. Recheck after any scene, movement, selection or build change. Use only the isolated regression product for automated inputs and save fixtures.

## Camera motion and contact

With both proof variables set, Play Mode logs `Alpha camera` records alongside the still captures. Compare the same view, resolution and machine across revisions. At 1280 × 800 the camera moves sideways by 0.15 mm and rotates 0.001 degrees per sample for eight samples. Count reversals of RGB-sum changes of at least 90 per pixel. Repeated reversals clustered on a flat panel suggest overlapping geometry. Some changes at fine edges, shadow boundaries and highlights are expected. The count measures visual stability. GPU readback makes this unsuitable for frame-rate measurements.

Check `hotel-4`, `ship-3`, `ship-5` and `ship-8` through `ship-10` first. The last three cover the forward ladder and both deck lanes. Look at the physical stairs and at the moving trim. Verify descent with the shared controller at 60 and 120 steps per second. The test also checks jump clearance at indoor views, every door from both sides, the open passenger lane, obstruction during closing, reset and one open mechanism of each kind per map. For flat doors, the controller walks the centerline from 85 cm away on each side. Aircraft use their boarding routes. Train walks prefixed with `Cover` end in seating gaps. At each endpoint the test crouches, checks both directions for seat backs at capsule height and clear standing sightlines, then stands again.

Play the local build at normal display settings to judge feel. Keep the prior app until the new one passes.

## Recovery

The build is local. Quit the preview and launch the normal installed game to return to the standard build. A failed build leaves the previous preview in place. If an asset import fails, check the matching ArtSource/AlphaLevels subfolder's README, re-export the affected map, keep the Unity metadata and rerun the checks above. The plans are in ArtSource/FloorPlans/Alpha*.png.
