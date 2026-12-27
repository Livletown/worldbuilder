# Report: version 0.71.0, people by age and by several dynasties (27 December 2026)

The project owner's request: "I cannot select characters based on their age,
and I can only filter one dynasty at a time". No change of the file format.

## What was built
In every list of people (the Characters window, and the windows that choose a
parent, a spouse or the holder of an office), under "Group, sort and filter":
- **Dynasty** is now a button that opens a box with a tick per dynasty, a
  search, "No dynasty" and "Untick all". Several ticked: the people of any of
  them. "With spouses" works for all the dynasties ticked.
- **Age**, "youngest" to "oldest": both included, and one of the two can stay
  empty. Ages are counted at the date chosen beside "Alive", or else at the
  date shown on the map; the list says which ("ages at 1066").

## Where, and why there
- The rule: `CharacterFilter` (1.9), tested without a window.
- The controls: `DynastyFilterButton.cs` and `AgeFilterLine.cs` (3.3), placed
  by `ObjectFilterPanel.cs`. A drop-down list holds one choice only and cannot
  be searched; hence the box with ticks.

## Choices made without asking (inferred)
- The age is the age at a date, not the age reached at death. So the dead, the
  unborn and people without a birth number are left out as soon as an age is
  asked for.
- Whole years, as the list writes them: someone aged 34.5 is 34.
- With no date shown and none chosen beside "Alive", ages cannot be told:
  nothing is left out, and a sentence says so.

## What is not done
- No filter by age at death ("died before 20").
- A dynasty does not bring its branches with it: they are ticked one by one.

## What to try in the app
1. Map > Characters..., open "Group, sort and filter", click "Everyone"
   beside Dynasty and tick two dynasties.
2. Beside "Alive" choose "at a number..." and type 1066; type 18 and 40 as ages.
3. "Select all shown".
