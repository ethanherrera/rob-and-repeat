# Rob & Repeat equipment

These are standalone art assets. Each Blender file has a matching FBX with metric scale, named parts and the game's Swatch materials. The Icons folder contains transparent PNGs. No scene placement, input, colliders, animations or gameplay scripts are included.

| Model | Parts and intended use |
| --- | --- |
| Wallet | Royale leather cash wallet. Use WalletVertical and WalletVerticalEmpty for the 1 × 2 grid view. Hide Banknotes when empty. The proposed limit is three $100 stacks, or $150 per cell compared with the compact duffle's $250 per cell. |
| ZipTies | The Robme pack contains Strap1 through Strap3 and Sleeve. ClosedTie is a separate loop variant shown beside it for review. Hide the unused variant. |
| SilentAlarm | Housing sits against the mounting plane. PushButton and Indicator are independent. The button faces Blender +Z. |
| SecurityCamera | WallBracket mounts at Blender Y = 0. PanJoint turns around Z. CameraBody tilts about X with Lens and StatusLight as children. |
| Lockpicks | Robme ToolSleeve, HookPick, RakePick and TensionTool are separate meshes. Each tool has its own transparent render and grip pivot. |
| LockCylinder | Escutcheon is fixed. LockPlug rotates independently around its centre. |

From the Unity repository root, use Blender LTS to regenerate and check the files. The generator reads the shared garage mesh helpers and the Barlow font already in the project. The Royale wallet uses the same macOS Brush Script font as the typewriter. The exported lettering is mesh geometry. To rebuild a selection, append model names after two hyphens, for example `-- Wallet SecurityCamera`.

```sh
blender -b -t 6 --factory-startup --python-exit-code 1 -P ArtSource/Equipment/build.py
blender -b -t 2 --factory-startup --python-exit-code 1 -P ArtSource/Equipment/check.py
```

The check compares part names, parent relationships, pivot positions and world bounds after FBX reimport. It also checks render dimensions and transparency. The packed models and PNGs can be used without running the generator.
