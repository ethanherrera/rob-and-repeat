# Rob & Repeat

Rob and Repeat is a first-person extraction roguelite project for macOS and
Windows. This repository contains the Unity Universal 3D starter project.
The scene has a camera, a directional light and a global volume. There is no
playable game yet.

## Open on macOS

1. From the repository root, run `brew bundle install` and `git lfs install --local`.
2. Launch Unity Hub, sign in and activate your license. Install the editor
   pinned in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt) and choose
   Apple silicon on an Apple silicon Mac. Windows Build Support (Mono) is
   optional for local editing.
3. Run `make setup` to check the tools and license, then `make open`. Review
   Unity's editor terms on first launch. Allow the package import to finish.
4. Open [Prototype](Assets/Scenes/Prototype.unity) if the editor starts on
   a different scene. Check the Console for errors.

The repository root is the project folder to add in Hub. No Unity Cloud link
or project credentials are required. The desktop quality profile uses URP.

## Optional art tools on macOS

Run `WITH_ART=1 brew bundle install` to include Blender LTS on Apple silicon.
Check the installation with `blender --version`.
Keep editable Blender files outside `Assets` and export FBX models into
`Assets` so Unity can import them without Blender installed. Git LFS tracks
both formats.

## Check the project

With the editor closed, `make verify` imports the project in batch mode and
writes the editor log to `Logs/import.log`. This check does not build a player.
Keep asset metadata, package resolutions and project settings in version
control. Unity regenerates its local caches.
