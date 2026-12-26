# Step 7 report: attributes the user creates (5 December 2026)

Step 7 has two parts: **A**, attributes (this report, PR 10), and **B**,
province groups (added to this report by its own PR). Both follow the project owner's
rule of 5 December 2026: **nothing is built in**; the user creates every
attribute and every group family, and each one becomes a map mode at once.

## Decisions taken with the project owner (5 December 2026)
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
  values (step 9) and links (after the project owner's choice) can be added as new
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

## Not done yet (part A)
- Part B: province groups (done below).
- No legend and no quick map-mode keys (step 8). No values by date (step 9).
- The colour of a choice is typed as "#rrggbb" with a preview square; there
  is no colour picker yet.
- Attributes cannot be reordered.

## What to try (part A)
Open the app (0.2.0 once released), press "Demo map", then "New..." in the
right panel: make "Culture" with two choices. The map turns grey (no values
yet). Pick Select, Shift-click a few provinces, pick a culture in the panel:
they take its colour. Ctrl+Z, Ctrl+Y. Make "Population" (number, 0 to 1000)
and type values. Draw a line across a coloured province: both pieces keep
the colour. Save, close, reopen: everything is back.

## Part B: province groups (version 0.3.0, format 1.3)

### What was built
1. **Model (1.3, 1.5).** A new attribute kind, the group family
   (`GroupFamily.cs`, `AttributeDefinitionGroups.cs`): user-named levels
   (smallest first) and groups, each group with at most one parent on the
   level just above (checked when a family is built, so a broken family cannot
   exist). A province's value is its own smallest group; `GroupAtLevel` finds
   its group on any level. `PlaceInGroupCommand` (+ `PlaceInGroupRules.cs`)
   places provinces in a group, or a new one, in one undo step, and keeps
   groups nested (rules in its header). `AttributeBook.ProvincesInGroup`
   lists a group's provinces. Removing a group keeps its provinces in the
   nearest larger group left.
2. **Storage (2.1).** Format 1.3: kind `groups` with `levels` and `groups`
   (`AttributesJsonGroups.cs`, `docs/file-format.md` 2.5.1). A 1.2 app keeps
   such an attribute and its values unchanged. Sample: a family "Geography".
3. **Screen (3.1 to 3.3).** The attribute window has a "Group family" kind:
   levels (added at the top or the bottom, renamed, removed) and their groups
   (name, colour, remove). The side panel has one row per level for the
   selected provinces: pick a group, or type a name and press Enter for a new
   one. One map mode per level ("Geography: Region"). In such a mode, a
   Select click selects the whole group (Shift-click adds or removes it).

### Why it was built this way
- The project owner's rules: families and levels are named by the user; provinces are
  never split; families overlap (a diocese across two regions), groups
  inside one family nest.
- A family is one more attribute kind, so it reuses the book, undo, saving,
  inheritance on cuts and map modes. Only the smallest group is stored per
  province; larger ones follow from the parents, so a region can never
  disagree with its areas.
- Choosing a region for a province that is in an area moves the whole area
  (one province cannot be in another region than its area). The status line
  says so, since unselected provinces move too.

### Independent review (part B)
13 findings, all fixed except where noted: "none" on a level took the
province out of the whole family (now only out of that level); a province
directly in an empire could lose it when given an area (now refused with a
clear message); provinces in different regions given one new area ended in
the region of the first click (now refused); a removed shown level fell back
to plain provinces (now the largest level left); the "new group" box applied
on leaving it (now Enter only); moving a whole area was silent (now named);
group lookup was a list search at every redraw (now a dictionary); group
order in the window could change (now the user's order); a group ID already
used crashed (now refused); readability fixes.

### Not done yet (part B)
- Moving a whole group on the map in one action (the Move tool moves one
  province; selecting a group works, moving it is for a later step).
- Groups cannot be reordered or moved to another level in the window (place
  provinces again from the panel instead).
- No legend for group colours yet (step 8).

### What to try (part B)
Press "Demo map", then "New..." and pick "Group family". Name it
"Geography", name its level "Area", click "Add a larger level" and name it
"Region"; OK. The map mode is now "Geography: Region". Pick Select,
Shift-click some provinces, type "Brittany" in "New region" and press Enter:
they turn one colour. Click one of them: the whole region is selected.
Switch the map mode to "Geography: Area", make areas the same way, and see
that the region follows. Make a second family ("Church", level "Diocese")
across two regions: families overlap. Save, close, reopen.
