# Step 4 report: drawing tools (4 December 2026)

## What was built
- **1.1 Geometry** (`src/1-Model/1.1-Geometry/`): the base of undo.
  - `EditJournal`: while an edit runs, the few low-level methods that really
    change the map (add or remove a point, border or province) first note
    the element as it was. Every algorithm is recorded this way, including
    ones added later.
  - `ElementStates`: the touched elements at one moment (or "did not exist").
    `Compare` turns two of them into the change report the renderer reads.
  - `ProvinceMapUndo.cs` (second half of `ProvinceMap`): `StartRecording`,
    `StopRecording`, `CurrentStatesOf`, `RestoreStates`. `StateRestorer`
    puts elements back without searching the map for areas again.
- **1.5 Map document** (`src/1-Model/1.5-MapDocument/`): the commands.
  - `MapEditor`: a map open for editing, the only door for changes:
    `Execute(command)`, `Undo()`, `Redo()`, a `Changed` notice, and
    `ToDocument()` (a read-only copy, for saving in step 6).
  - `IMapCommand`, `DrawLineCommand`, `MergeProvincesCommand` (several
    selected provinces, one undo step), `CommandHistory` (at most 1,000
    steps; a new command clears the redo list), `HistoryEntry`, `CommandResult`.
  - A refused command changes nothing and adds no step. A command that
    fails with an error is fully put back before the error is reported.
- **3.1 Rendering**: `IMapTool` (what a tool looks like to the map view);
  `MapView` gives the left button to the tool and the right or middle
  button to panning; tool marks are drawn on the thin top sheet, so a
  stroke never redraws the map. `MapPainter` draws an optional background
  image under the provinces, and `FillOpacity` makes province colours
  see-through.
- **3.2 Editing tools**: `PenTool` (press, draw, release; a stroke ending
  near its start is closed; the line is simplified to half a pixel; a dot
  shows a junction the line will reuse, a ring a border it will join),
  `SelectTool` (click, Shift- or Ctrl/Cmd-click, merge the selection; the
  first province clicked keeps its ID and name), `ToolSettings`.
- **3.3 Interface**: toolbar (New empty map, Demo map, Move / Draw / Select,
  Merge selected, Undo / Redo with the step's name, Background image...,
  Remove image, a "Map colours" slider), Ctrl+Z / Ctrl+Y / Ctrl+Shift+Z
  (Cmd on Mac), Escape. `EditingSession` connects editor, tools and view.
- **Tests:** 38 new (293 in total): undo of random edits gives back exactly
  the same map, element by element, and the map's lookups agree with a
  freshly built map; redo the same; editor rules (history, refusals,
  failures, recipes, limit); pen (closing, snapping marker, clicks, Escape);
  selection and merge; drawing with simulated mouse and keyboard in the real
  window; renderer shapes equal to a full rebuild after random commands,
  undos and redos; background image and see-through colours (real pixels).
  Version 0.0.6. File format unchanged.

## Speed (measured in the cloud test machine, Release build, demo map of 5,000 provinces)
| | time |
|---|---|
| Drawing a line (on release of the button) | 107-143 ms |
| Merging two provinces | about 107 ms |
| Undo or redo | 0-2 ms |
| While drawing (stroke and snap marker) | only the top sheet is redrawn |

Reading (inferred): the stroke itself follows the mouse at once; the map
updates about a tenth of a second after the button is released. That delay
is the model's search for areas over the whole map (known since step 2b),
not the new code. A local-only search could cut it if the project owner finds it slow.

## Why it was built this way
- Undo keeps only what a command touched, not a copy of the map, so undo
  is fast (about 1 ms) and 1,000 steps stay small in memory.
- Tools only turn mouse input into commands; undo works for every tool
  without the tool doing anything.
- Distances for tools are in screen pixels (snap 8 px), so the pen feels
  the same at every zoom.

## Independent review
A separate session checked the change (including throwaway tests: random
commands with undo and redo against a fresh renderer; a second mouse button
pressed mid-stroke) and found no bug that can break the map. Its findings:
- Fixed: a stroke kept drawing if the window lost the mouse mid-drag (now
  dropped); dragging the colour slider kept thousands of unused brushes;
  an internal error in a command would close the app (now a status
  message, map unchanged); a province refused half-way by the store left
  entries behind (now checked first) and a failed put-back could hide the
  first error; switching tools cleared the selection (now kept; Escape
  clears it); a zero-size image or view gave an invalid placement, and
  replaced images were never freed; a missing doc tag; no test of the
  renderer after undo/redo (added) or of Escape in the window (added).
- Written down, not fixed: each line or merge searches the whole map for
  areas (about 0.1 s at 5,000 provinces, above); merging many provinces at
  once does it once per province (about 1 s for 10). No test simulates a
  lost mouse capture (the headless test window cannot produce one).

## Not done yet
- The background image is not saved: it is shown only while the app runs,
  and it cannot be moved or resized after loading. Saving it (inside the map
  file or beside it) is an open choice for the project owner.
- Opening and saving files (step 6); province names (step 7); the style and
  roughness brush (after the style lab, step 5). Recipes of borders cut by a
  line are set aside (and come back on undo); step 5 decides how a cut
  border's style is kept.

## What to try
Install 0.0.6 once released. Click "New empty map": the Draw tool is
picked. Hold the left button and draw a closed shape: it becomes a
province. Draw a line across it: it splits. Watch the red dot or ring
near existing lines: that is where your line will join. Pick Select,
click a province, Shift-click its neighbour, "Merge selected". Ctrl+Z /
Ctrl+Y (Cmd on Mac) undo and redo. "Background image..." loads a picture
to trace over; the "Map colours" slider makes provinces see-through.
Right-drag moves the map in every tool. Worth checking: does drawing feel
fast enough on the demo map of 5,000 provinces?
