# Report: version 0.83.0, nicknames (27 December 2026)

The project owner's request: a part for the nickname of rulers, for example
Charles "The Bold" Karling. File format 1.35.

## What was built
- **World > Characters...**, part Person: a box **Nickname**, for anyone, ruler or
  not. It is typed without quotation marks; marks typed are taken off.
- A person with a nickname is written name, nickname, dynasty: on the state
  card, the map modes of rulers and their legend, the timeline, the parliament,
  the offices, and the lists, where the search finds nicknames too.
- A box of the family tree is narrow: it shows Charles “The Bold”, and the whole
  name when the mouse rests on it.
- The example world (File > Demo map) has two nicknames.

## Where
- `CharacterNames.cs`, `CharacterBookNames.cs`, `Character.cs` (1.9): the nickname
  and how the whole name is written.
- `CharactersJson.cs` (2.1): the optional field `nickname`.
- `CharactersWindowFields.cs` (3.3): the box.

## Why this way
- Rulers are ordinary characters, so everyone can have a nickname, also
  someone who does not reign yet.
- It is a field of its own, not a part of the name: a child named after Charles by
  the generator is called Charles, not Charles “The Bold”.
- An app of format 1.34 opens the file, shows the name alone and keeps the nickname.

## Inferred, not asked (say if you want otherwise)
- The dynasty is written only for people with a nickname. Everyone else is shown as
  before.
- When the name already ends with the dynasty ("Charles Karling"), the nickname
  goes in the middle and the dynasty is not written twice (Philippe “The Fortunate” de Valois).
- The quotation marks are curved (“ ”).

## What is not done
- Short messages and the generators of families leave out the dynasty.
- One nickname for the whole life: it does not change with the date.
- Nicknames are not generated.
- A nickname already typed in a name ("Aldric the Old") stays there until moved
  by hand.

## Review
A separate review, without the writer's context, found no lost data and no crash.
Fixed: the nickname came after "de" in "Philippe de Valois"; the dynasty was
missing in the window of the next holder and the title of the family tree; a
search with quotation marks, or with first name and dynasty in the holders of an
office, found nobody; half a pair of quotation marks could stay.

## What to try in the app
1. File > Demo map, World > Characters..., Harold: change his nickname, Save changes.
2. Click a province of Valmere: the state card shows his whole name.
3. Family tree...: the box shows the nickname.
