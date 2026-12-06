# Report: version 0.20.1, stripes in exported pictures (6 December 2026)

The project owner's request after 0.20.0: exported pictures must show the
stripes of provinces that lie in several larger groups (overlapping
families, format 1.11), as the screen does. No file format change.

## What was built
- **SVG** (`src/3-Presentation/3.4-Export/SvgStripes.cs`, used by
  `SvgLayerWriter.cs`): a striped province is filled with an SVG
  `<pattern>` of its colours (one pattern per mix of colours, per layer, so
  thousands of striped provinces share a few patterns). The province stays
  one shape with its `data-*` values, so it is still easy to edit in
  Inkscape. Stripes are as wide as on screen (8 pixels of the export's
  pretend screen) and go the same way.
- **PNG**: it already used the screen painter, so it was striped; it now
  gets the fix below too.
- **Screen and PNG fix** (`MapPainterStripes.cs`): the bands were not equally
  wide (lines were placed one stripe apart along x, which is closer than one
  stripe across), so the first colour looked thin. Each band is now exactly
  one stripe wide, and lines run past the province so no little triangles
  of the first colour show at its edges.

## Tests and review
`StripeExportTests` (one shared pattern in the SVG for 12 striped
provinces; both colours in the PNG). Pictures written by the tests:
`artifacts/visual-tests/export-stripes-0.20.1.png` and `.svg`; they were
compared side by side and match. A separate review found no bug in the
export; its drawing and readability points are applied (lines past the
edges, first colour as the tile background against hairlines, names).

## What to try in the app
Make a family with "groups may overlap", put an area in two regions,
export the region map mode as SVG and PNG, and open the SVG in Inkscape.
