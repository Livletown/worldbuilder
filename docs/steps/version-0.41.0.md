# Report: version 0.41.0, the Functions window and the date generator (7 December 2026)

The project owner's request: the functions editor must stay usable "when
there will be 100 kings for one state", "maybe it would be better to be
able to select only some functions"; and "a date generator (a simple
thing: a random number between the last year of the previous holder, and
the death of the new holder, with possibility to automatically take the
death of the new holder and not a number before)". No file format change.

## What was built
- **Model**:
  - `HoldingDates` (subset 1.10 Generators): `Generate` makes up the end
    of one holding (a random whole year from the start + 1 to the
    holder's death, or the death itself with "until death");
    `GenerateAll` dates every holding of a function; `InOrder` sorts a
    function's holdings by start; `StartForNewHolder` says where a new
    holder starts.
  - `ChangeHoldingsCommand` (subset 1.5): changes several holdings of one
    function in ONE undo step, checking the seats once on the result.
- **Screen** (subset 3.3):
  - `FunctionsWindow.cs` (+ `FunctionsWindowHolders.cs`,
    `FunctionsWindowFilter.cs`, `FunctionsWindowDates.cs`): the state's
    functions on the left (one shown at a time, with its number of
    holders, "♛" for the head of state), a box to add one; on the right
    the function's name, seats, head of state, then the holders in a
    table: "Find a holder", "Years ... to ...", sortable "Holder", "From",
    "To" columns, one line per holder with "from", "to", "⚄" (generate),
    "Save" and "✕"; under it "Add holder...", "Generate all dates" and
    "until death". It does not block the other windows, follows every
    change of the characters (an undo in the main window, a death typed
    elsewhere), and answers Ctrl+Z / Ctrl+Y.
  - `StatesWindowFunctions.cs`: the States window now only sums up each
    function (name, holders, who holds it at the date shown; a click
    opens the Functions window on it), with "Functions..." and the "New
    function" box.

## Choices
- The project owner's choice (decision card, 7 December 2026): a
  separate Functions window, among four layouts.
- Inferred: "the previous holder" is the holding just before in start
  order, for one-seat functions only; its "last year" is its end, or its
  holder's death. An empty start takes it; a typed start is kept by "⚄".
- Inferred: a reign lasts at least one year when the dates allow it.
- Inferred: "Generate all dates" on a one-seat function builds a chain:
  each holder starts where the one before ended (typed starts are
  replaced: keeping them would leave gaps that grow at each new click).
  On a function with several seats each holder is dated on its own.
- Inferred: a new holder of a one-seat function starts at the last
  holder's last year, so that a list of kings can be typed in a row.
- Holders with no death year are not dated, and are named.

## Tests
- `GeneratorTests/HoldingDatesTests.cs` (11): ranges, same seed same
  year, until death, chains, several seats, problems, the command.
- `InterfaceTests/FunctionsWindowTests.cs`: 100 kings found, narrowed,
  sorted, dated in one undo step; the window follows an undo.
- `InterfaceTests/FunctionsTests.cs` updated for the summary.

## Review
An independent review found 12 points: 9 fixed (several-seat functions
not chained, new king after one with no end, Ctrl+Z in the window, one
Functions window per States window, refusal message kept, header, file
split, tooltip, sorting written out); the chain replacing typed starts is
kept on purpose (see Choices); the States window's summary refreshing
live and the main window being usable while the States window is open
come with the non-blocking windows change shipped in the same version;
a number typed but not saved in a line is lost when something else
changes (written in the window's header).

## Not done
- Natural number order in the name sort ("Ruler 9" comes after "Ruler 89").
- The search and years are forgotten when the window is closed.

## What to try in the app
States window > a state > "Functions...": add a few holders, tick "until
death" or not, press "Generate all dates", then Ctrl+Z; type part of a
name in "Find a holder"; click the column titles.

# Part 2: windows that do not block the map

The project owner's request: "windows often block me from navigating
between them until they are closed".

## What was built (subset 3.3)
- `ToolWindows.cs`: the shared rules of the long-lived windows. States,
  Characters, Lineages, Family tree (and house view), Name lists and
  "Hide or show by tag" are now shown beside the map without blocking it.
  Each belongs to the main window (a family tree opened from the
  Characters window stays when that window closes); there is one of each
  kind (one States window per States attribute), and asking again brings
  the open one to the front on the person, lineage or state asked for;
  each is read again after every change of the map made anywhere
  (command, undo, redo) and after another date is shown; all but Name
  lists close when another map is opened.
- `*WindowOpen.cs` files (Characters, Lineages, States, Family tree, Name
  lists): the "open beside the map" part of each window.
- States window: "Put the selected provinces in it (N)" works on what is
  selected on the map NOW and follows the selection (hidden when nothing
  is selected).
- Typing is safe: in the Characters and Lineages windows, boxes that
  differ from what was read are kept when the map changes elsewhere; only
  the fields the user changed are saved, over the person or lineage as
  they are now, so an undo made in the main window is never put back.
  Typing not saved yet is saved before the map is saved and before the
  app asks "Save changes?" (`IHoldsTypedText.cs`). The States window
  keeps its details as they are once the user typed in them.
- Name lists: saved quietly whenever another window is clicked, so the
  Generate buttons elsewhere use the lists as typed.
- Question windows (OK / Cancel, a date, a person, the attribute window,
  export, new value...) open through `ToolWindows.AskAsync`, which blocks
  the main window and every tool window until answered, so nothing can
  change the map under a pending answer.

## Choices (inferred, not asked)
- The question windows stay blocking: their answer is applied after they
  close, and would be wrong if the map changed meanwhile.
- One window of each kind rather than several copies.

## Tests
`ToolWindowsTests.cs` (6 tests): one window per kind and the undo
followed, the family tree switching between people and houses, the
States window following the selection and an undo, another map closing
the map windows but not Name lists, typing kept and an undo elsewhere
never put back, a question window blocking everything until answered.

## Review
An independent review found 12 points; fixed: undo elsewhere put back by
a later save, typing lost when a window opened from another one closed,
typing lost or left out of the file when the map is saved or another map
opened, Name lists saving marked done when closing the app was
cancelled, question windows no longer stopping changes elsewhere, old
refusal messages kept, a state hidden by the search, long files split,
comments. Written down: the States window has no Ctrl+Z of its own (use
the main window); the Name lists file is written each time the window is
left.

## What to try in the app
Open Map > Characters..., then click on the map and draw or paint: the
window stays open and usable. Press Ctrl+Z in the main window: the
Characters window follows. Open States..., select provinces on the map:
"Put the selected provinces in it" shows how many.
