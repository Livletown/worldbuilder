# Report: version 0.50.0, names of substates (24 December 2026)

The project owner's request: "add the possibility to still see the names of
a "vassal" or other substates as well as their attributes in different map
mode even though keeping the colour of the top state". File format 1.28.
(Version 0.49.0 is kept for flags filling provinces, made at the same time.)

## What was built
- View > **Substates**:
  - **Show substate names** (Shift+K): inside each coloured area, the
    vassals and other lower states are named; provinces keep their colour.
    The map mode's own names (key K) stay underneath, paler;
  - **Next level down** (default) or **Lowest states**;
  - one line per state attribute ("Write Political system"): its value is
    written under each name.
- It works on every map mode of a States attribute. On a state attribute's
  mode, the substate's OWN value is written even when nothing is ticked;
  on the rulers' modes, its own ruler, lineage or ruler's value.
- Exported pictures (PNG and SVG) write the same names.
- Saved in the map. In view mode readers see what was chosen and cannot
  switch it: the menu is hidden and Shift+K is refused (the owner's
  choice on a decision card, 25 December 2026).
- Where: 1.8 `SubstateLook.cs`, `LabelLines.cs`; 1.9 `SubstateNames.cs`;
  2.1 `LookJsonSubstates.cs`; 3.1 `SubstateNaming.cs`,
  `MapPainterSubstates.cs`; 3.3 `MainWindowSubstates.cs`; 3.4 `ExportScene.cs`.

## Why it is built this way
- Names come from an object of their own (`SubstateNaming`), not from the
  map mode's colouring, so colours, legend and borders cannot change.
- "Lower" is counted from the state whose colour is shown. A vassal of a
  kind drawn in its own colour is itself shown, so only the states under
  it are its substates.
- A name with its attributes is placed as one block, so it fits in its
  area and is kept or dropped whole when names would overlap.

## Inferred, not asked (say if you want otherwise)
- Numbers and yes/no values are written with their attribute's name
  ("Army: 12"); categories and texts alone ("Monarchy").
- Substates' names are in ordinary letters, at 80 % of the look's size, and
  the names above them at 35 % of their usual strength.

## What is not done
- No border is drawn between substates. "Also show" with a lower level of
  the same States attribute draws them (purple, dashed; not exported).
- Names smaller than the look's smallest size are hidden: zoom in.
- The substates' names have no font or colour settings of their own.

## Tests
- Model: the substate and the words on each kind of map mode; blocks of
  lines (place, size, overlaps). Storage: read, saved back, a newer app's
  word kept; `format-1.28.map.json` added.
- Window and pictures: menu, key, view mode, colours unchanged, PNG and SVG.
- A test of background images failed now and then (also before this
  change): it now waits for the demo map first.
- A separate review session gave 10 findings; all 10 were fixed (among
  them: "Default look" erased these choices, names became paler with no
  substate to name, and blocks were made smaller than needed).

## What to try in the app
1. Open a map with states under other states, choose "top states", press Shift+K.
2. View > Substates: tick an attribute, then try "Lowest states".
3. Show a state attribute's map mode: each vassal's own value is written.
4. Tick File > View mode: the names stay as chosen, View > Substates is gone.
