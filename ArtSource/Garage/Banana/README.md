# Banana workstation

Standalone art source for Rob & Repeat. One Blender unit is one metre.
The desk faces Blender −Y and the worktop is 0.78 m above the floor.
The workdesk origin is at floor centre. The assembly is about 1.60 m wide,
0.80 m deep including the cable, and 1.39 m high.

Open BananaDesk.blend for the editable meshes and both packed screen materials.
The FBX uses BananaDesktop.png by default. Keep it beside the FBX.
The Display mesh has a 0–1 UV rectangle measuring 640 × 360 mm. Assign the
RobmeShop material to that mesh for the second look, or use RobmeShop.png
as the replacement texture. Both images are 1440 × 810.

RobmeShop.html is a static source page with embedded Barlow fonts and the
existing Robme duffle artwork. Render at 1440 × 810 and 100% browser zoom.
The $500 price and $2,400 balance are examples. No input, commerce, collision,
placement or save behavior is included.

From the project root with Blender LTS, regenerate the model and studio renders
with the commands below. The preview checks an FBX reimport in Blender and
writes review images under Builds/Previews/Banana. No Unity project import is needed.

```sh
rsvg-convert ArtSource/Garage/Banana/BananaDesktop.svg -o ArtSource/Garage/Banana/BananaDesktop.png
blender -b -t 4 --factory-startup --python-exit-code 1 -P ArtSource/Garage/Banana/build_banana.py
blender -b -t 6 --factory-startup --python-exit-code 1 -P ArtSource/Garage/Banana/preview.py
```

## In-game storefront

The garage instantiates the FBX and its desktop texture from Assets/Resources.
Aim at the monitor and press E to open the single Robme listing. Click Buy now
or press Enter to deliver an empty duffle to the stash. Esc closes the page.
The $500 price, free replacement, available cash and delivery checks are owned
by GarageInventory. Save progress at the Royale typewriter.

To refresh the static UI artwork from the reference page, run
`python3 ArtSource/Garage/Banana/shop_ui.py /path/to/chromium` from the project
root using Chromium or its headless shell. The generated RobmeShop.png under
Assets/Resources/JobUI intentionally looks dark outside the linear Unity canvas.
Leave space for the runtime balance, price, feedback and button.
