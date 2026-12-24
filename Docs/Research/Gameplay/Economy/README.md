# San Rosario loot and economy

Run `python3 Docs/Research/Gameplay/Economy/simulate.py` from the project root.
The Python model reads the game's merchandise, display, price and cash tables.
Seeds 1224 and 4724 reproduce these samples. It uses its own random generator,
so an individual sample will differ from Unity. See the [progression rationale](../MissionProgression.md).

## How often can I fill Shopping List?

[Availability](availability.csv) covers 50,000 rolls per route. The three drinks,
two cigarette packs and lighter appear together 9.46% of the time at Corner,
56.80% at 8/12 and 92.00% across both. One checkout item is displayed loose
and comes out of the same roll. The paired route rewards extra exposure.
The closest alternative is guaranteeing every item on each visit, which would
remove a reason to cross town.

[Repeat attempts](shopping.csv) models 5,000 fresh careers per route. Each attempt
has an independent **assumed** 65% chance of extraction. All required items
are taken, retained between successful visits and never sold. Median attempts
were 3 for Corner, 2 for 8/12 and 1 for both. The chance of completion within
three attempts was 59.62%, 79.68% and 93.22% respectively. Compare these with
human runs before changing the pools. Longer routes may lower survival.

## What can I bring home?

[Cash](cash.csv) samples each register and safe 50,000 times. The 8/12 safe caps
at $1,600 so each of its eight physical pickups fits one $200 stack. Bank bars
roll $1,000–$1,500 per bar with one appraisal for the four bars in a vault.
Existing gold keeps its old appraisal.

[Extraction](extraction.csv) applies the Fence rate to all rolled goods or
Royale display jewelry at hypothetical 40%, 65% and 90% escape rates.
Zero denotes a failed attempt. This is an upper bound for the merchandise
component alone. It excludes cash, bank gold, carried space, equipment costs,
barter, the Royale office and decisions to leave early. The ring guarantee
reserves one premium slot, and other slots can independently yield more.
A minimum of two in this sample does not guarantee two in play.

These are local balance experiments. The Unity tests cover inventory transfers,
hand-ins, full stash rollback, the sale confirmation and saved progress separately.
