# Royale Fine Jewelry

RoyaleShowroom.blend is the independent 16 × 10 m room.
RoyaleHall.blend contains an appendable staff corridor collection. Open
RoyaleAssembly.blend to inspect the complete set. Append RoyaleRestroom,
RoyaleJanitor and RoyaleOffice as individual collections from their own blend
files. The Robme safe and cameras are shared hardware. The cameras and alarm button are decorative. Opening the safe arms the normal building alarm.

The room JSON uses the established metre convention, with Blender X/Y/Z
corresponding to room X/Z/Y. The showroom owns the front wall of the hall.
The private double door and single staff door have separate hinge pivots.
The office has its own locked wood door. The other rear doors are unlocked. Preview origins on the floor are
(2.79,10) for the hall, (-0.52,12) for the bathroom, (2.79,12) for the closet
and (6.1,12.1) for the office. Use the stand-mounted safe at (7.12,15.18,0.45).
The Unity export adds routes for the second associate and three shoppers. The first associate patrols behind the till. Both use the civilian profile and shared reactions.

## Collection interaction

Each freestanding display instance owns a unique stackId. Its collection has
one non-rendering JewelryStack volume covering the tray. Aim at exposed
jewelry through a broken pane. Intact glass, cabinet bodies and decorative
wall mounts do not start collection. Do not require targeting individual
pieces. Use the safe/register hold interaction, its shared E keycap, range,
progress bar, timing, full-pack feedback and cancellation behavior. Show
“Hold to take jewelry” and “Case empty”. Continue collecting from that case
while held. Remove a piece only after a successful inventory transfer.
Keep per-case progress separate even when cases share a mesh. Loop JewelryLoot
only while collecting. JewelryDrop is for successful physical inventory drops.

## Rebuild

Run from the project root. Keep the six jewelry models, case source blends,
equipment files and existing room FBXs in place.

    python3 ArtSource/Jewelry/Showroom/metadata.py
    blender -b -t 5 --factory-startup --python-exit-code 1 -P ArtSource/Jewelry/Showroom/build.py

    blender -b ArtSource/Jewelry/Showroom/RoyaleAssembly.blend --python-exit-code 1 -P ArtSource/Jewelry/export.py
    blender -b --python-exit-code 1 -P ArtSource/Jewelry/associate.py
    sips -s format jpeg -Z 1100 ArtSource/Jewelry/Showroom/Interior.png --out Assets/Resources/JobUI/RoyaleBrief.jpg

Capture plan.html at 1360 × 1240 into ArtSource/FloorPlans/Royale.png.
