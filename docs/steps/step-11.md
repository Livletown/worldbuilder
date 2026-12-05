# Step 11 report: export the map as PNG or SVG (5 December 2026)

App version 0.13.0. No change of the file format (still 1.7): exporting
only reads the map.

## Decisions
| Question | Answer |
|---|---|
| What the export offers (the project owner, 5 December 2026, in words) | "For png, one picture. For svg, each date should be one layer, and attributes should be stocked in the file. This can be changed in the settings. Add settings for both." |
| My reading of it (told to the owner) | PNG: one picture of the map mode and date shown. SVG: one Inkscape layer per history date (the date shown is visible, the others hidden), each province's and city's attribute values stored as `data-...` fields. The Export window holds the settings for both. |
| Which map mode and date (my call) | The ones shown in the main window; the Export window says which. |
| Where the legend goes (my call) | Lower-left corner, as on screen. On a low picture it shows fewer lines so it always fits. |
| Remembering the settings (my call) | Until the app closes. Keeping them for good needs the app settings (subset 4.3), which nothing uses yet. |

## What was built
1. **Export subset** (3.4, `src/3-Presentation/3.4-Export`):
   - `ExportSettings`: format, width (200 to 10,000 pixels), whole map or
     a box, legend, rivers, cities, city names; for SVG, every date or one,
     values stored or not.
   - `ExportScene`: the map, the values at any date, the map mode's
     colours (the screen's own `DistinctColouring` / `AttributeColouring`)
     and legend (the model's `MapLegend`, cities counted as on screen).
   - `ExportLayout`: the picture's size; it is drawn as a pretend screen
     about 1,500 pixels wide, enlarged `Zoom` times, so borders, rivers,
     names and the legend keep their on-screen proportions. A very tall
     map narrows the picture instead of adding empty bands.
   - `LegendLayout`: where each legend piece goes, shared by PNG and SVG.
   - `PngMapPainter`: draws with the window's `MapPainter` and
     `FeaturePainter`, then the legend, and encodes a PNG.
   - `SvgMapWriter`, `SvgLayerWriter`, `SvgValueFields`, `SvgText`: each
     province outline, border and river is written once (in `<defs>`);
     each date's layer copies the outlines (`<use>`) with that date's
     colour and values, then the borders, rivers, cities and legend.
2. **Window** (3.3): the "Export..." button, `ExportDialog` (the settings),
   `ExportNames` (suggested name such as "Europe - Culture - Year 1066.png";
   no date for an SVG of every date; characters Windows refuses replaced),
   `IMapExport` (3.3 may not use 3.4, so it asks through this interface).
3. **Wiring** (4.1): `MapExportConnector` turns the window's choices into
   settings, has 3.4 make the bytes, and writes them with the safe writer
   of storage (a half-written picture never replaces an older one).
4. **Small changes in 3.1**: `MapPainter.PixelRatio` (enough border detail
   for an enlarged picture), `FeaturePainter.Paint(..., showNames)`.

## Speed and size (measured, Linux cloud machine, 5,000 provinces, 100 dates)
- PNG 4,000 pixels wide: about 1 second, 1.9 MB.
- SVG with 101 layers (starting values + 100 dates), values stored: about
  2 seconds, 68 MB. Without values, or with only the shown date, it is
  much smaller. The picture is made on the window's thread, so the window
  waits during that time; the message line says "Exporting...".

## Not done, known limits
- No batch export of every date or every map mode as separate PNG files.
- No title or caption other than the legend (which names the date).
- The settings are forgotten when the app closes.
- Lone lines (orange, unfinished) and the tracing image are never exported.
- The SVG legend is measured with the app's font (Inter); a viewer without
  Inter uses another font, so its columns can sit slightly differently.
- Inkscape may be slow with 100 layers of 5,000 provinces [inferred: not
  tested in Inkscape from here; the file was checked in a browser].

## Independent review
A separate session reviewed the change (14 findings). Fixed: the legend
could leave the top of a wide, flat picture (now fewer lines, never above
the margin, test added); the SVG left the picture's margin empty where the
PNG drew neighbours (both now draw what the picture shows,
`ExportLayout.VisibleArea`); a province's copy in a layer now carries its ID
and name beside its values, so a click in Inkscape shows whose values they
are; line breaks inside values are kept (`SvgText.EscapeAttribute`) and
half emoji dropped; the Export button can no longer close the app on an
error; field names keep accented and non-Latin letters ("data-région");
a very tall map no longer makes a huge mostly empty picture; named
constants for the smallest height and the window's width limits (a test
checks they match 3.4's); numbers in the legend written the same on every
computer; reserved Windows names (NUL, COM1...) and very long names
handled; an SVG of every date gets no date in its suggested name; a
comment says why shapes are prepared again for each export.

## Tests
New, in `tests/Presentation.Tests/ExportTests`: `SvgExportTests` (7: valid
XML, one layer per date and only the shown one visible, colours and values
per date, shapes and borders once, settings, legend counts, part on
screen, map without dates), `PngExportTests` (7), `ExportHelperTests` (8),
`ExportWindowTests` (3, with a pretend exporter), `ExportSpeedTests` (2).
Pictures in artifacts/visual-tests: `export.png`, `export.svg`,
`export-5000.png`, `export-window.png`. The full local suite passes.

## What to try in the app
1. Open a map with an attribute and a few dates; pick its map mode and a date.
2. Click "Export...", keep PNG, Export..., save: the picture matches the window.
3. Export again as SVG with "Every date as its own layer"; open it in
   Inkscape: the Layers panel (Ctrl+Shift+L) lists every date; show
   another one. Click a province and open the XML editor (Ctrl+Shift+X):
   its values at that date are there (`data-culture` and so on).
4. Try "Only the part on screen" after zooming in, and a width of 8,000.
