# 1.20 Map elections

**What it does.** Joins the election simulator (1.18, 1.19) and the rest of the map, both ways. From the map: `LinkedOffices` gives an election the name and the seats of its office, and says which offices have no election yet; `CreateOfficesCommand` adds the missing offices to a state, with their elections, in one undo step; `StateOnMap` reads the provinces of a state as people, `Substates` tells which substate each province votes with, `CountryFromMap` makes a country from all this, and `MapTraits` adds one of these traits to a country that exists. To the map: `PutResultsCommand` puts results there in one undo step (`OfficesFilled`, with `SeatWinners` and `MemberTraits` for what the elected people are; `ElectionEvents`, `RulingParties`, `ProvinceVotes`).

**What it may use / must not do.** May use the characters (1.9), the simulator and the map's commands. The simulator itself never uses this subset: it knows nothing of the map.

**Why it is built this way.** The simulator must run without a map (in tests, and in a country the user only plays with), and the map without the simulator. Everything that needs both is here.
