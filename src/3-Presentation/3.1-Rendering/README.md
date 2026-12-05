# 3.1 Rendering

**What it does.** Drawing the map: viewport (pan, zoom), province fills and borders through Skia, level of detail, and picking (which province is under the cursor).

**What it may use / must not do.** May use: set 1. Must not change the map: it only reads it, and is told about edits through their report (`ProvinceChanges`).

**Why it is built this way.** Picking (`ProvincePicker`) and map-mode colouring (`IProvinceColouring`) each live behind one class, so a pixel copy for speed or a new map mode can be added later without changing the file format or the drawing code (decision 6). Shapes are prepared once and only edited provinces are rebuilt (`ProvinceShapes.Update`), so drawing stays fast on 10,000 provinces.

**What is here (step 3).** `MapView` (the control: drag to pan, wheel to zoom, hover), `MapPainter` (draws one picture: only visible provinces, borders 1 pixel wide), `Viewport` (pan and zoom arithmetic), `DetailLevels` (zoomed out, borders are simplified with an error under half a pixel), `BorderLines` (each border simplified once and shared by both neighbours, so no gaps), `ProvinceShapes`, `ProvincePicker`, `ProvinceColouring`. Step 7: `AttributeColouring` (the map mode of one user-created attribute; provinces without a value are grey; for a group family, one level at a time). Step 6b: `LoneLines` (lines that belong to no province, drawn in orange with a dot on each loose end, so they can be finished into provinces). Step 7b: `FeaturePainter` (rivers as blue lines and cities as small squares with their names, on top of the provinces; `MapView.ShowFeatures`). Step 10c: `ICityColouring` (CityColouring.cs): an attribute map mode also fills each city square with its value's colour.
 Step 10c: `INodeTool` (a tool that builds a line node by node: the map view passes it Enter and Backspace) and `MapView.CursorOnMap` (where the cursor is, in map units: paste goes there).
 Step 11: `MapPainter.PixelRatio` (an exported picture is a pretend screen enlarged; borders keep enough detail for the enlarged size) and `FeaturePainter.Paint(..., showNames)` (city names can be left out of an export).
 Step 13: `MapView.RightButtonTool` (a second tool for the right button: the eraser while drawing; the middle button still moves the view) and the Space bar held down (any drag moves the view, as in Inkscape).
