# Worldbuilder map file format, version 1.0

A map is ONE plain-text JSON file, readable in any text editor (design
decision 8). Files are UTF-8 text with "\n" line ends. Example:
[samples/two-kingdoms.map.json](../samples/two-kingdoms.map.json).
Code: `src/2-Storage/2.1-FormatAndVersions/`.

## 1. The top of the file

| Field | Type | Meaning |
|---|---|---|
| `format` | text | Always `"worldbuilder-map"`. Files without it are refused. |
| `formatVersion` | text | `"major.minor"`, for example `"1.0"`. See section 3. |
| `points` | list | Junction points (2.1). |
| `borders` | list | Border lines between points (2.2). |
| `provinces` | list | Provinces (2.3). |

Coordinates: X grows to the right, Y grows **downwards** (like SVG).

## 2. Elements

Every ID must be unique in the whole file. The app makes random IDs such as
`"bd-7k2m9q4x1c0z"` (prefix `pt-`, `bd-` or `pv-`, then 12 random characters),
so two friends' copies can be merged later. Any non-empty text is accepted.

### 2.1 Point
`{ "id": "pt-...", "x": 100, "y": 0 }`: a place where borders meet.

### 2.2 Border
```json
{ "id": "bd-...", "start": "pt-...", "end": "pt-...",
  "line": [x1, y1, x2, y2, ...],
  "recipe": { "guide": [x1, y1, ...], "style": "river", "styleVersion": 1,
              "roughness": 0.35, "seed": 7 } }
```
- `line`: the final, drawn line, as pairs of numbers, **without** the start
  and end points (they come from the points named by `start` and `end`).
  Empty for a straight border.
- A border may start and end at the same point (a loop, e.g. an island's
  coast); its `line` then needs at least 2 positions.
- `recipe` (optional): how the line was generated (decision 8b). `guide` is
  the rough line drawn by the user (at least 2 positions); `style` a terrain
  style name; `styleVersion` 1 or more; `roughness` from 0 to 1; `seed` a
  whole number from -2147483648 to 2147483647.

### 2.3 Province
```json
{ "id": "pv-...", "name": "Westmarch",
  "rings": [ [ { "border": "bd-...", "reversed": false }, ... ], ... ] }
```
- `rings[0]` is the outer edge; further rings are holes (a lake, or another
  province inside).
- A ring is a closed walk: each step follows a border forwards
  (`"reversed": false`, start to end) or backwards; each step ends where the
  next begins, and the last ends where the first began.

## 3. Versions and compatibility

- **Minor** version (1.0 to 1.1): only adds optional fields. Older apps open
  the file and keep every field they do not know, unchanged, when saving.
- **Major** version (1.x to 2.0): old apps refuse the file with a message
  naming the version needed. Newer apps upgrade old files step by step
  (1 to 2, then 2 to 3...) with one small, tested migration per step.
- An app always saves in its own version (today `1.0`), even after opening
  a newer minor file; the newer fields are kept.

**Rules for future versions.** New fields may be added to the top of the file,
to points, borders, recipes and provinces. They may NOT be added inside ring
steps (`{"border", "reversed"}`) or inside number lists: those are refused
by version 1.0 apps, so such a change needs a major version.

## 4. What the app checks when opening a file

Problems are listed with their place, such as `points[1].x` or
`borders[2] ('bd-x')`. They come in three rounds: first missing or wrong
fields; once those are fixed, the consistency checks; once those pass, the
shape checks. The consistency checks are:
missing fields, wrong types, a field written twice, duplicate or empty IDs,
borders or ring steps naming something that does not exist, rings that do
not close, odd counts of numbers, numbers that are too large, roughness
outside 0 to 1, extra fields reusing a known name, text that is not UTF-8.
The shape checks (since step 2b; messages start with "Map shape:") are:
two points at the same place; borders crossing or touching each other or
themselves away from a shared junction point; a province whose rings do not
go exactly round one closed area of the map (for example a hole lying
outside it); two provinces on the same area. A closed area with no province
is allowed (for example a lake). Ring directions are not checked: rings may
be written clockwise or anticlockwise.

## 5. Saving

The file is written to a temporary `name.(random).saving` beside the real
file, flushed to disk, then swapped in with one rename, so a crash while
saving never damages the previous file. After a sudden power cut the previous
version may come back, never a broken mix.

Accented letters are written as they are. Characters outside the basic range
(emoji, some rare scripts) are written as `\uXXXX` codes: same data, less
readable.
