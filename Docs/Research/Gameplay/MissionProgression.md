# Missions, loot and barter

**2026-12-24 · Design direction agreed.** The mission mix, examples, eligibility rules
and tuning below are proposals for playtesting.

## Why go back to the Corner Shop?

A player with $50,000 in the stash should still have a reason to visit a small
store. They know what it stocks, need a particular item and have a plan for it.
Once they find it, the safe in the back becomes a gamble. Is one more room
worth risking the item they came for?

Give each business recognizable merchandise. Let players learn where to go,
then vary the shelf, case, employee, security and traffic they encounter.
Future towns should add businesses with distinct supplies and jobs that send
players back across town lines. Keep public areas accessible on day one.
Put the biggest rewards behind preparation, access items and linked security.
Leave a worthwhile smaller robbery available with starter gear.

Use the mission board for career progression, Robme for purchases and repeatable
exchanges, and the Fence for selling selected quantities. Keep a single set of
mission unlocks. A player should be able to see what a scarce item is good for
before accepting a cash offer.

## Evidence and limits

| Source | What it supports | Application here |
|---|---|---|
| Battlestate Games, [Field Guide #5, Trading & Quests](https://www.youtube.com/watch?v=1363Zx2DPiQ) and [Labrys keycard barter announcement](https://t.me/s/escapefromtarkovEN?before=5856) | Tasks can unlock access to gear and a repeatable keycard trade. | Teach a trade through a job. Give the player a lasting reason to revisit the supplier. |
| Battlestate Games, [loot balancing and Labs access event](https://t.me/s/escapefromtarkovEN/4813) | Locked rooms can concentrate rare loot. An access requirement can change for an event. | Try room-level access first. Reserve whole-facility passes for later experiments. |
| Community [SPT quest reference, Quest Types and Quest Structure](https://github.com/sp-tarkov/wiki/blob/main/modding/references/quest-values.md) | One task label can cover several conditions. Its Debut example combines eliminations and hand-ins. | Separate the goal, qualifying conditions and reward when authoring a contract. |
| Community walkthroughs for [Shortage](https://tarkovhq.dev/quest/shortage), [Delivery from the Past](https://tarkov.help/en/quest/delivery-from-the-past) and [The Guide](https://tarkov.help/en/quest/the-guide) | Examples of qualifying item hand-ins, moving an objective between locations and survival across raids. | Vary what has to leave with the player, where it must go and when progress resets. |

The following twelve families are our synthesis of playable objectives. The
community documentation describes observed behavior and modding conventions.
Quest requirements can change between versions. Use the references for design
ideas and implement independently with the existing game systems.

## Mission archetypes

| Family | Rob & Repeat example | What earns credit |
|---|---|---|
| Collection | Supply five bottles of medicine | Hand in the requested quantity |
| Retrieval | Recover the 8/12 ledger | Extract with that specific document |
| Exploration | Locate a security office | Visit the designated room |
| Elimination | Defeat armed opposition | Record qualifying targets and circumstances |
| Delivery | Take a sealed package to another town | Preserve its identity between pickup and destination |
| Placement | Leave supplies at a designated drop | Commit the item at the correct destination |
| Marking | Tag three delivery vehicles | Count distinct targets |
| Survival | Escape three jobs consecutively | Track successful extractions and explicit reset conditions |
| Equipment | Deliver a requested equipment set | Validate the contents and configuration |
| Economic | Fund a new connection | Complete a specified payment or sales target |
| Choice | Exchange a recovered item for cash or information | Commit one outcome and its consequences |
| Multi-stage | Find credentials, open a room, recover a target and escape | Track order and which steps survive a failed run |

**Robbery-specific objectives** should include intimidation, employee cooperation,
pickpocketing, sabotage, burglary, restraint, distraction, infiltration, escape,
fencing, bartering, clean robberies, reconnaissance and multi-store runs.
An employee who can perform a unique action gives the player a reason to keep
them available. A clean contract should have a clear definition of harm.

### Combine conditions sparingly

Start with “recover three diamond rings.” Choose a condition that changes the
player's plan. Require personal extraction, a particular location, a single run,
zero Heat, an equipment restriction, zero kills, a time limit, a particular
source, consecutive successful runs or limited carrying space. For example,
three rings across any number of runs rewards patience. Three in one visit
makes bag space and staying longer matter. Verify that the requested quantity
can actually spawn under the stated conditions.

## Item rules to test

| Requirement or use | Proposed rule |
|---|---|
| Ordinary hand-in | Accept eligible items already in the stash, including purchases when the brief allows them. Consume only the submitted quantity. |
| Found in raid | Require successful extraction of newly acquired loot. Bringing purchased gear through an exit should preserve its purchased origin. |
| Location-specific | State the source in the brief. Decide whether an earlier qualifying extraction counts or the job requires a fresh visit. |
| Quest-specific | Spawn a special objective while its mission is active. Restore a viable attempt after failure. |
| Unique item | Follow the actual item UUID through pockets, drops, bags, stash and hand-in. |
| Access item | Distinguish reusable room keys, consumable passes and credentials that expire on departure. State when a use is spent. |
| Barter item | Allow competing uses. A ring can fund supplies, fulfill an order or buy a kit. Show the trade before the player sells it. |

Make mandatory targets reliably obtainable somewhere the player can reach.
Vary their placement and protect them with meaningful obstacles. Reserve rare
rolls for optional finds. Keep common purchases useful after a loss. Prevent
buy-and-resell loops when expanding the Fence beyond jewelry.

**Merchandise candidates** for early stores include batteries, cigarettes,
energy drinks, alcohol, medicine, chocolate, small electronics, lottery tickets,
cleaning supplies and lighters. Before adding a shelf item, identify its source,
cash offer, footprint, possible use and at least one reason to keep it. Test a
small selection before committing to a full store catalog.

## First linked robbery

1. Find a diamond ring at Royale. Vary the reachable location of one guaranteed ring.
2. Extract. Decide whether to sell the ring, keep it or trade it at Robme for one reserve cutter kit.
3. Carry the kit to Royale Bank. Try spending it on the first committed cut.
   Allow extraction with an unused kit. Keep teller cash available to anyone.
4. Escape with reserve loot or settle for a smaller haul. A lost kit should have a repeatable replacement path.

See [Raid balance](RaidBalance.md#progression-decision) for the detailed proposal.
Test whether the first mission teaches the trade or permanently unlocks it.
An unlock makes the reward meaningful but delays the first prepared attempt.

## Career pacing

Use permanent main chains to introduce places, branching side jobs to unlock
optional trades, repeatable orders to support recovery, occasional special
contracts to change routes, and always-tracked mastery challenges for trophies.

An illustrative sequence starts with till cash and the Corner Shop office,
then a household supply order, a pickpocket job and the 8/12 ledger. Follow
with a Royale ring, the cutter exchange, bank records, a gold bar and finally
a cross-town delivery. Reuse existing missions where they teach the same skill.

**Proposed mix per 100 missions** for reviewing variety. These weights are
local hypotheses, neither measured Tarkov frequencies nor a production quota.

| Primary activity | Share |
|---|---:|
| Collection and hand-ins | 20% |
| Specific retrieval | 15% |
| Stealth and infiltration | 12% |
| Security and sabotage | 10% |
| Exploration | 8% |
| Multi-stage robberies | 8% |
| Civilian interactions | 7% |
| Placement and delivery | 5% |
| Survival and extraction | 5% |
| Combat and elimination | 5% |
| Economic and barter | 5% |

## Current project and next checks

The [mission catalog](../../../Assets/Resources/Loot/Missions.json) has ten
objectives including First Score, Double Dip, Missing Paperwork, Clean Hands
and Gold Standard. [MissionCareer](../../../Assets/Robbery/MissionCareer.cs)
handles prerequisites, completion and grants. [RaidFacts](../../../Assets/Robbery/RaidFacts.cs)
tracks job evidence. [FenceMarket](../../../Assets/Robbery/FenceMarket.cs)
quotes stashed jewelry by type and quantity. The [save ownership table](../../../PERSISTENCE.md#state-ownership)
distinguishes persistent items from temporary credentials and source data.

Start with the existing item definitions, store loot tables and mission catalog.
For a new objective, specify the action, item, quantity, eligible source,
time window, survival rule, hand-in cost and reward. Only introduce persistent
origin data when a later hand-in must prove provenance. Decide how old saves
qualify, then test round trips, mixed stacks, split quantities and bag transfers.
Compare this with checking origin at extraction and recording mission credit then.
The latter stores less data but cannot prove which physical item remains.

**Playtest protocol.** Start once with starter gear and once with a well-funded
stash. Ask each player to plan a reserve attempt. Record the chosen store,
why they went there, whether they left early with the ring, their cash versus
trade decision, and what they do after losing a kit. Repeat with a full stash,
a spare ring and an interrupted run. Verify a failed exchange preserves both
payment and rewards, and a reload cannot duplicate a grant.

**Results pending.** If everyone immediately sells the ring, compare the offer
with the expected reserve haul and check whether players saw the trade. If
everyone hoards rings, examine replacement difficulty. If players repeat a
clean run solely because a required item failed to appear, revisit placement.
Before expanding to another town, look for players choosing different stores
for different reasons at both wealth levels.
