# Report: version 0.45.0, a second map mode to look at while painting (8 December 2026)

The project owner's request: "Add the possibility to have two map modes at
the same time. The goal is to paint some attributes while looking at other
attributes that are already fixed." Of four ways offered (borders and names
on top, stripes, a see-through blend, a second small map), he chose two:
borders and names on top, and a see-through blend. No file format change.

## What was built
- Status bar, after "Map mode": **Also show** (a list: "(nothing)", then
  every map mode, whatever tag is chosen), **Borders and names** (on by
  default) and **See-through** (a slider, 0 to 100; 0 = no blend).
- `src/3-Presentation/3.1-Rendering/MapPainterReference.cs`: the drawing.
  - Borders between the second mode's different values, purple and dashed
    on a light edge, on top of everything else; coasts are left out.
  - The names of the second mode's regions, smaller (60 %), in italics and
    purple, drawn under the shown mode's names.
  - The blend: the second mode's colour mixed into each province's fill
    at the slider's strength (plain arithmetic, `MapPainter.Mix`); striped
    provinces get it laid over their stripes, under the border.
- `src/3-Presentation/3.3-Interface/MainWindowReferenceMode.cs`: the
  controls; the hovered province's value in the second mode is added to the
  status line ("also: Terrain: Hills").
- Review (a separate session): 8 findings; fixed: the slider no longer
  remakes the second mode (its names were placed again at every step),
  brushes are forgotten when the strength changes, the blend is mixed in
  code so seam outlines match the mixed colour, names get a white outline,
  controls wired in one place, a long line split. Written down: no "also:"
  value for function modes. `MapPainter.cs` stays slightly over 300 lines
  (it was 317 before).
- Tests: `RenderingTests/ReferenceModeDrawingTests.cs` (borders only between
  different values, blend strength, names placed; picture
  `artifacts/visual-tests/second-map-mode.png`) and
  `InterfaceTests/ReferenceModeTests.cs` (the list, check box, slider, an
  undone attribute and a new map fall back to "(nothing)").

## Why (choices made without asking, inferred)
- Not saved in the map file: it is a way of looking while working, like the
  zoom. A new or opened map starts with "(nothing)".
- Purple dashes, so the second mode's borders are never mistaken for the
  shown mode's own value borders (solid, the look's colour).
- Exports (SVG/PNG) show only the shown map mode, as before.

## Not done
- No key to switch the second mode; only the list.
- Names of both modes can overlap when both are written in the same area.
- The relations map mode as a second mode is drawn with no state chosen.
- The status line gives no "also:" value for the rulers, holders and
  relations modes.

## What to try
Paint cultures with the Paint tool while "Also show" is set to a terrain
attribute: the terrain borders and names stay visible; move "See-through"
to about 30 to tint each province with its terrain colour as well.
