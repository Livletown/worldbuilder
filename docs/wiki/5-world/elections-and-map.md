# Elections and the map

The [election simulator](elections.md) works alone. This page is about what goes from the map to a country, and from its elections to the map.

## Start a country from a state

![A country made from a state](../pictures/elections-from-map.jpg)

1. **World** > **Elections...** > **From a state of the map**. When you already have a country, it is in **Country**.
2. Choose the state, at the date shown on the map.
3. **People counted by**: the attribute that says how many people live in a province. Without one, every province counts for the same.
4. Tick **What makes its people different**: culture, religion, region...
5. **What they elect**: tick the offices of the state that are elected. **New office** adds one to the state, such as a parliament of 100 seats.
6. **Create the country**.

![A state with eight substates](../pictures/elections-from-federation.jpg)

The people get the shares that the provinces have. Each large people of the first trait gets a party of its own. All of it can be changed.

The country is read once: when provinces change hands later, its people stay as they were.

## Elections in the substates

When the state has [substates](states.md), **Substates** is the first trait of the list. A president can then be elected by the electors of each substate, and a senate can have two seats for each: choose **Electors** or **Regions, first takes all** as the **Voting system**, in the page **Elections**.

- A country made before can get them too: page **People**, **+ Add a trait**, then **Substates**.
- A province counts for the substate just under the country, even when it belongs to a county of that substate.
- Each substate likes some parties a little more than the others do, by chance. These are ordinary likings: change them in the page **Parties**.
- The fastest way is a ready-made one: [Historical models](historical-models.md) > United States.

## Elections and offices

An election fills an [office](offices.md) of the state: the same Parliament is an office in the window of offices, and an election in the simulator. The office gives the election its name and its number of seats; change them in one window, and the other follows.

![The election of an office of the state](../pictures/elections-offices.jpg)

First, **State on the map**, at the top of the window, must say which state the country is. Then **+ Add an election**, in the page **Elections**, lists:

| Choice | What it does |
|---|---|
| The offices of the state | An election for an office you already have |
| **New assembly**, **New president** | Adds the office to the state, with its election |
| **From a historical model...** | The offices and the laws of a [historical model](historical-models.md) |
| **Without an office** | An election that stays in this window |

**Holders...** opens the office: who has held it.

An election without an office works too, but nobody can hold it on the map. The page says so in red, and **Create the office** adds it. When several are missing, **Create the offices** adds them all. **Office on the map** ties an election to an office that exists. Only one election of a country can fill an office: choosing it for another election takes it from the first.

From the other side: in the window of [offices](offices.md), **Make it elected...** gives an office an election, and **Elections...** opens the one it has.

## Put the results on the map

![What to put on the map](../pictures/elections-put.jpg)

**Put on the map...**, under the results, then tick what you want:

| Choice | What appears |
|---|---|
| **Elected people, in their offices** | New [characters](characters.md), who hold the office for their term |
| **With their traits** | What the simulation drew for each of them, such as a religion or an estate, as attributes of [characters](characters.md). An age becomes a year of birth |
| **Events on the timeline** | One event for each election, on the [timeline](../4-time/timeline.md) |
| **Ruling party of the state** | A new attribute of states, dated |
| **Provinces, coloured by their votes** | A new attribute of provinces: the first party in each, at the dates of the map |

- **Women**: how many of 100 elected people are women. It is hidden when a trait of the country already says who is a man and who is a woman. Names come from your [name lists](name-lists.md).
- Doing it again replaces what was put before; nothing is doubled. The elected people leave their office first; those you changed or gave something to (a name, a family, notes, a portrait...) stay among the characters, without the office.
- One <kbd>Ctrl+Z</kbd> takes everything back.

![Provinces coloured by their votes](../pictures/elections-map.jpg)

## Give a throne by a vote

In **World** > **Generate people...**, the event **Election** of a throne can take its winner from here: see [Rulers of a throne](generate-throne.md).

## Good to know

- Provinces differ by the traits that come from the map. A country without such a trait gives provinces that differ only by chance.
- Elected people stay until the end of their term: nobody dies in office. After a reform of who can be elected, those who no longer fit leave at the next election.
- People you put in the office yourself keep their seats: the elected people share the others.
- A province that leaves the state loses its colour at the next election.
- At most 5000 people are made at once. For a large parliament, choose one election.

[All pages](../README.md)
