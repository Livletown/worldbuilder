# Elections and the map

The [election simulator](elections.md) works alone. This page is about what goes from the map to a country, and from its elections to the map.

## Start a country from a state

![A country made from a state](../pictures/elections-from-map.jpg)

1. **World** > **Elections...** > **From a state of the map**. When you already have a country, it is in **Country**.
2. Choose the state, at the date shown on the map.
3. **People counted by**: the attribute that says how many people live in a province. Without one, every province counts for the same.
4. Tick **What makes its people different**: culture, religion, region...
5. **Create the country**.

The people get the shares that the provinces have. Each large people of the first trait gets a party of its own. All of it can be changed.

The country is read once: when provinces change hands later, its people stay as they were.

## Link an election to an office

In the page **Elections**, **Office on the map** ties an election to an [office](offices.md) of the state. The election then has as many seats as that office. Two elections of one country cannot fill the same office. When there is no such office yet, **Create it** adds one to the state.

## Put the results on the map

![What to put on the map](../pictures/elections-put.jpg)

**Put on the map...**, under the results, then tick what you want:

| Choice | What appears |
|---|---|
| **Elected people, in their offices** | New [characters](characters.md), who hold the office for their term |
| **Events on the timeline** | One event for each election, on the [timeline](../4-time/timeline.md) |
| **Ruling party of the state** | A new attribute of states, dated |
| **Provinces, coloured by their votes** | A new attribute of provinces: the first party in each, at the dates of the map |

- **Women**: how many of 100 elected people are women. Names come from your [name lists](name-lists.md).
- Doing it again replaces what was put before; nothing is doubled. The elected people leave their office first; those you changed or gave something to (a name, a family, notes, a portrait...) stay among the characters, without the office.
- One <kbd>Ctrl+Z</kbd> takes everything back.

![Provinces coloured by their votes](../pictures/elections-map.jpg)

## Give a throne by a vote

In **World** > **Generate people...**, the event **Election** of a throne can take its winner from here: see [Rulers of a throne](generate-throne.md).

## Good to know

- Provinces differ by the traits that come from the map. A country without such a trait gives provinces that differ only by chance.
- Elected people stay until the end of their term: nobody dies in office.
- People you put in the office yourself keep their seats: the elected people share the others.
- A province that leaves the state loses its colour at the next election.
- At most 5000 people are made at once. For a large parliament, choose one election.

[All pages](../README.md)
