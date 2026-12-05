# Fix report: styled borders stretched when resizing provinces (5 December 2026)

The project owner reported: "sometimes, when scaling provinces, their
noise is stretching". App version 0.15.1. No file format change.

## The cause (established, reproduced in tests)
The Scale and rotate tool's "Regenerate border styles" option (step 10c)
can only make a border's details again when the border has a **recipe**
(its rough guide, style, roughness and seed, step 5). A recipe was kept
only for a styled border that was never touched again. It was dropped:
1. when a later line cut the border (an island's coast cut by the lines
   that split the island into provinces: nearly every coast in a real map);
2. when a styled line crossed other borders as it was drawn (each piece);
3. after any move, resize or turn of the province (so a SECOND resize, or
   a move then a resize, stretched everything);
4. when the regenerated line came too close to itself with its seed.
Borders without a recipe were simply stretched: bays three times bigger.

## What was built, and where (subset 1.5 MapDocument)
1. `RecipePieces.cs` (new): the recipe of a PIECE of a styled border:
   the part of the guide between the piece's two ends, same style,
   roughness and seed. `MapEditor` (`MapEditorRecipes.cs`) gives one to
   every piece of a cut styled border; `DrawLineCommand` to every piece of
   a styled line cut where it crosses other borders (cases 1 and 2).
2. `TransformProvincesCommand` now gives the placed borders the moved,
   resized or regenerated recipe of the border they come from (case 3).
   The Select tool's move and Fit also pass the recipes along (without
   regenerating). The Scale tool always passes them, and regenerates only
   when "Regenerate border styles" is ticked.
3. `BorderRestyler.NewLine` tries up to six seeds before giving up and
   stretching (case 4); the seed that worked is stored.

## Review
An independent review found 11 points, all fixed: a piece starting at a
loop's first position was missed; ends could be matched to the wrong part
of a guide (now refused when the piece's guide is much longer than the
piece); finding pieces compared every border with every old line (now a
look-up table, `RecipePieceIndex.cs`, for big moves of 1,000 provinces);
a recipe of a style made by a newer app version was dropped on a move
(now kept); long functions split; one tolerance (`RecipePieces.EndTolerance`).

## What a piece recipe means
Generating a piece recipe again does not give back the exact present
line (a style shapes a whole guide at once); it gives a NEW line of the
same style along the same route. The saved and drawn line does not change
until a tool regenerates it (resize, or Edit shape in route mode, which
now also works on cut borders).

## Not done / known limits
- Borders drawn with no style (exact) have nothing to regenerate: they are
  resized as they are, which is correct for them.
- A border running the other way round than the province's outline gets
  its guide turned round when the province is moved or resized; styles
  that put land on one side (Fjords) then put their bays on the other side
  if that border is regenerated later. Inferred to be rare and mild.
- A piece with fewer than 3 positions (one straight segment) gets no
  recipe: it has no details to stretch.
- A piece whose ends would be matched to a far-away part of the guide (a
  narrow neck of land) gets no recipe rather than a wrong route.
- When fitting to neighbours joins two old borders into one, the joined
  border gets no recipe.

## What to try in the app
1. Draw an island with a rough style (e.g. Noisy fractured or Fjords), cut
   it in two with a plain line, select one half, Scale and rotate (T),
   enlarge it a lot: its coast keeps small details.
2. Enlarge it a second time, or move it first then enlarge it: same.
