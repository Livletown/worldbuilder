# Step 9 report: the time model (5 December 2026)

History dates, and province values that change by date. App version 0.6.0.
File format 1.5 (two new optional fields; older files open unchanged).

## Scope
The design document's step 9 is "realms; free-form dates; change log per
province; timeline; state at a date", done when "owners change as you move
between dates". The rules come from the strategic choices of 4 December 2026:
- 9a: province shapes are fixed over time (Paradox style); only attribute
  values change;
- 9b: a date is a free text label plus a number for its order; any span,
  negative numbers allowed; no calendar arithmetic, no simulation;
- about 100 dates on about 5,000 provinces; switching dates may take a
  moment, but no lag within a date.

"Realms" are not a new kind of thing: since step 7 (choice of the project
owner), an owner is a category attribute the user creates ("Owner", with one
choice per realm). Any attribute can now change by date, owners included.
Links between realms and other entities (family trees, institutions) stay
for the editors planned after step 13.

## Decision taken with the project owner (5 December 2026, decision card)
| Question | Answer |
|---|---|
| How to move between dates | "Date list with arrows": a drop-down of dates beside the map mode list, with Previous/Next buttons and keys (not the recommended list plus timeline strip). |

## What was built
1. **Dates** (1.4 Time): `HistoryDate` (ID, label, number), `Timeline` (the
   dates, always sorted by number; two dates may not share a number).
2. **Values through time** (1.4): `ValueChange` ("from this date on, the
   value is V", or no value), `ChangeLog` (per attribute and province),
   `TimedAttributes` = the *starting values* (an ordinary attribute book: the
   values before the first date) + the timeline + the log. `StateAt(date)`
   gives the values at a date as an ordinary book: for each province and
   attribute, the latest change at or before the date, else the starting value.
3. **Editing at a date** (1.5): `MapEditor.ShowDate` picks the date shown
   (not an undo step, not saved). `MapEditor.Attributes` is the state at
   that date, so every attribute command of steps 7 and 8 works unchanged;
   what a command changes is written "from this date on"
   (`TimedAttributes.WithEdit`). Setting back the value a province had just
   before the date removes the change instead. Changes to attributes
   themselves (new attribute, removed choice) hold at every date.
   Date commands: `AddDateCommand`, `ChangeDateCommand`, `DeleteDateCommand`
   (deleting a date deletes the changes made at it; undo brings them back).
   A province cut in two gives its whole history to the new piece.
4. **File format 1.5** (2.1, `HistoryJson.cs`, `HistoryJsonRead.cs`): a top
   `dates` list and a `history` in each province (docs/file-format.md 2.9,
   2.10). Unknown fields in dates and changes are kept. On purpose, history
   left behind by an older app (an attribute, choice or group it deleted) is
   forgiven instead of refusing the whole file. The sample map has three
   dates and a few changes.
5. **Window** (3.3): beside "Map mode", a "Date" list ("Starting values
   (before any date)", then every date in order), Previous and Next (keys
   Page Up and Page Down), "New date...", "Change date...", "Delete date"
   (asks first when changes would be lost), and a hint: "Values set now hold
   from Year 1066 on." With one province selected, the attribute panel lists
   its history ("Owner, from Year 1066 (1066): Realm of Ash").
6. **Architecture**: 1.4 may now use 1.1 for `ExtraFields` only (fields of a
   date or change written by a newer app), like 1.3 since step 7. Checked by
   the architecture tests.
7. Tests: 664 in total (about 30 new: model, editor, file, window).

## Speed (measured once, Release build, cloud test machine)
5,000 provinces, 100 dates, 50,000 dated changes: working out one date
takes about 35 ms; setting one value at a date about 9 ms. The screen then
draws with no further work.

## Independent review
A separate session reviewed the step (13 findings, no wrong values found;
it compared the model with a simple reference on 3,000 random edits).
Fixed:
- Speed: every edit re-checked every dated change (about 0.4 s per click on
  a large map). Now the full check runs only when a map is opened or saved;
  the state shown after an edit is reused instead of worked out again; a
  shape edit no longer forgets the state shown.
- Unknown fields inside a dated change were refused; now they are kept, so
  a newer app's file still opens (minor-version rule).
- "1,066" was read as 1.066; a comma followed by exactly three digits is
  now refused as unclear.
- The two notices (date shown, attributes) now always come in the same order.
- Wording: what happens to a removed group's dated values in a file, and a
  doc comment of `ChangeLog.WithProvinceCopied`; READMEs of 1.3, 1.4, 1.5,
  2.1 and 3.3 updated; the history reading moved to its own file.
Written down, not changed: adding a date tells the screen twice (harmless);
a province cut in two by a 1.4 app gives its history to one piece only
(docs/file-format.md, section 3).

## Not done
- Named ages and bulk changes ("give these 40 provinces to Realm X from
  date A to date B"): step 10.
- Export per date: step 11.
- A timeline strip drawn to scale (not chosen).
- Rivers, cities and shapes do not change with time (decision 9a).

## What to try in the app
1. Open the demo map or a new map, make an attribute "Owner" with two realms.
2. Click "New date...", type "Year 1066" and 1066; add "Year 1204" (1204).
3. With "Year 1066" shown, select provinces and give them an owner. Press
   Page Up: before 1066 they have no owner (or their starting owner).
   Page Down: in 1204 they still have it.
4. Select one province: its history is listed under its values.
5. Save, reopen: the dates and changes are back.
