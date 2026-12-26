# Step 7b report: rivers and cities (5 December 2026)

Rivers and cities are drawn on the map but are not provinces (the project owner's wish,
5 December 2026). File format 1.4, app version 0.4.0.

## Decisions taken with the project owner (5 December 2026)
| Question | Answer |
|---|---|
| How a river reshapes provinces | A water channel (option B of the decision card), for fjords. |
| How a river acts on borders | The user's choice, per river: magnet, split the province, or nothing. |
| Exclusive or combined | "The user could toggle the three": three separate on/off boxes. |
| Cities | Squares on the map, for now. |

## What was built
1. **Rivers** (River tool). Draw with the left button; the line uses the
   pen's line style (pick "River" for meanders). A click on a river
   selects it. Each river has three effects, each on or off:
   - **Magnet**: pen lines drawn near it (12 pixels) snap onto it and
     follow every bend (`RiverMagnet`, 1.5; such a pen line gets no style);
   - **Split**: the river also cuts the provinces it crosses; its parts at
     sea leave no lone lines;
   - **Water channel**: a strip of water of the chosen width is carved
     along it (`ChannelOutline`, 1.1). An end on land is pointed, an end at
     sea stays open, so a river drawn from the sea into the land makes a
     fjord. With the channel on, Split adds nothing (no land left to cut).
   The "New rivers" row sets the effects of the next river; the side panel
   changes those of the selected one (`FeaturePanel`, 3.3).
2. **Taking an effect back.** Switching Split off erases the borders along
   the river again, except borders that were there before (the user's own).
   Switching the channel off gives back exactly the land that was there
   (same provinces, names, values), from a record kept in memory
   (`ShapeRecord`). It is refused, with a message, when the land around it
   was edited since, when something was drawn in its water since, or after
   the map was reopened; Undo, or the pen and eraser, still work.
   Deleting a river takes its effect back first; a channel that cannot be
   filled stays as water (the status line says so).
3. **Cities** (City tool): a click adds "City 1", "City 2"... (rename in
   the side panel); a click selects; dragging moves; Delete (or Backspace)
   removes the selected river or city.
4. **Undo for everything.** A new kind of command (`IFeatureCommand`) is run
   by `MapEditor` exactly like a map command, so one undo step holds both
   the shapes and the river. Rivers and cities live in `MapFeatures`, which
   is never changed in place (like the attribute book).
5. **Drawing**: rivers as blue lines, cities as small dark squares with
   their names (`FeaturePainter`, 3.1).
6. **File format 1.4**: optional `rivers` and `cities` lists
   (docs/file-format.md, 2.7 and 2.8). A 1.3 app keeps them unchanged. The
   sample map has a river and two cities.
7. **Tests**: 594 in total (35 new). Picture: project files
   `visuals/rivers-and-cities-step-7b.png` (a fjord, two cities).

## Why it was built this way
- Rivers and cities are part of the map document (1.5), not a new subset:
  a new subset would have to come after 1.5, while 1.5 needs them. No
  change to the architecture tree.
- The channel's land comes back from a record, not by guessing: only a
  record can give back the same provinces with their names and values.
  The record is in memory only, so the file stays simple.
- "Exactly along the river" for Split uses a tiny distance worked out from
  the river's own length, never from the zoom, so switching Split off finds
  the same borders at every zoom.
- To record one part of a command (the carving), the undo journal can now
  run an inner journal that passes everything on to the outer one
  (`EditJournal`, `ProvinceMapWater.cs`).

## Independent review
A separate session reviewed the step and confirmed three bugs by running
code; all are fixed, each with a new test:
- switching a channel off after something was drawn in its water broke the
  map (the land came back over the new island): now refused;
- switching Split off, or deleting a split river, erased the user's own
  border along the river: now kept;
- switching Split off at another zoom silently did nothing: the distance
  no longer depends on the zoom.
Also fixed: dragging a city that was deleted meanwhile could crash the app;
the selected river or city stayed selected (and deletable with Delete) after
leaving the River and City tools; deleting had no guard against a hidden
error; a split river's moved ends kept an outdated recipe (now dropped); a
fjord's end lying exactly on the coast made "pointed or open" uncertain (now
tested a little way along the river); lone lines drawn before a river could
be erased by it (now only the river's own); readability points.

## Not done yet
- A river's line cannot be edited after drawing (delete and redraw it).
- The channel record is not saved: after reopening, switching a channel
  off is refused (use the pen and eraser).
- Cities have no size, icon or link to a province yet; no city or river
  labels on rivers.
- Rivers are not shown in exports (step 11) nor in the legend (step 8).
- An island lying wholly inside a channel, untouched by its outline,
  stays as an island (fjords have islands), even if it was land before.

## What to try in the app
Press "New empty map", pick Draw and draw a big closed shape (an island).
In the "New rivers" row tick "Water channel" and set the width; pick River
and draw from out at sea into the island: a fjord appears. In the panel on
the right, untick "Water channel": the land comes back; tick it again.
Draw another river with only "Magnet", then draw a border with Draw along
it: the border follows the river. Pick City and click to add cities; drag
one; rename it in the panel; press Delete. Ctrl+Z undoes each step. Save,
close, reopen: rivers and cities are still there.
