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
