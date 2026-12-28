# 1.13 List folders

**What it does.** The folders the user makes in the lists of objects (format 1.30): characters, lineages, states, groups, attributes and, since 0.59.0, functions, leagues and dates (since 0.97.0 also parties). `ListFolder` is one folder (a name, the list it belongs to, the folder it lies in, hidden or not); `FolderBook` holds every folder of a map and says which object lies in which folder; `FolderLists` gives each list its key ("characters", "lineages"...).

**What it may use / must not do.** May use 1.1 Geometry, only for `ExtraFields` (fields written by a newer app, kept unchanged). Knows nothing about what the objects are: it only stores their IDs. Never changed in place: every change gives a new book, so undo keeps the old one (the commands are in `FolderCommands.cs`, subset 1.5).

**Why it is built this way.** The project owner asked (25 December 2026) that every list works the same way, with groups and subgroups made by hand that can be folded or hidden. One book for all lists means one set of rules, one place in the file and one set of commands. They are called "folders" in the code because "group" already means a group of provinces (subset 1.3).

The name lists of this computer have such a book too, kept in `NameLibrary` (subset 1.10) and not in a map; a name list has no ID, so its name stands in the book.

An object lies in one folder at most. Its place is kept when the object is removed, and simply not used: Ctrl+Z brings the object back into its folder. Removing a folder never removes what is in it: that moves up to the folder above.
