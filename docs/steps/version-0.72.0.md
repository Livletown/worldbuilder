# Report: version 0.72.0, family trees that grow (27 December 2026)

The project owner's requests: "family trees are hard to navigate"; a
double-click shows the character sheet; the tree expands instead of changing;
the mouse wheel moves and zooms; the dynasty is seen without opening the
"Family" part. No change of the map file format.

## What was built
- **A tree that grows.** "+" on a person shows their other relatives, "−" hides
  those reached through them. The person clicked keeps their place on the
  screen. "Go to..." and "Family tree..." of the Characters window add the
  person and the relatives in between; without a family tie a new tree starts.
  "Start from here" is the deliberate way to a new tree, "Back" undoes each step.
- **Clicks.** One selects (stronger frame and lines), two open the character sheet.
- **Mouse.** The wheel zooms round the mouse, as on the map (before: Ctrl +
  wheel). Dragging with the wheel button or the right button, or from an empty
  place, moves the view. The same in the tree of dynasties.
- **Lines.** Each family has its own height for its lines, so that two families
  never share one. A marriage passes over the boxes in between.
- **Characters window.** The dynasty is at the top of the part "Person".

## Where
- Model, 1.9: `FamilyTreeGrowth.cs`, `GrownTree.cs`, `DirectRelatives.cs`,
  `TreeGrower*.cs`, `FamilyTreeLanes.cs`.
- Interface, 3.3: `FamilyTreeWindowGrowth.cs`, `FamilyTreeWindowMove.cs`,
  `FamilyTreeDrawing.cs`, `FamilyTreeDrawingLines.cs`.

## Why this way
- The steps are kept, not the list of people shown: a child added in the
  Characters window appears by itself when their parent was opened.
- A row never changes its order when the tree grows (inferred: this keeps one's
  bearings). The price: in families married many times among themselves, some
  lines cross.
- The other parent of a child counts as a relative, married or not.

## Not done
- The tree of dynasties still redraws around the dynasty clicked, and a
  double-click there opens nothing.
- The tree opened is forgotten when its window is closed.
- A tree holds 1,000 people; each click takes longer as it grows. Measured for
  the placing alone: 0.04 s after 50 clicks (146 people), 0.3 s after 150 (410).
- Each person has one box. When an uncle marries his niece, her father, his
  brother, stands in her row, and their line looks like that of a sister.

## What to try
World > Family tree..., click the + of a wife, then her -. Double-click someone.
Turn the wheel, then press it and drag.
