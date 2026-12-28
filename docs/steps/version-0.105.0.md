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

- A ruler who dies too young to leave a grown-up child (before about 33) still leaves the throne to a grown-up relative, when there is one.
- The same for people of the map who take a throne later, in an event or as heirs: they get children as before, only when they marry somebody new or when nobody else is left.

**What to try.** World > Generate people... > A throne > The first ruler > A person of the map: pick somebody without children whose office went to a brother.
