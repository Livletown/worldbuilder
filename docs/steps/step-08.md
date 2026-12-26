# Step 8 report: map modes (5 December 2026)

Switching map modes by key, a legend, and a speed check on large maps.
App version 0.5.0. No file format change (still 1.4).

## Scope
The design document's step 8 is "mode switch by button and key; legend;
speed on large maps". Step 7 already made every attribute the user creates
(and every level of a group family) its own map mode in the "Map mode"
list, so step 8 adds the keys, the legend and the speed check.

## Decision taken with the project owner (5 December 2026, decision card)
| Question | Answer |
|---|---|
| How modes are switched, where the legend sits | "Keys and a floating legend": the drop-down list stays, keys 1 to 9 switch modes, the legend floats over the map and L hides it. |

## What was built
1. **Keys.** 1 to 9 show the first nine modes, 0 the tenth (number-pad
   keys too). Each name in the "Map mode" list starts with its key
   ("2  Culture"). Shift+digit works too (a French keyboard needs Shift for
   digits); Ctrl, Cmd or Alt with a digit does nothing. Keys typed into a
   text box are left alone. `MapModeList.cs` (3.3) builds the numbered list.
2. **Legend** in the map's lower-left corner (`LegendBox.cs`, 3.3): the
   title of the mode, then one line per colour with its meaning and the
   number of provinces that have it; "(no value)" last, in the map's grey.
   A number attribute shows a gradient bar with the scale's two ends and
   the smallest and largest values found on the map. A text attribute
   shows "has a text". A group level lists the groups of that level only.
   Past 20 lines, the legend says "... and N more". The L key hides or
   shows it. Clicks and the mouse wheel go through it to the map.
3. **The legend's content is in the model** (`MapLegend.cs`, 1.3), so the
   exported pictures of step 11 can reuse it and agree with the screen.
   It follows every change: values, undo, redo, cuts and merges, deleted
   attributes (the map goes back to plain provinces).
4. **Speed** (measured by `MapModeSpeedTests`, Linux cloud machine, Skia
   on the processor, 1600 x 1000 picture, every province in a 3-level
   group family and a category):
   - 5,000 provinces: slowest mode switch 164 ms (first switch, includes
     start-up), slowest legend 18 ms;
   - 10,000 provinces: slowest switch 107 ms, slowest legend 6 ms.
   The switch costs the same as drawing the whole map (65 to 95 ms,
   RendererSpeedTests); the colours themselves cost almost nothing, so no
   colour cache was added [established: measured].
5. **Tests**: 7 model tests (`MapLegendTests`), 6 window tests
   (`MapModeTests`), the speed test. Picture: project files
   `visuals/map-modes-step-8.png` (demo map by regions, with its legend).

## Why it was built this way
- One numbered list (`MapModeList`) serves the drop-down list, the keys
  and the tests, so they can never disagree on "which mode is 3".
- The legend is made once per edit, after all the editor's notices (one
  value edit sends two), by posting the work to the window's thread.

## Independent review
A separate session reviewed the step. Fixed:
- a legend of 1,000 groups took about 380 ms to build after every edit:
  now 20 lines and a summary line (tested with 1,000 lines);
- the legend was made twice per value edit: now once;
- Shift+digit was refused (a problem for French keyboards): now accepted;
- comments still described an earlier button design: corrected;
- the legend caught the mouse wheel and clicks: it no longer does;
- missing tests added: legend after undo and redo, after undoing an
  attribute's creation, Shift and Ctrl with digits, a value whose choice
  was deleted.
CI then showed a rare crash of the test process inside Skia (Windows and
macOS, then reproduced on Linux under load, about 1 run in 8). A crash
report pointed at the new speed test drawing its pictures: it left 12
pictures of 6 MB each to the garbage collector. The pictures are now
disposed at once (also in the older renderer speed test); 16 repeated runs
then gave no crash [inferred: the cause is very likely, not proven].
Written down, not changed: digits and L also act while a list or slider
has the focus (wanted: the same key everywhere).

## Not done
- Modes after the tenth have no key (they are in the list).
- No "next / previous mode" key.
- The legend is not in exported pictures yet (step 11).
- The demo map has no attributes, so its legend says "Each province has
  its own colour".

## What to try in the app
1. Create a "Culture" attribute with two choices; give a few provinces a
   value. The legend shows each choice with its count.
2. Press 1 (plain provinces) and 2 (Culture); press L to hide the legend.
3. Create a number attribute ("Population"): the legend shows a gradient.
4. Undo a value: the counts change at once.
