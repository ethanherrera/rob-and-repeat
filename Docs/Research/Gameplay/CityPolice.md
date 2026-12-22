# San Rosario police on foot

District implementation and background research, 22 December 2026. Standalone jobs keep the store response and exit rules.

## The moment to build

A witness sees you leave Royale heading east. You round a corner, cut back through the gardens and crouch behind a solid wall. Heat pulses. One officer runs past the corner while the other checks the next opening east. You hear their footsteps separate. You can wait, risk crossing the gap or head for 8/12. If you trip its alarm, someone can turn back. If you stay quiet, they can search the wrong block.

The crucial test is whether **two different hiding spots produce the same initial police decisions given the same evidence and random seed**. A new sighting, audible event or report can change those decisions.

## What the research supports

| Evidence | Application |
| --- | --- |
| [GTA V wanted level guide](https://thegta.wiki/wiki/wanted-level-in-gta-v/) documents flashing stars and search cones after visual contact breaks. This is a community account of player-visible behavior. | Make the change from pursuit to search unmistakable. Pulse the existing Heat indicator and use a radio cue. Keep police off the minimap for the first trial. |
| The public GTA V mod Better Chases+ tracks [individual witnesses](https://github.com/jglassmaker/GTAV-BetterChasesPlus/blob/master/Better%20Chases%2B/Witnesses.cs) separately from [chase escalation](https://github.com/jglassmaker/GTAV-BetterChasesPlus/blob/master/Better%20Chases%2B/BetterChases.cs). | Separate recognition, reports and severity. This is mod source. Rockstar's internal implementation is unknown. |
| Valve's [NextBot vision source](https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/server/NextBot/NextBotVisionInterface.cpp) maintains known positions and visibility status separately. | Freeze the last confirmed position and heading when sight breaks. An officer can follow a radio tip but needs personal sight to engage. |
| Michael Booth's [Left 4 Dead AI talk](https://cdn.akamai.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf#page=60) describes selecting unseen areas using potential visibility. | Vary approach streets while protecting players from seeing officers appear. |
| Damián Isla's [Third Eye Crime paper](https://cdn.aaai.org/ojs/12663/12663-52-16180-1-2-20201228.pdf) models how uncertainty spreads and visible empty space rules out locations. [Looking for Trouble](https://www.gameaipro.com/GameAIPro2/GameAIPro2_Chapter27_Looking_for_Trouble_Making_NPCs_Search_Realistically.pdf) discusses searches around cover and glances into openings. | Use street junctions and plausible hiding spots as a small set of candidates. An officer must see behind cover to clear it. |

## What fits this map

Outdoor route estimates on Darwin arm64, Python 3.11.5, 22 December 2026. Sampled [collision boxes](../../../Assets/Resources/MissionBendCollision.json) crossing heights 0.12–1.8 m, inflated each rotated footprint by 0.4 m per side, blocked the sales and rear footprints of all three stores and ran eight-direction Dijkstra on 0.5 m cells without cutting corners. Plan coordinates in metres east and south. Destinations are parking (51.5, 116) and garden exit (208.5, 26.5).

| Pavement outside | Parking | Garden |
| --- | ---: | ---: |
| Corner Shop (46, 73.5) | 45.6 m | 182.4 m |
| Royale (117.5, 56.5) | 97.4 m | 103.4 m |
| 8/12 (164.5, 55) | 142.7 m | 60.5 m |

These are approximate paths to exit centres. Unity traversal, exit radii, door delays and crowds were not timed. At [5.6 m/s sprint](../../../Assets/Robbery/PlayerMotion.cs) for [10 seconds](../../../Assets/Robbery/PlayerStamina.cs), the player could cover 56 m. Corner Shop to parking takes roughly 8.1 seconds at speed. Royale to 8/12 is only about 48 m. A single fixed arrival delay gives very different experiences across town.

## District rules

- Each shop owns its alarms and witnesses. A completed call can redirect the district even when the reported severity is lower than current Heat. A direct sighting takes priority. A player gunshot gives dispatch a location and at least Heat 2. Unobserved movement never updates the last sighting.
- [District dispatch](../../../Assets/Robbery/MissionBend.Police.cs) targets 2, 3, 4, 6 and 8 active officers at Heat 1–5. The first pair enters separately, then reinforcements follow in staggered pairs. Approach selection samples walking distances of 27–40 m first and expands to 65 m if needed. It excludes shop interiors, exits, proximity to the player and exposed viewpoints. A blocked spawn retries. When the entire response is over 44 m from a new report, a distant unseen support slot can be reassigned to the new area while the lead keeps travelling. The station has no special role.
- [District movement](../../../Assets/Robbery/Store.CityPolice.cs) reuses the officer rigs, animations, vision, footsteps, stun guns, fire control and arrest meter. The Royale guard remains local. One officer heads to the last fix. Others try offsets along the observed motion and check different branches during a search. Police can lose contact and investigate the wrong route.
- [City routes](../../../Assets/Robbery/CityRoutes.cs) use a 0.25 m grid in stable plan coordinates. A shared reverse flood finds connected approaches and waypoints from real collision boxes including rotated lots and swinging doors. Reuse the indoor maps for local occupants. Switching the active store changes the world transform without resetting the district.
- The first response has up to six seconds to approach before unseen decay starts. Confirmation ends that grace early. The existing [Heat clock](../../../Assets/Robbery/PoliceDispatch.cs) then drops one level per 5, 6, 8, 10 or 12 unseen seconds respectively. From five it takes 41 uninterrupted seconds to reach zero. A new confirmed sighting clears progress. The cooling segment flashes.
- [Both exits](../../../Assets/Robbery/Robbery.cs) require zero Heat and no arrest progress after that frame's detection. Waiting inside the exit radius is enough. A single receipt grades net loot against the combined budgets. Apply normal job losses on death, arrest or confirmed abandonment. See [career ownership](../../../PERSISTENCE.md).

## How officers search after losing sight

Previously the lead officer checked the last position for up to 12 seconds. Other officers picked straight-line offsets three or seven metres away and changed angles every four seconds. That excluded routes around corners and gave the group no memory of inspected ground.

The community [San Andreas wanted-system reconstruction](https://github.com/gta-reversed/gta-reversed/blob/master/source/game_sa/Wanted.cpp#L493-L555) separates pursuit membership from individual officer decisions. Keep our existing district roster and let one district search own the evidence. [Valve’s squad slots](https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/server/ai_squad.cpp#L545-L590) illustrate reserving a shared opportunity. Here the opportunity is a destination. [Isla’s occupancy maps](https://cdn.aaai.org/ojs/12663/12663-52-16180-1-2-20201228.pdf#page=1) spread uncertainty and eliminate visible locations. We use a sparse approximation to bound work on a 459,001-cell grid. These are design references only. No third-party code, licenses, plugins or runtime dependencies were added.

[DistrictSearch](../../../Assets/Robbery/DistrictSearch.cs) uses the route flood to choose up to 48 reachable points across four walking-distance bands. One officer checks the lead. Others reserve separated destinations. Their preference for the observed heading fades as the search spreads. An officer reaching a destination or seeing an empty patch at crouch height suppresses that patch for six seconds. Walls limit this effect. Reservations expire so a stuck officer cannot hold a route indefinitely. A fresh lead or door change rebuilds the search. All distances and timings are local tuning.

The candidate arrays are allocated once per district. Each quarter second at most 12 samples per officer enter the range and sight checks. This is a scoring heuristic, not a full probability simulation. It can miss narrow alleys. Revisit the sample density if players can reliably hide at an unexamined corner. Profile full Heat near a moving door before increasing the sample count. No audio, damage, Heat decay or saved data changes.

## When escaping feels impossible

The player reported that breaking away felt nearly impossible. A large response can make a robbery feel risky without every officer shooting or constantly replacing the lead. These are San Rosario rules. Standalone jobs keep their clocks.

- The unofficial San Andreas reconstruction separates [wanted budgets and pursuit membership](https://github.com/gta-reversed/gta-reversed/blob/master/source/game_sa/Wanted.cpp#L493-L521) from [individual pursuit tasks](https://github.com/gta-reversed/gta-reversed/blob/master/source/game_sa/Tasks/TaskTypes/TaskComplexPolicePursuit.cpp#L71-L121). Its [population entry point](https://github.com/gta-reversed/gta-reversed/blob/master/source/game_sa/Population.cpp#L1476-L1512) still forwards work to the original binary. It does not establish an exact spawn algorithm.
- In [CityPursuit](../../../Assets/Robbery/CityPursuit.cs), one, two, two, three or four officers close in at Heat 1–5. Direct sight and proximity to the last fix win assignments with a small preference for incumbents. Others approach to roughly 11 m and watch. Losing contact for 0.55 seconds ends sustained tracking. Beyond 5 m, reacquisition during pursuit takes 0.4 seconds of continuous sight. Searchers can still find the player.
- [Mike Booth’s Left 4 Dead slides, 65–72](https://cdn.akamai.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf#page=66) describe hiding spawns from survivors and choosing locations by role. [Quake III’s respawn selector](https://github.com/id-Software/Quake-III-Arena/blob/master/code/game/g_client.c#L242-L330) randomizes among distant options. Here, approach scores vary slightly after safety checks. Partners favor a shared approach, and heading directly into the observed escape route costs score. These preferences can yield to limited street geometry.
- [PC Gamer’s account of Cyberpunk rooftop spawns](https://www.pcgamer.com/cyberpunk-2077-hotfix-stops-cops-from-teleporting-behind-you-during-roof-crimes/) illustrates the risk of relying on facing alone. We reject arrivals within 20 m, require obstruction even behind the camera out to 30 m, and test current and recent views beyond that. A blocked wave can arrive late. Try a fast turn on an open road and at each exit.
- [Most Wanted's manual](https://db.hfsplay.fr/files/2020/06/19/Need_for_Speed_Most_Wanted_-_Electronic_Arts_0vIW4B3.pdf#page=4) distinguishes evasion from cooldown. We keep the existing flashing Heat step and use ordinary cover instead of authored hiding bonuses. From Heat 2, uninterrupted cooling takes 11 seconds after the initial approach window or loss of confirmed contact. A fresh report, suspicion or arrest progress can delay it.

All values are local tuning. No source was imported and no dependencies were added. Existing footsteps and radio remain the arrival cues. Check whether pairs sound close enough to locate before first contact. If partners still surround the player in narrow streets, compare a hard sector limit against delayed arrivals before raising distances.

## Playtest questions

Use [district police checks](../../../Assets/Robbery/Tests/PlayMode/CityPoliceTests.cs) and the [multi-shop run](../../../Assets/Robbery/Tests/PlayMode/MissionBendTests.cs) as regression coverage. For player testing compare a quick Corner Shop escape with lingering for the safe. Try doubling back from Royale to the gardens, then hit 8/12 while still wanted. Record time to first contact, whether the player understood why they were spotted and whether the next Heat step feels worth waiting for. Officer counts and approach distances are tuning values.


## Local verification

On 22 December 2026, isolated Unity 6000.7.1f1 on macOS arm64 passed 258 Edit Mode and 82 Play Mode tests. The nine historical combat rows matched across the two local Edit Mode runs. They measure the existing gun model, not city balance. The visual check used a parked player at the parking exit with Heat 2 at 900 × 506 and 900 × 562. The empty district receipt showed an F against $11,600. No new clips, save fields, navigation packages or third-party source were added. In-person chase difficulty, audio mix and Windows performance remain playtest questions.

The district search revision passed 102 Play Mode and 268 Edit Mode tests in isolated macOS runs. All nine historical combat rows matched the pre-change run. The new checks cover shared reservations, hidden movement, redirected leads and reachable search points around corners. These automated checks do not measure escape difficulty.

The pursuit pass on 22 December passed 271 Edit Mode and 104 Play Mode tests in isolated macOS copies. The same nine combat rows matched the 268-test baseline. Added checks cover handoff, Heat 2 cooling at the distant garden, brief glimpses, projected arc clipping and marker transitions. A separate Unity capture put a responder eight metres away, fired one shot and turned the camera away and back. The four frames showed no lingering streak. This did not reproduce the original prolonged fight or measure frame pacing. Unity Editor SearchDatabase logged an indexing exception during the capture, which completed.
