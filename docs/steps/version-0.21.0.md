# Report: version 0.21.0, states inside states (6 December 2026)

First part of the project owner's characters-and-states spec: states and
the states inside them, linked from dates, with one map mode per depth.
No state attributes, characters, absorption or relations yet. File
format 1.12.

## What was built
- **A new attribute kind, States** (subset 1.3, `StateFamily.cs`,
  `AttributeDefinitionStates.cs`, `AttributeDefinitionStateRules.cs`,
  `AttributeDefinitionStateLinks.cs`, `StateLevels.cs`). An attribute of
  this kind holds:
  - **kinds of link** the user creates (Substate, Vassal, Tributary...);
    each says whether a state linked that way is drawn in its upper
    state's colour (`drawnInUpperColour`);
  - **states** (`PoliticalState`): name, colour, favourite, tags, hidden,
    and at the start an optional upper state and kind of link;
  - **dated link changes**: "from this date on, under X as K" (or under
    none). A state can be a vassal of France, a substate from 1066 and
    independent from 1204.
  A province's value is its own, smallest state, so painting, history,
  saving, the legend and the "value over dates" window all work as for
  other attributes.
- **Depth, not named levels**: a state can lie under another at any
  depth. The map modes are "top states", "1 level down", "2 levels
  down"... up to the deepest depth reached at any date
  (`TimedAttributes.DeepestStateLevelEver`).
- **Commands** (subset 1.5): `AddStateCommand`, `ChangeStateCommand`,
  `RemoveStateCommand` (provinces of a removed state go to the nearest
  upper state left), `SetStateLinkCommand` and `CancelStateLinkCommand`.
  A link that would make a circle (A under B under A) at any date is
  refused, with the date named.
- **File format 1.12** (subset 2.1, `AttributesJsonStates.cs`): fields
  `linkKinds`, `states`, `upper`, `link`, `drawnInUpperColour`,
  `linkChanges`; described in `docs/file-format.md` section 2.5.2. An app
  of format 1.11 keeps a States attribute unchanged without showing it.
  Old-version file `format-1.12.map.json` added.
- **Interface** (subset 3.3): the attribute window creates a States
  attribute and its kinds of link; the side panel shows the selected
  provinces' state (short list, favourites first), "States..." and a
  new-state box, and the place in words ("Burgundy, a vassal of France");
  the States window (`StatesWindow.cs`, `StatesWindowLinks.cs`) lists every
  state with search, and changes name, colour, star, tags, the link from a
  date (with the link history and Cancel buttons), and removes states.

## Decisions taken without the owner (inferred, easy to change)
1. States live in subset 1.3 like group families, not in a new subset: a
   new subset would need 1.3's colours while 1.3 would need it back.
2. The vassal colour rule applies at every depth: on "top states", a
   vassal of France and the states inside the vassal keep the vassal's
   colour, since France is not drawn over its vassals.
3. On a map mode deeper than a province's own state, the province shows
   its own state (a top state with no substate still has a colour on
   "2 levels down").
4. No kinds of link are made in advance: the user creates them.

## Tests and review
34 new tests (model, history, file, interface): links at dates, circles at
the start and at a date, deleting a date, removing a state, map modes per
depth, vassal colours, the side panel and the States window. The full
suite passed (1,131 tests) before the review fixes. A separate review
found two bugs, both fixed:
- deleting a date could leave a circle at a later date (a file that would
  then not open): such a circle is now cut, the state closing it becoming
  independent from that date (`TimedAttributes.WithStateCirclesCut`); a
  file edited by hand with such a circle is opened the same way;
- removing a state dropped dated links naming it, which could also close
  a circle: they now become "under none" at their date.
Speed points applied: the deepest depth looks only at dates where links
change and is remembered between edits; the States window counts each
state's provinces (its own and those of states below it) in one pass.
Hidden states are left out of the Paint list unless "show hidden" is on.
Long functions were split.

## Known limits
- When a state is removed, provinces whose value changes at a date are
  moved to the upper state of the START, not of that date.
- SVG export writes only a province's own state in its `data-*` field,
  not the state shown on the exported level.
- Setting a link at the start leaves later dated changes that may repeat
  it (harmless, shown in the history).
- A kind named "union" reads "an union" in the side panel's words.
- `MainWindowMapModes.cs` and a few files that were already over 300 lines
  grew a little.
- Not built yet (later parts of the spec): state attributes, characters,
  lineages, functions, absorption and release, relations and leagues,
  flags.

## What to try in the app
1. Attributes > New..., kind "States"; add kinds of link "Substate"
   (drawn in the upper colour) and "Vassal" (not).
2. Select provinces, type a new state name in the side panel; repeat.
3. Open "States...", pick a state, put it under another as Substate from
   the start, then as Vassal from a later date; switch between the map
   modes "top states" and "1 level down" and move the date slider.
