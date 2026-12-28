# 0.94.0: the Elections window, reworked for many traits

**Asked by the project owner**, from the pictures of 0.90.0: the window was not optimised, there will be
many attributes, the conditions took too much room, and Scratch does not look like that.

## What was built
- **Many traits.** The simulation refused more than 20,000 kinds of people: ten traits already passed it.
  Above that number it now follows at most 20,000 rows of people, as a very large poll would. Countries
  that ran before keep exactly the same history.
- **Conditions as in Scratch 3.** Blue hexagons ask a question, green ones (and, or, not) hold others on the
  same line, dark hexagons are empty places. A question is one short line: its trait and its values are
  chosen in lists, however many there are. The palette is one line, whatever the number of traits.
- **People.** A thin line for each trait; only the open one takes room.
- **Parties.** The table folds by trait and still shows where the values of each one stand; a search box; the
  names of the parties stay in view, upright when there are many; a party's settings open under the table.
- **Elections.** One button for each election, the settings in half as many lines, the voting system in a list.
- **Who voted what.** One trait at a time when there are many, the one that divides the voters most first.
- No change in the map file format.

## Where
- 1.19: `FollowedPeople.cs`, `FollowedBalance.cs`, `Kinds.cs`, `TraitVotes.Division`. 1.18: `VoterRuleEditing` (`Wrap`, `Unwrap`, `FirstIncomplete`).
- 3.3: `RuleHexagon.cs`, `RuleRows.cs`, `RuleStack.cs`, `PickList.cs`, `LeaningMarks.cs`, `VotesByTrait.cs`, and the pages.

## Choices, and why
- The shapes were compared with blocks drawn by Scratch's own open source code, then written again. The
  colours are a little darker than Scratch's, so that white writing stays readable [measured: 4.5 to 1 or more].
- One difference on purpose: a long condition goes on in a second row instead of leaving the window at the right.
- Following 20,000 rows is a sample: a share of 30 % is right to about 0.3 points at the start [established].
  `FollowedBalance.cs` keeps the shares from drifting: with 14 traits and five histories each, 30 % ended
  between 29 and 32 % after 200 years, and between 28 and 35 % after 1,500 years [measured]. A test
  compares it with the exact count over 50 years.

## Review
A separate review found no crash. Fixed after it: small groups (nobles) vanished in countries with many traits;
a small country that grew kept its few first rows; Undo was lost when a list of values was open; "and", "or", "not"
could be piled up deeper than a file allows; the list of values opened again at each return to the page; one change
in a long table of parties made it all again; Escape did not give up a drag; empty lists said nothing; nothing showed
that a long run was under way.

## What is not done
- What fewer than one person in a thousand has may still disappear by chance in a country with many traits
  (the wiki says so).
- The largest countries stay slow: 20 traits, 400 cycles and 10 parties take about 20 seconds. The old results stay
  in view meanwhile, with a message.
- Not tried on a Mac (`docs/mac-later.md`).

## What to try in the app
1. World > Elections..., page Elections: click on the blue block, tick values, then click on **or**.
2. Drag **not** onto a question; click on the word **and** to turn it into **or**.
3. Page People: add ten traits. Page Parties: fold, unfold, find.
