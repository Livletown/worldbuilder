# Version 0.99.1: menus that opened empty, thrones without a ruler

## 1. Menus that opened empty

**What was wrong.** Three menus opened as a thin stroke with nothing in it:

- "Add event" (World > Generate people... > A throne > Events);
- "Country" (World > Elections...);
- the numbers of the holders in the Offices window.

**Why.** Their lines are written when they open. Avalonia 12.2.1 does not show lines that are first added at that moment. Observed in a test: the menu holds its lines, its picture holds none and is 2 pixels wide.

**What was done.** `LateMenu.cs` (3.3) makes these three menus: it always holds one line, replaced before it is seen. The other buttons that open a menu, a list or a bubble were read one by one: they are filled before they open, and do not have the fault.

**Tests.** `LateMenuTests.cs` clicks the three kinds of menus and looks at the lines drawn, twice each. It fails without the fix. Another test refuses a menu filled in its `Opening` event outside `LateMenu.cs`.

## 2. The event "Occupation, republic" of a throne

**What the owner asked for.** An event for thrones that shows a state which no longer exists during a period, or for good: nobody rules until the rightful dynasty comes back, and that dynasty claims the throne all along. It must also serve for a republic, or any equivalent without a ruler.

**What was built.** In World > Generate people... > A throne > Events, the event "Occupation, republic":

- nobody rules from its year on; no ruling dynasty is asked;
- "What comes instead": an occupation, a republic, or a name the user types; it changes the words, not what happens;
- the lawful line claims the throne from the first day, heir after heir, by the succession law;
- "The heir returns in": whoever is the lawful heir that year rules again. Empty: no heir ever returns, and the user says what the lawful line does (goes on, dies out, gives up, accepts);
- the ruler lives on or dies;
- a pale band with this reason stands in the picture in the place of the reigns.

**Where.** `EventMakerNoThrone.cs` (1.22) makes it; `ThroneState.ThroneIsGone` keeps the throne empty; `ThroneCheck.cs` refuses events in the years without a ruler; `ThroneEventRow.cs` and `ReignBar.cs` (3.3) show it.

**Choices, easy to change.**

- The lawful line is the family that ruled last, even after an earlier coup.
- Where the law keeps the throne in no family (elected from everyone, always a stranger), nobody claims it.
- "Suggest events" can draw an occupation or a republic, always with an end.
- The provinces do not change hands: the event is about the throne.

**File format.** Unchanged: it is saved as claims and as years without a ruler. The reason itself is not saved: it is seen in the generator only.

**Not done.** The map does not show the state as occupied or as a republic.

**Independent review.** 5 points, all fixed: an impossible event no longer makes the others impossible; "Suggest events" leaves the events of the list possible; a line that could not die out is said; where the law keeps the throne in no family, nothing is asked and it is written; a new event ends before the next one.
