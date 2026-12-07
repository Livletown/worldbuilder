# Fix report: moving and turning a selection with islands (7 December 2026)

The project owner reported that moving several provinces including
islands often did not work, and that turning them failed in the same way.
App version 0.43.1. No file format change.

## Causes (established: each reproduced by a test that failed before the fix)
1. **A province with a hole could not be moved, turned, resized or
   copied at all.** A hole is a lake, or the edge of an island province
   lying inside another province (an island made by the island generator
   inside a lake or an inland sea province). The whole edit was refused
   with "Provinces with a hole ... cannot be moved yet", so any selection
   holding a sea or lake around islands always failed.
2. **"Fit to neighbours" (on by default) fitted the moved provinces to each
   other.** The outlines were fitted and drawn one after the other, so each
   island was pulled onto the islands drawn just before it. With the fit
   distance of 12 screen pixels (12 km at zoom 1, more zoomed out), narrow
   straits were filled with land, small islands were squashed (one fell
   from 486 to 1 square unit in a test) and some moves were refused as
   "could not be placed cleanly". Measured on 120 moves and turns of an
   archipelago into empty sea: before, 45 came out misshapen (an area
   changed by more than 3 %) and 3 were refused; after, none.
3. **Resizing with "regenerate styles" could crash** on a small island cut
   into two borders: generated again at a smaller size, both borders became
   straight lines between the same two junctions, a ring with no area.

## What was changed (subsets 1.1 and 1.5)
1. Holes move with their province: `ShapeToPlace.Holes`,
   `ProvinceMap.TransformedRings` (replaces `TransformedOutline`), and
   `ProvinceMover.Place` draws the hole rings too; an area inside a hole
   stays empty unless a selected island lands there. Copy, cut and paste
   carry holes too (`CopiedProvince.Holes`).
2. When moving, turning or resizing a group, every outline is fitted
   BEFORE any is drawn, so the group is fitted only to what is outside it.
   The "thin gap" rule only gives a gap to the group when the gap touches
   something outside it (a neighbour or a lone line). "Fit in place" (the
   Fit button) keeps fitting the selected provinces to each other, as
   before. Densify now gives a shared border the very same positions in
   both outlines (same step, same end first), so no sliver appears between
   two moved neighbours.
3. `TransformProvincesCommand`: a ring made flat by regenerating styles is
   detected; the borders of that ring are only resized, and the outlines
   are read again.

## Choices made without the owner (he asked to work in autonomy)
- A sea or lake moved WITHOUT its islands takes its holes along (an
  island-shaped empty hole), and the islands stay where they were, keeping
  their land like any neighbour. Other options were: refuse such a move,
  or fill the hole. Easy to change if he prefers another behaviour.

## Tests
- `tests/Model.Tests/EditingTests/IslandMoveTests.cs` (11 tests, 8 of them
  failed before the fix): lake and island moved and turned together, an
  empty hole stays empty, archipelagos moved and turned with fit 12 and 30
  keep every area within 1 %, neighbours moved against a province leave no
  sliver, fit in place still closes gaps, resizing with regenerated styles
  never throws.
- `MoveProvinceTests`: a province with a hole now moves with its hole.
- `EditingToolsV3Tests`: cut and paste carry a lake province and its island.

## Not done / limits
- A hole that fitting closes completely (narrower than the fit distance)
  is dropped; its island, being the same ring, is then refused as too
  small, so the whole move is refused.
- Mirror, non-proportional resize and river editing (same message from the
  owner) are handled in other work.

## What to try in the app
Make an archipelago with the island tool, add one inside a lake, select
all of it with some coast provinces, and drag, turn (Scale and rotate
tool) and resize it, with "Fit to neighbours" on.
