# Step 2a report: border graph, part 1 (4 December 2026)

## What was built
All in subset 1.1 Geometry (`src/1-Model/1.1-Geometry/`):
- **`BorderGraph`**: a changeable network of junction points and borders.
  It can be built from an opened map's points and borders.
- **`AddLine(line, snapDistance)`**: adds a drawn line. Where it crosses or
  touches a border, both are cut and a junction is placed; anything closer
  than the snap distance becomes one junction; a line traced over an
  existing border is not doubled; a line drawn back to its start becomes a
  loop (an island coast). The algorithm, in 5 steps, is described at the
  top of `LineAdder.cs`. It returns a report (`AddLineResult`) of the
  borders and points added, changed and removed.
- **`FindSnapTarget(position, snapDistance)`**: what a click would snap to
  (a junction, a place on a border, or nothing), for the drawing tools.
- Helpers: `SegmentMath` (distance, closest point, crossing, plain
  arithmetic only), `BoundingBox`, `GeometricOrder`, `ChangeTracker`.
- **Visual test page**: every test run writes
  `artifacts/visual-tests/border-graph.html` (11 drawn examples).
- **Tests:** 76 new (169 in total): geometry basics, crossings, snapping,
  invalid input, random and very dense drawings with a full check of the
  network after every line, repeatability, and a speed check on a map of
  10,224 borders. Version 0.0.3.

## Why it was built this way
- Rounding is the main risk (design document, section 3). Every crossing
  is matched to a junction with the snap distance as tolerance, so two
  slightly different computations of one crossing end at one junction.
- Snapping can bend a border slightly and make it cross another one. After
  each line, the changed borders are checked and cut again if needed. If
  that does not settle after 10 rounds, the whole line is undone and
  reported as refused: the network is never left broken.
- Choices between equal options are made by position, never by the random
  IDs, so the same drawing always gives the same network.

## Independent review
A separate session reported 8 findings, all handled:
- Fixed: dense drawings could leave two borders crossing without a junction
  (now repaired, or the line is refused and undone); results depended on
  random IDs (now by position); a 300-point line across a 10,000-border map
  took 31 s (now about 1 s, by testing each segment against nearby borders
  only); a line doubling back on itself lost its far part (now kept);
  `FindSnapTarget` checked every point (now a rectangle test first); files
  too long and delegates hard to read (split into smaller files, plain
  classes); missing tests (added).
- Written down, not fixed:
  - In extremely dense drawings (random lines of 30 points in a tiny
    square) about 1 line in 20 is refused; in 1,440 random test lines of
    ordinary density none was. The drawing tools (step 4) should say
    "could not add this line, try zooming in".
  - A line leaving a junction at a very narrow angle (under about 45
    degrees) to an existing border follows it for up to about 2 snap
    distances before branching off.
  - A border that was cut and joined back keeps the cut position as an
    extra bend (same shape, one more point).
  - A map that is already broken when opened (borders crossing without a
    junction) makes `AddLine` slow and likely refused near the broken spot.
    Checking opened maps is part of step 2b.
  - `LineAdder.cs` is 322 lines, a little over the 300 guideline.

## Not done yet (step 2b)
Provinces: finding the closed areas between borders, keeping province rings
up to date when borders are cut, splitting and merging provinces.

## What to try
Nothing changes in the app window yet. Open
`artifacts/visual-tests/border-graph.html` after running `dotnet test`, or
the copy attached to the project thread: grey dashed lines are what was
drawn, coloured lines the resulting borders, numbers the junction degrees.
