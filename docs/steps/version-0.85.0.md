# Report: version 0.85.0, succession risks (27 December 2026)

The project owner's request: "Add a tool to detect foreign inheritance and
succession crisis". No change of the map file format.

## What was built
**World > Succession risks...** lists, for the whole map, the successions with a
warning:
- in one year (what if every ruler left office then?), or in all of history;
- foreign inheritances: the heir rules or serves in another realm, is the heir of
  two realms, is married to a foreign ruler, is of another dynasty, or has a rival
  who rules abroad;
- crises: no heir, a child, a distant heir, two equal claims, a rival whom a
  slightly different law would choose; and in history an heir passed over or an
  empty throne;
- a click shows who is in line; two buttons open the office and its family tree.

## Where
- Subset 1.17 Succession risks (new): `SuccessionCheck.cs` goes through the
  offices, `ForeignTies.cs`, `CrisisSigns.cs` and `Aftermath.cs` find the warnings,
  `Realms.cs` says which states belong together at a date.
- `NextHolder.cs` (1.10): the line of succession can be asked for a seat of the past.
- `SuccessionRisksWindow*.cs` (3.3): the window.

## Why this way
- It uses the same laws as "Next holder...", so both always agree on who is the heir.
- A rival is found by asking the same question under the neighbouring laws: that is
  how real successions were disputed (France 1328, England 1135 and 1199).
- The search runs beside the app: 2,000 reigns in one family of 4,000 people took
  16 s on the test computer; 400 reigns among 1,000 people, about half a second.

## Choices made without asking (say if you want otherwise)
- The law is chosen in the window, once for all the offices. Keeping a law with
  each office would change the map file format.
- A state and its vassals are one realm. A branch is the same dynasty as its house.
- An heir is a child under 16 (changeable), distant from a first cousin on.
- Only rulers at first; untick "Rulers only" for every office.

## What is not done
- Elections are not judged: nobody is the heir beforehand.
- The warnings are not drawn on the map, and the choices are not remembered when the
  window closes.
- People without dates count as alive at any time, as in "Next holder...".

## Review
REVIEW_PLACEHOLDER

## What to try in the app
1. File > Demo map, World > Succession risks...: Leofric of Estval has no heir.
2. World > Characters...: give him a son born in 1057. The warning becomes "Child heir".
3. Look at: All of history.
