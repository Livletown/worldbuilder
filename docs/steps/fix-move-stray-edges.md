# Fix report: stray lines and tiny provinces after moving (5 December 2026)

The project owner moved a province whose coast was drawn with the
"fjords" style, alone on an empty map. After the move, the map held one
big province, several tiny one-border loop provinces and a stray
one-segment line. App version 0.13.1. No file format change.

## Cause (established: reproduced with the owner's map and with tests)
A moved, resized, turned or pasted outline is drawn again on the map
(`ProvinceMover.Place`, 1.1). It was drawn with the pen's snap distance:
8 screen pixels, about 8 km at zoom 1. When a line is drawn, parts of it
closer than the snap distance are glued together. A fjords coast comes
much closer than that to itself (1.5 km in the owner's map), so its
fjords were pinched shut: each pinch made a junction, a closed loop
became a tiny province, and a piece between two pinches could be left as
a lone line. Measured with the owner's map: at zooms 0.5 to 8, a move
gave 1 to 4 provinces instead of 1.

## What was changed
1. **Outlines are drawn with the fine snap distance** (`FineSnap.cs`, at
   most 0.01 map units), as a styled pen line already is:
   `TransformProvincesCommand` (move, resize, turn, fit),
   `PasteProvincesCommand` and `MoveProvinceCommand` (1.5). The outline's
   details already exist, so nothing needs the pen's coarse snap. Fitting
   (on by default) still pulls the outline onto the neighbours' borders
   before it is drawn. Measured with the owner's map: 1 province and 1
   border at every zoom tried, with and without fitting.
2. **Step 6, clean-up** (`ProvinceMoverCleanUp.cs`, 1.1): a piece of a
   drawn outline that no province uses on either side is erased. Fitting
   a square against a fjord coast could still leave such a piece between
   two empty slivers (about 1 move in 100 in a sweep). Pieces of borders
   that existed before, and lone lines the user drew, are never erased.
3. The "too small to place" check now uses the larger of the fit and snap
   distances (with the fine snap alone it would only refuse an area of
   exactly zero).

Measured on a sweep of 121 moves of a square onto the owner's fjord coast:
before, the coast province lost land in many moves (2,560 sample points
lost at zoom 1) and 12 lone lines appeared; after, it lost none, with 0
lone lines.

## Tests (Model.Tests, `EditingTests/StyledMoveTests.cs`)
- A fjords island moved alone (6 seeds, with and without fitting) stays one
  province with one border and the same area; undo gives back the map.
- A square moved onto a fjords coast never takes its land and leaves no
  lone line (36 moves, with and without fitting).
- Three moves found by a search where fitting left a stray piece: none now,
  and undo is exact.
- Pasting a fjords island, and the single-move command, give one province.
- Fitting onto a lone line the user drew keeps that line.
The two first tests fail on the old code.

## Not done, known limits (inferred)
- **Without fitting**, an outline dropped 1 to 8 pixels from a neighbour
  is no longer glued onto its border: a thin empty gap stays. That is what
  "fit to neighbours" (on by default) is for.
- **With fitting**, the outline is pulled onto the neighbour point by
  point; against a very detailed coast the straight pieces between those
  points can cut the coast's border into several pieces. Those pieces lose
  their style recipe (the line stays as it is). The coarse snap did the
  same before.
- A province moved onto a fjords coast can still land in several separate
  pieces (water inside a fjord, cut off by land): each piece is its own
  province, as designed in step 10c. Whether small pieces should rather
  stay empty is a choice for the project owner.

## What to try in the app
Draw a closed fjords coast, select it, drag it elsewhere (with and without
"fit to neighbours"), then drag a plain province against the fjords.
