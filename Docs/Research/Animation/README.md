# Weapon poses and locomotion

**2026-12-21 · Project evidence**

[Valve's publication index](https://www.valvesoftware.com/en/publications)
lists Joe van den Heuvel's Character Locomotion in Half-Life: Alyx as a
reference for further study. The following rules come from our own code
and Play Mode inspections.

[Officer pose](../../../Assets/Robbery/Store.Lethal.cs) solves each arm to
the grip and separates facing from navigation. A frontal capture once hid a
floating pistol. Inspect front, side and three-quarter views while pivoting,
moving, recovering, reloading and lowering the gun. Compare the muzzle with
the actual firing direction. Verify grip contact through recoil and make sure
returning to tasers restores the original forearm angles. Check both officer
variants before revising the rig.
