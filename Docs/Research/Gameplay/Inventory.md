# Inventory and equipment ownership

**2026-12-21 · Project rules**

The authority here is the [career ownership table](../../../PERSISTENCE.md)
and [inventory actions](../../../Assets/Robbery/InventoryActions.cs). Tarkov is a
reference for the feel of carrying individual magazines. Our controls and
selection rules are local design decisions.

[Player ammunition](../../../Assets/Robbery/PistolAmmo.cs) uses item instances.
Loose rounds cannot fire. Reload keeps the fullest available magazine.
Cops share the weapon model and capacity, with independent job-only counts
and unlimited reserve. Keep simulation shots out of the player's inventory.
Test the player's loaded count before and after enemy fire, then verify the
separate death-loss rule. Preserve UUIDs when changing ownership.

## Searching people and employee access

The [Skyrim PC manual, Sneaking, Pickpocketing and Lockpicking](https://assets.ctfassets.net/rporu91m20dc/1poliwondakI2QwKQMY2QI/b79ecee4541dd1ba7c7a85b453f0e9b2/manual_skyrim-le_pc_en-us.pdf#page=10)
describes inspecting an inventory and choosing individual items while sneaking.
Here the player needs to tell why a theft succeeded while managing witnesses.
Use the existing rear arc, a clear ray and the actor’s sight check instead of a
hidden dice roll. Opening pockets counts as the illegal act. Other people who
see it respond through the existing witness system. The 1.45 m reach for a
standing actor and 2 m for looting are local tuning. Reconsider these if
players unexpectedly steal when trying to issue a threat.

Use the same paused two-grid controls as stash. Limit transfers to taking
items to avoid accidentally leaving player equipment on an actor who can flee.
Royale employees carry one staff key and one safe keycard between them.
The assignment rolls independently so both may belong to one employee.
The glass circuit stays independent from the safe alarm. Ordinary store
locks still use picks. Verify the same item survives a transfer, drop and
pickup, and that blocked transfers and repeated searches never create loot.

## Missions and ownership, 2026-12-23

A raw haul delta cannot distinguish two businesses, new loot and returned
gear. Use individual item identities and transient origins across the district.
When cash splits, copy its origin before it can merge. Check the units still
carried on exit. A second register or picking up the same bag again cannot
supply a second store. Mission items have to match the issued instance.
The pause menu shows progress on request. No additional live HUD is needed.

[Valve’s Stats and Achievements documentation](https://partner.steamgames.com/doc/features/achievements)
describes separate statistic definitions, controlled updates and progress
toward achievements. Here each save owns independent counters and one-time
entitlements. We use local data only. A platform achievement would span save
slots and could survive a deliberate rollback. No external SDK or code is used.

The baseline had manual typewriter saves, a Fence sell view, stack and grid
placement rules and a district grade. Reuse those boundaries. Check the new
MissionTests, CareerTests, MissionMenuTests, MissionBendTests and pause flow
in JobRegressionTests alongside both full suites. Revisit the default goals if
players do not understand the second stop or cannot find deferred gear.
