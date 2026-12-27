# Report: version 0.84.0, descendants follow into a dynasty (27 December 2026)

The project owner's request: when someone is added to a dynasty, all their
descendants follow, by default. The file format does not change.
Published together with version 0.85.0.

## What was built
- A person who joins a dynasty takes their children, grandchildren and so on with
  them, in one undo step. The message says how many followed and how many stayed.
- It works in all places where someone joins a dynasty: **Choose...** and **From
  parents** (window Characters), **Add member...** (window Dynasties), **Found a
  new dynasty...**, and the dynasties founded by the generator of families.
- A list beside the button (not in the generator) changes it: **Descendants
  follow**, **Descendants of any dynasty follow**, **Descendants stay**.
- **Found a new dynasty...** has one button **Add person...** instead of two, and
  **Remove all**.

## Where
- `DynastyFollowers.cs` (1.9): who follows. `JoinLineageCommand` in
  `LineageCommands.cs` (1.5): the undo step.
- `DescendantsBox.cs` (3.3): the list, the same in the three windows.

## Inferred, not asked (say if you want otherwise)
- Descendants in another dynasty than the one the person leaves stay there, with
  their own families: else one click could empty another royal house.
- Daughters' children follow like sons' children, whatever the rule of newborns.
- Adopted children follow too.
- **Leave** and **None** take out one person only.

## What is not done
- Descendants of someone who is already a member do not join by themselves. The
  wiki page of dynasties says how to bring them in.
- When husband and wife are in the same dynasty and one of them moves to another,
  their children move too, whichever parent it is.

## Review
A separate review, without the writer's context, found no crash and no lost data.
Fixed: words that did not say that the families of those who stay also stay;
the generator did not say that existing descendants join; removing a large
family from the founding window took one click for each person. Written down: the
two points under "What is not done".

## What to try in the app
1. World > Characters..., someone with children: part Person, Dynasty,
   **Choose...**. The bottom line says how many descendants followed; Ctrl+Z.
2. The same with **Descendants stay**.
