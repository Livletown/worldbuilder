# Step 1 report: data model and file format v1 (4 December 2026)

## What was built
- **Model (set 1)**, the building blocks of a map:
  - 1.1 Geometry: `Position`, `MapPoint` (junctions), `Border` (one line
    between two junctions, stored once and shared by both provinces),
    `Province` (rings of border steps; ring 0 is the outer edge, further
    rings are holes), `StableIds` (random IDs such as `bd-7k2m9q4x1c0z`),
    `ExtraFields` (data from newer app versions, kept unchanged).
  - 1.2 Terrain styles: `BorderRecipe` (guide line, style, style version,
    roughness, seed). Nothing generates lines yet (step 5).
  - 1.5 Map document: `MapDocument`, the whole map, built once and then only
    read (commands and undo arrive in step 4).
- **Storage (set 2):**
  - 2.1: JSON reader and writer for format 1.0, a validator with precise
    messages, major.minor version rules, a migration chain (empty for now:
    1.0 is the first format), and unknown fields kept on save.
  - 2.2: safe saving (temporary file, flush to disk, swap) and opening, both
    in the background.
- **Sample map** `samples/two-kingdoms.map.json` and the format description
  `docs/file-format.md`.
- **Rename:** the app is now called **Worldbuilder** everywhere a user sees
  it (window, program file, installer, Mac app, docs). Version 0.0.2.
- **Tests:** 93 in total (13 model, 56 storage, 22 architecture, 2 window).

## Why it was built this way
- Reading field by field (instead of automatic conversion) is longer but
  shows every check and every error message plainly.
- The writer gives exactly the same text for the same map on Windows and
  macOS ("\n" line ends, shortest exact numbers, sorted extra fields), so
  files can be compared and later merged.
- The writer validates the map first: the app never saves a file it could
  not open again.

## Independent review
A separate session reported 18 findings. Fixed: overlapping saves could
spoil each other (now one save at a time, each with its own temporary file);
three inputs that crashed instead of giving a message (duplicate border IDs
with recipes, broken `\u` escapes, non-UTF-8 files, which were also silently
damaged); extra fields that could make an unreadable file; problem messages
now always give a place such as `borders[2] ('bd-x')`; the Windows installer
now removes the old "Fantasy Map" program and shortcuts; several comments
and docs. Accepted and written down:
- Problems are reported in two rounds (field problems, then consistency).
- Ring steps and number lists cannot carry fields from newer versions; a
  future change there needs a major version (documented in the format).
- After a sudden power cut right after saving, the previous version of the
  map may come back (never a broken file).
- Emoji in names are saved as `\uXXXX` codes (same data, less readable).
- On a Mac that had version 0.0.1, the old "Fantasy Map" app stays in
  Applications and can be deleted by hand.

## Not done yet
- Border graph operations and geometric checks (crossing borders, holes
  inside their province): steps 2a and 2b.
- Speed and memory on a 5,000-province file: measured in step 3 (inferred
  risk: the reader holds the whole file in memory several times over).
- Open and save dialogs, autosave, crash recovery, compressed files: step 6.
- Internal code names still start with `FantasyMap.` (namespaces, project
  files). Renaming them changes nothing for users. (Done on 5 December 2026,
  see `rename-to-worldbuilder.md`.)

## What to try
Nothing new is visible in the app except its name. Open
`samples/two-kingdoms.map.json` in a text editor (or on GitHub) and read it
alongside `docs/file-format.md`: two provinces split by a river, one with a
lake.
