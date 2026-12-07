# Report: version 0.33.0, make states, share characters and states (7 December 2026)

Twelfth and last part of the project owner's characters-and-states spec
(section 6): a "Make states" action turns an "Owner" category into states
with the same provinces, dates and colours; characters, lineages and
states can be exported from one map and imported into another. No file
format change (format stays 1.20).

## What was built
- **Model** (subset 1.5):
  - `MakeStatesCommand` (a time command): one state per choice of a
    category attribute, same name, colour and star; every province and
    city gets its state at the start and at every date where the category
    changes ("no owner" becomes "no state"). Into a new States attribute
    named "<category> (states)", or into an existing one (the category's
    provinces then take the category's history there; the others keep
    theirs). The category stays until the user deletes it. One undo step.
  - `SharedParts`: what goes to another map: every character, marriage,
    lineage, function, holding, character and state attribute, state
    value, relation, league and flag, and every States attribute with its
    states and kinds of link, plus the dates their dated links name. Not
    shared: shapes, province values, other attributes, rivers, cities,
    background, look. Leftovers of states or characters that no longer
    exist (kept by older apps) are not shared.
  - `ImportSharedPartsCommand`, the first command of a fifth kind,
    `IStatesAndCharactersCommand` (`MapEditorImport.cs`): changes the
    history and the characters in ONE undo step. Imported States
    attributes become new attributes, or their states go into a chosen
    one (a kind of link with the same name and drawing is reused there).
    Missing dates are added.
  - `CharacterBook.WithAllOf` (1.9, `CharacterBookMerge.cs`) and
    `StableIds.NewIdLike` (1.1).
- **Storage** (subset 2.2): `SharedPartsFile` reads a map, or an exported
  file, for an import: only the shared parts, each with a NEW ID of the
  same kind, every reference following; a date with the number of one of
  the open map's dates takes its ID. Export needs nothing new: the shared
  parts are saved as an ordinary map file with no provinces, flag pictures
  beside it.
- **Interface** (subset 3.3, `MainWindowSharing.cs`, `PickOneDialog.cs`):
  Map > "Make states from a category...", File > "Export characters and
  states..." and "Import characters and states...". `IMapFiles` gained
  `OpenForImportAsync` (4.1 connects it).
- **Tests**: `MakeStatesTests`, `SharedPartsTests` (model),
  `SharedPartsFileTests` (storage: new IDs and references, dates matched by
  number, newer fields kept, flag pictures, a map imported into itself,
  leftovers not imported), `SharingWindowTests` (window), a `StableIds` test.

## Decisions (inferred where the spec was silent)
- **The export file is a map file** with no provinces: no second format to
  keep compatible; it opens as a map, and Import also accepts any map file.
- **Conflicts: keep both copies** (spec, inferred): everything imported
  gets a new ID, so importing twice gives two copies; the user removes what
  is not wanted. Only kinds of link are matched by name (when importing
  into an existing States attribute), so the list does not fill with
  identical "Vassal" kinds.
- **IDs are renamed on the file's text**: every value of an "id" field,
  then every equal text value. No field can be forgotten, even one from a
  newer version. Limit written in `docs/file-format.md`.
- **Make states makes one state per choice**, even unused ones (the spec's
  words), and running it twice makes the states twice (the window says so).
- Imported states own no province: the user paints them in.

## Review (separate session, without the writer's context)
9 findings:
- Applied: leftovers of removed states (functions, values, relations,
  flags) and holdings of removed characters kept their old IDs and could
  attach to the open map's states (a real bug, now not exported, test
  added); twin kinds of link reused; the limits of the text renaming
  written in the file-format document; Make states writes all starting
  values at once; a map named "my.world.map.json" is no longer cut to "my";
  a comment on why reading and importing must stay back to back; the window
  warns that Make states twice makes states twice.
- Checked, no change needed: flag pictures of an undone import are not
  saved or exported, because only pictures named by the map's flags are
  passed to the files (`MapWithImage`).
- Written down: an imported attribute merged into a chosen one loses its
  own name, tags and unknown fields (only states and kinds go in).

## Not done
- No choosing WHICH characters or states to export: everything is shared.
- Character attributes, lineages and relation kinds are not matched by
  name on import: a second "Religion" appears next to the first.
- An imported state never takes provinces by itself.

## What to try in the app
1. On a map with an "Owner" category and a few dates: Map > Make states
   from a category... > Owner > Next > (a new States attribute) > Make
   states. Show the new attribute's map mode and move through the dates:
   it matches Owner.
2. File > Export characters and states...: save "people.map.json".
3. Open another map (or File > New empty map), File > Import characters
   and states..., pick that file. The Characters window and the States
   attribute show the copies; Ctrl+Z takes the whole import back.
