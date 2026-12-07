# Report: version 0.31.0, relations between states and leagues (7 December 2026)

Tenth part of the project owner's characters-and-states spec (section 2.5
"Relations between states"): states get relations with each other, of
kinds the user creates (alliance, war, personal union...), with a start
and an end; leagues join many states, who join and leave at dates; a new
map mode colours a chosen state's partners by the kind of each relation.
File format 1.19.

## What was built
- **Model, subset 1.9** (`src/1-Model/1.9-Characters`):
  - `RelationKind`: a kind the user creates, with a name and a colour;
  - `DatedSpan`: a stretch of time between two numbers on the history
    dates' scale; the start is included, the end excluded (an alliance
    from 1200 to 1250 holds in 1249, not in 1250), as for holdings;
  - `StateRelation`: a relation between two states, both ways, of one
    kind, with a span;
  - `League` and `LeagueMember`: a named league of one kind, with one
    entry per stay of a state (a state that leaves and joins again has two);
  - `CharacterBookRelations.cs` and `CharacterBookRelationChanges.cs`: the book holds the kinds, relations and
    leagues; `TiesAt` gives a state's partners at a number (relations
    first, then every other member of each league it is in then);
  - `RelationRules`: unique IDs, a kind that exists, two different
    states, an end after the start, no state twice in one league at once;
  - `RelationMapModes.cs`: the "relations" map mode.
- **Commands** (subset 1.5, `RelationCommands.cs`, `LeagueCommands.cs`):
  add, change, remove a kind (its relations and leagues go with it), a
  relation, a league; joining and leaving are changes of the league,
  named "Join league", "Leave league", "Remove from league" for Undo.
  Removing a state removes its relations and its stays in leagues in the
  same undo step (`MapEditorFunctions.cs`).
- **File format 1.19** (subset 2.1, `RelationsJson.cs`): optional
  top-level `relationKinds`, `relations` and `leagues`, described in
  `docs/file-format.md` section 2.18. Unknown fields are kept everywhere;
  a relation or stay of a state that no longer exists is kept and
  ignored. Old-version file `format-1.19.map.json` added.
- **Map mode** (3.1 `FunctionColouring.cs`, 3.3 `MapModeList.cs`,
  `MainWindowRelations.cs`): one "States: relations" under every States
  attribute that has states, once the map has a relation or a league,
  listed after all other modes so older maps keep their number keys.
  The chosen state is drawn in light gold, each partner in its kind's
  colour (two ties with one partner: stripes), everything else grey.
  Legend lines read "Westmarch: Alliance" and "Estval: Northern League
  (Alliance)"; names on the map are the partners' names; the status line
  says the tie of the hovered province; exports follow (the file name
  and legend title say "relations of Runios").
- **Interface** (subset 3.3): the States window has a new "Relations
  with other states" part (`StatesWindowRelations.cs`): the state's
  relations, one line each with "Remove" (those in force at the date
  shown marked); an "Add relation" row (kind, other state, from, to); the
  kinds of relation (pick one or "(new kind)", name, colour, "Add kind" /
  "Save kind", "Remove kind"); "Show its relations on the map". Its
  leagues (`StatesWindowLeagues.cs`): each league with its members' count
  and "Remove league", the state's stays with "Leave" (for a stay still
  going) and "Remove"; a "Join" row; a "New league" row (name, kind,
  joined from, "Create league").
- **Tests**: `RelationTests`, `RelationModeTests` (model),
  `RelationFileTests` and the 1.19 old file (storage),
  `RelationsWindowTests` (window, map mode pixels, a click choosing a
  state, region names, export). Whole suite green locally (1,394 tests).

## Decisions (inferred, easy to change; the spec left them open)
- **Relations go both ways.** A one-way tie (tributary, vassal) is
  already a link between states (format 1.12).
- **A league has a kind** (an alliance, a coalition...), so the relations
  map mode can colour its members; it has no colour of its own.
- **Which state is chosen on the map**: while the relations mode is
  shown, selecting a province (Select tool) chooses the nearest state
  above it that has a relation at the date shown, else its top state.
  The States window's button chooses the window's state.
- **Which state of a province counts**: from its own state upward, the
  first that is the chosen state or a partner of it. So the duchies of an
  ally are drawn as allies, and a vassal of the chosen state is drawn as
  the chosen state unless it has a tie of its own with it.
- **One map mode, not one per state**, so the list and the keys 1 to 0
  stay short on maps with thousands of states.
- Numbers on the history dates' scale, as for holdings: a treaty never
  adds a date to the date list.

## Review (separate session, without the writer's context)
Ten findings. Applied: a chosen state that no longer exists (undone, or
chosen under another States attribute) now counts as nobody chosen, so
the mode says "click a state" instead of showing a grey map; "Show its
relations on the map" appears only once the map has a relation or a
league (the mode does not exist before); a span that ends at its start
(it covers nothing) is refused, for relations and stays; a state without
a name is called "(no name)" in the status line; the "Join" list offers
only leagues the state is not still in; the relations mode is listed only
under a States attribute whose states have a relation or a league; a
nested conditional was written out; the book's relations part was split
(questions / changes) and the file rules moved into `RelationsJson.cs`
so files stay near 300 lines; more tests (an empty span, a missing chosen
state, joining again after leaving).
Written down, not changed: `CharacterBook.cs` (346 lines) and
`StatesWindow.cs` (314) are a little over the ~300 lines guideline, as
they grow with every part; splitting the constructors out is left for a
tidy-up.

## Not done
- A league cannot be renamed or change kind in the window yet (the
  command can do it); remove and create it again meanwhile.
- A relation's numbers cannot be edited in place: remove it and add it
  again (one undo step each).
- No map mode showing all leagues at once (each league in its own colour).
- The side panel does not list a clicked state's relations (they are in
  the States window).

## What to try in the app
1. Open a map with two or more states (Attributes > the States attribute
   > States...), pick a state.
2. Under "Kinds of relation", type "Alliance", choose a colour, "Add
   kind"; do the same for "War" in red.
3. In the "Add relation" row choose Alliance, another state, from 1200,
   "Add relation".
4. Type a league's name, choose Alliance, "Create league"; pick another
   state and "Join" the league from 1210; back on the first state, type
   1250 in "leaves at" and press "Leave".
5. Press "Show its relations on the map": the chosen state is gold, its
   ally blue. Move the date before and after 1200 and 1250. With the
   Select tool, click another state's province: its relations are shown.
