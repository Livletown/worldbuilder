# 1.23 House trees

**What it does.** Fills a tree of houses with people. The user says which houses exist, from when to when, which ones come from which, and which houses marry (`HouseTreePlan`); `HouseTreeMaker` makes the founders, the heads one after the other, the weddings between houses and, for the houses that should be full, the younger branches (`YoungerBranches`). `HouseTreeEdits` holds the changes drawn with the mouse (0.93.0). `HouseCheck` says beforehand what is impossible, and `HouseMembers` finds or makes the bride and groom.

**What it may use / must not do.** May use 1.1, 1.3, 1.9 Characters, 1.10 Generators and 1.21 Main lines. Changes nothing on the map, and never changes someone who was there: a house of the map only gives a new younger child, or marries one of its members.

**Why it is built this way.** The project owner wanted to define the dynasties and let the tool make the characters inside. It is independent from thrones (1.22), but both meet on the map: a house made here can take a throne there. How full a house is, is asked for each house, so that a few great houses can be full while the others stay light.
