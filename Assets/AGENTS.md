# Game assets

Keep scenes, input bindings, rendering assets and future C# gameplay here.
Use the RobAndRepeat namespace. Keep editor-only code under an Editor folder.
Depend on packages declared in the project manifest. Keep credentials and local
configuration out of imported assets and player builds.

Run `make open` from the repository root to inspect the active scene. Keep each
asset paired with its .meta file when adding, moving or deleting it. Check the
Console, enter Play Mode and exercise the affected interaction. With Unity closed,
run `make verify` before submitting.

## UI and interaction consistency

Before adding or changing a screen, inspect the closest existing interaction in
Play Mode. Compare garage prompts with the store doors and safe, and compare
storage with the job backpack. Use the shared InteractionUI helpers for the
crosshair, bottom-centred prompts, keycaps, buttons, grid cells and menu pointer.
Keep the existing Barlow fonts, JobUI art, palette and reference-space scaling.
Extend the shared control when a pattern changes so both locations stay aligned.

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

## Save coverage

Follow PERSISTENCE.md for gameplay changes. Update CareerTests when the serialized
field list changes. Test old saves, new saves and rejected data before shipping a
schema change. Keep PlayerPrefs for settings and read-only legacy migration.
Never test writes against a player's live career.

Use “Discard” for permanent item removal in player-facing text. Reserve “Drop” for placing gear on the ground where it can still be picked up.
