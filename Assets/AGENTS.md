# Game assets

Keep scenes, input bindings, rendering assets and future C# gameplay here.
Use the RobAndRepeat namespace. Keep editor-only code under an Editor folder.
Depend on packages declared in the project manifest. Keep credentials and local
configuration out of imported assets and player builds.

Before creating or redesigning assets or UI, follow the root
[mockup approval rule](../AGENTS.md#mockups-and-ui-copy), including its
task-specific exceptions.

Run `make open` from the repository root to inspect the active scene. Keep each
asset paired with its .meta file when adding, moving or deleting it. Check the
Console, enter Play Mode and exercise the affected interaction. With Unity closed,
run `make verify` before submitting.

Before adding world lettering or numbers, read [In-world signs and lettering](../ArtSource/AGENTS.md#in-world-signs-and-lettering).
Review the full route in first person. Keep display fonts and map annotations
in their own interface. Check moving surfaces for flicker, openings for
collision from both directions and ceilings with the actual jumping player.

## Consistency across jobs

Start every new map with the same interaction in a regular job. Follow the
input through the prompt, game state, audio, inventory and result. Share the
code path, including failure, cancellation and controller input. Geometry,
patrols and access rules belong to the map. Keep any gameplay exceptions
explicit. Every destination uses the garage loadout, police, Heat, outcome
and typewriter. Only isolated Editor test fixtures may use a practice kit.

Keep local recognition separate from police dispatch. Use WitnessCall and
SecurityTeam for phone and radio progress, interruption, handoff, audio and
the normal calling marker. Never raise Heat on suspicion, an investigation
lead or a witness spotting a crime. Preserve actual wired contacts and direct
police observations. Verify an interrupted call, a completed call and a cut
alarm in a career job. A walk-through fixture alone cannot verify dispatch.

Register solid low cover with CoverSurface. Test standing, crouching and the
exposed flank against real geometry. Derive red world prompts and keyboard
and controller actions from the same container access policy. Check both
opening and reopening. Browsing monitored stock costs nothing. Only taking
it can trigger a theft report. Keep public actions neutral.

Use the same JobTravel endpoint assignment and range check as MissionBend.
The map, compass, pointer, controller, action prompt and settlement must all
use that visit's single extraction. Never offer the arrival point as an exit.
Check both directions and reset on the next job. Set up first-person weapons
through StartWeaponView so hands and sleeves use the normal camera settings.

Use OpenSearch and StashScreen for containers, including drawers, nightstands
and display cases. Keep the catalog name, icon and UUID when an item moves.
Design levels with existing mechanics. Avoid invented quest steps,
item aliases, special credential owners and NPC approvals. A lock can state
what it requires. Keep the holder, loot and route a discovery. No owner
subtitles, solution hints, persistent shortcut strips or automatic exit pins.
Use the normal camera prop, guards and wired alarms. Use only existing
catalog items and avoid mission materials without a use in that location. New gameplay
or HUD ideas need Ethan's explicit approval before implementation. Use the same
actor hit handler, Gore preference, ragdolls, HUD and map controls as normal
jobs. Check the player-visible result on a regular job and the affected maps
in isolated Play Mode, including after reopening a container or leaving a job.

## Accessible keyholders

Assign every location credential to an NPC in a room reachable before using
that credential. Keep the carrier in that room through patrol, social behavior,
panic, combat, rescue and recovery until the last required credential leaves
their inventory. Use the shared item classification and room bounds. Test both
randomized assignments and a carrier who never opens the locked door. Do not
solve the access problem by unlocking the door or duplicating the key.

## UI and interaction consistency

Use one clear question or action. “Do you want to see the tutorial?” takes
Yes or No. “E Take cash” is enough for a tap. For a hold, show the binding
and progress once. Teach unfamiliar rules at the point of need or after a
miss, then stop on success. Skip repeated headings, subtitles and paragraphs
on focus. Keep costs, risk, irreversible outcomes and access cues visible.

For a larger change, study the same decision in shipped games and keep
research in design notes. [The Last of Us Part II](https://www.playstation.com/en-us/games/the-last-of-us-part-ii/accessibility/)
lets players adjust how often they see a dodge prompt and offers hints
when lost. [God of War Ragnarök](https://sms.playstation.com/stories/god-of-war-ragnarok-accessibility-features)
offers audio cues for interaction icons. Use these as examples of timing and
optional assistance. Verify that the action remains understandable with
hints off and that the chosen accessibility cues still work.

Before adding or changing a screen, inspect the closest existing interaction in
Play Mode. Compare garage prompts with the store doors and safe, and compare
storage with the job backpack. Use the shared InteractionUI helpers for the
crosshair, bottom-centred prompts, keycaps, buttons, grid cells and menu pointer.
Keep the existing Barlow fonts, JobUI art, palette and reference-space scaling.
Extend the shared control when a pattern changes so both locations stay aligned.

Use the red F prompt for hostile or destructive world actions such as threatening
a civilian or smashing glass. Use InteractionUI.Prompt with danger: true for a
single action. Keep E for ordinary interactions and hold-to-collect.

Match behaviour as well as appearance. Show the actual binding and action, keep
hover and click targets aligned, and activate buttons on release inside the
pressed control. Preserve focus, cursor capture, pause and cancellation rules.
Check both keyboard and pointer paths in Play Mode, including dragging outside
the target, disabled actions and reopening. Compare captures at the normal game
size and a second aspect ratio for clipping, alignment and legibility. Report
what was exercised and any gaps.

When a second screen exposes inventory, keep the original item actions,
shortcuts, confirmation steps and sound cues available. Reuse SpatialSound and
the saved volume settings. Check cash art in both orientations during drag and
after release, including at screen edges. Use the same grid-space transform for
the icon, highlight and target. Clamp the preview only, never the drop location.

The garage and shop use one player controller and the same backpack, weapon
handling, pause/settings UI and audio. Keep job objectives and encounters local
to the shop. The chest adds a second grid to inventory management. Avoid a
separate hideout implementation of standard player controls.

## Inventory controls

- Declare item capabilities and contextual labels through IInventoryItemControls
  and execute them through IInventoryActions. Keep both grids and the shared
  Controls menu synchronized. Use computed properties so bindings never enter
  the save format. Future consumables use E to use, equipment uses E to equip,
  and containers use E to withdraw one. Offer hold only for separable contents.
- LMB selects, dragging moves, stacks or deposits into the targeted container.
  Shift + LMB transfers between stash and pack. R rotates non-square items.
  Automatic stacking fills the largest partial stack first. Automatic deposits
  prefer the fullest compatible container with space.
- G drops a recoverable item. Q requests discard and Q again confirms it.
  Right-click has no inventory action. Esc cancels the current action or closes
  the screen. Tab closes without confirming. Keep gameplay RMB attacks intact.

- Every item with MaxQuantity above one uses the same IsStackable interface.
  One E press moves only the highlighted source into one destination in the
  current grid. Pick the fullest other compatible stack, magazine or duffle
  with room. Keep overflow in the source slot. Never repack unrelated piles.
  Hold E separates one at a time. Lockpicks and zip ties use the default.
  Preserve UUIDs, stack limits and intentional splits until the player combines.
- Shift + E always combines the highlighted stack with the fullest matching
  loose stack. Bypass containers and never fall back to the primary action.
  Show this shortcut in both grids whenever IsStackable is true and E has
  another purpose, including any future stackable item that can be packed.
  For bullets show E Move to magazine, Shift + E Combine stacks and Hold E
  Separate 1 bullet. Use Withdrawal for tap and hold timing.
- On a short tap, run the primary action once on release. After 0.4 seconds,
  split one unit and repeat at that interval. Never transfer on release after
  a hold, failed split or cancellation. A failed transfer must not split.
  Keep explicit mouse actions independent. For items without a distinct
  primary action, tap still withdraws or separates one and hold repeats.
- Test both grids, including changed selection, no available destination,
  and releasing after a split. Emit sound only for successful changes.

## Sound design

For every new gameplay or UI capability, check existing audio first. Tell Ethan
which cues can be reused and which sounds to source, with the trigger and any
important playback details such as repetition, interruption and spatial placement.

- Register WAVs under Resources/Audio with matching Cue names in AudioCatalog.
  Include .meta files and use Git LFS. Never reference a local sample library
  at runtime. Reuse a suitable clip until a distinct recording is supplied.
- Resolve a cue from the completed action. Use an item-specific override first,
  then its category, then the shared action default. Null inherits and Cue.Silent
  explicitly suppresses playback. Put overrides in the resolver so a new screen
  cannot change what an item sounds like. Keep clip references out of save data.
- Route backpack and stash commands through InventoryActions for pointer and
  keyboard input. Item moves, merges and rotations inherit ItemPickup. Emit once
  per successful change or batch. Keep previews, retries, unchanged placements,
  cancellations, failed actions, simulations and restoration silent. A duffle
  reaching capacity is a separate event. Play physical drops only after spawn.
- Use ActorSounds for each actor's head and sight transitions, CombatSounds for
  equip and impact outcomes, Footsteps for movement and SetDoor for door changes.
  Share these paths across player and NPC interactions where applicable. Resolve
  an impact once. Dead flesh still counts as flesh and cannot award another kill.
- Use SpatialSound for effects and SceneMusic for music and exit stingers.
  Keep world sources at the actor or contact point. Center UI and player alerts.
  Preserve per-actor grunts, shared pickup and weapon-switch interruption, the
  three-second alert cooldown and the independent volume controls. Stop loops
  on exit or cancellation. Never derive gameplay Noise from playback or volume.
- Extend AudioTests and AudioPlaybackTests for new defaults, overrides and
  exceptions. Run make test-edit and make test-play in isolation. Check both
  input paths, distance, facing, repetition, interruption and slider behavior
  when relevant. State which results were heard and which were automated.

## Save coverage

Apply the root AGENTS.md save-file review to every change here. Check whether
the player should keep the affected state after extraction, a failed job and
a manual save followed by a restart. Include changes to defaults and item
definitions that could alter how old saves load.

Follow PERSISTENCE.md for gameplay changes. Update CareerTests when the serialized
field list changes. Test old saves, new saves and rejected data before shipping a
schema change. Keep PlayerPrefs for settings and read-only legacy migration.
Never test writes against a player's live career.

Use “Discard” for permanent item removal in player-facing text. Reserve “Drop” for placing gear on the ground where it can still be picked up.

## Playable levels

Trace each new fixture to the equivalent San Rosario interaction before wiring
it. Reuse the actual input, effects, prompts and witness rules. Check the
following in the real career scene as well as any isolated test fixture.

- Enter from both ends with no tools. Reach public space without credentials.
  Inspect every opening from both sides, including the outside facade.
  At zero Heat, reserve officers must be invisible and untargetable.
- Private storage is illegal to access, even empty. Mark the action red and
  let witnesses react when access succeeds. Moving contents must not cause
  a duplicate report. Keep public store stock and pocket rules separate.
- Wire every glazed display to Royale's glass, damage and alarm path. Reserve
  cutters are not a generic container key. Fire through each window type and
  verify that shards, sound, witnesses and bullet continuation agree with
  the storefront. Test the adjacent frame and a second shot through the hole.
- Reuse the physical action's sound. Only an actual till rings. Test drawers
  containing cash, a zip bag, rigid lids and doors independently. Watch real
  opening and closing frames and listen to the cue before handing off.

When adding or revising a level, preserve its annotated overhead floor plan as
a project asset following ArtSource/AGENTS.md. Check the garage job selection,
retry, civilian routes, police navigation, loot and extraction for each layout.

## Inventory item assets

Every inventory item needs a physical pickup/drop model and a matching transparent
PNG thumbnail under Resources/JobUI. Include both when mocking new items.
Use the same silhouette, materials, angle, padding and scale as comparable items.
Keep labels, quantity badges, backgrounds and keycaps in the shared UI. Include
single and stacked artwork when the stack changes appearance. Keep source art
in ArtSource, pair imported files with .meta files, and check footprint, rotation,
drag previews, backpack and stash at actual inventory size before shipping.

## Player cover in robbery levels

Design a reachable solid cover position near each primary loot area and along
the way out. Mark it on new or revised floor plans. Use physical surfaces that
match the visible furniture. Attach CoverSurface to the solid BoxCollider or set
`"cover": true` on its room solid or collision part. Keep display names out of
gameplay decisions. Extend PlayerCoverTests for each new job. Consider both
sides, corners and an alternate angle. Leave movement and civilian routes clear.
C must allow a player close to the protected face to hide the camera and capsule
below the solid top. Standing should let the player see over a low counter.
Test incoming shots and sight across a counter at 3 m, the exposed side, moving
away while crouched, overhead clearance and jumping. A broken glass pane must
never be required to provide cover above the remaining base. Keep protection
directional through geometry. Do not grant a general damage immunity.
