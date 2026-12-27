# 0.89.0: who inherits a second office in another state

**Asked by the project owner:** the main use of "Succession risks" is to see when someone who
already holds an office inherits another one, in another state.

## What was built
- **World > Succession risks...** opens on a new choice of **Look for**: **Second offices**. It lists
  each person who already held an office in one state when they took an office in another.
- A vassal and its overlord count as two states: a duke who inherits the crown above him is listed.
- **Rulers only** is unticked at first for second offices, and ticked for the other choices, as before.
  Each side remembers its own tick.
- "Both" is now called **Foreign inheritances and crises**.
- No format change: map files do not change.

## Where
- `SecondOffices.cs` (1.17, new); `Succession.SecondOffices`; two new kinds in `SuccessionWarning.cs`.
- `SuccessionRisksWindow.cs` and `SuccessionRisksWindowChoices.cs` (3.3).

## Why this way
- A list of its own, apart from the warnings: a second office is a fact, not always a trouble.
- "Rulers only" is about the office taken, not the one already held [inferred].
- Two offices that pass on together from one person to the next are left out: nobody added an office
  to their own. After more than a year between the two, the second one is listed. The project owner's choice speaks of people who "already held an office".

## What is not done
- Whoever joins a co-ruler still on the throne is not listed: they follow nobody.
- "Foreign ruler" (the other list) still believes a written year of death more than the arrival of the
  next holder; "Second offices" does not.
- Whoever joins a council is not listed: councils are not judged (see version 0.87.0).
- The first holder of an office follows nobody, so is not listed.
- Someone who comes back to an office they had left is not listed.

## Review
A separate review, without the writer's context, found nothing serious and four points, all fixed: a
duke already replaced still counted as duke; an office that came from somebody else was taken for a
union passed on; the same with one exact date and one whole year; crises listed for ordinary offices.

## What to try in the app
1. File > Demo map, World > States...: give the ruler of one state the throne of another, after its king.
2. World > Succession risks...: the inheritance is in the list at once.
