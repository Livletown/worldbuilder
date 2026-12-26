# Step 6b report: drawing tools v2 (5 December 2026)

Step 6b is a step the project owner added on 5 December 2026, before step 7. It has two
parts: **A**, new drawing tools (this report, first PR), and **B**, more
realistic terrain styles fitted to real borders (added to this report by
its own PR, after the project owner's visual approval).

## Part A: what was built
1. **Lone lines are shown.** A line that belongs to no province (for
   example a coast drawn in three strokes, not yet closed) is drawn in
   orange, with an orange dot on each loose end. Drawing from one loose end
   to another closes it into a province, as before.
   Where: `ProvinceMap.FindLoneBorderIds`, `BorderCountAt` (1.1,
   `ProvinceMapTools.cs`, `BorderFinder.cs`); `LoneLines`,
   `MapPainter.PaintLoneLines` (3.1).
2. **Eraser** ("Erase" tool). The border under the cursor turns red; a
   click erases it; a drag erases every border it passes over, as one undo
   step. Effects: two provinces separated by an erased border become one,
   and the LARGER keeps its ID and name; a province whose coast is erased
   is no longer closed and disappears, leaving its other borders as orange
   lone lines; erasing the shore of an empty lake fills the lake.
   Where: `BorderEraser.cs` (1.1), `EraseBordersCommand` (1.5), `EraserTool` (3.2).
3. **Move province** ("Move province" tool), with **Fit to neighbours**
   (a tick box, on by default) and a **Fit selected** button.
   Drag a province: its outline follows the cursor; on release it moves.
   It keeps its ID and name, and it **never takes land from other
   provinces** ("neighbours win"): dropped half over a neighbour, it keeps
   only the empty half. With fitting, its outline is pulled onto the
   borders within 12 screen pixels and thin gaps along it join it, so it
   sits flush against its neighbours. "Fit selected" does only the fitting,
   in place, for provinces chosen with the Select tool.
   Where: `ProvinceMover.cs`, `ProvinceMoverPieces.cs`, `OutlineFitter.cs`,
   `NearbyElements.cs` (1.1), `MoveProvinceCommand` (1.5), `MoveProvinceTool` (3.2).
4. The old "Move" tool button (which moves the VIEW) is renamed **Pan**,
   so it cannot be confused with "Move province".
5. `ProvinceUpdater` takes its special rules as one small object,
   `ClaimRules` (1.1), instead of a growing list of parameters.

Version 0.1.1. File format unchanged (1.1).

## Why it was built this way
- Erasing whole borders (junction to junction): the map's rules stay
  simple, and nothing is cut where the user did not draw. To erase part of
  a border, draw a line across it first.
- Moving lifts the province out (its own borders are erased, the borders it
  shared stay, because the neighbours still need them), then draws the
  shifted outline like a pen stroke, so all crossing rules of step 2 apply.
- Fitting pulls each outline position onto the nearest corner of a nearby
  border, otherwise onto the nearest place on it, so the fitted edge
  follows the neighbour's corners exactly. Positions are first added along
  long straight segments, otherwise a gap in the middle of one would stay.

## Tests
428 in total (33 new): erasing (joins, coasts, lakes in two positions,
lone lines, chains of provinces), lone lines and loose ends, moving
(islands, over a neighbour, cut in two by a neighbour, onto a lone line,
holes refused, fully covered refused and the map untouched), fitting (a
straight gap, a jagged neighbour, a wide bay that must stay empty, nothing
near), the commands' undo and redo, a stress test of 25 random moves on a
grid with exact undo, and the tools with the mouse imitated.

Speed, measured on the 5,000-province demo map (cloud test machine,
Release build): moving with fitting 0.16 to 0.35 s, erasing about 0.1 s,
finding lone lines under 10 ms. Most of it is the whole-map area search
known since step 2b.

## Independent review
A separate session reviewed part A and confirmed three problems with
throwaway tests. All fixed, with tests:
- With fitting, a thin gap given to the moved province became a separate
  province with the same name (now merged into it), and a wide bay whose
  corners touched the outline counted as a "thin gap" (now its middle must
  be near the outline too).
- Erasing the shore of an empty lake deleted the province or filled the
  lake depending on where the lake lay (now it always fills).
- "Fit selected" with nothing near gave the borders new IDs and an undo
  step for nothing (now refused: "Nothing to fit").
Also fixed: fitting looked at every border of the map for each outline
position (now only the nearby ones, sorted into cells); a move refused
half-way, called outside a command, left the map changed (now put back);
a command built outside the tool's error catch; a province dropped on a
lone line was cut in two (now one piece); `ProvinceUpdater.Apply` had 9
parameters (now `ClaimRules`).

## Not done yet (part A)
- Provinces with a hole (a lake, or a province inside) cannot be moved yet.
- A moved coast keeps its shape but loses its terrain-style recipe.
- Near the two ends of a contact, a fitted province's corner can be cut
  diagonally by up to the fit distance (12 pixels at the current zoom).
- Moving leaves the junctions where it touched other borders, so a
  neighbour's border may be split into two borders there (invisible).
- Several selected provinces move one at a time (one per drag).

## What to try (part A)
Install 0.1.1 once released. "New empty map", Draw: draw three sides of a
square: they are orange, with dots on the loose ends; close the fourth side:
a province. Erase: drag over a few borders of the demo map; Ctrl+Z.
Draw two shapes a little apart, then Move province: drag one against the
other with "Fit to neighbours" ticked: they share a border (Select both,
Merge selected works).

# Part B: terrain styles fitted to real borders (version 0.1.2)

## What was built, and where
- **Real border data** (`tests/Model.Tests/TerrainStyleTests/References/real-borders.json`,
  rebuilt by `tools/StyleFitting/Data/extract_real_borders.py`): 250 windows of
  real line, each with the rough guide a person would draw for it (the line
  walked with a ruler of 1/12 of the window, 12 steps). Fjords: Norway,
  Baffin Island, Vancouver Island (60). Rocky coast: Brittany (43). Mountain
  borders: Pyrenees, Alps, Andes (27). Rivers: Mississippi, Juruá/Purus,
  Danube (60). Political: Holy Roman Empire 1783 and today's German states (60).
- **Fitted styles** (1.2): `FittedStyle`, `FittedSettings`, `FittedStyles`,
  `InletCutter`, `MeanderWalk`. New versions: fjord coast 2, mountain 2,
  fragmented political 2, river 2, and a new style, rocky coast 1. Smooth
  coast keeps version 1 (as asked). Version 1 of every style is kept, so
  saved maps rebuild the same lines.
- **Guide coarseness** (1.2): `GuideFrame.Bends` (`GuideBends`) counts the
  guide's straight pieces, ignoring wiggles under 0.5 % of its length; a
  fitted style adds big shapes (bays, headlands, bulges) to a guide of fewer
  than 12 pieces, and deeper inlets on coasts (`FittedStyle.CoarseOffset`,
  `CoarseInletScale`). The fitting's nominal "12 piece" guides mostly count
  9 to 12 bends (nearly straight steps merge), so they got a little of these
  shapes too. The pen (3.2) simplifies a styled stroke more (4 pixels,
  `ToolSettings.GuideSimplifyPixels`), so hand tremor does not count as bends.
- **Fitting tool** (`tools/StyleFitting`, see its README): method of
  simulated moments with 11 statistics per guide coarseness (12, 4 and 1
  pieces): length with 6 rulers, mean turn, sharp turns, distance from the
  guide (median, 90 %, maximum). Nelder–Mead search, fixed seeds.
- **Gallery** for the visual check: `gallery` command; copy in project files
  `visuals/fitted-styles-step-6b.html`.

## Why it is built this way
The project owner chose fitting by simulated moments (not a learned model) for cost.
The first fit used only guides of 12 pieces and matched them well, but the
step-5 checks (straight guide against whole real coasts) showed those
styles 3 to 6 times too tame on a straight guide: what a border should add
depends on how much of the shape the guide already has. So each window is
also used with guides of 4 pieces and 1 piece, and the styles learned how
much big shape to add for each. Measured: the real borders' distance from
their guide grows about 3 times from 12 to 4 pieces and about 5 times from
4 pieces to 1, so the added shapes are waves the size of the guide's
pieces, of a height proportional to a piece's length.

## Results (established: measured by the tool)
Distance between real and generated statistics (sum of squared differences
in units of the real spread, about 27 to 33 statistics per style; lower is
better): fjord coast 674 (version 1) to 5.9; mountain 472 to 5.0; political
739 to 6.2; river 77 to 5.1; rocky coast (new) 5.5. Version 1 had 3 to 8 times
too much large-scale wander for guides of 12 pieces. All step-5 roughness
bands (straight guide against Natural Earth references) now pass for the new
versions too, except rocky coast, which has no step-5 references.

## Data quality (the project owner asked)
- GSHHG full resolution (coasts) is good, about 100 to 200 m between points:
  measurable down to 1/256 of a window.
- WDBII rivers and borders are coarser: rivers and political borders are
  only measured down to 1/64 of a window (finer statistics left out).
- The 1783 Holy Roman Empire borders (historical-basemaps) were drawn for
  world maps: about 20 points per 100 km, so their small wiggles are
  missing; the German states (Natural Earth) add finer modern detail.
  Contested: whether modern German state borders look like 1783 ones at
  small scale.
- The guide definition (a ruler of 1/12, 1/3 or the whole window) is my
  choice of how people draw; real users may draw differently (inferred).

## Review (part B)
An independent review found: guides drawn freehand counted hand tremor as
bends (fixed: the pen simplifies styled strokes at 4 pixels, tested with a
trembling stroke); the bend count was not protected against changes (now
documented as part of the recipe, with a fingerprint on a guide near its
tolerance); wrong wording on the 12-piece guides (fixed above); a river style
with inlets would misplace them (now refused); settings not checked (now
checked); a fit starting a setting at 0 broke the search (now a clear
error); style rules were only tested on the newest versions (now on every
version); several comments and the settings layout (now one per line).
Written down, not changed: the bend count is a whole number, so moving one
guide corner across the tolerance changes the big shapes completely; a
smooth curved guide counts many pieces and gets few big shapes.

## Tests
461 tests (33 new or changed for part B): bit-exact fingerprints of the five
new versions (`SameOnEveryComputerTests`), `FittedStyleTests` (bends, big
shapes only on coarse guides, straight guides get bigger shapes, version 1
kept), registry of 6 styles, style rules (ends, no crossing, same seed same
line) for all new versions, fjords on the right side (version 1 and the inlet
cutter).

## Not done (part B)
- The project owner's visual approval of the gallery (required before merging).
- Statistics say nothing about taste: some generated rocky coasts have long
  thin inlets that Brittany lacks; tell me and they can be refitted.
- Rivers: meander bends are fitted, braided channels and deltas are not.
- Each terrain style is fitted to a few regions only (listed above).

## What to try (part B)
Draw with each style both a straight line and a line that follows the shape
you want: the straight line gets big bays and headlands, the detailed one
mostly small detail. Old maps still look the same (version 1 kept).

## Part B, round 2 (after the project owner's marks on the gallery, 5 December 2026)
The project owner marked 19 generated borders as real and 68 as wrong: too many
"triangles", not enough "squares"; big shapes and small noise should be
separate, with the small noise in the big one; Norway not jagged enough.
Changes (fitted styles only, version 1 unchanged):
- Three stages: big shapes, then detail laid ALONG them (`DetailLayer`),
  then inlets. Wander no longer reaches into the detail's sizes.
- `Squareness` (flatter tops, steeper sides, `FittedStyle.Squared`), fitted
  with two new measures: flat tops and square corners (13 moments).
  The fit chose about 1 for coasts and less for mountains and borders: by
  these measures the real borders are not much squarer (established for the
  measures, contested for the eye). The gallery shows a squarer variant
  (not fitted) so the project owner can compare.
- Fjord coast fitted to Norway only (it was 55 % Baffin Island). Still
  smoother than Norway at the finest scales (length at 1/256: 0.39 against
  0.57); finer sampling did not help (tried 2,400 samples: worse).
- One cause of "triangles" found: up to 8 % of fjord lines (4-piece guides)
  could not be untangled and fell back to the straight guide. A fitted
  style now tries three other patterns first; measured fallbacks: 0.

## Round 3 (the project owner's questionnaire, 2026-12-05)
What changed, and why:
- **Guide rounding** (`GuideRounding`, moving average over part of a guide piece): sharp guide corners no longer show as triangle tips.
- **Taste over statistics** (agreed with the project owner): rocky coast (Squareness 5.3), mountain (Squareness 4.2) and fragmented political are set by hand from his answers, not by the fit. Political: fewer small zigzags, bigger and squarer bulges, straight runs.
- **Straight runs** (`StraightRuns`, Douglas-Peucker on the big shapes): ruler-like stretches, for political borders.
- **Coarse detail cut** (`CoarseDetailCut`): on rough guides (few pieces) the small detail is weaker, so mountain borders on a straight guide are not covered in tiny zigzags.
- **Uneven waves** in `CoarseOffset`: the big waves no longer have one regular wavelength.
- **Seed retries in DrawLineCommand (1.5, affects every style for new drawings)**: when a styled line cannot be placed, 6 other seeds are tried at full roughness before roughness is halved; the seed used is stored in the recipe. `FittedStyle` also rejects lines whose parts nearly touch (`IsUsable`).
- Merged main (step 7, groups), version 0.3.1. Fingerprints refreshed (all changed styles are unreleased version 2 or new).
- Known: rare small spike clusters on political lines; fjord at the finest scale is still smoother than Norway.
- Tests: 334 + 109 + 80 + 22 pass locally (Model suite run before the merge of main).
Merged 2026-12-05 at the project owner's request ("not it yet, but merge it as it is"): the styles are NOT visually approved. He will give better feedback after testing them in the app; tuning then means new style versions (keep the merged ones in StyleRegistry).
