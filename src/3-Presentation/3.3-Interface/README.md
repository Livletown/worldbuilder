# 3.3 Interface

**What it does.** Every window, panel and control of the app, and what they do when used.

**What it may use / must not do.** May use: set 1, and 3.1, 3.2, 3.5, 3.6, 3.7 and 3.8. Never Storage (set 2) nor Export (3.4): the window asks for files through `IMapFiles` and for pictures through `IMapExport`, and the app host (4.1) connects those. No file here chooses a colour or draws a symbol: they come from 3.7 Look.

**Why it is built this way.** Every place of the window answers one question, so that a newcomer knows where to look:

| Place | Question it answers | Files |
|---|---|---|
| Menu bar | What can be done? Everything, by subject: File, Edit (what exists), View (what is seen), Map (what it is made of), World (who lives in it), Tools, Help | `MainWindow.axaml`, `MainWindowMenu.cs`, `MainWindowWorld.cs`, `MainWindowSharing.cs` |
| Command bar | What do I look at? Map mode and date; and the actions of every minute | `MainWindowMapModes.cs`, `MainWindowDates.cs`, `MainWindowToolbar.cs`, `MapModeList.cs` |
| Toolbox (left) | What does the mouse do? One icon per tool | `ToolHelp.cs` (name, icon, help of each), `EditingSessionTools.cs` |
| Tool bar | How does this tool work? Only the settings of the tool in use | `MainWindowToolControls.cs`, `MainWindowStyleBar.cs`, `MainWindowPaint*.cs`, `MainWindowRivers.cs`, `MainWindowSplit.cs`, `MainWindowIslands.cs`, `MainWindowBackground.cs`, `MainWindowSeveralImages.cs` |
| Side panel (right) | What is selected, which attributes exist, what is drawn: three tabs | `AttributePanel*.cs`, `FeaturePanel.cs`, `MainWindowLook.cs`, `MainWindowFlags.cs`, `MainWindowSubstates.cs`, `MainWindowStateNames.cs`, `MainWindowReferenceMode.cs` |
| Side panel, with the Cartography tool | What do I draw, and how does the drawn layer look? | `CartographyPanel*.cs`, `SymbolTile.cs`, `SliderRow.cs`, `MainWindowCartography.cs`, `EditingSessionCartography.cs` |
| On the map | Legend, card of the selected state | `LegendBox.cs`, `StatePanel*.cs` |
| Under the map | History text and timeline, hidden at first | `HistoryPanel*.cs`, `HistoryEditorBox*.cs`, `HistoryChronicleView.cs`, `Timeline*.cs` |
| End of the menu bar | Is the map read-only, is there a newer version, which music? | `MainWindowViewMode.cs`, `MainWindowUpdates.cs`, `MusicControl.cs` |
| Status bar | What just happened, what is under the mouse, zoom | `MainWindow.axaml.cs`, `MainWindowNames.cs` |

Windows beside the map (`ToolWindows.cs`: they never block it, one of each kind, they follow every change): States, Characters, Dynasties, Offices, Dates, Name lists, Family tree, Parliament, Elections, Settings, Updates (`UpdateWindow.cs`; its steps are in `AppUpdateDesk.cs`, and the app host finds, downloads and installs through `IAppUpdates`), Wiki (`WikiWindow.cs`, `WikiPageView.cs`; the pages are read by 3.8). Their long details are cut into tabs by `SectionTabs.cs`; their lists are the `ObjectBrowser` of 3.5, described in `StateList.cs`, `CharacterList.cs`, `LineageList.cs`...; `*Open.cs` opens each one.

**Rules for something new.**
- A command has one entry in a menu ("Find a command" searches the menus, `FindCommandWindow.cs`) and, when it has keys, one line in `Shortcuts.cs`; `MainWindowCommands.cs` joins the two. The user can change the keys (`SettingsWindowShortcuts.cs`).
- A name says WHAT in one to three plain words. HOW, examples and side effects go behind an `InfoButton`. Problems, results and what a tool waits for stay written.
- A choice of the computer (theme, keys, start) goes in `AppPreferences.cs` and the settings window; a choice about the map goes in the map.
- A feature added, renamed or removed is also changed in the wiki (`docs/wiki-guide.md`); tests compare the two.
- The checks of a window are in a `*Draft.cs` file, testable without a window.

**Words.** The code keeps the first names of some things: lineage = "dynasty", function = "office", view mode = "read-only map", reference mode = "second map mode", state panel = "state card", shape tool = "Reshape", scale tool = "Transform". Map files keep these too, so old maps open.

`TinyProvincesWindow.cs` (Edit > Merge tiny provinces...) finds slivers, selects them on the map and merges those still selected.

