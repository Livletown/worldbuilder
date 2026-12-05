# Sample maps

Small map files that show what the file format looks like, readable in any
text editor. Every sample here is checked automatically on every change: it
must open without problems, and saving it again must give exactly the same
text (see `tests/Storage.Tests/SampleFileTests.cs`).

- `two-kingdoms.map.json`: two provinces split by a river (a border shared by
  both, walked forwards by one and backwards by the other), and a lake drawn
  as a hole in the western province. Two borders carry a terrain-style recipe.
  Four attributes (format 1.2): Culture (a category with two choices),
  Population (a number), Notes (text) and Coastal (yes/no), with values.
  One group family (format 1.3), Geography: the march "Lakeland" lies in the
  realm "The Old Crown"; Westmarch is in Lakeland, Côte-d'Estval directly in
  the realm (so both are in The Old Crown).
  A river and two cities (format 1.4): the Little Brook, whose magnet is on
  (pen lines drawn near it snap onto it), and the cities Westhold and Estval.
  A history (format 1.5): three dates (Year 1000, "Year 1066, the Crossing",
  Year 1204). From 1066 Westmarch has 15,000 people and Côte-d'Estval is
  Westron; from 1204 Côte-d'Estval is Estvalais again and Westmarch's note is
  gone (a change to "no value").
  City values (format 1.7): Westhold is Westron and has 8,000 people.

The IDs here are readable names ("bd-river") to make the sample easy to
follow. Maps made by the app use random IDs such as "bd-7k2m9q4x1c0z".
The format itself is described in `docs/file-format.md`.
