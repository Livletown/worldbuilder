# Report: Ctrl+Z inside unfinished gestures (5 December 2026)

The project owner asked for "Ctrl-Z while editing, moving background or
adding nodes with Draw straights". No file format change.

## What was built, and where (subsets 3.2 and 3.3)
1. `IUndoesOwnSteps` (3.2, new): a tool that has steps of its own, not yet
   in the map's undo history. `EditingSession.Undo` and `Redo` ask the tool
   in use first; only when it has nothing of its own does the map's history
   undo or redo.
2. Draw straight (`PenToolNodes.cs`): Ctrl+Z takes back the last node
   clicked, Ctrl+Y (or Ctrl+Shift+Z) puts it back; a new click forgets the
   taken-back nodes, as any undo history does. Ctrl+Z while a freehand
   stroke is still being dragged drops that stroke.
3. Edit shape (`ShapeToolMouse.cs`): Ctrl+Z while a drag is still going on
   (mouse button down) drops the drag; each finished drag was already a
   map step, so Ctrl+Z undoes it as before.
4. Move image (`BackgroundTool.cs`): Ctrl+Z puts the image back where it
   was before its last move or resize, Ctrl+Y moves it again. These steps
   belong to the tool (the image is still not in the map's history,
   `MapEditorBackground.cs` explains why); choosing another picture
   forgets them.

## Choices made without the owner (he can overrule them)
- The image's moves are undone only while the Move image tool is in use;
  with another tool, Ctrl+Z undoes map changes. Inferred to be what
  "Ctrl-Z while moving background" means.

## What to try in the app
1. Draw straight (N): click 4 nodes, press Ctrl+Z twice: two nodes go;
   Ctrl+Y: one comes back. With no node left, Ctrl+Z undoes the map.
2. Move image (G): move the image twice; Ctrl+Z twice puts it back.
3. Edit shape (O): start dragging a node, press Ctrl+Z before releasing.
