# Report: version 0.32.0, flags of states (7 December 2026)

Eleventh part of the project owner's characters-and-states spec (section
2.6 "Flags"): a state can have a new flag from a date on; flags are
imported SVG, PNG or JPEG pictures saved BESIDE the map file, like
background images; they are shown in the side panel, in the legend and on
the map next to the state's name, and not in exported pictures. File
format 1.20.

## What was built
- **Model**:
  - `StateFlag` (subset 1.9): a state's ID, a start number (or "from the
    start") and the picture's plain file name; `NameFor` names a picture
    after its content: `flag-` and 12 letters of its SHA-256 fingerprint
    (`flag-3f9a0c1d2e4b.svg`), so the same picture always gets the same
    name and a save never writes one picture over another;
  - `CharacterBookFlags.cs`: the book's flags, `FlagsOf` (a state's flags,
    earliest first), `FlagAt` (the one in use at a number: the latest
    start at or before it), `WithFlag`, `WithoutFlagsOfStates`;
    `StateFlagRules`: one flag per state and start;
  - `PlainFileName` (subset 1.1): the check "one plain file name, no
    folder, no Windows device name, an allowed ending", now shared by
    background images and flags;
  - `SetStateFlagCommand` (subset 1.5, `FlagCommands.cs`): sets, replaces
    or removes one flag, one undo step ("Set flag", "Remove flag");
    removing a state removes its flags in the same undo step;
  - `MapWithImage.FlagBytes`: the pictures' bytes travel with the map
    between the screen and the files;
  - `CharacterBook.cs` was split: its shorter constructors are now in
    `CharacterBookConstructors.cs` (the review of 0.31.0 had noted its length).
- **File format 1.20** (subset 2.1, `FlagsJson.cs`): optional top-level
  `flags` list (`state`, `from`, `file`), described in
  `docs/file-format.md` section 2.19. Unknown fields are kept; a flag of a
  state that no longer exists is kept and ignored; a file name with a
  folder, another ending, or two flags of one state with one start are
  refused. Old-version file `format-1.20.map.json` added.
- **Pictures beside the map** (subset 2.2, `FlagFiles.cs`): written before
  the map file, read back when opening (autosave and recovery too); a
  missing picture does not stop the map from opening, and the window says
  how many were not found.
- **Screen** (subset 3.1): `FlagPictures` keeps the session's pictures,
  only bytes that really are an SVG, PNG or JPEG picture (a map from a
  friend cannot make the app copy another file); `SvgFlagReader` and
  `SvgFlagStyle` read SVG files (see "Decisions"); `NameLabelFlags.cs`
  draws a state's flag upright just before its name, at full opacity,
  about as high as the letters.
- **Interface** (subset 3.3): the States window's new "Flags" part
  (`StatesWindowFlags.cs`): each flag with its picture, its start and
  "(at the date shown)" for the one in use, "Remove"; a start box and
  "Choose picture..." (SVG, PNG, JPEG). The legend's line of a state
  shows its flag after the colour square; the side panel shows the flag
  of the selected provinces' state before "where it lies".
- **Tests**: `FlagTests` (model), `FlagFileTests` and the 1.20 old file
  (storage: the list, refusals, pictures written and read beside the map,
  a missing picture), `SvgFlagReaderTests` (pixels of a drawn flag: shapes,
  transforms in SVG order, even-odd holes, a gradient's first colour;
  refusals of DTDs and files without a size), `FlagsWindowTests` (the
  window, the flag's pixels before the name on the map, the legend, the
  side panel). Pictures: `artifacts/visual-tests/flags-on-the-map-0.32.0.png`,
  `states-window-flags-0.32.0.png`, `svg-flag-0.32.0.png`.

## Decisions
- **Our own small SVG reader (established reason).** The usual way to show
  SVG in Avalonia apps, the Svg.Skia package (MIT), depends on Svg.Custom,
  a build of the SVG.NET library licensed MS-PL. The Free Software
  Foundation lists MS-PL as incompatible with the GPL, and the repository
  accepts only GPL-compatible packages. The reader draws what flags are
  usually made of: rectangles (rounded too), circles, ellipses, lines,
  polylines, polygons, paths, groups, transforms, fill and stroke colours
  and opacities, fill rules, `style="..."`. Not drawn: text, embedded
  pictures, `use` copies, clipping, masks, patterns, filters and CSS
  style sheets; a gradient is drawn in its first colour. Safety: no DTD
  (no entity bombs, no reading other files), at most 20,000 elements.
- **Flag names come from the picture's content** (inferred), not from the
  map's name as backgrounds are: a flag can be named the moment it is
  imported, before the map has a file, and two maps in one folder can
  share pictures safely.
- **The flag goes before the name, upright, not turned with a curved
  name** (inferred): a turned flag looks like a falling one.
- **Flags at full opacity** even when names are faint (the look's text
  opacity is about letters).
- A map without history dates shows the flags "from the start", as the
  other state values do.

## Review (separate session, without the writer's context)
12 findings, all applied:
- Saving a flag picture never overwrites a different file of the same name
  beside the map (it is refused), and identical files are not rewritten.
- Autosave clean-up deletes flag pictures no autosaved map uses any more
  (only app-named files, only after an hour).
- The SVG reader limits nesting depth and element count, and any error while
  building a picture means "cannot show it" instead of a crash.
- A picture the app cannot draw keeps its bytes, so saving does not lose it.
- Picture files over 10 MB are refused on import and ignored on reading.
- A start of -0 is treated as 0.
- Large files were split (SvgFlagShapes.cs, SvgPaintState.cs) to stay under
  about 300 lines; known limits and unsupported SVG features are written in
  the headers; more tests were added.
Written down instead of changed: the flag is not part of the name's box when
names are placed (see "Not done").

## Not done
- Flags are not in exported pictures (spec 2.6: "not for now").
- The flag is not counted when names are placed, so in a small region it
  may stick out over the border or near another name.
- Only the most usual SVG features are drawn (see "Decisions"); a flag
  using text or embedded pictures looks incomplete: save it as PNG then.
- Flag pictures that no map uses any more stay in the folder (harmless),
  as for background images.
- An older app (format 1.19) keeps the flags in the file, but its
  "Save as" into another folder does not copy the pictures.

## What to try in the app
1. Open a map with states (Attributes > the States attribute > States...),
   pick a state.
2. Under "Flags", leave the start empty and press "Choose picture...":
   pick an SVG, PNG or JPEG flag. It appears in the list "From the start
   (at the date shown)".
3. Type 1300 in the start box and choose another picture.
4. Close the window, show the states' map mode, press K to show names:
   the flag is before the state's name. Move the date before and after
   1300: the flag changes. The legend (L) shows it too; select one of the
   state's provinces: the side panel shows it.
5. Save the map: the `flag-....svg` / `.png` files appear next to the map
   file. Send them with the map when sharing it.
