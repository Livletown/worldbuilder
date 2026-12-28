# 0.101.0: who can be elected

**Asked by the project owner**: limit the people who can be elected to a part of the population, with certain
attributes.

## What was built
- **The rule.** Each law of an election has a second rule, "Who can be elected", made of the same blocks as "Who can
  vote". Without a rule, whoever can vote can be elected, except children.
- **Its effect.** For each seat, a person is drawn among those who fit the rule and who like the party that won it, in
  the region of the seat when there is one. The results show who was elected.
- **The votes.** "People like them" (0 % at first) makes voters prefer parties whose candidates share their traits.
- **On the map.** The elected people carry the traits drawn for them, as attributes of characters; an age gives a year
  of birth, and a trait of men and women gives the sex. After a reform, those who no longer fit leave.
- **Historical models** follow the old rules: men of 30 for the French chambers, landowners in Britain, and in New
  Zealand women who vote but cannot be elected.

## Where
- 1.18 `SittingRule.cs`; 1.19 `Candidates.cs`; 1.20 `MemberTraits.cs`, `SeatWinners.cs`; 1.25 `ModelOffice.Sitters`,
  `SittingAge`; 3.3 `ElectionsOfficesPeople.cs`, `WhoWasElected.cs`.
- Map format 1.42, minor: fields `whoCanBeElected` and `likeThemselves` of a law.

## Choices, and why
- Alone, the rule changes no vote: voters choose parties, as before. So histories of older maps stay the same.
- The draw has its own luck, so it never changes who wins.
- When nobody fits, the seats go to any grown person and the results say so: a law that is too strict must not stop a history.
- By lot, the seats go to those who can vote: a second rule would say the same thing twice.

## Review
A separate review found 20 points. Fixed: children elected when a value of ages went from 0 to 20; British members under
21; senators given to the wrong states by a first election that fills all the thirds; traits changed by the user lost
at the next "Put on the map"; a reform of the regions that sent everybody away; "People like them" too slow with many
parties; words that were wrong for seats drawn by lot or renewed in parts; ages of the Directory, Italy, the French
Senate and the United Kingdom.

## What is not done
- Candidates are not persons before the election: nobody has a popularity of their own.
- Not tried on a Mac (`docs/mac-later.md`).

## What to try in the app
1. World > Elections..., page Elections, tick "Only some people" and drag a block into the rule.
2. Look at "Who was elected" at the end of the results, then move "People like them".
3. Put on the map..., with "With their traits", and open one of the new characters.
