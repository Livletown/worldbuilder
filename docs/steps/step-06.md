# Step 6 report: MVP release 0.1 (5 December 2026)

## What was built
- **Open, Save, Save as** (toolbar buttons; Ctrl+O, Ctrl+S, Ctrl+Shift+S,
  Cmd on Mac). The window title shows the file's name and a `*` while there
  are unsaved changes. New empty map, Demo map, Open and closing the window
  ask "Save the changes?" first (Save / Don't save / Cancel). A map file
  given on the command line is opened at start.
- **Compressed files**: "Save as" offers a second kind, `.map.json.gz`:
  the same text, compressed with gzip. Demo map of 5,000 provinces: 9.3 MB
  plain, 2.8 MB compressed; saving takes about 0.8 s and opening about
  0.5 s, in the background (measured on the cloud test machine, Release
  build). A compressed file is recognised by its first bytes, whatever its name.
- **Background image beside the map file** (the project owner's choice, 5 December):
  `Europe.map.json` gets `Europe.background.png`; the map file names it and
  stores its place. "Save as" elsewhere takes the image along. A missing
  image does not stop the map from opening (a message says so).
- **Autosave and crash recovery**: every 2 minutes, a map with unsaved
  changes is copied into a private folder (`AppData\Local\Worldbuilder\Recovery`
  on Windows, `Library/Application Support/Worldbuilder/Recovery` on macOS),
  never over the user's file. A normal close deletes the copy. At the next
  start, a copy left by a crash is offered: Recover / Delete it (closing
  the question keeps it for later). Each running app locks its own slot, so
  two open Worldbuilders never take each other's copy.
- **Install guide**: `docs/INSTALL.md` now says how to save, send (both
  files, or the compressed kind), open and recover maps.
- Where: model `BackgroundImage`, `MapWithImage`, `MapEditor.ChangeCount`
  (1.5); `BackgroundJson` (2.1); `MapFileStore`, `BackgroundFiles`,
  `AutosaveStore` (2.2); `IMapFiles`, `MainWindowFiles`, `MainWindowFileButtons`,
  `MainWindowSaveAs`, `MainWindowBackground`, `ChoiceDialog` (3.3);
  `MapFilesConnector` (4.1), `AppFolders` (4.2).
- **File format 1.1**: one optional field, `background` (docs/file-format.md).
  1.0 files open unchanged; a 0.0.x app opens 1.1 files and keeps the field.
- **Tests**: 395 in total (60 new): compressed files, image beside the map,
  wrong `background` fields, autosave slots and crashes (imitated with an
  unlocked lock file), the window's rules with pretend files (unsaved
  changes, the question, autosave only when needed, recovery, slow and
  failing saves). Version 0.1.0.

## Why it was built this way
- The window (set 3) may not use storage (set 2): it asks through
  `IMapFiles`, and the app host connects the two. Tests use pretend files.
- The map is copied on the window's thread (7 ms at 5,000 provinces), then
  written in the background, so drawing can go on during a save.
- Autosaves, deletions and the close run one after another (a queue), so
  an old autosave can never land after a newer one or after a deletion.
- The background image is not an undo step (it is a tracing aid, like the
  colour slider); it still counts as an unsaved change. This is a written
  exception to the "commands only" rule.

## Independent review
A separate session reviewed the change (three findings confirmed with
throwaway tests). All fixed, with tests:
- After a recovery, the old copy was deleted even if the new autosave
  failed (now only after a confirmed write).
- Opening another map while a slow save ran could point the new map at
  the old file (now ignored; one save at a time).
- A map from someone else could name any file in its folder (for example
  "passwords.txt") as its background; the next save would copy it beside
  the map. Now only image endings are accepted, Windows device names are
  refused, and bytes that are not a picture are not kept.
- "Save as": the compressed kind could be ignored, and an added ending
  could replace an existing file without asking (both fixed; the second
  is not tested, since the system dialog cannot run in tests).
- The original path of an autosave is written first; a second close click
  no longer opens a second question.

## Not done yet
- No file association: double-clicking a `.map.json` file does not open
  Worldbuilder yet (the installer would need to register it).
- The background image cannot be moved or resized after loading.
- Opening a very large or hostile compressed file is not limited in size.
- No test runs the real system dialogs or a real crash (inferred safe from
  the slot tests). Known since step 2b: each edit takes about 0.1 s at
  5,000 provinces.
- Step 5's terrain styles are merged without the project owner's visual approval
  ("merge now, tune later"); tuning becomes style version 2.

## What to try
Install 0.1.0 once released. Draw a few provinces, load a background image,
Ctrl+S: two files appear. Close and reopen with Open. Try "Save as" with the
compressed kind and compare sizes. To test recovery: draw, wait 2 minutes,
then force-quit the app (Task Manager or Force Quit); the next start offers
the map back.
