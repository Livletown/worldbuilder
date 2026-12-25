# Report: version 0.59.0, the last four lists work like the others (25 December 2026)

The project owner's request, after version 0.58.0: move the lists of
functions, leagues, name lists and dates to the common list too. The map file
format stays 1.30. Second request, before merging: replace the long
explanations of buttons by an "i" to click on, in a lot of the app's windows.

## What was built
These four lists now have the same search, "Group by", folders and subfolders
(which can be hidden), sorting, selection of several objects, copy, paste and
remove as the characters, lineages, states, groups and attributes.

| List | Where | Filter | Automatic groups |
|---|---|---|---|
| Functions | Functions window | held at a date | held or vacant, one or several seats |
| Leagues | States window, details of a state | with members at a date | kind of relation, this state's part |
| Dates | new "Dates" window | between two numbers | period of the timeline, hundred numbers, with or without changes |
| Name lists | Name lists window | lists holding a kind of names | kind of names |

- **Dates**: "All dates..." beside the date arrows, or Map > All history
  dates..., opens the list beside the map. The drop-down list and the arrows
  stay. A click selects a date; a double-click, Enter or "Show on the map"
  shows the map at that date.
- **Leagues**: the list shows every league of the map, those of the state
  first. A click on a league shows below how to join it, leave it or remove
  it; this replaces the drop-down list "(choose a league)".
- **Name lists**: they are not part of the map, so the window has its own
  Ctrl+Z for what the list removes, pastes or puts in folders.

Where: `FunctionListCommands`, `LeagueListCommands`, `DateListCommands` (1.5);
the folders of `NameLibrary` (1.10, which may now use 1.13) saved by
`NameListsFile` (2.2, layout 1.2); the rest in 3.3 (see its README).

## Explanations behind an "i"
Long grey explanations beside buttons, check boxes, sliders and titles are now
behind a small round "i" (`InfoButton`, 3.3). A click shows the text in a
bubble; a click elsewhere or Escape closes the bubble only. It is used in about
40 files: the bar of the tool in use, the side panels, and the windows of
states, characters, lineages, functions, name lists, line styles, look of the
map, attributes, export, dates and generated families.
- **Rule for new windows**: a title or a button says what it is in a few
  words; how it works, examples and side effects go in the "i".
- **Still written in full**: problems, results, what is happening now (for
  example "Click the second point"), the one thing to do when a list is empty,
  and what would be lost.
- Tips shown when the mouse rests on a button stay: they take no room.

## Inferred, not asked (say if you want otherwise)
- A copied function has no holders. It stays "head of state" only when it is
  pasted into a state that has none.
- A copied league keeps its members. Pasted into another map, it keeps only
  the members that map has.
- A copied date takes the next free number and has no value changes.
- Removing a name list no longer shows the first list of the whole library but
  the first one shown.
- After a name list is renamed, what was done before cannot be undone. A
  pasted list edited since stays when its paste is undone. There is no redo.

- Deleting dates in the Dates window asks no question, even when they have
  value changes: as in every list, Ctrl+Z brings them back. The "Delete date"
  menu of the main window still asks.

## What is not done
- These four kinds have no tags: that would change the map file format.
- The choices of a category, and the attributes of characters and of states,
  still have simple lists.
- "Export" of the name lists writes the lists, not their folders.
- Folders of functions, leagues and dates follow the map file, but not
  "Export / Import characters and states".

## Versions
- Version 0.58.0 opens maps saved by 0.59.0, keeps the new folders and does
  not show them.
- An older app on the same computer reads the name lists but drops their
  folders when it saves them.

## Tests
Model: removing, pasting several functions, leagues, dates; name lists in
folders. Storage: folders of name lists saved, read, left out when broken.
Windows (`LastFourListsTests`): each of the four lists grouped, filtered,
copied, removed and undone with the real mouse and keys. The "i"
(`InfoButtonTests`): opened by a click, closed by Escape without closing its
window, hidden when there is nothing to explain.

## Review (separate session, without the writer's context)
15 findings. Fixed: after names were typed, Delete on a folder of name lists
removed the lists in it; an empty folder of functions lost the selection to a
function, which Delete then removed; words typed about a function were lost
when searching or changing the date; opening a state cleared the search of the
leagues or showed hidden ones; the keyboard was lost after pasting leagues;
counts and the word "default" of the name lists went out of date; negative
hundreds were in the wrong order; undoing a removal changed the default list;
pasting the largest number a computer knows; menus and buttons acting on
something changed since; pasting functions into a removed state. Written down
only: no question before deleting dates (above); renaming a name list and
clicking another one at once loses that click, as before.
Tests: `LastFourListsReviewTests`.

A second review read the "i" change: 14 findings. Fixed: after the "i" of the
timeline, Delete erased the selected provinces instead of the event; Escape
could close the window instead of the bubble; the explanations of SVG could not
be read while PNG was chosen; reading a second "i" took two clicks; the "i"
lacked a text for screen readers; what to do in an empty list, and what is not
kept, are written in full again; the tool settings no longer move when the tool
changes; opening an "i" no longer loses a half-typed name. Written down only:
in the main window a click that closes a bubble does nothing else, so that it
never draws on the map (there, a second "i" still takes two clicks); a few
files are slightly over 300 lines.

## What to try in the app
1. "All dates...": "Group by: Hundred numbers", select a title, Ctrl+C, Ctrl+V, Delete.
2. States window, details of a state: pick a league, "Join".
3. Functions window: "Group by: Held or vacant", then step through the dates.
4. Map > Name lists...: Ctrl+click two lists, "Actions", "New folder...", then Ctrl+Z.
5. Click an "i", for example beside the name of the tool in use, then Escape.
