# Report: version 0.74.0, short and long names of states (27 December 2026)

The project owner's request: "each state has a short name"; the long name is
in general the title ("Kingdom of") and the country's name ("France"), but
can be written without a title (Union of Soviet Socialist Republics), and
the short name can be an abbreviation (USSR); on the map, choose between
short and long names, "especially in the parentheses of a vassal"; perhaps
later, titles that change through time. File format 1.34.

## What was built
- **World > States..., part State**: three boxes, **Title**, **Short name**
  and **Long name** (the title first: the project owner's choice). The long name made from the first two shows in grey;
  writing one replaces it.
- **View > State names**: **Short** or **Long** for the state, and **Short
  overlord in brackets** or **Long overlord in brackets** for a vassal, for
  example "Duchy of Burgundy (France)". Region names, substate names, the
  relations map mode, PNG and SVG pictures follow. Saved with the map.
- The title of the state card is the long name; lists and the legend the short one.
  The search of the list of states finds both.

Where: 1.3 `StateNames.cs`, `StateFamily.cs`, `StateColours.cs`; 1.8
`MapLook.cs`; 2.1 `AttributesJsonStates.cs`, `LookJsonStateNames.cs`; 3.1
`RegionNaming.cs`; 3.3 `StateNameBoxes.cs`, `MainWindowStateNames.cs`.

## Why it is built this way
- The short name is the field `name` that states always had: older maps look
  the same, and an app of format 1.33 shows the short names and keeps the rest.
- The title is a field of its own, not only a part of the long name: dated
  titles can later be added beside it, as was done for the links of states.

## Inferred, not asked (say if you want otherwise)
- Both choices start on Short.
- A state already called "Kingdom of France": type "Kingdom of" as its title
  and save, and its short name becomes "France" (a line
  says so before saving).
- No space after an apostrophe: "Duché d'" and "Orléans" give "Duché d'Orléans".
- The example world (File > Demo map) has titles now.

## What is not done
- Titles that change through time.
- States already on a map keep their whole name as short name until they are
  given a title, one by one.
- Making a state (list, Paint, category into states) asks for the short name only.

## Tests
Model: made and written long names, title taken off, names on the map, every
copy keeps its names, undo. Storage: the new fields, a newer app's word;
`format-1.34.map.json` added. Window: boxes, menu, view mode, names placed again.

A separate review found no lost data and no file problem, and gave seven
findings. Fixed: an unfinished title could spoil the short name without
warning, Paint accepted a state under the long name of another, two menu
entries shared a letter, a pasted state kept the same written long name, and
texts. Left: `MapLook.cs` stays a little over 300 lines, as before.

## What to try in the app
1. File > Demo map, F2, choose Valmere: its title is "Kingdom of".
2. View > Region names (Shift+N), then View > State names > Long.
3. Attributes tab, "States", Edit..., tick "Overlord in its name" for
   "Vassal": Saltholm is written with Estval in brackets.
