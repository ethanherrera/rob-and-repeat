# Check career maps

Check all six destinations after changing the garage, geometry, player controls, security or career settlement. Use a disposable regression product for automated tests. Never run test inputs against a personal career.

## Build and launch

Use the licensed editor pinned in ProjectSettings, Git LFS, the Mac standalone module and a desktop session. No service credentials are needed. Check for other batch jobs before starting and keep Unity runs sequential. From the Unity project root run

```sh
df -h . "${TMPDIR:-/tmp}"
memory_pressure -Q
make setup
make verify
make test-edit
RR_WALK_MOTION=1 RR_WALK_PROOF="$PWD/Logs/proof" make test-play
make build-mac
version=$(awk '/^  bundleVersion: / {print $2; exit}' ProjectSettings/ProjectSettings.asset)
app="$PWD/Builds/MacAlpha/$version/Rob and Repeat.app"
open -n "$app"
```

The normal build includes the five exports in Assets/Resources/AlphaLevels. At the garage door choose San Rosario, Airport, Hotel, Train, Container ship or Museum. Check click, keys 1–6 and controller selection. Cancel returns to the garage without starting a job. Departure must use the current equipment and health. Verify the title has no separate level picker.

## Check each revision

Open the [route sheets beside the floor plans](../ArtSource/FloorPlans/AlphaRoutes.md) to compare the same landmarks and stock. Each row can be followed without switching modes.

Select a map and press Enter. Check the regular compass, timer and pack. There should be no exit distance, automatic bearing or map reminder at spawn. Use M to place a pin, change floors and clear the pin. Only the chosen bearing should appear. Check that a locked door asks for the required item without identifying its holder. Search a staff member from behind with F, transfer the key or card and try the door again with E. Check that using E on a person does not grant access.

Press E once on a trunk, drawer or ordinary case. Check for the red warning on private storage, including an empty drawer. A witness should react on access even if you take nothing. Transferring an item must not start a second report. Listen for the till only on the cash register. Check that the train and airport duffles unzip. Check the container inventory against a store shelf. Browse, exit with Esc, then reopen and drag or Shift-click an item into the pack. Check controller transfer too. A full pack or closing without taking must leave the original item. Reopening after a transfer should show an empty grid. Check one assigned exit opposite the arrival on both the map and compass. At the arrival, E must not extract. Face out and walk onto the opposite exit with Heat clear. Verify automatic extraction. Exercise both assignments with AlphaJobTests.OnlyTheOppositeEndIsShownAndAcceptsExitInBothDirections. Check the garage after escape, death, arrest and abandonment. Use DestinationTests to check the slot before an explicit save and after reloading. Check transient staff keys disappear.

Enter Vesper from both landings without a card. Check the café entrance and approach each public door with it open and closed. Break a display with F, melee and a bullet on separate cases. Check for shards, a wired alarm, and E to browse the exposed tray. Try again after cutting the circuit. A bypass silences the contact. Witnesses can still respond to breaking glass.

On each map shoot through a window, repeat through the hole, then shoot the surrounding frame. A bullet should continue through glass and stop on solid material. Check that the frame and movement barrier remain intact. Before raising Heat, verify there are no visible or targetable reserve officers at either landing. Interrupt a call by incapacitating the caller before delivery and verify another informed witness needs their own call.

On each map, try a public container without keys, then open the locked areas during the same visit. Check a witnessed theft and an unseen one. Camera props alone must never alert guards. A wired alarm or an eyewitness can alert local guards. Either panel cuts the same wired contacts for that visit. Cutting it leaves eyewitnesses active, keeps locks intact and does not clear an existing alert. Check lockers and stacked drawers one pull at a time. Taking from one must leave its neighbours untouched. At the museum till, look for the bundle inside its own well. Equip the knife and pistol on every map and compare the hand and sleeve with the regular job. Check that an alarm starts Heat and dispatches officers, active Heat blocks escape and losing pursuit lets Heat clear. Police enter on the main approach level. Check upper floors with local guards.

