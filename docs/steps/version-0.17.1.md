# Report: version 0.17.1 (6 December 2026)

Part 1: the Scale tool regenerates border styles every time. Part 2: group
family additions and a Paint row hint (further down).

## Part 1: the Scale tool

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

## Part 2: group families and the Paint row (the project owner's requests)
No file format change.
1. **Insert a level between two levels** (3.3 `AttributeDialogFamily.cs`
   button "Insert a level below this one", `AttributeDraft.InsertLevelBelow`,
   `FamilyDraft.cs`). The rule "a group's parent is on the level just
   above" would break, so on OK each larger group with smaller groups
   inside gets ONE new group on the new level, with its name and colour,
   between them. Every province keeps all its groups. Choice made without
   him (he can overrule): the new groups copy the larger group's name and
   colour; he renames, merges or splits them afterwards. Swapping levels
   was offered and he chose "Skip it".
2. **Rename and remove a group from the side panel** (3.3
   `AttributePanelGroupEdits.cs`): under a level's list, when the selected
   provinces are all in one group of that level, "Rename" (Enter applies)
   and "Remove group". One undo step each. Removing a group puts its
   provinces in the larger group it was in; smaller groups inside it are
   left with no larger group (the parent rule), and the status line names
   them. The attribute window could already do both.
3. **Paint row**: "Select a map mode" just right of "Value" when no
   attribute's map mode is shown (the empty list is hidden then).
4. Painting groups already worked (show the level's map mode, pick the
   group in the Paint row); nothing changed there.

Tests: `GroupEditTests` (Presentation.Tests): inserted level, two levels
inserted at once with a renamed parent, removal in the middle unchanged,
rename and remove from the panel with Ctrl+Z, a nameless family refused
with a message, the Paint hint. An independent review found no data bug;
its findings were applied (status messages, nameless family check, split
of `FamilyDraft.Build`, rename box hides, wrong level throws, comments).
Not done: a direct test of removal with dated values (the review checked
by reading that history is refitted the same way as current values).

What to try: Attributes > Edit a family > "Insert a level below this
one", name it, OK, then look at the new level's map mode. Select a
province, and use "Rename" or "Remove group" under a level in the side panel.
