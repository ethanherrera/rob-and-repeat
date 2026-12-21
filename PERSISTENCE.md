# Career persistence

Launch opens the main menu. New Game creates a fresh garage session with a
duffle, five lockpicks and five zip ties in the backpack, a spare duffle
in the stash, no money, no drops and fists
selected. It never writes a slot. Load Game only appears when a readable slot
exists. It loads the chosen snapshot in the garage. Returning to the main menu
requires confirmation and discards unsaved progress.

The Royale typewriter has three independent local save slots. Tab switches
between Save and Load. Loading from the garage replaces the running session
after confirmation. Deleting a slot removes its files and keeps the current
session in memory. There is no mid-job resume.

## State ownership

| State | Lifetime | Owner and restore rule |
|---|---|---|
| Title screen and pause navigation | Session-only | Robbery.MainMenu starts a fresh session or opens a selected snapshot |
| Slot picker, confirmations, feedback | Session-only | Robbery.SaveSlots reads the three file summaries on open and after changes |
| Career ID, format version, game version, UTC timestamp | Persistent | GameSaveData and SaveManager |
| Backpack and Hard Co. stash | Persistent | GarageInventory stores both grids with item order, cell positions and orientation |
| Duffles and cash | Persistent | ItemInstance owns a UUID. A duffle stores cash UUIDs with $100 stacks first and $50 change last. changeCount defaults to zero for old saves |
| Starter spare issued | Persistent | GameSaveData prevents a second grant after the original is moved or discarded |
| Weapon instances | Persistent | GameSaveData owns two UUIDs and definition IDs. Keep old IDs in WeaponLoadout.json when changing the starter pair. Key 0 hides an owned weapon |
| Active weapon | Session-only | WeaponLoadout.json maps saved IDs to models, HUD artwork and bindings. Each level starts unarmed in slot 3. Older format 1 saves may contain selectedSlot, which Unity ignores |
| Garage drops | Persistent | FloorItem stores the item and world pose. Manual saves capture floor items. Confirming departure discards them from the session. Reloading the prior save still restores its snapshot |
| Unsaved garage changes and successful extractions | Session-only | GameSession carries the current career across scene changes |
| Police response | Job-only | Only completed reports or direct police observations set Heat. The dispatch clock, witness knowledge, officers and Heat reset with the shop. Ignore the retired heat field in old saves. |
| Shop backpack | Job-only working copy | Robbery copies the pack at entry and commits it to the session on extraction, including empty escapes. |
| Exit warning and re-entry guard | Session-only | Cancel keeps all drops. Step off the exit and return to try again |
| Shop drops, register, safe, civilian awareness, compliance, police calls, grades and timers | Job-only | Rebuilt by the shop scene |
| Menu selection, notifications, animation and physics velocity | Session-only | Scene controllers reset these on scene load |
| Audio, mouse sensitivity and notification visibility | Settings | PlayerPrefs independent of the typewriter |
| Zip ties | Persistent | One UUID per tie. Each 1 × 1 stack holds the first UUID and up to nine extraIds. A completed restraint consumes one tie from the job backpack. Restraints end with the job. |
| Lockpicks | Persistent | Each 1 × 1 stack stores up to ten unique IDs using the existing item format. Older saves have no picks and need no migration. One pick is spent per mistake and per unlock. |
| Staff door and safe locks | Job-only | The shop rolls each puzzle and its layout on load. Backing out keeps the lock and completed steps. A solved lock stays openable without another pick. |
| Robme purchases | Session-only until manual save | GarageInventory pays from stash cash and delivers duffles, $50 zip ties or $50 lockpicks to the stash. No purchase history. |
| Cash on person and hideout value | Derived | Backpack.Value for each grid. Floor items do not count toward either |

## Storage and compatibility

SaveFileStore uses the Saves directory below Application.persistentDataPath.
The JSON envelope contains a payload string and a SHA-256 checksum for accidental
corruption. It is local data, without authentication or encryption. Format 1
uses stable definition keys and UUIDs. Slot 1 keeps the original career.json.
Slots 2 and 3 use career-2.json and career-3.json. Each has a matching .tmp and
.backup.json. The writer flushes the temporary file, reads it back, verifies the
checksum and validates the career before replacing the primary. A damaged primary
never replaces a good backup. Temporary files are never loaded.

SaveManager checks the displayed career ID and UTC timestamp again before writing,
loading or deleting. An unreadable slot stays protected while others remain usable.
A recovered backup is marked in the picker. When no career exists, SaveMigrator
can import RobAndRepeat.Inventory.v1 from PlayerPrefs. The first confirmed deletion
writes a legacy-retired marker so deleting all slots cannot resurrect old progress.
The marker contains no career data.

## Adding a feature

1. Record the lifetime and owner of each new kind of state above. Define what a
   player should keep on extraction, on scene reload and on process restart.
2. For persistent fields, update the data model, capture and restore paths,
   SaveValidator and the field inventory in CareerTests. Keep UUIDs when moving
   existing items. Create new IDs only for new items.
3. Decide how existing saves acquire the field. For incompatible changes bump
   CurrentVersion, retain a reader for the old layout and migrate before validating.
   Keep a fixture and test the old layout. Never load a newer format as an older one.
4. Run the Unity Edit Mode tests including CareerTests. Use a temporary directory
   for file tests. In isolated Play Mode exercise the typewriter, scene travel,
   extraction and a cold restart. Verify that unsaved edits disappear, committed
   items appear once and failed saves leave the previous snapshot readable.

The field test checks the listed data types. It cannot discover an entirely new
gameplay system. Classifying that system is part of feature review.
