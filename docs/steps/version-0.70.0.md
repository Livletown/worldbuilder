# Report: version 0.70.0, marry a generated family into existing ones (27 December 2026)

The project owner's request: "can I generate a family tangled with other
existing families starting from a selected character?", then the choice "Yes,
families I choose". The format of map files does not change.

## What was built
- **"Marry into existing families"** in the "Generate family..." window
  (3.3 `LineageGeneratorWindowFamilies.cs`): a tick box for each dynasty of
  the map with the number of its unmarried members, "Tick all" and "Untick
  all", a search box from 8 dynasties on, the share of the people marrying
  who look there, and "No marriages between relatives".
- **The generator** (1.10 `LineageGeneratorMatches.cs`): the spouse is then
  someone already in the map. "Keep" adds only their marriage; the person is
  not changed. The preview says "already in the map", and names the kinship.
  A locked spouse from the map survives "Try again".
- **Shared parts**: 1.10 `WeddingYears.cs` and 3.3 `KinshipChooser.cs` are
  used by both generator windows. 1.9 `Kinship.AreCloseKin` is new.
- With nothing ticked, seeds noted in earlier versions give the same families.

## Inferred, not asked (say if you want otherwise)
- Nothing is ticked at first; the share starts at 50 %.
- "Unmarried" means never married: widows and divorced people are not chosen,
  nor someone who has a child, born in wedlock, with a known other parent.
- A person without a birth year or a sex is not chosen. Without a death year,
  they are taken to live the longest lifespan of the numbers.
- A founder without a spouse may marry into these families too.
- Never brother and sister, uncle and niece, or a forebear.
- The founder's own dynasty is not in the list.
- Children who join a dynasty of the map take its values (culture...) from the
  first person who married in, instead of the founder's.

## Known limits
- Only people who exist can be chosen: a family generated earlier has few
  unmarried members, and none born after its last generation. The window says
  how many looked in vain; they marry new people.
- People are matched one after the other, so the number of these marriages is
  not the greatest possible.
- The count beside a dynasty covers all periods, not only the founder's.

## Tests
`LineageGeneratorMatchesTests`, `KinshipTests`, `LineageGeneratorWindowTests`,
and the fingerprints of older seeds in `LineageGeneratorTests`.

## What to try in the app
1. File > Demo map, Map > Characters..., select someone, "Generate family...".
2. Tick a dynasty, 100 %, "Generate": look for "already in the map".
3. "Keep", then "Family tree..." on one of these spouses.
