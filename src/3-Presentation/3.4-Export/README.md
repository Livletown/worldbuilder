# 3.4 Export

**What it does.** Pictures for use outside the app (step 11): a PNG (one picture of the shown map mode and date) or an SVG for Inkscape (one layer per history date, the shown one visible; each province's and city's attribute values stored as `data-...` fields).

**What it may use / must not do.** May use: set 1 and 3.1. Must not change the map, write files (the app host 4.1 writes them) or use the interface 3.3.

**Why it is built this way.** Export reuses the renderer's own painters and colourings and the model's legend, so an exported picture matches what is on screen. A picture is drawn on a pretend screen about 1,500 pixels wide and enlarged (`ExportLayout.Zoom`), so lines, names and the legend keep their on-screen proportions at any size. In an SVG, shapes never change over time, so each outline, border and river is written once and every date's layer only copies it with that date's colour and values: 5,000 provinces and 101 layers with values stored make about 70 MB.

**What is here.** `ExportSettings` (format, width, area, extras, SVG options), `ExportScene` (map, values at a date, colouring, legend), `ExportLayout` (size and position), `LegendLayout` (where each legend piece goes, shared by both formats), `PngMapPainter`, `SvgMapWriter` + `SvgLayerWriter` + `SvgValueFields` + `SvgText` (safe numbers and words). 0.19.0: the map's look (`ExportScene.Look`): the PNG draws the names and borders as the screen does; the SVG (`SvgNameWriter`) writes the borders between values per layer and each name as real text along a path (`textPath`), so it stays editable in Inkscape. 0.20.1: provinces in several larger groups are striped in both formats, as on screen (`SvgStripes`: one SVG pattern per mix of colours).

0.50.0: `ExportScene.SubstatesAt` gives the names of substates to write, as on screen, in both formats.

Cartography (format 1.31): a picture shows the layer when the screen does. PNG: the screen's own painter. SVG: `SvgCartographyWriter.cs` (paper, sea, land, frame) and `SvgCartographyOver.cs` (drawings and texts), following that painter step by step; the fonts are inside the file.

Old maps on parchment (0.80.0): `CartographerPicture` copies the scene with the Cartography layer on, a suitable look, a title and a decorated sea, so both formats draw it with the code of that layer; the map is not changed. Its size is planned in advance (`SheetPlan`, 1.15), so that a part of the map can have its own frame. `AgedEdges` browns the corners, `PictureTitle` is drawn last, over everything, and `LandGrid` says quickly where the sea is.

The legend: `LegendLayout` (where each of the `LegendPieces` goes), `LegendStyle` (0.67.0: a white card, or old paper and lettering inside the frame when the picture shows the Cartography layer), drawn by `LegendPainter` (PNG) and `SvgLegendWriter` (SVG). The user's own symbol pictures (`ExportScene.OwnPictures`) are written once in an SVG file and copied.

Conquests (0.107.0): with `ExportScene.Conquests`, a picture shows that comparison instead of the map mode, for one date alone; `SvgFrontWriter` writes its fronts and arrows as a group of their own.
