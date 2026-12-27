# Report: version 0.87.0, succession laws and real successions (27 December 2026)

Two requests of the project owner: each office has its own succession law; the
detector of foreign inheritances and succession crises looks at the successions
that exist on the map. Map file format 1.36.

## What was built
- **Offices window**: "Succession law..." saves a law with one office, or with
  several selected ones. "Next holder..." starts from it; another choice there is
  only tried out until "Save this law".
- **World > Succession risks...** judges each real passage from one holder to
  the next, by the law of the office:
  - foreign inheritance: whoever took office ruled or served in another realm, was
    married to a foreign ruler or was of another dynasty; or the lawful heir or a
    rival ruled another realm;
  - crisis: no heir, the lawful heir passed over, a child, a distant relative, equal
    or rival claims, a person who could not be elected, an empty throne.
- The question "what if every ruler left office this year?" is taken out for now, on
  the project owner's word. Its code is in the history of the repository (`InYear`,
  commit 76ea4d8), with the window's year box.

## Where
- `SuccessionLaw.cs` moved from 1.10 to 1.9, beside the offices; `StateFunction.Law`.
- `SetSuccessionLawCommand.cs` (1.5): one undo step for one or several offices.
- `SuccessionJson.cs` (2.1): the optional field `succession`.
- `Handovers.cs` (1.17, new) finds the real successions; `SuccessionCheck.cs`,
  `ForeignTies.cs` and `CrisisSigns.cs` judge them.
- `SuccessionLawBoxes.cs`, `SuccessionLawWindow.cs`, `LawWords.cs`, `UndoKeys.cs` (3.3):
  shared by the three windows.

## Why this way
- An office without a law stays possible: old maps have none. Succession risks then uses
  one law for all of those, chosen in its window and not saved.
- A law that only a newer app knows is kept in the file and not followed: half a law
  would name a wrong heir.
- An app of format 1.35 opens the file and keeps the laws without showing them.

- Choices made without asking: whoever left the office alive is no longer in line, and a
  ruler who comes back is not judged.

## What is not done
- One law for all the history of an office: it does not change with the date.
- Councils (several seats, not the head of state) are not judged: nothing says which
  newcomer took whose seat.
- "Came from another realm" is only seen through an office, a marriage or a dynasty:
  the app does not know where a person was born.

## Review
A separate review, without the writer's context, made 11 remarks; all are fixed. The
main ones: a ruler without a first year was judged as a newborn; an old ruler without a
last year hid the real one before; a co-ruler chosen decades later was judged as the
heir of the first; the heir who died during an empty throne was still called the lawful
one; a restored king was called a usurper; elections were listed as foreign inheritances.

## What to try in the app
1. File > Demo map, World > Succession risks...: two successions, both lawful, so the list
   is empty.
2. World > States..., Valmere, Offices..., "Succession law...": choose "Women first". The list now
   says that Harold took office in 1060 instead of his sister Wenna.
3. Ctrl+Z brings the law back.
