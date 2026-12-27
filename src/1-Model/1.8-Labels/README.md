# 1.8 Labels

**What it does.** Works out where the names of a map mode's values go on the map, Paradox style: the provinces that touch and share a value (or a group) form one region, and each region gets one label that follows its shape, written along a gentle curve and as large as the region allows (`MapLabeller`). It also holds how names and borders look (`MapLook`: font, colours, size, curve, which map modes show names, and whether province borders or only the borders between values are drawn), saved in the map file since format 1.10 (the project owner's choice, 6 December 2026). Since format 1.22 (0.39.0) the look also says whether the state panel is shown and which state and character attributes it lists (`ShowStatePanel`, `StatePanelAttributes`; the owner's choice, 7 December 2026: ticked in the panel, saved in the map).

**What it may use / must not do.** Uses 1.1 Geometry (positions, the provinces' rings) and 1.3 Attributes (`MapColour`). Must not draw anything or know about fonts: the screen (3.1) measures how wide a name is and gives that number in, then draws the letters along the path it gets back. It never changes the map.

**Why it is built this way.** Finding a good place for a name inside a twisted shape is a known cartography problem. The method here is a simple, robust one [established in principle, details are ours]: lay a grid over the region (`RegionGrid`), measure for each cell how far it is from the edge (a "distance transform"), take the region's long direction (its main axis, as in principal component analysis), follow the thickest part of the region along that axis, and fit a smooth curve (a parabola, by least squares) through it (`LabelPlacer`). The name is then as tall as the region is thick there, and as long as the thick part allows. Bigger labels win when two would overlap (`LabelSpacing`).

**Repeatable.** Plain arithmetic and square roots only (no sine or cosine), so Windows and macOS place labels at the same spots (rule 7 of CLAUDE.md).

**Order of map modes (format 1.21).** `MapLook.ModeOrder`: the user's own order of the map modes, by mode key, kept in the look so it is saved with the map (the project owner's choice); the window (3.3) applies it.

**Names of states (format 1.34, 0.79.0).** `MapLook.StateNames`: whether states, and their overlords in brackets under them, are written with their short or long names (`StateNameStyle`, subset 1.3).

**Substates (format 1.28, 0.50.0).** `SubstateLook` (in `MapLook.Substates`): whether the names of lower states are written over the colour of the state shown, which ones, and with which state attributes. `LabelLines`: names of several lines (a name, then its overlord in brackets, in the smallest letters, then its attributes), measured for `LabelPlacer`, then cut into one placed name per line.
