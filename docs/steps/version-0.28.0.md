# Report: version 0.28.0, lineage generator (7 December 2026)

Seventh part of the project owner's characters-and-states spec (section
5.2 "Lineage generator" and 5.3 "Where lists and presets are saved"):
the app makes the descendants of one couple over several generations,
shows them in a preview, and adds them only when the user presses Keep.
No change to the map file format (still 1.17): generated people are
ordinary characters and marriages.

## What was built
- **Model, subset 1.10 Generators** (`src/1-Model/1.10-Generators`):
  - `LineageSettings`: the numbers (generations; children per couple;
    lifespan; marriage age; shares who marry, of children dying young,
    born out of wedlock, adopted; plus, inferred, years between children
    and the mother's last child's age); `Checked()` makes any typed
    numbers sensible (minimum below maximum, shares 0 to 100 %);
  - `LineagePresets`: named settings ("Medieval" and "Elves" at first);
    saving under a used name replaces it, an import keeps both ("Elves (2)");
  - `LineageGenerator` (+ `LineageGeneratorPeople.cs`): generation by
    generation, children (born after the wedding, never after the
    mother's last child's age or a parent's death), each adopted, born
    out of wedlock, or born to the couple; sex; dies young or lives a
    lifespan; lineage by the lineages' rule (spec 1.4); a first name
    from the name lists (sometimes a parent's or grandparent's);
    grown-up children marry new spouses of a marriage age; stops at
    5,000 people and says so;
  - `GeneratedFamily`: the result, with a "slot" for each person ("2.1"
    = first child of the second child, "2s" = the second child's spouse,
    "S" = the founder's new spouse) so that locked people can be kept.
- **Model, subset 1.9**: `CharacterBook.WithMany` adds many people and
  marriages with one check of the rules (adding thousands one by one was
  too slow).
- **Model, subset 1.5**: `AddFamilyCommand` adds the whole family as ONE
  undo step.
- **Storage, subset 2.2**: `LineagePresetsFile`, a small JSON file
  `{ "format": "worldbuilder-lineage-presets", "formatVersion": "1.0", "presets": [...] }`,
  read leniently (a missing or wrong number takes the Medieval value),
  used for the app's settings and for Export/Import.
- **App host, subset 4.3**: `LineagePresetSettings` keeps the presets in
  `lineage-presets.json` beside `name-lists.json`; `SettingsFileGuard`
  now holds the care both settings files share (a file that cannot be
  read, or that a newer app wrote, is copied aside before it could be
  replaced); `NameListSettings` uses it, unchanged in behaviour.
- **Interface, subset 3.3**: "Generate family..." in the Characters
  window opens `LineageGeneratorWindow` (with `...Settings.cs`,
  `...Files.cs`, `...Preview.cs`): numbers and presets on the left (Save
  preset, Remove preset, Export presets..., Import presets...), the
  founder's birth when unknown, the new spouses' lineage, the seed with
  Generate and Try again; the preview on the right as an indented tree
  with a Lock box on each person; Keep and Cancel.
- **Tests**: `LineageGeneratorTests` (model: same seed same family,
  numbers respected, spouse made or kept, locks, lineage and culture,
  limit, no lists, one undo step, presets), `LineagePresetFileTests`
  (storage), `LineageGeneratorWindowTests` (the real window).

## Decisions (inferred, easy to change; the spec left them open)
- The couple is the selected person and their latest spouse without a
  divorce; without one, the generator makes a spouse.
- The founder's existing children are left as they are; the generated
  ones come in addition.
- Every person made gets the founder's character values (culture,
  religion...) as they were at the founder's birth, so names come from
  the same list (spec: "the couple's culture value").
- "Dies young" means before the youngest marriage age.
- Born out of wedlock: only the family member is a parent; the other
  parent is not made. Adopted: the couple are adoptive parents and the
  child joins the family's lineage.
- Locking a person also keeps their parents up to the founder and those
  parents' spouses (a person cannot be kept without the family that
  leads to them); they are shown locked after the next try.
- The spouse's age at the wedding is drawn from the same marriage ages;
  a spouse always outlives the wedding.
- The preview is an indented list rather than the family tree drawing
  (thousands of people, a Lock box each); at most 2,000 lines are shown.
- Generations at most 20; at most 5,000 people per run.

## Review (separate session, without the writer's context)
14 findings; applied:
- with locked people the seed alone cannot remake the family (they come
  from an earlier try): the summary, header and tooltip now say so;
- Enter in the seed box generates; "Keep" is no longer the Enter button,
  so a family is never added by accident;
- refilling the preset list (after Save or Import) no longer overwrites
  the numbers typed;
- a damaged presets file is now said in the window (it was copied aside
  silently);
- the couple uses the spouse of the latest wedding by date, not the
  marriage entered last;
- a founder who died before the youngest marriage age makes nobody (with
  a note), and the founder's wedding is never after their death;
- a run never passes 5,000 people (room is kept for a child's spouse);
- a founder's birth typed wrongly is said instead of silently replaced;
- an unexpected refusal of the generator is shown, not a crash;
- parents kept because a descendant is locked show a greyed, ticked box;
- comments corrected (generations, the three added numbers, the partner),
  and the longest function split.
Written down, not changed: the founder's existing children are left as
they are (see Known limits).

## Known limits
- The founder's existing children are ignored: the generated children
  come in addition and may share birth years with them, so "children per
  couple" does not count them. Can be changed if the project owner wants.
- The founder needs a birth year or the one typed in the window; existing
  spouses without a birth year are taken as born with the founder.
- Children are not named by the "Add child" button (only by the generator).
- The settings code of subset 4.3 has no automated test (there is no test
  project for the app host); the file layout it uses is tested.

## What to try in the app
1. Map > Name lists...: make a list with male and female first names, and
   make it the default (or give a culture value or a lineage that list).
2. Map > Characters..., pick a person with a birth year, press
   "Generate family...".
3. A family appears on the right. Change "Generations" or "Children per
   couple", press "Try again": a new family. Tick "Lock" beside a person
   you like and press "Try again": they stay, with their parents.
4. Note the seed; later, type it in "Seed" and press "Generate": the same
   family comes back (with the same numbers and name lists).
5. Type "Dwarves" in "Preset name", change the lifespan, "Save preset":
   it is offered in every map. "Export presets..." gives them to a friend.
6. "Keep": everyone is added; the family tree shows them. One Ctrl+Z
   removes the whole family.
