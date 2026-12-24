# Report: version 0.49.0, flags fill the provinces of states (24 December 2026)

The project owner's request: "Flags shouldn't appear as titles either but
as the 'fill' of provinces instead." No change of the file format.

## What was built
- In the map modes of states, a state's flag (the one in use at the date
  shown) **fills its provinces**: one flag covers the state's whole
  territory and is cut to its shape. It is no longer drawn beside the name.
- A state without a flag keeps its plain colour. Borders, names, rivers
  and cities stay on top of the flags.
- A **Flags** switch: a box on the "Also show" line, and View > "Fill
  states with their flags" (both always agree). Off, the states' colours
  are back, for example to paint states. A map always opens with it on.
- Where: 3.1 `MapPainterFlags.cs` (drawing), `StateAreas.cs` (each state's
  provinces, box and joined shape, kept until something changes),
  `ProvinceShapes.JoinedGeometry` and `BoxOf`; 3.3 `MainWindowFlags.cs`.
  Removed: `NameLabelFlags.cs`.

## Why it is built this way
- One joined shape per state: cutting a picture to a shape is slow, so it
  is done once per state, not once per province. Measured on 5,000
  provinces in 50 states, whole map in view: about 80 ms per picture with
  flags, 46 ms without (166 ms for the first one).
- The state's colour lies under its flag, for flags with see-through parts.

## Inferred, not asked (say if you want otherwise)
- The flag keeps its proportions. It is made just large enough to cover
  the territory, so its edges are cut off when the shapes differ.
- Lands far from each other share one flag, so a small far island shows
  only a small piece of it.
- The switch is not saved in the map file.

## Not done
- Exported pictures still have no flags (spec 2.6: "not for now").

## Tests
- `FlagFillTests`: one flag over two provinces, a state without a flag, a
  value that changes, the switch, borders above, see-through fills, the
  second map mode, the flag's place, and the drawing time.
- `FlagsWindowTests`: the flag in the real window, both switches, removal.

## What to try in the app
1. Open a map with states that have flags and pick a map mode of states.
2. Zoom and move; change the date if a flag changes over time.
3. Untick "Flags" on the "Also show" line, then tick it again.