At Maravelle, walk from the crosswalk to the lobby. Facing the entrance, E should open the doors. At the assigned curb, face the street and walk out. Repeat at the service entrance. Only gear you dropped should trigger a warning. Check all lift buttons without a card.

Compare San Rosario and each destination under the same Gore setting. Check calm
patrol poses, hit reactions, body search and hold G to drag. Recover a
required key or card before moving its carrier. Check Off, Blood only and
Full on a fresh visit each time. Verify the effect resets on leaving, the
preference survives, and confirmed incidents reach dispatch. Use the isolated runner
for automated checks. Keep any manual settings changes out of the player's
profile.

## Check geometry and traversal


Walk with WASD, look with the mouse, toggle sprint with Shift, crouch with C and jump with Space. Aim at a door, drawer or lid and press E to open or close it. Powered passenger entrances, train gangways, lifts and the museum vestibule close after two clear seconds. Step back into the threshold during closing to check that they reopen. Try the same wait at a manual door, cabinet and lid. Each should stay as placed. Open from inside a door swing. You should stay in place as the panel moves. Move clear and walk back against the leaf to confirm collision has resumed. A closing door must reopen if you occupy the doorway. A few fixed displays and open fixtures still offer a description. Look away to dismiss it. Use E at a lift button, ladder or roof hatch. Check initial fixture positions on a fresh trip. Use the Play Mode walkthrough fixture for isolated geometry checks.

- At Kitefin Cay, open the luggage. Use the hinged crew and freight doors from each side. Check the pier entrance with the washroom shut. Board both aircraft and jump under the cabin ceiling.
- At Maravelle, try the lift buttons, open the guest rooms, pull out a bottom drawer, then walk up and down all three stair flights. Check book spines from the library seating and the screen at the shower in 103.
- On Copperlark, step from the aisle into the seating gaps and crouch. Stand to check the sightline along the coach. Walk the parked train and use the roof hatches.
- At Pier 07, cross the gangway, go below deck and open C7 and its empty lockbox. Check the lower hold from both directions.
- At Vesper, walk both gallery corridors and check the approaches to Receiving. Open the Collections travel case from the front.

Review Logs/import.log, Logs/EditMode.xml, Logs/PlayMode.xml, Logs/proof and Logs/MacAlpha.log. Check the final signature with `codesign --verify --deep --strict "$app"`. Recheck after any scene, movement, selection or build change. Use only the isolated regression product for automated inputs and save fixtures.

## Camera motion and contact

With both proof variables set, Play Mode logs `Alpha camera` records alongside the still captures. Compare the same view, resolution and machine across revisions. At 1280 × 800 the camera moves sideways by 0.15 mm and rotates 0.001 degrees per sample for eight samples. Count reversals of RGB-sum changes of at least 90 per pixel. Repeated reversals clustered on a flat panel suggest overlapping geometry. Some changes at fine edges, shadow boundaries and highlights are expected. The count measures visual stability. GPU readback makes this unsuitable for frame-rate measurements.

Check `hotel-4`, `ship-3`, `ship-5` and `ship-8` through `ship-10` first. The last three cover the forward ladder and both deck lanes. Look at the physical stairs and at the moving trim. Verify descent with the shared controller at 60 and 120 steps per second. The test also checks jump clearance at indoor views, every door from both sides, the open passenger lane, obstruction during closing, reset and one open mechanism of each kind per map. For flat doors, the controller walks the centerline from 85 cm away on each side. Aircraft use their boarding routes. Train walks prefixed with `Cover` end in seating gaps. At each endpoint the test crouches, checks both directions for seat backs at capsule height and clear standing sightlines, then stands again.

Play the local build at normal display settings to judge feel. Keep the prior app until the new one passes.

## Recovery

The build is local. A failed build leaves the previous local app in place. Keep test saves isolated and avoid saving a newer career in an older build. If an asset import fails, check the matching ArtSource/AlphaLevels subfolder's README, re-export the affected map, keep the Unity metadata and rerun the checks above. The plans are in ArtSource/FloorPlans/Alpha*.png.
