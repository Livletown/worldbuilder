# Report: version 0.29.0, state attributes (7 December 2026)

Eighth part of the project owner's characters-and-states spec (section 2.4
"State attributes (laws, political system, everything)"): states get
attributes the user creates, such as Political system, Serfdom or Levy
size, with values that change over time ("Republic from 1300"), and each
one is a map mode. A state's value is NOT given to its provinces.
File format 1.18.

## What was built
- **Model, subset 1.9** (`src/1-Model/1.9-Characters`):
  - `StateValue`: one dated value of one state ("from 1300 on, Runios's
    Political system is Republic"; a start number, or none for "from the
    start"), naming its state by ID like a function does;
  - `CharacterBookStates.cs`: the book holds the state attributes (the
    same `AttributeDefinition` as provinces: category, number, text,
    yes/no, with tags and "hidden") and the values; `StateValueAt` gives
    the value in force at a number; removing a choice or an attribute
    takes its values in the same new book; every other change keeps them;
  - `StateAttributeRules`: only the four kinds, every value fits its
    attribute, one value per state, attribute and start (0 and -0 count
    as the same start);
  - `StateValueMapModes.cs`: one map mode per state attribute.
- **Commands** (subset 1.5, `StateAttributeCommands.cs`): add, change,
  remove a state attribute; set or clear one state's value from a number
  on. Each is one undo step. Removing a state removes its values in the
  same undo step (`MapEditorFunctions.cs`). "Hide or show by tag" reaches
  state attributes too, still one undo step.
- **File format 1.18** (subset 2.1, `StateAttributesJson.cs`): optional
  top-level `stateAttributes` (the layout of `attributes`) and
  `stateValues` (`state`, `attribute`, `from`, `value`), described in
  `docs/file-format.md` section 2.17. Unknown fields kept; an attribute of
  a newer kind is kept with its values; a value of a state that no longer
  exists is kept and ignored. Old-version file `format-1.18.map.json` added.
- **Map modes** (3.1 `FunctionColouring.cs`, 3.3 `MapModeList.cs`): under
  every States attribute that has states, one "States: Political system"
  per state attribute, AFTER all other modes, so older maps keep their
  number keys. Legend, names on the map ("Republic"), status line
  ("Republic (Runios)": the value and the state it comes from) and
  SVG/PNG exports follow. Hidden state attributes give no mode unless
  View > Show hidden is ticked; the Tag filter keeps the mode when its
  States attribute OR its state attribute has the tag.
- **Interface** (subset 3.3): the States window has a new "Attributes"
  part (`StatesWindowAttributes.cs`), laid out like the Characters
  window's: the state's values, one line each with "Remove", the one in
  force at the date shown marked; a "Set a value" row (attribute, "from"
  number or empty for the start, value, "Set value"); "New state
  attribute...", "Change 'X'...", "Remove 'X'". The attribute window
  (`AttributeDialog.cs`, new `forStates`) offers the four kinds.
- **Tests**: `StateAttributeTests`, `StateValueModeTests` (model),
  `StateAttributeFileTests` and the 1.18 old file (storage),
  `StateAttributesTests` (window, map mode pixels, tag filter, region
  names, export). Whole suite green locally.

## Decisions (inferred, easy to change; the spec left them open)
- **Which state colours a province on a state attribute's map mode:** its
  own state if it has a value, else the nearest state above with one
  (a law set on a kingdom also colours its duchies, unless a duchy has its
  own value). Other possible readings, for the owner to pick if he wants:
  (a) only the province's own state, grey otherwise; (b) only the top
  state, like the rulers' modes; (c) one mode per depth ("top states",
  "one level down"...). This is an open question for the owner.
- Value starts are plain numbers on the history dates' scale (like
  births, holdings and character values), so a law never adds a date to
  the date list.
- State attributes are shared by every States attribute of the map.
- State attributes live in the book of characters, next to the functions
  of states (one command changes a definition and its values together;
  undo and the map modes' plumbing come for free).
- A value is replaced by a later one, never "ended": to take it away, its
  line is removed.

## Review (separate session, without the writer's context)
Applied: the window refuses to set a value on a state that no longer
exists (undone meanwhile); file problems about the attributes themselves
are now named after `stateAttributes`, not `stateValues`; 0 and -0 are one
start in the rules too; "every state attribute is hidden" is said instead
of "no state attribute yet"; state attributes' choices can name lists of
names (as province and character attributes can); the "Set a value" row
was split into shorter methods; more tests (infinite start, hiding when
only state attributes have the tag, 0 and -0).
Written down, not changed:
- the map mode rule above is inferred (open question for the owner);
- `SetStateValueCommand` itself cannot check that the state exists (it
  sees only the book of characters); the window checks it. A stray value
  would be kept and ignored, as for values kept from a file;
- the class `HideCharacterAttributesByTagCommand` now also hides state
  attributes; its name was kept so the code of 0.26.0 stays the same
  (`MapEditor.HideOrShowTag` is what the window uses).

## Not done
- The side panel does not list a clicked state's attribute values yet
  (they are in the States window).
- Same known limit as character attributes: a value start has no text
  ("c. 1300").

## What to try in the app
1. Open a map with states (Attributes > the States attribute > States...).
2. Pick a state, then "New state attribute..." in its Attributes part:
   for example a category "Political system" with Monarchy and Republic.
3. In "Set a value", choose Monarchy with "from" empty, Set value; then
   Republic from 1300 (a number on your dates' scale).
4. In the Map mode list, choose "States: Political system"; move the date
   before and after 1300 and watch the colours change. A substate without
   its own value shows its overlord's.
5. Remove the state (Remove state) and press Ctrl+Z: its values come back.
