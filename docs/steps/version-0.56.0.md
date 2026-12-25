# Report: version 0.56.0, characters alive at a certain date (25 December 2026)

The project owner's request: "Add the possibility to select characters alive
at a certain date", then "this filter is especially useful for functions".
No change of the file format.

## What was built
In the Characters window (Map > Characters...), the filter has a line
"Alive": at any time, at the date shown on the map, at a number the user
types (any year), or at one of the map's dates, by its name.
- "Select all shown" then selects these people. The line works together with
  the family, attribute and search filters.
- While a date is chosen there, the list tells ages at that date
  ("alive, 34"), and says so under the list ("ages at 1066").
- "Only values at the date shown", for attributes, then looks at that date
  too: "alive and Catholic in 1066".
- **Functions**: "Add holder..." (States > "Functions...") now has the same
  filter, and starts with only the people alive when the new holder would
  start (where the last one ended, else at the date shown). The window's
  title says from when. The filter can be changed or cleared.
- Where: 1.9 `CharacterFilter.AliveAt`; 3.3 `CharacterAliveChooser.cs`,
  `CharacterChooserWindow.ChooseHolderAsync`.

## Inferred, not asked (say if you want otherwise)
- The rule is the app's usual one (`LifeSpan`): alive from the birth
  (included) to the death (excluded). Someone without a birth or a death
  number counts as alive on that side, so people without any date are always
  listed.
- A number that cannot be read keeps everyone, and a sentence says so.

- Changing the year in "Add holder..." only changes who is listed: the
  holding still starts at the year in the window's title.

## Not done
- The filter in the other "choose a person" windows (parents, spouses...).
- A span of dates ("alive at some time between 1000 and 1100").

## Review (separate session, without the writer's context)
8 findings, all fixed. The main ones: moving the date could drop the person
being edited with their typing; ages stayed at the old date after the filter
was cleared; a missing sentence while no number is typed; more tests.
A second review, after "Add holder..." was added: 5 findings, all fixed (ages
in that window after "Clear"; a sentence saying when the holder starts; the
selected person comes back while a year is typed digit by digit).

`PaintNewValueTests` failed once at random, for a reason older than this
version: it did not wait for the demo map to be ready. It now does.

## What to try in the app
1. States window > "Functions..." > "Add holder...": only the living are listed.
2. Map > Characters, "Alive": "at a number...", type 1066.
3. "Select all shown", then look at the names on the right.
4. "Alive": "at the date shown", then change the date of the map.
