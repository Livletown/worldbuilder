# Report: version 0.22.0, characters and the family tree (6 December 2026)

Second part of the project owner's characters-and-states spec: the people
of the world, their families and marriages, a Characters window and a
family tree window. No lineages, functions or character attributes yet.
File format 1.13.

## What was built
- **A new model subset, 1.9 Characters** (`src/1-Model/1.9-Characters`):
  - `Character`: name, sex (unknown, male, female), birth and death,
    father, mother, adoptive parents, "born out of wedlock", notes;
  - `CharacterDate`: a number on the same scale as the history dates'
    numbers (1032) plus an optional text shown instead ("c. 1032"), so a
    birth never adds a date to the history, yet the app knows who is
    alive and how old at the date shown (`LifeSpan`);
  - `Marriage`: two characters, with optional marriage and divorce dates,
    stored once (not on both spouses), with its own ID;
  - `CharacterBook`: every character and marriage, never changed in place;
    family questions (children by birth, adopted children, siblings
    including half-siblings, marriages) in `CharacterBookFamily.cs`;
  - `CharacterRules`: parents and spouses exist, nobody is their own
    parent or ANCESTOR (a cycle check, adoption included), death not
    before birth, divorce not before marriage. Sex is not checked;
  - `FamilyTreeLayout` (+ `FamilyTreeDescendants.cs`): the tree around one
    person: ancestors as a pedigree chart, descendants as a tidy tree,
    spouses right, siblings left, each person once, at most 400 boxes.
- **Commands** (subset 1.5): `AddCharacterCommand`, `ChangeCharacterCommand`,
  `RemoveCharacterCommand` (children lose the parent, marriages go),
  `AddMarriageCommand`, `ChangeMarriageCommand`, `RemoveMarriageCommand`;
  each one undo step (`MapEditorCharacters.cs`; the undo step keeps the
  book before and after).
- **File format 1.13** (subset 2.1, `CharactersJson.cs`,
  `CharactersJsonRead.cs`): optional top-level `characters` and
  `marriages`, described in `docs/file-format.md` section 2.13. Unknown
  fields are kept, and so is an unknown word for `sex`. A 1.12 app keeps
  both lists unchanged. Old-version file `format-1.13.map.json` added.
- **Interface** (subset 3.3): Map > Characters... (`CharactersWindow*.cs`:
  searchable list, fields, parents, adoptive parents, spouses with dates,
  children, "Add child", "Family tree...", "Remove character"; Ctrl+Z
  works inside); Map > Family tree... (`FamilyTreeWindow.cs`,
  `FamilyTreeDrawing.cs`: click anyone to re-centre, Back, Go to...,
  generations above and below, ages at the date shown, paler boxes for
  people not alive then, dashed adoptive lines, double marriage lines).

## Decisions taken without the owner (inferred, easy to change)
1. Characters have their own window, not a side-panel list: the side panel
   shows the selected provinces, and characters are tied to no province
   until functions come.
2. Sex has three values, "unknown" included, so rough data works.
3. Alive from the birth number (included) to the death number (excluded);
   no birth = alive before the death; nothing = always alive.
4. "Add child": the selected person is the father (mother if female, or if
   the spouse is male); the other parent is the spouse of the latest
   marriage not ended by a divorce, unless both have the same sex.
5. The tree opens with 3 generations above and below; siblings shown.

## Tests and review
About 30 new tests (model rules, family questions, life span, tree layout,
commands and undo, file reading/writing and refusals, old files, the two
windows). The full suite passed (1,165 tests) before the review fixes, and
(1,168 tests) after them. A
separate review found one bug, fixed: a character or marriage with an
empty ID was changed or dropped silently; it is now a file problem. Other
points applied: typed fields are saved before any other button, when
another person is picked and on closing (they were lost before); Ctrl+Z /
Ctrl+Y work inside the two windows (they block the main window); removing
a character no longer clears the search; a click on a tree box redraws
after the click; on undo the characters are restored before listeners are
told; long files split (CharacterBook, FamilyTreeLayout, CharactersJson,
CharactersWindow); "Add child" rewritten as a plain decision table.

## Known limits
- Each undo step keeps a whole book of characters (references only): a
  very large map with a long undo history may use a few hundred MB.
- A newer app's word for `sex` comes back if the user sets the sex back
  to "unknown" after choosing one.
- No lineages, functions, character attributes, name or lineage
  generators yet (next parts of the spec).

## What to try in the app
1. Map > Characters...: type "Robert", Enter; set sex Male and born 1032.
2. Type "Adela", Enter; on Robert, "Add spouse..." and pick Adela.
3. On Robert, "Add child" (the child's parents are Robert and Adela);
   name it and Save changes.
4. "Family tree...": click a box to re-centre, Back to return.
5. Add a history date (Map > New history date...) with number 1066 and
   show it: ages appear in the list and the tree.
