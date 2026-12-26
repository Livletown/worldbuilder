# Report: version 0.65.0, a map in one file (26 December 2026)

The project owner allowed the map to become one compressed file, provided that
the app still opens the older ones.

## What was built
- **`.worldmap`**: one file with the map, its background images, flags and
  portraits. "Save as" and "Export characters and states" offer it first.
- It is an ordinary zip file (`src/2-Storage/2.2-FilesAndSaving/MapPackage.cs`).
  Renamed to `.zip`, it opens on any computer; the map inside is the same text
  as before. The format version stays 1.31.
- **Older files** (`.map.json`, `.map.json.gz`, pictures beside them) open as
  before. "Save as" still writes both kinds, for friends with an older app.

## Why this way
- Pictures beside the map were easily forgotten when sending it.
- A zip can be opened without this app, so the data is never locked in it.

## Inferred, not asked (say if you want otherwise)
- "Save" keeps the kind of the file that was opened: an old map becomes one
  file only through "Save as". Its old files stay where they are.
- The recovery copies after a crash keep the pictures apart: they are private,
  and writing every picture every two minutes would be slow.

## What is not done
- A double click on a `.worldmap` file does not open the app yet.
- After a crash, the recovered map no longer has the parts of a newer version
  that this version does not know.
- A map is written whole at each save: with 100 MB of pictures, a save writes
  100 MB.

## Tests
Storage: everything comes back from one file, from old files to one file and
back, a missing picture, a damaged file, a zip that is no map, and one stored
file that every later app must open. Windows: the endings given by "Save as".

## Review
A separate review found nine points, all fixed: a damaged file could open with
changed content (checksums are now compared); a damaged picture blocked the
map; saving dropped pictures the app could not show and parts of a newer
version; no limit on the total size; a renamed file was split at saving; "Save
as" could write another kind than the one picked; exporting characters could
replace a file without asking; comments out of date.

## What to try in the app
1. Open an old map that has flags or a background image.
2. File > Save as: keep the first kind, "World map: one file".
3. Move the `.worldmap` file alone to another folder and open it.
