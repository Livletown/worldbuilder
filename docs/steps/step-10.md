# Step 10 report: a value over a span of dates (5 December 2026)

The design document's "bulk change": give many provinces one value from a
first date until an end date. App version 0.8.0. No file format change.

## Scope
The design document's step 10 was "Named periods; bulk changes ('give these
40 provinces to Realm X from date A to date B')", done when "a three-age
scenario" can be built.

Setting one value on many selected provinces *from a date on* already works
since step 9 (select, show the date, pick the value). What this step adds
is the **end**: from date B on, each province gets back the value it had
there, so a temporary conquest, a regency or an occupation is one action.

## Decisions taken with the project owner (5 December 2026)
| Question | Answer |
|---|---|
| Named ages (periods over the timeline) | **Dropped**: "Get rid of the concept of Ages. Dates are enough." Nothing about ages was built. |
| A bulk change covers dates that already have changes | **Replace them** (decision card): the value holds over the whole span; undo brings them back. |

Decided in this step without a card (can be changed later):
- the end date is not part of the span: at it, the old values come back;
- "no end" is allowed: the value then holds after the last date, and every
  later change of those provinces for that attribute is overwritten (the
  window says how many);
- group families cannot be set over a span: placing a province in a group
  can move whole groups (step 7 part B rules), which cannot be done at two
  dates at once without guessing. They can still be changed at one date.

## What was built
1. **History** (1.4 Time, `TimedAttributesSpans.cs`):
   `TimedAttributes.WithValueOverSpan` writes, per province, the value at
   the first date and, at the end date, the value it had there before; it
   removes the changes in between and never leaves a change that repeats
   the value just before it. `CountChangesOverwritten` says how many planned
   changes with another value would be lost.
2. **Command** (1.5, `ValueOverSpanCommand.cs`): one undo step through
   `MapEditor.Execute`; refuses group families, values of the wrong kind,
   unknown dates and an end that does not come after the start.
3. **Window** (3.3): under the selected provinces' values, the button
   "Set a value over dates..." (`AttributePanelSpan.cs`) opens
   `SpanDialog.cs`: attribute, value, first date (the date shown), end date
   (the next date, or "No end"), and a sentence such as "40 provinces get
   Realm of Ash from Year 1066 (1066) until Year 1204 (1204). At Year 1204
   each one gets back the value it had there. 3 planned changes in this span
   will be overwritten." Its rules are in `SpanDraft.cs`. The values offered
   and the reading of typed values moved to `ValueChoices.cs`, shared with
   the panel's value rows.
4. Tests: `SpanTests.cs` (model and command, including 2,000 random spans
   compared with a simple date-by-date table) and `SpanWindowTests.cs`
   (three periods checked by the colour of the map, undo, the window's
   first choices and sentence).

## Speed (measured once by the reviewer, cloud machine)
5,000 provinces, 100 dates, 10 changes each: a span over all provinces about
100 ms; counting what it overwrites about 33 ms (done again while typing in
the window, acceptable).

## Independent review
A separate session reviewed the step (11 findings). Fixed:
- A span that changed nothing visible still rewrote the change at its first
  date, losing fields a newer app wrote there, and counted as an undo step.
  The existing change is now kept; nothing changed means "Nothing changed".
- The count shown in the window missed a different value at the first date
  and counted changes that already gave the new value; now it counts exactly
  the planned changes whose value is lost.
- The window is safe with empty lists; the panel's wording for a map with
  only group families; dates in sentences use one space; the typed-value rule
  is no longer written twice; the history command comments mention spans; a
  province listed twice is worked once; more tests (numbers, ends of the
  timeline, extra fields, the window from the last date).
Written down, not changed: the window recounts on every key typed (fast enough).

## Not done
- Named ages (dropped by the project owner).
- Group families over a span (see above).
- Export per date: step 11.

## What to try in the app
1. Make an attribute "Owner" with a realm, and the dates 1000, 1066 and 1204.
2. Select a few provinces, click "Set a value over dates...", pick the realm,
   from Year 1066 until Year 1204, OK.
3. Step through the dates (Page Up / Page Down): the provinces have the realm
   only at 1066; at 1000 and 1204 they have what they had before.
4. Ctrl+Z takes the whole change back.
