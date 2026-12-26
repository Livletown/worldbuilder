# Attributes

An attribute is something a province or a city can have: culture, religion, population. You invent them. Each one becomes a [map mode](map-modes.md).

![The window of an attribute](../pictures/attribute.jpg)

## Make one

**Map** > **New attribute...**, or **New...** in the **Attributes** tab.

1. Type its name.
2. Choose its **Kind** (below). The kind cannot be changed later.
3. Fill in what the kind asks, then OK.

| Kind | For | On the map |
|---|---|---|
| **Category** | One choice in a list: culture, religion | One colour per choice |
| **Number** | A quantity: population, wealth | A scale between two colours |
| **Text** | A free remark | One colour for all provinces that have a text |
| **Yes / no** | Coastal? Walled? | Two colours |
| **Nested groups** | Counties inside regions | One map mode per level, see [Nested groups](nested-groups.md) |
| **States** | Kingdoms and vassals | See [States](../5-world/states.md) |

For a number, the low end and the high end set the scale: a value below the low end keeps the low colour.

## Change or remove one

In the **Attributes** tab, choose it, then **Edit...** or **Delete**. Removing a choice also takes it away from the provinces that have it. <kbd>Ctrl+Z</kbd> brings everything back.

## Many attributes: tags and hiding

- **Tags** are words you give to an attribute or a group, separated by commas. The list beside **Map mode** then shows only the map modes with one tag; it is there once something has a tag.
- **View** > **Hide by tag...** hides everything that has a tag.
- **Hidden**, in the window of an attribute, leaves it out of the lists. Its values stay. **View** > **List hidden items** lists it again.

## Characters and states have attributes too

The religion of a person, the political system of a state: they are made in the windows [Characters](../5-world/characters.md) and [States](../5-world/states.md), part Attributes.

[All pages](../README.md)
