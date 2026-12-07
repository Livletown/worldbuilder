# Report: version 0.37.0, the state panel (7 December 2026)

The project owner's request: "a beautiful state panel at the top right of
the screen, with the flag of the state, its ruler and some information
about them, and some flagged attributes; we should be able to enter the
lineage and character editors through this panel; an option to toggle it
off". File format 1.22 (two optional fields inside `look`).

## What was built
- **Model**:
  - `StateSummary` (subset 1.9): what the panel says about a state at a
    number: its head-of-state function and its holders (at most three,
    the others counted), how many states lie directly under it, the
    leagues it belongs to then, and the state attributes the user chose.
    `StateSummary.StateFor` decides which state a province shows: on a
    States map mode of a level (or a state attribute's mode of a level),
    the state the map draws for it there; on any other mode its own state.
  - `RulerSummaries` (subset 1.9): one ruler: name, colour, life in words,
    when the holding started, lineage and its colour, spouses at that
    number (married, not divorced, alive), and the character attributes
    the user chose.
  - `MapLook` (subset 1.8): `ShowStatePanel` (on by default) and
    `StatePanelAttributes` (the IDs of the chosen state and character
    attributes), with `WithStatePanelAttribute` and `ShowsInStatePanel`.
- **File format 1.22** (subset 2.1, `LookJson.cs`): `look.statePanel` and
  `look.statePanelAttributes`, described in `docs/file-format.md` 2.12. An
  older app keeps both as unknown fields of the look. Old-version file
  `format-1.22.map.json` added.
- **Screen** (subset 3.3):
  - `StatePanel.cs` + `StatePanelRuler.cs`: the card in the map's
    top-right corner: a band in the state's colour, the flag, the name in
    a serif font, where it lies ("Vassal of France"; a click on a name
    above shows that state until the selection changes), the states under
    it and its leagues, the ruler part (a round badge with the initials in
    the person's colour, life, "since", lineage with its colour, spouses,
    chosen attributes, buttons Character / Family tree / Lineage), the
    chosen state attributes with their colours, and "States window".
  - `StatePanelChoicesWindow.cs`: the "⚙" window with one tick box per
    state attribute and per character attribute; each tick changes the
    map's look at once (an unsaved change, not an undo step, like the
    other look settings).
  - `MainWindowStatePanel.cs`: which state is shown, remaking the card
    after each change (selection, date, map mode, attributes, characters,
    look), the buttons' windows, "×" and View > "Show the state panel".

## Choices
- The project owner's choice (decision card and message, 7 December
  2026): the attributes are ticked in the panel and SAVED IN THE MAP.
- Inferred (not asked): whether the panel is shown is saved in the map's
  look too, next to the ticks, so it travels with the map like names and
  borders do. A map without any States attribute shows no panel; without
  a selected province the card says how to fill it.
- Inferred: the panel shows the first selected province's state (or a
  selected city's), in the States attribute of the shown map mode, else
  the map's first States attribute. Rulers are the holders of the state's
  head-of-state function at the date shown.
- Inferred: "since" shows the label of the history date with that number
  when one exists, else the number.

## Tests
- `StateSummaryTests` (model): which state is shown on each mode, a
  ruler's words at several numbers, spouses and divorce, co-rulers beyond
  three, only chosen attributes in the book's order, leagues and states
  under it, the look's list.
- `LookFileTests`, `OldFileTests` (files): the two fields read, saved
  back, refused when of the wrong kind; the 1.22 old-version file.
- `StatePanelTests` (real window): hint, state, flag, ruler, ticks, a
  click on the state above, the top-states mode, Character button, hide
  and show again; the initials.

## Not done
- No picture or portrait for characters (none exist); the badge uses
  initials.
- The panel is not in exported pictures.
- No keyboard key for showing or hiding the panel (View menu only).

## What to try in the app
1. Open a map with states, characters and a head-of-state function (for
   example "King of Runios") held by someone.
2. Select a province with the Select tool: the card appears top right.
3. Click "⚙" and tick a state attribute and a character attribute.
4. Change the date and the map mode (top states, lower levels): the card
   follows.
5. Click "Character", "Family tree" or "Lineage"; then "×", and bring it
   back with View > Show the state panel.
