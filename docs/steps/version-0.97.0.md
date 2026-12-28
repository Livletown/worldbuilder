# 0.97.0: parties and offices as real objects of the elections

**Asked by the project owner**: short and long names for parties; hundreds of parties over the years, that end and
replace each other, as proper objects like states and characters; elections tied to the offices of the map; the
chances that people change (a Protestant becomes a Catholic) easy to find, and not mixed with what moves the opinion.

## What was built
- **Names.** A party has a long name and a short one. The short one is written where there is little room.
- **Parties window** (World > Parties..., Shift+F9): every party of every country in the usual list, with folders, tags,
  search and filters; for each one its names, colour, years, tags, notes, supporters and results.
- **One party after another.** In a year, a party takes a new name, splits, merges, joins another, or loses a group.
  The new ones take over its supporters. The window shows where a party comes from and what it became.
- **Hundreds of parties.** The simulation works out only those of the year. The table shows those of the election looked
  at; the chart can be zoomed with the wheel, and dragged.
- **Offices.** An election fills an office of the state and has its name and its seats. The page lists the offices of the
  state, creates the missing ones, and says it when an election has none. The window of offices opens the election.
- **Page Changes**, new: how people pass from one value to another, and what they become after 50 and 100 years.
  The page Chance is now called Opinion; nothing was taken out of it.
- Keys: F9 for Elections, Shift+F9 for Parties. The wiki has a new page for parties and begins the one of elections
  with the idea and a first country in six steps.

## Where
- 1.18: `Party.cs`, `PartyReplacement.cs`, `MapParties.cs`, `SocietyEditingParties.cs`. 1.19: `Likings.cs`, `PartyLuck.cs`.
  1.20: `LinkedOffices.cs`, `CreateOfficesCommand.cs`. 1.5: `PutSocietiesCommand`.
- 3.3: `Parties*.cs`, `Party*.cs`, `ElectionsChanges.cs`, `ElectionsOpinion.cs`, `ElectionsOfficesLink.cs`,
  `CountryOfficesPart.cs`, `FunctionsWindowElections.cs`, `ElectionChartZoom.cs`.
- Map format 1.40, minor: `shortName`, `replaces`, `tags` and `notes` of a party. Older apps keep them without showing them.

## Choices, and why
- The name a party already had becomes its long name: nothing changes in existing maps.
- No switch between short and long names, unlike states: each place takes the name that fits.
- A party stays inside its country, because its supporters are described with the traits of that country. The window
  gathers those of all the countries.
- **Rules 2 of the simulation.** Before, all the parties shared one luck, so a party founded in 1950 changed the history
  since 1900. Now each party has its own. Countries already saved keep rules 1, and so their history; new ones use rules 2.
- "Remove party" (it never existed) and "Dissolved in" (it ends) are two different things, and the window says so.
- An election without an office is still allowed: a country can be tried without a map.

- A party that joins one that exists brings its voters from that year on. This is worked out by the simulation and not
  written in the likes of the party joined, which have no date: the years before stay as they were.

## Review
A separate review found 14 points, all fixed. The main ones: the window closed with an error when the map changed while
the form "Replace, split or merge" was open; a party that joined another did not bring its voters; an empty part
Results did not say why; after an office was renamed, every change of the map ran the whole simulation again; two
elections could fill one office; a state got a Parliament although nothing was ticked.

## What is not done
- Elections of a country without a state cannot be put on the map; the window says so.
- A whole new way of teaching the simulator waits for the project owner's opinion of the wiki.
- Not tried on a Mac (`docs/mac-later.md`).

## What to try in the app
1. World > Elections..., page Changes: choose Religion, change a number, look at What they become.
2. World > Parties..., a party, part Before and after: Replace, split or merge....
3. In a map with states: World > Elections... > From a state of the map, tick what they elect, then Put on the map....
