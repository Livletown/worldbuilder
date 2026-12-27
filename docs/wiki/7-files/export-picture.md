# Export a picture

**File** > **Export picture...** (<kbd>Ctrl+E</kbd>) saves the map as you see it: the map mode and the date shown.

![The export window](../pictures/export.jpg)

| Format | For |
|---|---|
| PNG | Showing, sending, printing. Readable everywhere |
| SVG | Changing it in a drawing program such as Inkscape. It has layers |

| Setting | Meaning |
|---|---|
| **Style** | **As on screen**, or **Old map on parchment** (below) |
| **Area** | The whole map, or only the part on screen |
| **Width in pixels** | PNG only: larger means finer |
| **Legend**, **Rivers**, **Cities**, **City names** | What is on the picture |
| **Every date as its own layer** | All the dates in one file. SVG only |
| **Store the attribute values** | The values of each province are written in the file. SVG only |

## Old map on parchment

The map mode keeps its colours, on browned parchment: a frame, coasts, rivers and towns in ink, old letters. Your map itself is not changed.

![A map exported on parchment](../pictures/export-parchment.jpg)

| Setting | Meaning |
|---|---|
| **Title** | Written in an ornate frame above the map. The name of the map file is suggested. Leave it empty for no title. Not added when you drew a title frame yourself |
| **Compass rose and ships** | Placed where the sea is free, and never under the legend. None are added when you drew ships or sea monsters yourself |

- When the [Cartography](../6-look/cartography.md) layer is shown, your drawings and its look (ink, coasts, frame, strength of the map's colours) are kept. When it is hidden, its drawings are not in the picture.
- With only the part on screen, the frame goes round that part, and the title lies at its top.
- In an SVG, the towns drawn in ink do not hold the attribute values of the cities. Those of the provinces are there.

## Good to know

For several map modes: export, choose another map mode, export again.

Not in the picture: flags of states, and the second map mode. Cities and rivers keep the same letters and colours whatever the theme of the app, unless the [Cartography](../6-look/cartography.md) layer or the parchment style draws them.

[All pages](../README.md)
