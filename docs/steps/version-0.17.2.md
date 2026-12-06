# Report: version 0.17.2, borders never lose their style (6 December 2026)

The project owner, after 0.17.1: "it should not lose its style at all".
A border's style lives in its hidden **recipe** (route, style, roughness,
seed); without it the Scale tool can only stretch the border. No file
format change (still 1.8).

## The audit (established by tests: `StylesAreKeptTests`, Model.Tests)
A styled island cut in two by a styled line, then each edit; after it,
every border of 6 positions or more must have a recipe, and Undo must give
back exactly the old recipes. Edits that dropped recipes before 0.17.2:
1. **Moving, resizing or turning** a province whose outline became one
   border made of pieces of several old borders (a half of an island
   moved away alone: coast piece + cut line become one border).
2. **Pasting** a province (the copy did not carry its recipes at all).
3. **Split tool / island tool**: softened styles on small provinces kept
   no recipe on purpose, and a split border cut by a later split line lost it.
4. **Editing nodes exactly** (Edit shape, exact mode) set the recipe aside on purpose.
Merge, delete, erase and new cuts already kept them.

## What was changed, and where (subset 1.5 unless said)
- `RecipePieceIndexJoins.cs`: a border is also found backwards, or as
  pieces of several styled lines joined at old junctions (if those cover
  at least half of it): their routes are joined, with the style of the
  longest piece (parts drawn in another style are made again in that one).
- `PlacedRecipes.cs`: shared by the move/resize/turn command and paste.
  `CopiedProvince` now keeps its styled borders with their recipes.
- 1.6 `SplitProvinceCommand`, `SplitPlan`: softened borders keep a recipe
  with roughness x softening (inferred to be nearly as flat when made
  again, not identical); cut split borders get their piece.
- `MapEditorRecipes.KeepChangedInPlace`: a styled border changed in place
  (same ID) that got no recipe otherwise keeps its style: its old route if
  it still fits the line (`StyleRoutes.Fits`), else a new route made from
  the present line (`StyleRoutes.cs`).
- **New: `RestyleBordersCommand`** and Edit menu > "Give the Draw tool's
  style to selected borders" (3.3 `EditingSessionShape.cs`): every border
  of the selected provinces (and selected lone lines) gets a route made
  from its present line and a new line in the Draw tool's style and
  roughness, with a recipe. This repairs borders that already lost their
  style, such as the island of the owner's maps 5 and 6 (tried on both
  files: the island got a recipe, then two resizes in a row regenerated it).
- Version 0.17.2.

## Choices made without the owner (he can overrule)
- Exact node edits: the border keeps its style, but a later resize or route
  edit makes it again from its route, so the details edited node by node
  are made anew then (the style wins over hand edits).
- A joined border takes the style of its longest piece.
- "Give a style" is refused as a whole when one new border would touch
  another one; trying again uses other random patterns.

## Review
Independent review: 3 bugs, 3 risks, 3 readability points; fixed: a kept
route that no longer fits its line is rebuilt (merges, far-moved
junctions); line ends computed once per index (speed); unmatched joined
parts simplified before use; roughness clamped once; clearer status and
refusal messages; docs. Written down only: the whole-command refusal above.

## Tests
Full suite passed locally: Model 585, Storage 175, Presentation 208,
Architecture 25. Two older tests changed to the new rule (exact node
edits and softened split borders now keep a recipe).

## What to try in the app
Open map 5 or 6, choose a style in the Draw tool, select the island,
Edit > "Give the Draw tool's style to selected borders", then resize it
several times with the Scale tool: the details keep their size.
