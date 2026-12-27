# Report: version 0.82.0, the next holder of an office (27 December 2026)

The project owner's requests: a "next holder" generator for the offices, and a
"See succession" button, "a kind of family tree view, but focused on the holders
of the office". No change of the map file format.

## What was built
In **World > States... > Offices...**, under the table of holders:
- **Next holder...** shows the line of succession after the last holder who left,
  under a law of eight rules (eldest child, youngest child, closest relative,
  brothers first, eldest of the dynasty, two elections, someone new), with men or
  women first or alone, a youngest age, and ticks for people born out of wedlock
  and adopted children. **Appoint** gives the office to the person selected; the
  last line is always a new person. **How many** goes on with the next holders.
- **See succession** shows all the holders in the family tree window, numbered,
  with their years in office and, paler, the relatives between them.

## Where
- `SuccessionLaw.cs`, `Vacancy.cs`, `BloodLine.cs`, `HeirMaker.cs`,
  `NextHolder.cs` (1.10): who comes next.
- `SuccessionFamilies.cs`, `TreeFamilies.cs`, `KinWords.cs` (1.9): the tree.
- `AppointHoldersCommand.cs` (1.5): one undo step.
- `NextHolderWindow.cs`, `NextHolderWindowLaw.cs`, `NextHolderWindowAppoint.cs`,
  `FamilyTreeWindowSuccession.cs` (3.3): the windows.

## Why this way
- The whole line is shown, not only the first: one sees why the rule chose them.
- The succession is a tree in the family tree window, so growing, zooming and
  "Back" work without being written twice.
- Holders without a common family stand side by side, each family beginning on the
  line of the holder before. Elected presidents then read like a line of text.

## Choices made without asking (say if you want otherwise)
- The law at first: eldest child, men first, adopted children count, people born
  out of wedlock do not.
- A new holder gets no last year: they stay until their death.
- A new heir is a child of the holder; when the dates do not allow one, a distant
  relative of the same dynasty.
- An election among everyone looks at the whole map, not only at the state: the
  app does not know in which state a person lives.
- Two holders more than 12 steps apart in the family tree count as unrelated.

## What is not done
- The law is not saved with the office: each window starts with the usual one.
  Saving it would change the file format.
- No regents, no civil wars, no division of the state between heirs.

## Review
A separate review, without the writer's context, found no crash and no wrong undo
(1,500 random maps). Its findings, all fixed, with a test for each one that gave
a wrong result:
- The heir of one office stayed selected when the window went to another office.
- Ctrl+Z did nothing while the Next holder window was the active one.
- One more person anywhere on the map changed who was elected.
- "Closest relative" and "Brothers and sisters first" could count the longer of
  two ways, in a family whose members married each other.
- "See succession" took up to 49 s when 100 holders were linked in an
  unfavourable order: the nearest holder is now looked for once each time.
- The years on a box went on after the holder's death when a later end was typed.
- A made-up child could get a man as mother (holder of unknown sex).
- The list of presets was not read again when presets changed.
- "Men first", "Men only" and "out of wedlock" look only at the person in a
  dynasty or an election: this is kept, and now said in the window, the wiki
  and the code.

## What to try in the app
1. File > Demo map, World > States..., Valmere, Offices..., King of Valmere.
2. Next holder..., Appoint; then How many 10, Appoint.
3. See succession.
4. Ctrl+Z twice: the new kings are gone.
