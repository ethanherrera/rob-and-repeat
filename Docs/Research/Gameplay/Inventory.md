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
