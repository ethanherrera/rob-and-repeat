# Royale Bank model review

Open RoyaleReview.blend for the staged branch. RoyaleCast.blend has 14 individually grouped characters. RoyaleFixtures.blend has the equipment collections and a catalogue studio. The preview uses the current project's actor part hierarchies in static poses. The characters have no new animation clips, Unity bindings or gameplay.

Rebuild from the repository root using the same Blender LTS installation as the project.

```sh
for script in cast fixtures thumbnails loot branch staff_view; do
  blender -b -t 3 --factory-startup --python-exit-code 1 -P "ArtSource/BankPreview/Collection/$script.py" || break
done
```

The branch appends the cast and selected fixtures to the standalone ThreeStages bank. Each of the six teller windows uses the same staff-side workstation and sliding drawer from Loot/RoyaleLoot.blend. Existing teller windows, ATMs, chairs, queue rails, plants, rooms, security gear, vault, carts, cash and puzzle parts come from the bank scenes. Nothing here replaces a district building or exports to Unity.

## San Rosario walkthrough

The district generator reads RoyaleReview.blend and bakes the static building into MissionBend.fbx together with MissionBendCollision.json. Rebuild from the project root with `blender -b -t 2 --factory-startup --python-exit-code 1 -P ArtSource/mission_bend.py`. The bank faces north at plan coordinates (88, 85.5). Local positive X runs west and positive Y runs south. The building is 22 m wide and 27.7 m deep. See [the annotated room plan](../Backrooms/Plan.png).

The original walkthrough left the entrance, interior doorways and vault open. Review actors were excluded. Cash, bullion and equipment were scenery. Run `make test-play` and check BankWalkTests after moving the building or changing its furniture. This exercises the district routing grid and player controller from spawn, around the perimeter, through the rooms and back outside.

## Playable district export

The current district export supersedes the open-vault walkthrough. Run the district generator above after edits to the branch. The generator uses the reviewed station instances, the small office safe and the large safe in Deliveries. It exports named moving parts in bank coordinates and keeps solid walls in the district collision file. The Unity branch owns the sliding door, lockpuzzles, trays, loot, people and alert state. Keep the names in district.py and MissionBend.Bank.cs in sync. Check that exported Swatch names have no Blender numeric suffix.

To regenerate the blank daily seal with Blender, run the following from the project root.

```sh
blender -b ArtSource/BankPreview/Sequence/ThreeStages.blend -t 2 --python-exit-code 1 -P ArtSource/BankPreview/Sequence/seal_plate.py
```

The other close-ups use the Kit, Relay, CutA through CutD and WheelClose plates from Sequence with a Bank prefix in JobUI. GoldBar.png and JewelGoldBar.fbx come from the Loot catalogue. Use the existing Unity metadata when refreshing. Check the teller side, the room approaches, the three cuts, all three rings, the physical door and the open reserve in Play Mode.
