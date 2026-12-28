# Version 0.105.0: children for a first ruler of the map

**What the owner reported.** In Generate people > A throne, when a person of the map without children rules first, no children were made and somebody else of the family inherited, although no event asked for it. He was not sure what to do, because new children may change other inheritances. He chose: make children, and when they contradict a succession of the map, show a window in which he can accept them all the same.

**Why it happened.** The app made no children for a couple that was on the map already. Then a grown-up brother was a good heir, and nothing more was done.

**What was built.**

- A first ruler of the map without children gets some, married or not. One of them inherits, where the law puts children first (eldest child, youngest child, closest relative).
- The box "Make children for this ruler", ticked at first. Not ticked: no child, and a brother or another relative inherits.
- When a new child would have been the lawful heir in a succession that is on the map, a window lists these successions: "Keep the children" or "No children". It is asked once for each ruler; ticking the box again asks again.

**Where.** `LineWorld.NeedsChildren` and `StaysChildless` (1.21) say who gets children or none; `ThroneMaker.cs` (1.22) sets them; `ContradictedSuccessions.cs` (1.17) compares the successions of the map with and without the new people; `ThroneMakerPartChildren.cs` (3.3) has the box and the question.

**Choices, easy to change.**

- Only the heads of state, and the offices with a law of their own, are looked at. Nothing says that a chancellor inherits the office.
- An office without a law is judged by the eldest child, men first, like in Succession risks.
- Closing the window without an answer means no children.
- Somebody who has children on the map gets no others.

**File format.** Unchanged.

**Not done.**

- A ruler who dies too young to leave a grown-up child (before about 33) leaves the throne to a relative.
- The same for people of the map who take a throne later, in an event or as heirs: they get children as before, only when they marry somebody new or when nobody else is left.

- A ruler who dies that young gets no children at all: they would all have to die young.
- When an event asks for a child of a ruler without children (a child ruler, a daughter who inherits), the child is made even after "No children". The bottom line then says how many successions of the map it contradicts.

**Independent review.** It found 9 points, all fixed. Successions of the mother's family are looked at too. After an empty time, the heir of the day the office was taken is named. "No children" is about one ruler, not about whoever comes first after a change of years. A widow who is elected has no children by the childless ruler. The question waits while another one is open. A note says why the other parent of a child is not known. The texts no longer promise that a child always inherits. The wording of the question was also made clearer after the owner's remark.

**What to try.** World > Generate people... > A throne > The first ruler > A person of the map: pick somebody without children whose office went to a brother.
