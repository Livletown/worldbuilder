# Step 10c report: editing tools and attributes on cities (5 December 2026)

The project owner tested version 0.7.0 and asked for more editing tools.
Part A (this report) holds every tool that needs no change of the file
format (app version 0.9.0, merged). Part B, attributes on cities, is at
the end of this report: app version 0.10.0, file format 1.7.

## Decisions
| Question | Answer |
|---|---|
| What the pen's "route" is (the project owner, 5 December 2026) | The rough path the line style works from, clicked as straight segments with nodes. With a style, the style turns it into a border exactly as for a freehand stroke; with no style (or the Rule style), the border stays straight. No roads, no new map element. |
| How Select and Move become one tool without accidental moves (my call; step 10b found a province moved about 200 km by a drag meant to select) | Only a province that is ALREADY selected moves, and only after the cursor has gone 6 pixels. A drag that starts anywhere else draws a selection rectangle (or lasso). |
| Which provinces a rectangle or lasso selects (my call) | Those whose label point (a point well inside the province) is inside the area. |
| Which attribute the Paint tool paints (my call) | The one whose map mode is shown, so the colours change under the brush. |
| Where copies go (my call) | Inside the app, not the system clipboard; dropped when another map is opened. |

## What was built
1. **Select / move** (`SelectTool.cs`, `SelectToolArea.cs`, `SelectToolMove.cs`,
   `AreaSelection.cs`, subset 3.2). Click, Shift-click, rectangle, lasso
   ("Lasso" tick box), drag a selected province to move the whole selection
   as one undo step, "Fit selected" (now one undo step for the whole
   selection), "Merge selected". The old Move province tool is gone.
2. **Moving, resizing and turning several provinces at once** (model).
   `ProvinceMap.PlaceShapes` (`ProvinceGroupMover.cs`, 1.1): the whole group
   is lifted out first, then each outline is drawn; provinces outside the
   group never lose land; if one of the group would vanish, nothing is
   done. A single move now uses the same code. `TransformProvincesCommand`
   and `ShapeTransform` (1.5; the turn uses PlainMath, CLAUDE.md rule 7).
3. **Draw straight** (`PenToolNodes.cs`): click nodes; click the last node
   again (or double-click, or Enter) to finish; click the first node to
   close a shape; Backspace takes back a node, Escape drops the route.
   Nodes snap to junctions and borders like the freehand pen.
4. **Paint** (`PaintTool.cs`, Paint row in `MainWindowPaint.cs`): sweep over
   provinces to give them the value chosen in the Paint row, one undo step
   per sweep, at the date shown. Group levels are painted with the group
   rules (`PlaceInGroupCommand`). Shift-click picks a province's value up.
   Nothing is painted until a value is chosen ("(none)" removes values).
5. **Scale and rotate** (`TransformTool.cs`): corner squares resize the
   selection round its centre, the round handle above turns it (Shift:
   15 degree steps). "Regenerate styles" (on by default): borders that still
   have their style recipe are generated again at the new size
   (`BorderRestyler.cs`), so a coast three times bigger gets more bays, not
   three times bigger ones.
6. **Shortcuts** (`MainWindowShortcuts.cs`, `EditingSessionClipboard.cs`):
   Ctrl+A select all, Ctrl+Shift+A select none, Ctrl+C copy, Ctrl+X cut,
   Ctrl+V paste at the cursor, Ctrl+M merge, Delete deletes the selected
   provinces (Select / move, Scale and rotate) or the selected river or city
   (River, City); one letter per tool: H pan, D draw, N draw straight,
   S select / move, E erase, B paint, T scale and rotate, R river, C city.
   Keys typed in a text box or a list never trigger them. Pasted copies keep
   the names and the values (with their history) of what was copied.

## Not done, known limits
- Paste and move fill only EMPTY space (sea, blank map, the hole left by
  Ctrl+X); pasted over other provinces, the paste is refused. On a full map,
  cut first or paste over the sea.
- Provinces with a hole (a lake or a province inside) still cannot be
  moved, resized, turned or copied.
- Restyled borders get no recipe of their own, so a second resize cannot
  generate them again; a restyled line that would touch itself is only
  resized instead.
- Measured: moving all 1,600 provinces of a 40 x 40 grid at once took about
  0.8 s (Release). Whole-map moves of 5,000 provinces have not been timed.

