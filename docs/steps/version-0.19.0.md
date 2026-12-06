# Report: version 0.19.0, names of regions on the map, borders between values (6 December 2026)

The project owner's request: "see the name of attributes on the map when
toggled on (in View), beautiful and customisable", like a Crusader Kings
religion map (large names that follow each area's shape), and "the
possibility to not see borders of provinces but only the border of the
group/attribute". The other requests of the same message (Ctrl+Z for the
background image, painting numbers, overlapping groups, freezing routes,
icons, brushes) are handled elsewhere.
**File format 1.10** (the owner chose, on a decision card, to save the look
in the map file, so friends and exported pictures see the same map).

## 1. Where names go (new subset 1.8 Labels)
- A **region** is a set of touching provinces with the same value in the
  shown map mode (`RegionFinder`, union-find). Two separate areas of one
  value are two regions, each named, as on Paradox maps.
- **Placement** (`RegionGrid`, `LabelPlacer`, `LabelMath`): a grid over the
  region (16 cells across for one province, up to 80 for large regions),
  each cell's distance to the edge (chamfer distance transform), the
  region's long direction (weighted principal axis, square roots only),
  the longest run of thick enough slices along it, and a parabola fitted
  through their middles (weighted least squares), bent at most 12 % of the
  name's length. The name is as tall as the region is thick there (1.5
  times the distance to the edge) and as long as the run allows.
  Round regions get a level name; tall ones read upwards.
- **Overlaps** (`LabelSpacing`): a name that would overlap a larger one is
  dropped (for example an enclave's name inside a big region's name).
- **Repeatable**: plain arithmetic and square roots, no sine or cosine.

## 2. How it looks (`MapLook`, saved as "look", format 1.10)
- Names: on or off; font (any font of the computer, book fonts offered
  first); bold, italic, capitals; curved, straight or level; size (1 =
  as large as fits, default 0.9); letter spacing; names smaller than N
  pixels on screen are hidden (zoom in to see them); colour and opacity;
  an outline round the letters (keeps names readable on any colour); the
  map modes that show names (all by default).
- Borders: every province border (as before), faint province borders with
  strong borders between values, or only borders between values (and
  coasts); colour and width of the borders between values. Provinces
  without a value count as one value (the sea stays one area).
- **Larger group borders** (the owner's addition during the work): a tick
  box "Thicker borders for larger groups". In a group level's map mode
  (for example counties), a border between provinces whose groups differ
  one level up (duchies) is drawn twice as wide as a border between values,
  two levels up (kingdoms) three times, and so on (`LargerGroupsApart`,
  `MapPainter.LargerGroupLines`; also in PNG and SVG; file field
  `largerGroupBorders`). Picture: `larger-group-borders-0.19.0.png`.
- Kinds that get names: categories and groups (each level of a family),
  and the Provinces map mode (each province's own name). Numbers, text and
  yes/no have no names but do have borders between values.
- Not an undo step (like the background image): it changes how the map is
  shown, not what is on it; a change marks the map as unsaved.
- **File**: the optional top-level `look`, written only when it differs
  from the default look (a map whose look was never changed is saved as
  before). Unknown fields inside it, and unknown words for `shape` and
  `borders`, are kept for newer app versions. A 1.9 app keeps the whole
  field as an unknown field. Stored file `format-1.10.map.json` added;
  `docs/file-format.md` section 2.12.

## 3. On screen and in exports (subsets 3.1, 3.3, 3.4)
- **View menu**: "Show names on the map" (key **K**; N was already Draw
  straight), "Borders" (the three choices, ticked), "Names and borders
  look..." (`LookWindow`: every setting, each change shown at once,
  "Default look" button).
- **Drawing** (`NameLabels`, `LabelLetters`, `LabelPath`): each letter is a
  shape turned along the curve, outlined then filled. Names are kept in map
  units and made again only when the provinces, the values (an edit, an
  undo, another date), the map mode or the look change.
- **Speed** (established by `NameLabelsSpeedTests`, this computer): making
  the names of the 5,000-province demo map takes about 1 to 2 seconds in
  the Provinces mode (5,000 names, the worst case) and well under a second
  with ten large regions. While names are shown, they are made again after
  each edit (see "Not done").
- **PNG export** draws names and borders exactly as the screen.
- **SVG export** writes the borders between values per date layer, and each
  name as real text along an invisible path (`<textPath>`), so it can be
  retyped or restyled in Inkscape. Inkscape uses the font of the computer
  that opens the file, so letter widths may differ slightly [inferred].

## 4. Not done, known limits
- Names are made again in full after every edit while they are shown: on a
  5,000-province map in the Provinces mode this adds about a second per
  edit [measured in tests, not in the app]. Switching names off (K) removes
  the cost. Remaking only the touched regions is possible later.
- Letters placed one by one lose kerning (pair adjustments like "AV").
- A missing font silently falls back to the computer's usual font.
- The list of map modes in the look window is the one at the moment the
  window opened (close and reopen it after adding an attribute).
- Names do not avoid cities and rivers; they are drawn on top of them.
- In an SVG, text sits on the path's middle by the font's em box
  ("dominant-baseline: central"), not the capitals' middle as on screen,
  and some programs add letter spacing after the last letter too: names
  may sit a little off from the PNG [inferred].
- A region only two slices long gets a level name even with "Straight".

## 5. What to try in the app
1. Open a map with a category or a group family, pick its map mode, press
   **K**: each area gets its name.
2. View > Borders > "Only borders between values": provinces of one value
   melt into one area.
3. View > Names and borders look...: try another font, "Italic", a smaller
   size, another colour; untick a map mode to keep it without names.
4. Save, reopen: the look comes back. Export a PNG and an SVG: same names.

## 6. Tests and review
Independent review (a separate session): 12 findings. Fixed: the look
window was rebuilt at every slider tick (compared looks by reference);
overlaps were checked before the size factor; "Default look" dropped a
newer app's settings; names were placed again when only a colour or the
opacity changed; the window's map-mode list did not follow new attributes;
blank names took part in overlaps; LabelPlacer.cs split (LabelPlacerSlices.cs);
comments. Written down above: SVG text alignment, two-slice regions. Not
confirmed: a possible pale fringe of the outline through letters at
opacity below 1 (not seen in the test pictures).

New tests: `LabelPlacementTests` (Model: grid, holes, axis, fitting,
rectangles, arch, regions, labeller, spacing, look ranges), `LookFileTests`
and `OldFileTests` 1.10 (Storage), `NameLabelsTests`, `NameLabelsSpeedTests`,
`LookWindowTests`, `NameExportTests` (Presentation). Pictures in
`artifacts/visual-tests/`: `names-on-the-map.png`, `names-on-the-map-faint.png`,
`names-on-the-map.svg`, `names-window-0.19.0.png`, `look-window-0.19.0.png`, `larger-group-borders-0.19.0.png`,
`export-names-0.19.0.png`.
