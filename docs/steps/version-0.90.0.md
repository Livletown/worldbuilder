# 0.90.0: an election simulator

**Asked by the project owner:** a true simulation of elections. The people are in groups with free
characteristics that change by chance at each cycle; elections come back after a set of cycles; votes
depend on the characteristics; two kinds of polls (the true opinion, and polls as in real life); ready
voting laws; who can vote is chosen with blocks to drag; an election is about an office, not a state;
and above all, a window that is easy to understand.

## What was built
- **World > Elections...**, one window. Left: what goes in (People, Parties, Elections, Chance). Right:
  what comes out (chart of the opinion, polls, seats, votes). Every change runs the history again.
- Four ready-made countries, or one read from a state of the map.
- Traits that never change, change by chance (a table, "out of 100 people, how many change"), or grow older.
- Six voting systems, a threshold, seats by region or estate, dated reforms, compulsory voting.
- Blocks for who can vote. Events, swings, surprises, wear of power. Institutes that sample and lean.
- Results on the map: elected people in their offices, events, ruling party, votes of provinces.
- **Map file format 1.37**: the optional "societies" (`docs/file-format.md`, 2.23). Older maps open as before.

## Where
- 1.18 Elections (what is saved), 1.19 Election runs (the simulator), 1.20 Map elections.
- `IWorldCommand` (1.5): values, characters and timeline changed in one undo step.
- `SocietiesJson*.cs` (2.1). `Election*.cs`, `VoterRuleBoard*.cs`, `OutcomeView.cs` and others (3.3, see its README).
- Wiki: `5-world/elections.md` and `5-world/elections-and-map.md`.

## Choices, and why
- Groups of the same kind are counted together, not followed one by one: same result, much faster [established].
- Age grows; it is not drawn by chance: a chance of becoming young again makes no sense.
- Votes are shares by likes (a "multinomial logit", used in the study of elections [established]); the
  strength of each like, swing and surprise was set by eye to look plausible [inferred].
- Only the settings are saved: the same settings and the same luck give the same history. A test
  (`SameHistoryTests`) fails if a later version changes a rule; see the README of 1.19.
- Blocks only for who votes; tables for chances and likes; simple choices for the rest.

## Simplifications
- The votes of a province come from its traits taken one by one, as if they were independent.
- People vote for the party they prefer: no tactical votes, no candidates with their own popularity.
- A government is the parties, nearest to one another, that reach a majority together.
- Elected people stay until the end of their term. A state's people are read once.

## What is not done
- Chances of winning (running the same country many times); votes that weigh more than others; systems
  that mix districts and shares; exporting a country alone to another map.
- Not tried on a Mac: see `docs/mac-later.md`.

## Review
A separate review, without the writer's context, found 18 points. 17 are fixed. The serious ones: a
country and its copy, both put on the map, made a file that could not be saved; two reforms in one year
closed the app; people the user had renamed were lost when results were put again; seats stayed empty
in a region where every party was under the threshold; a long history with growth overflowed.
Not fixed, because the app never makes such IDs: an ID with "|" written by hand in a file confuses the
tables of numbers.

## What to try in the app
1. World > Elections..., "A century of reforms": click on the elections in the chart, one after the other.
2. Page Elections: drag a block into "Who can vote" and look at the seats.
3. File > Demo map, then "From a state of the map", and "Put on the map..." under the results.
