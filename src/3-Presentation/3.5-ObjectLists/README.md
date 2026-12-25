# 3.5 Object lists

**What it does.** The one list control used for every kind of object (0.58.0): characters, lineages, states, groups, attributes and, since 0.59.0, functions, leagues, dates and name lists. It searches, filters, sorts, selects several rows, puts them in folders (subset 1.13) or groups them automatically (by tag, lineage, state above, attribute value...), folds and hides groups, copies, cuts, pastes, tags and removes.

**What it may use / must not do.** May use: set 1. It knows no kind of object: 3.3 describes each kind with an `ObjectListKind` and carries out the actions (`IObjectActions`). It must not run a command itself, except through `IListFolders`.

**Why it is built this way.** The project owner asked that every list work the same way. With one control, a new feature or a fix reaches all of them at once. What decides (which rows match, in which order, under which heading) is plain code without a window (`ObjectListing`, `ObjectTree`), so it can be tested alone.

**What is here.** `ObjectRow` (one object), `ObjectListKind` (one kind of list, with its orders and groupings; `HasTags` is false for the kinds without tags), `ObjectListing` (search, sort), `ObjectTree` + `ListEntry` (headings and rows, indented), `ObjectBrowser` in several files (the control: layout, selection, actions, folders, dragging), `ListMemory` (what is folded, kept while the map is open), `ObjectClipboard` (what was copied; inside the app, so it can be pasted into another map).
