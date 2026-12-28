# Version 0.104.0: an event always gets the people it needs

**What the owner reported.** In Generate people > A throne, "A daughter inherits" with a line that claims the throne and returns ended in red with "Nobody was left to claim the throne", even after "Try again". His rule from the start: he enters the events, and the app makes the people who fit.

**Why it happened.** After the event, the app only looked for a grown-up relative of the dead king among the people drawn already. When there was none, it wrote the red sentence, and did not even draw other people.

**What was built.**

- When a line must claim the throne and nobody can, the app makes that person: a younger brother or sister of the ruler, else a distant cousin of the same dynasty, whose parents are not known.
- The same when a line returns and the family that leaves the throne must claim it in its turn, and when a later event brings back a line under a law that keeps the throne in no family.
- A child inherits from a ruler who is a child too: a little brother or sister. The age asked for is kept when it is possible, else another age under that of a grown-up.
- "A daughter inherits" from a ruler too young to have a grown-up daughter: a daughter who is still a child, else a sister.
- A name typed for a new dynasty that a dynasty of the map has already: the ruler joins that dynasty, and a sentence says so. Before, a second dynasty of the same name appeared, and the two could marry each other. When it is the name of the dynasty that ruled until then, the new one gets another name, and a sentence says so. Drawn houses (start "Houses") are not concerned: each one stays a dynasty of its own.
- With more than 24 dynasties, a new one gets a darker or a lighter shade instead of the colour of another one.
- In the window, only the boxes scroll: the row Throne, Events, Spouses, Lives, Names stays in sight.

**Where.** `RivalMaker.cs` (1.22) finds or makes a claimant; `Siblings.cs` (1.21) makes a younger brother or sister; `HeirMaking.cs` (1.21) uses it for children and daughters; `NewDynasty.cs` (1.10) looks for the name; `SectionTabs.cs` (3.3) can keep its names in sight.

**Earlier successions stay lawful.** The new brother is younger than the ruler, and never a man where the ruler is a woman and men come first: he never stood before the ruler. Where the youngest child inherits, a cousin is made instead. One rare exception, where the eldest of the dynasty inherits: after a ruler who was a child, the cousin who claims the throne may be older than the ruler (2 of 100 histories made for this case).

**How it was checked.** The owner's exact events, under 8 laws, 12 seeds each: no failure. 20,000 random histories: about 3,500 of 46,000 events failed before, 76 now. These 76 have dates that leave almost no room, such as a line that must die out while its members, chosen earlier, still live.

**Independent review.** 10 points, all fixed. The main ones: a click on an event or a wedding in the picture no longer opened its part of the window; two drawn houses with one name became one dynasty.

**File format.** Unchanged.

**Not done.** People who were on the map before never get new parents, children or dates, so a claimant beside them is a cousin without known parents.

**What to try.** World > Generate people... > A throne > Events > A daughter inherits, "Claims it, returns", then Try again several times.
