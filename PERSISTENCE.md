# Career persistence

Launch opens the main menu. New Game creates a fresh garage session with a
duffle, three ibuprofen and one adrenaline shot in the backpack, a spare duffle
in the stash, a loaded R-19, one loaded spare, ten loose rounds, no money, no drops and fists
selected. It never writes a slot. Load Game only appears when a readable slot
exists. It loads the chosen snapshot in the garage. Only the garage offers Main Menu. Leaving a robbery early requires confirming Abandon Robbery, which applies the normal loss rules and returns to the garage. Returning to the main menu from there requires confirmation and discards unsaved progress.

The Royale typewriter has three independent local save slots. Tab switches
between Save and Load. Loading from the garage replaces the running session
after confirmation. Deleting a slot removes its files and keeps the current
session in memory. There is no mid-job resume.

## State ownership

| State | Lifetime | Owner and restore rule |
|---|---|---|
| Career statistics | Persistent, format 4 additive | progress.statistics schema 1. Garage and raid active seconds add to total. Inventory, shopping and planning are subsets. Store active time at mission unlock and award, raid counts, chapter membership and first completion time. Older format 4 saves start partial history at zero with unknown completion times. Keep existing progress and item IDs. Never backfill estimates. Validate finite durations and bounded lists. Save only at the typewriter. |
| Robbery measurements | Job only until settlement | RaidFacts copies statistics at entry. Settle once on escape, death, arrest or abandonment. Record secured value only on escape. Keep 100 recent outcomes, 1,000 recent action records, up to 512 lifetime metric keys and 4,096 five-metre cells with accumulated seconds. No raw input, identities, exact paths or separate files. Index caches and idle state are transient. |
| Missions, milestones and display | Persistent | GameSaveData.progress holds earned objective IDs in completion order. Prerequisites, Pro duffle access, distinctions and trophy ownership derive from them. Displayed IDs must be earned trophies. Do not renumber existing Objective values. |
| San Rosario stock and deliveries | Job only | Roll cash, gold appraisals and optional stock per visit to the district. Keep container contents, case gaps, tracker targets, bypass countdown and alarm inspection while changing buildings. The parcel and bank records require their issued UUID and are stripped before the pack returns. |
| Goods and exchanges | Persistent | Regular goods, unused trackers and bypass devices use the existing item UUID and extraIds fields. Validate quantities against Goods.json. Stage each request and Fence sale in a detached grid. Only the accepted result changes the session stash. Preview selections, sounds and confirmations are transient. |
| Jewelry sale progress | Persistent | Format 4 adds progress.jewelrySales in dollars including bullion. Older saves default to zero because previous receipts cannot be split reliably. Validate against total sales. Chapter completion is derived from completed contract IDs. Existing IDs are unchanged. |
| Raid attribution | Job only | RaidFacts holds shop references, source by loot UUID, issued objective UUIDs, unique safe openings, office picks and unresolved combat events. Recheck carried contents before CompleteJob takes the inventory. Job access items, including the ledger and crown, never enter the saved pack. |
| Unclaimed gear | Persistent | Grants identify the completion, definition, quantity and claim status. Simulate one line on a detached stash. Commit the new grid and claim flag together in memory. A failed line remains available indefinitely. Items receive real UUIDs at claim. Saving and reloading restores both sides together. |
| Career counters and kill history | Persistent | Per-slot raid results, money flows, bests and latest 64 kills. Kill rows hold raid number, elapsed seconds, store type, NPC role, strike and head hit. Totals outlive the bounded history. No device ID, player name, raw input or network delivery. Deleting the slot removes the records. |
| Net worth and pause pages | Derived or session only | Value uses garage holdings, inventory cash, jewelry at base value and priced gear. Pending rewards and trophies excluded. In a raid show the last garage holdings until settlement. Tab selection, item origins and navigation never write a save. |
| Developer console | Scene-only overrides, diagnostic layers and history. Gameplay commands mark the current in-memory career unsavable until New Game or Load Game. Never serialize this flag to disk. |
| Alpha map selection, visitor position, inspection text and moving fixtures | Session-only | The standalone walkthrough starts before slot inspection. Leaving destroys the visitor and level. Restart returns to the entrance and restores the authored door, drawer and lid positions. Travel links move only the visitor. No interaction state crosses visits. No job, loot objects, career counters or inventory writes. |
| Title screen and pause navigation | Session-only | Robbery.MainMenu starts a fresh session or opens a selected snapshot |
| Slot picker, confirmations, feedback | Session-only | Robbery.SaveSlots reads the three file summaries on open and after changes |
| Career ID, format version, game version, UTC timestamp | Persistent | GameSaveData and SaveManager |
| Backpack and Hard Co. stash | Persistent | GarageInventory stores both grids with item order, cell positions and orientation. Quick sort changes only those rectangles. No migration is needed. |
| Fence rate | Persistent | GameSaveData.fenceRate stores one whole percentage for all jewelry in the stash. Missing or zero in format 3 means 100%. Otherwise validate 70–130. Roll once on job completion, including death, arrest, abandonment and empty escape. Keep the roll on return, browser reopen and manual save/load. |
| Fence quote and browser tab | Derived and session-only | Selection and quantity reset on reopening. Sell only the selected kind and quantity from loose stash pieces first, then stashed bags. Use actual stored values, round once per sale and commit only if the payment fits after removal. Preserve unsold UUIDs and exclude carried and dropped items. Jewelry bags stay in the stash. Only the typewriter saves the result. |
| Loose cash stacks | Persistent | Cap loose stacks at $200. The root amount is the total. Attached cashIds and contents preserve additional pickup IDs and values, with a positive remainder owned by the root. A partial split creates an ID only for a newly cut fragment. Existing single pickups and legacy change keep their values and footprints. Deposit flattens the components into a cash duffle. |
| Royale jewelry | Persistent | Each new piece occupies one cell and stores its catalog appraisal at generation. Jewelry bags count pieces (6, 22 or 66). Existing format 3 data uses the same fields. Over-capacity bags fail validation and require a fresh career, with no automatic rewrite. Preserve the pickup UUID, definition and amount in either grid, inside jewelry bags and on the garage floor. Format 3 jewelry without an amount keeps its historical appraisal and existing stacks of up to 20 IDs. New pickups cannot merge with those stacks. |
| Body discovery | Job-only | One dispatch owns reported groups across all district sites. Snapshot nearby victims on the first successful report. Remember membership through movement and Heat clearance. Discard discovery, search and report state on job exit. |
| Civilian resistance | Job-only | Roll one ticket for the entire visit. Identity, nerve, combat decisions, held models and animation progress end with the job. A drawn weapon moves from its owner to a safe drop on surrender. If placement fails, it remains searchable. |
| Recovered civilian equipment | Persistent after escape and manual save | Loose kitchen knives and R19s occupy one cell as spare weapons. They do not replace either equipped slot. Existing UUID, definition and magazine round IDs travel through pockets, floor, pack and stash. Format 3 already represents these fields, so no migration is required. |
| NPC injuries and blood | Job-only | Per-limb damage totals, knockdowns, weapon disability, movement penalties, separated joints and stains belong to the current encounter. No delayed damage. Reused responder slots reset injury state. |
| NPC pockets and staff access | Job-only | Each civilian and spawned responder owns a 3 × 2 grid. Searching, restraint, knockout, death and dragging keep the same items. Unconsciousness lasts for the job. Ragdoll positions and the active drag never enter a save. Retained bodies keep their remaining contents. Mission Bend keeps each store’s pockets and unlocked doors while switching sites. Royale staff keys and keycards are single-cell job items. Room restrictions are derived from the current contents, including when both credentials are on one employee. On escape, remove them before adopting the pack. Never accept them in a career file. Existing slots need no migration. |
| Pocket proceeds | Persistent after escape and manual save | Cash, tools and bullets use ordinary item IDs, stack and container rules. Failed jobs lose the carried items as usual. Opening pockets and the current selection are transient. |
| Local security and civilian routines | Job-only | Royale starts with one living guard. Guard team assignments, caller handoffs, last sightings, standalone police standoff time, patrol destinations, temporary staff door swings, investigations, pending radio reports, warnings, shared arrest time and current contacts, browsing and conversation partners reset on entry. Permanent perks are not granted. |
| Storefront glass, Royale displays and doors | Job-only | Rebuild intact panes, tray contents, physics debris, worker reactions and lock puzzles from the room assets on each visit. |
| Duffles and cash | Persistent | Each bag keeps its tier ID and ordered pickup UUIDs in cashIds. The parallel contents entries record kind and whole-dollar value for both categories. Reject mismatched lengths, categories, nonpositive entries, duplicates and over-capacity bags. Legacy compact bags expand their $100 stacks and trailing $50 change on first mutation. Legacy loose cash with no amount retains its $100 or $50 value. These additive fields keep format 3. |
| Starter spare issued | Persistent | GameSaveData prevents a second grant after the original is moved or discarded |
| Weapon instances | Persistent | GameSaveData.slot1 and slot2 own ordered weapon instances. Dragging between weapon slots swaps these references in the active career, including during jobs. The order survives failure and travel. The next manual save records it. Key 0 hides a catalog entry. Keep old definition IDs available. |
| Tutorial | Persistent | New Game asks whether to enable tips. GameSaveData stores tutorialEnabled and lessons with each manual save. Format 3 defaults missing fields to off and no lessons. Home records completion of the first job. Unknown lesson bits are invalid. Active cards, timers and guide navigation are session-only. |
| Job loss | Session-only until manual save | Abandoning from pause returns directly to the garage without saving. Abandonment, arrest and death discard the entire pack and inserted magazine before retry or return. Keep weapons, weapon IDs and stash. Escaping with zero loot still keeps equipment. |
| Gunplay feedback | Session-only | Recoil, movement sway, impact marks, debris and dry-fire playback reset with the scene. No extra shots or item changes. |
| ReVita medicines | Persistent | New careers receive three ibuprofen and one adrenaline shot. Lockpicks and zip ties must be acquired. Use ordinary one-cell stacks of up to ten UUIDs, including stash transfers and garage drops. Consumption removes one ID. Existing careers receive no refill and require no schema migration. |
| Player health | Persistent | Save missingHealth (0–199). Older v4 saves default to full health (200). Garage medicine updates the session immediately. Going home and replaying retain remaining health after escape, arrest or abandonment. Death returns the player at 1 HP. Recovery requires medicine. Loading an existing save preserves its saved health. Failed job losses are unchanged. Boosts and hit feedback expire on scene change. |
| Player cover | Derived | While crouched, the current room furniture and player position determine capsule and eye height. No cover flag or transform is saved. |
| Sprint stamina | Session-only | PlayerStamina starts full on each garage or job entry. Paused menus freeze recovery. |
| Pistol ammunition | Persistent | GameSaveData.inserted stores zero or one magazine outside the grid. Each magazine owns up to 15 round UUIDs in extraIds. Loose bullets stack to 10 including the root ID. The job copies the pack and inserted magazine, and commits both only on escape. Reload swaps with the fullest spare only if it has more rounds than the inserted magazine. The HUD total counts only rounds in the inserted magazine and carried spares. |
| Withdrawal hold and reload animation | Session-only | Cancel on interruption. No unfinished transfer is serialized. |
| Active weapon | Session-only | WeaponLoadout.json maps saved IDs to models and HUD artwork. Saved slot order assigns keys 1 and 2. Each level starts unarmed in slot 3. Older format 1 saves may contain selectedSlot, which Unity ignores |
| Garage drops | Persistent | FloorItem stores the item and world pose. Manual saves capture floor items. Confirming departure discards them from the session. Reloading the prior save still restores its snapshot |
| Unsaved garage changes and successful extractions | Session-only | GameSession carries the current career across scene changes |
| Pickup distribution | Job-only | Read the selected Loot budget on entry. The register and counter share one source. Generate Royale case contents once per outing from a local random seed and slot tables. Preserve the starting total for grading through collection and district travel. Bag inspection, selection and page are transient. Refresh pickups on replay. Budget edits never reprice extracted items. |
| San Rosario navigation | Session-only | One optional waypoint per visit, discarded on exit. Compass and map positions derive from the player and district layout. No save fields. |
| San Rosario free roam | Job-only | Three independent shops share one run, backpack, magazine, timer, combined loot budget and outcome. Each visit starts randomly at Parking or Garden Path. Only the opposite exit accepts extraction, with zero Heat and no arrest. The route is discarded on return. Apply normal extraction, floor-drop confirmation, failure, abandonment and fence roll rules once for the district. Weapon binding changes remain local to the visit. Only a subsequent garage typewriter save persists the career. No schema change. |
| Robme trades | Persistent inventory, transient offers | The stash pays loose jewelry first, then stashed bags. Commit payment and delivery together. Reserve cutters use one existing item record and UUID per kit. The first attempted relay cut consumes one from the job pack. Unused kits follow ordinary extraction and loss rules. Format 4 is unchanged. |
| Royale Bank | Job-only | MissionBend retains the branch roster, relay reference, whether the kit was spent, shuffled wiring, daily seal, ring positions, alarms, locks, drawers and reserve contents across district travel. Leaving the job discards them. RaidFacts tracks the bank as one location, including nested bag contents. |
| Reserve gold and Gold Standard | Persistent | GoldBar uses the existing one-cell valuables and fence schema. Preserve UUID and price in bags, grids and drops. Only extracted reserve gold earns the appended Reserve objective and display entry. The garage typewriter saves these through the existing item and career fields. Older careers have neither until earned. |
| San Rosario police | Job-only | One district owns Heat, reports, pending gunshot locations, foot response delay, officer roster, search and reinforcement clocks, last confirmed sighting, per-officer contact and pursuit ranks, reported shop zones and on-site warning clocks, temporary search assignments and recently checked locations, arrest and stun state. Alarm circuits and witness calls belong to their building. Reported zones and warnings clear with the incident. Exterior patrol routes derive from storefront geometry and current doors. Rebuild all on retry or exit. |
| Job selection | Session-only | GameSession keeps the selected layout for travel, retry and garage return. Garage departures select San Rosario. Individual layouts remain available for regression tests. No save format change. |
| Building alarm | Job-only | Royale's glass sensors start armed each visit. The first armed break reports immediately once. The office panel disables every sensor without reversing reports or affecting the separate safe alarm. First safe opening starts a 10-second gameplay delay. It sounds once, reports Heat 1 if needed and resets on a new visit. |
| Police response | Job-only | Completed reports, building alarms and direct police observations set Heat. Wave schedules, incident losses, hiding progress, neutral patrols, the dispatch clock, witness knowledge, officers, their firing permission, aim samples, cover reservations, suppression, partner awareness, search motion estimates, R-19 magazine counts and reload timers, taser charges, cooldowns, player stun, immunity and Heat reset with the shop. Ignore the retired heat field in old saves. |
| Inventory dimensions | Derived | Backpack 5 × 5 and stash 8 × 12. Validate old format 4 packs against 6 × 6 before moving displaced items intact into free backpack cells, then the stash. Keep in-bounds items in place. Never rewrite on load. The stash scroll offset is transient. |
| Protected pockets | Persistent with a job copy | GarageInventory.pockets holds a 2 × 2 Backpack. Derive its dimensions from ownership. Older format 4 saves without the field start empty in memory. Validate footprint, contents and unique IDs with the other grids. Reject bags and job-only items. Adopt the live pocket grid once on escape, death, arrest or abandonment. Never restore consumed items. Cash and jewelry in pockets count toward carried value and eligible extraction. Only successful escapes award secured loot credit. Stash all and backpack sort leave pockets alone. |
| Minimum supplies | Session-only until manual save | After raid settlement on escape, death or arrest, independently top up four ibuprofen, one shot, one cash duffle, one magazine and 15 rounds. Count the pack, pockets, stash, inserted and spare magazines, loose rounds and waiting gear. Never refill on abandon, load, garage entry or inventory changes. Only ordinary inventory and overflow items persist. The receipt belongs to one return and is never saved. Existing format 4 careers qualify on their next completed job. |
| Backpack overflow | Persistent | recoveredGear defaults to empty. Allow up to 36 migrated items and six additional stacks for minimum supplies. Items that fit neither grid remain available from Missions under Rewards through Collect what fits. Preserve UUIDs, contents and value through manual saves. |
| Shop backpack | Job-only working copy | Robbery copies the pack at entry and commits it to the session on extraction, including empty escapes. |
| Exit warning and re-entry guard | Session-only | Cancel keeps all drops. Step off the exit and return to try again |
| Shop drops, register, safe, civilian awareness, glances, shelter, recovery, evacuation, compliance, police calls, grades and timers | Job-only | Rebuilt by the shop scene |
| Menu selection, notifications, animation and physics velocity | Session-only | Scene controllers reset these on scene load |
| Audio playback | Derived | AudioCatalog resolves project clips from gameplay outcomes. Scene sources, voice channels and interruption timers are transient. Loading inventory or floor items emits no cues. |
| Display mode, window dimensions, 3D resolution scale, MSAA, VSync, gore level, audio, mouse sensitivity and notification visibility | Settings | PlayerPrefs independent of the typewriter |
| Controller look axes, inversion, menu and map speeds, sprint and crouch modes, vibration, button icons and aim slowdown | Settings | Independent `Controller.*` PlayerPrefs. Missing keys use controller defaults. Resetting these leaves desktop sensitivity and career slots alone. |
| Active controller, prompt family in Auto, cursor, hold timers, haptics and held item preview | Session-only | Input devices and UI state. Cancel partial gestures when switching devices or disconnecting. Only completed inventory actions change ownership. |
| Zip ties | Persistent | One UUID per tie. Each 1 × 1 stack holds the first UUID and up to nine extraIds. A completed restraint consumes one tie from the job backpack. Restraints end with the job. |
| Lockpicks | Persistent | Each 1 × 1 stack stores up to ten unique IDs using the existing item format. Older saves have no picks and need no migration. One pick is spent per mistake and per unlock. |
| Staff door and safe locks | Job-only | The shop rolls each puzzle and its layout on load. Backing out keeps the lock and completed steps. A solved lock stays openable without another pick. |
| Peptides preview | Session-only | Selected catalog page resets when opening the computer. Purchases disabled. No perk ownership, effects or save fields. |
| Robme purchases | Session-only until manual save | Stash cash buys $500 compact duffles even if neither grid has one, $50 ten-round stacks, $75 ibuprofen or $150 adrenaline shots. Store goods buy lockpicks, empty magazines and jewelry pouches. Jewelry buys zip ties, larger bags and cutters. Receipts and hover labels are transient. Earlier format 4 careers keep every bag, including claimed and pending Double Dip grants. New Double Dip awards only lockpicks and Shopping List pays $500. No retroactive grants or removals. |
| Cash on person and hideout value | Derived | Backpack.Value counts spendable cash only. Backpack.LootValue includes appraised jewelry for the pack display and grading. Floor items do not count toward either |

## Storage and compatibility

SaveFileStore uses the Saves directory below Application.persistentDataPath.
The JSON envelope contains a payload string and a SHA-256 checksum for accidental
corruption. It is local data, without authentication or encryption. Format 4 adds career progression. At Ethan’s request the unreleased
formats 1 through 3 appear as empty slots and are never migrated. The game
does not import PlayerPrefs inventory. Existing files are only replaced when
the player chooses to save to that slot. Future versions stay protected. Format 4
uses stable definition keys and UUIDs. Slot 1 keeps the original career.json.
Slots 2 and 3 use career-2.json and career-3.json. Each has a matching .tmp and
.backup.json. The writer flushes the temporary file, reads it back, verifies the
checksum and validates the career before replacing the primary. A damaged primary
never replaces a good backup. Temporary files are never loaded.

SaveManager checks the displayed career ID and UTC timestamp again before writing,
loading or deleting. An unreadable slot stays protected while others remain usable.
A recovered backup is marked in the picker. The old inventory reader remains available for historical tests only.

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
