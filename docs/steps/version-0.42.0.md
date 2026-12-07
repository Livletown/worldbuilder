# Report: version 0.42.0, rivers that stick to borders, moving and editing rivers (7 December 2026)

The project owner's request: "add the possibility to edit rivers, select
them, rework the magnet (rivers don't really stick to provinces nodes),
move rivers etc". No file format change.

## What was there already (established, from the code)
- Since 0.16.0 rivers could be selected, moved and shape-edited, but only
  from OTHER tools: the Select tool (a click within 5 pixels of the
  river, then a drag) and the Edit shape tool. The River tool itself only
  drew rivers and selected one for the side panel.
- The magnet worked in one direction only: pen lines drawn near a river
  whose "Magnet" box is ticked followed the river. A river drawn along a
  province border was never put on the border: it stayed where the hand
  drew it, or (with the "River" style) meandered across it.
- The magnet looked only at the stroke's own positions: along a long
  straight piece of a stroke it could cut the river's bends, and a pen
  line that just crossed a river got a small kink along it.

## What was built
- **Model, subset 1.1**: `LineMagnet` (`LineMagnet.cs`,
  `LineMagnetBuild.cs`), a general magnet for lines. The parts of a line
  drawn along a "target" line are put exactly on it, through every node;
  positions are added every half magnet distance first, so long straight
  pieces are noticed; a spot near a node jumps onto the node; a run that
  only crosses a target (its spots within 3 magnet distances) is let go,
  except at the line's two ends, which land on a target they stop near;
  two targets meeting at a node (two borders at a junction) are followed
  through that node; a closed target (an island's coast) is followed the
  short way round.
- **Model, subset 1.5**: `RiverMagnet` (pen lines onto magnet rivers) now
  uses `LineMagnet`, so it also gets the points above. `RiverSticking`
  pulls a new river's stroke onto the province borders, lone lines and
  rivers near it; with a line style only the free parts are styled (each
  on its own, ends kept), the stuck parts stay exact.
- **Screen**:
  - River row: a new box "Stick to borders", ticked by default, with tool
    tips for it and for "Magnet" (which is about pen lines drawn later).
  - River tool: the selected river shows a small square handle halfway
    along it; dragging the handle moves the river (with its cut or water
    channel) as one undo step (`RiverToolMove.cs`, using the Select tool's
    `MoveSelectionCommand`). Status messages say how to move, edit and
    delete the selected river.
  - Side panel of the selected river: an "Edit shape (move its nodes)"
    button that picks the Edit shape tool with that river's nodes shown.

## Choices made without the owner (he asked to work on his own)
- Inferred: "rivers don't really stick to provinces nodes" means a river
  drawn along a border should lie exactly on it. Done as an option that
  is ON by default; untick it to draw rivers freely near borders.
- Inferred: a river that sticks to a border keeps no recipe (style, seed),
  because the recipe could only make the whole line again from the
  stroke and would lose the stuck parts. Its Edit shape then shows its
  exact nodes, not a route. Same rule as pen lines pulled by the magnet.
- Moving in the River tool uses a handle, not a drag on the river:
  a tributary is drawn by starting a drag ON a river, often the selected
  one, so a drag on the river must keep drawing.
- A river with "Split" on does not stick (found in review): switching
  Split off after the map was opened again erases every border lying
  exactly along the river (RiverShaper), so a split river stuck on the
  user's borders would erase them too. The row's hint says so.
- Between two spots on one target, the line follows the target only for
  up to 4 magnet distances; through a junction only when it is within 2
  magnet distances of both spots. Longer ways are detours (both sides of
  a narrow inlet or a thin province): the line goes straight there.
- The magnet distance stays 12 screen pixels; "a crossing" is a run whose
  spots lie within 3 magnet distances (36 pixels). A border followed for
  less than that is treated as a crossing, unless at an end of the line.

## Not done
- Sticking is done when a river is drawn; borders drawn or moved LATER do
  not drag rivers along (and a river moved with its handle is not stuck
  again at its new place).
- No snapping of single nodes dragged in Edit shape onto province nodes.
- A target that ends in the middle of another (a T-junction) is not
  followed through: the line cuts that corner.
- A shallow crossing (about 30 degrees or less) is kept and followed for
  a short stretch; the straight jump between two unrelated targets
  counts as stuck, so it gets no style.
- Every new river copies each border's line once to test its box (about
  15,000 lists on a large map); fast enough here [inferred], could use the
  spatial index later.
- A tributary started exactly on the selected river's handle moves the
  river instead (click elsewhere first to unselect it).
- Several rivers cannot be selected in the River tool (the Select tool
  still does that, with Shift).

## Review
A separate review session (without the writer's context) found 3 medium
and 6 low points. Fixed: long detours along a target and through a far
junction, split rivers no longer stick, a jitter on the handle is not a
move, comments on the piece index and in `RemoveInlineSpots`. The rest is
written down under "Not done".

## Tests
- `LineMagnetTests` (model, 7 tests, one for a narrow inlet's mouth): every node of a zigzag target from
  a 2-position stroke; crossing left alone; ends on a target and on a
  node; two targets through their junction; a closed target the short
  way; a styled river exact along a border, free part styled, recipe
  only when nothing stuck.
- `RiverEditingToolTests` (real window, 2 tests): a river drawn 5 pixels
  beside the island's border lies on it, not when the box is off; the
  handle moves the river and Ctrl+Z puts it back; the panel's Edit shape
  button opens the Edit shape tool on that river.
- The old magnet tests still pass unchanged.

## What to try in the app
1. Draw an island, pick the River tool, and draw a river roughly along
   its coast, then turn into the land: the coastal part lies exactly on
   the coast, through every corner.
2. Click the river: a small square appears halfway along it. Drag the
   square to move the river; Ctrl+Z puts it back.
3. Click "Edit shape (move its nodes)" in the panel on the right to drag
   its nodes.
4. Untick "Stick to borders" to draw a river freely next to a border.
