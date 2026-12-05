# 1.6 Splitting

**What it does.** The "split into provinces" tool of step 10d: one province is cut into several new ones. A grid is laid over the province; centres grow at once until they meet ("Grow from centres"), or the land is halved again and again ("Straight cuts"). The grid borders are traced into lines, pulled onto rivers where they run along one, and drawn on the map as styled borders by ONE command (`SplitProvinceCommand`), so one Undo takes back the whole split.

**What it may use / must not do.** Uses the rest of set 1 (geometry, styles, attributes, time, and the map document for the command). Must not know about screens or files. It never changes the outline of the split province, and never touches its neighbours.

**Why it is built this way.** The project owner chose the method, its settings and their defaults in the slider gallery (project files `specs/split-tool-spec.md` and `visuals/split-provinces-gallery.html`, 5 December 2026). A grid makes every rule simple and safe: each new province is a set of cells, one piece by construction, and its borders are exact grid lines before they are styled. The plan (`SplitPlanner`) is worked out first, without touching the map, so the window can show a preview and redo it with a new random draw ("Re-roll") before anything changes.

**Why a subset of its own, numbered 1.6.** The splitting code is long (about ten files), and its command implements `IMapCommand` of 1.5, so it must come after 1.5. MapEditor (1.5) runs it without knowing it, through that interface.

**Repeatable.** Like the terrain styles (rule 7 of CLAUDE.md), it uses only plain arithmetic (`SplitMath.cs`, `PlainMath` of 1.2) and the repeatable random numbers of 1.2 (`SeededRandom`), so the same settings give the same split on Windows and macOS.
