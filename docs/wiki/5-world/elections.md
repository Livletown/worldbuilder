# Elections

Simulates the elections of a country over a whole history. You say who its people are, how they change, which parties they like and what the laws are. The app makes the people live year after year, and holds the elections, with polls in between.

**World** > **Elections...** (<kbd>F9</kbd>). It works alone, without any map. To begin with a state of your map, or to put the results on it, see [Elections and the map](elections-and-map.md).

![A country, its people and its parliament](../pictures/elections-people.jpg)

At the left is what you decide, in five pages. At the right is what happens. Every change at the left runs the history again at once, and <kbd>Ctrl+Z</kbd> takes it back.

## The idea

| Page | The question it answers | Example |
|---|---|---|
| **People** | Who lives there? | 60 of 100 are Believers, 45 of 100 are Workers |
| **Changes** | What do they become? | Each year, 1 of 100 Believers stops believing |
| **Parties** | Who likes which party? | Believers like the Conservatives |
| **Elections** | What do they elect, and how? | A parliament of 300 seats every 4 years; children do not vote |
| **Opinion** | What else moves the votes? | Fashions, scandals, a war won |

Then the app repeats the same thing until the last year. At each cycle:

1. some people change, grow older, die or are born;
2. the opinion moves, and institutes publish polls;
3. when a term is over, people vote, the votes become seats, and a government is made.

A cycle is one year, unless you choose otherwise in the page **People**.

So in this example the Conservatives slowly lose their voters, without anybody changing their mind about them: there are fewer Believers.

## Your first country, in six steps

1. Open the window and click on **Modern democracy**. Its results are at the right already.
2. Click on an upright line of the chart: this is an election. Its seats and its votes are under the chart.
3. Page **Changes**: choose **Religion**. Type 5 in place of 1, in the line Believers. Look at **What they become**, then at the lines of the chart.
4. Page **Parties**: in the line Workers, drag to the right in the box of the Greens. They win votes at once.
5. Page **Elections**: choose another **Voting system**. The votes stay the same, the seats do not.
6. **Roll again**: the same country, with another luck. What comes back each time is what you decided; what differs is chance.

## Start

![The first page](../pictures/elections-start.jpg)

Click on one of the ready-made countries. All of it can be changed afterwards.

| Country | What it is good for |
|---|---|
| Modern democracy | Four parties, a parliament and a president, polls |
| A century of reforms | Rich men vote first, then all men, then everybody |
| Estates of a kingdom | Nobles, clergy and commoners send the same number of deputies |
| Almost empty | Building your own, piece by piece |

**From a state of the map** reads the people and the offices of one of your [states](states.md) instead. **A historical model** gives elections as they were held once, from the Council of Athens to today: see [Historical models](historical-models.md).

A map can hold several countries. The list at the top of the window goes from one to another, and **Country** copies, renames or removes one, or makes a **New country**.

## People

The people are not followed one by one. They are counted in groups, and everybody in a group does the same. You choose how many people make a group: small groups give a finer history.

**+ Add a trait** adds something that makes people different: religion, work, region, species... When the country is a state of the map, the list also offers what its provinces know: its substates, their religion, their culture. Click on a trait to open it. Its values each have a share of the people at the start. That share can be **the same for everybody**, or different for each value of another trait: more believers in the North, for example.

This page says how the people are in the first year. **Changes...**, under a trait, leads to what they become later.

There can be as many traits as you want. When they make more than 20,000 combinations (eight traits of four values, for example), the window follows at most 20,000 groups of people, like the people asked in a very large poll. The large groups stay right, but what fewer than one person in a thousand has may disappear by chance. With twenty traits and hundreds of years, the results take up to half a minute.

## Changes

![Believers who stop believing](../pictures/elections-changes.jpg)

How people pass from one group to another: a Protestant becomes a Catholic, a farmer becomes a worker. Choose a trait, then how it changes:

| Do people change? | What happens | For |
|---|---|---|
| **Never** | People keep it all their life | A region, a caste |
| **By chance, at each cycle** | Some people move from one value to another | A religion, a job |
| **By growing older** | Everybody goes from one value to the next, dies after the last one and is born in the first one | Generations |