`NextHolderWindow*.cs` (Offices > Next holder...) shows the line of succession of an office and appoints the next holders; `FamilyTreeWindowSuccession.cs` (Offices > See succession) shows all its holders in the family tree window.

`SuccessionRisksWindow*.cs` (World > Succession risks...) lists the second offices, foreign inheritances and succession crises that subset 1.17 finds among the successions of the map. `SuccessionLawWindow.cs` asks for the law of succession of one or several offices (format 1.36), with the boxes of `SuccessionLawBoxes.cs` (also in the Next holder window) and the words of `LawWords.cs`. `UndoKeys.cs` gives a window its Ctrl+Z. `LateMenu.cs` makes every menu whose lines are written when it opens (filled by hand in `Opening`, it would stay empty).

`Elections*.cs` (World > Elections..., the simulator of 1.18 and 1.19). `ElectionDesk.cs` holds the country shown, runs it again in the background after each change and tells the pages; it is testable without a window. `ElectionsWindow*.cs` has the country at the top, five pages at the left (what goes in: `ElectionsPeople*.cs`, `ElectionsChanges.cs`, `ElectionsParties*.cs`, `ElectionsOffices*.cs`, `ElectionsOpinion.cs`) and the results at the right (what comes out: `ElectionsResults.cs`, `ElectionChart*.cs`, `OutcomeView.cs`, `VotesByTrait.cs`, `WhoWasElected.cs`, `SeatArc.cs`, `ShareBar.cs`), so that every change is seen at once. Who can vote, and who can be elected (`ElectionsOfficesPeople.cs`), is a board of blocks to drag, as in Scratch (`VoterRuleBoard*.cs`; the look: `RuleHexagon.cs`, `RuleRows.cs`, `RuleStack.cs`; the lists: `PickList.cs`). Everything must hold with fifteen traits and ten parties (0.94.0): a trait is one thin line or one entry of a list until it is opened; `ManyTraitsPictures.cs` in the tests shows such a country. Settings that change with time (0.103.0): `YearsBar.cs` is the line of years, `ElectionDeskSettings.cs` knows which year is shown, `ElectionsPageInTime.cs` makes pale what is not set in it. `CountryFromMapForm.cs` and `ResultsOnMapPanel.cs` go to and from the map (1.20).

`Parties*.cs` (World > Parties..., 0.99.0) is the list of the parties of all the countries, as for states and characters: `PartyList.cs` (rows, filters, copies), `PartyBoxes.cs` (names, colour and years, also used in the Elections window), `PartyReplaceForm.cs` (split, merge, new name), `PartyResultsView.cs`. `ElectionsOfficesLink.cs`, `CountryOfficesPart.cs` and `FunctionsWindowElections.cs` tie elections and offices, from both sides. `ElectionsOfficesRegions.cs` and `RegionResults.cs` are the seats of each region, going in and coming out; `ElectionsWindowModels.cs`, `HistoricalModelsForm.cs` (tree, search, for whom) and `HistoricalModelCard*.cs` (what is elected, how it fits) show the historical models of 1.25 in the Elections window (0.100.0).

`GeneratePeopleWindow*.cs` (World > Generate people..., 0.92.0) is the one window of the generators. It holds what they share (start, `SpousesPanel.cs`, lives, names, seed, Keep) and shows one maker (`IPeopleMaker.cs`) for each start: `ThroneMakerPart*.cs` (rulers and events), `HousesMakerPart*.cs` (houses and weddings), `FamiliesMakerPart*.cs` (families at random, descendants), `KinMakerPart.cs` (relatives), `LinkMakerPart.cs` (the ways to link two people, 0.106.0: their list is `LinkList.cs`, what is added `LinkChanges.cs`). The work runs beside the window (`GeneratePeopleWindowRun.cs`); its picture is `PeoplePicture.cs`, with bands along the years (`YearBands.cs`, `ReignBar.cs`, `HouseTimeline.cs`). In `HouseTimeline*.cs` the mouse draws houses and weddings; the rows follow through `HousesMakerPartDrawing.cs` (0.93.0). `ThroneVotePart.cs` asks who stands for each party when a vote gives the throne, with the boxes of `TakerChoice.cs`. `GeneratorMemory.cs` keeps the choices until the map is closed. `DrawingViewer*.cs` zooms and moves any drawing (family trees too). `FunctionsWindowClaims.cs` lists the claimants of an office.

`EditingSession*.cs` connects one open map's editor (1.5), the tools (3.2) and the view: opening another map starts a new session. `App.axaml.cs` starts the app: `SplashWindow.cs`, then the main window.

`ConquestsWindow*.cs` (View > Conquests..., 0.107.0) compares the states at two dates with subset 1.27; `MainWindowConquests.cs` shows the result on the map in place of the map mode while the window is open.
