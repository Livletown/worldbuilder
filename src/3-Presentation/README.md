# Set 3: Presentation

**What it does.** How a map is seen and edited: drawing the map, editing tools, windows and panels, image export.

**What it may use / must not do.** May use: set 1. NEVER set 2: screens never read or write files themselves; set 4 connects them to storage.

**Why it is built this way.** Keeping files out of the screen code means the interface can be tested without a disk, and the file format can change without touching the interface.

Subsets: 3.1 Rendering, 3.2 Editing tools, 3.3 Interface, 3.4 Export, 3.5 Object lists (the one list control of characters, dynasties, states, groups and attributes), 3.6 Music (the ambient music player's rules), 3.7 Look (colours, icons and themes of the interface), 3.8 Wiki (reads the pages of `docs/wiki`, shown by Help > Wiki).