**By chance, at each cycle**: each line of the table is what people are, each column what they become. A 2 in the line Protestants and the column Catholics means: at each cycle, 2 Protestants out of 100 become Catholics. The rest stay.

- The chances can be the same for everybody, or different for each value of another trait: more conversions in the towns, for example.
- **Follow others**: at 0 %, the table alone decides. At 100 %, people go to a value in proportion to how many already have it: large religions grow and small ones may vanish.

**By growing older**: write how many years each age lasts.

**What they become** shows the shares at the start, in the middle and at the end. **See every year** draws them on the chart.

## Parties

![Who likes which party](../pictures/elections-parties.jpg)

In the table, drag in a box. To the right, these people like the party; to the left, they do not.

What a person feels is the sum of the lines they belong to: **Everybody**, then their age, their work, their religion... Each point doubles the chance of a vote. To make people like other parties later, see "Settings that change through the history" below. If Workers have +1 for one party and 0 for the only other one, two Workers out of three vote for the first. The column **Go and vote** says who takes part more often than others.

**+ Add a party** makes one more. A click on its name opens its **Long name**, its **Short name**, its colour, its place, and the years when it was founded and dissolved. The table shows the parties that exist in the year of the election at the right: go to another election, and it follows. When you have chosen a year for the settings, it shows the parties of that year.

Splits, mergers, tags and the list of all the parties are in a window of their own, **All parties...**: see [Parties](parties.md).

### With many traits

![Fourteen traits and eight parties](../pictures/elections-many.jpg)

The table is folded: one line for each trait. The small marks show where its values stand, green for those who like the party, red for those who do not. Click on a trait to unfold it, use **Unfold all** and **Fold all**, or write a few letters in **Find**.

## Elections

An election is about an office, not about a country: a parliament, a president and a mayor each have their own laws and their own calendar. They share the same people and the same parties.

**+ Add an election** makes one more. When the country is a state of the map, its [offices](offices.md) are in this list: see [Elections and the map](elections-and-map.md).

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
| **Regions, first takes all** | In each region, the first party takes all the seats at stake there, as for the Senate of the United States |
| **Electors** | For one seat. Each region has electors, all for the first party there, and the most electors win, as for the President of the United States |
| **By lot** | Nobody votes: the seats are drawn among those who could, as in Athens |

**Threshold**: a party with a smaller share of the votes in the whole country gets no seat, unless all the parties of a region are that small. Seats can be counted **for the whole country**, or apart for each region, each estate or any other trait.

### Seats for each region

A region is any trait of the people: the substates of the map, provinces, estates, religions. In the list **for the whole country**, choose **for each of:** and a trait. Then say how its seats are counted: **by its people**, **by its voters**, **the same number each**, or **numbers I choose**, with a box for each region.

**for each before the others are shared** gives some seats, or electors, to every region first: small regions then weigh more than their people.

![A president elected substate by substate](../pictures/elections-president.jpg)

### Seats renewed in parts

**Each time, renew** a part of the seats only: **a third** every two years, for example, so that each seat lasts six years. The results show what was won this time and the whole assembly.

![A senate renewed by thirds](../pictures/elections-senate.jpg)

### Who can vote

Without any block, everybody votes. Drag a block into the rule, or click on it.

- A blue block asks one question about a trait. Its round fields open lists: one for the trait, one where you tick the values. A click on **is** turns it into **is not**.
- The green blocks **and**, **or** and **not** join questions, and can be put inside one another. Drop one on a question to take it in, then drop another question in its empty place.
- A click on the word of a green block changes it. **Take this word away, keep the rest** keeps what is inside.
- Drag a block out of the rule to remove it. The Escape key gives a drag up.

The line under the blocks says how many of the people can vote. With **They must vote**, almost all of them do.

### Who can be elected

Whoever can vote can be elected, except children. To choose others, tick **Only some people** and build a rule with the same blocks: men of 30 and more, landowners, one religion only.

![Who can be elected, in blocks](../pictures/elections-sitting.jpg)

