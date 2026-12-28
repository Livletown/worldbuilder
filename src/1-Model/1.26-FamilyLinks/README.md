# 1.26 Family links

**What it does.** Finds the ways to tie two people of the map (0.106.0, the project owner's request), and makes the one that is chosen. `KnownLink` says how they are tied today. `LinkFinder` lists the ideas (`LinkIdea`): a wedding between them or their relatives, new common ancestors, one who descends from the other, a child together, an adoption. `LinkMaker` makes one idea: the wedding and the people missing (`LinkBuilder*.cs`). `CouplesCheck` refuses a link that makes close relatives of a husband and wife. `WeddingWindow` gives the years in which two people are both free to marry.

**What it may use / must not do.** May use 1.1, 1.3, 1.9 Characters, 1.10 Generators, 1.21 Main lines (couples and their children) and 1.24 Relatives (missing parents). Changes nothing on the map: a command of 1.5 adds the result. People of the map keep their years, marriages and dynasty; the only things they may receive are a wedding, a parent who was not known, and an adoptive parent.

**Why it is built this way.** Each idea is really made once, in memory, before it is shown: what cannot work (years, dynasties, a circle in the tree) then never reaches the list. This costs a little time, and avoids writing every rule twice, once to guess and once to do.
