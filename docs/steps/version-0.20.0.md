# Report: version 0.20.0, brushes, number painting, image undo, overlapping and moving groups, tags (6 December 2026)

The project owner's requests after 0.18.0: Ctrl+Z for background images;
Paint showing only favourites when a map mode has more than 10 values;
painting numbers by adding or subtracting; groups that may overlap; frozen
routes; a new Draw straight icon; a brush for Eraser and Paint; tags and
hiding for groups and attributes; and moving a smaller group to another
larger group or another family, "including through dates".
**File format 1.11** (a format change: the owner approves the merge).
Map labels and group-only borders are built in another thread.

## 1. Background images and Ctrl+Z (subsets 1.5, 3.2, 3.3)
- Adding, removing, switching and moving an image are undo steps of the map
  (`MapEditorBackground.cs`: each step stores the images before and after).
  The Move image tool no longer keeps its own undo list.
- The window keeps each image's bytes per image object (not per name), so
  two images with the same file name never mix (`MainWindowBackground.cs`).

## 2. Paint, Eraser and Freeze (subsets 1.5, 3.2, 3.3)
- **Favourites only**: with more than 10 values (category values or groups,
  not numbers), the Paint list shows the favourites and the value being
  painted; "All" shows every value; a star button stars a category value
  (choice `favourite`, 1.11). The owner asked for favourites only: kept as asked.
  Hidden groups are left out of the count and the list.
- **Numbers**: Set, Add or Subtract X (`AddToNumberCommand`, a missing value counts as 0).
- **Brush**: Paint and Eraser have a Brush mode with a size slider
  (`BrushCircle.cs`: test points at most 6 pixels apart).
- **Freeze** (Edit menu and button): the selected provinces' routes become
  exactly their current borders (`FreezeRoutesCommand`).
- **Draw straight** has its own ruler icon.

## 3. Overlapping groups and tags (subsets 1.3, 2.1, 3.1, 3.3)
- A family may allow overlaps (`overlapping`): a group then lies in its main
  larger group and in other ones (`otherParents`). Its provinces count in
  each; the larger level's map mode draws them striped in all their colours
  (`MapPainterStripes.cs`, only the visible part). The legend counts them in
  each group. A 1.10 app sees only the main larger group. **Not done**: SVG
  and PNG export draw the main colour only (no stripes).
- Attributes and groups have `tags` and `hidden`. View > Show hidden; View >
  Hide or show by tag...; a Tag filter above the map modes (a family also
  shows when one of its groups has the tag). The group list window edits
  tags, hidden and "Also in" (other larger groups).

## 4. Moving groups through dates (subsets 1.3, 1.4, 1.5, 2.1, 3.3)
The owner chose "Both" on a card:
- **Under another larger group from a date**: a group has dated moves
  (`parentChanges`, `ParentChange.cs`), written like province histories:
  "from this date on, in this larger group". `TimedAttributes.StateAt` works
  them out, so map modes, legend, selection and export follow at every date.
- **Into another family from a date** (`MoveGroupToFamilyCommand`,
  `GroupCopies.cs`): the group and its smaller groups (main line, as the
  family is at that date) are copied into the other family on the chosen
  level; from the date on, their provinces leave the old family and get the
  copy. A value they had in the new family is replaced (the status line
  says how many), and comes back if a province later leaves the moved
  groups. "From the start" removes the old groups (a tick confirms it).
- **Where**: side panel, "Move..." beside Rename / Remove group
  (`MoveGroupDialog.cs`), which also lists the dated moves with a button to
  take each away. Each action is one undo step.
- **Editing at a date** (`AttributeDefinition.KeepDatedParents`): the
  attribute window and the side panel work on the family as it is at the
  date shown; the stored moves are kept, and a larger group changed there
  changes what holds at that date (the move in effect, or the first larger
  group). A group without dated moves keeps the old rule (its larger group
  changes at every date). When a level is added, removed or changed, a
  dated move that no longer fits is dropped.
- **Known limits**: dated moves of copied groups are not copied; a group
  that joins the moved group after the date stays in the old family.

## 5. File format 1.11 (`docs/file-format.md`, `FormatVersion.cs`)
New optional fields: choice `favourite`, attribute and group `tags`,
`hidden`, family `overlapping`, group `otherParents` and `parentChanges`.
A 1.10 app keeps them as unknown fields. Data a 1.10 app may leave broken
(links to removed groups, moves at deleted dates) is fitted on reading, not
refused. This work first took format 1.10 and version 0.19.0; the labels
work (map names and borders) merged first with them, so this branch moved
to 0.20.0 and format 1.11 after merging it. The stored test file
`format-1.10.map.json` is the labels one; `format-1.11.map.json` holds both.

## 6. Reviews
Two independent reviews. The first (14 findings) led to: images keyed by
object, stripes clipped, Tag filter through groups, hidden groups out of
the Paint count, main larger group not offered twice, the first other
larger group promoted when the main one is removed, brush gap capped,
faster eraser marks, more tests. Left as is: three files of about 305 to
330 lines (`AttributeDraft.cs`, `MainWindowMapModes.cs`, `GroupListing.cs`).
The second (moves) led to: groups taken along by main line at the date
only, old values in the new family restored, impossible dated moves
dropped instead of emptied, empty undo steps refused, the larger group of
the date preselected, a tick before removing old groups, the window split
in two files. Open: speed with about 100 dates and thousands of groups is
not measured (a family move works date by date).

## 7. What to try in the app
1. Add an image, Ctrl+Z, Ctrl+Y; remove one, Ctrl+Z.
2. Paint a number with Add 10; paint with the Brush; erase with the Brush.
3. Make a family with "groups may overlap", put an area in two regions,
   look at the region map mode (stripes).
4. Tag a few groups, hide one, use the Tag filter and View > Show hidden.
5. Add two dates; select a province of an area, "Move..." under another
   region from the second date; switch dates and watch the region map.
6. "Move..." into another family from a date; check both families at
   both dates; Ctrl+Z.
