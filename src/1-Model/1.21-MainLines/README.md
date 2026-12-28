# 1.21 Main lines

**What it does.** Makes a family one head after the other: a head, their husband or wife and their children, then the heir and theirs, and so on up to a date. `LineWalker` goes from head to head; `HeadLife` decides how long each lives; `HeadFamily` makes their family; `HeirMaking` sees to it that the right person is first in line on the right day (a grown-up heir, a child of six, only daughters, nobody at all). `LineWorld` holds the people made so far. `SpouseFinder` looks for an unmarried person who exists already before `HeadFamily` makes a new one. `HouseNames` names new dynasties. `Siblings` gives a head a younger brother or sister when an event needs one.

**What it may use / must not do.** May use 1.1 (IDs), 1.3 (colours, values), 1.9 Characters and 1.10 Generators (who inherits: `NextHolder.LineOf`; single people: `PersonMaker`). Changes nothing on the map, and never changes a person who was on the map before.

**Why it is built this way.** Two generators need the same thing: the rulers of a throne (1.22) and the heads of a house (1.23). Who inherits is always asked from 1.10 under the law chosen, never decided here, so a succession made here is lawful for "Next holder" and for "Succession risks" too. The heir is found by moving the dates of the people just made, not by drawing whole families again and again until one fits.
