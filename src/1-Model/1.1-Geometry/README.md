# 1.1 Geometry

**What it does.** The shapes: points, borders and provinces stored as a shared-border graph (each border once, used by both neighbouring provinces). Graph operations (add a line, intersections, snapping, closed-region detection, split, merge), a spatial index, and border simplification for zoomed-out views.

**What it may use / must not do.** Uses nothing. Must not know about styles, attributes, dates, files or screens.

**Why it is built this way.** Shared borders mean no gaps or overlaps between provinces and exact SVG export (design doc, decision 6). Rounding errors in line intersection are the main risk of the whole project, so this folder gets the most tests.

**What is here now (step 1).** The building blocks only: `Position`, `MapPoint` (junctions), `Border` (a line between two junctions, stored once), `Province` with its rings of `BorderStep`s, `StableIds` (random IDs for merging maps later) and `ExtraFields` (data from newer app versions, kept unchanged). Graph operations arrive in steps 2a and 2b.
