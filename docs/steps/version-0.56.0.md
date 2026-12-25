# Report: version 0.56.0, characters alive at a certain date (25 December 2026)

The project owner's request: "Add the possibility to select characters alive
at a certain date." No change of the file format.

## What was built
In the Characters window (Map > Characters...), the filter has a line
"Alive": at any time, at the date shown on the map, at a number the user
types (any year), or at one of the map's dates, by its name.
- "Select all shown" then selects these people. The line works together with
  the family, attribute and search filters.
- While a date is chosen there, the list tells ages at that date
  ("alive, 34"), not at the date shown.
- Where: 1.9 `CharacterFilter.AliveAt`; 3.3 `CharacterAliveChooser.cs`.

## Inferred, not asked (say if you want otherwise)
- The rule is the app's usual one (`LifeSpan`): alive from the birth
  (included) to the death (excluded). Someone without a birth or a death
  number counts as alive on that side, so people without any date are always
  listed.
- A number that cannot be read keeps everyone, and a sentence says so.

## Not done
- A span of dates ("alive at some time between 1000 and 1100").

## What to try in the app
1. Map > Characters, "Alive": "at a number...", type 1066.
2. "Select all shown", then look at the names on the right.
3. "Alive": "at the date shown", then change the date of the map.
