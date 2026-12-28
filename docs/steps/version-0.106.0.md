# Version 0.106.0: link two people

**What the owner asked.** A tool that finds ways to link two characters: a marriage, a common ancestor, etc.

**What was built.** World > Link two people... It is also the fourth start of Generate people ("Two people"), and two buttons in Characters: "Link with..." for one person, "Link these two..." for two people selected.

- The user picks two people. The window says how they are linked today, and lists the ways to link them, in five kinds: marriage (they, their relatives, or new children, brothers and sisters), common ancestor, one descends from the other, a child together, adoption.
- Each way says what they become to each other and how many new people it needs. A click shows it in the family tree. The kind and "Nobody new" filter the list; the year of a wedding or of a child can be typed.
- "Keep" adds it in one step, which Ctrl+Z takes back.
- When the link makes a succession of the map unlawful (a new elder brother, for example), a window lists these successions first: "Keep this link" or "Cancel".

**Where.** Subset 1.26 Family links: `KnownLink` (the link today), `LinkIdeas` and `LinkFinder` (the list), `LinkMaker` and `LinkBuilder*` (the people and weddings), `WeddingWindow` (the years). `ContradictedSuccessions.OfNewLink` (1.17) compares the successions. `LinkMakerPart`, `LinkList` and `LinkChanges` (3.3) are the window.

**Why it is built this way.** Each idea is really made once in memory before it is listed, so the list never proposes something the years or the dynasties forbid. On an invented family of 4,000 people the search took about a third of a second.

**Choices, easy to change.**

- People of the map keep their years, marriages, parents and dynasty. They can only receive a wedding, an unknown parent or an adoptive parent.
- The dynasty rule is always respected: two people of different dynasties get a common ancestor through a daughter who married into the other one.
- No husband and wife become brother and sister, uncle and niece, or parent and child by a link, also by adoption; cousins may marry. People divorced from each other may marry again.
- Two people who are already linked only see links that bring them closer. Descent is counted apart: two brothers-in-law can still get a common ancestor.
- The list is the same for every seed.
- At most 10 ways of each kind, the closest first; new common ancestors go up to great-grandparents.
- Weddings of relatives are between a man and a woman; the two people themselves may always marry, as in Characters.
- Two people without a year of birth cannot be linked.

**Also corrected.** Generate relatives (1.24): the husband or wife of a known parent is no longer taken as the other parent of a child born long before the wedding, or after the divorce.

**File format.** Unchanged.

**Not done.**

- Linking two dynasties themselves (one becomes a branch of the other).
- Half-brothers and half-sisters through one new parent only.
- A year of your choice for the weddings of new people.

**What to try.** World > Link two people...: pick a king and somebody of another dynasty, then choose "Common ancestor" in the first filter.
