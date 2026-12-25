# Report: version 0.54.0, several families that marry into each other (25 December 2026)

The project owner's request: "add the possibility to generate a set of
family (which can be tangled, but with an option to avoid consanguinity)".
The format of map files does not change.

## What was built
- **"Generate families..."**, a button under the list of the Characters
  window. It opens a window with the choices on the left and a preview on the
  right; "Keep" adds the people, their marriages and their lineages as one
  undo step (3.3 `FamilySetWindow*.cs`, 1.5 `AddFamilyCommand`).
- **The generator** (1.10 `FamilySetGenerator.cs`, `FamilySetFounders.cs`,
  `FamilySetMarriages.cs`): 2 to 50 new families, each with a new lineage and
  a founding couple. All families advance together, one generation at a time.
- **How tangled**: "Who marry into another family (%)", from 0 (separate
  families) to 100 (as tangled as ages and kinship allow).
- **"Avoid consanguinity"**: no marriage between first, second or third
  cousins (and closer), or between any two people with a common ancestor
  (1.9 `Kinship.cs`). Unticked, cousins may marry, and the preview says so:
  "they share a grandparent".
- **Also**: the year of the first weddings, whose family children join (the
  father's or the mother's), the word before the names ("House"), and a value
  for each category attribute of the characters (culture, religion...): the
  same for everyone, or drawn for each family.
- The presets and numbers of "Generate family..." are used here too: they
  moved to one shared control (3.3 `LineageNumbersPanel.cs`), and the making
  of one person to 1.10 `PersonMaker.cs`. Seeds noted for "Generate family..."
  still give the same families (a test keeps fingerprints of 0.52.0).

## Inferred, not asked (say if you want otherwise)
- "Avoid consanguinity" is unticked at first, and set to second cousins once ticked.
- Brother and sister never marry, even with the option unticked.
- Adoptive parents count as parents for kinship.
- Two people of the SAME family never marry each other: a marriage is always
  with another family or with someone from outside.
- Every family is new; existing characters are not used as founders.
- People marry only within their own generation, so an uncle never marries a
  niece (even among elves, whose generations overlap for centuries).
- One marriage per person, as in "Generate family...": no widows remarrying.

## Known limits
- With few families and many generations, everyone ends up related. With the
  option ticked, more and more people then marry outsiders; the window says
  how many looked in another family in vain. More families give more choice.
- People are matched one after the other, so the number of marriages between
  families is not the greatest possible.
- No "Lock" boxes: keeping one person would keep the forebears of both sides,
  soon almost everyone.
- At most 5,000 people for each run.
- A number of children near two thousand million gives a technical error
  message (nothing is lost); this was already so in "Generate family...".

## Review (separate session, without the writer's context)
8 findings. Fixed: the summary did not say how close the related spouses are,
so allowed distant cousins looked like a failure of the option; texts that
promised marriages between uncles and nieces; slow kinship checks in very
large sets; names and note of families without a name list or without a word
before the name; whose family the children of an outsider join was not
explained; four inexact comments. Written down instead: the technical error
for huge numbers (see above).

## Tests
`FamilySetGeneratorTests` (seed, lineages, share, kinship, ages, rule, values,
names, limit, undo), `KinshipTests`, `FamilySetWindowTests`, and the
fingerprints in `LineageGeneratorTests`.

## What to try in the app
1. Map > Characters... > "Generate families...": 5 families, 100 %, "Try again".
2. Tick "Avoid consanguinity", press "Generate" (same seed): no second cousins
   or closer marry, more distant relatives still may. Pick "Any common
   ancestor": the summary then says 0 between relatives.
3. "Keep", then "Family tree..." on someone, and its "Houses" view.
