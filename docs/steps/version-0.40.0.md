# Report: version 0.40.0, family tree in dark mode, and its zoom (7 December 2026)

The project owner's report: in the family tree, with Windows in dark mode,
only empty white rectangles were visible. And his request: "allow the
possibility to zoom out more in family trees". No file format change.

## What was built
- **Dark mode fix** (established, seen on his screenshot): the boxes of the
  family tree and of the house view are always white, but their text took
  the theme's colour, which is white in dark mode. The text is now always
  dark (`LegendBox.TextColour`, as the legend and state panel already do),
  in `FamilyTreeDrawing.cs` and `LineageTreeDrawing.cs`. The lines are a
  middle grey (was dark grey, hard to see on black), and the purple lines
  of the house view are a little lighter, for the same reason.
- **Other windows checked**: the texts that say what is wrong (name already
  used, unreadable date...) were dark red, hard to read on the black window
  of dark mode. They now have the class `problem` (13 places), styled in
  `App.axaml` with a red per theme: deep red (#B00020) on light, soft red
  (#FF8A80) on dark. The splash screen, legend and state panel already used
  fixed colours on their own light backgrounds, so they were fine. The
  border style preview is black on white on purpose (a picture of a map).
- **Zoom** (`FamilyTreeWindowZoom.cs`, a new part of the family tree
  window): "−" and "+" buttons with the percentage between them, "Fit" (the
  whole tree in the window), and Ctrl (Cmd on a Mac) + mouse wheel. Steps
  from 10 % to 200 %. The zoom stays when another person or lineage is
  clicked, and works in the house view too.
- The hint "Show a history date..." is now on its own line under the
  buttons, so the longer button row never cuts it off.

## Tests
`FamilyTreeLookTests.cs`: in dark mode, every text in the boxes of the tree
and of the house view is dark; the "problem" red differs per theme; zoom
steps, Fit, "−", and the zoom kept after a click and in the house view.
A picture `family-tree-dark-mode.png` is saved with the visual tests.
All 1,509 tests pass locally.

## Review
An independent review found no blocking bug. Fixed: fast wheel or touchpad
zooming drifted the view (the next zoom now starts from the point about to
be shown) and a touchpad could jump many steps at once (small movements are
now added up to whole notches); comments. Not fixed (cosmetic): "Fit"
measures the window while scroll bars are showing, so it can choose one
step smaller than needed.

## Not done
- No Ctrl + plus / minus keys and no pinch-to-zoom.

## What to try in the app
Open Map > Family tree... with Windows in dark mode: names should be
readable. Press "−" several times or "Fit", or hold Ctrl and turn the wheel.
