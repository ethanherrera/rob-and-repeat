# ROB-168 · Police entry in Play Mode

[Base 1ab8d5ee](https://github.com/ethanherrera/rob-and-repeat/commit/1ab8d5ee7be2c12060a74f8458c4f2a44942b8e1) and [fix cacf47ee](https://github.com/ethanherrera/rob-and-repeat/commit/cacf47ee1d99ab5af699360c1bde3d69c730f958) ran in the pinned Unity 6000.7.1f1 Editor. Captures use 1280 × 800 cameras in the Prototype scene. Every run used an isolated regression product and a synthetic career.

The [34 visits](visits.csv) and [136 starting positions](origins.csv) cover both arrivals at every career venue. The two slots in the first wave arrived at 3.05 and 3.70 seconds. The other two arrived at 8.50 and 9.75 seconds. Each slot started on exterior ground connected to both landing points on the original closed grid. At least one officer crossed the intended entrance on each visit. A guard assigned to hold position can remain outside.

## Dispatch and approach

The two dispatch replays use the same alarm, report point, field of view, time steps and random seeds on each revision. Unity's scene seed and the approach sampler both use 168. The fixed observer copies the game camera without moving the player. The Vesper gallery view uses the player camera. The fixture steps the real dispatch and officer movement every 50 ms while holding the visitor and resident patrol updates still. It raises the incident to Heat 3 at 5 seconds and renews the report from 12 seconds. The trailing number on each image is the simulation tick.

| Map | Observer setup | Base trace | Fixed trace |
| --- | --- | --- | --- |
| Maravelle, Main curb | Player at (−6.24, 0.03, 8.72), yaw 145°. Open action 17 after 10.50 s, then **hold open** after its opening animation. | [4 of 4 inside](before/dispatch-hotel.csv) | [First crossing at 14.30 s](after/dispatch-hotel.csv) |
| Vesper on the Quay, South ferry | Player at (−20.25, 0.03, −3.28), yaw 40°. Open gallery actions 1 and 3 after 10.50 s. These doors stay open normally. | [3 of 4 inside](before/dispatch-museum.csv) | [First crossing at 21.80 s](after/dispatch-museum.csv) |

| Approaching from outside | Crossing the threshold | Inside |
| --- | --- | --- |
| ![Hotel at 14.00 s](after/hotel-outside-280.jpg) | ![Hotel at 14.30 s](after/hotel-inside-286.jpg) | ![Hotel at 15.00 s](after/hotel-inside-300.jpg) |
| ![Museum at 21.50 s](after/museum-outside-430.jpg) | ![Museum at 21.80 s](after/museum-inside-436.jpg) | ![Museum at 22.50 s](after/museum-inside-450.jpg) |

## Route changes

Open and initially closed visits use the primary route. The latter open after 10.50 s. The detour visits start with the primary open and close it at 4.50 s while opening the alternative. Powered doors are held after opening in these three cases. The separate timed visits below use normal auto-close throughout. All credential gates stayed closed.

| Destination | Arrivals in seed order, 168 then 169 | Primary | Detour or interruption |
| --- | --- | --- | --- |
| Kitefin Cay | Curbside car, Cedar pier | [Terminal 2](after/reopen-airport168.csv), report well inside at (7.53, 0.07, 12.84) | [Apron 21](after/alternate-airport168.csv) |
| Maravelle | Main curb, Service lane | [Main 17](after/dispatch-hotel.csv) | [Service 18 then staff 1](after/alternate-hotel168.csv) |
| Copperlark | Bellwick steps, Crown Pass steps | [Observation 0](after/reopen-train169.csv) | [Dining 2 with the gangway open](after/alternate-train169.csv) |
| Sundog | Quay gate, Tender pickup | [Cargo A1, action 4](after/reopen-ship169.csv) | [Only entrance closed until 13.50 s](after/alternate-ship169.csv) |
| Vesper | South ferry, West launch | [Gallery 1 then 3](after/dispatch-museum.csv) | [Loading 19 then 10 and 8](after/alternate-museum169.csv) |

With the normal powered-door clock the fixture requests a legal opening at 3.75 s and every five seconds thereafter if closed. The first close finishes at 6.70 s. Officers wait through 8.70 s and can move again as the door clears. The traces record moving, shut and open states plus measured door penetration. Both [hotel arrivals](after/timed-hotel168.csv) ([second](after/timed-hotel169.csv)) and [airport arrivals](after/timed-airport168.csv) ([second](after/timed-airport169.csv)) crossed without penetrating a door. The airport's first curbside crossing was at 24.15 s as the panels finished opening.

## Controlled replays

These cases start the same officer at a fixed position on both revisions to isolate a collision or a path. They are separate from the dispatch counts above.

| Case | Base | Fix |
| --- | --- | --- |
| Hotel slider, service arrival. Walk from (0.55, 0, −2.05) toward (0.55, 0, 0.54), then move into the lobby after four seconds. | [Panel overlap reaches 0.338 m](before/controlled-hotel.csv) | [Zero overlap and ordinary closure after clearing](after/controlled-hotel.csv) |
| Vesper corner, West launch. From (24.25, 0, −14.50) head to the same gallery report with both leaves open. | [Stalls at the corner](before/controlled-museum.csv) | [Goes around the corner](after/controlled-museum.csv) and [crosses the gallery threshold](after/museum-doors-145.jpg). |
| Sundog pier, Tender pickup. Move along x = −24.75 from z = −26.25 to −23.40. | [Climbs 0.86 m in a tick](before/controlled-ship.csv) | [Clears the post on the same level](after/controlled-ship.csv) |
| Copperlark platform, Crown Pass steps. Give the resident guard five seconds of patrol, then approach a posted officer beside the carriage. | [Turns into the wall](before/lane-train.csv) | [Uses the free side and crosses at 0.95 s](after/lane-train.csv) |
| Sundog approach, Quay gate. A posted officer blocks the lane until ordered to walk at 6.30 s. | [Waits behind the officer](before/lane-ship.csv) | [Waits without contact, resumes and crosses at 7.25 s](after/lane-ship.csv). The closest separation was 0.656 m. |

| Occupied at 3 s | Cleared at 4.5 s | Shut at 8 s |
| --- | --- | --- |
| ![Slider stays open](after/hotel-face-060.jpg) | ![Officer clears sensor](after/hotel-face-090.jpg) | ![Slider closes](after/hotel-face-160.jpg) |

| Waiting at 6.25 s | Following at 7 s | Through A1 at 7.25 s |
| --- | --- | --- |
| ![Waiting by the rail](after/ship-peer-walk-125.jpg) | ![Following toward A1](after/ship-peer-entry-140.jpg) | ![Entering cargo](after/ship-peer-entry-145.jpg) |

The traces contain simulated responder positions in metres and elapsed simulation seconds. Use the slot and origin to follow one officer. A fixed camera image alone cannot show how the officer got there. The largest horizontal move in the route matrix was 0.266 m, the largest vertical change 0.14 m. No shut or locked door was crossed. Geometry probes also saw low curb, sill and stair contacts and occasional shoulder contact between officers. A single-file lane can stay occupied while a teammate holds a post.

The normal game keeps San Rosario perimeter orders. Both Garden and Parking starts at Corner Shop, 8/12 Market, Royale and the bank produced 32 exterior starts without entering a shop or the bank. Guard-only Alpha runs through the isolated Editor fixture. No public title picker is exposed. Each career venue has one exported layout on this revision. These observations cover the game at runtime, with no change to authored levels, saved state or combat tuning.
