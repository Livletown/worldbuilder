# Set 1: Model

**What it does.** What a map is: shapes, border styles, attributes, history, and the open map document.

**What it may use / must not do.** Pure C#. No screen, file, or operating-system code, and no reference to any other project.

**Why it is built this way.** Keeping the model pure means it can be tested quickly and without a window, and it stays usable if the interface toolkit is ever replaced.

Subsets: 1.1 Geometry, 1.2 Terrain styles, 1.3 Attributes, 1.4 Time, 1.5 Map document, 1.6 Splitting (step 10d: split one province into many; it comes after 1.5 because its command is a 1.5 command), 1.7 Islands (step 13: island generator; after 1.6 because it splits islands into provinces with it), 1.8 Labels (names of regions written on the map, and how names and borders look; 1.5 keeps that look with the map), 1.9 Characters (people, their families and marriages, and the family tree's layout; format 1.13; 1.5 keeps them with the map and changes them through commands), 1.10 Generators (names picked from the user's name lists, repeatable random numbers, and the lineage generator that makes the descendants of a couple; format 1.17), 1.11 Parliaments (the parliament view of a function with several seats: where the seats go and who sits in them in which colour; format 1.24), 1.12 Chronicle (the history texts: one text per date, with bold, italic, underline and bullets, typed in the panel under the map, format 1.25; and the timeline's periods and events, format 1.26; 1.5 keeps them with the map and changes them through commands), 1.13 List folders (the folders the user makes in the lists of objects; format 1.30; 1.5 keeps them with the map and changes them through commands).
