# 1.5 Map document

**What it does.** One open map, and the ONLY way to change it: the document (geometry, styles, attributes, history together), commands (named, undoable actions), undo/redo history, and change notices for the other sets.

**What it may use / must not do.** May use: 1.1 to 1.4. Nothing outside the model.

**Why it is built this way.** If every change goes through a command, every change can be undone and traced; there is no hidden way to modify a map.

**What is here now (step 4).** `MapDocument`: a read-only picture of a whole map (for saving). `MapEditor`: a map open for editing, the one door for changes: `Execute(command)`, `Undo()`, `Redo()`, and a `Changed` notice. Commands: `DrawLineCommand`, `MergeProvincesCommand`. An undo step (`HistoryEntry`) keeps only the elements the command touched, so undo is as fast as the edit. Step 6: `BackgroundImage` (the image's file name and place; not an undo step, see `MapEditorBackground.cs`), `MapEditor.ChangeCount` (for "unsaved changes" and autosave), `MapWithImage` (a map with its image's bytes, shared by storage and the window).
 Step 7: attribute commands (`IAttributeCommand`: `CreateAttributeCommand`, `ChangeAttributeCommand`, `DeleteAttributeCommand` in `AttributeCommands.cs`, and `SetAttributeValueCommand`), `RenameProvinceCommand`, the editor's `Attributes` book (`MapEditorAttributes.cs`: undo keeps the book before and after), and `AttributeInheritance` (a province cut in two gives its values to the new piece).
 Step 7 part B: `PlaceInGroupCommand` (put provinces in a group of one level of a group family, optionally creating the group in the same undo step; its rules keep groups nested).
 Step 6b: `EraseBordersCommand` (one eraser stroke, one undo step) and `MoveProvinceCommand` (move a province, or with no offset "fit province" in place).

 Step 7b: rivers and cities (`River`, `RiverEffects`, `City`, kept in the never-changed `MapFeatures`, before and after in each undo step like the attributes), feature commands (`IFeatureCommand`, run by `MapEditor.Execute` exactly like map commands, so a river can change shapes and itself in one undo step): `AddRiverCommand`, `ChangeRiverEffectsCommand`, `DeleteRiverCommand`, `AddCityCommand`, `MoveCityCommand`, `DeleteCityCommand`, `RenameFeatureCommand`. `RiverShaper` makes and takes back a river's cut or water channel (a channel keeps the record of its carving, `ShapeRecord`, in memory only), `RiverMagnet` pulls pen lines onto magnet rivers, `RiverMaker` styles a river's stroke. Step 10b: `FineSnap` (the snap distance for generated lines, at most 0.01 map units whatever the zoom, so styles keep their details when drawn zoomed out). Rivers and cities are not a subset of their own: they are part of the map document, and a new subset would have to come after 1.5 while 1.5 needs them.

Step 6c: custom border styles live in `MapFeatures` too (`MapFeaturesStyles.cs`: every version of every style, so recipes keep their meaning), changed by `SaveCustomStyleCommand` (new style, or the next version of one) and `DeleteCustomStyleCommand`, each one undo step.
 Step 9: time. The editor keeps the attributes with their history (`Timed`, a `TimedAttributes` from 1.4) and the date shown (`ShowDate`, `ShownDateId`; not an undo step, not saved). `Attributes` is the state at the date shown, so attribute commands work unchanged: what they change is written "from this date on" (`MapEditorAttributes.cs`). Date commands (`ITimeCommand`: `AddDateCommand`, `ChangeDateCommand`, `DeleteDateCommand` in `DateCommands.cs`, run by `MapEditorTime.cs`). A province cut in two gives its history to the new piece (`AttributeInheritance`). `MapDocument.Time` holds the dates and dated values for saving.
 Step 10: `ValueOverSpanCommand` (a time command): the selected provinces get one value from a first date until an end date, as one undo step; refused for group families, whose placing rules cannot be applied over a span.

Format 1.10 (time commands): `MoveGroupUnderCommand` and `CancelGroupMoveCommand` (a group in another larger group from a date on), `MoveGroupToFamilyCommand` with `GroupCopies` (a group and its smaller groups copied into another family, the provinces' values moved from a date on; from the start the old groups are removed).

Step 10c: `TransformProvincesCommand` (move, resize or turn several provinces as one undo step; `ShapeTransform` does the arithmetic with PlainMath; `BorderRestyler` generates styled borders again at the new size), `PasteProvincesCommand` with `CopiedProvince` (copies become new provinces with the same names and values) and `DeleteProvincesCommand`. `ICopiesValues`: a map command can ask the editor to copy values (with their history) to new provinces in the same undo step (`AttributeInheritance.CopyAsked`). Cities behave like provinces for attributes: `SetAttributeValueCommand` and `PlaceInGroupCommand` accept city IDs when given the map's features; values are stored in the same book under the city's ID; `MapEditor.ToDocument` keeps values of existing provinces and cities only.

Erase many (after step 13): `DeleteSelectionCommand` deletes provinces, lone lines, rivers and cities in one undo step (a feature command, so shapes and features change together); rivers first, so a water channel gives its land back; only borders still lone are erased.

Step 10e: `ReshapeBordersCommand` ("Edit shape"): moved junctions, new exact lines, and new routes for styled borders (the style makes them again with the same seed; `BorderRestyler.FromGuide`), as one undo step. An edited exact line loses its recipe (set aside until undo, as for any changed border).

Fix after 0.15.0 (stretched details): recipes follow their borders. A cut styled border's pieces get their part of the recipe (`RecipePieces`, found fast with `RecipePieceIndex`); `TransformProvincesCommand` gives moved or resized borders their moved or regenerated recipe.

**Name note.** The class and its namespace are both called `MapDocument`. Inside other files, `using Map = Worldbuilder.Model.MapDocument.MapDocument;` is sometimes used to make clear the class is meant.

0.16.0: `RiverLinesCommand` gives rivers new lines (Edit shape on rivers); `MoveSelectionCommand` moves provinces, lone lines, rivers and cities together as one step.
