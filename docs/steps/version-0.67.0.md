# Report: version 0.67.0, more drawings for the Cartography layer (26 December 2026)

Follows the first Cartography layer (0.64.0). File format 1.32 (older maps open unchanged).

## What was built
- **Medieval symbols** (Cartography panel, Symbols, "Medieval"): 25 symbols
  after maps of about 1300 to 1450: mountains as heaps of scales, cities as
  fronts of towers, domed cities, a labyrinth, a king, a headless man, a
  siren, a cross-sailed ship, a wind rose. "Decorate all" follows the style
  chosen, and the lines leaving the wind rose are then black, green and red.
- **Pen**: draws exactly what the hand draws, in six colours, as a line or
  as a filled shape.
- **My own**: any PNG or JPEG becomes a symbol, for the stamp, the brush and
  Fill. The pictures used are saved with the map, inside a `.worldmap` file.
- **Legend of exported pictures**: on old paper with old letters, inside the
  frame, when the picture shows the Cartography layer.
- **Double-click** on a `.worldmap` file opens it (Windows installer, Mac).

## Inferred, not asked (say if you want otherwise)
- The 1600s style stays the first one shown.
- The towns drawn for the map's own cities keep the 1600s style.
- Filled with ink, a pen shape is filled with paper: it hides
  the map under it. Symbols and texts always stay on top of pen shapes.
- On Windows a double-click opens a second window; on a Mac, which runs an app
  only once, the open window asks about unsaved changes, then opens the map.
- A picture added but never drawn is not saved with the map.

## What only a real release build can check
Nothing below could be run while coding: there was neither a Windows installer
nor a Mac.
1. Windows: after installing, a `.worldmap` file shows the app's icon, a
   double-click opens the map, and uninstalling removes the link.
2. Mac: Finder shows "Worldbuilder map", and a double-click opens the map both
   when the app is closed and when it is open.
The code that receives the file is tested; how the system sends it is not.

## Limits
- The medieval symbols were drawn from written descriptions only: the web sites
  holding pictures of those maps could not be reached.
- The portable Windows zip does not link `.worldmap` files to the app.
- An app of version 0.64 to 0.66 opens these maps without showing the new
  drawings, and keeps them.
- A JPEG shows its white rectangle on the parchment: a PNG with a transparent
  background is better.

- A photo from a phone may appear sideways: the mark in the file that says how
  the phone was held is not read (portraits have the same limit).

## Tests
Model: every medieval symbol within its box, nothing grows in a drawn lake.
Storage: own pictures and pen lines saved and read back, in one file and beside
a text map; wrong names refused; one stored file of format 1.32. Window: the
pen, the medieval style, own pictures drawn, saved, opened and exported, the
legend, and a file sent by the system before, during and after the start.

## Review
A separate review found nine points. Fixed: on a Mac, a double-click during the
splash was lost, and one during "Save as" could have written the new map over
the old file; the pen rounded straight sides; a filled shape could not be
selected by clicking inside; errors when opening were not shown; comments out
of date. Written under Limits: phone photos.

## What to try in the app
1. Cartography (A), Symbols, "Medieval", then Decorate all: Land, Sea.
2. "My own", "Add a picture...", then the brush.
3. Pen, blue, "Filled": a lake.
4. File > Export with the legend.
