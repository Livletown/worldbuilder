# Report: version 0.25.0, functions of states and their rulers (6 December 2026)

Fourth part of the project owner's characters-and-states spec (section 3,
"functions, the link between the two engines"): each state has its own
functions ("King of Runios", "Hand of the King"), one of them marked head
of state; characters hold functions between two numbers; three new map
modes show rulers and holders. File format 1.15.

## What was built
- **Model, subset 1.9 Characters** (`src/1-Model/1.9-Characters`):
  - `StateFunction`: belongs to ONE state (by its ID), has a name, a number
    of seats (1 or more) and may be the state's head of state;
  - `Holding`: a character holds a function from a start number (included)
    to an end number (excluded), each optional; a dead (or unborn) holder
    holds nothing, so a king's reign ends at his death without typing it;
  - `CharacterBook` holds the functions and holdings too
    (`CharacterBookFunctions.cs`: a state's functions, its head, who holds
    a function at a number, add, change, remove); removing a character
    removes their holdings;
  - `FunctionRules`: unique IDs, one head per state, no holding ending
    before it starts;
  - `SeatCheck`: the most holders a function has at one time (a sweep over
    the holdings' start and end points, cut to the holders' lives);
  - `FunctionRanks`: the "higher-ranked parent" of the lineage rule now
    uses functions: the ruler of a top state above the ruler of a state
    under it, above any other function, above nobody; ties go to the father;
  - `FunctionMapModes` and `CharacterColours`: which holders and colours
    the new map modes show (below).
- **Commands** (subset 1.5, `FunctionCommands.cs`): add, change and remove
  functions and holdings, each one undo step. A change that gives a
  function more holders at once than seats is refused with the number at
  which it happens. Marking another function as head of state moves the
  mark. `MapEditorFunctions.cs`: removing a state (or a whole States
  attribute) removes its functions and holdings in the SAME undo step.
- **File format 1.15** (subset 2.1, `FunctionsJson.cs`): optional top-level
  `functions` and `holdings`, described in `docs/file-format.md` section
  2.15. Unknown fields kept. Old-version file `format-1.15.map.json` added.
- **Map modes** (3.1 `FunctionColouring.cs`, 3.3 `MapModeList.cs`,
  `MainWindowMapModes.cs`, 3.4 `ExportScene.cs`), after a States
  attribute's levels, only when its states have functions:
  - "States: rulers": each top state in its head of state's colour;
    co-rulers as stripes; a personal union (one person ruling two states)
    in one colour; a vassal drawn in its own colour shows its own ruler;
  - "States: rulers' lineages": the same, in the rulers' lineage colours;
  - "States: holders of <name>": for each province, the nearest state
    (its own first, then upwards) with a function of that name, in its
    holders' colours ("holders of Duke" shows every duke).
  Each has a legend (one line per holder or lineage, with counts), names on
  the map ("Robert and Hugh"), a status-line text and the same picture in
  SVG/PNG exports.
- **Interface** (subset 3.3):
  - States window (`StatesWindowFunctions.cs`): per state, its functions
    (name, seats, head of state, Save, Remove) and their holders (from, to,
    Save, Remove; the name opens the family tree), "Add holder...", "New
    function: type a name, Enter", and a red warning when a function has
    too many holders at once;
  - side panel (`AttributePanelFunctions.cs`): under the selected state,
    who holds its functions and those of the states above it at the date
    shown; a click on a name opens the family tree;
  - Characters window (`CharactersWindowFunctions.cs`): the functions a
    person holds or held, read only.
- **Tests**: `FunctionTests`, `FunctionMapModeTests` (model),
  `FunctionFileTests` and the 1.15 old file (storage), `FunctionsTests`
  (windows, map mode pixels, stripes, export).

## Decisions (inferred, easy to change; the spec left them open)
- Functions live with the characters (subset 1.9), not with the states:
  undo comes for free and the lineage rule can see ranks. A function
  names its state by ID only.
- The first function added to a state is its head of state.
- A holder who is dead or not yet born holds nothing (no need to type an
  end at each death). The seats rule uses the same cut.
- Seats are checked by the commands, not when a file opens: a death typed
  later may overfill a function; the States window then warns in red.
- Holdings and functions naming a person or state that no longer exists
  (possible when a 0.23 app edits a 0.24 file) are kept and ignored, never
  refused or deleted.
- With the starting values shown (no date), only holdings without a start
  number count (the same rule as "who is alive").
- "Holders of" modes are offered for every non-head function name, and for
  head names shared by several states ("Duke"); a head name used by one
  state is already on "Rulers".
- Ranks: head of a top state 1000, one less per level down, any other
  function 1, nothing 0; the best function held at the child's birth (or
  ever, when the birth number is unknown).
- Rulers follow the TOP states (with the vassal colour rule). Rulers of a
  lower level can be shown with "Holders of <name>" when the lower rulers
  share a name ("Duke").
- A character's colour comes from their ID (24 soft colours); there is no
  colour field yet.

## Review (separate session, without the writer's context)
Applied: a function already overfilled (after a death was typed) still
refuses changes that put MORE people in it at once (it accepted them);
one person holding a function twice at once takes one seat, as on the
map; adding a second head is refused while changing a function into the
head moves the mark (now said in the file header); holding problems in a
file are named "holdings: ..." instead of "functions: ..."; the States
window refreshes after the family tree closes; two files split to stay
short (`FunctionMapModesLegend.cs`, `MainWindowFunctionModes.cs`); a
colour comment corrected. Accepted as is: removing a state with functions
refreshes the map mode list twice (once per notice).

## Known limits
- Two neighbouring rulers have one chance in 24 of the same colour.
- Holding numbers have no text ("c. 1000") yet; the file can add one later.
- The States window does not follow changes made elsewhere while it is
  open (it refreshes after its own buttons), as before.
- Each undo step keeps a whole book of characters (references only), as before.

## What to try in the app
1. Open a map with states (side panel: a States attribute) and a few
   characters (Map > Characters...).
2. Side panel, "States...", pick a state: under "Functions and their
   holders", type "King of Runios", Enter: it becomes head of state. Type
   "Chancellor", Enter.
3. "Add holder..." under the king: choose a person. Type 1000 in "from",
   Save. Add a second king from 1020: refused (one seat). Give him 1050
   instead, or the first king a death in 1050 (Characters window).
4. Map mode list: "States: rulers" (and "rulers' lineages", "holders of
   Chancellor"). Change the date shown: the colours follow the reigns.
5. Click a province: the side panel says "King of Runios: Robert"; click
   the name to open his family tree.
