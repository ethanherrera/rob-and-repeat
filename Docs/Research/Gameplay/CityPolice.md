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

- Each shop owns its alarms and witnesses. A completed call can redirect the district even when the reported severity is lower than current Heat. A direct sighting takes priority. A nearby civilian or guard can report gunfire at its original position for Heat 2. Interrupting all callers prevents that report. A police eyewitness can report immediately. A reported killing raises Heat to at least 3. Unobserved movement never updates the last sighting.
- [District dispatch](../../../Assets/Robbery/MissionBend.Police.cs) targets 2, 3, 4, 6 and 8 active officers at Heat 1–5. New foot units mobilize for three seconds. The first pair enters separately, then reinforcements follow in staggered pairs. Approach selection samples walking distances of 40–55 m from the street target first and expands to 75 m if needed. Both the player and the street target must be at least 32 m away. It excludes shop interiors, exits, proximity to the player and exposed viewpoints. A blocked spawn retries. When the entire response is over 44 m from a new report, a distant unseen support slot can be reassigned to the new area while the lead keeps travelling. The station has no special role.
- [District movement](../../../Assets/Robbery/Store.CityPolice.cs) reuses the officer rigs, animations, vision, footsteps, stun guns, fire control and arrest meter. The Royale guard remains local. One officer heads to the last fix. Others try offsets along the observed motion and check different branches during a search. Police can lose contact and investigate the wrong route.
- [City routes](../../../Assets/Robbery/CityRoutes.cs) use a 0.25 m grid in stable plan coordinates. A shared reverse flood finds connected approaches and waypoints from real collision boxes including rotated lots and swinging doors. Reuse the indoor maps for local occupants. Switching the active store changes the world transform without resetting the district.
- The first response has up to twelve seconds including mobilization to approach before unseen decay starts. Confirmation ends that grace early. The existing [Heat clock](../../../Assets/Robbery/PoliceDispatch.cs) then drops one level per 5, 6, 8, 10 or 12 unseen seconds respectively. From five it takes 41 uninterrupted seconds to reach zero. A new confirmed sighting clears progress. The cooling segment flashes.
- The [assigned exit](../../../Assets/Robbery/Robbery.cs) opposite the random start requires zero Heat and no arrest progress after that frame's detection. Waiting inside the exit radius is enough. A single receipt grades net loot against the combined budgets. Apply normal job losses on death, arrest or confirmed abandonment. See [career ownership](../../../PERSISTENCE.md).

## Storefront containment

