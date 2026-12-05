# 1.2 Terrain styles

**What it does.** Turns a rough guide line into a natural-looking border. Six styles (fjord coast, smooth coast, mountain border, fragmented political border, river, rocky coast). Version 1 (step 5) was tuned by hand against three real places each; version 2 (step 6b: `FittedStyle`, `FittedSettings`, `FittedStyles`, `DetailLayer`, `InletCutter`, `MeanderWalk`) was fitted to real borders by the tool in `tools/StyleFitting`, and adds bigger shapes to a coarser guide (`GuideBends` counts the guide's pieces). Version 2 works in three stages: big shapes (optionally squared), then small detail laid along them, then inlets. Building blocks: `PlainMath` (sine, cosine), `SeededRandom`, `SmoothNoise`, `GuideFrame` (the guide as a ruler), `StyleTools` (sideways offset, domain warp), `CrossingFinder` and `CrossingRepair` (no self-crossing). `TerrainStyle` holds the shared steps; `StyleRegistry` lists every style version. `BorderRecipe` is what a file stores (guide, style, version, roughness, seed).

**What it may use / must not do.** May use: 1.1 Geometry. Must use plain arithmetic only (+ - * / and square roots; no Math.Sin, Math.Pow, System.Random), so Windows and macOS produce identical borders; `SameOnEveryComputerTests` checks this on both systems.

**Why it is built this way.** Decision 7: terrain styles over smooth noise. A released style never changes; improvements become new versions kept side by side in `StyleRegistry`, so old recipes rebuild the same lines. Ends never move, so borders still meet at their junctions.

**Sides.** Land is on the RIGHT of the guide as drawn on screen (y points down). Fjords cut into that side; draw the other way to flip them. An island coast drawn clockwise has its land inside.

**Not done here.** Skerries and enclaves (they are separate provinces); restyling an existing border (the "style brush", later).
