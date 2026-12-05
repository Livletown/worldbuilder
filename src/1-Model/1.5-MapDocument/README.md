# 1.5 Map document

**What it does.** One open map, and the ONLY way to change it: the document (geometry, styles, attributes, history together), commands (named, undoable actions), undo/redo history, and change notices for the other sets.

**What it may use / must not do.** May use: 1.1 to 1.4. Nothing outside the model.

**Why it is built this way.** If every change goes through a command, every change can be undone and traced; there is no hidden way to modify a map.

**What is here now (step 4).** `MapDocument`: a read-only picture of a whole map (for saving). `MapEditor`: a map open for editing, the one door for changes: `Execute(command)`, `Undo()`, `Redo()`, and a `Changed` notice. Commands: `DrawLineCommand`, `MergeProvincesCommand`. An undo step (`HistoryEntry`) keeps only the elements the command touched, so undo is as fast as the edit. Step 6: `BackgroundImage` (the image's file name and place; not an undo step, see `MapEditorBackground.cs`), `MapEditor.ChangeCount` (for "unsaved changes" and autosave), `MapWithImage` (a map with its image's bytes, shared by storage and the window).
 Step 7: attribute commands (`IAttributeCommand`: `CreateAttributeCommand`, `ChangeAttributeCommand`, `DeleteAttributeCommand` in `AttributeCommands.cs`, and `SetAttributeValueCommand`), `RenameProvinceCommand`, the editor's `Attributes` book (`MapEditorAttributes.cs`: undo keeps the book before and after), and `AttributeInheritance` (a province cut in two gives its values to the new piece).
 Step 7 part B: `PlaceInGroupCommand` (put provinces in a group of one level of a group family, optionally creating the group in the same undo step; its rules keep groups nested).
 Step 6b: `EraseBordersCommand` (one eraser stroke, one undo step) and `MoveProvinceCommand` (move a province, or with no offset "fit province" in place).

**Name note.** The class and its namespace are both called `MapDocument`. Inside other files, `using Map = FantasyMap.Model.MapDocument.MapDocument;` is sometimes used to make clear the class is meant.
