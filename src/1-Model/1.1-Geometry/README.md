# 1.1 Geometry

**What it does.** The shapes: points, borders and provinces stored as a shared-border graph (each border once, used by both neighbouring provinces). Graph operations (add a line, intersections, snapping, closed-region detection, split, merge), a spatial index, and border simplification for zoomed-out views.

**What it may use / must not do.** Uses nothing. Must not know about styles, attributes, dates, files or screens.

**Why it is built this way.** Shared borders mean no gaps or overlaps between provinces and exact SVG export (design doc, decision 6). Rounding errors in line intersection are the main risk of the whole project, so this folder gets the most tests.

**What is here now.** Step 1: the building blocks (`Position`, `MapPoint`, `Border`, `Province` with rings of `BorderStep`s, `StableIds`, `ExtraFields`). Step 2a: `BorderGraph`, a changeable network of points and borders. `AddLine` cuts a drawn line and the borders it meets at every crossing, snaps anything closer than the snap distance to one junction, and never doubles a border (algorithm and its 5 steps: `LineAdder.cs`). `FindSnapTarget` tells the drawing tools where a click would land. Plain arithmetic in `SegmentMath.cs`.

**Why ExtraFields lives here.** Every kind of element must carry it, and Geometry is the one subset all of them may use. It is plain text the model never reads, so Geometry still knows nothing about files. `PlainFileName` (0.32.0) is here for the same reason: background images (1.5) and flags of states (1.9) both check that a name written in a map file is one plain picture file name in the map's own folder; it only looks at the text of the name, never at the disk.

Step 2b: `ProvinceMap`, a border graph with its provinces kept in step. Every closed area becomes a province (`FaceFinder.cs` walks round the areas; `FaceLayout.cs` finds which area holds each island). Drawing a line splits the provinces it crosses: one piece keeps the ID and name, normally the largest but never an island drawn inside (`ProvinceUpdater.cs`, `PieceRanking.cs`); `MergeProvinces` removes shared borders (`ProvinceMerger.cs`). Opened maps are checked for crossings and provinces that are not one area (`MapChecker.cs`, `ProvinceMatcher.cs`). Ring direction rule: `FaceCycle.cs`.

Step 3: `LineSimplifier` (Douglas-Peucker: fewer positions for zoomed-out views, error under a given tolerance) and `GridIndex` (spatial index: finds the shapes whose box is near a position or inside a box, for picking and drawing only what is visible).

Step 6b: lone borders (no province on either side) and loose ends, for the screen (`BorderFinder.cs`); erasing borders, where the provinces on both sides join and the larger keeps its ID (`BorderEraser.cs`); moving a province, which never takes land from its neighbours and can be fitted to them by pulling its outline onto nearby borders (`ProvinceMover.cs`, `OutlineFitter.cs`). These public methods are in `ProvinceMapTools.cs`.

Step 7b (rivers): `ChannelOutline.cs` (the outline of a river's water channel: banks at half the width, pointed at the ends asked for; since step 10b an angular fjord: a few straight pieces, tapering from the mouth to a sharp tip on land, `Taper`); in `ProvinceMapWater.cs`, removing a province while keeping its borders (its area becomes water), an inner recording of one part of a command (`EditJournal` passes everything on to the outer one), and putting such a record back only if nothing in it changed since.

Step 10c: `PlaceShapes` (`ProvinceMapPlacing.cs`, algorithm in `ProvinceGroupMover.cs`) puts several outlines (`ShapeToPlace`) on the map at once: a whole selection moved, resized or turned, or pasted copies. All of the group is lifted out first, so neighbours inside the group stay together; provinces outside it never lose land; if one of the group would vanish, nothing is done. A single move is now the same algorithm with one province. `TransformedRings` gives a province's outline and holes after a transform (holes move with it since 0.42.1), optionally with new lines for some borders; `DeleteProvinces` removes provinces and the borders only they used.

Step 10e: `ReshapeBorders` (`ProvinceMapReshaping.cs`, algorithm in `BorderReshaper.cs`, request in `BorderReshape.cs`) moves junction points and gives borders new lines IN PLACE: every ID stays, so a shared border changes for both provinces. Refused if a border would cross another, a junction would land on another, or a province would no longer go round the same area (checked with `ProvinceMatcher`). `ElementStates.Compare` now reports borders at a moved point, and provinces along a changed border, as changed (points used to be only added or removed).

0.42.0: `LineMagnet` (`LineMagnet.cs`, `LineMagnetBuild.cs`) pulls a drawn line onto target lines near it: the parts along a target follow every one of its nodes (also along a long straight stroke), a line that only crosses a target is left alone, ends land on a target they stop near, and two targets meeting at a node are followed through it. Used by the river magnet for pen lines and by "Stick to borders" for new rivers (subset 1.5).

**Not yet.** Province names, owners and attributes are edited through commands (steps 4 and 7).
