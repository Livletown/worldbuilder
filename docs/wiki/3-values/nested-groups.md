# Nested groups

Groups inside larger groups: provinces in counties, counties in regions, regions in an empire. One attribute holds all the levels, and each level is a map mode.

![The window of nested groups](../pictures/nested-groups.jpg)

## Make the levels

1. **Map** > **New attribute...**, kind **Nested groups**.
2. Name each level, the largest at the top. **Add a larger level**, **Add a smaller level** and **Insert a level below this one** give more.
3. OK.

## Fill the groups

- With **Paint**: show the level in **Map mode**, then **New value...** makes a group and paints with it.
- Or in the **Selection** tab: select provinces, type the name of a new group and press Enter.

Putting a small group in a larger one takes all its provinces along. In the map mode of a level, a right-click with **Select** selects a whole group.

## Change a group

| You want | Where |
|---|---|
| Rename it, remove it | **Selection** tab, **Rename** and **Remove group** |
| Put it under another larger group, from a date on | **Selection** tab, **Move...** |
| Move it into another attribute | **Move...** also |
| Take a level's group away | **Remove group**: its provinces go to the larger group it was in; the smaller groups inside it are then in no larger group |
| See all groups of a level: search, colour, star, tags | Window of the attribute, **Groups...** |

**Move...** opens a window with two ways: **Under another larger group of this family** or **Into another family, with its smaller groups** (a family is one attribute with its levels).

A move from a date on leaves the history before it as it was. The same window lists the dated moves of the group, and takes one away. For a move into another attribute from the start, **Yes, remove the old groups from this family** confirms that they leave the first one.

## Overlapping groups

**Overlapping groups**, ticked in the window of the attribute, lets a group lie in several larger groups at once: a county claimed by two regions. The map of the larger level shows it striped. The other larger groups are added in **Groups...**, at **Also in**, once its main larger group is set on the map.

## On the map

In the map mode of a small level, the borders of larger groups are thicker. See [Display](../6-look/display.md).

[All pages](../README.md)
