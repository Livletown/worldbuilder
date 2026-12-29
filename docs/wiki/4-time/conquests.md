# Conquests

What each state gained and lost between two dates: conquests, annexations, new vassals. In a war, also the front and how it moved. **View** > **Conquests...**

![The war of 1066 on the map](../pictures/conquests-map.jpg)

The map needs [states](../5-world/states.md) that hold provinces, and at least one [date](dates.md) at which a province changes state.

## The two dates

Choose **From** and **To**. The map then shows this comparison until you close the window or choose a map mode.

**To** is the date of the map. <kbd>Page Down</kbd> goes to the next date, and the comparison moves with it. When the map is at its start, where nothing comes before, the window goes to the last date, and back when you close it.

![The window](../pictures/conquests.jpg)

## The colours

| **Colours** | What you see |
|---|---|
| **Who gained it** | The colour of the state that gained the land, with stripes of the one that lost it. A new vassal has stripes of its own colour in its overlord's |
| **How** | One colour for each kind of change |
| **When** | Pale yellow for the first changes, dark red for the last |

Land that did not change is pale.

A click on a state in the list shows its changes alone. +12 is land gained, −3 land lost; "vassals" counts the land of states that came under it or left it.

## The kinds of change

Remove a tick to leave a kind out. The app works them out from the states, their [overlords](../5-world/overlords.md) and their [relations](../5-world/relations.md):

| Kind | When |
|---|---|
| Conquered in a war | A war was fought with its owner, or its owner's overlord, since the date before |
| Annexed whole | Its state has no land left |
| Gained without a war | No war is written: sold, inherited, given |
| Became a vassal | Its state came under an overlord |
| Changed overlord | Its state passed to another overlord |
| Became independent | Its state left its overlord, or is new and broke away |
| Replaced by a new state | Its state vanished, and a new one holds the land |
| Empty land taken, Left empty | It belonged to nobody before, or after |

A province lost and won back between the two dates did not change.

## The fronts

Two states at war have a front. Write the war first: **World** > **States...**, part Relations.

| Tick | What it draws |
|---|---|
| **Front lines** | Thick line: the front reached, its teeth on the side of the enemy who drew back. Dashed line: the front before the war, or at the first date when the war was already going on |
| **Arrows** | Where the land was taken, from the old front |
| **Each date between** | The front at every date of the war, in thin dashed lines |
| **Without a war too** | A front also between states that took land from each other with no war written |

Under **Relations that are wars**, tick the kinds of relation that are wars. Those with a name like War, Guerre or Rebellion are ticked already.

The front comes from the dates of the map. To see a war move, make several [dates](dates.md) during it and give the provinces taken at each one.

Several wars between the same two states make one front, from before the first war to after the last one.

## In a picture

[Export](../7-files/export-picture.md) while the window is open: the picture shows the comparison, with its fronts, arrows and legend.

## Limits

- Between two dates, the app cannot tell a conquest from a sale made after the peace: it calls both conquered when a war was fought since the date before.
- States on both sides of the sea have arrows, but no front line.
- The arrows show where land changed hands, not the road of an army.
- Nothing here is saved in the map: the next time, choose the dates again.

[All pages](../README.md)
