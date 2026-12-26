# Report: version 0.62.0, the whole interface reworked (26 December 2026)

The project owner's request: rethink the place, the name and the description
of every feature, so that a newcomer finds each tool without knowing how the
app was made; add a settings window; rework the shortcuts; put explanations
behind an "i". No change of the map file format: every older map opens as
before.

## Where things are now
One question per place (the full table is in the README of 3.3):
- **Menus, by subject**: File, Edit, View (what is seen), Map (what it is made
  of: attributes, line styles, image, dates), World (states, characters,
  dynasties, name lists), Tools, Help.
- **Command bar**: new, open, save, undo, redo; map mode; date; history text
  and timeline; "Find a command"; settings.
- **Toolbox**: one icon and one name per tool, in groups: change what exists,
  make borders, fill, add things, look around.
- **Tool bar**: only the settings of the tool in use; the rare ones are under
  "More".
- **Side panel**, three tabs: Selection, Attributes, Display (what is drawn on the map,
  which used to be in four different places).
- **Long windows** (States, Characters, Dynasties) are cut into tabs.

## New
- **Settings** (File menu, Ctrl+,): theme (light, dark, like the computer), tool names,
  welcome picture, map opened at start, recovery copies, music, shortcuts.
- **Find a command** (Ctrl+F): type a word, Enter does it.
- **Shortcuts**: the letters are the tools, Shift+letter shows or hides
  something on the map, Ctrl is for the file and the selection, F keys open
  windows. Any of them can be changed in the settings.
- **Open recent** in File; zoom buttons in the status bar.

## Names changed
| Before | Now |
|---|---|
| Lineage, House view | Dynasty, Dynasty tree |
| Function (of a state) | Office |
| Clean steps (political borders), Rough steps, River (style) | Angular, Rugged, Winding |
| Edit shape, Scale and rotate, Pan | Reshape, Transform, Move view |
| Group family | Nested groups |
| View mode | Read-only map |
| Starting values | Start |
| Set a value over dates | Set between dates |
| Re-roll | Shuffle |
| Links through history | Overlords |
| Big layer, Small layer | Large bends, Fine detail |
| Also show, See-through | Second map mode, Strength of its colours |
| By rule | From parents |
| "3 province(s)" | "3 provinces" |

Only the words shown changed. The code and the map files keep the first names.

## One place for the look (subset 3.7)
Every colour, icon and shared style is now in `src/3-Presentation/3.7-Look`. A
theme is one more dictionary of colours there. A test refuses any window that
names a colour or types a symbol by itself.

## Inferred, not asked (say if you want otherwise)
- The app now opens the last map at start, not the demo map (Settings > Start
  and saving; File > Demo map still shows it).
- Several keys changed: legend Shift+L (was L), region names Shift+N (was K),
  substate names Shift+U (was Shift+K).
- "Set between dates..." is hidden while the map has no date, instead of being
  greyed out with an explanation.

## Independent review
34 remarks, all fixed or answered. The serious ones: "New attribute..." did
nothing unless the Attributes tab was open; no music when the welcome picture
was switched off; looking at another tab of the States window counted as an
edit; a click on the scroll bar of "Find a command" ran a command. Kept as it
is: the README of 3.3 is longer than the others, because its table says
where every feature goes.

## Not done
- On a French keyboard "-" shares its key with 6, which shows a map mode:
  zooming out there is Ctrl and that key, the number pad, or the wheel.
- The parchment theme and the wiki come next, as separate work.
- The colour of the empty map background is the same in every theme.
- The welcome picture keeps its own colours.

## What to try
1. Ctrl+F, type "legend", Enter.
2. Settings > Shortcuts: click the keys of a tool and press others.
3. World > States, and go through the five tabs of a state.
4. Settings > Appearance > Dark.
