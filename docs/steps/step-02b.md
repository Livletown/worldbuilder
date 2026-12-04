# Step 2b report: provinces (4 December 2026)

## What was built
All in subset 1.1 Geometry (`src/1-Model/1.1-Geometry/`), plus one call in
the file validator (2.1):
- **`ProvinceMap`**: the border graph of step 2a with its provinces kept in
  step. Every closed area between borders is a province.
  - **Drawing** (`AddLine`): a closed line in empty space makes a new
    province (empty name); a line across a province splits it; a closed
    line inside a province makes a new province and a hole in the first
    one; a loose line ending inside a province changes nothing. Provinces
    the line does not touch stay exactly the same.
  - **Which piece keeps the ID** after a split (`PieceRanking.cs`): never an
    island drawn inside another piece; otherwise the largest; equal sizes
    by position. The other pieces get new IDs and a copy of the name.
  - **Merging** (`MergeProvinces(kept, absorbed)`): the shared borders are
    removed; the result keeps the first province's ID and name. Provinces
    that share no border (or only a corner) are refused.
  - **`FindProvinceAt`** tells which province is under a position (clicks).
  - Each edit returns a report (`ProvinceChanges`) of provinces, borders and
    points added, changed or removed, for the renderer and undo (steps 3, 4).
- **How areas are found** (`FaceFinder.cs`, `FaceLayout.cs`, `AngleOrder.cs`):
  the classic walk round each area of a planar graph; islands are found as
  holes of the smallest area holding them. Plain arithmetic only (no
  angles computed with trigonometry), so Windows and macOS agree.
- **Opening checks** (`MapChecker.cs`, `ProvinceMatcher.cs`): points at the
  same place, borders crossing or touching away from a junction, provinces
  that do not go round exactly one area (for example a hole outside its
  province), two provinces on one area. Files are refused with messages
  starting "Map shape:". The file format itself did not change.
- **Visual page**: every test run writes `artifacts/visual-tests/provinces.html`
  (9 drawn examples, each province in its own colour).
- **Tests:** 50 new (219 in total): every example above, islands on lakes on
  islands, figure-8, grids, merges, broken files, random drawings and merges
  checked after every step against Euler's formula (an independent count of
  the areas), and speed on a map of 5,041 provinces. Version 0.0.4.

## Why it was built this way
- Which province a new area belongs to is decided by a position well inside
  it, looked up in the provinces as they were before the edit. Border IDs
  change when borders are cut, positions do not.
- Snapping can squash a very thin province flat. The edit then removes it
  (or its neighbour absorbs it), and the report says so.

## Independent review
A separate session reported 7 findings:
- Fixed: which half of a mirror-image split kept the ID depended on random
  IDs (areas now compared with a tiny tolerance, then by position); opened
  provinces with rings in the wrong order or direction were kept as written
  (their rings are now rewritten from their area); a large island drawn
  inside a province took that province's ID (islands now come last); one
  function was too long and two files near the 300-line limit (split).
- Written down, not fixed:
  - Speed: each edit walks the whole map's areas. Measured by the reviewer
    on a 10,000-province grid: about 130 to 185 ms per split or merge, and
    0.8 s to open (my run on 5,041 provinces: about 40 ms of province work
    on top of the line itself). Fine for drawing; a local-only update is
    possible later if undo of many steps feels slow.
  - An opened map may contain areas without a province (a lake). They stay
    empty until a line is drawn across them; then the pieces become
    provinces with empty names.
  - `FindProvinceAt` checks every province's box; a finer index can come
    with the renderer (step 3).

## Not done yet
Province names and attributes are edited through commands (steps 4, 7).
The app window shows nothing new yet (drawing on screen is step 4).

## What to try
Nothing changes in the app window yet. Open
`artifacts/visual-tests/provinces.html` after running `dotnet test`, or the
copy attached to the project thread: each colour is one province.
