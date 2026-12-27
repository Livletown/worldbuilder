# Report: version 0.91.0, numbers of rulers (28 December 2026)

The project owner's request: "add a numbering system (Harold I, Harold II etc)".
File format 1.38.

## What was built
- Rulers who share a name are numbered by the app, in the order of time: Harold I,
  Harold II “The Bold”. The numbers are on the state card, the map modes of
  rulers, the timeline, the offices, the lists, the family trees and the
  succession windows.
- **World > States..., Offices...**: a column **Number** corrects or removes a
  number; the tick **Number same names** turns them on or off for an office.
- Lists put Harold IX after Harold VIII, not after Harold IV.

## Where
- `RegnalNumbers.cs`, `NumberedName.cs`, `RomanNumbers.cs`, `CharacterBookNames.cs`
  (1.9): the count, the place in the name, the numerals.
- `FunctionsJson.cs` (2.1): the optional fields `numbersNames` and `regnalNumber`.
- `FunctionsWindowNumbers.cs` (3.3): the column and the tick.

## Why this way
- The numbers are counted again after each change, never saved. A Harold added
  before the others moves them up by himself.
- The number is not typed in the name: a child named after Harold II by the
  generator is a Harold. When a name already holds a number, it is read.

## Inferred, not asked (say if you want otherwise)
- A name held once has no number, as for most historical rulers.
- Each office counts for itself. A person with two numbers is James VI and I in
  lists and on the map.
- Rulers are numbered, other offices are not until the tick is set. A head of state
  of three seats or more is an assembly, and is not numbered either.
- Only the name before the dynasty, a nickname or a small word ("of", "de",
  "von"...) must be the same. John Paul is not a John, and Harold Godwinson is a
  Harold only when Godwinson is his dynasty.

## What is not done
- A ruler cannot take another name on the throne (a pope, Edward VII who was
  Albert).
- The numbers do not go on from one state to the next when an office begins again
  elsewhere: set the first number by hand, the others follow.
- Generated heirs in a preview have no number before they are appointed.

## Review
A separate review, without the writer's context, found no lost data and no crash.
Fixed: the mouse wheel could change a number (the list became a menu); the table
sorted by the number of another throne; a nickname typed in the name, or a second
name after a typed number, broke the count; a table of 3,000 holders was slow; a
number set by hand was lost with the first of two reigns; the ancestors in the
window of families had no number; the tick did not follow the seats before
Save; a parliament put Harold IX before Harold V.

## What to try in the app
1. File > Demo map, World > States..., Valmere, Offices...: Aldric I “The Old” is
   followed by Aldric II.
2. Column Number: choose V for Aldric II, then Automatic again.
3. Characters: call Harold Aldric. He becomes Aldric III everywhere.
