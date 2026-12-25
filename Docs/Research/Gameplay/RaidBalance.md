# Raid balance

**2026-12-23 · Direction agreed. Tuning proposals for playtest.**

Ethan cleared the bank with starter gear by neutralizing the people inside,
collecting the on-site equipment and leaving after looting the reserve. He
also found little reason to use zip ties after a knockout. This is a reported
playtest. Record a repeatable baseline before changing the rules.

Before barter, the bank supplied cutters on site. The [relay](../../../Assets/Robbery/Robbery.Bank.cs) now needs a packed kit and the order from Supplies. The
[health system](../../../Assets/Robbery/ActorHealth.cs) keeps knocked-out
actors incapacitated for the raid, while
[restraint requires surrender](../../../Assets/Robbery/Store.Witnesses.cs).

## What to borrow

- **Escape from Tarkov.** Battlestate's
  [Scav guide](https://www.youtube.com/watch?v=d7WZz57Jp2g) describes a
  raid with supplied equipment and loot that can feed the main stash.
  Its [Streets balancing notes](https://t.me/escapefromtarkovEN/4813) put rare
  loot behind locks, and its [trading and quests guide](https://www.youtube.com/watch?v=1363Zx2DPiQ)
  connects tasks to gear access. Apply this to the cost and purpose of a raid.
  A short 8/12 score can pay for everyday supplies. A targeted jewelry run
  can fund access to the bank reserve. Give the reserve a worthwhile baseline
  haul with room for a rare bonus.
- **Metal Gear Solid V: Ground Zeroes.** Konami's
  [Tactics manual](https://www.konami.com/mg/mgs5/gz/webmanual/xb1/en/p0080.html)
  explains that stunned or sleeping enemies can recover. Use a temporary
  state for blunt knockouts and let restraints prevent that recovery.
  Keep disabling injuries separate from temporary unconsciousness.
- **Payday 3.** Starbreeze's [December 2026 notes](https://www.paydaythegame.com/news/payday3/2026/12/update-3-12/)
  give a search and a full alarm distinct signals. Its
  [Fear & Greed notes](https://www.paydaythegame.com/news/payday3/2024/09/medicbag-update28/)
  describe different exits by approach. Give bank players a readable
  warning of a security check and an opportunity to take their current haul
  and leave. An off-site response should follow an actual report.
- **Hitman Freelancer.** IO Interactive's
  [planning write-up](https://ioi.dk/ko-kr/hitman/blogs/freelancer-you-are-in-control)
  puts equipment capacity and mission fit in the player's hands. Give a
  reserve tool a real bag cost and communicate the requirement before the
  player commits. Cash, lockpicks and more carrying space can each make a
  different run worthwhile.

## Progression decision

See [Missions, loot and barter](MissionProgression.md) for the broader mission
design, item eligibility rules and playtest questions behind this first trade.

Give each location loot that players can seek out for a known trade.
Keep cash sales at the fence so extracted jewelry has both a sale value
and a purpose in planning. Start with one recipe and two linked locations.

- **Royale Jewelry.** Guarantee one Diamond Ring from the existing
  [jewelry catalog](../../../Assets/Resources/Loot/Jewelry.json) in an
  authored case or reachable office spot. Vary the spot with the raid. Show
  the store's likely stock and the ring's trade use. The ring stays a single
  item and uses the existing fence payout.
- **Robme.** Exchange one extracted Diamond Ring for one reserve cutter
  kit. Stockpile rings or unused kits in the garage. The offer explicitly
  lists the item and quantity. Resolve the trade as one inventory operation
  so a full stash or a failed exchange preserves the ring.
- **Royale Bank.** Anyone can take a starter score at the tellers or try
  the office. Carry the kit to attempt the reserve. Keep the toolbox, wires
  and dial as the three stages. The toolbox contains the relay reference.
  Test spending the kit on the first committed cut, with the remaining
  cuts covered for that raid. Leaving before using the kit lets the player
  keep it if they extract. Failure follows normal inventory loss.

Try this repeatable preparation loop through the stores, with one-time
missions teaching it. Look at whether players bank a spare, choose to
sell a ring for urgent supplies, or take a quick bank score when they
arrive without a kit. Add more recipes once the first gives both locations
a reason to revisit.

## First pass to playtest

1. A temporary knockout gives the player time to cross a room or grab a
   nearby item. A restrained person stays down until freed. Let the player
   bind a surrendered or temporarily unconscious person. Cue recovery early
   enough to react and let recovered witnesses remember what happened. Use
   existing witness, body discovery and rescue rules.
2. Try a clearly signalled guard check-in at the bank as a second reporting
   path. A missed check-in gives a warning before a report. Give players
   an opportunity to leave or intervene from the security room. Use existing
   dispatch.
3. Tune a short 8/12 score against the cost of lockpicks, zip ties or a bag
   upgrade. Test 8/12 as a short stop on the way out of the district.

Recovery timers and check-in status are job-only. Use the existing career
inventory rules for the ring and kit. Verify the exchange, loadout,
extraction, loss and manual save round-trip.

## Comparison

Use the same starting kit and conditions for the old and new bank runs.
Record extracted value, time, first report source and timing, and whether
the player reached the reserve. Compare a loud partial bank run, a prepared
reserve run, and a short 8/12 run. Check whether a downed witness recovers
when left alone, stays down when restrained, or draws a report when another
actor finds them. Compare both ways to use the ring by fencing one and trading
another in separate test careers. Check that a used kit requires a
replacement for the next vault attempt, and that a successfully extracted
unused kit can be brought back. Include failed extraction in the comparison
of net value and recovery cost. Test timing, supply costs and alternate
layouts once both jobs give the player a reason to return.


## First playable exchange, December 24

One of nine premium pads holds a guaranteed ring. Other pads retain their
normal rolls. Robme takes one ring for a single kit. A jewelry roll costs
$1,000 or $900 and ruby earrings. These are initial local prices. The first
attempt consumes the kit even on a wrong cut. Check whether repeated trips
feel worthwhile, whether ring supply exceeds demand, and whether players
notice the trade before selling. Keep the teller route open with starter gear.

## Starting another job after a loss

ROB-7 and ROB-9 use two complementary rules. Players choose which small items to
protect in four pocket cells. After an escape, death or arrest, the garage
replaces only missing essentials. Abandoning keeps pocket contents and skips
the refill. A player who already owns a larger cash bag or a loaded magazine
gets credit for it. The compact bag in the shop always costs $500.

The quantities are our tuning choices. Compare a broke career after two losses
with a partial haul and a stocked stash. Check whether players can start again,
notice the receipt, find overflow in Rewards and still value paid upgrades.
The refill is a supply grant. It earns no raid loot, mission credit or purchase
statistics.
