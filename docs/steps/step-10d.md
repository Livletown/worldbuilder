# Step 10d report: split a province into several (5 December 2026)

App version 0.11.0. No change of the file format (still 1.7): the split
only draws borders and renames provinces, which every format already holds.

## What was built
1. **A new subset, 1.6 Splitting** (`src/1-Model/1.6-Splitting`, README
   there). It comes after 1.5 because its command is a 1.5 command; the
   architecture tree (`ArchitectureTree.cs`) says it may use the rest of set 1.
   - `SplitPlanner` plans a split without changing the map: a grid of about
     40,000 cells over the province (`SplitGrid`, `SplitGridRivers`), the
     division ("Grow from centres": `GrowthSplitter`, `GrowthCosts`,
     `CentrePicker`, `Enclaves`; "Straight cuts": `CutSplitter`,
     `RiverDivision`), one piece per province (`StrayBits`), border
     tracing (`BorderTracer`, `CornerGraph`), guides (`GuideShaper`),
     borders along rivers put exactly on the river (`RiverFollower`),
     styles and softer bends (`SplitStyles`), drawing order (`DrawOrder`).
   - `SplitProvinceCommand` draws every planned line through the pen's own
     `DrawLineCommand`, joins tiny slivers (`SplitCleanup`), and names the
     provinces "Name 1", "Name 2"... in reading order. ONE undo step.
     New provinces get the old province's values at every date (the
     existing rule for cut provinces).
   - Plain arithmetic only (`SplitMath.Exp`, a bell curve from 12 uniform
     numbers, `PlainMath` sines), checked by bit-exact fingerprints.
2. **The Split tool** (`SplitTool.cs`, `SplitToolPaint.cs`, subset 3.2) and
   **the Split row** (`MainWindowSplit.cs`, 3.3), key P. Click a province:
   a preview of the new borders appears. Click inside to pin a centre;
   click a pin to select it and give its province its own border style;
   Shift-click a pin to remove it. Re-roll, Apply. The row: exact number or
   average size (km²), method, Evenness, Irregular borders, Size variation,
   Stretch, Direction, the style of all new borders (default Clean steps),
   the selected centre's style, and a line with the sizes the preview makes.
   The Roughness slider of the line style row applies too.

Defaults are the project owner's favourite gallery settings: evenness 1,
irregular 1, size variation 1, stretch 0, Clean steps.

## Choices made while coding (inferred, open to change)
| Question | What the code does |
|---|---|
| Spec 4.1: "the coast end is extended past the coast" | The end is put exactly on the nearest point of the outline instead. On a map (unlike the prototype's picture) a line past the coast would cut the neighbour or leave a loose line in the sea. The outline keeps its shape; only a point is added on it. |
| Which rivers act as borders | Every river of the map, whatever its magnet / split / channel boxes. |
| How strongly a river stops growth | Crossing a river line costs about two province widths. Tested on the river line itself, not only on cells, so a centre that starts on a river cannot take both banks. |
| Noise size | Relative to the size of the new provinces, so 3 or 300 provinces look alike. |
| Tiny provinces | A province of fewer than 8 cells (or 2 % of the average) first gets a heavier centre (up to 6 more growths); if still tiny, it joins a neighbour, and the preview's count says so. |
| Slivers | Where a styled line wanders across a line drawn before it, tiny extra provinces appear. They are merged into the neighbour they share the most border with. |
| Recipes | A border keeps its style recipe only when its style was used unsoftened (spec 4.5's softening makes a style no file can name). |
| Custom styles in the "rougher wins" order | Between River and Clean steps. Fjords count as rougher than Rough steps. |
| Pins outside the province | Moved to the nearest land cell (the tool only places pins inside). |

## Not done, known limits
- **Apply is slow on a big map**: each new border is one pen line, and each
  pen line re-walks every province of the map (a known limit since step
  2b). Measured: 137 lines on a 3,600-province map took about 6 s; a split
  into 120 on a 5,000-province map may take 20 s. The preview stays fast
  (about 0.5 s for 120 provinces). The status line says "Splitting...".
- With **Size variation 1 and few provinces**, sizes are very uneven (one
  province can take half the land of a split into 8). This is how the
  approved prototype behaves too; lower the slider for even sizes.
- **Straight cuts** can make one or two fewer provinces than asked (a cut
  through a narrow neck leaves a stray bit that joins a neighbour); the
  preview shows the real number.
- Pins cannot be dragged; remove and pin again.
- Pins with their own style keep that style object; editing that custom
  style afterwards is used only once the pin's style is picked again.

## Review
An independent review session found 9 points. Fixed: straight cuts took a
small corner cut off by a river as a whole half (now both sides must be
about right, with a test); a refused border piece could leave a loose line
(now erased, with a test); an open line with ends closer than the snap
distance was drawn as a loop (now left out); the Split row's style lists
could point to the wrong style after the custom styles changed, and the
Roughness slider did not update the preview; a province too small for the
grid crashed (now refused in plain words, with a test; the grid is also
capped at a million cells for long diagonal provinces); "Splitting..." was
never shown; a fingerprint with a river was added; a file and a function
over the size limits were split. Written down above: the coast-end and
pin choices.

## Tests
30 new tests (28 model, 2 window); the architecture tree has the new subset. Full
suite on Linux: all pass. Picture of the preview:
`artifacts/visual-tests/split-tool-step-10d.png` (project files
`visuals/split-tool-step-10d.png`).

## What to try in the app
1. Demo map or a big hand-drawn landmass; press P (Split).
2. Click the land: the preview appears. Change "Split into" to 30, move
   the sliders, press Re-roll a few times.
3. Click inside to pin a centre, pick "Rough steps" in "Selected centre".
4. Draw a river across first: the new borders follow it exactly.
5. Apply, then Undo: one step takes the whole split back.

## Follow-up 0.11.1: softening keeps the map's scale

The project owner noticed that split borders on small provinces had finer
steps than hand-drawn borders with the same style. Cause: the softening of
spec 4.5 shrank the piece lengths (sizes ALONG the line) as well as the
sideways distances. Now only the sideways distances shrink; piece lengths,
km between turns and fjord mouths stay in km, like every other border.
Small provinces still get flatter borders, but with the same step sizes.
