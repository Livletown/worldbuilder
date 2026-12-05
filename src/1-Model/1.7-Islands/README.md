# 1.7 Islands

**What it does.** The island generator of step 13: from a centre and a size, it draws the outline of a natural-looking island (or of a whole group of islands, an archipelago), gives its coast a terrain style, and can split each island into provinces. A plan (`IslandPlanner`) is made first, without touching the map, so the window can show a preview and redo it with another random draw ("Re-roll"). Then ONE command (`AddIslandsCommand`) adds everything, so one Undo takes it all back.

**What it may use / must not do.** Uses the rest of set 1: geometry, terrain styles (the coast), the map document (drawing lines, `DrawLineCommand`) and splitting (`SplitPlanner`, `SplitProvinceCommand`, to cut an island into provinces). Must not know about screens or files. It never changes an existing province: an island that would cross or swallow an existing border is left out of the plan, and the preview says so.

**Why it is built this way.** An outline is a "star-shaped" ring: seen from its centre, every direction meets the coast exactly once. Its distance from the centre is a sum of a few smooth waves (low "harmonics", as in a Fourier series), so the shape is a lumpy blob that can never cross itself, whatever the random draw. The fine detail (bays, fjords, capes) comes from the coast's terrain style, exactly like a line drawn with the pen, so islands look like the rest of the map. Reusing the split tool for the provinces keeps one way of cutting land in the whole app.

**Repeatable.** Plain arithmetic only (`PlainMath` of 1.2) and the repeatable random numbers of 1.2 (`SeededRandom`): the same settings give the same islands on Windows and macOS (rule 7 of CLAUDE.md).
