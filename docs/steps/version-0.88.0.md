# 0.88.0: a vassal's overlord in small letters under its name

**Asked by the project owner:** the overlord in brackets after a vassal's name
made the name very long; write it in little letters under the name instead.

## What was built
- "Burgundy (France)" on one line is now "Burgundy", with "(France)" on a
  second line, half as large. Both lines are in italic, as before.
- It is the same on the screen, in PNG and SVG exports, and for the names of
  substates (**View** > **Substates**), where the ticked attributes follow.
- The choice of short or long names for the overlord works as before.
- No format change: map files do not change.

## Where
- 1.3 `StateColours.MapNameOf`: puts the overlord on a second line.
- 1.8 `LabelLines`: a lower line in brackets has half the size of the first
  line (`BracketLineSize`); other lower lines keep three quarters.
- 1.9 `SubstateNames`, 3.1 `NameLabels`: let that second line through.

## Why this way
- The brackets tell which line is the overlord's, so no new kind of text was
  needed. Any other line in brackets, such as "(no name)" for a ruler under a
  substate's name, gets the small letters too.
- Half the size is a choice made without asking [inferred].

## Limits
- Names smaller than the smallest size chosen in the look are hidden, line by
  line: from far away, the overlord disappears before the vassal's name. Zooming in, or exporting a
  larger picture, shows it.
- In a very flat region, where the height decides, two lines can make the name
  a little smaller than one line would.

## What to try in the app
1. In **Attributes...**, on the States attribute, tick **Overlord in its name**
   for a kind of link, and show the names on the map.
2. **View** > **State names** > **Long overlord in brackets**: only the small
   line grows longer.
