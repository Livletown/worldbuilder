# Report: version 0.81.0, merge tiny provinces (27 December 2026)

The project owner's request: "add an option to merge super tiny provinces with
their neighbours (by detecting them and merging them automatically)". Rivers that
split provinces left many of them. He wants a command he chooses to use, not
something automatic. No change of the map file format.

## What was built
**Edit > Merge tiny provinces...** opens a small window beside the map:
- a number says what "tiny" means: smaller than 2 % of a typical province;
- the provinces found are selected on the map; **Show next** zooms to each one,
  Shift+click takes one out of the selection to keep it;
- **Merge** merges those still selected, in one undo step.

## Where
- `TinyProvinces.cs` (1.5) finds them; `TinyProvinceMerge.cs` chooses the
  neighbours; `MergeTinyProvincesCommand.cs` is the undoable command.
- `TinyProvincesWindow.cs`, `EditingSessionTinyProvinces.cs`,
  `MainWindowTinyProvinces.cs` (3.3): the window.

## Why this way
- "Typical" is the median area, so one huge ocean province changes nothing, and
  the same number suits every map. The smallest provinces, together under 2 % of the
  land, do not count, else many slivers on a small map would hide each other.
- The neighbour on the same side of a river comes first. A river drawn a little
  beside a border leaves a sliver between the two; the old border goes and the
  river becomes the border.
- All the borders are erased in one go: each merge alone searches the whole map
  again (about 0.1 s for 5,000 provinces).

## Choices made without asking (say if you want otherwise)
- 2 % as the first number. The number is not remembered when the window closes.
- The neighbour's name and values stay; those of the tiny province are lost (Undo
  brings them back), as with Merge provinces.
- The neighbour is chosen by its place, not by its state or its values.

## What is not done
- Islets that touch no other province stay: there is nothing to merge them with.
  An island made only of tiny provinces becomes one province, perhaps still tiny.
- Tiny holes without a province (water) are not filled.

## Review
A separate review read the change without knowing its reasons: 6 remarks, all
fixed. The main ones: a tiny province the user chose to keep could lose its name
to a larger sliver merged into it; "Show next" started again from the first after
one was taken out of the selection; an island of hundreds of tiny provinces froze
the window. It also checked 150 random maps with 3 rivers each: every map stayed
correct, and one Undo gave back the same map.

## What to try in the app
1. File > Demo map, tool River with "Cut provinces" ticked: draw along a border,
   a little beside it, crossing it several times.
2. Edit > Merge tiny provinces..., Show next, then Merge.
3. Ctrl+Z: they all come back.
