# 3.2 Editing tools

**What it does.** Turns mouse input into map commands. `PenTool`: draw a line (splits provinces, closed loops make new ones) with a snapping marker that shows where the line will join the map. `SelectTool`: click, Shift-click, and merge the selection. `EraserTool` (step 6b): click or drag over borders to erase them, one undo step per stroke. `MoveProvinceTool` (step 6b): drag a province; fits it to its new neighbours when asked. `RiverTool` (step 7b): draw a river (with the pen's line style) or click one to select it. `CityTool` (step 7b): click to add a city, click or drag one to select or move it. `FeatureSelection`: the one selected river or city, shared by both tools and the side panel; `FeaturePicker`: the river or city nearest a click. The pen pulls lines onto rivers whose magnet is on (`RiverMagnet` in 1.5). `ToolSettings`: shared distances (in screen pixels) and colours.

**What it may use / must not do.** May use: set 1 and 3.1. Changes the map only through commands of 1.5 (`MapEditor.Execute`), never by calling `ProvinceMap.AddLine`, `MergeProvinces`, `EraseBorders` or `MoveProvince` itself.

**Why it is built this way.** Tools only translate input into commands; the commands live in the model, so they can be tested without a mouse, and undo works for every tool without the tool doing anything. Each tool plugs into `MapView` through `IMapTool` (3.1) and draws its marks on the view's top sheet, so drawing a stroke never redraws the map.

**Whole groups (step 7 part B).** `SelectTool.GroupOf`: when the window shows a group level's map mode, one click selects every province of the clicked group; the tool only calls the function it is given, so it knows nothing about attributes.

**Not here yet.** Style and roughness brush (after the terrain style lab, step 5).
