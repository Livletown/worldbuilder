# 1.19 Election runs

**What it does.** Runs a `Society` (1.18) from its first year to its last one: `ElectionRun.Of` gives an `ElectionHistory` with the people, the true opinion, the published polls, the events and the elections of every cycle.

At each cycle, with the settings of that year (`SettingsInTime`, 1.18), in this order: people change, age, die and are born (`Population`, `PeopleMoves`, `PeopleAges`); opinion moves (`Opinion`); everybody "votes" once in silence, which is the true opinion (`Ballot`); institutes publish polls about it (`Polls`); and where a term is over, a real election is held: `Ballot`, then votes become seats (`SeatCount`, `SeatShares`, `Districts`, `RegionSeats` for electors and senates; `Chamber` keeps the seats that are not renewed), a person is drawn for each seat among those who can be elected (`Candidates`), then a government forms (`Coalition`).

**What it may use / must not do.** May use 1.1, 1.3, 1.10 (`SeededRandom`) and 1.18. It changes nothing and saves nothing.

**Why it is built this way.** Groups of the same kind are counted, not followed one by one (`Population.cs`); with many traits there are too many kinds, and at most 20,000 rows of people are followed instead (`FollowedPeople.cs`), kept true to the country by `FollowedBalance.cs`. All luck comes from one number, the seed, and each kind of luck has its own stream (`Luck.For`), so asking more people in polls never changes who wins. Since rules 2 (0.99.0) each party also has its own luck (`PartyLuck`): one more party in 1950 changes nothing before 1950. Only the parties of the year are worked out (`Likings`), so hundreds of them over a history cost little. Exponentials and logarithms are written in plain arithmetic (`PlainNumbers`), so Windows and macOS give the same history (repository rule 7).

**If you change a rule of the simulation**, the histories of existing maps change: raise `Society.RulesNow` and say it in the step report. A test (`SameHistoryTests`) fails to remind you.
