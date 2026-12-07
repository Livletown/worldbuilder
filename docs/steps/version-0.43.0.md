# Report: version 0.43.0, the parliament view (7 December 2026)

The project owner's request: "a customisable parliament view accessible
from the state panel, linked to functions having several seats, and with
its own legend and 'map' mode (so it would be parliament mode) showing
characters attributes". The owner was away and asked for full autonomy,
so every choice below was made without asking him (each is labelled).
File format 1.23 (one optional object inside a function).

## What was built
- **Model**:
  - `ParliamentLook` (subset 1.9): how a function's parliament view looks:
    layout (`hemicycle`, `horseshoe`, `circle`, `rows`), rows (0 = the
    app's choice, up to 50), seat shape (`round`, `square`) and the
    "parliament mode" (`colourBy`). Each function keeps its own
    (`StateFunction.Parliament`).
  - New subset **1.11 Parliaments** (README, architecture tree entry):
    - `ParliamentSeats`: where the seats go. Curved layouts put seats on
      arcs, the rows counted so seats fit side by side, seats per row in
      proportion to the row's length, then all seats ordered by angle so
      each party forms a wedge (the method of David Richfield's parliament
      diagram tool for Wikipedia, rewritten in plain steps). "Straight
      rows" is a grid filled column by column.
    - `ParliamentModes`: the parliament modes: "Members" (each person's
      own colour), "Lineages" (the house's colour), and one per character
      attribute (the value's colour, the same as on the map).
    - `ParliamentPicture`: who sits where and in which colour at a date:
      groups in the attribute's order (choices in their order, numbers from
      the smallest, yes before no, texts and people by name), members
      without a value last in grey, then the empty seats in light grey.
  - `StateSummary.Assemblies` (subset 1.9): the state's functions of
    several seats, with the seats held at the date shown.
- **File format 1.23** (subset 2.1, `ParliamentJson.cs`): the optional
  `parliament` object inside a function, each field written only when it
  differs from the default; nothing is written for a function nobody
  customised. A layout, seat shape or colouring from a newer app, and
  unknown fields inside the object, are kept unchanged. Described in
  `docs/file-format.md` 2.15; old-version file `format-1.23.map.json` added.
- **Screen** (subset 3.3):
  - `ParliamentWindow.cs`, `ParliamentWindowChoices.cs`,
    `ParliamentWindowOpen.cs`: the window, opened beside the map without
    blocking it (`ToolWindows.ShowBeside`), one at a time; it follows the
    date shown and every change. Top: the function (other functions of
    several seats of the same state), "8 of 10 seats filled, at 1100".
    Second line: Colour by, Layout, Rows, Seats; each change is saved in
    the function as one undo step ("Change parliament view").
    Right: the legend (mode name, one line per party/house/value with its
    seats, then the empty seats). Bottom: the person under the mouse.
  - `ParliamentCanvas.cs`: paints the seats on a white card (readable in
    dark mode); a click on a seat opens that person in the Characters window.
  - State panel: a new "ASSEMBLIES" part lists the functions of several
    seats ("Senate  30 of 40  [Parliament]").
  - Functions window: "Parliament view..." for a function of several seats.

## Choices (all inferred, the owner was away)
- The look is saved IN THE FUNCTION (not in the map's look), so it travels
  with the function when states are exported to a friend's map.
- With no colouring chosen, the view uses the first character attribute
  shown, else the lineages (a party is usually a character attribute).
  Changing only the layout keeps that "no choice" saved, so the view keeps
  following the attributes.
- Opened from the state panel and from the Functions window; not from the
  map modes list (the "parliament mode" is the "Colour by" list inside the
  window, with its own legend).
- A text attribute colours each different text with a colour of its own
  (on the map all texts share one colour), so parties typed as text are
  told apart.
- More holders than seats (an older file): everyone still gets a seat.

## Tests
- Model: every layout with 1 to 650 seats and 0, 1 or 4 rows: one place
  per seat, inside the box, no two seats overlapping; rows chosen and
  asked; left-to-right filling; unknown layout; grouping and order by
  category, number, lineage, person; empty seats; overfull functions.
- Storage: round trip, defaults not written, newer app's values kept,
  wrong rows and empty texts refused; old-version file 1.23.
- Screen: the state panel's button opens the window beside the map; the
  legend counts; a layout change is one undo step; colour by lineage; a
  holder removed elsewhere is followed; a click on a seat opens the
  Characters window; a saved colouring (even a newer app's) survives a
  layout change. Picture: `artifacts/visual-tests/parliament-window.png`.

## Review
An independent review found one bug (fixed: changing the layout replaced
the saved colouring by the one shown, losing "no choice" or a newer app's
mode) and nine small points, fixed: rows capped at the number of seats on
curved layouts; a wrong doc example; a method named like a type; a real
empty picture when the function is removed; square seats react at their
corners; the pointed person cleared after a refresh; lists not refilled
(and an open drop-down not closed) when nothing in them changed; an
unknown list name in the test helper refused. Written down, not changed:
`FunctionsWindow.cs` and `StatePanel.cs` are about 305 lines, slightly
over the ~300 guide.

## Not done
- No export of the parliament picture (SVG/PNG) yet.
- No "facing benches" (Westminster) layout: it needs a government and an
  opposition, which the map does not know.
- The parliament is not a map mode of the map itself.

## What to try in the app
1. Give a state a function with several seats (States window >
   Functions..., seats 12) and add holders.
2. Create a character attribute "Party" with a few choices and set the
   holders' values (Characters window).
3. Select a province of the state: the state panel lists the function
   under ASSEMBLIES; click "Parliament".
4. Try Colour by, Layout, Rows and Seats; Ctrl+Z undoes each change.
   Change the date shown: the seats follow.
