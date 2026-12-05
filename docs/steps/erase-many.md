# Step report: erase many provinces, lone lines, rivers and cities at once (5 December 2026)

The project owner asked for "a tool which makes erasing several provinces
and lone edges easier (especially because we cannot select lone edges)",
then added "don't forget cities and rivers". Of four options, he chose
**both** a Select tool that picks lone lines and an area mode for the
Eraser. App version 0.15.0. No file format change.

## What was built, and where
1. **One command for everything** (`DeleteSelectionCommand.cs`, subset 1.5):
   provinces, lone lines (borders with no province on either side),
   rivers and cities go in ONE undo step. Order: rivers with a water
   channel give their land back first; then provinces; then lone lines
   (only borders still lone at that moment); then rivers that split
   provinces, joining only halves that both still exist; then cities.
   Out-of-date IDs are skipped. A river whose shape cannot be taken back
   still goes; its water or border stays, and the status line says why.
2. **Select tool picks lines** (`SelectToolLines.cs`, 3.2): a click within
   5 pixels of a lone line or a river selects it (Shift adds or removes);
   a rectangle or lasso selects lone lines and rivers lying ENTIRELY
   inside it, with the provinces and cities inside; Ctrl+A selects them
   all. Selected lines are drawn thick in blue. Delete erases the whole
   selection (`EditingSession.DeleteSelected`, 3.3).
3. **Eraser Rectangle and Lasso modes** (`EraserToolArea.cs`, 3.2; three
   buttons in the tool controls bar: Borders, Rectangle, Lasso): a drag
   draws a red dashed area; at release everything inside is deleted, by
   the same rules as the Select tool's area (`AreaSelection.cs`).
4. The pens' right-button eraser (step 13) is now a second `EraserTool`
   that always stays in Borders mode, so a quick correction while drawing
   never deletes an area of provinces.

## Why it is built this way
- One command, used by both tools, so the two gestures always delete the
  same things and undo always brings everything back.
- "Entirely inside" for lines (as Inkscape's rubber band): a line that only
  crosses the area is usually one to keep. Provinces keep their step 10c
  rule (one position well inside them).
- The independent review found one real bug: a splitting river taken back
  BEFORE the provinces were deleted could join a selected half with an
  unselected one, deleting the wrong land. Fixed by the order above, with
  tests for both halves. Other findings fixed: a press on a selected
  province beside a river still starts a move; Scale and rotate's Delete
  still deletes provinces only (it does not show the rest); a click in
  Rectangle mode says nothing; file and function lengths.

## Not done
- Loose lines INSIDE a province (the same province on both sides) are not
  "lone" and cannot be selected; the Eraser's Borders mode erases them.
- Moving, copying and the attribute panel ignore selected lines and rivers.
- No preview of what the Eraser's Rectangle will take before release
  (Ctrl+Z undoes it); the Select tool shows it before Delete.
- A click near a splitting river (it lies on province borders) selects the
  river rather than the province beside it.

## What to try in the app
1. Draw a few lone lines (orange), a river and a city. With Select (S),
   drag a rectangle round them: they turn blue. Press Delete; Ctrl+Z.
2. Eraser (E), choose Rectangle, drag over a corner of the map: provinces,
   cities, lone lines and rivers inside go at once; Ctrl+Z brings them back.
3. Draw (D), right-drag over a border: only that border is erased, even
   with the Eraser set to Rectangle.
