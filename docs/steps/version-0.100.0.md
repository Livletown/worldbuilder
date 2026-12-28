# 0.100.0: elections by substates, and historical models

**Asked by the project owner**: a president and a senate in the style of the United States, with the substates that
exist on the map; models of elections from very different historical settings, organised as a tree, that fit the
states and the substates of the map.

## What was built
- **Substates.** The people of a state are told apart by substate, in a new country or in one made before.
- **Laws.** Electors (each region gives all its electors to its first party), regions where the first takes all the
  seats, seats drawn by lot, the same number of seats for each region or numbers written by hand, and assemblies
  renewed by halves, thirds...
- **42 historical models**, from Rome and Athens to today, in a tree sorted by time, place, who votes or how votes
  count, with a search. Each says what it simplifies and links to its page of Wikipedia.
- **Fitting.** A model is given to a state or to a country that exists: each of its offices becomes an office of the
  state, a new one, or changes the law of an election from a year on; each trait it needs is answered by a trait of
  the country, by the map, or added. Nothing that exists is replaced, and one undo takes all of it back.

## Where
- 1.18 `ElectionLaw.cs`; 1.19 `RegionSeats.cs`, `Chamber.cs`, `UsualNumbers.cs`; 1.20 `Substates.cs`, `MapTraits.cs`,
  `LocalTastes.cs`; new subset 1.25 HistoricalElections; 3.3 `ElectionsOfficesRegions.cs`, `RegionResults.cs`,
  `HistoricalModel*.cs`, `ElectionsWindowModels.cs`.
- Map format 1.41, minor. A model is not saved: what it makes is an ordinary country.

## Choices, and why
- Laws, terms, seats and who could vote follow history; the shares of the people and who likes which party are
  estimates set by eye, and the window and the wiki say so.
- Factions that had no name (Venice, the Conclave) are given plain ones.
- A handful of real electors stands for 1 or 2 people in 100, because the simulator counts people in groups.
- Electors: a tie between parties is broken by the votes, not by the House of Representatives.
- Adding a trait changes the luck of a country, so its history may change from the start.

## Review
A separate review found 27 points. Fixed: an office ticked later did not get the substates it needs; a new law for an
election without an office changed the seats of the years before; seats chosen by hand gave an empty assembly when the
trait changed; a second trait of ages stopped the simulation; a level of substates that told nobody apart hid the next
ones; a condition to vote vanished when the trait had other names; choices were lost when the map changed; ten details
of history (Rome, Prussia, the German Empire, Austria, Japan, the Third Republic...).

## What is not done
- With more than 100 substates and land held directly by the state, the smallest substates count with that land.
- Votes in several stages, veto, weighted votes and reigns until death are simplified, and each model says it.
- Not tried on a Mac (`docs/mac-later.md`).

## What to try in the app
1. World > Elections..., A historical model, choose a state with substates, then United States.
2. The same with Venice or Athens; Sort by > How votes count.
3. In a country that exists: Country > Historical models..., and make one of its elections change from a year on.
