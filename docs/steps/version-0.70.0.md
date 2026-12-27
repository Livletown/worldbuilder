# Report: version 0.70.0, families that share chosen ancestors, in one window (27 December 2026)

The project owner's requests: first "can I generate a family tangled with
other existing families starting from a selected character?" ("Yes, families I
choose"), then "add an option to generate families from a set of selected
ancestors, and those families tangle between each other", in "one unique
interface", so that "the lords share a common set of ancestors". The format of
map files does not change.

## What was built
- **One window, "Generate families"** (3.3 `GenerateFamiliesWindow*.cs`)
  replaces "Generate family" and "Generate families". Its four parts each
  answer one question: Ancestors (who begins), Marriages (who marries whom),
  Lives (how people live), Names (what they are called).
- **Several ancestors**: select people in the Characters window, "Generate
  descendants...", or "Add ancestor..." in the window. Each begins a family
  with their spouse; the families marry each other.
- **"Mix the ancestors"**: people prefer a spouse who descends from other
  ancestors than they do. The preview counts how many people of the last
  generation descend from all the families, and from how many on average.
- **"Marry into existing families"**: a share of the spouses are unmarried
  members of the dynasties ticked (3.3 `MapFamilyPicker.cs`, 1.10
  `MapSpouses.cs`). Only the marriage is added to them.
- **"Found a dynasty for those without one"**: in the same undo step.
- **The generator** (1.10): `AncestorCouples.cs`, `FamilySetAncestors.cs`,
  `FamilySetTimeline.cs`. With chosen ancestors, couples and marriages follow
  the order of the years, not one generation after the other: otherwise
  families whose ancestors were born 20 years apart almost never met.
- Seeds noted in earlier versions give the same families (tested).

## Inferred, not asked (say if you want otherwise)
- With several ancestors the window starts at 100 % "Marry another family",
  "Mix" ticked, 5 generations and 3 to 6 children: a marriage between two
  families makes one couple out of two children, so small families run out of
  people to marry.
- When the ancestors lived at different times, the oldest families get more
  generations than the number typed.
- With "Mix", two branches of one family may marry when they descend from
  different ancestors.
- Never brother and sister, uncle and niece, or a forebear; cousins may,
  unless "No marriages between relatives" is ticked.
- Children the ancestors already have are not continued.
- "Free" for a marriage means never married, with a birth year and a sex
  known; nobody is ticked at first.
- Children who join a dynasty of the map take its values (culture...).

## Known limits
- "Lock" exists only with one ancestor and no new family: in tangled families
  each person depends on the forebears of both spouses.
- A person descends from at most twice as many ancestors at each generation: 8
  ancestors need 4 generations, in practice 5 or 6 (seen in trials: with 8
  ancestors and 3 to 7 children, nobody descended from all 8 after 4
  generations, 40 to 46 % did after 6).
- People are matched one after the other, the eldest first, so the number of
  marriages is not the greatest possible.
- After "Keep", the same seed gives other families if people of the map married in.

- With the starting numbers, some seeds end with nobody descending from all
  the ancestors: in the review's 200 trials, 14 times with 2 ancestors, 31 with 4, 63 with
  8. The preview says so: "Try again".
- With ONE ancestor who is divorced, the new wedding may fall before the
  divorce, as in earlier versions (kept, so that older seeds stay valid).

## Review (separate session, without the writer's context)
First version: 10 findings, fixed or written down. This version: 12 findings.
Fixed: a spouse without a birth year left an ancestor childless; "Keep" could
add the family of an ancestor just taken out; an ancestor of unknown sex became
the mother; a divorced ancestor remarried too early; ticking "Found a dynasty"
with someone locked; a dynasty for an ancestor who died a child; colours used
twice; the starting numbers when ancestors are added in the window; two missing
remarks. Written down: the two last limits above.

## Tests
`FamilySetAncestorsTests`, `MapSpousesTests`, `KinshipTests`,
`GenerateFamiliesOneTests`, `GenerateFamiliesSeveralTests`, and fingerprints of
older seeds in `LineageGeneratorTests` and `FamilySetGeneratorTests`.

## What to try in the app
1. Map > Characters..., Ctrl + click on several people of about the same time, "Generate descendants...".
2. Read "Last generation: ..." above the preview; "Try again", or change Lives.
3. "Keep", then "Family tree..." on someone of the last generation.
