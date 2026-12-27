# Report: version 0.86.0, states with the same name (27 December 2026)

The project owner's request: the window **New state** of the Paint bar refused a
name that another state already had. It should not. The file format does not change.

## What was built
- The window accepts a name already used by another state, short or long.
- Nothing else had to change: the States window and renaming never refused it,
  and files, copies and imports find a state by its ID, never by its name.

## Where
`NewValueDraft.cs` (3.3), the checks of that window.

## What stays refused
The same name twice among the values of a category, or among the groups of one
larger group: the request was about states.

## What is not done
The list of the Paint bar shows only names, so the same words appear twice. The
legend shows the colours; the States window shows the state above too. The
proposed colour is the next of 12, so it can be one that is already used.

## Review
A separate review, without the writer's context, found no bug. Fixed: the wiki
promised that the new state always gets another colour, and this report said that
the legend shows only names.

## What to try in the app
Paint bar, map mode of states, **New state...**: type the name of a state that
exists, OK, then paint.
