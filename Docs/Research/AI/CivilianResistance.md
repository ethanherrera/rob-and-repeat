# Civilian resistance

The player should have a brief, readable chance to react when an apparently ordinary witness fights back. Crowds should still usually panic. A full shop should not multiply the chance of a hidden pistol.

## References and decision

Mike Booth's [The AI Systems of Left 4 Dead, slides 78–86](https://cdn.akamai.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf#page=78) describes controlling population to vary pressure. We use a single fixed visit roll instead of a director that adapts to player stress. [Choosing Effective Utility-Based Considerations](https://www.gameaipro.com/GameAIPro3/GameAIPro3_Chapter13_Choosing_Effective_Utility-Based_Considerations.pdf) informed the distinction between eligibility and preferences. A finite sequence is enough here. Visibility, ownership, restraint and physical reach are hard requirements. Nerve influences hesitation and surrender.

These are design references only. No imported code, third-party assets or new Unity dependency. Keep civilian knowledge local and reuse the existing world collision, shot resolution, navigation and actor animation layers. Preserve civilian crime classification and police timing.

## Local playtest settings

One ticket out of 100 is drawn once. Three tickets belong to Market and ten to Royale. No tickets belong to Corner. Missing shops leave their tickets empty. 60% of opponents use fists. A pistol is 3% of Market opponents and 12% of Royale opponents. All remaining opponents carry knives. A district visit has a 1.29% probability of an armed civilian carrying a pistol.

Compare the existing nine police benchmark rows with the same seeds and test block, theft, failed attacks, sight loss, damage interruption and surrender. The baseline is the current checkout before the shared shot refactor. Revisit if players die before seeing a draw, if civilian attacks coincide too often with police bursts, or if spare weapons undermine the economy. Check spatial cues and silhouette while moving in a real shop.
