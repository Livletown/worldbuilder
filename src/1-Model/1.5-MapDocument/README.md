# 1.5 Map document

**What it does.** One open map, and the ONLY way to change it: the document (geometry, styles, attributes, history together), commands (named, undoable actions), undo/redo history, and change notices for the other sets.

**What it may use / must not do.** May use: 1.1 to 1.4. Nothing outside the model.

**Why it is built this way.** If every change goes through a command, every change can be undone and traced; there is no hidden way to modify a map.

**What is here now (step 1).** `MapDocument`: the whole map, built once and then only read. Commands and undo arrive in step 4; until then nothing can change a map after it is built.

**Name note.** The class and its namespace are both called `MapDocument`. Inside other files, `using Map = FantasyMap.Model.MapDocument.MapDocument;` is sometimes used to make clear the class is meant.
