# Select, move, copy

First select, then act on the selection. The tool is **Select** (<kbd>S</kbd>).

## Select

| You do | You get |
|---|---|
| Click a province, a city, a river or a line | It is selected |
| Shift + click | One more in the selection, or one less |
| Drag round provinces | All of them |
| Right-click | The whole group or state of the province, when the [map mode](../3-values/map-modes.md) shows groups or states |
| <kbd>Ctrl+A</kbd> | Everything |
| <kbd>Ctrl+Shift+A</kbd> | Nothing |

**Lasso** in the bar: a drag draws a free shape instead of a rectangle.

## Move

Drag a selected province: the whole selection moves. **Fit when moved**, in the bar: on arrival, the provinces take the borders of those they touch, so no gap is left. Selected cities, rivers and lone lines move with them.

## Copy, cut, paste

<kbd>Ctrl+C</kbd>, <kbd>Ctrl+X</kbd> and <kbd>Ctrl+V</kbd>, as in other programs. The copies land where the mouse is, only in empty space, and keep their values. Provinces only: not cities, rivers or lone lines.

## Merge

**Edit** > **Merge provinces** (<kbd>Ctrl+M</kbd>): the selected provinces become one. It keeps the name and the values of the first one you selected.

## Merge tiny provinces

Rivers that cut provinces can leave slivers. **Edit** > **Merge tiny provinces...** finds them all and merges them with their neighbours. It never happens by itself.

![Merge tiny provinces](../pictures/merge-tiny-provinces.jpg)

1. Choose what is tiny: **Smaller than** 2 % of a typical province, or another number. The provinces found are selected on the map.
2. **Show next** zooms to them, one after the other. Shift + click one to keep it. **Select them again** takes them all back.
3. Click **Merge**.

- Each one joins a neighbour, which keeps its name and its values: first one on the same side of a river, then one that is not tiny, then the one with the longest shared border.
- A province that touches no other, such as an islet, stays. An island made only of tiny provinces becomes one province.
- One <kbd>Ctrl+Z</kbd> brings them all back.

## Fit to neighbours

**Edit** > **Fit to neighbours**: the selected provinces take the borders of the provinces they touch. Use it when a gap or an overlap is left after a move. **Fit now**, in the bar, does the same.

## Mirror

**Edit** > **Mirror left-right** or **Mirror up-down**. Rivers, cities and lone lines are not mirrored.

## Resize, stretch, turn

Pick **Transform** (<kbd>T</kbd>):

![The handles of the Transform tool](../pictures/transform.jpg)

| Handle | What it does |
|---|---|
| Square at a corner | Resizes; with Shift, stretches freely |
| Square on a side | Stretches one way |
| Round | Turns; with Shift, by steps of 15 degrees |

**Redraw borders**, in the bar: styled borders are made again at the new size, instead of being stretched.

## Delete

<kbd>Delete</kbd> removes the selected provinces, cities, rivers and lines.

[All pages](../README.md)
