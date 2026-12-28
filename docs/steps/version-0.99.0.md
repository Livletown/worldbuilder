# Version 0.99.0: the event "Occupation, republic" of a throne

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