A report inside a San Rosario shop brings patrols to the pavement. The public [timestamped gameplay comparison](https://www.gamebrief.net/gta-6/gta-6-gang-hideouts-robbery-opportunities) describes both immediate and delayed entries at gang locations. Those observations suggested a warning phase. They do not establish a universal GTA rule or a timer. Our timings and geometry are local choices.

- Responders take offset positions beside the storefront, keeping the central doorway free as a destination. The first officer within 12 m of the entrance triggers the radio and a written command for a nearby player. The indoor guard retains its own behavior. Police do not storm the shop. A fresh sighting outside resumes pursuit. An unseen departure does not tell the squad where the player went.
- At Heat 1 officers hold without firing tasers inside. At Heat 2 and above, a confirmed target visible through glass or an opening permits normal pistol fire from the perimeter. Keep personal sight, the clear muzzle check, the shared burst budget and normal weapon timing. The previous 8, 5 and 2 second delays let players stand exposed behind a window after officers arrived. Revisit the firing rule if playtests find no viable route between cover and the exit.
- Shop window panes and display glass pass sight and bullets both ways. Each storefront pane breaks independently at the existing window frames. Only a fired shot shatters panes before its first solid or actor hit. Cases retain their sensors. Frames, sills, case bases, walls and closed doors remain cover. The movement barrier stays in place to preserve navigation and exits.
- The last Heat segment can only blink and decay outside every reported site's 18 m radius and out of police sight. Existing arrest, suspicion, sound and guard rules still apply. Returning to the radius pauses progress. A confirmed sighting resets it. The radius is a cooldown check only, never information for officers. Unrelated shops and street-only crimes have no such radius.
- Keep the radius specific to San Rosario. Standalone exit pads are inside this distance. Check the three different storefront rotations, blocked sight, return trips, perimeter shots, staggered arrivals, early exit, waiting, pursuit and extraction. Compare escape options at each store before tightening the perimeter. A recorded megaphone line can replace the temporary radio cue later.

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

Before the foot arrival changes, the 22 December storefront run exercised 240 isolated Play Mode scenarios with ten approach seeds at each of three shops, eight scenarios per seed, 50 ms simulation steps and a 40 s limit. All 30 stationary Heat 1 runs stayed wanted. No active patrol entered, no zone or sight check allowed cooling and no stationary lethal trial dealt early damage. The earliest damage was 8.75 s after arrival at Heat 3 and 2.8 s at Heat 5. The Royale guard could still arrest the player.

Heat cleared in 26/30 immediate Heat 1 departures, 15/30 Heat 2 sprints after five seconds, 14/30 Heat 2 sprints after twelve seconds, 0/30 Heat 2 walks after eight seconds and 15/30 Heat 3 sprints after nine seconds. Corner Shop cleared only 2/10 in each delayed Heat 2 sprint group. Revisit parking cover before raising pressure. These are scripted district paths without human steering, return fire, active cover use or an extraction transaction. Different starting conditions preclude a direct comparison to the previous street benchmark. The local replay and raw data are under `Builds/Reviews/ShopPerimeter`.

The isolated suites passed 274 Edit Mode and 112 Play Mode tests. All nine historical combat rows matched the pre-change run. The radio mix and human escape feel still need listening and playtesting.

## Foot response playtest

The player reported that officers appeared outside immediately. Keep the hidden approach selection described above and let the player see the final run down the street. A timer alone would still produce a sudden appearance at the door. The three-second delay, distance bands and twelve-second response window are local tuning. Existing footsteps and radio carry the response. There are no vehicle sounds or new HUD cues.

On 22 December, 240 isolated Play Mode trials covered eight routes, three shops and ten seeds. Across the 90 stationary trials the first officer spawned at 3.05 seconds, a median 43.84 m from the street target after the first step. Officers reached within 12 m of the doorway at 8.7–12.8 seconds (median 9.55). The clock starts at the alarm report, excluding any caller delay. All 30 immediate Heat 1 departures cleared Heat. Before the Heat 2 firearm change, leaving at 12 seconds at Heat 2 yielded 13 clears and 17 arrests. These scripted routes differ in severity and timing. They establish a playable escape window but do not measure human difficulty. Check whether footsteps are audible from inside and whether a player watching the street can anticipate the approach before adjusting distances.

## Street dispatch proposal · ROB-123

Someone standing near the scene could watch the closest officer turn away
while a distant partner ran to the report. Pursuit already ranks available
officers by distance, sight and continuity. Search was passing roster order
to the same decision. A distant repeat call could also replace the nearer
officer solely because they occupied the later slot.

The proposal gives the existing ranked lead the first inspection. Partners
continue to check separate branches. When every officer is distant, keep
the one nearest the new report and release at most one eligible, hidden
responder, preferring the farthest. The 44 m check, visibility safeguards
and mobilization delay still apply. Neither decision uses a hidden player's
position for the search destination.

[Rich Welsh, Game AI Pro 2, sections 27.3 and 27.4](https://www.gameaipro.com/GameAIPro2/GameAIPro2_Chapter27_Looking_for_Trouble_Making_NPCs_Search_Realistically.pdf)
distinguishes what triggers a search from how it proceeds. Our choice to
reuse the existing scorer is local. Straight-line distance can still favor
an officer behind a long wall. Compare a blocked street before introducing
another route calculation. No code, package or tuning values were imported.

In isolated Play Mode, place the two real responders 6 m east and 18 m west
of a robbery report on the street outside Corner Shop. Keep the player at
Garden. Reverse the roster slots and count 50 ms steps to the first officer
within the search inspection radius. Run the two StreetSearch cases in
CityPoliceTests. The same scene and controller gave the following results.

| Slot of closer officer | Original | Proposal |
| --- | ---: | ---: |
| 0 | 0.90 s | 0.90 s |
| 1 | 3.15 s | 0.90 s |

A second call near the Market now retains the nearer officer in both orders.
The original dropped them in slot 1. Test losing sight on a real escape next.
The faster first check could make an open street feel less forgiving. Heat,
weapons, voice and footstep triggers, incident counts and career data have
no rule changes. Automated timing does not measure perceived fairness.
