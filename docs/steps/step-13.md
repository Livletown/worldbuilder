# Step 13 report: Inkscape-style window, island generator, polish (5 December 2026)

App version 0.14.0. No change of the file format (still the format of
step 12): the background image's place was already stored in the map file.

## Decisions
| Question | Answer |
|---|---|
| How the window should look (the project owner, 5 December 2026) | "UI should be revised. Base yourself on Inkscape UI." |
| Which layout (decision card with a mock-up of four layouts) | "A: Inkscape layout": menu bar, icon toolbox on the left, tool controls bar on top, tabbed panels on the right, map mode and date in the bottom bar. Not chosen: a date timeline under the map, a simplified bar without menu, movable panels. |
| Move and scale the background image (the owner's reminder) | A "Move image" tool (key G, also "Move or resize..." in the Background panel): drag the image, or a corner to resize it with its proportions kept. |
| A quick way to erase while drawing (the owner: "maybe right clicking while using the draw tool? not sure though") | My call: with Draw and Draw straight, a right-drag erases the borders it crosses (like the Erase tool). The view still moves with the middle button and, as in Inkscape, with any button while the Space bar is held (for Mac trackpads, which have no middle button). |
| How the island generator works (my call) | Drag from the island's centre outwards (size and direction, like drawing an ellipse in Inkscape), see a preview, Re-roll, Apply. Settings: number of islands (a group), number of provinces, irregularity, stretch, coast style, inland style. |

## What was built
1. **Island generator** (new subset 1.7 Islands, `src/1-Model/1.7-Islands`):
   `IslandSettings`, `IslandShaper` (a "star-shaped" blob: a short sum of
   smooth waves round the centre, so an outline can never cross itself),
   `IslandPlanner` (places a group's islands so they never touch, leaves
   out any island that would cross or swallow existing borders, shares the
   provinces out by area), `IslandPlan`, `AddIslandsCommand` (draws each
   coast like the pen, then splits each island with the split tool's
   planner and command; one undo step). An island drawn inside a province
   is kept: it becomes a lake island.
2. **Window** (3.3): `MainWindow.axaml` rewritten; `MainWindowMenu.cs`
   (File, Edit, View, Map, Tools, Help), `MainWindowToolControls.cs` (the
   bar shows only the settings of the tool in use), `ToolHelp.cs` (name,
   key and help of each tool in one table), `MainWindowIslands.cs`,
   `EditingSessionTools.cs` (the tool switch, moved out of a file that grew
   too long). Help > Keyboard and mouse lists every shortcut. The theme uses
   Avalonia's compact density.
3. **Tools** (3.2): `IslandTool`, `BackgroundTool`; the eraser answers the
   right button while a pen is in use.
4. **Map view** (3.1): `MapView.RightButtonTool`, and the Space bar held
   down makes any drag move the view.

## Where things moved (for people used to version 0.13)
- Open, Save, Export, New empty map, Demo map: File menu.
- Undo, Redo, copy and paste, Merge, Fit selected: Edit menu (shortcuts unchanged).
- Line style and roughness: the bar on top, with Draw, Draw straight and River.
- Lasso, Fit to neighbours, Merge: the bar on top, with Select / move.
- River effects, Paint value, Split settings: the bar on top, with their tool.
- Dates: New / Change / Delete in the History panel (and the Map menu); the
  date shown is picked in the bottom bar.
- Background image and map colour strength: the Background panel.

## Review
An independent review found 13 points; fixed: the Island tool's message
counted 0 islands (its preview was replanned during Apply), a refused split
could leave an island half split (the whole command is now refused, so the
map is put back), the roughness slider was hidden for River, Split and
Island, "New empty map" left the bar showing the old tool, every island of
a group shared one coast pattern, a slider moved just before Apply was
ignored, menu items stayed enabled with no map, a file grew over 300 lines,
each mouse move replanned the islands against the whole map (now a quick
plain preview while dragging). Written down instead: the preview of a coast
may be slightly rougher than the added coast near other borders (the pen's
calming rule).

## Not done, known limits
- Panels cannot be dragged to other places (layout D was not chosen).
- Icons are simple drawings of this project, without labels (tooltips name them).
- Moving the background image is not an undo step (as before: the image is a
  tracing aid, not part of the map's shapes).
- Space-to-move works once the map has the keyboard focus (click on it first).
- Search and province statistics (named in the design doc's "comfort
  features") are not built.

## What to try in the app
1. Pick each tool in the toolbox: the bar on top changes.
2. Island tool (I): drag in the sea, set 5 islands and 12 provinces, Re-roll, Apply, then Undo.
3. Draw (D): draw a line across a province, then right-drag over it: it is erased.
4. Background panel: Choose image..., then Move or resize..., drag it and pull a corner.
5. Help > Keyboard and mouse.
