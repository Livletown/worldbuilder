# Report: version 0.52.0, choose the name list, two shares, "Modern" (25 December 2026)

The project owner's requests: "add the possibility to choose which preset
to use when generating a name", "separate the percentage of getting the
name of a parent from getting the name of a grandparent" and "add a
'Modern' preset" (for generating families). The format of map files does
not change.

## What was built
- **"Names from"**, a drop-down list under every name box that has a
  Generate button (character, lineage, state, province or city) and in the
  Generate family window. "Automatic" is the choice made until now (the
  culture's list, else the lineage's, else the default list); any other
  item is a name list, used instead (3.3 `NameListChooser.cs`, the pick is
  kept by `NameListKeeper.cs`; 1.10 `NameListChoice.PickedByHand`).
- **Two shares** in Map > Name lists...: children named after a parent, and
  after a grandparent (1.10 `NameLibrary`, `NamePicker`; 3.3
  `NameListsWindowShares.cs`). Together they never pass 100 %: raising one
  lowers the other, which goes back up when there is room again.
- **The preset "Modern"** in the Generate family window, beside "Medieval"
  and "Elves" (1.10 `LineageSettings.Modern`).

## The settings files (not the map files)
- `name-lists.json`, layout 1.1: `parentShare` and `grandparentShare`. The
  single share of an older file is split one third / two thirds, which is
  how it was already spread when all the grandparents are known: 30 %
  becomes 10 % and 20 %. The old field is still written (the sum), so an
  older app still reads the file.
- `lineage-presets.json`, layout 1.1: presets saved by an older app get
  "Modern" once. If the user removes it, it does not come back. A preset
  the user already called "Modern" is kept as it is.

## Inferred, not asked (say if you want otherwise)
- "Which preset to use when generating a name" is read as "which name list".
- The pick is one for the whole app (not one per window), and is
  "Automatic" again at the next start.
- The two shares still apply when a list is picked by hand: a child may be
  named after a parent although "Runian names" is picked.
- When a parent's name is drawn but no parent of the same sex can give one,
  the name comes from the list, not from a grandparent. Before, any known
  parent or grandparent took the whole share, so a child whose
  grandparents are unknown is now named after a parent less often.
- The numbers of "Modern": 4 generations, 1 to 3 children, lives of 60 to
  95 years, marriage at 22 to 38, 70 % marry, 1 % die young, 10 % born out
  of wedlock, 2 % adopted, 2 to 5 years between children, last child at 42.
  In reality more births are outside marriage, but in the generator this
  means that the other parent is unknown.

## Known limit
- A family made from a seed noted in an older version comes out with some
  other names, because the draw for a parent's or grandparent's name changed.

- The app host has no test project, so nothing tests that it calls
  `LoadSettings`; the method itself is tested.
- If the user removes "Modern", then saves presets with an older app on the
  same computer, "Modern" comes back once.

## Review (separate session, without the writer's context)
7 findings. Fixed: a slip typed in one share box wiped the other share;
renaming the picked list put "Names from" back on "Automatic"; three
inexact comments; missing tests (rename, chooser not shown); a test file
too long; unexplained true/false arguments. Written down instead: the app
host test (see above).

## Tests
`NamePickerTests` (each share, a picked list), `NameListTests`,
`NameListFileTests` and `LineagePresetFileTests` (old and new settings
files), `NameListChooserTests` (every "Names from", the two share boxes).

## What to try in the app
1. Map > Characters..., pick a person, choose a list in "Names from", press
   Generate several times.
2. Map > Name lists...: set the two shares at the bottom.
3. Characters > "Generate family...": pick the preset "Modern", then "Try again".
