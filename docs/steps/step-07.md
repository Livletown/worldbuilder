# Step 7 report: attributes the user creates (5 December 2026)

Step 7 has two parts: **A**, attributes (this report, PR 10), and **B**,
province groups (added to this report by its own PR). Both follow Alban's
rule of 5 December 2026: **nothing is built in**; the user creates every
attribute and every group family, and each one becomes a map mode at once.

## Decisions taken with Alban (5 December 2026)
| Question | Answer |
|---|---|
| Kinds of attribute | Category (choices with colours), number (colour scale), text, yes/no. No links to other entities yet. |
| What "group provinces" means | Nested groups (area inside region...), each level a map mode, and clicking a group selects its provinces. |
| Group overlaps | Families of groups are independent and overlap freely (geography, church, "regions where we drink alcohol"); inside one family a province is in one group per level. |
| Who defines the families | The user, entirely: no built-in family or level name. |
| Provinces | Always the smallest unit: in many groups, never split by a group. |

## Part A: what was built
1. **Attributes.** A side panel on the right lists the map's attributes.
   "New..." opens a window: a name, a kind, and its settings: the choices
   and their colours (category), the low and high ends of a colour scale
   (number), the two colours (yes/no). "Edit..." changes them (the kind is
   fixed once created); "Delete" removes one with its values.
   Where: `AttributeDefinition`, `CategoryChoice`, `NumberScale`,
   `MapColour` (1.3); `AttributePanel`, `AttributeDialog`, `AttributeDraft` (3.3).
2. **A map mode per attribute.** A "Map mode" list (line style row) holds
   "Provinces" and one entry per attribute. A new attribute is shown at
   once. Provinces without a value are grey; a number is a blend between
   its two colours; a text attribute shows "has a text" in one colour.
   Where: `AttributeColours` (1.3, the rules), `AttributeColouring` (3.1),
   `MainWindowMapModes.cs` (3.3).
3. **Values.** Select provinces (Select tool, Shift-click for more): the
   panel shows the name and one row per attribute. A value picked applies
   to all selected provinces as one undo step; rows that differ show
   "(mixed)". Numbers accept "12.5" or "12,5". The province's name can be
   typed there too (names were missing until now). The status line shows
   the hovered province's value in the current map mode.
   Where: `AttributePanelValues.cs`, `TypedValueBox.cs` (3.3);
   `SetAttributeValueCommand`, `RenameProvinceCommand` (1.5).
4. **Undo for everything**, with Ctrl+Z, also from inside a panel box.
   The attribute book is never changed in place; each change makes a new
   book that shares its memory with the old one (immutable dictionaries),
   so an undo step just keeps the book before and after.
   Where: `AttributeBook` (1.3), `MapEditorAttributes.cs`, `HistoryEntry` (1.5).
5. **Values follow cuts.** When a line cuts a province in two, the new
   piece gets the values of the province it came from (found by a point
   inside the new piece and the old province's outline).
   Where: `AttributeInheritance.cs` (1.5).
6. **File format 1.2**: an optional `attributes` list (written right after
   `formatVersion`) and optional `values` in each province
   (docs/file-format.md, sections 2.5 and 2.6). 1.0 and 1.1 files open
   unchanged; an attribute of an unknown kind (from a newer app) and its
   values are kept unchanged. The sample map has four attributes.
   Where: `AttributesJson`, `ProvinceValuesJson`, `MapValidatorAttributes`,
   `JsonFieldReaderRaw` (2.1).
7. **Version 0.2.0.** Tests: 489 in total (61 new).

## Why it was built this way
- Values sit inside each province in the file, so a province is read in
  one place; provinces store a choice's ID, not its name, so renaming
  "Breton" changes one line.
- Attribute commands are a second kind of command (`IAttributeCommand`),
  still run only through `MapEditor.Execute`: the "commands only" rule holds.
- Architecture change: subset 1.3 may now use 1.1, only for IDs and
  `ExtraFields` (fields from newer versions, kept). Checked by the tests.
- The file's design keeps the later features open: groups (part B), dated
  values (step 9) and links (after Alban's choice) can be added as new
  fields or kinds, which 1.2 apps keep.

## Independent review
A separate session reviewed part A and confirmed three bugs with tests,
all fixed, each with a new test:
- Ctrl+Z in a panel box only undid the box's text, not the map; leaving the
  box then applied the old text as a new change. Now Ctrl+Z / Ctrl+Y in a
  box with no new typing undo or redo the map.
- Text typed but not applied could go to another province if the selection
  changed while the box had the focus. Now each row remembers its
  provinces, and boxes of a rebuilt panel never apply.
- A refused number ("abc") stayed in the box. Now the old value comes back.
Smaller points fixed: undo and redo now put the values back before telling
the screen; copying values to new pieces runs inside the command's safety
net; undo steps must name their attribute books; number scales too wide
for arithmetic (such as -1e308 to 1e308) are refused; one event handler was
not removed when another map opened; renaming reports refusals; the
attribute window says that removing a choice clears it from provinces; two
files were shortened under the 300-line rule.

Written down, not changed:
- A typing mistake in a file's `kind` (such as "Category") is taken for a
  kind from a newer app: the attribute is kept but hidden, with no message.
  This is the price of keeping newer kinds.
- Ctrl+S while a panel box has unapplied typing saves without it.
- Attributes of an unknown kind are written on one long line.

## Not done yet
- Part B: province groups.
- No legend and no quick map-mode keys (step 8). No values by date (step 9).
- The colour of a choice is typed as "#rrggbb" with a preview square; there
  is no colour picker yet.
- Attributes cannot be reordered.

## What to try
Open the app (0.2.0 once released), press "Demo map", then "New..." in the
right panel: make "Culture" with two choices. The map turns grey (no values
yet). Pick Select, Shift-click a few provinces, pick a culture in the panel:
they take its colour. Ctrl+Z, Ctrl+Y. Make "Population" (number, 0 to 1000)
and type values. Draw a line across a coloured province: both pieces keep
the colour. Save, close, reopen: everything is back.
