# Version 0.102.0: several families that claim a throne

**What the owner asked for.** When a usurper's family rules and an occupation begins, both the family that was driven out and the usurper's family claim the throne. Several lines of claimants must be able to last together, and not only after an occupation.

**What was built.** In World > Generate people... > A throne > Events:

- every event that takes the throne from a family can leave a line that claims it to the last year ("Claims it, goes on"), beside all the others;
- "A line that claims it" is a new answer to "Who takes the throne": in a coup, a disputed succession, an election, an interregnum, after a dynasty that dies out, and when an occupation or a republic ends. A button lists the lines that claim the throne in that year, with their names;
- after an occupation or a republic, "Who rules then" proposes the line that lost the throne the longest ago, else the family that ruled last;
- when a line returns by itself ("Claims it, returns"), "The family ruling then" says whether the family that has to leave claims the throne in its turn;
- each line keeps its own row in the picture; in the Offices window, the claimants stand under the name of their family.

**Where.** `ClaimMaker.cs` (1.22) makes a line; `ClaimantLines.cs` says which ones an event can bring back, and why not; `ThroneEvent.Id` is how one event names another. `ClaimantLineButton.cs`, `ThroneEventRowLines.cs` and `ThroneMakerPartUsual.cs` (3.3) are the window's part; `ReignBar.cs` draws the rows.

**Choices, easy to change.**

- The law is on the side of one line at most: the one that lost the throne first, as long as it claims it. The others are saved without "By the law".
- Nobody belongs to two lines: the first head of a line and their descendants never inherit in another one.
- When a line returns, the family that ruled accepts it unless the user says otherwise.
- "Suggest events" sometimes brings back a line that lost the throne before.

**File format.** Unchanged: the claims have been saved since format 1.39. The map does not say which claims belong to the same line; the Offices window groups them by dynasty.

**Not done.**

- Lines that are already on the map from an earlier "Keep" are not continued when a later period is generated.
- A party of an election by votes cannot stand for a line that claims the throne.
