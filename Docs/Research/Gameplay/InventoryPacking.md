# Inventory packing

The useful result of sorting is room for the next large item. A six by six pack
and eight by twelve stash are small enough to search by cell. Sorting keeps the
item list, stack counts, bag contents, UUIDs and equipment intact. It only
changes slot rectangles in the chosen grid. Pocket and delivery grids are excluded.

[Jylänki’s MaxRects implementation](https://github.com/juj/RectangleBinPack/blob/master/MaxRectsBinPack.cpp)
compares rectangle placements with heuristics including short-side fit. Our
alternative uses a bit mask per row. Starting at the area lower bound, try to
fit everything into successively taller strips. At the first free cell, try
distinct shapes largest first, rotating non-square items, then try leaving a gap.
Keep like items in a stable order. A successful first strip leaves as many full
rows free below as possible when the search fits its budget. It does not optimize
for a particular future item.

The local budget is 6,000 search nodes per height. If a branch runs out, try
the next height up to the original bottom row. If no complete plan is found,
leave everything in place. Never write partial moves. Revisit the cap if a
dense stash stalls or repeated shapes leave avoidable holes.

Check both grids with a rotated two by three bag, loaded duffle and single item.
Verify a second sort is stable, action sounds only play on a change, and a tap
of F on medicine never takes a dose. The typewriter persists the existing slot
data. The sort gesture and UI selection are transient.
