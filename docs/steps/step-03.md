# Step 3 report: map renderer (4 December 2026)

## What was built
- **1.1 Geometry** (`src/1-Model/1.1-Geometry/`):
  - `LineSimplifier`: fewer positions for zoomed-out views (Douglas-Peucker,
    1973), every dropped position within a tolerance; closed lines keep at
    least 3 corners. Plain arithmetic.
  - `GridIndex`: a spatial index (square cells) that finds the shapes whose
    box is near a position or inside a box.
- **3.1 Rendering** (`src/3-Presentation/3.1-Rendering/`):
  - `MapView`: the map control. Drag to pan, mouse wheel to zoom round the
    cursor, the province under the cursor gets a thick outline.
  - `MapLayers`: the map and the highlight are two stacked sheets; the map
    sheet is kept as a ready-made picture, so moving the cursor only redraws
    the highlight.
  - `MapPainter`: draws only the provinces in view, borders 1 pixel wide.
  - `Viewport` (pan and zoom arithmetic), `DetailLevels` (borders simplified
    with an error under half a pixel; at most 3 levels kept per shape).
  - `BorderLines`: each border simplified once and used by both neighbours,
    so no gap opens between provinces at any zoom.
  - `ProvinceShapes`: provinces prepared once; after an edit, `Update` reads
    the edit's report and rebuilds only the provinces named, plus every
    province using a changed border.
  - `ProvincePicker` (which province is under the cursor) and
    `IProvinceColouring` / `DistinctColouring` (each province a soft colour
    from its ID). Each is one class, so a pixel copy for picking or a new
    map mode can be added later without touching the rest (decision 6).
- **3.3 Interface**: the window shows a made-up map of 5,000 provinces
  (`DemoMap`, built in the background) and names the province under the cursor.
- **Tests:** 36 new (255 in total): pan and zoom arithmetic, simplification
  error, the spatial index against a plain check, picking against the
  model, partial rebuild equal to a full rebuild after 25 random splits,
  islands and merges (shapes at 4 levels compared), real Skia pixels (each
  province shows its colour, borders drawn, edits appear, the window shows
  the map), and the speed test below. Test-only package added:
  Avalonia.Skia 12.2.1 (MIT). Version 0.0.5.

## Speed (benchmark asked by the design document)
Measured in the cloud test machine, Skia drawing on the processor, picture
1600 x 1000 pixels (established for that machine; a laptop with a graphics
card is likely faster for drawing, inferred, not measured):

| | 5,000 provinces | 10,000 provinces |
|---|---|---|
| Build and check the map (model) | 560 ms | 810 ms |
| Prepare all shapes (renderer) | 40 ms | 180 ms |
| Whole map in view, one picture | 65-105 ms | 64 ms |
| Zoomed in (about 130-300 in view), one picture | 15-21 ms | 15 ms |
| 10,000 picks | 21-28 ms | 21 ms |
| Renderer update after an edit | 0.1-1 ms | 0.1 ms |

Reading: zoomed in, a picture takes 15-20 ms, about 50-60 pictures per
second (smooth). With the whole map in view, panning is about 10-15
pictures per second on the processor (inferred). The model's own edit
(about 130-185 ms at 10,000 provinces, step 2b) is still the slow part of
an edit, not the renderer.

## CI note
The first macOS run failed by 28 ms on an older speed test (a long line on
a large map, limit 5 s): the new renderer speed test ran at the same time
in another test program. Speed tests now take a shared lock
(`tests/Shared/SpeedTestLock.cs`) so they never run together; no limit
was loosened. A second failure on macOS came from the pixel byte order
(red-green-blue there, blue-green-red on Windows); the tests now read it.

## Why it was built this way
- Shapes are kept in map units and moved by one transform, so panning and
  zooming never rebuild them.
- Zoom is limited to 1,000 pixels per map unit: the graphics library uses
  single-precision numbers, and the review measured borders drifting by
  about 2 pixels at 10,000.

## Independent review
A separate session found no correctness bug (it also checked shapes at
cached levels after 60 random edits). Its 9 findings:
- Fixed: hover redrew the whole map (now a separate highlight sheet over a
  cached map picture); every zoom level ever visited was kept (now 3 per
  shape, and a level that removes nothing shares the full line); zoom limit
  too high for single precision (1e4 to 1e3); highlight not updated after a
  drag, zoom or edit (picked again); one file over 300 lines (split); a
  misleading comment; tests did not compare simplified shapes after edits
  (added); a demo-map error would leave "Preparing..." forever (now shown).
- Written down, not fixed: each picture builds and sorts the list of visible
  provinces (about 2 ms at 10,000). Shared borders are stroked twice (once
  per neighbour); drawing each border once is possible later if needed.

## Not done yet
- Drawing tools, selection and undo (step 4); map modes (step 8); names on
  the map; files are not opened in the window yet (step 6).
- Panning with the whole 10,000-province map in view may feel less smooth
  than zoomed in; a pre-drawn picture of the whole map could fix it if
  the project owner finds it slow.

## What to try
Install 0.0.5 once released. The window shows a demo map of 5,000
provinces. Drag to move it, use the mouse wheel or two fingers to zoom,
and move the cursor over provinces: each is outlined and its name appears
at the bottom. Worth checking: is dragging smooth, zoomed out and zoomed in?
