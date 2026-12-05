# Step 12: old map files keep opening

App version unchanged (0.13.0). No change of the file format (still 1.7).

## What changed from the plan
The design document planned "format v2 and a merge tool" (merging two
friends' edited copies of one map). The project owner dropped the merge
tool (5 December 2026: not needed). He then stated what he needs from file
versions:
1. a newer app always opens files made by older apps;
2. an older app does not have to open files made by newer apps;
3. when a feature is removed or changed, he chooses each time: convert its
   old data to the new feature, or keep it in the file but ignore it in the
   app (gone from the map, not from the file).
Points 2 and 3 were already possible (a newer major version is refused;
migrations convert old files; unknown fields are kept unchanged); the rule
that he chooses each time is now written in CLAUDE.md. Point 1 was promised but only
checked on the current sample, so this step adds the checks. No format 2.0
is made: nothing needs one yet.

## What was built
- `tests/Storage.Tests/TestFiles/old-versions/`: one stored map file per
  format version, 1.0 to 1.7, each with the features of its version
  (background from 1.1, attributes 1.2, groups 1.3, rivers and cities 1.4,
  dates 1.5, custom border styles 1.6, city values 1.7).
- `tests/Storage.Tests/OldFileTests.cs`: each file opens with its content,
  and opens again the same after saving; a file must exist for the current
  version; one test converts a pretend old feature with a migration, another
  shows data the app no longer knows kept in the file but unused.
- New subset 2.3 Old file upgrades (`src/2-Storage/2.3-OldFileUpgrades/`):
  the only place for code that exists just to open older files (the owner's
  rule: removable for a lighter app). `KnownMigrations.cs` moved there from
  2.1 (still empty: every format so far is 1.x and needs no upgrade). The
  reader now upgrades nothing unless given a chain; the app host's
  `MapFilesConnector.OpenAsync` gives it the 2.3 chain. Removing 2.3: delete
  the folder, its line in ArchitectureTree.cs, and pass null there.
- Rules written in `CLAUDE.md` and `docs/file-format.md` (section 3),
  including: the owner is asked each time whether old data of a removed or
  changed feature is converted or kept in the file but ignored.

## Review
An independent review found 7 points, all fixed: the tests now list the
released versions explicitly (they would have silently stopped checking at
2.0), check more content (borders, recipes, rivers, province and city
history, group values), check content again after saving; the docs say that
converting always needs a major version and where "keep but ignore" is
impossible; the example migration skips files without the old field.

## Not done
- Merging friends' copies (dropped by the owner).
- Older apps still OPEN files of a newer minor version (keeping unknown
  fields) instead of refusing them; the owner said refusing is acceptable,
  not required, so the safer existing behaviour stays.

## What to try in the app
Nothing new to see: old maps keep opening as before.
