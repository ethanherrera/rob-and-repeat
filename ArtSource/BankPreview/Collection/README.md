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

The walkthrough leaves the entrance, interior doorways and vault open. Review actors and loose gameplay are excluded. Cash, bullion and equipment are scenery. Run `make test-play` and check BankWalkTests after moving the building or changing its furniture. This exercises the district routing grid and player controller from spawn, around the perimeter, through the rooms and back outside.
