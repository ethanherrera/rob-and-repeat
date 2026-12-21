# Game assets

Keep scenes, input bindings, rendering assets and future C# gameplay here.
Use the RobAndRepeat namespace. Keep editor-only code under an Editor folder.
Depend on packages declared in the project manifest. Keep credentials and local
configuration out of imported assets and player builds.

Run `make open` from the repository root to inspect the active scene. Keep each
asset paired with its .meta file when adding, moving or deleting it. Check the
Console, enter Play Mode and exercise the affected interaction. With Unity closed,
run `make verify` before submitting.
