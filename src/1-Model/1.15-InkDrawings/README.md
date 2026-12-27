# 1.15 Ink drawings

**What it does.** How the Cartography layer looks, as ink strokes (`InkStroke`: points, line width, fill): mountains, trees, houses, ships, beasts, ornaments (one file per family, listed in `SymbolDrawings`), coasts, lines, the frame and the open sea. `LandOutline` finds the coasts from the provinces. `CartographySheet` puts everything together and remembers it, so that one more tree does not search the coasts again. `SheetPlan` gives an exported picture a sheet of a chosen size.

**What it may use / must not do.** May use 1.1, 1.2, 1.14 and, only to read cities and rivers, 1.5. Paints nothing itself and changes nothing.

**Why it is built this way.** The screen, the PNG picture and the SVG file must show the same drawing: they all read these strokes. Drawings are made by code (no pictures inside the app), so they stay sharp at any size, take the colours of the look, and each kind has 12 slightly different drawings, as if drawn by hand. To add a symbol: write its drawing, add it to `SymbolDrawings` and to `SymbolKind` (1.14). An ID already used in map files is never changed.

**Sources.** Looked at before drawing: Speed, "The Kingdome of China" (1626) and Homann, "Amplissimae regionis Mississipi" (about 1720), both Smithsonian Open Access; C. Delano Smith, "Signs on Printed Topographical Maps, ca. 1470 to ca. 1640" (The History of Cartography, volume 3).

**Sources of the medieval style** (`Medieval*Drawings.cs`). First drawn from WRITTEN descriptions only: "Majorcan cartographic school" and "Hereford Mappa Mundi" (Wikipedia); T. Campbell, notes on the colours of portolan charts (maphistory.info: eight main winds black or brown, half winds green, quarter winds red); Proceedings of the ICA 1, 69 (2018), on the Catalan Atlas; N. Millea on the Gough Map (2007). The painted maps themselves could not be opened, so those shapes are our own. In 0.69.0 real printed pictures were looked at, in the open collection of the Metropolitan Museum of Art (numbers 355761, 338301, 338312, 338300 and 466202): they confirm the mountains as heaps of rounded scales and the fronts of towers, and gave `MedievalWoodcutDrawings.cs`.
