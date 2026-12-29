# Version 0.107.0: conquests between two dates

**What the owner asked.** A view that highlights how states expand between two dates he selects (conquest, annexation, vassalisation, etc.), and an option to generate the front line of two states at war, with arrows that show how it moves.

**What was built.** View > Conquests... opens a window beside the map, and the map shows the comparison while it is open.

- Two dates. The second one is the date of the map, so the usual keys for the next date move the comparison.
- Three ways to colour: who gained the land (stripes: from whom), how, and when.
- Nine kinds of change, each with a tick: conquered in a war, annexed whole, gained without a war, became a vassal, changed overlord, became independent, replaced by a new state, empty land taken, left empty.
- What each state gained and lost; a click shows one state alone. The changes are also written in words, with the names of the provinces.
- For each war, the front before it (dashed) and the front reached (thick, with teeth towards the enemy), arrows from one to the other and, when wanted, the front at each date between.
- PNG and SVG exports show the same thing, also as an old map.

**Where.** Subset 1.27 Conquests (the comparison, the fronts, the arrows, the colours). 3.1: `ConquestColouring`, `FrontDrawing`, `MapPainterFronts`. 3.3: `ConquestsWindow*`, `MainWindowConquests`. 3.4: `SvgFrontWriter`. 1.4: `TimedAttributes.OneAttributeAt`, which reads one attribute at a date without the others, for speed.

**Why it is built this way.** Everything is worked out from what the map already says (who holds a province at each date, the overlords, the relations), so there is nothing new to fill in and nothing to keep up to date. On a map of 5,000 provinces, a comparison with the front of one war takes about a tenth of a second.

**Choices, easy to change (all inferred, the owner did not decide them).**

- The rules that name a change are in `ConquestFinder.cs`, in one list. A war counts when it was fought between the date of the change and the date before.
- The front of a war stops at the end of the war, even when the second date is later; when no land changed at a date of the war, the next date counts. Several wars of the same two states make one front.
- Which kinds of relation are wars is guessed from their name, and corrected by a tick.
- The choices of the window are not saved in the map file.

**File format.** Unchanged.

**Also changed.** In the example world, Estval now takes the Goldcoast from Valmere in 1066 (it held it from the start before), so that there is a war to see.

**Not done.**

- Invented fronts between two dates of the map, or an animation: the app shows only what is written.
- Fronts across water: two provinces that do not touch have arrows only.
- Fronts of leagues: a war between two states does not bring in their allies.

**What to try.** File > Demo map, go to Year 1066, then View > Conquests... Then draw a war of your own over three dates and tick "Each date between".
