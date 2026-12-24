# Report: version 0.48.1, view mode hides the editing interface (24 December 2026)

The project owner, after trying 0.48.0: "I shouldn't see the different
tools and the usual UI in view mode." No file format change.

## What was built
- In view mode these parts are now **hidden** (not only greyed out): the
  toolbox, the tool controls bar, the Edit and Tools menus, the History
  and Background tabs of the side panel, and the menu items that change
  the map (Import characters and states; names, borders, look, order of
  map modes, hide by tag; new/change/delete date, new line style, make
  states, name lists, background image).
- The side panel shows the selected provinces and cities as **lines to
  read** (`AttributePanelReading.cs`): the name, "Culture: Breton", one
  line per level of a group family, the state with its place, flag and
  the holders of its functions (a click on a holder still opens the
  family tree), and the dated changes. "Set a value over dates..." is
  left out. The attribute list and its
  New / Edit / Delete buttons are hidden.
- The Select tool is the only tool in view mode, also through the tool
  keys (a click on a province shows its values; the right button moves the
  view, the wheel zooms).
- The "View mode" label moved to the top right, beside the app's name, and
  says "View mode: click to make changes"; a click leaves view mode.
- What stays: File (open, save, export, view mode), View (legend, state
  panel, background image shown or not, history text, timeline, zoom,
  show hidden), Map (Characters, Family tree, Lineages), Help, the map
  mode and date lists, "Also show", the history text and timeline panels.
- Where: 3.3 `MainWindowViewMode.cs` (`HideEditingParts`),
  `AttributePanelReading.cs`, names added in `MainWindow.axaml`.
  Picture: artifacts/visual-tests/view-mode.png (made by the tests).

## Why it is built this way
- Hiding is what the reader sees. The keyboard shortcuts (Ctrl+Z,
  Ctrl+V, Delete...) are stopped by the map editor, which still refuses
  every change (0.48.0), whatever the screen shows.

## Inferred, not asked (say if you want otherwise)
- The File, View, Map and Help menus stay, with only their reading items,
  so a reader can still open another map, export a picture and leave view
  mode.
- "Show names on the map" (K) stays off-limits in view mode, because the
  names setting is saved with the map. If readers should switch names on
  themselves, it can become a setting that is not saved.
- The status bar's "Also show" row (a second map mode seen through the
  first) stays: it changes only what is shown, nothing in the file.

## Tests
- Window: the hidden parts are hidden in view mode and back after it;
  map mode and date lists, the Characters menu item stay; the side panel
  shows "Culture: Breton" with no list or box in view mode.

## What to try in the app
1. Open a map in view mode: only the map, the side panel, the map mode and
   date lists and a few menus are left.
2. Click provinces: their values show as lines in the side panel.
3. Click "View mode: click to make changes" at the top right: the tools
   come back.
