# 3.3 Interface

**What it does.** Windows, panels and controls: the application object and theme, the main window and toolbar, the attribute panel, map modes and their legend (steps 7 and 8); later the timeline, search and statistics.

**What it may use / must not do.** May use: set 1, 3.1 and 3.2. Never Storage (set 2): the window asks for files through `IMapFiles`, and the app host (4.1) connects that to storage.

**Why it is built this way.** App sets the theme. MainWindow shows the version, the toolbar, the map (MapView from 3.1) and two status lines (the province under the cursor; the last tool message). Its toolbar reactions are in `MainWindowToolbar.cs`. `EditingSession` connects one map's editor (1.5), the tools (3.2) and the view, so "open another map" means "start a new session". At start the window shows a made-up map of 5,000 provinces (`DemoMap.cs`), built in the background so the window opens at once; "New empty map" gives a blank map to draw on.

Files (step 6): `MainWindowFiles.cs` holds the rules (what is unsaved, when to autosave, recovery), `MainWindowFileButtons.cs` the buttons, dialogs (`ChoiceDialog`) and start-up. The background image (`MainWindowBackground.cs`) belongs to the map: its name and place are in the map editor, its bytes in the window, and it is saved as a copy beside the map file.

Tools (step 6b): Pan (called Move before), Draw, Select, Erase, Move province, with "Fit to neighbours" (on by default) and "Fit selected".
Attributes (step 7): `AttributePanel` (right side: the user's attributes with New, Edit, Delete; then the name and values of the selected provinces, `AttributePanelValues.cs`), `AttributeDialog` (create or change one attribute) with its checks in `AttributeDraft` (testable without a window), and `MainWindowMapModes.cs` (the "Map mode" list: plain provinces or one attribute; a new attribute is shown at once). Group families (step 7 part B): `FamilyDraft.cs` and `AttributeDialogFamily.cs` (levels and groups in the attribute window), `AttributePanelGroups.cs` (one row per level to place the selection in a group, or in a new one), and one map mode per level, where a Select click picks the whole group.
Map modes (step 8): `MapModeList.cs` builds the numbered list (plain provinces, then each attribute, a family's levels largest first; keys 1 to 9 and 0 for the first ten), `LegendBox.cs` draws the legend floating in the map's lower-left corner (its content comes from `MapLegend`, subset 1.3, so exported pictures can share it; the L key hides it), and `MainWindowMapModes.cs` connects them to the "Map mode" list (Alban's choice: keep the list, add keys, floating legend).
Border styles (step 6c): the style list shows the built-in styles, then the map's own custom styles (`MainWindowStyleBar.cs`, with New style / Edit style / Delete style); `CustomStyleDialog` (every setting on a slider in plain words, with a live preview of a 700 km and a 140 km line) and `CustomStyleDraft` (the values while they change).

Rivers and cities (step 7b): River and City tools; the "New rivers" row (magnet, split provinces, water channel, channel width: `MainWindowRivers.cs`); `FeaturePanel` (right side, above the attributes, only while a river or city is selected: name, the river's three effects and width, Delete; the Delete key does the same).

Layout lives in .axaml files; the matching .axaml.cs file holds the code behind it.
