# Step 10b report: fixes from testing 0.7.0 (5 December 2026)

The project owner tested version 0.7.0 and listed problems. This step fixes
the ones that are bugs or wrong looks. New tools from the same list go to
steps 10c (editing tools) and 10d (split a province). App version 0.8.1.
No file format change.

## Decisions taken with the project owner (decision cards, 5 December 2026)
| Question | Answer |
|---|---|
| New names for "Noisy fractured" and "Smooth fractured" | **Rough steps** and **Clean steps** (shown names only; the names stored in files stay `noisy-fractured` and `smooth-fractured`) |
| How a river's water channel should look | **Angular fjord along the river**: a few straight pieces, tapering, sharp tip, no small bumps |

## What was fixed
1. **Styles turned smooth on big provinces** (established, measured). When a
   styled line is added, it must keep a small gap from itself, or the map
   would glue its parts together. That gap was 1/50 of the pen's snap
   distance, which is 8 screen pixels, so it grew when zoomed out. On a whole
   continent view (about 57 km snap), the gap was over 1 km; the fine
   details of rough steps, clean steps and fjords come closer than that, so
   every random pattern was refused and the stroke was kept as drawn.
   Big provinces are drawn zoomed out, so they were the ones hit. Measured
   before the fix: rough steps on a 300 km wide province, 0 of 10 strokes
   kept their look at that zoom. Fix: `FineSnap.cs` (1.5), at most 0.01
   map units whatever the zoom, used by `DrawLineCommand` and `RiverShaper`.
   After: 10 of 10 at every size and zoom tried.
2. **"Smooth fractured" (now Clean steps) did not look as agreed**
   (inferred: same cause). Its small layer has a distance of 0, which leaves
   tiny 10 m wiggles; they failed the gap above even at normal zoom, so the
   app almost always kept the stroke (or a calmer line). The style itself
   matches the gallery's code line by line. No style version change was
   needed: the styles' lines are the same, only the check changed.
3. **Legend: coloured squares without names** (established by a test). The
   names were there, but the legend box is always nearly white and its text
   took the computer's theme colour: in dark mode, white on white. The box
   now sets its own dark text colour (`LegendBox.TextColour`).
4. **River water channel** (`ChannelOutline.cs`, 1.1): now an angular
   fjord, full width at its mouth, narrowing to a sharp tip on land
   (`Taper`, share ^ 0.75 with square roots only). A strait (both ends at
   sea) keeps its full width. Channels carved before keep their shape (they
   are saved as ordinary borders).
5. **Names**: Rough steps (mountains, rough borders), Clean steps
   (political borders).

## Not done in this step
- **Merging provinces made from lone lines turned them into orange lone
  lines**: about 12,000 random merges of such provinces gave correct
  results in the model, so the cause is something specific in the owner's
  drawing. Waiting for his map file; fixed separately.
- Near a channel's land tip, the river's own small wiggles can show beside
  the narrow water (the channel follows a simplified river line). Known limit.
- A closed river (ending where it starts) cannot carve a channel; it is now
  refused with a clear message instead of "too wide for its bends".

## Independent review
A separate session reviewed the change (13 findings): fixed the out-of-date
READMEs and file-format note, the closed-river message, two missing tests
(both ends on land, a river shorter than the width; a zoomed-out line across
an existing province), comment wording ("map units", step numbers, long
lines). Finding 1 (river wiggles near the tip) is written above as a known limit.

## Tests
708 tests passed before the review fixes (Model 456, Presentation 100,
Storage 140, Architecture 22), plus the new ones after. New:
`ZoomedOutDrawingTests.cs`, the dark-mode legend test in `MapModeTests.cs`,
two channel tests in `FeatureBasicsTests.cs`.

## What to try in the app
- Zoom out until the whole continent shows, draw a big province with Rough
  steps, Clean steps or Fjords: it keeps its look (no "Roughness lowered").
- Switch the computer to dark mode and open a map mode: the legend shows names.
- Draw a river from the sea into land with "water channel": a straight-sided
  fjord, wide at the sea, pointed inland.

## Second part (version 0.8.2): the "orange after merge" bug
The project owner sent two map files and two screenshots: two provinces
turned into orange lone lines. Replaying his map showed that the damage
came from **moving** a province, before the merge: the left province had
been moved by about 200 km onto the right one (probably a drag in the Move
tool meant as a selection; steps 10c joins Select and Move into one tool).

**Cause** (established, reproduced on his map and on a small test map):
where the moved outline runs within the snap distance along a neighbour's
border, the border graph keeps one line for both (DuplicateFinder), with
the moved outline's positions. That shared piece could lie a hair inside
the neighbour, so the "neighbours win" rule erased it as if it ran through
the neighbour. The neighbour's ring was left open, the neighbour vanished,
and its other borders became lone lines.

**Fix** (`ProvinceMover.cs`, `ProvinceMoverPieces.cs`): such a piece is kept
when the whole piece (its positions and up to 32 points along each segment)
lies within the snap distance of the neighbour's outline. On his map, 304
moves at different distances: 30 destroyed the other province before the
fix, none after. Test: `MoveProvinceTests.A_province_moved_along_a_round_neighbour_never_destroys_it`
(fails without the fix).

**Known limits** (from the independent review of this part):
- A neighbour narrower than twice the snap distance (8 screen pixels on
  each side at the current zoom) can now be cut by a moved province instead
  of the move being refused.
- The fix relies on DuplicateFinder having merged the two lines; a piece
  near a border it did not merge is judged as before.
- Moving a province so that it only touches a thin strip's edge can leave
  part of the strip empty; this happened before the fix too (found while
  testing) and is left for step 10c's move-tool work.
- A fitted move whose province lands almost entirely on a neighbour can
  leave a short lone line where the fitted outline did not close an area.
