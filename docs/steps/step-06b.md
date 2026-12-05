# Step 6b report: drawing tools v2 (5 December 2026)

Step 6b is a step Alban added on 5 December 2026, before step 7. It has two
parts: **A**, new drawing tools (this report, first PR), and **B**, more
realistic terrain styles fitted to real borders (added to this report by
its own PR, after Alban's visual approval).

## Part A: what was built
1. **Lone lines are shown.** A line that belongs to no province (for
   example a coast drawn in three strokes, not yet closed) is drawn in
   orange, with an orange dot on each loose end. Drawing from one loose end
   to another closes it into a province, as before.
   Where: `ProvinceMap.FindLoneBorderIds`, `BorderCountAt` (1.1,
   `ProvinceMapTools.cs`, `BorderFinder.cs`); `LoneLines`,
   `MapPainter.PaintLoneLines` (3.1).
2. **Eraser** ("Erase" tool). The border under the cursor turns red; a
   click erases it; a drag erases every border it passes over, as one undo
   step. Effects: two provinces separated by an erased border become one,
   and the LARGER keeps its ID and name; a province whose coast is erased
   is no longer closed and disappears, leaving its other borders as orange
   lone lines; erasing the shore of an empty lake fills the lake.
   Where: `BorderEraser.cs` (1.1), `EraseBordersCommand` (1.5), `EraserTool` (3.2).
3. **Move province** ("Move province" tool), with **Fit to neighbours**
   (a tick box, on by default) and a **Fit selected** button.
   Drag a province: its outline follows the cursor; on release it moves.
   It keeps its ID and name, and it **never takes land from other
   provinces** ("neighbours win"): dropped half over a neighbour, it keeps
   only the empty half. With fitting, its outline is pulled onto the
   borders within 12 screen pixels and thin gaps along it join it, so it
   sits flush against its neighbours. "Fit selected" does only the fitting,
   in place, for provinces chosen with the Select tool.
   Where: `ProvinceMover.cs`, `ProvinceMoverPieces.cs`, `OutlineFitter.cs`,
   `NearbyElements.cs` (1.1), `MoveProvinceCommand` (1.5), `MoveProvinceTool` (3.2).
4. The old "Move" tool button (which moves the VIEW) is renamed **Pan**,
   so it cannot be confused with "Move province".
5. `ProvinceUpdater` takes its special rules as one small object,
   `ClaimRules` (1.1), instead of a growing list of parameters.

Version 0.1.1. File format unchanged (1.1).

## Why it was built this way
- Erasing whole borders (junction to junction): the map's rules stay
  simple, and nothing is cut where the user did not draw. To erase part of
  a border, draw a line across it first.
- Moving lifts the province out (its own borders are erased, the borders it
  shared stay, because the neighbours still need them), then draws the
  shifted outline like a pen stroke, so all crossing rules of step 2 apply.
- Fitting pulls each outline position onto the nearest corner of a nearby
  border, otherwise onto the nearest place on it, so the fitted edge
  follows the neighbour's corners exactly. Positions are first added along
  long straight segments, otherwise a gap in the middle of one would stay.

## Tests
428 in total (33 new): erasing (joins, coasts, lakes in two positions,
lone lines, chains of provinces), lone lines and loose ends, moving
(islands, over a neighbour, cut in two by a neighbour, onto a lone line,
holes refused, fully covered refused and the map untouched), fitting (a
straight gap, a jagged neighbour, a wide bay that must stay empty, nothing
near), the commands' undo and redo, a stress test of 25 random moves on a
grid with exact undo, and the tools with the mouse imitated.

Speed, measured on the 5,000-province demo map (cloud test machine,
Release build): moving with fitting 0.16 to 0.35 s, erasing about 0.1 s,
finding lone lines under 10 ms. Most of it is the whole-map area search
known since step 2b.

## Independent review
A separate session reviewed part A and confirmed three problems with
throwaway tests. All fixed, with tests:
- With fitting, a thin gap given to the moved province became a separate
  province with the same name (now merged into it), and a wide bay whose
  corners touched the outline counted as a "thin gap" (now its middle must
  be near the outline too).
- Erasing the shore of an empty lake deleted the province or filled the
  lake depending on where the lake lay (now it always fills).
- "Fit selected" with nothing near gave the borders new IDs and an undo
  step for nothing (now refused: "Nothing to fit").
Also fixed: fitting looked at every border of the map for each outline
position (now only the nearby ones, sorted into cells); a move refused
half-way, called outside a command, left the map changed (now put back);
a command built outside the tool's error catch; a province dropped on a
lone line was cut in two (now one piece); `ProvinceUpdater.Apply` had 9
parameters (now `ClaimRules`).

## Not done yet (part A)
- Provinces with a hole (a lake, or a province inside) cannot be moved yet.
- A moved coast keeps its shape but loses its terrain-style recipe.
- Near the two ends of a contact, a fitted province's corner can be cut
  diagonally by up to the fit distance (12 pixels at the current zoom).
- Moving leaves the junctions where it touched other borders, so a
  neighbour's border may be split into two borders there (invisible).
- Several selected provinces move one at a time (one per drag).

## What to try (part A)
Install 0.1.1 once released. "New empty map", Draw: draw three sides of a
square: they are orange, with dots on the loose ends; close the fourth side:
a province. Erase: drag over a few borders of the demo map; Ctrl+Z.
Draw two shapes a little apart, then Move province: drag one against the
other with "Fit to neighbours" ticked: they share a border (Select both,
Merge selected works).
