# 1.18 Elections

**What it does.** Says what an election system IS, as it is saved with the map (format 1.37): a `Society` (a country's people, their `Trait`s such as religion or generation, its `Party`s, what moves opinion, its polls) and the `OfficeElection`s held in it, each for an office of one or several seats, with its own dated `ElectionLaw`s. `VoterRule` is the tree of blocks that says who can vote; `VoterRuleEditing` moves its blocks. `SocietyEditing` changes a society while keeping it whole (a removed trait leaves every table and every block). `PartyReplacement` ends parties in a year and gives their supporters to those that follow (new name, split, merger); `JoinedParties` says whose supporters a party has in a year; `MapParties` finds a party, and its heirs, in all the countries of the map. `SocietyCheck` says what is missing before it can run. `ReadySocieties` makes the ready-made examples.

**What it may use / must not do.** May use 1.1 (IDs, unknown fields) and 1.3 (colours). It runs nothing (that is 1.19) and knows neither the map (1.5 holds the societies) nor the offices (1.9): an election only keeps the ID of its state and of its office.

**Why it is built this way.** An election is about an OFFICE, not about a state (the project owner's words): a country can elect a parliament and a president with different laws, but its people and its parties are the same. So the people are described once, and the elections are a list.

All the grids of numbers (starting shares, chances of changing, who likes which party) are one simple class, `NumberTable`: a number under a key made of IDs, 0 when nothing is written. A value or a party can then be added or removed without reshaping any grid.
