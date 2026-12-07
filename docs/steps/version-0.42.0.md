# Report: version 0.42.0, mirror, stretch and a turned background image (7 December 2026)

The project owner's request: "Add the possibility to mirror a selection,
the possibility to resize not-proportionally a selection (same for
background image), and the possibility to rotate background image".
File format 1.23 (one new optional field, older apps keep it).

## What was built
- **Model** (subset 1.5):
  - `ShapeTransform` has its own factor across (`ScaleX`) and down
    (`ScaleY`): a stretch; a negative factor mirrors
    (`ShapeTransform.Mirror`). The old one-factor constructor still works.
  - `TransformProvincesCommand` names its step "Mirror", "Stretch",
    "Resize", "Rotate" or "Move provinces". Styles are generated again
    only when the size changes (a mirror keeps the details).
  - `BackgroundImage.AngleDegrees`: the turn round the centre of the
    image's box (`Area` stays the box before the turn).
- **Storage** (subset 2.1): `BackgroundAnglesJson.cs`, the top-level
  field `"backgroundAngles": { "file name": degrees }`, written only when
  an image is turned. Format 1.23; old-version test file
  `format-1.23.map.json`.
- **Screen** (subset 3.2, 3.3):
  - Scale and rotate tool: a smaller square in the middle of each side
    stretches the selection one way; a corner with Shift stretches
    freely; corners alone keep proportions, as before. Buttons
    "Mirror ↔" and "Mirror ↕" in the bar of Select / move and Scale and
    rotate (`TransformToolApply.cs`, `EditingSession.MirrorSelected`).
  - Move image tool: side squares stretch the picture one way (the
    opposite side stays), Shift + corner stretches freely, a round handle
    above turns it (Shift: steps of 15 degrees). A turned picture is
    resized along its own sides (`BackgroundFrame.cs`). Steps "Move
    image" and "Turn image" are undoable. `MapPainter` draws the turn.

## Choices (inferred, the owner asked to work without questions)
- The turn is saved in a NEW top-level field, not as "angle" inside
  "background": apps since format 1.1 refuse unknown fields there, so that
  would have needed a major version (every older app refusing the file).
  An older app shows the image unturned and keeps the angles.
- Angles are keyed by the image's file name, so an older app reordering
  or removing images does not give an angle to the wrong image.
- Corners keep proportions unless Shift is held (no accidental squash);
  stretching one way uses side squares, as in Inkscape.
- The selection's side squares stretch round its centre (as its corners
  always did); the picture's side squares keep the opposite side still.
- The mirror works on provinces only (as the Scale and rotate tool);
  rivers, cities and lone lines are not mirrored with them.

## Tests
- `Model.Tests/EditingTests/MirrorAndStretchTests.cs` (5): mirror and
  stretch arithmetic, an L-shaped province mirrored (one province, same
  area, foot on the other side), a stretched square, a mirrored fjord
  coast keeps its recipe.
- `Storage.Tests/BackgroundAngleTests.cs` (5): no field when unturned,
  round trip, angles follow the copies beside the map, wrong angle
  refused with its place, angles brought into -180 to 180.
- `OldFileTests.cs`: the 1.23 file's angles (a name of no image ignored).
- `EditingToolsV3Tests.cs`: side square and Shift corner; Mirror buttons.
- `QuickEraseAndImageTests.cs`: picture stretched one way and turned with
  undo; a turned picture resized keeps its opposite corner.

## Review
An independent review found 10 points: 9 fixed (frame doc example,
assignment inside a condition, view fitted to a turned picture on
opening, refusal names, half turn named "Rotate", header wording, two
doc precisions, side square difference written down). Not fixed, written
down as a known limit (`TransformToolApply.cs`): a fjords coast that was
mirrored has its land on the other side of its route, so a later resize
with "Regenerate styles" may put its inlets on the sea side ("Give the
Draw tool's style" fixes it). The same limit already existed for borders
running the other way round (`PlacedRecipes.cs`).

## Not done
- Mirroring rivers, cities and lone lines with the selection.
- A mirrored background image (not asked).
- Typing an exact angle or size (only by dragging; Shift gives 15 degrees).

## What to try in the app
Select a few provinces, press "Mirror ↔", then Ctrl+Z. Scale and rotate
tool: drag a side square; drag a corner with Shift. Move image tool: drag
the round handle above the picture (with Shift to straighten it), drag a
side square, save, reopen.
