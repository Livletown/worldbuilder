# Report: version 0.24.0, new values, groups and attributes from the Paint row (6 December 2026)

The project owner's request: create groups and attributes quickly from the
Paint row, to save trips between the Paint tool, the side panel and the
attribute window. No file format change (still 1.14).

## What was built
- **"New value..." in the Paint row** (`MainWindowPaintNew.cs`), named
  after what it makes: "New value..." for a category, "New area..." (the
  level's name) for a group level, "New state..." for States. Not shown
  for plain provinces, numbers, text and yes/no.
- **The small window** (`NewValueDialog.cs`): name, colour (the next
  colour of the attribute window's palette), for a group the larger group
  it lies in ("Inside", with "Find..." for thousands of groups), and
  "Favourite". Its defaults and checks are in `NewValueDraft.cs`
  (testable without a window).
- After OK, the value is added as **one undo step** and **becomes the value
  painted**: the next click paints with it. Ctrl+Z takes it away, and Paint
  then stops painting with it.
- **"New attribute..."** in the same row opens the usual attribute window;
  the new attribute's map mode is shown at once, ready to paint.
- **Two model commands** (subset 1.5, `AddValueCommands.cs`):
  `AddChoiceCommand` and `AddGroupCommand` add one value without
  rebuilding the attribute, so they can never remove a value by mistake.
  New states use the existing `AddStateCommand`.

## Decisions taken without the owner (inferred, easy to change)
1. Buttons in the row rather than an entry inside the value list: a list
   entry that opens a window is less obvious and harder to read in code.
2. A new group goes by default into the same larger group as the group
   being painted with (one usually makes several areas of one region in a row).
3. "Favourite" is ticked at first only when the list shows favourites only
   (more than 10 values); otherwise the new value would vanish from the list.
4. The same name twice in one list is refused (pick the existing value
   instead); two groups with the same name in different larger groups are fine.
5. A new state starts under no state; links are made in the States window.
6. Values are not dated: a group made while a date is shown lies in its
   larger group at every date (it holds no provinces before, so nothing changes).

## Tests and review
14 new tests (the two commands and their refusals, the draft's defaults
and checks, the row's buttons, painting with the new value, undo, the
window). The full suite passed (1,215 tests) before the review fixes. A
separate review found no serious bug; fixed: after Ctrl+Z the painter kept
the removed value; hidden larger groups now follow View > Show hidden; an
existing name in an overlapping family or a hidden value is found and named;
comments added. Not fixed (written down): the window keeps the family as
it was when opened, so stars set in "Find..." meanwhile show next time.

## What is not done
- No "New value" for yes/no (it has its two values), numbers or text (typed).
- Tags, "hidden" and state links are not set in this window:
  use the side panel or the attribute window for those.

## What to try in the app
Paint tool (B), map mode on a group level (for example "Area"), paint with
an area, click "New area...", type a name, OK: the next click paints the
new area, inside the same region. Ctrl+Z removes it. Then "New
attribute...": make a category, and paint it at once.
