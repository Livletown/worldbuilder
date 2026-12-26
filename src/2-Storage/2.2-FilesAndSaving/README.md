# 2.2 Files and saving

**What it does.** Writing and reading files safely: snapshot, write to a temporary file, then swap; autosave and crash recovery; the optional compressed variant; background images beside the map file.

**What it may use / must not do.** May use: set 1 and 2.1.

**Why it is built this way.** Writing to a temporary file first means a crash during saving never corrupts the map.

**What is here now (step 6).** `SafeFileWriter` (temporary file, flush to disk, swap); `MapFileStore` (save and open in the background; a name ending in ".gz" is compressed with gzip, and compressed files are recognised by their first bytes); `BackgroundFiles` (the background image saved as a copy beside the map, named after it: the project owner's choice; since format 1.8 other images too, numbered "-2", "-3"...); `AutosaveStore` (copies in a private recovery folder, one locked slot per running app; a slot found unlocked at start was left by a crash).

**One file for everything (0.65.0).** `MapPackage` writes and reads `.worldmap` files, which the app offers first: a zip holding `map.json` (the same text) and every picture. Nothing is unpacked on the disk, and sizes are limited. The older kinds of files are still read and written, and "Save" keeps the kind of the file opened. Autosaves keep the pictures apart, so that a copy every two minutes does not write them again.

**Name lists (format 1.17, 0.27.0).** `NameListsFile` reads and writes the file of name lists (the app's own list of names on this computer, and the files made by Export to give lists to friends): a small JSON file, read leniently (unknown fields ignored), saved through `SafeFileWriter`. The lists are not part of any map. Layout 1.2 (0.59.0) adds the folders of the lists; an older app leaves them out when it saves.

**Lineage presets (0.28.0).** `LineagePresetsFile` reads and writes the lineage generator's presets ("Medieval", "Elves", "Modern"...), in a file of their own (`worldbuilder-lineage-presets`), with the same lenient reading and safe saving. Presets saved before "Modern" existed get it once (`LoadSettings`).

**Flags of states (format 1.20, 0.32.0).** `PictureFiles` writes each flag picture beside the map file under the name the map gives it ("flag-" and 12 letters of the picture's fingerprint, so the same picture always has the same name and a save never writes one picture over another), before the map itself, and reads them back when opening; a missing picture does not stop the map from opening.

**Characters and states between maps (0.33.0).** Export needs nothing new: the shared parts are an ordinary map file with no provinces (`MapFileStore`, flags beside it). `SharedPartsFile` reads a map (or such a file) for an import: only its characters and states, each with a NEW ID of the same kind (`StableIds.NewIdLike`), and every place naming it follows; a date with the number of one of the open map's dates takes its ID. The renaming works on the file's text (each value of an "id" field, then every equal text value), so no field is forgotten, even one from a newer version.

**Portraits of characters (format 1.29, 0.57.0).** `PictureFiles` (called `FlagFiles` before) treats portraits exactly like flags; their names start with "portrait-".
