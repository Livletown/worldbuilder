# Report: the Scale tool regenerates border styles every time (0.17.1, 6 December 2026)

The project owner sent four maps: after resizing provinces, the border
styles were "never regenerated" (maps 5 and 6) or "regenerated only once"
(maps 7 and 8). No file format change (still 1.8).

## The cause (established: reproduced with his maps and with tests)
1. A border can only be generated again at a new size when it still has
   its **recipe** (rough guide, style, roughness, seed; decision 8b).
2. "Fit to neighbours" is on by default in the Select and Scale tools.
   Fitting first adds positions along every segment longer than half the
   fit distance (`OutlineFitter.Densify`, subset 1.1), so that gaps along a
   long straight segment can close.
3. After a move or resize, the recipe is handed to the placed border only
   when the border is found along the styled line it came from
   (`RecipePieces.cs`, subset 1.5). That search needed every position of
   the border to be one of the styled line's own positions. The positions
   added by fitting are not, so **the recipe was dropped**.
4. So: the first resize regenerated the border (it still had its recipe),
   then lost the recipe; every later resize only stretched the details.
   Moving a province with fitting on lost the recipe too.
5. Side effect: the added positions stayed in the border. At a close zoom
   a coast of about 300 positions became one of about 2,000 (the island
   in maps 5 to 8 has 2,100 positions, 0.3 map units apart in map 5).

## What was changed, and where
- **1.1 `OutlineFitter.FitToBorders`** (replaces `SnapToBorders`, used by
  `ProvinceGroupMover`): after fitting, the added positions that were not
  pulled onto a neighbour, between two positions that were not pulled
  either, are taken out again. The drawn line is exactly the same; borders
  no longer fill up with useless positions.
- **1.5 `RecipePieces` / new `RecipePieceMatching.cs` / `RecipePieceIndex`**:
  a piece is still found when some of its positions lie ON the styled
  line's segments instead of being its own positions, and within a
  tolerance of it (the fit distance after a resize or move: fitting pulls
  the ends onto the neighbour's border). All lines sharing a position are
  tried, and every place a run is found, not only the first.
- **1.5 `TransformProvincesCommand`**: passes the fit distance (plus a
  rounding margin) as that tolerance.
- Version 0.17.1.

## Tests (Model.Tests, `ScaleKeepsDetailsTests`)
- Three resizes in a row with fitting on, at a close and a far zoom: the
  recipe is kept and the details keep their size.
- Moving with fitting on in empty space adds no positions.
- A province resized next to a neighbour (its coast pulled onto the
  neighbour) keeps a recipe on its coast, twice in a row.
All three failed before the fix and pass after it.

## Review
An independent review found no bug that changes the drawn outline; its
findings were applied: matching moved to its own file (300-line rule),
one set of positions per styled line instead of one per piece (speed),
all candidate lines and all runs tried, the piece's start checked on the
right segment, tolerance = fit distance + rounding margin, dead
`SnapToBorders` removed. Not done: a direct unit test of `FitToBorders`
(it is internal; it is covered through the commands).

## Not done / known limits
- **Maps 5 and 6 cannot be repaired by this fix** (established: their
  island border has no recipe left in the file; it was lost by an earlier
  move or resize). Such a border can only be stretched. Redrawing it with
  the pen in a style gives it a recipe again. A "give this border a style
  again" tool would be a separate feature.
- When resizing a province that overlaps a neighbour, a placed border can
  be made of part of a styled line plus part of a plain one (they merge
  where the old junction disappears). Such a border gets no recipe (inferred
  from a test map; it was the same before this fix).

## What to try in the app
Draw an island with a style (fjords, for example), select it, and resize
it with the Scale tool three or four times in a row (fit on): the bays
should keep their size each time instead of growing.
