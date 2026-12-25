# Report: version 0.58.0, every list works the same way (25 December 2026)

The project owner's request: filter each list of objects in the same way
(tags, attributes, dates), select several objects, remove, copy and paste
them, make groups and subgroups that can be hidden, "and each list works
more or less in the same way". His choice: his own groups AND automatic
ones. File format 1.30.

## What was built
The lists of characters, lineages, states, groups of provinces and
attributes are now one and the same control:
- **Search** by name, tag and notes; accents and capitals do not count.
- **Group by**, then by: "My folders", or automatically (table below).
  Groups are indented like a bullet list; the triangle folds them.
- **My folders**: made by hand, in one another at any depth. Drag objects
  onto a folder, or use "Actions > Put in folder". A folder can be hidden,
  with everything in it; "Show hidden" brings it back. Saved in the map file.
- **Several at once**: Ctrl+click, Shift+click, "Select all shown", or a click
  on a group's title, which selects everything under it.
- **Actions** button, or a right-click: copy, cut, paste, add a tag, take a
  tag away, remove. Keys: Ctrl+C, X, V, A, Delete, and Ctrl+Z to undo.
- **Tags** on characters and lineages, as groups and attributes had.

| List | Filter | Automatic groups |
|---|---|---|
| Characters | family, tag, attributes, alive at a date | lineage, tag, each attribute |
| Lineages | tag, founded by a date | older lineage, label, tag |
| States | tag, attributes, holding provinces at a date | state above, tag, each attribute |
| Groups | tag | larger group, tag |
| Attributes | tag | kind, tag |

Where: new subsets 1.13 ListFolders (the folders) and 3.5 ObjectLists (the
control); commands in 1.5 (`FolderCommands`, `ManyObjectsCommands`,
`PasteObjectsCommands`); 2.1 `FoldersJson`; what is particular to each list
in 3.3 (`CharacterList`, `LineageList`, `StateList`, `GroupList`,
`AttributeList`).

## Why it is built this way
- One control instead of three: a fix or a new feature reaches every list.
- "Folder" in the app, because "group" already means a group of provinces.
- What was folded, grouped and sorted is remembered while the map is open,
  not saved in the file: friends sharing a map do not change it for each other.

## Inferred, not asked (say if you want otherwise)
- Pasting makes full copies. Two people copied together keep their links with
  each other; one person alone keeps their parents. A copied state has no
  provinces, flag, relations or office holders; a copied attribute has no
  values on the provinces, and not the folders of its groups or states; a
  copied lineage has no members; a copied group has no larger group.
- Cut, then paste in the same list, moves the objects to the folder selected.
  In another map it pastes copies, and the originals stay.
- Objects are dragged only while the list is grouped by "My folders". One
  folder is dragged at a time.
- Removing a folder keeps what is in it. An object lies in one folder at most.
- Hiding a folder hides it in the lists only, never on the map.
- Groups and attributes have no filter by date: nothing about them has one.

## What is not done
- The lists of functions, leagues, names, dates, and the choices of a
  category still work as before.
- The attributes of characters and of states are in their windows, not in a
  list of this kind.
- Dragging from one window to another, and choosing the order by hand.
- "Export / Import characters and states" takes tags along, not folders.
- Folders of groups are made in the attribute window, so they reach the map
  with its OK button.

## Tests
Model: folders, copies, several objects at once. Storage: folders and tags
read, saved, refused when wrong; `format-1.30.map.json` added. Windows:
folders made, nested, hidden, removed; folding; copy, cut and paste, also to
another map; tags; dragging with the mouse; each of the five lists; 5,000
objects in two groupings.

## Review (separate session, without the writer's context)
18 findings. Fixed: a click on a star or on a folding triangle did nothing;
Delete or Backspace in the side panel could delete the provinces selected on
the map; looking at someone who has tags could write old tags back; words
typed after an action of the list could be lost; the side panel did not
follow the undo of a folder; two meanings of "Delete" on a folder; an object
could leave its folder by accident; tags typed with commas; a refused paste
forgot what was cut; the groups window promised a Ctrl+Z it does not have and
forgot its order; slow pastes and removals of thousands of objects; long files
split. Written down only: what copied groups and attributes do not keep (above).
Each serious finding has a test with the real mouse and keys (`RealInputTests`).

## What to try in the app
1. Map > Characters...: select two people, "Actions", "New folder...".
2. Drag someone onto the folder. Click its triangle, then hide it.
3. "Group by: Lineage, then by: Tag".
4. In the States window, "Group by: State above", click a title, Ctrl+C, Ctrl+V.
