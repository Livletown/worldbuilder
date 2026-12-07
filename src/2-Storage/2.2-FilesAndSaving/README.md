# 2.2 Files and saving

**What it does.** Writing and reading files safely: snapshot, write to a temporary file, then swap; autosave and crash recovery; the optional compressed variant; background images beside the map file.

**What it may use / must not do.** May use: set 1 and 2.1.

**Why it is built this way.** Writing to a temporary file first means a crash during saving never corrupts the map.

**What is here now (step 6).** `SafeFileWriter` (temporary file, flush to disk, swap); `MapFileStore` (save and open in the background; a name ending in ".gz" is compressed with gzip, and compressed files are recognised by their first bytes); `BackgroundFiles` (the background image saved as a copy beside the map, named after it: the project owner's choice; since format 1.8 other images too, numbered "-2", "-3"...); `AutosaveStore` (copies in a private recovery folder, one locked slot per running app; a slot found unlocked at start was left by a crash).

**Name lists (format 1.17, 0.27.0).** `NameListsFile` reads and writes the file of name lists (the app's own list of names on this computer, and the files made by Export to give lists to friends): a small JSON file, read leniently (unknown fields ignored), saved through `SafeFileWriter`. The lists are not part of any map.

**Lineage presets (0.28.0).** `LineagePresetsFile` reads and writes the lineage generator's presets ("Medieval", "Elves"...), in a file of their own (`worldbuilder-lineage-presets`), with the same lenient reading and safe saving.
