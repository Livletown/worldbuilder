# 3.3 Interface

**What it does.** Windows, panels and controls: the application object and theme, the main window and toolbar, later the province panel, timeline, map-mode switch, legend, search and statistics.

**What it may use / must not do.** May use: set 1, 3.1 and 3.2.

**Why it is built this way.** Step 0 only has App (theme) and MainWindow (welcome text and version number).

Layout lives in .axaml files; the matching .axaml.cs file holds the code behind it.
