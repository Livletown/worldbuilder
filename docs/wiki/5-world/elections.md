# Elections

Simulates the elections of a country over a whole history. You say who its people are, which parties they like and what the laws are. The app then makes the people change year after year, and holds the elections, with polls in between.

**World** > **Elections...**. It works alone, without any map. To begin with a state of your map, or to put the results on it, see [Elections and the map](elections-and-map.md).

![A country, its opinion and its parliament](../pictures/elections-people.jpg)

At the left is what you decide, in four pages. At the right is what happens. Every change at the left runs the history again at once, and <kbd>Ctrl+Z</kbd> takes it back.

## Start

![The first page](../pictures/elections-start.jpg)

Click on one of the ready-made countries. All of it can be changed afterwards.

| Country | What it is good for |
|---|---|
| Modern democracy | Four parties, a parliament and a president, polls |
| A century of reforms | Rich men vote first, then all men, then everybody |
| Estates of a kingdom | Nobles, clergy and commoners send the same number of deputies |
| Almost empty | Building your own, piece by piece |

**From a state of the map** reads the people of one of your [states](states.md) instead.

A map can hold several countries. The list at the top of the window goes from one to another, and **Country** copies, renames or removes one, or makes a **New country**.

## People

The people are not followed one by one. They are counted in groups, and everybody in a group does the same. You choose how many people make a group: small groups give a finer history.

A cycle is the time between two looks at the people. At each cycle some of them change, the opinion moves and polls are published.

**+ Add a trait** adds something that makes people different: religion, work, region, species... Click on a trait to open it. Its values each have a share of the people at the start. That share can be **the same for everybody**, or different for each value of another trait: more believers in the North, for example.

There can be as many traits as you want. When they make more than 20,000 combinations (eight traits of four values, for example), the window follows at most 20,000 groups of people, like the people asked in a very large poll. The large groups stay right, but what fewer than one person in a thousand has may disappear by chance. With twenty traits and hundreds of years, the results take up to half a minute.

A trait changes in one of three ways:

| Do people change? | What happens | For |
|---|---|---|
| **Never** | People keep it all their life | A region, a caste |
| **By chance, at each cycle** | Some people move from one value to another | A religion, a job |
| **By growing older** | Everybody goes from one value to the next, dies after the last one and is born in the first one | Generations |

For a trait that changes by chance, a table asks: out of 100 people, how many change in one cycle? Each line is what people are, each column what they become. **Follow others** makes large groups attract more people than small ones.

## Parties

![Who likes which party](../pictures/elections-parties.jpg)

1. **+ Add a party**. Click on its name to change its name, its colour, its place, or the years when it was founded and dissolved.
2. In the table, drag in a box. To the right, these people like the party; to the left, they do not.

What a person feels is the sum of the lines they belong to: **Everybody**, then their age, their work, their religion... The column **Go and vote** says who takes part more often than others.

### With many traits

![Fourteen traits and eight parties](../pictures/elections-many.jpg)

The table is folded: one line for each trait. The small marks show where its values stand, green for those who like the party, red for those who do not. Click on a trait to unfold it, use **Unfold all** and **Fold all**, or write a few letters in **Find**.

## Elections

An election is about an office, not about a country: a parliament, a president and a mayor each have their own laws and their own calendar. They share the same people and the same parties. **+ Add an election** makes one more.

![Who can vote, in blocks](../pictures/elections-laws.jpg)

### Voting system

| Choice | What it does |
|---|---|
| **One round** | For one seat. The first wins, even without a majority |
| **Two rounds** | For one seat. Without a majority, a second round between the first two |
| **Proportional** | Each party has its share of the seats |
| **Proportional with a bonus** | The first party gets extra seats, the others share the rest |
| **Districts, one round** | One seat for each district: the first there wins it |
| **Districts, two rounds** | The same, with a second round |

**Threshold**: a party with a smaller share of the votes in the whole country gets no seat, unless all the parties of a region are that small. Seats can be counted **for the whole country**, or apart for each region, each estate or any other trait.

### Who can vote

Without any block, everybody votes. Drag a block into the rule, or click on it.

- A blue block asks one question about a trait. Its round fields open lists: one for the trait, one where you tick the values. A click on **is** turns it into **is not**.
- The green blocks **and**, **or** and **not** join questions, and can be put inside one another. Drop one on a question to take it in, then drop another question in its empty place.
- A click on the word of a green block changes it. **Take this word away, keep the rest** keeps what is inside.
- Drag a block out of the rule to remove it. The Escape key gives a drag up.

The line under the blocks says how many of the people can vote. With **They must vote**, almost all of them do.

### Reforms

**+ Reform** changes the laws from a year on: another way to count, a longer term, a larger right to vote.

**Its winners govern the country**: tick it for the election that makes the government. Those in power lose support with time.

## Chance

![Chance and polls](../pictures/elections-chance.jpg)

| Slider | What it does |
|---|---|
| **Swings** | Parties slowly come into fashion and go out of it |
| **Surprises** | Scandals and successes strike one party suddenly |
| **Wear of power** | Those who govern lose support |
| **Local touch** | Districts differ from one another |
| **Turnout** | How many of those who can vote do it |

**+ Add an event** writes your own: a war won, a famine. It moves the opinion about one party from that year on, among everybody or some people only, and is slowly forgotten.

**Roll again**, at the top, keeps the country and changes the luck. The same luck always gives the same history.

## Two kinds of polls

The chart shows both, for the election chosen above it:

- the lines are the true opinion: how people would really vote at that time. Nobody in the country knows it;
- the dots are the **Published polls**. Like real ones, they ask only a few people, and each institute leans a little to one side.

**Institutes**, **Each asks** and **Lean**, in the page **Chance**, say how many polls there are and how wrong they are. With no institute there are no polls, as before the 20th century.

The list above the chart shows other things too: the seats won, who takes part, the number of people, the people by trait.

## Results

Click on an upright line of the chart, or use the arrows, to see an election: its seats, its votes, what changed since the one before, what the last polls said, who governs, and which events counted.

**Who voted what, by** shows the votes of each age, religion or region. With many traits it shows one at a time: the list begins with the one that divides the voters most.

## Good to know

- The first election is held after one whole term.
- A term is rounded to whole cycles: with cycles of 2 years, a term of 5 years cannot be exact.
- The map keeps the settings, not the results: they are worked out again each time the window opens.
- At each election people vote for the party they prefer. Nobody votes for a second choice to stop a third, except in a second round.
- Candidates have no name or face of their own: the opinion is about parties.
- Results are possible histories, not forecasts of a real country.

[All pages](../README.md)
