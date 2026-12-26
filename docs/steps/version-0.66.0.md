# Report: version 0.66.0, the "Cartographer" theme (26 December 2026)

The project owner's request: besides the sober look, a "cartographer ambiance"
in which the interface looks like parchment, or a map laid on a wooden table,
with new icons and nothing on screen that breaks the illusion. It is the theme
of a new computer. No change of the map file format.

## What was built
- **The table and its sheets.** Bars, panels and windows are sheets of parchment
  with dark wood showing between them. The map lies in a frame cut in black and
  white parts, like the scale border of old maps.
- **Icons.** All 44 are drawn again in brown ink with a little watercolour (quill,
  compass rose, hourglass, scroll...). The sober themes keep their line icons.
- **Letters.** Alegreya, a font made for long reading, everywhere; IM Fell
  English, cut after type of the 1600s, for titles only. Letters are slightly larger
  than in the sober themes, because old letterforms look smaller.
- **Everything else:** menus, lists, boxes, sliders (a wax seal), scroll bars,
  check boxes, tooltips, the timeline, the family trees, the parliament, the
  state card, the legend, the music player, the Cartography panel, the empty
  parts of the map, provinces without a value, and the selection (lapis blue).
- **The welcome picture** is a map on the table (a plain card in the sober themes, as before).
- **The window's title bar** is brown on Windows 11.
- **The map's own marks**: rivers in a softer blue, handles the colour of paper, the second
  map mode in Tyrian purple.
- **The choice:** File > Settings > Appearance > Theme: Cartographer, "Sober, like
  the computer", Sober light, Sober dark.

Where: subset 3.7 Look (read its README first), small changes in 3.1 to 3.3,
`WindowTitleBars.cs` in 4.2, `packaging/textures` and `packaging/fonts`.

## Why it is built this way
- Avalonia's own controls only know a light and a dark palette.
  `CartographerControls` holds a second, hidden copy of them with a parchment
  palette and answers with its colours: about 800 colours follow without
  being written one by one.
- The parchment and the wood are made by a small program of ours
  (`packaging/textures/make-textures.py`), so they owe nothing to anyone.
- Brown ink on parchment has a contrast above 10 to 1 (WCAG, the usual advice for
  readable pages, asks 4.5 to 1, and 7 to 1 at its strictest).
- A test opens each menu, each tool and the small windows, and fails when a cold
  colour (blue, grey-blue) covers more than a few points: an "intruder".

## Inferred, not asked (say if you want otherwise)
- A computer on which a setting was already changed (versions 0.62.0 to 0.65.0) keeps the
  theme written in its settings file; every other one gets the new theme.
- The sober themes change a little: names are 1 pixel larger and the boxes of the trees
  8 pixels taller, and the palest remarks are darker in every theme.
- Exported pictures do not depend on the theme: same colours as before.
- The colours of provinces, periods and states are never changed: they are yours,
  even a fluorescent pink one.

## What is not done
- The title bar keeps the computer's look on Windows 10 and macOS. The brown bar of
  Windows 11 could not be tried on a real Windows computer.
- The computer's own windows (open, save, choose a picture) keep the computer's look.
- No dark variant of the parchment.
- City names on the map keep the plain letters they have in exported pictures.

## Sources
Looked at before drawing: parchments, wooden panels, game interfaces, compass roses and
old maps on opengameart.org; daisyUI's guide to a "historical manuscript" style; Paradox's
development diary 28 of Crusader Kings III, on its interface. Nothing was copied. Fonts:
Alegreya (J. P. del Peral, Huerta Tipografica), IM Fell English (I. Marini), SIL Open
Font License.

## Tests
Every icon has both drawings; no cold colour in the menus, tools, lists and small windows;
readable contrast in every theme; the frame round the map; the title bar's colours.

## What to try in the app
1. Start it: welcome picture, then the table.
2. Open each menu, the settings, States (F2), Characters (F3), the timeline (F5).
3. Settings > Appearance: switch between the four themes with the map open.
