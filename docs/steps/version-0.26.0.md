# Report: version 0.26.0, character attributes (6 December 2026)

Fifth part of the project owner's characters-and-states spec (section 1.1
"plus attributes the user creates, dated", and section 3.1 "one map mode
per character attribute, applied to the ruler"): people get attributes
the user creates, such as Religion or Culture, with values that change
over time ("a ruler can convert in 1080"), and each one gives a
"Rulers' <attribute>" map mode. File format 1.16.

## What was built
- **Model, subset 1.9 Characters** (`src/1-Model/1.9-Characters`):
  - `CharacterValue`: one dated value, "from 1080 on, Religion is
    Catholic" (a start number, or none for "from the start");
  - `Character.Values`, `ValueAt` (the latest value that has begun at a
    number) and `ValuesOf`;
  - `CharacterBookAttributes.cs`: the book holds the character attributes
    (the same `AttributeDefinition` as provinces: category, number, text,
    yes/no, with tags and "hidden"); removing a choice takes it from the
    people who had it, removing an attribute takes all its values, in the
    same new book; every other change of the book keeps the attributes
    (`Copy`);
  - `CharacterAttributeRules`: only the four kinds, every value fits its
    attribute, one value per attribute and start;
  - `FunctionMapModesValues.cs`: the "Rulers' <attribute>" map modes.
- **Commands** (subset 1.5, `CharacterAttributeCommands.cs`): add,
  change, remove a character attribute; set or clear one person's value
  from a number on; hide by tag. Each is one undo step.
  `MapEditorTags.cs`: "Hide or show by tag" changes the attributes and
  the character attributes in ONE undo step.
- **File format 1.16** (subset 2.1, `CharacterAttributesJson.cs`,
  `AttributesJsonLists.cs`): optional top-level `characterAttributes`
  (the same layout as `attributes`) and each character's `values`,
  described in `docs/file-format.md` section 2.16. Unknown fields kept;
  an attribute of a newer kind is kept with its values. Old-version file
  `format-1.16.map.json` added.
- **Map modes** (3.1 `FunctionColouring.cs`, 3.3 `MapModeList.cs`): for
  each States attribute with a head of state, one "States: rulers'
  Religion" per character attribute, AFTER the "Holders of ..." modes so
  older maps keep their number keys. Each state is drawn in its ruler's
  value at the date shown, with the attribute's own colours; co-rulers
  with the same value share one colour, different values give stripes;
  a ruler without a value is left out (grey when nobody has one). Legend,
  names on the map ("Catholic"), status line ("Robert (Catholic)") and
  SVG/PNG exports follow. Hidden character attributes give no mode unless
  View > Show hidden is ticked; the Tag filter keeps a rulers' mode when
  its States attribute OR its character attribute has the tag.
- **Interface** (subset 3.3):
  - Characters window, new "Attributes" part
    (`CharactersWindowAttributes.cs`): the person's values, one line each
    with "Remove", the one in force at the date shown marked; a "Set a
    value" row (attribute, "from" number or empty for the start, value,
    Set); "New attribute...", "Change 'Faith'...", "Remove 'Faith'";
  - the attribute window (`AttributeDialog.cs`) is reused, offering only
    the four kinds that fit people;
  - the Tag list and "Hide or show by tag" include character attributes'
    tags.
- **Tests**: `CharacterAttributeTests`, `RulerValueModeTests` (model),
  `CharacterAttributeFileTests` and the 1.16 old file (storage),
  `CharacterAttributesTests` (window, map mode pixels, tag filter,
  region names, export).

## Decisions (inferred, easy to change; the spec left them open)
- Character attributes live in the book of characters (one command
  changes a definition and the values together; undo comes for free),
  not in the provinces' attribute book.
- A value is replaced by a later one, never "ended": to take a value
  away, its line is removed.
- Value starts are plain numbers without text ("c. 1080"), like holdings.
- Group families and states cannot be character attributes.
- The rulers' modes show the TOP states' rulers (as "Rulers"); lower
  rulers' values are not shown yet.
- The characters window is where values are set (no side panel list).

## Review (separate session, without the writer's context)
Applied:
- "Hide or show by tag" was two undo steps (one per book): now one step
  (`MapEditor.HideOrShowTag`);
- the Tag list now refreshes when characters change;
- the rulers' modes moved after "Holders of ..." so existing number keys
  do not shift;
- legend items of two choices with the same name no longer merge (keyed
  by choice ID);
- `CharacterBook.cs` back under 300 lines (marriage changes moved to
  `CharacterBookFamily.cs`);
- the Change and Remove buttons name the attribute they act on;
- small readability fixes, and a header line on why no value is marked
  when no date is shown.

Accepted as is: the tag filter rule "States attribute OR character
attribute has the tag" (now written in `MapModeList.cs`).

## Known limits
- Values cannot be set for many people at once (one person at a time).
- The side panel does not show the rulers' values; the status line and
  the map do.
- The States window and Characters window do not follow changes made
  elsewhere while open, as before.

## What to try in the app
1. Map > Characters..., pick a person. Under "Attributes", "New
   attribute...": name "Religion", kind Category, choices Pagan and
   Catholic with colours. OK.
2. In the "Set a value" row: Religion, leave "from" empty, Pagan, Set.
   Then from 1080, Catholic, Set. The lines show both; the one in force at
   the date shown is marked.
3. Make this person hold a state's head-of-state function (States
   window) if not done yet.
4. Map mode list: "States: rulers' Religion". Change the date shown
   before and after 1080: the state changes colour.
5. Tag the attribute "religion" (Change 'Religion'...): the Tag list
   offers "religion" and keeps the rulers' Religion mode.
