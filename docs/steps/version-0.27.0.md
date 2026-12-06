# Report: version 0.27.0, name generator (6 December 2026)

Sixth part of the project owner's characters-and-states spec (section 5.1
"Name generator" and 5.3 "Where lists and presets are saved"): names are
picked at random from lists the user types, kept on the computer for
every map, with Generate buttons beside the name boxes. File format 1.17
(only the NAME of a list, on a category value or a lineage).

## What was built
- **Model, new subset 1.10 Generators** (`src/1-Model/1.10-Generators`):
  - `NameList`: a named list with five parts (male first names, female
    first names, lineage, state and province names); blank lines dropped,
    a name typed twice kept twice (picked twice as often);
  - `NameLibrary`: the lists of this computer, the default list and the
    share of children named after an ancestor (30 % at first); list names
    are unique (case ignored); an import keeps both lists ("Runian names (2)");
  - `NameListChoice`: which list: a category value naming a list (a
    person's own value at their birth, else the father's, else the
    mother's; a province's values at the date shown), else the person's
    lineage or an older lineage it comes from, else the default list; a
    list missing on this computer is skipped and the reason says so;
  - `NamePicker`: picks a name, never the one already in the box when
    another exists; a child is named after a parent or grandparent of
    the same sex at the share set;
  - `SeededRandom`: repeatable random numbers in plain integer arithmetic
    (SplitMix64, Steele, Lea and Flood 2014; checked against the
    reference numbers), ready for the lineage generator.
- **Format 1.17** (subset 2.1): optional `nameList` on a category choice
  (province and character attributes) and on a lineage; written only
  when set; a 1.16 app keeps it as an unknown field. Old-version file
  `format-1.17.map.json` added. `docs/file-format.md` updated.
- **File of name lists** (subset 2.2, `NameListsFile.cs`): a small JSON
  file `{ "format": "worldbuilder-names", "formatVersion": "1.0", ... }`,
  read leniently (unknown fields ignored), saved safely; used both for
  the app's settings and for Export/Import.
- **Settings** (subset 4.3, `NameListSettings.cs`): the lists are kept in
  `name-lists.json` in the app's folder (Windows: AppData\Local\Worldbuilder,
  macOS: Library/Application Support/Worldbuilder). An unreadable file is
  copied aside before anything could replace it.
- **Interface** (subset 3.3):
  - Map > Name lists... (`NameListsWindow.cs`, `NameListsWindowFiles.cs`):
    lists on the left (new, remove, Export..., Import...), the five boxes
    of the selected list, the default list and the share; saved when the
    window closes;
  - Generate buttons beside the name of a character (Characters window),
    a lineage (Lineages window), a state (States window): the name goes
    into the box and is saved with "Save changes"; beside a province's or
    city's name in the side panel: saved at once (one undo step);
  - a "Name list" drop-down for each choice of a category attribute (the
    attribute window, once the computer has lists) and for a lineage.
- **Tests**: `SeededRandomTests`, `NameListTests`, `NameListChoiceTests`,
  `NamePickerTests` (model), `NameListFileTests` and the 1.17 old file
  (storage), `NameGeneratorTests` (windows, side panel, draft).

## Decisions (inferred, easy to change; the spec left them open)
- "Which attribute names the lists" is chosen by giving its values a
  list; the first category attribute whose value names a list wins.
- A person's value counts at their birth (else at the date shown); a
  person without a value takes the father's, then the mother's.
- States use the default list (they get attributes only in a later part).
- Naming after ancestors uses the whole name of a same-sex parent or
  grandparent (characters have one name box).
- Export writes all lists at once.
- The lists are app settings: not undone with Ctrl+Z.

## Review (separate session, without the writer's context)
Applied (7 of 7):
- a settings file that could not be read is no longer overwritten by an
  empty library when the window is merely opened and closed; when it
  could not be copied aside, the app refuses to replace it at all;
- a settings file of a newer layout (a newer app on the same computer) is
  copied aside before this app first saves over it, since its unknown
  fields would be lost (`NameListsFile.IsNewerThanThisApp`);
- a list rename typed, then another list clicked at once, is kept (the
  rename is also applied when the boxes are read back;
  `NameListsWindowRename.cs`);
- "Remove list" keeps a default list or share chosen just before;
- Generate in the Characters window uses the birth and sex as typed, not
  only as saved;
- the side panel no longer reports a generated province name that the
  map refused;
- a comment no longer points to the lineage generator as if it existed.

## Known limits
- "Add child" does not name the child automatically (the lineage
  generator, next part, will).
- Renaming a list does not update maps that name it; they must be given
  the new name in their windows (the window says so).
- The province name generator uses the values at the date shown.
- The settings file's own code (subset 4.3) has no automated test (there
  is no test project for the app host); the file layout it uses is tested.

## What to try in the app
1. Map > Name lists..., type "Runian names" in the box under the list,
   Enter. Type male first names one per line, a few female names, state
   and province names. Close.
2. Map > Characters..., pick a man: "Generate" beside the name gives a
   male name from the list. "Save changes" keeps it (Ctrl+Z undoes).
3. Make a Culture attribute (character attribute or province attribute):
   in the attribute window, each choice now has a "Name list" box; give
   "Runian" the "Runian names" list. People and provinces of that culture
   then get names from it.
4. Map > Lineages...: "Name list" sets the list of a dynasty's members;
   Generate names the lineage.
5. Select a province: "Generate" beside its name in the side panel.
6. Name lists... > Export... writes a file to give to a friend; Import...
   adds a friend's lists beside yours.
