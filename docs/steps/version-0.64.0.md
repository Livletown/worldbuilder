# Report: version 0.64.0, the Cartography layer (26 December 2026)

The project owner's request: a "Cartography" tool that adds a LAYER of drawings
in the manner of old medieval maps, which does not disturb the "statistical"
map, can be switched off completely, and holds everything that helps to draw a
realistic old map. The map file format becomes **1.31**.

## What was built
- **The tool** (key A) and its panel, in place of the side tabs while it is in use:
  Stamp, Brush, Fill, Line, Text, Select, Erase.
- **62 kinds of symbols**, most with 12 slightly different drawings, in six
  groups: relief, plants, places, beasts, sea, ornaments (compass, title
  frames, ribbon, scroll, sun, moon, wind...). They stand upright, towards the
  north, and the southern ones hide the foot of those behind.
- **Quick drawing**: the brush and Fill spread and mix several symbols
  (Ctrl+click). A brush stroke begun on land stays on land. Shift+click with
  Fill covers every province with the same value in the map mode shown.
  "Decorate all" draws mountains, hills and woods all over the land, or a
  compass, ships and monsters all over the sea, in one undo step.
- **The sheet**: parchment, coasts (level lines, short strokes, ripples),
  watercolour, open sea, four kinds of frame, wind lines. The map mode's
  colours show through as strongly as wanted ("Map colours", 0 to 100 %).
- **Texts** in three old letterings, straight, turned or bent.
- The map's own **cities and rivers** can be shown in ink.
- **On and off**: View > Cartography, the "Display" tab, or Shift+C. Switched off, nothing
  is worked out or drawn (a test checks it). It also works in view mode, for
  the reader only.
- **Exported pictures** (PNG and SVG) show the layer when the screen does.

Where: subsets 1.14 and 1.15 (new), 1.5, 2.1, 3.1 to 3.4; see their README.

## Inferred, not asked (say if you want otherwise)
- Drawings belong to no province: when borders move, they stay where they are.
- Drawings have no dates: the same ones are shown at every date.
- "Decorate all" knows nothing of the real relief of the world: it is random.
- By default every province is land. If seas are provinces, "Water provinces"
  in the panel says which value means water.
- The look of the layer (paper, coasts, frame) is saved but is not an undo step.

## What is not done
- No free drawing with a pen, and no picture of the user's own as a symbol.
- Texts are in one line. A title is written over a title frame by hand.
- An SVG with several dates shows the coasts of the date shown in the app.
- Inkscape does not read fonts inside a file: install the two free fonts of
  `packaging/fonts` to see the right letters there. Browsers show them.

## Sources
Looked at before drawing (Smithsonian Open Access): J. Speed, "The Kingdome of
China" (1626); J. B. Homann, "Amplissimae regionis Mississipi" (about 1720).
C. Delano Smith, "Signs on Printed Topographical Maps, ca. 1470 to ca. 1640",
The History of Cartography, volume 3. Fonts: IM Fell English (I. Marini),
UnifrakturMaguntia (J. "mach" Wust), SIL Open Font License.

## Versions
Version 0.63.0 and older apps from 0.0.2 on open these maps, keep the layer
unchanged and do not show it. All older files open as before.

## Tests
Model: changes and undo, every symbol, spreading, decorating, coasts, frames.
Storage: reading, saving, refusing wrong fields, one stored file of format 1.31.
Windows: the tool with the real mouse, the panel, Shift+C, view mode, exports.

## Review
A separate review found ten faults, all fixed, with tests in
`CartographyReviewTests.cs` and `CartographyModelTests.cs`: opening another map
with the tool in hand switched its layer on; the panel overwrote sizes and text
settings its sliders cannot show; Ctrl+A, C, X, V and M reached the provinces;
a new text took the style of the one selected before; exported pictures kept
the names at 0 % map colours; the first view cut the frame; moving a map with
over 300 symbols was slow (the drawn symbols now slide, and are drawn again when
the movement stops, so the parts that come into view are empty until then);
undo steps kept needless tables; odd numbers in a file could freeze the app.

## What to try in the app
1. Press A, then "Decorate all": Land, then Sea.
2. Brush: pick Mountain, Ctrl+click Hill, drag over a border.
3. Text: write a name, click the map, then Select it and move "Bend".
4. Bring "Map colours" to 0 %, then Shift+C twice.
5. File > Export: a PNG with the layer.