- Voters still vote for parties. For each seat, a person is then drawn among those who can be elected and who like the party that won it. When the seats belong to regions, this person lives there if possible.
- **Who was elected**, at the end of the results, says what these people are: the first five traits, then **Show the others**. [On the map](elections-and-map.md), they carry the same traits.
- **People like them** makes the rule change the votes too: the more it is, the more voters prefer a party whose candidates have their class, their religion or their region. At 0 %, the rule changes no vote.
- With **By lot**, the seats are drawn among those who can vote, so there is no second rule.
- When nobody in the country fits the rule, the seats go to any grown person, and the results say so.

![An assembly of men, elected by men and women](../pictures/elections-who-was-elected.jpg)

### Reforms

**+ Reform** changes the laws from a year on: another way to count, a longer term, a larger right to vote.

**Its winners govern the country**: tick it for the election that makes the government. Those in power lose support with time.

## Opinion

![What moves the opinion](../pictures/elections-opinion.jpg)

The people and what they like decide most of a vote. This page adds the rest: what makes the opinion move although nobody changed.

| Slider | What it does |
|---|---|
| **Swings** | Parties slowly come into fashion and go out of it |
| **Surprises** | Scandals and successes strike one party suddenly |
| **Wear of power** | Those who govern lose support |
| **Local touch** | Districts differ from one another |
| **Turnout** | How many of those who can vote do it |

Each of them can become stronger or weaker with time: see "Settings that change through the history" below.

**+ Add an event** writes your own: a war won, a famine. It moves the opinion about one party from that year on, among everybody or some people only, and is slowly forgotten.

**Roll again**, at the top, keeps the country and changes the luck. The same luck always gives the same history.

## Settings that change through the history

![Another wear of power from 1980 on](../pictures/elections-years.jpg)

A country is not the same after a hundred years: workers may leave a party for another, a ruling party may lose its voters faster, people may stop voting.

1. On the page **Changes**, **Parties** or **Opinion**, click on **+ Year**, at the right of the names of the pages. A line of years appears. Type the year you want in its box.
2. Set what is different in that year, as you would for the start.
3. Look at the results at the right: they show the election nearest to that year.

The app goes from one year to the next little by little. When **Wear of power** is 2 at the start, in 1900, and 6 in 1980, it is 4 in 1940. After the last year, it stays.

- Set only what changes. What is pale is not set in that year: it follows the years before and after. The tick box beside each setting says the same.
- To keep something as it was until 1950, tick its box in 1950. It then changes only after that year.
- For a sudden change, take two years that follow each other: tick the box in 1949, and set the new number in 1950.
- To take something back, untick its box.
- **From the start** and the years lead from one to another. The cross beside a year removes it with its settings.
- A year must come after the first year of the history. If you make the history begin later, the years before it are kept, but not used.

![Who likes which party in 1980](../pictures/elections-years-parties.jpg)

In the table of the parties, the tick box is for the whole line of a trait, even when it is folded; it shows a small square when only some of its likings are set. For one liking alone, click on it with the right button. In the page **Changes**, a year has one more setting: how much the country grows.

Four things stay the same for the whole history: the people of the first year, the length of a cycle, how long an age lasts, and how a trait changes (never, by chance or by growing older). The laws have their own way: see "Reforms" above. For a sudden shock that is forgotten later, add an event in the page **Opinion** instead.

## Two kinds of polls

The chart shows both, for the election chosen above it:

- the lines are the true opinion: how people would really vote at that time. Nobody in the country knows it;
- the dots are the **Published polls**. Like real ones, they ask only a few people, and each institute leans a little to one side.

**Institutes**, **Each asks** and **Lean**, in the page **Opinion**, say how many polls there are and how wrong they are. With no institute there are no polls, as before the 20th century.

The list above the chart shows other things too: the seats won, who takes part, the number of people, the people by trait.

### A long history

![Forty years of a history of five centuries](../pictures/elections-zoom.jpg)

Turn the wheel over the chart to see fewer years, wider; drag it to go to other years. **All years** shows the whole history again. The name of a party that ended is written where its line stops, when there is room.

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
