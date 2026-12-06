# 1.9 Characters

**What it does.** The people of a world (the project owner's characters-and-states spec, part 1): each `Character` has a name, a sex, a birth and a death (`CharacterDate`: a number on the same scale as the history dates' numbers, plus an optional text such as "c. 1032"), a father, a mother, adoptive parents, a "born out of wedlock" mark and notes. Marriages (`Marriage`) join two characters, with optional marriage and divorce dates. `CharacterBook` holds them all and answers family questions (children, spouses, siblings); `CharacterRules` checks a book (no one is their own ancestor); `LifeSpan` says who is alive and how old at a date; `FamilyTreeLayout` places the boxes of a family tree around one person.

**What it may use / must not do.** May use 1.1 Geometry, but only for IDs (`StableIds`) and `ExtraFields` (fields from newer app versions, kept unchanged). Knows nothing about provinces, the history's date list, files or the screen. Changes only through commands (subset 1.5): a book is never changed, each change makes a new one.

**Why it is built this way.** Characters are not attributes of provinces, so they get their own subset; later parts (lineages, functions, character attributes) build on it. A marriage is stored ONCE, as its own object, rather than on both spouses, so the two sides can never disagree. Character dates are plain numbers, not entries of the date list, so a birth never adds a date to the history (spec 1.2). A never-changing book makes undo simple: keep the old book.

**Scale.** Built for a few thousand characters per map (spec E2): lookups use dictionaries, and the family tree places at most a few hundred boxes.
