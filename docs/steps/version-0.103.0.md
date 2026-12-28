# 0.103.0: settings that change through the history

**Asked by the project owner**: the preferences of people between parties, and the other settings such as wear of power,
can change through time, by dates the user writes, with an efficient interface.

## What was built
- **Years of settings.** "+ Year" on the pages Changes, Parties and Opinion adds a year. What is set there is reached
  little by little, in a straight line from the start or from the year before, and stays after the last one.
- **One way for all of them**: likings, going to vote, swings, surprises, wear of power, local touch, turnout, polls,
  chances of changing, "Follow others", growth. One line of years stands above the pages, the same for the three.
- **Only what changes is written.** What is not set in the year shown is pale and follows the years around it. A
  tick box beside each setting sets it there as it is (so that it changes only after that year) or takes it back.
- The Parties window shows and changes who likes a party in each year.

## Where
- 1.18 `DatedSettings.cs`, `SettingKeys.cs`, `SettingsInTime.cs`, `DatedEditing.cs`; 1.19 reads the settings of each
  cycle; 1.20 `ProvinceVotes.cs` those of the election.
- 3.3 `YearsBar.cs`, `ElectionDeskSettings.cs`, `ElectionsPageInTime.cs`.
- Map format 1.43, minor: field `dated` of a country.

## Choices, and why
- **Each setting has its own dates.** A year with only wear of power does not stop the likings on their way from 1900 to
  1980: otherwise each year would have to repeat hundreds of boxes.
- **No year, no room**: before the first year there is one small button, and the history is the same as before.
- **What stays for the whole history**: the people of the first year, the length of a cycle, how long an age lasts and
  how a trait changes. The first is by nature a single moment; the others are the clock of the simulation, and the
  groups of people would lose their age if it changed. The laws already have reforms.
- Choosing a year shows the election nearest to it, so that the effect of a change is seen at once.

## Review
A separate review found 12 points. Fixed: a setting could not be kept as it was until a year, because the same number was
not written (now the tick box); a year refused stayed in its box; a year outside the history moved by itself; a year equal
to the first one hid its settings; undoing a move went back to the start; a 0 that is set looked like one that is not; the
likings were worked out again at each cycle when only another setting moved.

## What is not done
- A merger of parties takes over their likings at each year; between two years its share may differ by some points from
  the sum of the old ones, because strengths double with each point.
- With twenty thousand groups of people and likings that move each year, a history takes about 2.5 times longer.
- No change by chance: the owner chose dates.
- A sudden change needs two years that follow each other.
- Not tried on a Mac (`docs/mac-later.md`).

## What to try in the app
1. World > Elections..., a ready-made country, page Opinion, "+ Year", type 1980, move "Wear of power".
2. Page Parties, same year: make the Workers like another party, and follow the curves.
3. Click "From the start", then 1980: only the settings change, not the country.
