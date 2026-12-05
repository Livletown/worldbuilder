# 1.5 Map document

**What it does.** One open map, and the ONLY way to change it: the document (geometry, styles, attributes, history together), commands (named, undoable actions), undo/redo history, and change notices for the other sets.

**What it may use / must not do.** May use: 1.1 to 1.4. Nothing outside the model.

**Why it is built this way.** If every change goes through a command, every change can be undone and traced; there is no hidden way to modify a map.

**What is here now (step 4).** `MapDocument`: a read-only picture of a whole map (for saving). `MapEditor`: a map open for editing, the one door for changes: `Execute(command)`, `Undo()`, `Redo()`, and a `Changed` notice. Commands: `DrawLineCommand`, `MergeProvincesCommand`. An undo step (`HistoryEntry`) keeps only the elements the command touched, so undo is as fast as the edit. Step 6: `BackgroundImage` (the image's file name and place; not an undo step, see `MapEditorBackground.cs`), `MapEditor.ChangeCount` (for "unsaved changes" and autosave), `MapWithImage` (a map with its image's bytes, shared by storage and the window).
 Step 7: attribute commands (`IAttributeCommand`: `CreateAttributeCommand`, `ChangeAttributeCommand`, `DeleteAttributeCommand` in `AttributeCommands.cs`, and `SetAttributeValueCommand`), `RenameProvinceCommand`, the editor's `Attributes` book (`MapEditorAttributes.cs`: undo keeps the book before and after), and `AttributeInheritance` (a province cut in two gives its values to the new piece).
 Step 7 part B: `PlaceInGroupCommand` (put provinces in a group of one level of a group family, optionally creating the group in the same undo step; its rules keep groups nested).
 Step 6b: `EraseBordersCommand` (one eraser stroke, one undo step) and `MoveProvinceCommand` (move a province, or with no offset "fit province" in place).

 Step 7b: rivers and cities (`River`, `RiverEffects`, `City`, kept in the never-changed `MapFeatures`, before and after in each undo step like the attributes), feature commands (`IFeatureCommand`, run by `MapEditor.Execute` exactly like map commands, so a river can change shapes and itself in one undo step): `AddRiverCommand`, `ChangeRiverEffectsCommand`, `DeleteRiverCommand`, `AddCityCommand`, `MoveCityCommand`, `DeleteCityCommand`, `RenameFeatureCommand`. `RiverShaper` makes and takes back a river's cut or water channel (a channel keeps the record of its carving, `ShapeRecord`, in memory only), `RiverMagnet` pulls pen lines onto magnet rivers, `RiverMaker` styles a river's stroke. Rivers and cities are not a subset of their own: they are part of the map document, and a new subset would have to come after 1.5 while 1.5 needs them.

Step 6c: custom border styles live in `MapFeatures` too (`MapFeaturesStyles.cs`: every version of every style, so recipes keep their meaning), changed by `SaveCustomStyleCommand` (new style, or the next version of one) and `DeleteCustomStyleCommand`, each one undo step.
 Step 9: time. The editor keeps the attributes with their history (`Timed`, a `TimedAttributes` from 1.4) and the date shown (`ShowDate`, `ShownDateId`; not an undo step, not saved). `Attributes` is the state at the date shown, so attribute commands work unchanged: what they change is written "from this date on" (`MapEditorAttributes.cs`). Date commands (`ITimeCommand`: `AddDateCommand`, `ChangeDateCommand`, `DeleteDateCommand` in `DateCommands.cs`, run by `MapEditorTime.cs`). A province cut in two gives its history to the new piece (`AttributeInheritance`). `MapDocument.Time` holds the dates and dated values for saving.

**Name note.** The class and its namespace are both called `MapDocument`. Inside other files, `using Map = FantasyMap.Model.MapDocument.MapDocument;` is sometimes used to make clear the class is meant.
