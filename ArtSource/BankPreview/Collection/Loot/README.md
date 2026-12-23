# Royale Bank loot review

Open RoyaleLoot.blend. Frame 1 is closed and frame 70 is open. Select a camera and use the active camera view to inspect each station. The reserve door first slides inward, then sideways. The teller tray, two safe doors, deposit drawer 105, courier lid and vault are animated for review. Other numbered deposit trays have individual pivots. Cash uses linked instances of the game’s CornerShop/Bundle0 mesh. Inventory cash uses the existing JobUI/Bill icon. GoldBar.blend is the source for GoldBar.fbx, the transparent GoldBar.png inventory art and all linked bullion meshes. Only the safe and vault may contain bullion. Teller drawers contain only cash.

From the repository root, rebuild with Blender LTS.

```sh
blender -b -t 3 --factory-startup --python-exit-code 1 -P ArtSource/BankPreview/Collection/thumbnails.py
blender -b -t 3 --factory-startup --python-exit-code 1 -P ArtSource/BankPreview/Collection/loot.py
```

Safe bodies, hinges, reserve architecture, carts and cart bundles come from the project safe and vault libraries. Additional geometry uses the bank fixture palette. This is a standalone catalogue. Amounts, access rules, player interaction, inventory behavior and locations are undecided.
