# 1.27 Conquests

**What it does.** Compares the states of the provinces at two dates (the project owner's request, 29 December 2026). `ConquestView.Of` gives everything the view shows: each province that changed and how (`LandChange`: conquered, annexed, became a vassal...), the gains and losses of each state (`StateBalance`), and the front of each war with arrows that show how it moved (`FrontLine`). `ConquestPalette` gives the colours and the legend. `FrontShapes` turns fronts and arrows into outlines, the same on the screen and in exported pictures.

**What it may use / must not do.** May use 1.1 Geometry, 1.3 Attributes, 1.4 Time and 1.9 Characters (the relations between states). Changes nothing on the map and saves nothing: a front is worked out, never stored.

**Why it is built this way.** A map says who holds a province at each date, never why it changed. `ConquestFinder` therefore holds the rules that name a change, all in one place and in a fixed order, so that they can be read and corrected. `LandAtDate` answers "who holds this?" at one date, `LandHistory` at all the dates of the view that matter. `WarList` guesses which relations are wars; the user can correct it. Arrows (`ArrowMaker`) go from the old front into the land taken: they show where land changed hands, not the road of an army.

**Limits.** Two provinces separated by water, even by a river drawn as a channel, do not touch: no front there, only arrows. Substates drawn in their upper state's colour are not told apart.
