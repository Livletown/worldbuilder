# Report: version 0.75.0, export as an old map on parchment (27 December 2026)

The project owner's request: export the map with the cartographer's theme, "parchment
background at least, but you can add other things". No change of the map file format.

## What was built
File > Export picture... has a new choice, **Style**: "As on screen" (as before)
or "Old map on parchment". The second gives, in PNG and in SVG:
- parchment, browner towards the corners;
- a frame of leaves; coasts, rivers and towns in ink; empty sea round the land;
- the colours of the map mode, a little paler (62 %), and the paper itself for
  provinces without a value;
- the names of regions, the legend and the towns in old letters;
- a title in an ornate frame (the map file's name is suggested);
- a compass rose, ships and sea monsters where the sea is free.

## Where
- `CartographerPicture.cs` (3.4) prepares a copy of the scene; `AgedEdges.cs`
  browns the paper; `PictureTitle.cs` places the title; `LandGrid.cs` finds the sea; `SheetPlan.cs` (1.15) fixes the size of the sheet.
- `ExportDialog.cs` (3.3): the choices. `MapExportConnector.cs` (4.1) hands them on.

## Why this way
The Cartography layer already draws old maps in both formats. The style switches
that layer on in a copy, instead of drawing old maps a second time.

## Choices made without asking (say if you want otherwise)
- "As on screen" stays the first choice, even with the Cartographer theme.
- A shown Cartography layer keeps its drawings, ink, coasts and strength; only the
  parchment is imposed, and a frame when there was none. A hidden layer stays hidden.
- The ships stay at the same places as long as the map, the settings and the legend do.

## What is not done
- Towns drawn in ink do not hold the attribute values in an SVG (already so with
  the Cartography layer).
- Flags are not in exported pictures.
- The colours of the legend are stronger than those of the map, which are paler.
- In Inkscape the old letters show only if the fonts are installed on the computer.

## Review
A separate review read the change without knowing its reasons: 14 remarks, all
dealt with. The main ones: towns and names could be drawn over the title; a typed
title was replaced after saving under a new name; ships could lie under the legend
of another date; a very detailed coast could freeze the window (now about 2 seconds
for 40,000 points, measured).

## What to try in the app
1. File > Demo map, then Ctrl+E, "Old map on parchment", a title, Export.
2. The same after Shift+C (Cartography layer hidden or shown).
3. Zoom on a region and export "Only the part on screen".