## Independent review
A separate session reviewed the change (12 findings). Fixed: Ctrl+X
deleted provinces it could not copy; Paint erased values when no value was
chosen, and painted an attribute from a newer app; "Fit selected" was one
undo step per province and fitted them one by one; quarter turns were not
exact; the turn angle read "260 degrees" instead of "-100"; restyled lines
were not checked for touching themselves; a file and a function over the
size limits; a stale comment; Ctrl+C with nothing selected emptied the
copies; letters typed in a list switched tools; paste ignored "Fit to
neighbours". Added tests for pieces of a paste landing apart, fitting a
whole selection, Escape during a move, cut with a province with a hole, and
painting with no value chosen. Finding 11 (paste refused over land) is
written above as a known limit; the 5,000-province timing is not measured.

## Tests
Model 469 and Presentation 107 passed before the review fixes; after them,
Model group-edit tests 12, Presentation 112, Architecture 22. New files:
`GroupEditCommandTests.cs` (Model), `EditingToolsV3Tests.cs` and
`ShortcutTests.cs` (Presentation). Picture: `editing-tools-step-10c.png`.

## What to try in the app
- Select / move: drag across the demo map: a dashed rectangle selects,
  nothing moves. Then drag one of the blue provinces: the whole selection
  moves. Tick "Lasso" and draw round an irregular region.
- Ctrl+X a few provinces, move the cursor over the hole, Ctrl+V.
- Draw straight with the Rule style or Exact: click four corners and the
  first one again. Then the same with Fjords: the clicked route becomes a coast.
- Show an attribute's map mode, pick Paint, choose a value, sweep.
- Select a styled island, Scale and rotate, drag a corner outwards, with and
  without "Regenerate styles".

## Part B: attributes on cities (version 0.10.0, file format 1.7)

| Question | Answer |
|---|---|
| Which attributes a city can have (my call) | The same ones as provinces, so a city coloured by a map mode means the same as a province of that colour. Not group families: their rules place provinces in groups. |
| Where the values are kept (my call) | In the same attribute book as the provinces' values, under the city's ID (IDs are unique in the whole map). Dates, undo and saving then work as for provinces. |

What was built:
1. `SetCityValueCommand` (1.5): one or several cities get one value (or
   none), one undo step, at the date shown. Refused for a missing city, a
   group family, an attribute from a newer app, a value that does not fit.
   `MapDocument` accepts values owned by cities; `MapEditor.ToDocument`
   keeps the values of existing provinces and cities only (a deleted city's
   values stay in memory so Undo brings them back).
2. File format 1.7 (`FeaturesJson.cs`, `CityValuesJson.cs`, docs/file-format.md):
   a city may have `values` and `history`, written like a province's. A
   1.6 app keeps them as unknown fields. Wrong city values (naming a deleted
   attribute, choice or date, or a group family) are left out instead of
   refusing the file, because a 1.6 app keeps them without understanding them.
   The sample map gives Westhold a culture and a population.
3. Side panel (`FeaturePanelValues.cs`): with the City tool, the selected
   city shows one row per attribute (list or box, as for provinces).
4. Map (`CityColouring.cs`, `FeaturePainter.cs`): in an attribute's map
   mode, a city with a value is filled with the value's colour (dark edge).

Not done: cities in groups; the Paint tool, rectangle selection and
"values over dates" work on provinces only; the legend counts provinces
only (a coloured city is not counted); `MapJsonReader.cs` was already over
the 300-line guide (307 lines) and is now 313.

Independent review of part B (11 findings). Fixed: group values on cities
read from a file are now left out; each value row applies to the city it
was made for, not to the city selected later; a refused list choice is
shown as it really is; one shared helper runs the panel's commands; comments
now say that value owners may be cities; the "delete date" question says
the count includes cities; the format document says which wrong city
fields are still refused; tests added for deleting a choice, an attribute
and a date while cities have values, and for a group value on a city. Not
done: renaming `OnlyProvinces` and `FoundValues.ProvinceId` (comments added
instead), the legend count, splitting `MapJsonReader.Read`.

Tests: new `CityValueTests.cs` (Model, 6), `CityValueFileTests.cs` (Storage,
9 cases), and a window test in `RiverAndCityToolTests.cs` (sets a city's
value in the panel and checks the square's colour on screen). Picture:
`city-values-step-10c.png`.

What to try: open the demo or a map with an attribute, pick the City tool,
click a city, set its culture in the right panel, then show the Culture map
mode. Save, reopen: the value is still there. Ctrl+Z takes it back.
