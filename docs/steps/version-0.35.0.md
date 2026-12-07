# Report: version 0.35.0, Select tool clicks (7 December 2026)

The project owner asked for new clicks with the Select tool: a left click
selects ONE province, a right click the whole state or group, and
Ctrl+left click changes the map mode. Asked which map mode, he answered
"next map mode in the list". No file format change.

## What changed
- Left click: always one province (or city, river, lone line). Until
  0.33 a left click in a group level's map mode selected the whole group.
  Shift-click (Cmd-click on a Mac) still adds or takes out; **Ctrl-click
  no longer adds** in the Select tool (other tools are unchanged).
- Right click (press and release that moved less than 6 pixels): the
  whole group on the level shown (group family modes) or the whole state
  shown on the level (States modes, `StateShownOnLevel`); in the rulers',
  holders' and relations modes, the whole top state (inferred, simplest).
  In other modes, the province alone. Shift+right click adds the group or
  state, or takes it out when the clicked province is already selected.
  A right DRAG still moves the map, as before; the map waits for the 6
  pixels before moving, then catches up.
- Ctrl+click: the next map mode in the list; Ctrl+right click: the
  previous one. Both go round at the ends (our addition), and neither
  selects anything.
- Where: `IRightClickTool` and `MapViewInput.cs` (3.1),
  `SelectToolClicks.cs` (3.2), `MapModeSteps.cs` and
  `MainWindowLevelClicks.cs` (3.3). Tool help text updated.
- Tests: `SelectToolClickTests` (unit and real mouse clicks: right click,
  shaky right click, Shift+right click, right drag pans, another tool
  ignores right clicks, Ctrl+click and Ctrl+right click round the list,
  Shift still extends), `GroupPanelTests` updated.

## Review (separate session, without the writer's context)
Applied: Shift+right click on a large state used a slow list check (now a
set); a shaky right click no longer moves the map by a few pixels; the
state of each province is worked out once per state, not per province;
an unused field removed; comments corrected; more tests. Written down:
- On macOS, Ctrl+click is usually the system's right click. We believe
  Avalonia passes it as a left click with Ctrl held, so on a Mac it
  changes the map mode (not tested on a Mac; inferred).
- Ctrl+left acts on the press, Ctrl+right on the release.
- Ctrl+drag no longer draws an area that adds to the selection (use Shift+drag).
- Pressing the right button in the middle of a left drag still ends that
  drag (an older behaviour).
- Ctrl+click into the relations mode shows it with no state chosen yet
  (click a state to choose one, as before).

## Not done
- Rearranging the order of map modes (the owner's follow-up): a separate
  change with a file format version, merged only with his approval.

## What to try in the app
1. Make a group family or a States attribute and show one of its levels.
2. Left click a province: only it is outlined. Right click it: the whole
   group or state is. Shift+right click another state: it is added.
3. Ctrl+click anywhere on the map: the next map mode; Ctrl+right click:
   the previous one.
