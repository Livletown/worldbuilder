# Step 10e report: edit a province's shape node by node (5 December 2026)

App version 0.12.0. No change of the file format (still 1.7): an edit only
moves points and changes border lines and recipes, which every format
already holds.

## Decisions
| Question | Answer |
|---|---|
| Which nodes the tool moves on a styled (wiggly) border (the project owner, decision card, 5 December 2026) | "Both, with a Route/Nodes switch". With "Edit routes" on, a border that still has its recipe shows its route (the rough guide its style made it from) and the style makes the border again after each edit, with the same seed. Borders without a recipe, and every border with the switch off, show their exact nodes. |
| Can a junction (where borders meet) be deleted? (my call) | No, only moved: deleting it would change which borders meet. The Eraser removes whole borders. |
| What a refused edit does (my call) | Nothing changes: an edit that would make a border cross or touch another, put a junction on another, or move land from one province to another (for example a lake pulled away from its island) is refused with a message. |
| How many provinces at once (my call, after the review) | At most 50: a whole map selected would show about a million nodes. |
| Tool key (my call) | O. |

## What was built
1. **Reshaping in place** (subset 1.1): `ProvinceMap.ReshapeBorders`
   (`ProvinceMapReshaping.cs`, algorithm in `BorderReshaper.cs`, request in
   `BorderReshape.cs`). Points and borders keep their IDs, so a border shared
   by two provinces changes for both: no gap can open. The result is checked
   for crossings and with the same area matching used when a map is opened.
   `ElementStates.Compare` now reports borders at a moved point and the
   provinces along a changed border, so the screen redraws them.
2. **The command** (subset 1.5): `ReshapeBordersCommand` ("Edit shape"):
   moved junctions, new exact lines, new routes (generated again by
   `BorderRestyler.FromGuide`), as one undo step. In route mode, styled
   borders at a moved junction are made again too.
3. **The Edit shape tool** (subset 3.2): `ShapeTool.cs` (+ `ShapeToolMouse.cs`,
   `ShapeToolEdits.cs`, `ShapeToolPaint.cs`, `ShapeNodes.cs`). Click a
   province (Shift-click: another one too; the provinces selected with the
   Select tool are edited when the tool is picked). Squares are junctions,
   small squares inner nodes, a dashed orange line is a route. Click or
   Shift-click nodes, drag a rectangle round several, drag one to move them
   all, drag a segment to move its two nodes, double-click a segment to add
   a node, Delete or Backspace removes the selected inner nodes, Escape
   unselects. Window: the "Edit shape" tool button and the "Edit routes"
   tick box.

## Not done, known limits
- Junctions cannot be joined, split or deleted with this tool.
- A route edit makes the whole border again: its small wiggles change,
  not only near the moved node.
- A border cut by a later line has no route any more; it shows its exact
  nodes even with "Edit routes" on.
- A river running along an edited border does not follow it; cities do not
  move either (a city can end up in the neighbouring province).
- A move of hundreds of junctions on a 5,000-province map can take a second
  or more (each moved junction is compared with every point).
- With "Edit routes" off, a styled border whose junction moves keeps its
  recipe; the recipe's guide then starts at the junction's old place. This
  is harmless: every use of a guide first puts its ends on the junctions.

## Independent review
A separate session reviewed the change (9 findings). Fixed: undo could lose
a border's recipe when its line was made again with the same inner
positions (roughness 0), now the replaced recipe is set aside (test added);
selected inner nodes could jump to another node after undo, now kept only
through the tool's own move on unchanged lines (test added); node look-ups
were slow on big selections (dictionary, list made once, at most 50
provinces, provinces dropped when another tool is picked); `ShapeTool.cs`
was over 300 lines (split); a comment and a loop in `ElementStates.cs`;
the speed note in `BorderReshaper.cs`. Written down instead: the recipe kept
in exact mode (above). READMEs: the step 10e paragraphs were kept short,
but the 1.1 and 1.5 READMEs were already over 15 lines.

## Tests
New: `ReshapeBordersTests` (7, model), `ReshapeBordersCommandTests` (5),
`ShapeToolTests` (8, including the window and a picture,
`edit-shape-step-10e.png`). The full local suite passes.

## What to try in the app
1. Draw two provinces side by side, pick Edit shape (O), click one.
2. Drag the junction at the top of their shared border: both follow.
3. Double-click the shared border to add a node, drag it out; Delete it.
4. Draw an island with a style, click it: drag a route node (dashed
   orange); the coast is made again with the same look. Untick "Edit
   routes" to see and drag the exact nodes instead.
5. Try to drag a node across another border: refused, with a message.
