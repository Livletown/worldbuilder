# Report: editing improvements, version 0.16.0 (5 December 2026)

The project owner asked, before a night away, for seven things "to add
now". All were built in one pull request, with the choices below made
without him (he can overrule each one). No file format change (still 1.7).

## What was built, and where
1. **Stretched noise when resizing provinces** (bug): see
   `fix-stretched-details.md`. Recipes now follow cut, moved and resized
   borders, so the Scale/Rotate tool regenerates or keeps the details
   instead of stretching them. (Established by tests: ScaleKeepsDetailsTests.)
2. **Ctrl+Z inside unfinished gestures**: see `gesture-undo.md`. After the
   review: once Ctrl+Z goes past a tool's own steps to the map history,
   Ctrl+Y redoes that map step (`IUndoesOwnSteps.ForgetRedo`).
3. **Edit shape on rivers and lone lines** (3.2 `ShapeToolTargets.cs`,
   `ShapeLine.cs`; 1.5 `RiverLinesCommand.cs`): click a river or a lone
   line with Edit shape, or select it with Select and press O. A river's
   effects (cut, channel) are taken back and made again on its new line.
4. **Moving cities, rivers and lone lines** (1.5 `MoveSelectionCommand.cs`
   and `MoveSelectionCommandLines.cs`; 3.2 `SelectToolMoveFeatures.cs`):
   drag anything selected with Select; everything moves as one step.
5. **Several islands at once** (1.7 `AddIslandsCommand`, 3.2
   `IslandToolGroups.cs`): Shift+drag places another group; Apply adds all
   groups as one step; the status line counts the islands really drawn.
6. **Curved cuts** (1.6 `CutSplitter.cs`): a new split method between
   "Grow from centres" and "Straight cuts": straight cuts, but each bends
   (an arc or an S) and is wavier.
7. **Hide the background image** (3.3 `MainWindowBackground.cs`): View
   menu > "Show the background image", or the box in the Background tab.

Not built: **several background images** needs a file format change, so it
waits for the owner's choice (asked on a card, not in this pull request).

## Choices made without the owner (he can overrule them)
- Image moves are undone with Ctrl+Z only while the Move image tool is in
  use (inferred meaning of "Ctrl-Z while moving background").
- Edit shape on borders and rivers at the same time makes two undo steps;
  if the river half is refused, the border half is undone too.
- A moved lone line gets new IDs and stays selected; put across
  provinces, it cuts them, as any line drawn there would.
- Moving a river that cuts a province in two is refused when only one of
  the two halves is selected (the joined province would drag the other
  half along). Select both halves, or move the river alone.
- Islands: Shift places another group; Ctrl+Z removes the last group (and
  brings back that group's own settings); islands that overlap an earlier
  group are left out; Re-roll changes only the last group.
- The name "Curved cuts" and its place in the list (second).
- Whether the image is hidden is not saved in the map: a map always opens
  with its image shown.

## Review
An independent review session (without the writer's context) found 11
points; all were fixed: hidden image staying hidden on another map; Ctrl+Y
after Ctrl+Z went past the tool's steps; a moved river joining a selected
province with an unselected one; lone lines skipped when moved provinces
landed on them; the island count; a half-applied border+river edit;
missing report and choices (this file); `object?` parameters explained;
the island plan passed as a parameter; plain methods instead of lambdas
in CutSplitter and SelectTool; image moves forgotten when the image is
removed or replaced.

## What to try in the app
1. Draw a styled province, Scale it (Transform tool) with "Regenerate
   styles" off and on: the details keep their size, they do not stretch.
2. Draw straight (N): click nodes, Ctrl+Z, Ctrl+Y.
3. Select a river, press O, drag its nodes.
4. Select a city, a river and a province, drag them together; Ctrl+Z.
5. Island tool (I): drag, Shift+drag elsewhere, Ctrl+Z, Apply.
6. Split tool: method "Curved cuts".
7. View menu > "Show the background image".
