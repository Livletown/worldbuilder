# 1.14 Cartography

**What it does.** The content of the Cartography layer (format 1.31), the drawings in old-map style laid over the map: `Drawing` (a symbol, a line or a text), `SymbolKind` and `LineKind` (what can be drawn), `CartographyLook` (paper, ink, coasts, sea, frame, shown or not), and `CartographyBook` (all of it). `SymbolScatter` spreads many symbols for the brush and Fill; `MapDecorator` decorates a whole map at once.

**What it may use / must not do.** May use 1.1 (positions, new IDs, `ExtraFields`) and 1.2 (repeatable random numbers and smooth noise). Knows nothing about provinces, their values or the screen. Never changed in place: every change gives a new book, so undo keeps the old one (the command is `ChangeDrawingsCommand`, subset 1.5).

**Why it is built this way.** The project owner asked (26 December 2026) for ANOTHER layer, which never disturbs the "statistical" map: a drawn town is not a city of the map, belongs to no province and has no value. How a symbol looks is in subset 1.15, so new drawings never change map files. An unknown kind of symbol, written by a newer app, is kept and not drawn.

**Since format 1.32.** `MedievalSymbols` (a second style, after maps of about 1300 to 1500; the one offered first since 0.69.0), `LineKind.Pen` with `PenColour` (exactly what the hand drew), and `OwnPicture` (the user's own PNG or JPEG as a symbol: the drawing only names the file, kept with the map like a portrait).
