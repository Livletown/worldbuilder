# Report: version 0.18.0, finding groups among thousands, node buttons, app icon (6 December 2026)

The project owner's request after 0.17.2: add and remove nodes in Edit
shape as in Inkscape, move "Give the Draw tool's style" into that tool,
make groups easy to navigate when there are as many as the counties of a
grand strategy game (a list in its own window, search, sorting, favourites,
and anything else that helps), and give the app an icon.
**File format 1.9** (the owner chose to save stars and "last used" in the map).

## 1. Groups at scale (subsets 1.3, 1.5, 2.1, 3.3)
- **Saved in the file (1.9, established by `OldFileTests`, `GroupFamilyFileTests`)**:
  a group has an optional `favourite` (true) and `lastUsed` (a counter,
  not a date: the bigger, the more recent). Both are written only when set.
  A 1.8 app keeps them as unknown fields. Stored file `format-1.9.map.json` added.
- **Model**: `ProvinceGroup.Favourite`, `.LastUsed`; `FavouriteGroupCommand`
  (one undo step per star); `PlaceInGroupCommand` raises the chosen group's
  counter in the same undo step, only when it changes something.
- **Attribute window**: a level no longer lists its groups. It shows
  "N group(s)" and a **Groups...** button opening `GroupListWindow`: search,
  "Sort by", stars, and an editor for the selected group (name, colour,
  favourite, Remove), plus "Add a group". Changes stay in the window's draft
  until OK, as before.
- **Search and sort rules** (`GroupListing.cs`): favourites always first;
  name A-Z or Z-A (numbers by value: "County 2" before "County 10"), last
  used, order made, larger group; a search ignores capitals and accents
  and also matches the larger group's name ("brittany" lists its areas).
- **Side panel and Paint row**: the drop-down list holds "(none)", the
  favourites, the 8 most recently used groups and the current one (a level
  with 25 groups or fewer shows them all). **Find...** opens
  `GroupChooserWindow`: the same searchable list with the number of
  provinces of each group, stars, "(none)", and **Show on map** (selects
  the group's provinces and zooms to them, window stays open). In the side
  panel, a star button sits beside Rename / Remove group; in the Paint row,
  a star button stars the group being painted.
- **Speed** (established by tests): sorting and searching 5,000 groups
  about 2 ms; the list builds only the rows on screen (3,000 groups: fewer
  than 200 rows built).

## 2. Edit shape (subset 3.2, `ShapeToolNodes.cs`)
Adding (double-click) and deleting (Delete) nodes already existed since
step 10e but was hidden. Now, as in Inkscape: **Add nodes** button and the
**Insert** key (a node in the middle of each segment whose two ends are
selected: click a segment, then Insert; press again to halve again),
**Delete nodes** button, **Ctrl+Alt+click** on a segment (add) or a node
(delete). **Give the Draw tool's style** moved from the Edit menu to this
tool bar: it acts on the borders of the selected nodes, or on every border
shown when no node is selected.

## 3. App icon (packaging, 3.3, 4)
The owner's SVG is kept in `packaging/icon/`, drawn at 1024 px, then
`make-icons.py` makes `worldbuilder.ico` (Windows: program file, installer,
window corner) and `worldbuilder.icns` (macOS app bundle).

## Choices made without the owner (he can overrule)
- Recently used = provinces were put in the group (side panel or Paint),
  not merely looked at; re-painting provinces already in it does not count.
- 8 recent groups and a "show all" limit of 25 in the short lists.
- The chosen sort is remembered while the app runs, not saved.

## Review
Independent review: 2 bugs, 7 risks, readability points. Fixed: "Find..."
after "Show on map" placed the shown provinces instead of the ones selected
before (now the selection is taken first); the group window rebuilt its
editor on every reload and during its own clicks (now once, after the
click); faster short lists; Paint row listener removed for a closed map;
counter overflow; a junction Ctrl+Alt+clicked keeps the selection; help text
notes that some keyboards take Ctrl+Alt+click; icon resource test.
Written down only: the owner's first name remains in older files (the
planned privacy clean-up), and the icon PNG is made by hand with a browser.

## Not done
- Ctrl+Alt+click is not covered by an automatic test (the buttons and keys are).
- No test opens the "Find..." window itself (it waits for the user); its
  parts (list, stars, Show on map) are tested.

## What to try in the app
1. Attributes > Edit a group family: each level shows "Groups...".
2. Select a province: in the side panel, "Find..." beside a level's list;
   type a few letters, Enter. Star a group, see it first everywhere.
3. Paint tool in a group level's map mode: short list, Find..., star.
4. Edit shape: click a segment, press Insert (or "Add nodes").
5. The window corner, the taskbar and the installer show the new icon.

## Tests
Full suite passed locally: Model 592, Storage 181, Presentation 222,
Architecture 25. New: `GroupFavouriteTests` (Model), favourite/lastUsed in
`GroupFamilyFileTests` and `OldFileTests` (Storage), `GroupNavigationTests`
and `ShapeToolNodesTests` (Presentation; pictures
`artifacts/visual-tests/groups-window-0.18.0.png` and `edit-shape-buttons-0.18.0.png`).
