# 3.3 Interface

**What it does.** Windows, panels and controls: the application object and theme, the main window and toolbar, later the province panel, timeline, map-mode switch, legend, search and statistics.

**What it may use / must not do.** May use: set 1, 3.1 and 3.2.

**Why it is built this way.** App sets the theme. MainWindow shows the version, the map (MapView from 3.1) and a status line naming the province under the cursor. Until maps can be drawn and opened (steps 4 and 6), it shows a made-up map of 5,000 provinces (`DemoMap.cs`), built in the background so the window opens at once; the renderer's speed tests use the same map.

Layout lives in .axaml files; the matching .axaml.cs file holds the code behind it.
