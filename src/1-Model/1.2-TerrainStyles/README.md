# 1.2 Terrain styles

**What it does.** Turns a rough guide line into a natural-looking border: seeded random numbers, smooth noise, the style recipes (fjord coast, smooth coast, mountain, fragmented political, river), a versioned recipe registry and the line generator.

**What it may use / must not do.** May use: 1.1 Geometry. Must use plain arithmetic only (no platform maths shortcuts), so Windows and macOS produce identical borders.

**Why it is built this way.** Decision 7: terrain styles over smooth noise. A released recipe never changes; improvements become new recipe versions, so old maps never change shape.

**What is here now (step 1).** Only `BorderRecipe`: what a border's line was made from (guide, style, style version, roughness, seed), so files can store it beside the final line (decision 8b). Generating lines arrives in step 5 (style lab, approved by Alban against reference images).
