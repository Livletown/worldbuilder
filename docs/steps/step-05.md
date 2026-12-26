# Step 5 report: terrain style lab (4 December 2026)

## What was built
- **1.2 Terrain styles** (`src/1-Model/1.2-TerrainStyles/`): five styles,
  version 1, that turn a rough stroke into a natural-looking border:
  - **Fjord coast**: rough coast cut by long, narrow, winding fjords with
    side arms (`FjordCoastStyle`, `FjordBuilder`). Land is on the RIGHT of
    the stroke's direction (an island drawn clockwise has fjords cutting inland).
  - **Smooth coast**: long gentle curves and a few lopsided bays.
  - **Mountain border**: angular crest zigzags, notches, broad lobes.
  - **Fragmented political border**: wide wandering, salients, hooks, small wiggles.
  - **River**: meander bends (Langbein and Leopold's sine-generated curve
    with Kinoshita's skew), stronger loops at higher roughness.
  - Building blocks: `PlainMath` (own sine and cosine), `SeededRandom`
    (SplitMix64), `SmoothNoise` (Catmull-Rom value noise), `GuideFrame`,
    `StyleTools` (offset, domain warp), `CrossingFinder`, `CrossingRepair`,
    `TerrainStyle` (shared steps), `StyleRegistry` (all versions).
- **1.5 Map document**: `DrawLineCommand` takes an optional
  `BorderStyleChoice` (style, roughness, seed). The stroke's ends are
  snapped first, the style generates the line, and a styled line that
  would cut through borders the stroke did not cross, or touch itself, is
  calmed (roughness halved, up to 3 times, then kept as drawn).
  A styled border that stays one piece keeps its recipe (decision 8b);
  `MapEditor` keeps made recipes in the undo step (`IMakesRecipes`).
  `BorderCrossingCounter` counts crossings with existing borders.
- **3.2 / 3.3**: a "Line style" list (Exact, then the five styles) and a
  "Roughness" slider under the toolbar; the pen uses them for every new
  line, with a fresh seed each time, and says when it lowered the roughness.
- **Tests:** 335 in total (42 new): style rules on 5 guide shapes
  (straight, tight hairpins, curve, zigzag, closed loop) x 3 roughness x 8
  seeds: ends kept exactly, no self-crossing, same recipe same line;
  bit-exact fingerprints of one line per style, which matched on the
  Windows and macOS GitHub machines (CI run of the first commit), so the
  "identical on every computer" rule holds [established for those two
  machines]; realism measures; styled drawing, recipes, undo and redo; pen
  with a style. Version 0.0.7. File format unchanged.

## How the styles were tuned
15 real lines (3 per style) were extracted from Natural Earth 1:10m
(public domain): Norway (2) and Scotland for fjords; Namibia, Angola,
Mauritania for smooth coasts; Pyrenees, Andes, Alps for mountains;
Niedersachsen and Sachsen-Anhalt, Thuringen and Hessen, Belgium and the
Netherlands for fragmented borders; Prut, Rio Grande, Danube for rivers
(`tests/Model.Tests/TerrainStyleTests/References/`, with the script). Three
measures compare them with generated lines (`LineMeasures`): length ratio,
fractal dimension (Richardson's divider method) and largest deviation. At
roughness 0.5, each style's average over 10 seeds lies in a band around its
references, and a test keeps it there (rivers on length ratio only: the
real ones are whole-country rivers whose bends the data cannot show).
The comparison page is written by a test to
`artifacts/visual-tests/terrain-styles.html`.

## Independent review
A separate session checked the change with throwaway tests. No bug in
undo/redo, recipe attachment or cross-platform arithmetic. Findings:
- Fixed: deep fjords (and other styles at high roughness) could cut through
  borders the stroke did not cross, making extra slivers of provinces (now
  calmed, see above, and tested on 20 seeds); tight hairpin strokes often
  fell back to the bare stroke (repair now reaches further each round and
  the calmer retries go down to 12 % strength; hairpins added to the
  tests); a grid cell limit that made a near-zero-length guide very slow;
  a repeated last position kept by the repair; a function over 50 lines
  and an unused parameter in `FjordBuilder`; outdated comments in
  `BorderRecipe`.
- Also found while fixing: a styled line could pass so close to itself
  that the border graph glued the two parts (now checked with the graph's
  snap distance); a styled stroke ending near its own start is now closed.
- Written down, not fixed: overlapping parallel segments are not reported
  by `CrossingFinder` (the border graph's checks catch them when the line
  is added).

## Not done yet
- **The project owner's visual approval** of the five styles. Correction (5 December
  2026): the project owner chose "merge now, tune later", and the step was merged
  without that approval. The styles stay version 1 as they are; any tuning
  after his feedback becomes style version 2 (version 1 is kept in
  `StyleRegistry`, so borders already drawn do not change).
- Skerries (islands off a fjord coast) and enclaves: each is its own
  province, which a single border line cannot create.
- Restyling an existing border (the "style brush"), and keeping a recipe
  for a styled line that was cut into pieces.
- Speed [inferred from test timings, cloud machine, Debug build]: a fjord
  coast takes about a tenth of a second to generate, the other styles less.

## What to try
Install 0.0.7 once released. "New empty map", Draw tool, pick "Fjord
coast" in "Line style", draw a rough island clockwise: fjords cut inland.
Try the other styles across it, and the roughness slider. Ctrl+Z undoes a
styled line like any other.
