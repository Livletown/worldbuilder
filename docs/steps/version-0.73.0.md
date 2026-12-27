# Report: version 0.73.0, how vassals look on the map (27 December 2026)

The project owner's request: for vassals and other substates, "add three
options: their names appearing on the map in italic with the overlord's realm
in parentheses, keeping their colour but with their overlord's colour as
stripes, or having the same colour as their overlord, but slightly variated
(eg a lighter blue for a blue overlord)". File format 1.33.

## What was built
In the window of the attribute "States" (Attributes tab, Edit...), each kind
of link has two choices instead of one tick:
- the colour of a state linked that way, on the map of top states:
  - overlord's colour (as before, ticked),
  - own colour (as before, not ticked),
  - own colour, striped with the overlord's (new),
  - a shade of the overlord's colour (new);
- **Overlord in its name** (new): "Burgundy (France)", in italic.

They work on the screen, in PNG and SVG pictures, in the legend (shades) and
for cities. The names of View > Substate names follow the second choice too.
Where: 1.3 `LinkKind.cs`, `StateColours.cs`, `AttributeColours.cs`; 2.1
`AttributesJsonLinkKinds.cs`; 3.1 `RegionNaming.cs`, `NameLabels.cs`,
`LabelLetters.cs`; 3.3 `AttributeDialogStates.cs`; 3.4 `SvgNameWriter.cs`.

## Why it is built this way
- The choice is on the kind of link, where "drawn in the upper state's
  colour" already was: vassals can be striped while tributaries are shaded.
- The name is apart from the colour, since it goes with each colour.
- An app of format 1.32 shows stripes and shades as "own colour" and keeps
  the new fields.

## Inferred, not asked (say if you want otherwise)
- Two stripes in three have the vassal's own colour, one the overlord's.
- Six shades, lighter and darker in turn, given by the state's place in the
  list of states: they stay the same through history.
- The colours apply where the overlord's level is shown. On its own level
  ("1 level down"), a vassal has its plain colour.
- The name in brackets is the state directly above, not the top one.

## What is not done
- Two vassals of one overlord can get the same shade (some always do when
  there are seven or more); their borders and names still tell them apart.
- Removing a state changes the shade of the states made after it.
- The legend shows a striped vassal in its own colour, without stripes.
- With View > Flags on, a vassal with a flag shows its flag over its colour.

## Tests
Model: colours, stripes, names, levels, several links in a row, legend, copy.
Storage: the new words, a newer app's word, a tick made in an older app;
`format-1.33.map.json` added. Window and pictures: colours, italic names, SVG.

A separate review gave 5 findings, all fixed or written down here (among
them: importing states lost the new choices, and stripes looked uneven on a
see-through map).
Speed, 10,000 provinces, every one a striped vassal: 261 ms for a
picture of the whole map in the cloud container (1600 x 1000 pixels).

## What to try in the app
1. File > Demo map, map mode "States: top states" (Saltholm is a vassal of Estval).
2. Attributes tab, "States", Edit...: change the look of "Vassal", OK.
3. Tick "Overlord in its name", OK, then View > Region names (Shift+N).
