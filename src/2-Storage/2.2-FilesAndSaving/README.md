# 2.2 Files and saving

**What it does.** Writing and reading files safely: snapshot, write to a temporary file, then swap; autosave and crash recovery; later the optional compressed variant and background images.

**What it may use / must not do.** May use: set 1 and 2.1.

**Why it is built this way.** Writing to a temporary file first means a crash during saving never corrupts the map.

**What is here now (step 1).** `SafeFileWriter` (temporary file, flush to disk, swap) and `MapFileStore` (save and open in the background). Autosave, crash recovery and the compressed variant arrive in step 6.
