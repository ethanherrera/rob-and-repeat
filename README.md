# Rob & Repeat

Rob & Repeat is a first-person extraction roguelite prototype. Press Play to
open the main menu. New Game starts in the garage with one empty duffle on
you, another in the stash and no cash. Load Game appears when a valid save
exists. The Royale typewriter saves to one of three slots. Returning to the
main menu discards progress since the last manual save.

## Play the first job

Click the Game view to focus it. In the garage, face the orange door and
press E, then Enter to start the job. Gameplay locks the mouse to the center dot.
Esc pauses and releases the pointer. Press Esc again or click Resume to return.
Walk with WASD and aim with the mouse. While moving forward, tap either Shift
key to toggle sprint. Forward diagonals keep sprint speed. Releasing W,
moving backward, pausing, or opening the backpack cancels sprint.
Press Space to jump onto the counter. Tap C to toggle crouch. Crouching
slows movement and cancels sprint. With room overhead, tap Shift while moving
forward to stand and sprint, or press Space to stand and jump.

Press 1 for the kitchen knife or 2 for the R-19. Either mouse button skips
the switch. With the knife, the same click swings (left) or stabs (right).
With the R-19, tap left click for one shot or hold to fire every 0.2 seconds. Press R
for a two-handed reload. Ammunition is unlimited.

Three R-19 body hits or one headshot defeat an actor. A knife swing takes
three hits from the front or sides and two from behind. A stab takes two
from the front or sides and one from behind. The rear arc spans 120 degrees.
Knife hits resolve at contact within 1.85 metres. Solid cover blocks attacks.

A visible gun raises suspicion in the cashier's 110-degree forward cone.
The question mark fills orange over 1.5 seconds. Break sight with cover or
switch to the knife to drain it. Turning away alone does not hide the gun.
When the cashier is off screen, a chevron around the crosshair points toward
him. A brief exclamation mark means he has panicked for the rest of the run.

Aim at the cashier up close and press E to compliment him. He smiles for
about a second. A gunshot anywhere in the shop makes him panic. He must see a missed knife
attack to react, but any surviving hit makes him panic immediately.
Hits flash red, and a defeated actor
falls under physics without blocking the player. With a gun equipped, press F at the same range to
threaten him, even while he is panicking. He opens the register and puts the remaining stacks on
the counter one at a time. Hold E on the pile to take one stack every 0.15
seconds. You can do this while he works. Extra stacks stay
on the counter. Once the drawer is empty he panics briefly, then hides in the back corner.

To rob the till yourself, go behind the counter, aim at the drawer front and press E. Once the drawer
is fully out, aim down at the cash or the top of the tray and hold E to
take one $100 stack every 0.75 seconds. Release E or look away to stop. Six of the eight stacks fill the backpack.

Press Tab to pause and manage the bag. Drag a stack to move it, press R while
dragging to rotate it. Hover over a stack and press Q or right-click to
review a discard. Press Q to confirm permanent removal or Esc to cancel.
Press Tab again to resume. Leave through the front doorway behind the starting
position at any time, even with $0. Press Enter to play again.

## Open on macOS

1. From the repository root, run `brew bundle install` and `git lfs install --local`.
2. Launch Unity Hub, sign in and activate your license. Install the editor
   pinned in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt) and choose
   Apple silicon on an Apple silicon Mac. Windows Build Support (Mono) is
   optional for local editing.
3. Run `make setup` to check the tools and license, then `make open`. Review
   Unity's editor terms on first launch. Allow the package import to finish.
4. Press Play and verify [Main Menu](Assets/Scenes/MainMenu.unity) opens.
   Check the Console for errors.

The repository root is the project folder to add in Hub. No Unity Cloud link
or project credentials are required. The desktop quality profile uses URP.

## Optional art tools on macOS

Run `WITH_ART=1 brew bundle install` to include Blender LTS on Apple silicon.
Check the installation with `blender --version`.
Keep editable Blender files outside `Assets` and export FBX models into
`Assets` so Unity can import them without Blender installed. Git LFS tracks
both formats. To regenerate the store model from the repository root, run
`blender -b -t 2 -P ArtSource/store.py`. This replaces the exported FBX.
Run `blender -b -t 2 -P ArtSource/grip.py` to rebuild the right glove and sleeve.
In Play Mode, select Weapon View under the camera to adjust Grip Position
and Grip Angles. Copy preferred values into WeaponView.cs to keep them.

## Check the project

With the editor closed, `make verify` imports the project in batch mode and
writes the editor log to `Logs/import.log`. This check does not build a player.
Keep asset metadata, package resolutions and project settings in version
control. Unity regenerates its local caches.
