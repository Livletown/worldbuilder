# Report: version 0.48.0, view mode (18 December 2026)

The project owner's request: "create a view mode. The files can now be
saved into view mode, people can see them, navigate through all the
information but not edit them (unless unticking view mode)."
File format 1.27.

## What was built
- File > **View mode (no changes)**, a tick. While it is on:
  - a **View mode** label shows in the status bar (a click on it unticks
    view mode) and the window's title ends with "(view mode)";
  - only the **Select** and **Pan** tools can be picked; a key or the Tools
    menu asking for another tool gets Select. Clicking a province still
    shows its name, values, state and history in the side panel;
  - every menu item and button that changes the map is greyed out (Undo,
    Redo, Cut, Paste, Delete, Merge, Fit, Freeze, Mirror, new/change/delete
    date, line styles, background images, Make states, Import characters
    and states, and the View menu's look items: names, borders, look,
    order of map modes, hide by tag, because the look is saved with the map);
  - the history text can be read and scrolled but not typed in;
  - map modes, dates, the legend, the timeline, Export picture, Export
    characters and states, and the Characters, States, Lineages, Family
    tree and Functions windows all still work, to look.
- Saving keeps view mode in the file (`"viewMode": true`), so the map
  opens in view mode on a friend's computer. Ticking or unticking counts
  as an unsaved change (not an undo step).
- Where: 1.5 `MapEditorViewMode.cs` (+ one check at the top of every
  `Execute`, `HideOrShowTag`, `SetLook`, `SetBackground(s)`, `Undo`,
  `Redo`), `MapDocument.ViewMode`; 2.1 `FieldNames.ViewMode`,
  `MapJsonReader.cs`, `MapJsonWriter.cs` (docs/file-format.md, top table
  and section 3); 3.3 `MainWindowViewMode.cs`, the File menu item and
  status-bar label in `MainWindow.axaml`, small changes in the history
  panel, the side panels, the timeline, the state panel, the Functions
  window and `ToolWindows.FollowChanges`.

## Why it is built this way
- The guarantee is in the map editor, the one door for every change
  (CLAUDE.md rule 6): one check there refuses any change in view mode,
  even from a window or button that the screen forgot to grey out (or
  that is added later). Greying out on the screen is only for comfort.
- When a change is refused, the editor raises `EditRefused`; panels and
  windows then show the map's true values again, so a list does not keep
  showing a value that was not set.
- No password, as asked ("unless unticking view mode"): view mode
  protects a map from changes made by mistake, not from a person who
  wants to change it. Anyone can untick it.

## Inferred, not asked (say if you want otherwise)
- The look (names on the map, which borders are drawn, order of map
  modes, hiding by tag) is locked too, because it is saved in the file.
  It could instead be left free for the viewer, unsaved.
- Background image switching ("Next image") is locked for the same reason;
  "Show the image" and its opacity slider stay free (not saved).
- The Characters, Lineages and States windows keep what is typed in their
  boxes when they refresh (on purpose, since 0.41.0). In view mode a
  change typed there is refused with a message, but the typed text stays
  in the box until the window is refreshed or closed.
- A 1.26 app (0.47.0) opens a file in view mode ready to change: it does
  not know view mode, but keeps the field, so the map is in view mode
  again in 0.48.0.

## Tests
- Model: every kind of change refused in view mode with the same reason
  (and a count of the `Execute` kinds, so a new kind must be added to
  the test); view mode kept by `ToDocument`; unticking allows changes.
- Storage: read, saved back, left out when off, a wrong value refused;
  `format-1.27.map.json` added to the old-version files.
- Window: tick, label, title, locked tools and buttons, Ctrl+Z refused,
  saved and opened again in view mode, unticked by the label with every
  button back.
- A separate review session checked the change; its findings were fixed
  (history text keys and style buttons in view mode, background image
  methods, two more windows following refusals, more tests, comments).

## What to try in the app
1. Open a map, tick File > View mode, save it.
2. Open it again: the View mode label shows; try the Draw key (D): the
   Select tool stays; click provinces, change map modes and dates, open
   Characters and the timeline.
3. Click the View mode label: everything can be changed again.
