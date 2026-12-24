# Royale Bank

The branch gives players a short teller robbery and a deeper reserve job in the same building. Any player can enter. The baseline walkthrough had static money, an open vault, and no actors. The reference is the reviewed RoyaleReview scene and ThreeStages puzzle.

## Interactions

Unity documents that [Collider.Raycast](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Collider.Raycast.html) tests one collider. Bound each test by the nearest ordinary gameplay hit and use [QueryTriggerInteraction](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/QueryTriggerInteraction.html) to include interaction volumes without making the note or cash solid. The closed vault is a solid shared with CityRoutes. Recheck the walk and occlusion tests when moving desks or changing reach.

The close-ups use the existing live lockpicking simulation, so pausing time inside the puzzle cannot evade arrest. The card lives in Records. A three-ring entry is judged as a whole. No code reminders or objectives are pinned to the HUD. A wrong cut reports the branch to district dispatch. Silencing the circuit prevents future sensor reports and preserves existing Heat and witness calls.

## Local tuning

The [existing resistance system](AI/CivilianResistance.md) provides the two bank security roles with a sidearm, a visible draw and the standard surrender and ammunition rules. Ordinary bank guests do not roll extra fighters. Test with a visible weapon, unarmed trespass, a failed cut and a silent approach. Guards use the same perception limits as witnesses. If the uniforms or response are ambiguous, revisit visual identification before increasing damage.

Teller and office cash, safe stacks and four $550 reserve bars are starting values. Compare extraction rate, haul and the usefulness of a short stop before tuning. The gold goes through the current valuables bag and fence. The mission checks the bar's raid origin independently of price, including after repacking. No new services, dependencies or external assets are required.
