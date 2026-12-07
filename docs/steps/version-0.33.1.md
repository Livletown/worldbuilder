# Report: version 0.33.1, state attribute map modes by level (7 December 2026)

The project owner's answer to the open question of 0.29.0 (state
attributes): each state attribute now gets ONE MAP MODE PER LEVEL of
states, like the States attribute's own modes. No file format change.

## What changed
- `StateValueMapModes.cs` (subset 1.9): the modes "States: Political
  system (top states)", "States: Political system (1 level down)", and so
  on, one per level the States attribute reaches at any date. On a
  level's mode, a province shows the value of the state shown for it on
  that level (`StateShownOnLevel`, the same state as the plain level
  mode: a vassal drawn in its own colour stops there). That state's OWN
  value only: a state without a value is grey, even if a state above it
  has one (before, the nearest state above with a value was used).
- Keys: "state-value:<level>:<attribute ID>"; the top level keeps the key
  0.29.0 to 0.33.0 used ("state-value:<attribute ID>"), so a saved look
  showing a state attribute still opens on the top states.
- `FunctionMapModes.KeysOf` takes the deepest level; `MapModeList.cs`
  passes the deepest level reached at any date, as for the level modes.
- Tests: `StateValueModeTests` (keys, names, which state is shown on
  each level), `StateAttributesTests` (window list, names, legend).

## Not done
- Nothing else changes: the States window, the file and the side panel
  are as in 0.29.0.

## What to try in the app
1. Give a kingdom and one of its duchies different values of a state
   attribute (States window, Attributes part).
2. In the Map mode list, compare "States: <attribute> (top states)" (the
   whole kingdom in its value) and "(1 level down)" (the duchy in its own
   value, the other duchies grey if they have none).
